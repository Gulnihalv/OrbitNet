using OrbitNet.Core.Rag;

namespace OrbitNet.Infrastructure.Fakes;

public sealed class FakeRetriever : IRetriever
{
    public Task<IReadOnlyList<RetrievedChunk>> RetrieveAsync(
        RewrittenQuery query, RetrievalOptions options, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RetrievedChunk>>(FakeChunkStore.Chunks.Take(options.TopK).ToList());
}
