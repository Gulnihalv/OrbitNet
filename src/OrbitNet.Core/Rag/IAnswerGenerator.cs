namespace OrbitNet.Core.Rag;

public interface IAnswerGenerator
{
    IAsyncEnumerable<string> GenerateAsync(RagQuery query, BuiltContext context, CancellationToken ct);
}
