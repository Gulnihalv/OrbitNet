namespace OrbitNet.Core.Rag;

public sealed record RagQuery(
    string Question,
    IReadOnlyList<ChatTurn> History,
    string Version,
    string? ChapterSlug,
    string Level);
