namespace OrbitNet.Infrastructure.Indexing.Chunking;

public sealed class ChunkingOptions
{
    public const string SectionName = "Chunking";

    public int? MaxChunkSize { get; init; }
    public int ShortIntroThreshold { get; init; } = 200;

    public IReadOnlyList<string> ExcludedHeadings { get; init; } =
    [
        "Additional resources",
        "Next steps",
        "See also",
        "Extensions for unsupported EF Core versions"
    ];
}