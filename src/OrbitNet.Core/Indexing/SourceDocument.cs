namespace OrbitNet.Core.Indexing;

public sealed record SourceDocument(
    string Repo,
    string Path, // doküman köküne göre göreli
    string Url,
    string Title,
    string Markdown,
    string CommitSha,
    string? Description,
    string? Product,
    string? Version
);
