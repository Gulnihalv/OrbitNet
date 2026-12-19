using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Contracts;
using OrbitNet.Api.Data;
using OrbitNet.Api.Learning;
using OrbitNet.Api.Limits;
using OrbitNet.Core.Quiz;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;
using OrbitNet.Infrastructure.Rag;
using OrbitNet.Infrastructure.Rag.Remote;

namespace OrbitNet.Api.Endpoints;

public static partial class QuizzesEndpoints
{
    /// <summary>Günlük kategorisi için işaretçi tür.</summary>
    internal sealed class QuizLog;

    [LoggerMessage(Level = LogLevel.Error, Message = "Quiz servisi başarısız ({ChapterSlug}).")]
    private static partial void LogQuizFailed(ILogger logger, Exception exception, string chapterSlug);

    public const int PointsPerCorrectAnswer = 10;

    public static IEndpointRouteBuilder MapQuizzesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/quizzes").WithTags("Quizzes");
        group.MapPost("", CreateAsync)
            .WithName("CreateQuiz")
            .Produces<QuizResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway);
        group.MapPost("/{id:guid}/answers", AnswerAsync)
            .WithName("AnswerQuizQuestion")
            .Produces<QuizAnswerResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return app;
    }

    private static async Task<IResult> CreateAsync(
        CreateQuizRequest request,
        HttpContext http,
        ClaimsPrincipal user,
        OrbitNetDbContext db,
        IQuizGenerator generator,
        IOptions<RagOptions> rag,
        IOptions<QuizOptions> quizOptions,
        UsageLimiter limiter,
        DayWindow day,
        ILogger<QuizLog> logger,
        CancellationToken ct)
    {
        var chapter = await db.Chapters.AsNoTracking().SingleOrDefaultAsync(c => c.Slug == request.ChapterId, ct);
        if (chapter is null)
        {
            return Invalid("chapterId", "Böyle bir bölüm yok.");
        }

        var userId = user.GetUserId();
        var firstOrdinal = await db.Chapters.MinAsync(c => c.Ordinal, ct);
        if (userId is null && chapter.Ordinal != firstOrdinal)
        {
            return TypedResults.Problem(
                title: "Bu bölümün quiz'i için giriş yapmalısın.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var usage = await limiter.TryConsumeAsync(http, user, UsageLimiter.QuizKind, ct);
        if (usage is null)
        {
            http.Response.Headers.RetryAfter = day.SecondsUntilReset().ToString(CultureInfo.InvariantCulture);
            return TypedResults.Problem(
                title: "Bugünkü quiz hakkın doldu.",
                statusCode: StatusCodes.Status429TooManyRequests,
                extensions: new Dictionary<string, object?> { ["code"] = "daily_limit" });
        }

        var sources = await db.ChapterTasks.AsNoTracking()
            .Where(t => t.ChapterId == chapter.Id)
            .OrderBy(t => t.Ordinal)
            .Select(t => new QuizSource(t.Url, t.SectionAnchor))
            .ToListAsync(ct);

        IReadOnlyList<QuizQuestionDraft> drafts;
        try
        {
            drafts = await generator.GenerateAsync(new QuizRequest(chapter.Slug, QuizOptions.QuestionCount, sources), ct);
        }
        catch (RemoteRagException ex)
        {
            LogQuizFailed(logger, ex, chapter.Slug);
            // Üretilemeyen quiz hak harcamaz.
            await limiter.RefundAsync(usage, CancellationToken.None);
            return TypedResults.Problem(title: "Quiz üretilemedi.", statusCode: StatusCodes.Status502BadGateway);
        }

        var versions = await db.FindIndexVersionsAsync([.. drafts.Select(d => d.ChunkId)], rag.Value.Mode == RagMode.Remote, ct);
        if (drafts.Count == 0 || drafts.Any(d => !versions.ContainsKey(d.ChunkId)))
        {
            await limiter.RefundAsync(usage, CancellationToken.None);
            return TypedResults.Problem(title: "Quiz üretilemedi.", statusCode: StatusCodes.Status502BadGateway);
        }

        var quiz = new Quiz
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ChapterId = chapter.Id,
            SourceChunkIds = [.. drafts.Select(d => d.ChunkId).Distinct()],
            CreatedAt = DateTimeOffset.UtcNow,
        };
        var questions = drafts.Select(d => new QuizQuestion
        {
            Id = Guid.NewGuid(),
            QuizId = quiz.Id,
            Question = d.Question,
            Options = JsonSerializer.SerializeToElement(d.Options),
            CorrectIndex = d.CorrectIndex,
            Explanation = d.Explanation,
            SourceQuote = d.SourceQuote,
            IndexVersion = versions[d.ChunkId],
            ChunkId = d.ChunkId,
        }).ToList();

        db.Quizzes.Add(quiz);
        db.QuizQuestions.AddRange(questions);
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(new QuizResponse(
            quiz.Id,
            chapter.Slug,
            [.. questions.Select((q, i) => new QuizQuestionResponse(q.Id, q.Question, drafts[i].Options))],
            quizOptions.Value.ToRules()));
    }

    private static async Task<IResult> AnswerAsync(
        Guid id,
        QuizAnswerRequest request,
        ClaimsPrincipal user,
        OrbitNetDbContext db,
        IOptions<QuizOptions> options,
        IOptions<PointsOptions> pointsOptions,
        CancellationToken ct)
    {
        var userId = user.GetUserId();

        // Girişsiz üretilen quiz sonradan giriş yapan kullanıcı tarafından çözülebilir.
        var quiz = await db.Quizzes.AsNoTracking()
            .SingleOrDefaultAsync(q => q.Id == id && (q.UserId == null || q.UserId == userId), ct);
        if (quiz is null)
        {
            return TypedResults.Problem(title: "Quiz bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        }

        var question = await db.QuizQuestions.AsNoTracking()
            .SingleOrDefaultAsync(q => q.Id == request.QuestionId && q.QuizId == id, ct);
        if (question is null)
        {
            return Invalid("questionId", "Bu quiz'de böyle bir soru yok.");
        }

        if (request.SelectedIndex < 0 || request.SelectedIndex >= question.Options.GetArrayLength())
        {
            return Invalid("selectedIndex", "Böyle bir seçenek yok.");
        }

        var now = DateTimeOffset.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Satır kilidi, aynı quiz'e aynı anda gelen cevapları sıraya sokar.
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM quizzes WHERE id = {id} FOR UPDATE", ct);

        // Her quiz tek kez çözülür: deneme ilk cevapta oluşur ve onu başlatana aittir.
        // Girişsiz denemenin de satırları tutulur; kilit ve skor bunlara dayanır.
        var attempt = await db.QuizAttempts.SingleOrDefaultAsync(a => a.QuizId == id, ct);
        if (attempt is null)
        {
            attempt = new QuizAttempt { Id = Guid.NewGuid(), QuizId = id, UserId = userId };
            db.QuizAttempts.Add(attempt);
            if (userId is { } starter)
            {
                await db.StartChapterAsync(starter, quiz.ChapterId, ct);
            }
        }
        else if (attempt.UserId != userId)
        {
            return Conflict("Bu quiz başka bir oturumda başlatıldı.");
        }

        var answers = await db.QuizAnswers.AsNoTracking().Where(a => a.AttemptId == attempt.Id).ToListAsync(ct);
        if (answers.Any(a => a.QuestionId == question.Id))
        {
            return Conflict("Bu soru zaten cevaplandı.");
        }

        var isCorrect = request.SelectedIndex == question.CorrectIndex;
        db.QuizAnswers.Add(new QuizAnswer
        {
            AttemptId = attempt.Id,
            QuestionId = question.Id,
            SelectedIndex = request.SelectedIndex,
            IsCorrect = isCorrect,
            AnsweredAt = now,
        });

        QuizAttemptSummary? summary = null;
        var questionCount = await db.QuizQuestions.CountAsync(q => q.QuizId == id, ct);
        if (answers.Count + 1 == questionCount)
        {
            var score = answers.Count(a => a.IsCorrect) + (isCorrect ? 1 : 0);
            var passed = score >= options.Value.PassScore;
            attempt.Score = score;
            attempt.CompletedAt = now;

            // Girişsiz denemede puan ve ilerleme yazılmaz.
            var points = 0;
            if (userId is { } owner)
            {
                points = score * PointsPerCorrectAnswer;
                db.XpEvents.Add(new XpEvent
                {
                    UserId = owner,
                    Type = "quiz_attempt",
                    Points = points,
                    RefId = attempt.Id.ToString(),
                    CreatedAt = now,
                });
                await RecordResultAsync(db, owner, quiz.ChapterId, score, passed, ct);
                if (passed)
                {
                    var chapter = await db.Chapters.AsNoTracking().SingleAsync(c => c.Id == quiz.ChapterId, ct);
                    await db.CompleteChapterIfEarnedAsync(
                        owner, chapter, pointsOptions.Value.ChapterCompleted, now, ct);
                }
            }

            summary = new QuizAttemptSummary(score, questionCount, points, passed);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Ok(new QuizAnswerResponse(
            isCorrect,
            question.CorrectIndex,
            question.Explanation,
            question.SourceQuote,
            summary,
            isCorrect && userId is not null ? PointsPerCorrectAnswer : 0));
    }

    /// <summary>Tek ifade: aynı bölümün iki quiz'i aynı anda bitse de en iyi skor ezilmez.</summary>
    private static Task<int> RecordResultAsync(
        OrbitNetDbContext db, Guid userId, int chapterId, int score, bool passed, CancellationToken ct) =>
        db.Database.ExecuteSqlAsync(
            $"""
            UPDATE user_chapter_progress
            SET best_score = GREATEST(best_score, {score}), quiz_passed = quiz_passed OR {passed}
            WHERE user_id = {userId} AND chapter_id = {chapterId}
            """,
            ct);

    private static ProblemHttpResult Conflict(string title) =>
        TypedResults.Problem(title: title, statusCode: StatusCodes.Status409Conflict);

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
