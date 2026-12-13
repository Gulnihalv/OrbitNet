using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Infrastructure.Data;

/// <summary>content/chapters.json'daki bölümleri yazar; slug'a göre günceller, tekrar çalıştırılabilir.</summary>
public static class ChapterSeeder
{
    private const string ResourceName = "OrbitNet.Infrastructure.Data.chapters.json";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static async Task SeedAsync(OrbitNetDbContext db, CancellationToken ct)
    {
        var seeds = await LoadAsync(ct);
        var existing = await db.Chapters.Include(c => c.Sections).ToDictionaryAsync(c => c.Slug, ct);

        foreach (var seed in seeds)
        {
            if (!existing.TryGetValue(seed.Slug, out var chapter))
            {
                chapter = new Chapter
                {
                    Slug = seed.Slug,
                    Title = seed.Title,
                    IntroText = seed.IntroText,
                    OutroText = seed.OutroText,
                };
                db.Chapters.Add(chapter);
            }

            chapter.Ordinal = seed.Ordinal;
            chapter.Title = seed.Title;
            chapter.IntroText = seed.IntroText;
            chapter.OutroText = seed.OutroText;
            chapter.UnlockRule = seed.UnlockRule;

            chapter.Sections.RemoveAll(s => !seed.Sections.Any(x => Matches(s, x)));
            chapter.Sections.AddRange(seed.Sections
                .Where(x => !chapter.Sections.Any(s => Matches(s, x)))
                .Select(x => new ChapterSection { Url = x.Url, SectionAnchor = x.SectionAnchor })
                .ToList());
        }

        await db.SaveChangesAsync(ct);
    }

    private static bool Matches(ChapterSection section, SectionSeed seed) =>
        section.Url == seed.Url && section.SectionAnchor == seed.SectionAnchor;

    private static async Task<List<ChapterSeed>> LoadAsync(CancellationToken ct)
    {
        await using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Gömülü kaynak bulunamadı: {ResourceName}");
        return await JsonSerializer.DeserializeAsync<List<ChapterSeed>>(stream, JsonOptions, ct)
            ?? throw new InvalidOperationException("chapters.json okunamadı.");
    }

    private sealed record ChapterSeed(
        int Ordinal,
        string Slug,
        string Title,
        string IntroText,
        string OutroText,
        string? UnlockRule,
        IReadOnlyList<SectionSeed> Sections);

    private sealed record SectionSeed(string Url, string SectionAnchor);
}
