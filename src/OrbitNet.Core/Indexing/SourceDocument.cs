namespace OrbitNet.Core.Indexing;

public sealed record SourceDocument(
    string Repo,
    string Path,
    string Url,
    string Title,
    string RawMarkdown,
    string CommitSha);
