namespace OrbitNet.Core.Rag;

public sealed record Citation(
    int N,
    Guid ChunkId,
    string Title,
    string HeadingPath,
    string Url,
    string Snippet);
