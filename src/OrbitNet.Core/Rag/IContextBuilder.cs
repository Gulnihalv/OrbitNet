namespace OrbitNet.Core.Rag;

public interface IContextBuilder
{
    BuiltContext Build(IReadOnlyList<RetrievedChunk> chunks);
}
