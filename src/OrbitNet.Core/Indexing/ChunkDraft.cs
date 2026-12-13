namespace OrbitNet.Core.Indexing;

public sealed record ChunkDraft(
    string HeadingPath,
    string SectionAnchor,
    string Content,
    string ContentType,
    int Ordinal,
    int PartIndex = 0);