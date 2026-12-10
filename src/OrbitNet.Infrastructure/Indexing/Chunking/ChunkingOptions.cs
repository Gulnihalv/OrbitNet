namespace OrbitNet.Infrastructure.Indexing.Chunking;

public sealed class ChunkingOptions
{
    public const string SectionName = "Chunking";
    public int? MaxChunkSize { get; init; }
    public int ShortIntroThreshold { get; init; } = 200;
}
