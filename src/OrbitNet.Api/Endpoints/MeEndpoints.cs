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
        var me = await db.Users
            .Where(u => u.Id == userId)
            .Select(u => new MeResponse(u.Id, u.GithubLogin, u.AvatarUrl))
            .SingleOrDefaultAsync(ct);

        return me is null ? TypedResults.Unauthorized() : TypedResults.Ok(me);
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
            where attempt.UserId == userId
            orderby attempt.CompletedAt descending
            select new ProgressAttempt(
                attempt.Id,
                chapter.Slug,
                attempt.Score,
                db.QuizQuestions.Count(q => q.QuizId == quiz.Id),
                attempt.CompletedAt))
            .Take(HistoryLimit)
            .ToListAsync(ct);

        return TypedResults.Ok(new ProgressResponse(
            totalPoints,
            progress.Values.Count(p => p.CompletedAt is not null),
            [.. chapters.Select(c => new ProgressChapter(c.Slug, c.Title, progress.GetValueOrDefault(c.Id)))],
            history));
    }
}
