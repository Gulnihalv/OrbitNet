namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class Document
{
    public long Id { get; set; }
    public required string Repo { get; set; }
    public required string Path { get; set; }
    public required string Url { get; set; }
    public required string Title { get; set; }
    public required string CommitSha { get; set; }

    /// <summary>Genişletilmiş markdown'ın hash'i; artımlı indeksleme için.</summary>
    public required string ContentHash { get; set; }

    public DateTimeOffset IndexedAt { get; set; }
}
