using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Contracts;
using OrbitNet.Infrastructure.Data;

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
        var chapters = await db.Chapters.AsNoTracking().OrderBy(c => c.Ordinal).ToListAsync(ct);

        return TypedResults.Ok(chapters
            .Select(c => new ChapterSummary(c.Ordinal, c.Slug, c.Title, c.UnlockRule, progress.GetValueOrDefault(c.Id)))
            .ToList());
    }

    private static async Task<IResult> GetAsync(
        string slug, ClaimsPrincipal user, OrbitNetDbContext db, CancellationToken ct)
    {
        var chapter = await db.Chapters.AsNoTracking()
            .Include(c => c.Sections)
            .SingleOrDefaultAsync(c => c.Slug == slug, ct);
        if (chapter is null)
        {
            return TypedResults.Problem(title: "Bölüm bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        }

        var progress = await LoadProgressAsync(db, user.GetUserId(), ct);

        return TypedResults.Ok(new ChapterDetail(
            chapter.Ordinal,
            chapter.Slug,
            chapter.Title,
            chapter.IntroText,
            chapter.OutroText,
            chapter.UnlockRule,
            [.. chapter.Sections
                .OrderBy(s => s.Url, StringComparer.Ordinal)
                .ThenBy(s => s.SectionAnchor, StringComparer.Ordinal)
                .Select(s => new ChapterSectionResponse(s.Url, s.SectionAnchor))],
            progress.GetValueOrDefault(chapter.Id)));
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
                    p => new ChapterProgressResponse(p.Status, p.BestScore, p.CommunicationLevel, p.CompletedAt),
                    ct);
}
