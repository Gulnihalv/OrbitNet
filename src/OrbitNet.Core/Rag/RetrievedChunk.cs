namespace OrbitNet.Core.Rag;

public sealed record RetrievedChunk(
    string ChunkId,
    string Title,
    string HeadingPath,
    string Url,
    string Content,
    double Score);
