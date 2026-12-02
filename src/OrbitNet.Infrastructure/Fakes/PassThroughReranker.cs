using OrbitNet.Core.Rag;

namespace OrbitNet.Infrastructure.Fakes;

public sealed class PassThroughReranker : IReranker
{
    public Task<IReadOnlyList<RetrievedChunk>> RerankAsync(
        string question, IReadOnlyList<RetrievedChunk> chunks, int topN, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RetrievedChunk>>(chunks.Take(topN).ToList());
}
