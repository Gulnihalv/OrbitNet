namespace OrbitNet.Infrastructure.Indexing.Output;

public sealed class ChunkRecord
{
    public required string Id { get; set; }
    public required string ContentHash { get; set; }
    public required string Repo { get; set; }
    public required string Path { get; set; }
    public required string Url { get; set; }
    public required string Title { get; set; }
    public required string HeadingPath { get; set; }
    public required string SectionAnchor { get; set; }
    public int Ordinal { get; set; }
    public required string ContentType { get; set; }
    public string? Product { get; set; }
    public string? Version { get; set; }
    public required string CommitSha { get; set; }
    public required string Content { get; set; }
    public int TokenCount { get; set; }
    public int CharCount { get; set; }
}