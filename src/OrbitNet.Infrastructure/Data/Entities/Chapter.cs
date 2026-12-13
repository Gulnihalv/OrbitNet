using System.Text.Json;

namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class Chapter
{
    public int Id { get; set; }
    public int Ordinal { get; set; }
    public required string Slug { get; set; }
    public required string Title { get; set; }
    public required string IntroText { get; set; }
    public required string OutroText { get; set; }
    public string? UnlockRule { get; set; }

    /// <summary>jsonb: <see cref="Entities.Planet"/>.</summary>
    public JsonElement Planet { get; set; }

    public List<ChapterTask> Tasks { get; } = [];
}
