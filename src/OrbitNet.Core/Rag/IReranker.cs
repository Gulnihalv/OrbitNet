namespace OrbitNet.Core.Rag;

public interface IReranker
{
    Task<IReadOnlyList<RetrievedChunk>> RerankAsync(string question, IReadOnlyList<RetrievedChunk> chunks, int topN, CancellationToken ct);
}
