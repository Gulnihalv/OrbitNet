namespace OrbitNet.Infrastructure.Indexing.Chunking;

public sealed record Section(
    IReadOnlyList<string> HeadingPath,
    string? Anchor,
    int Level,
    string RawMarkdown
);