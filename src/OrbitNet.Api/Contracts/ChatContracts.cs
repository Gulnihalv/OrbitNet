using OrbitNet.Core.Rag;

namespace OrbitNet.Api.Contracts;

/// <summary><c>ChapterId</c> bölümün slug'ıdır. <c>Level</c> MVP'de yok sayılır.</summary>
public sealed record ChatRequest(
    string? Message,
    Guid? ConversationId = null,
    string? ChapterId = null,
    string? Version = null,
    string? Level = null);

public sealed record ChatMetaData(Guid ConversationId, Guid MessageId);

public sealed record ChatDeltaData(string Text);

public sealed record ChatRefusalData(string Reason);

public sealed record ChatUsage(int InputTokens, int OutputTokens);

public sealed record ChatDoneData(ChatUsage Usage, long LatencyMs);

public sealed record ChatErrorData(string Code, string Message);

public sealed record ConversationResponse(
    Guid Id, string? ChapterId, DateTimeOffset CreatedAt, IReadOnlyList<MessageResponse> Messages);

/// <summary><c>Title</c> ilk kullanıcı mesajının başıdır.</summary>
public sealed record ConversationSummary(
    Guid Id, string? ChapterId, string Title, DateTimeOffset CreatedAt, DateTimeOffset LastMessageAt);

/// <summary><c>IsComplete</c> false ise cevap akışı yarıda kesildi.</summary>
public sealed record MessageResponse(
    Guid Id, string Role, string Content, DateTimeOffset CreatedAt, bool IsComplete, IReadOnlyList<Citation> Citations);
