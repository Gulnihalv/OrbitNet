namespace OrbitNet.Core.Rag;

public interface IRetriever
{
    Task<IReadOnlyList<RetrievedChunk>> RetrieveAsync(RewrittenQuery query, RetrievalOptions options, CancellationToken ct);
}
