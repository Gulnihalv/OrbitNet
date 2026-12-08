namespace OrbitNet.Core.Indexing;

public interface IDocumentSource
{
    IAsyncEnumerable<SourceDocument> ReadAsync(CancellationToken ct = default);
}
