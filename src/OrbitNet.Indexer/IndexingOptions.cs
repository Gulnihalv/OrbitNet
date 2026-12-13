namespace OrbitNet.Indexer;

public sealed class IndexingOptions
{
    public const string SectionName = "Indexing";

    public string OutputDirectory { get; init; } = "data";
    public string ChunksFileName { get; init; } = "chunks.jsonl";
    public int SampleSeed { get; init; } = 42;
    public int SampleSize { get; init; } = 20;
}