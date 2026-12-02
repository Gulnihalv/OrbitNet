namespace OrbitNet.Core.Rag;

public interface IRagPipeline
{
    IAsyncEnumerable<RagEvent> AskAsync(RagQuery query, CancellationToken ct);
}
