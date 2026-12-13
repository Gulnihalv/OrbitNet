using Microsoft.EntityFrameworkCore;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Api.Learning;

/// <summary>
/// Bölüm ilerlemesi satırı ve tamamlanma kuralı. Görev ve quiz istekleri aynı satırı kilitlediği için
/// çağrılar bir transaction içinde yapılmalıdır.
/// </summary>
internal static class ChapterProgressStore
{
    public static Task<int> StartChapterAsync(
        this OrbitNetDbContext db, Guid userId, int chapterId, CancellationToken ct) =>
        db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO user_chapter_progress (user_id, chapter_id, status, best_score, quiz_passed)
            VALUES ({userId}, {chapterId}, {ProgressStatus.InProgress}, 0, FALSE)
            ON CONFLICT (user_id, chapter_id) DO NOTHING
            """,
            ct);

    public static Task<int> LockChapterAsync(
        this OrbitNetDbContext db, Guid userId, int chapterId, CancellationToken ct) =>
        db.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM user_chapter_progress WHERE user_id = {userId} AND chapter_id = {chapterId} FOR UPDATE",
            ct);

    /// <summary>
    /// Tüm görevler bitmiş ve quiz geçilmişse bölümü tamamlar. <c>completed_at</c> koşulu ikinci kez
    /// tamamlanmayı engeller. Puan olayı change tracker'a eklenir; kaydetmek çağırana aittir.
    /// </summary>
    public static async Task CompleteChapterIfEarnedAsync(
        this OrbitNetDbContext db, Guid userId, Chapter chapter, int points, DateTimeOffset now, CancellationToken ct)
    {
        var completed = await db.Database.ExecuteSqlAsync(
            $"""
            UPDATE user_chapter_progress
            SET status = {ProgressStatus.Completed}, completed_at = {now}
            WHERE user_id = {userId} AND chapter_id = {chapter.Id} AND quiz_passed AND completed_at IS NULL
              AND NOT EXISTS (
                SELECT 1 FROM chapter_tasks t
                WHERE t.chapter_id = {chapter.Id} AND NOT EXISTS (
                  SELECT 1 FROM user_task_progress p
                  WHERE p.user_id = {userId} AND p.chapter_id = t.chapter_id AND p.task_key = t.key
                    AND p.status = {ProgressStatus.Completed}))
            """,
            ct);
        if (completed == 1)
        {
            db.XpEvents.Add(new XpEvent
            {
                UserId = userId,
                Type = "chapter_completed",
                Points = points,
                RefId = chapter.Slug,
                CreatedAt = now,
            });
        }
    }
}
