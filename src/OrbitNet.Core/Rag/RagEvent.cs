namespace OrbitNet.Core.Rag;

public abstract record RagEvent;

public sealed record CitationsEvent(IReadOnlyList<Citation> Citations) : RagEvent;

public sealed record DeltaEvent(string Text) : RagEvent;

public sealed record DoneEvent(int InputTokens, int OutputTokens, long LatencyMs) : RagEvent;

public sealed record RefusalEvent(string Reason) : RagEvent;
