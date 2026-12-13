using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Infrastructure.Data;

/// <summary>
/// content/chapters.json'daki bölümleri yazar; bölümü slug'a, görevi key'e göre günceller, tekrar çalıştırılabilir.
/// </summary>
public static class ChapterSeeder
{
    private const string ResourceName = "OrbitNet.Infrastructure.Data.chapters.json";

    private static readonly JsonSerializerOptions ReadOptions = new(JsonSerializerDefaults.Web)
    {
        // Yazım hatalı bir alan sessizce kaybolmasın.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private static readonly Dictionary<string, PlanetPalette> Palettes =
        Enum.GetValues<PlanetPalette>().ToDictionary(p => JsonNamingPolicy.CamelCase.ConvertName(p.ToString()));

    public static async Task SeedAsync(OrbitNetDbContext db, CancellationToken ct)
    {
        await using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Gömülü kaynak bulunamadı: {ResourceName}");
        await SeedAsync(db, stream, ct);
    }

    /// <summary>İçerik geçersizse ya da ilerlemesi olan bir görev silinecekse hiçbir şey yazmadan hata verir.</summary>
    public static async Task SeedAsync(OrbitNetDbContext db, Stream json, CancellationToken ct)
    {
        var seeds = await ReadAsync(json, ct);

        var existing = await db.Chapters.Include(c => c.Tasks).ToDictionaryAsync(c => c.Slug, ct);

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
            chapter.Planet = new Planet(seed.Planet!.Seed!.Value, Palettes[seed.Planet.Palette!]).ToJson();

            await RemoveTasksAsync(db, chapter, seed, ct);
            UpsertTasks(chapter, seed);
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>İçeriği veritabanı olmadan denetler; geçersizse <see cref="InvalidOperationException"/> atar.</summary>
    public static async Task ValidateAsync(Stream json, CancellationToken ct) => await ReadAsync(json, ct);

    private static async Task<List<ChapterSeed>> ReadAsync(Stream json, CancellationToken ct)
    {
        List<ChapterSeed>? seeds;
        try
        {
            seeds = await JsonSerializer.DeserializeAsync<List<ChapterSeed>>(json, ReadOptions, ct);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"chapters.json okunamadı: {ex.Message}", ex);
        }

        Validate(seeds ?? throw new InvalidOperationException("chapters.json okunamadı."));
        return seeds;
    }

    private static async Task RemoveTasksAsync(
        OrbitNetDbContext db, Chapter chapter, ChapterSeed seed, CancellationToken ct)
    {
        var removed = chapter.Tasks.Where(t => !seed.Tasks.Any(x => x.Key == t.Key)).ToList();
        if (removed.Count == 0)
        {
            return;
        }

        var keys = removed.Select(t => t.Key).ToList();
        var inUse = await db.UserTaskProgress
            .Where(p => p.ChapterId == chapter.Id && keys.Contains(p.TaskKey))
            .Select(p => p.TaskKey)
            .Distinct()
            .ToListAsync(ct);
        if (inUse.Count > 0)
        {
            throw new InvalidOperationException(
                $"chapters.json: '{chapter.Slug}' bölümünden silinen görevlerin kullanıcı ilerlemesi var: " +
                $"{string.Join(", ", inUse)}. Görevi aynı key ile geri ekle ya da ilerlemeyi elle temizle.");
        }

        foreach (var task in removed)
        {
            chapter.Tasks.Remove(task);
            db.ChapterTasks.Remove(task);
        }
    }

    private static void UpsertTasks(Chapter chapter, ChapterSeed seed)
    {
        foreach (var (item, index) in seed.Tasks.Select((item, index) => (item, index)))
        {
            var task = chapter.Tasks.SingleOrDefault(t => t.Key == item.Key);
            if (task is null)
            {
                task = new ChapterTask
                {
                    Key = item.Key,
                    Url = item.Url,
                    SectionAnchor = item.SectionAnchor,
                    Goal = item.Goal,
                    Summary = item.Summary,
                };
                chapter.Tasks.Add(task);
            }

            task.Ordinal = index + 1;
            task.Url = item.Url;
            task.SectionAnchor = item.SectionAnchor;
            task.Goal = item.Goal;
            task.Summary = item.Summary;
            task.StarterQuestions = JsonSerializer.SerializeToElement(item.StarterQuestions);
            task.Exercise = item.Exercise.ToJson();
        }
    }

    private static void Validate(List<ChapterSeed> seeds)
    {
        var slugs = new HashSet<string>(StringComparer.Ordinal);
        var ordinals = new HashSet<int>();
        foreach (var chapter in seeds)
        {
            Require(!string.IsNullOrWhiteSpace(chapter.Slug), $"sıra {chapter.Ordinal}", "her bölümün 'slug' alanı olmalı");
            Require(slugs.Add(chapter.Slug), chapter.Slug, "'slug' benzersiz olmalı");
            Require(ordinals.Add(chapter.Ordinal), chapter.Slug, "'ordinal' benzersiz olmalı");
            Require(
                Filled(chapter.Title, chapter.IntroText, chapter.OutroText),
                chapter.Slug,
                "'title', 'introText' ve 'outroText' dolu olmalı");
            Require(chapter.Planet?.Seed is not null, chapter.Slug, "'planet' içinde tam sayı bir 'seed' olmalı");
            Require(
                Palettes.ContainsKey(chapter.Planet!.Palette ?? string.Empty),
                chapter.Slug,
                $"'planet.palette' şunlardan biri olmalı: {string.Join(", ", Palettes.Keys)}");
            Require(chapter.Tasks is { Count: > 0 }, chapter.Slug, "en az bir görev ('tasks') olmalı");

            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var task in chapter.Tasks)
            {
                Require(!string.IsNullOrWhiteSpace(task.Key), chapter.Slug, "her görevin 'key' alanı olmalı");
                var where = $"{chapter.Slug}/{task.Key}";
                Require(keys.Add(task.Key), where, "'key' bölüm içinde benzersiz olmalı");
                Require(
                    Filled(task.Url, task.SectionAnchor, task.Goal, task.Summary),
                    where,
                    "'url', 'sectionAnchor', 'goal' ve 'summary' dolu olmalı");
                Require(AllFilled(task.StarterQuestions), where, "'starterQuestions' boş olamaz");

                var exercise = task.Exercise;
                Require(exercise is not null, where, "'exercise' eksik");
                Require(Filled(exercise!.Prompt, exercise.Code, exercise.Solution), where,
                    "'exercise' içinde 'prompt', 'code' ve 'solution' dolu olmalı");
                Require(exercise.Code.Split(TaskExercise.Blank).Length == 2, where,
                    $"'code' içinde tam olarak bir {TaskExercise.Blank} boşluğu olmalı");
                Require(AllFilled(exercise.AcceptedAnswers), where, "'acceptedAnswers' boş olamaz");
                Require(AllFilled(exercise.Hints), where, "'hints' boş olamaz");
            }
        }
    }

    private static bool Filled(params string?[] values) => !values.Any(string.IsNullOrWhiteSpace);

    private static bool AllFilled(IReadOnlyList<string>? values) => values is { Count: > 0 } && Filled([.. values]);

    private static void Require(bool condition, string where, string rule)
    {
        if (!condition)
        {
            throw new InvalidOperationException($"chapters.json: '{where}': {rule}.");
        }
    }

    private sealed record ChapterSeed(
        int Ordinal,
        string Slug,
        string Title,
        string IntroText,
        string OutroText,
        string? UnlockRule,
        PlanetSeed? Planet,
        IReadOnlyList<TaskSeed> Tasks);

    private sealed record PlanetSeed(int? Seed, string? Palette);

    private sealed record TaskSeed(
        string Key,
        string Url,
        string SectionAnchor,
        string Goal,
        string Summary,
        IReadOnlyList<string> StarterQuestions,
        TaskExercise Exercise);
}
