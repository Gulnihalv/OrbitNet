namespace OrbitNet.Infrastructure.Rag.Remote;

// docs/rag-service-contract.md içindeki JSON gövdeleri (camelCase).

internal sealed record RemoteHistoryItem(string Role, string Content);

internal sealed record RemoteAnswerRequest(
    string Question, IReadOnlyList<RemoteHistoryItem> History, string? ChapterSlug);

internal sealed record RemoteMeta(string? RewrittenQuery, string? Condition);

internal sealed record RemoteCitationItem(
    int N, string ChunkId, string Url, string Title, string HeadingPath, string Quote);

internal sealed record RemoteCitations(IReadOnlyList<RemoteCitationItem>? Items);

internal sealed record RemoteDelta(string Text);

internal sealed record RemoteRefusal(string Reason);

internal sealed record RemoteUsage(int InputTokens, int OutputTokens);

internal sealed record RemoteDone(RemoteUsage? Usage, long LatencyMs);

internal sealed record RemoteHealth(string? ChunksSha256);

internal sealed record RemoteError(string? Message);

internal sealed record RemoteQuizSource(string Url, string Anchor);

internal sealed record RemoteQuizRequest(string ChapterSlug, IReadOnlyList<RemoteQuizSource> Sources, int Count);

internal sealed record RemoteQuizQuestion(
    string? Question,
    IReadOnlyList<string>? Options,
    int CorrectIndex,
    string? Explanation,
    string? SourceQuote,
    string? ChunkId);

internal sealed record RemoteQuizResponse(IReadOnlyList<RemoteQuizQuestion>? Questions);

/// <summary>Python akışından okunan, türlenmiş bir olay.</summary>
internal abstract record RemoteEvent;

internal sealed record RemoteMetaEvent(RemoteMeta Data) : RemoteEvent;

internal sealed record RemoteCitationsEvent(RemoteCitations Data) : RemoteEvent;

internal sealed record RemoteDeltaEvent(RemoteDelta Data) : RemoteEvent;

internal sealed record RemoteRefusalEvent(RemoteRefusal Data) : RemoteEvent;

internal sealed record RemoteDoneEvent(RemoteDone Data) : RemoteEvent;
