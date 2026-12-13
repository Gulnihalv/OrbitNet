using NpgsqlTypes;
using Pgvector;

namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class Chunk
{
    public int IndexVersion { get; set; }
    public required string ChunkId { get; set; }
    public long DocumentId { get; set; }
    public required string ContentHash { get; set; }
    public required string Path { get; set; }
    public required string Url { get; set; }
    public required string Title { get; set; }
    public required string HeadingPath { get; set; }
    public required string SectionAnchor { get; set; }
    public int Ordinal { get; set; }
    public required string ContentType { get; set; }
    public string Language { get; set; } = "en";
    public string? Product { get; set; }
    public string? Version { get; set; }
    public required string CommitSha { get; set; }
    public required string Content { get; set; }
    public int TokenCount { get; set; }
    public int CharCount { get; set; }
    public Vector? Embedding { get; set; }

    /// <summary>İndeksleyici doldurur.</summary>
    public NpgsqlTsVector? SearchVector { get; set; }
}
