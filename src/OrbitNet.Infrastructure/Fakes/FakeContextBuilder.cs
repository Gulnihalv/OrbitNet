using System.Text;
using OrbitNet.Core.Rag;

namespace OrbitNet.Infrastructure.Fakes;

public sealed class FakeContextBuilder : IContextBuilder
{
    private const int SnippetLength = 160;

    public BuiltContext Build(IReadOnlyList<RetrievedChunk> chunks)
    {
        var text = new StringBuilder();
        var citations = new List<Citation>(chunks.Count);

        for (var i = 0; i < chunks.Count; i++)
        {
            var n = i + 1;
            var chunk = chunks[i];
            text.Append('[').Append(n).Append("] ").AppendLine(chunk.HeadingPath).AppendLine(chunk.Content).AppendLine();
            citations.Add(new Citation(n, chunk.ChunkId, chunk.Title, chunk.HeadingPath, chunk.Url, Snippet(chunk.Content)));
        }

        return new BuiltContext(text.ToString().TrimEnd(), citations);
    }

    private static string Snippet(string content) =>
        content.Length <= SnippetLength ? content : content[..SnippetLength].TrimEnd() + "…";
}
