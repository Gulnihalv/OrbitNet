using OrbitNet.Core.Rag;

namespace OrbitNet.Infrastructure.Fakes;

public sealed class FakeQueryRewriter : IQueryRewriter
{
    public Task<RewrittenQuery> RewriteAsync(RagQuery query, CancellationToken ct) =>
        Task.FromResult(new RewrittenQuery(query.Question, [query.Question]));
}
