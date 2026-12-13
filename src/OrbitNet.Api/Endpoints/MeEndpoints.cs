using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Contracts;
using OrbitNet.Infrastructure.Data;

namespace OrbitNet.Api.Endpoints;

public static class MeEndpoints
{
    private const int HistoryLimit = 50;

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

    private static async Task<IResult> GetMeAsync(ClaimsPrincipal user, OrbitNetDbContext db, CancellationToken ct)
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
            me.Id, me.GithubLogin, me.AvatarUrl, new CommunicationLevel(completed, total)));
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

        return TypedResults.Ok(new ProgressResponse(
            totalPoints,
            progress.Values.Count(p => p.CompletedAt is not null),
            [.. chapters.Select(c => new ProgressChapter(c.Slug, c.Title, progress.GetValueOrDefault(c.Id)))],
            history));
    }
}
