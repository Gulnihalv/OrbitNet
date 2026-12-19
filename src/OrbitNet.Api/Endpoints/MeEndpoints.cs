using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Contracts;
using OrbitNet.Api.Learning;
using OrbitNet.Api.Limits;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Api.Endpoints;

public static class MeEndpoints
{
    private const int HistoryLimit = 50;
    private const int ActivityLimit = 10;

    public static IEndpointRouteBuilder MapMeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/me")
            .WithTags("Me")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapGet("", GetMeAsync).WithName("GetMe").Produces<MeResponse>();
        group.MapGet("/progress", GetProgressAsync).WithName("GetProgress").Produces<ProgressResponse>();
        return app;
    }

    private static async Task<IResult> GetMeAsync(
        HttpContext http, ClaimsPrincipal user, OrbitNetDbContext db, UsageLimiter limiter, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var me = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, ct);
        if (me is null)
        {
            return TypedResults.Unauthorized();
        }

        var completed = await db.UserChapterProgress.CountAsync(p => p.UserId == userId && p.CompletedAt != null, ct);
        var total = await db.Chapters.CountAsync(ct);

        return TypedResults.Ok(new MeResponse(
            me.Id,
            me.GithubLogin,
            me.AvatarUrl,
            new CommunicationLevel(completed, total),
            await limiter.GetAsync(http, user, ct)));
    }

    private static async Task<IResult> GetProgressAsync(
        ClaimsPrincipal user, OrbitNetDbContext db, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var totalPoints = await db.XpEvents.Where(e => e.UserId == userId).SumAsync(e => e.Points, ct);
        var progress = await ChaptersEndpoints.LoadProgressAsync(db, userId, ct);
        var chapters = await db.Chapters.AsNoTracking().OrderBy(c => c.Ordinal).ToListAsync(ct);
        var history = await (
            from attempt in db.QuizAttempts
            join quiz in db.Quizzes on attempt.QuizId equals quiz.Id
            join chapter in db.Chapters on quiz.ChapterId equals chapter.Id
            where attempt.UserId == userId && attempt.CompletedAt != null
            orderby attempt.CompletedAt descending
            select new ProgressAttempt(
                attempt.Id,
                chapter.Slug,
                attempt.Score,
                db.QuizQuestions.Count(q => q.QuizId == quiz.Id),
                attempt.CompletedAt!.Value))
            .Take(HistoryLimit)
            .ToListAsync(ct);

        var completedChapters = progress.Values.Count(p => p.CompletedAt is not null);
        var stats = await LoadStatsAsync(db, userId!.Value, totalPoints, ct);
        var perfectQuizzes = await db.QuizAttempts.CountAsync(
            a => a.UserId == userId && a.CompletedAt != null && a.Score == QuizOptions.QuestionCount, ct);

        return TypedResults.Ok(new ProgressResponse(
            totalPoints,
            completedChapters,
            [.. chapters.Select(c => new ProgressChapter(c.Slug, c.Title, progress.GetValueOrDefault(c.Id)))],
            history,
            stats,
            Journal.Badges(new BadgeFacts(completedChapters, perfectQuizzes)),
            await LoadActivityAsync(db, userId.Value, chapters, ct)));
    }

    private static async Task<ProgressStats> LoadStatsAsync(
        OrbitNetDbContext db, Guid userId, int totalPoints, CancellationToken ct)
    {
        var events = await db.XpEvents.Where(e => e.UserId == userId).Select(e => e.CreatedAt).ToListAsync(ct);
        var questions = await (
            from message in db.Messages
            join conversation in db.Conversations on message.ConversationId equals conversation.Id
            where conversation.UserId == userId && message.Role == "user"
            select message.CreatedAt)
            .ToListAsync(ct);
        var answers = await (
            from answer in db.QuizAnswers
            join attempt in db.QuizAttempts on answer.AttemptId equals attempt.Id
            where attempt.UserId == userId
            group answer by answer.IsCorrect into g
            select new { Correct = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        return new ProgressStats(
            totalPoints,
            Journal.StreakDays(events.Concat(questions), DateTimeOffset.UtcNow),
            await db.UserTaskProgress.CountAsync(
                p => p.UserId == userId && p.Status == ProgressStatus.Completed, ct),
            await db.ChapterTasks.CountAsync(ct),
            Journal.Accuracy(answers.Where(a => a.Correct).Sum(a => a.Count), answers.Sum(a => a.Count)));
    }

    /// <summary>
    /// <c>ref_id</c> olay türüne göre "slug/görev", slug ya da quiz denemesinin kimliğidir.
    /// </summary>
    private static async Task<List<ActivityResponse>> LoadActivityAsync(
        OrbitNetDbContext db, Guid userId, IReadOnlyList<Chapter> chapters, CancellationToken ct)
    {
        var events = await db.XpEvents.AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.CreatedAt)
            .ThenByDescending(e => e.Id)
            .Take(ActivityLimit)
            .ToListAsync(ct);

        var attemptIds = events
            .Select(e => Guid.TryParse(e.RefId, out var id) ? id : (Guid?)null)
            .OfType<Guid>()
            .ToList();
        var attemptChapters = await (
            from attempt in db.QuizAttempts
            join quiz in db.Quizzes on attempt.QuizId equals quiz.Id
            where attemptIds.Contains(attempt.Id)
            select new { attempt.Id, quiz.ChapterId })
            .ToDictionaryAsync(a => a.Id.ToString(), a => a.ChapterId, ct);
        var slugsById = chapters.ToDictionary(c => c.Id, c => c.Slug);
        var slugs = slugsById.Values.ToHashSet(StringComparer.Ordinal);

        string? SlugOf(string? refId)
        {
            if (refId is null)
            {
                return null;
            }

            if (attemptChapters.TryGetValue(refId, out var chapterId))
            {
                return slugsById.GetValueOrDefault(chapterId);
            }

            var slug = refId.Split('/')[0];
            return slugs.Contains(slug) ? slug : null;
        }

        return [.. events.Select(e => new ActivityResponse(e.Type, SlugOf(e.RefId), e.Points, e.CreatedAt))];
    }
}
