using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Contracts;
using OrbitNet.Api.Learning;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Api.Endpoints;

/// <summary>Bölüm görevlerinin alıştırmaları. Kontrol deterministiktir; LLM kullanılmaz.</summary>
public static class TasksEndpoints
{
    public static IEndpointRouteBuilder MapTasksEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/chapters/{slug}/tasks/{key}")
            .WithTags("Tasks")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/check", CheckAsync).WithName("CheckTaskAnswer").Produces<TaskCheckResponse>();
        group.MapPost("/hints", HintAsync).WithName("GetTaskHint").Produces<TaskHintResponse>();
        return app;
    }

    private static async Task<IResult> CheckAsync(
        string slug,
        string key,
        TaskCheckRequest request,
        ClaimsPrincipal user,
        OrbitNetDbContext db,
        IOptions<PointsOptions> points,
        CancellationToken ct)
    {
        var (chapter, task, problem) = await FindTaskAsync(db, slug, key, user, ct);
        if (problem is not null)
        {
            return problem;
        }

        if (string.IsNullOrWhiteSpace(request.Answer))
        {
            return Invalid("answer", "Cevap boş olamaz.");
        }

        var answer = Normalize(request.Answer);
        var correct = TaskExercise.FromJson(task!.Exercise).AcceptedAnswers
            .Any(a => string.Equals(Normalize(a), answer, StringComparison.Ordinal));

        var earned = 0;
        if (user.GetUserId() is { } userId)
        {
            earned = await RecordAsync(db, userId, chapter!, task.Key, points.Value, complete: correct, _ => { }, ct);
        }

        return TypedResults.Ok(new TaskCheckResponse(correct, earned));
    }

    private static async Task<IResult> HintAsync(
        string slug,
        string key,
        TaskHintRequest request,
        ClaimsPrincipal user,
        OrbitNetDbContext db,
        IOptions<PointsOptions> points,
        CancellationToken ct)
    {
        var (chapter, task, problem) = await FindTaskAsync(db, slug, key, user, ct);
        if (problem is not null)
        {
            return problem;
        }

        var exercise = TaskExercise.FromJson(task!.Exercise);
        if (request.Index < 0 || request.Index > exercise.Hints.Count)
        {
            return Invalid("index", "Böyle bir ipucu yok.");
        }

        var isSolution = request.Index == exercise.Hints.Count;

        if (user.GetUserId() is { } userId)
        {
            await RecordAsync(
                db, userId, chapter!, task.Key, points.Value, complete: isSolution,
                progress =>
                {
                    progress.HintsUsed = Math.Max(progress.HintsUsed, request.Index + 1);
                    progress.SolutionRevealed |= isSolution;
                },
                ct);
        }

        return TypedResults.Ok(isSolution
            ? new TaskHintResponse(exercise.Solution, true, exercise.AcceptedAnswers[0])
            : new TaskHintResponse(exercise.Hints[request.Index], false, null));
    }

    private static async Task<(Chapter? Chapter, ChapterTask? Task, ProblemHttpResult? Problem)> FindTaskAsync(
        OrbitNetDbContext db, string slug, string key, ClaimsPrincipal user, CancellationToken ct)
    {
        var chapter = await db.Chapters.AsNoTracking().SingleOrDefaultAsync(c => c.Slug == slug, ct);
        var task = chapter is null
            ? null
            : await db.ChapterTasks.AsNoTracking()
                .SingleOrDefaultAsync(t => t.ChapterId == chapter.Id && t.Key == key, ct);
        if (task is null)
        {
            return (null, null, TypedResults.Problem(
                title: "Görev bulunamadı.", statusCode: StatusCodes.Status404NotFound));
        }

        if (user.GetUserId() is null && chapter!.Ordinal != await db.Chapters.MinAsync(c => c.Ordinal, ct))
        {
            return (null, null, TypedResults.Problem(
                title: "Bu bölümün görevleri için giriş yapmalısın.", statusCode: StatusCodes.Status401Unauthorized));
        }

        return (chapter, task, null);
    }

    /// <summary>
    /// Görev ilerlemesini günceller. Görev ilk kez tamamlanıyorsa puanını yazar ve bölümün bitip bitmediğine bakar.
    /// Bu çağrıyla kazanılan puanı döndürür.
    /// </summary>
    private static async Task<int> RecordAsync(
        OrbitNetDbContext db,
        Guid userId,
        Chapter chapter,
        string taskKey,
        PointsOptions points,
        bool complete,
        Action<UserTaskProgress> update,
        CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Bölüm satırının kilidi aynı görevin iki kez puan vermesini engeller.
        await db.StartChapterAsync(userId, chapter.Id, ct);
        await db.LockChapterAsync(userId, chapter.Id, ct);

        var progress = await db.UserTaskProgress.SingleOrDefaultAsync(
            p => p.UserId == userId && p.ChapterId == chapter.Id && p.TaskKey == taskKey, ct);
        if (progress is null)
        {
            progress = new UserTaskProgress
            {
                UserId = userId,
                ChapterId = chapter.Id,
                TaskKey = taskKey,
                Status = ProgressStatus.InProgress,
            };
            db.UserTaskProgress.Add(progress);
        }

        update(progress);

        var earned = 0;
        if (complete && progress.Status != ProgressStatus.Completed)
        {
            var now = DateTimeOffset.UtcNow;
            progress.Status = ProgressStatus.Completed;
            progress.CompletedAt = now;
            earned = progress.SolutionRevealed ? points.TaskWithSolution
                : progress.HintsUsed > 0 ? points.TaskWithHint
                : points.TaskWithoutHint;
            db.XpEvents.Add(new XpEvent
            {
                UserId = userId,
                Type = "task_completed",
                Points = earned,
                RefId = $"{chapter.Slug}/{taskKey}",
                CreatedAt = now,
            });

            // Tamamlanma sorgusu bu görevi de görmeli.
            await db.SaveChangesAsync(ct);
            await db.CompleteChapterIfEarnedAsync(userId, chapter, points.ChapterCompleted, now, ct);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return earned;
    }

    /// <summary>C# büyük-küçük harfe duyarlıdır; yalnızca boşluklar yok sayılır.</summary>
    private static string Normalize(string value) => string.Concat(value.Where(c => !char.IsWhiteSpace(c)));

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
