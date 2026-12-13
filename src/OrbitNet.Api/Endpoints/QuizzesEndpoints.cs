using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Contracts;
using OrbitNet.Api.Data;
using OrbitNet.Core.Quiz;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Api.Endpoints;

public static class QuizzesEndpoints
{
    public const int PointsPerCorrectAnswer = 10;

    private const int QuestionCount = 5;
    private const string CompletedStatus = "completed";

    public static IEndpointRouteBuilder MapQuizzesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/quizzes").WithTags("Quizzes");
        group.MapPost("", CreateAsync)
            .WithName("CreateQuiz")
            .Produces<QuizResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status502BadGateway);
        group.MapPost("/{id:guid}/attempts", AttemptAsync)
            .WithName("CreateQuizAttempt")
            .Produces<QuizAttemptResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return app;
    }

    private static async Task<IResult> CreateAsync(
        CreateQuizRequest request,
        ClaimsPrincipal user,
        OrbitNetDbContext db,
        IQuizGenerator generator,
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

        var drafts = await generator.GenerateAsync(new QuizRequest(chapter.Slug, QuestionCount), ct);
        var versions = await db.FindIndexVersionsAsync([.. drafts.Select(d => d.ChunkId)], ct);
        if (drafts.Count == 0 || drafts.Any(d => !versions.ContainsKey(d.ChunkId)))
        {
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
            [.. questions.Select((q, i) => new QuizQuestionResponse(q.Id, q.Question, drafts[i].Options))]));
    }

    private static async Task<IResult> AttemptAsync(
        Guid id,
        QuizAttemptRequest request,
        ClaimsPrincipal user,
        OrbitNetDbContext db,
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

        var questions = await db.QuizQuestions.AsNoTracking().Where(q => q.QuizId == id).ToListAsync(ct);
        var answers = request.Answers ?? [];
        var selected = answers.DistinctBy(a => a.QuestionId).ToDictionary(a => a.QuestionId, a => a.SelectedIndex);
        if (answers.Count != questions.Count
            || questions.Any(q => !selected.TryGetValue(q.Id, out var i) || i < 0 || i >= q.Options.GetArrayLength()))
        {
            return Invalid("answers", "Her soru için geçerli tek bir cevap gönderilmeli.");
        }

        // Cevapların gönderildiği sırayla döner.
        var byId = questions.ToDictionary(q => q.Id);
        var results = answers.Select(a =>
        {
            var q = byId[a.QuestionId];
            return new QuizQuestionResult(
                q.Id, a.SelectedIndex, q.CorrectIndex, a.SelectedIndex == q.CorrectIndex, q.Explanation, q.SourceQuote);
        }).ToList();

        var score = results.Count(r => r.IsCorrect);
        // Girişsiz denemede skor döner, puan ve ilerleme yazılmaz.
        var points = userId is null ? 0 : score * PointsPerCorrectAnswer;
        var percent = (int)Math.Round(score * 100.0 / questions.Count, MidpointRounding.AwayFromZero);
        var now = DateTimeOffset.UtcNow;

        var attempt = new QuizAttempt
        {
            Id = Guid.NewGuid(),
            QuizId = quiz.Id,
            UserId = userId,
            Answers = JsonSerializer.SerializeToElement(answers, JsonSerializerOptions.Web),
            Score = score,
            CompletedAt = now,
        };

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Her quiz tek kez çözülür. Satır kilidi, aynı anda gelen iki denemeyi sıraya sokar.
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM quizzes WHERE id = {id} FOR UPDATE", ct);
        if (await db.QuizAttempts.AnyAsync(a => a.QuizId == id, ct))
        {
            return TypedResults.Problem(title: "Bu quiz zaten çözüldü.", statusCode: StatusCodes.Status409Conflict);
        }

        db.QuizAttempts.Add(attempt);
        if (userId is not { } owner)
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return TypedResults.Ok(new QuizAttemptResponse(
                attempt.Id, score, questions.Count, points, percent, results));
        }

        db.XpEvents.Add(new XpEvent
        {
            UserId = owner,
            Type = "quiz_attempt",
            Points = points,
            RefId = attempt.Id.ToString(),
            CreatedAt = now,
        });
        await db.SaveChangesAsync(ct);

        // Tek ifade: aynı anda gelen iki deneme birbirinin en iyi skorunu ezmez.
        var communicationLevel = (await db.Database
            .SqlQuery<int>($"""
                INSERT INTO user_chapter_progress AS p
                    (user_id, chapter_id, status, best_score, communication_level, completed_at)
                VALUES ({owner}, {quiz.ChapterId}, {CompletedStatus}, {score}, {percent}, {now})
                ON CONFLICT (user_id, chapter_id) DO UPDATE SET
                    status = EXCLUDED.status,
                    best_score = GREATEST(p.best_score, EXCLUDED.best_score),
                    communication_level = GREATEST(p.communication_level, EXCLUDED.communication_level),
                    completed_at = COALESCE(p.completed_at, EXCLUDED.completed_at)
                RETURNING communication_level AS "Value"
                """)
            .ToListAsync(ct))[0];

        await transaction.CommitAsync(ct);

        return TypedResults.Ok(new QuizAttemptResponse(
            attempt.Id, score, questions.Count, points, communicationLevel, results));
    }

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
