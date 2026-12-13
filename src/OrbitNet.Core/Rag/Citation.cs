namespace OrbitNet.Core.Rag;

public sealed record Citation(
    int N,
    string ChunkId,
    string Title,
    string HeadingPath,
    string Url,
    string Snippet);
