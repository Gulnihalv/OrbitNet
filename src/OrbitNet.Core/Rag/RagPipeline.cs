using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace OrbitNet.Core.Rag;

/// <summary>
/// Adımları sırayla çağıran ince yapıştırıcı. Mantık eklenmez.
/// </summary>
public sealed class RagPipeline(
    IQueryRewriter rewriter,
    IRetriever retriever,
    IReranker reranker,
    IContextBuilder contextBuilder,
    IAnswerGenerator generator,
    RagPipelineOptions? options = null) : IRagPipeline
{
    public const string NoResultsReason = "no_results";

    private readonly RagPipelineOptions _options = options ?? new RagPipelineOptions();

    public async IAsyncEnumerable<RagEvent> AskAsync(
        RagQuery query,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();

        var rewritten = await rewriter.RewriteAsync(query, ct);
        var retrieved = await retriever.RetrieveAsync(
            rewritten,
            new RetrievalOptions(_options.RetrieveTopK, query.Version, query.ChapterSlug, null),
            ct);

        if (retrieved.Count == 0)
        {
            yield return new RefusalEvent(NoResultsReason);
            yield return new DoneEvent(0, 0, stopwatch.ElapsedMilliseconds);
            yield break;
        }

        var reranked = await reranker.RerankAsync(query.Question, retrieved, _options.RerankTopN, ct);
        var context = contextBuilder.Build(reranked);

        yield return new CitationsEvent(context.Citations);

        await foreach (var piece in generator.GenerateAsync(query, context, ct))
        {
            yield return new DeltaEvent(piece);
        }

        // Token sayıları bu aşamada bilinmiyor; gerçek sayım üretici adım gelince bağlanacak.
        yield return new DoneEvent(0, 0, stopwatch.ElapsedMilliseconds);
    }
}
