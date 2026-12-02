namespace OrbitNet.Core.Rag;

public interface IQueryRewriter
{
    Task<RewrittenQuery> RewriteAsync(RagQuery query, CancellationToken ct);
}
