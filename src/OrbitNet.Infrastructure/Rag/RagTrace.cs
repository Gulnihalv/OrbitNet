using OrbitNet.Core.Rag;

namespace OrbitNet.Infrastructure.Rag;

/// <summary>
/// Olay akışında yer almayan ama veritabanına yazılan ara değerler (istek başına).
/// Adımların davranışını değiştirmez; yalnızca çıktılarını not eder.
/// </summary>
public sealed class RagTrace
{
    public string? RewrittenQuery { get; internal set; }

    /// <summary>Uzak servisin raporladığı deney koşulu (yalnızca Remote modda).</summary>
    public string? Condition { get; internal set; }

    public int InputTokens { get; internal set; }
    public int OutputTokens { get; internal set; }
    public long LatencyMs { get; internal set; }

    /// <summary>Sıralama adımından çıkan parçaların skorları (chunk_id → skor).</summary>
    public Dictionary<string, double> Scores { get; } = new(StringComparer.Ordinal);
}

internal sealed class TracingQueryRewriter(IQueryRewriter inner, RagTrace trace) : IQueryRewriter
{
    public async Task<RewrittenQuery> RewriteAsync(RagQuery query, CancellationToken ct)
    {
        var result = await inner.RewriteAsync(query, ct);
        trace.RewrittenQuery = string.Join('\n', result.SearchQueries);
        return result;
    }
}

internal sealed class TracingReranker(IReranker inner, RagTrace trace) : IReranker
{
    public async Task<IReadOnlyList<RetrievedChunk>> RerankAsync(
        string question, IReadOnlyList<RetrievedChunk> chunks, int topN, CancellationToken ct)
    {
        var result = await inner.RerankAsync(question, chunks, topN, ct);
        foreach (var chunk in result)
        {
            trace.Scores[chunk.ChunkId] = chunk.Score;
        }

        return result;
    }
}
