using System.Runtime.CompilerServices;
using OrbitNet.Core.Rag;

namespace OrbitNet.Infrastructure.Rag.Remote;

/// <summary>
/// <see cref="RagPipeline"/> yerine Python servisini çağıran ince adaptör. Mantık içermez:
/// Python olaylarını mevcut <see cref="RagEvent"/> türlerine eşler, ara değerleri <see cref="RagTrace"/>'e yazar.
/// </summary>
internal sealed class RemoteRagPipeline(RemoteRagClient client, RagTrace trace) : IRagPipeline
{
    /// <summary>Servis sözleşmesi: en fazla bu kadar geçmiş mesajı gönderilir.</summary>
    internal const int MaxHistory = 6;

    public async IAsyncEnumerable<RagEvent> AskAsync(RagQuery query, [EnumeratorCancellation] CancellationToken ct)
    {
        var history = query.History
            .TakeLast(MaxHistory)
            .Select(t => new RemoteHistoryItem(t.Role, t.Content))
            .ToList();
        var request = new RemoteAnswerRequest(query.Question, history, query.ChapterSlug);

        await foreach (var remote in client.AnswerAsync(request, ct))
        {
            switch (remote)
            {
                case RemoteMetaEvent e:
                    trace.RewrittenQuery = e.Data.RewrittenQuery;
                    trace.Condition = e.Data.Condition;
                    break;
                case RemoteCitationsEvent e:
                    yield return new CitationsEvent([.. (e.Data.Items ?? [])
                        .Select(c => new Citation(c.N, c.ChunkId, c.Title, c.HeadingPath, c.Url, c.Quote))]);
                    break;
                case RemoteDeltaEvent e:
                    yield return new DeltaEvent(e.Data.Text);
                    break;
                case RemoteRefusalEvent e:
                    yield return new RefusalEvent(e.Data.Reason);
                    break;
                case RemoteDoneEvent e:
                    var input = e.Data.Usage?.InputTokens ?? 0;
                    var output = e.Data.Usage?.OutputTokens ?? 0;
                    trace.InputTokens = input;
                    trace.OutputTokens = output;
                    trace.LatencyMs = e.Data.LatencyMs;
                    yield return new DoneEvent(input, output, e.Data.LatencyMs);
                    break;
            }
        }
    }
}
