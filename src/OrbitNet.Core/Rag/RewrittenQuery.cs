namespace OrbitNet.Core.Rag;

/// <summary>Birden çok arama sorgusu taşıyabilir (koşul A+B için).</summary>
public sealed record RewrittenQuery(string Original, IReadOnlyList<string> SearchQueries);
