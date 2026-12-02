namespace OrbitNet.Core.Rag;

public sealed record BuiltContext(string Text, IReadOnlyList<Citation> Citations);
