using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Contracts;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Api.Endpoints;

public static class ChaptersEndpoints
{
    public static IEndpointRouteBuilder MapChaptersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/chapters").WithTags("Chapters");
        group.MapGet("", ListAsync).WithName("ListChapters").Produces<IReadOnlyList<ChapterSummary>>();
        group.MapGet("/{slug}", GetAsync)
            .WithName("GetChapter")
            .Produces<ChapterDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<IResult> ListAsync(ClaimsPrincipal user, OrbitNetDbContext db, CancellationToken ct)
    {
        var progress = await LoadProgressAsync(db, user.GetUserId(), ct);
        var chapters = await db.Chapters.AsNoTracking().Include(c => c.Tasks).OrderBy(c => c.Ordinal).ToListAsync(ct);
        var userId = user.GetUserId();
        var completed = await db.UserTaskProgress
            .Where(p => p.UserId == userId && p.Status == ProgressStatus.Completed)
            .GroupBy(p => p.ChapterId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);

        return TypedResults.Ok(chapters
            .Select(c => new ChapterSummary(
                c.Ordinal,
                c.Slug,
                c.Title,
                c.UnlockRule,
                Planet.FromJson(c.Planet),
                c.Tasks.Count,
                completed.GetValueOrDefault(c.Id),
                progress.GetValueOrDefault(c.Id)))
            .ToList());
    }

    private static async Task<IResult> GetAsync(
        string slug, ClaimsPrincipal user, OrbitNetDbContext db, IOptions<QuizOptions> quiz, CancellationToken ct)
    {
        var chapter = await db.Chapters.AsNoTracking()
            .Include(c => c.Tasks)
            .SingleOrDefaultAsync(c => c.Slug == slug, ct);
        if (chapter is null)
        {
            return TypedResults.Problem(title: "Bölüm bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        }

        var userId = user.GetUserId();
        var progress = await LoadProgressAsync(db, userId, ct);
        var tasks = await db.UserTaskProgress
            .Where(p => p.UserId == userId && p.ChapterId == chapter.Id)
            .ToDictionaryAsync(
                p => p.TaskKey,
                p => new TaskProgressResponse(p.Status, p.HintsUsed, p.SolutionRevealed),
                ct);

        var completionPoints = progress.GetValueOrDefault(chapter.Id)?.CompletedAt is null
            ? null
            : await db.XpEvents
                .Where(e => e.UserId == userId && e.Type == "chapter_completed" && e.RefId == chapter.Slug)
                .Select(e => (int?)e.Points)
                .FirstOrDefaultAsync(ct);

        return TypedResults.Ok(new ChapterDetail(
            chapter.Ordinal,
            chapter.Slug,
            chapter.Title,
            chapter.IntroText,
            chapter.OutroText,
            chapter.UnlockRule,
            Planet.FromJson(chapter.Planet),
            [.. chapter.Tasks.OrderBy(t => t.Ordinal).Select(t => ToResponse(t, tasks.GetValueOrDefault(t.Key)))],
            progress.GetValueOrDefault(chapter.Id),
            quiz.Value.ToRules(),
            completionPoints));
    }

    private static ChapterTaskResponse ToResponse(ChapterTask task, TaskProgressResponse? progress)
    {
        var exercise = TaskExercise.FromJson(task.Exercise);
        return new ChapterTaskResponse(
            task.Key,
            task.Goal,
            task.Summary,
            task.Url,
            task.SectionAnchor,
            [.. task.StarterQuestions.EnumerateArray().Select(q => q.GetString()!)],
            new ExerciseResponse(exercise.Prompt, exercise.Code, exercise.Hints.Count),
            progress);
    }

    /// <summary>Bölüm kimliği → ilerleme. Giriş yapılmamışsa boş.</summary>
    internal static async Task<Dictionary<int, ChapterProgressResponse>> LoadProgressAsync(
        OrbitNetDbContext db, Guid? userId, CancellationToken ct) =>
        userId is null
            ? []
            : await db.UserChapterProgress
                .Where(p => p.UserId == userId)
                .ToDictionaryAsync(
                    p => p.ChapterId,
                    p => new ChapterProgressResponse(p.Status, p.BestScore, p.QuizPassed, p.CompletedAt),
                    ct);
}
