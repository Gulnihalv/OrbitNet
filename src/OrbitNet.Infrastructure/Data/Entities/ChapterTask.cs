using System.Text.Json;

namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class ChapterTask
{
    public int ChapterId { get; set; }

    /// <summary>Bölüm içinde benzersiz.</summary>
    public required string Key { get; set; }

    public int Ordinal { get; set; }
    public required string Url { get; set; }
    public required string SectionAnchor { get; set; }
    public required string Goal { get; set; }
    public required string Summary { get; set; }

    /// <summary>jsonb: dize dizisi.</summary>
    public JsonElement StarterQuestions { get; set; }

    /// <summary>jsonb: <see cref="TaskExercise"/>. Cevaplar, ipuçları ve çözüm istemciye toplu gönderilmez.</summary>
    public JsonElement Exercise { get; set; }
}
