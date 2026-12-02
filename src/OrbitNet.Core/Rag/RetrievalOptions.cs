namespace OrbitNet.Core.Rag;

public sealed record RetrievalOptions(int TopK, string Version, string? ChapterSlug, int? IndexVersion);
