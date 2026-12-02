namespace OrbitNet.Core.Indexing;

public interface IChunker
{
    IEnumerable<ChunkDraft> Chunk(SourceDocument document);
}
