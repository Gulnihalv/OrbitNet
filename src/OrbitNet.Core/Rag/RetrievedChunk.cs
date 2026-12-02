namespace OrbitNet.Core.Rag;

public sealed record RetrievedChunk(
    Guid ChunkId,
    string Title,
    string HeadingPath,
    string Url,
    string Content,
    double Score);
