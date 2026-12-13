using OrbitNet.Core.Rag;

namespace OrbitNet.Core.Tests;

public class RagPipelineTests
{
    private static readonly RagQuery Query = new("DbContext nedir?", [], "10", null, "beginner");

    private static readonly RetrievedChunk Chunk = new("0123456789abcdef0123456789abcdef", "Başlık", "A > B", "https://learn.microsoft.com/x", "içerik", 0.9);

    private static async Task<List<RagEvent>> Run(IReadOnlyList<RetrievedChunk> retrieved)
    {
        var pipeline = new RagPipeline(
            new StubRewriter(), new StubRetriever(retrieved), new StubReranker(), new StubContextBuilder(), new StubGenerator());

        var events = new List<RagEvent>();
        await foreach (var e in pipeline.AskAsync(Query, CancellationToken.None))
        {
            events.Add(e);
        }

        return events;
    }

    [Fact]
    public async Task Emits_Citations_Then_Deltas_Then_Done()
    {
        var events = await Run([Chunk]);

        Assert.Collection(events,
            e => Assert.IsType<CitationsEvent>(e),
            e => Assert.Equal("Mer", Assert.IsType<DeltaEvent>(e).Text),
            e => Assert.Equal("haba", Assert.IsType<DeltaEvent>(e).Text),
            e => Assert.IsType<DoneEvent>(e));
    }

    [Fact]
    public async Task EmptyRetrieval_Emits_Refusal_Then_Done()
    {
        var events = await Run([]);

        Assert.Collection(events,
            e => Assert.Equal(RagPipeline.NoResultsReason, Assert.IsType<RefusalEvent>(e).Reason),
            e => Assert.IsType<DoneEvent>(e));
    }

    private sealed class StubRewriter : IQueryRewriter
    {
        public Task<RewrittenQuery> RewriteAsync(RagQuery query, CancellationToken ct) =>
            Task.FromResult(new RewrittenQuery(query.Question, [query.Question]));
    }

    private sealed class StubRetriever(IReadOnlyList<RetrievedChunk> result) : IRetriever
    {
        public Task<IReadOnlyList<RetrievedChunk>> RetrieveAsync(RewrittenQuery query, RetrievalOptions options, CancellationToken ct) =>
            Task.FromResult(result);
    }

    private sealed class StubReranker : IReranker
    {
        public Task<IReadOnlyList<RetrievedChunk>> RerankAsync(string question, IReadOnlyList<RetrievedChunk> chunks, int topN, CancellationToken ct) =>
            Task.FromResult(chunks);
    }

    private sealed class StubContextBuilder : IContextBuilder
    {
        public BuiltContext Build(IReadOnlyList<RetrievedChunk> chunks) =>
            new("ctx", [new Citation(1, chunks[0].ChunkId, chunks[0].Title, chunks[0].HeadingPath, chunks[0].Url, "s")]);
    }

    private sealed class StubGenerator : IAnswerGenerator
    {
        public async IAsyncEnumerable<string> GenerateAsync(RagQuery query, BuiltContext context, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
        {
            yield return "Mer";
            await Task.Yield();
            yield return "haba";
        }
    }
}
