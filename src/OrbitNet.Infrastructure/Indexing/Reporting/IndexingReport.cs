namespace OrbitNet.Infrastructure.Indexing.Reporting;

public sealed record IndexingReport(
    string CommitSha,
    DateTimeOffset GeneratedAtUtc,
    int SampleSeed,
    int TotalDocuments,
    int TotalChunks,
    int ExcludedSectionsCount,
    int CodeChunkCount,
    double CodeChunkRatio,
    Dictionary<string, int> ContentTypeCounts,
    int CodeReferencesFound,
    int CodeReferencesResolved,
    int CodeReferencesUnresolved,
    IReadOnlyList<string> UnresolvedDetails,
    Percentiles TokenStats,
    Percentiles CharStats,
    IReadOnlyList<ChunkSummary> LargestChunks,
    IReadOnlyList<ChunkSummary> SmallestChunks,
    IReadOnlyList<ChunkSample> RandomSample);

public sealed record ChunkSummary(
    string Id,
    string Path,
    string Url,
    string HeadingPath,
    string ContentType,
    int TokenCount,
    int CharCount);

public sealed record ChunkSample(
    string Id,
    string Path,
    string Url,
    string HeadingPath,
    string ContentType,
    int TokenCount,
    int CharCount,
    string Content);