using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text;
using Anthropic.Exceptions;
using Microsoft.Extensions.Options;
using OrbitNet.Api.Contracts;
using OrbitNet.Api.Data;
using OrbitNet.Core.Rag;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;
using OrbitNet.Infrastructure.Rag;
using OrbitNet.Infrastructure.Rag.Remote;

namespace OrbitNet.Api.Chat;

/// <summary>RAG olaylarını SSE olaylarına çevirir ve asistan cevabını kaydeder.</summary>
internal sealed partial class ChatStream(
    IRagPipeline pipeline, OrbitNetDbContext db, RagTrace trace, IOptions<RagOptions> rag, ILogger<ChatStream> logger)
{
    public async IAsyncEnumerable<SseItem<object>> StreamAsync(
        RagQuery query, Message userMessage, Guid assistantMessageId, [EnumeratorCancellation] CancellationToken ct)
    {
        var answer = new StringBuilder();
        IReadOnlyList<Citation> citations = [];
        var saved = false;

        try
        {
            yield return Item("meta", new ChatMetaData(userMessage.ConversationId, assistantMessageId));

            await using var events = pipeline.AskAsync(query, ct).GetAsyncEnumerator(ct);
            while (true)
            {
                SseItem<object>? item = null;
                ChatErrorData? error = null;
                try
                {
                    if (!await events.MoveNextAsync())
                    {
                        break;
                    }

                    switch (events.Current)
                    {
                        case CitationsEvent e:
                            citations = e.Citations;
                            item = Item("citations", citations);
                            break;
                        case DeltaEvent e:
                            answer.Append(e.Text);
                            item = Item("delta", new ChatDeltaData(e.Text));
                            break;
                        case RefusalEvent e:
                            item = Item("refusal", new ChatRefusalData(e.Reason));
                            break;
                        case DoneEvent e:
                            // "done" gelen istemci hemen geri bildirim gönderebilsin diye önce kaydedilir.
                            await SaveAsync(userMessage, assistantMessageId, answer.ToString(), citations, e, ct);
                            saved = true;
                            item = Item("done", new ChatDoneData(new ChatUsage(e.InputTokens, e.OutputTokens), e.LatencyMs));
                            break;
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
#pragma warning disable CA1031 // Akış başladıktan sonra hata yalnızca "error" olayıyla bildirilebilir.
                catch (Exception ex)
#pragma warning restore CA1031
                {
                    LogStreamFailed(logger, ex);
                    error = ex switch
                    {
                        RemoteRagException => new ChatErrorData("rag_unavailable", "Dil servisine ulaşılamadı."),
                        HttpRequestException or AnthropicException =>
                            new ChatErrorData("llm_unavailable", "Dil modeline ulaşılamadı."),
                        _ => new ChatErrorData("internal_error", "Cevap üretilirken bir hata oluştu."),
                    };
                }

                if (error is not null)
                {
                    yield return Item("error", error);
                    break;
                }

                if (item is { } next)
                {
                    yield return next;
                }
            }
        }
        finally
        {
            // Bağlantı koptuysa ya da üretim yarıda kaldıysa o ana kadarki cevap saklanır.
            if (!saved && answer.Length > 0)
            {
                await SavePartialAsync(userMessage, assistantMessageId, answer.ToString(), citations);
            }
        }
    }

    private static SseItem<object> Item(string eventType, object data) => new(data, eventType);

    private async Task SavePartialAsync(
        Message userMessage, Guid assistantMessageId, string content, IReadOnlyList<Citation> citations)
    {
        try
        {
            await SaveAsync(userMessage, assistantMessageId, content, citations, null, CancellationToken.None);
        }
#pragma warning disable CA1031 // finally içinden fırlatmak asıl hatayı gizler.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogSaveFailed(logger, ex);
        }
    }

    private async Task SaveAsync(
        Message userMessage,
        Guid assistantMessageId,
        string content,
        IReadOnlyList<Citation> citations,
        DoneEvent? done,
        CancellationToken ct)
    {
        userMessage.RewrittenQuery = trace.RewrittenQuery;

        db.Messages.Add(new Message
        {
            Id = assistantMessageId,
            ConversationId = userMessage.ConversationId,
            Role = "assistant",
            Content = content,
            CreatedAt = DateTimeOffset.UtcNow,
            // Done olayı gelmeden kaydedilen cevap yarıda kalmıştır.
            IsComplete = done is not null,
            InputTokens = done?.InputTokens,
            OutputTokens = done?.OutputTokens,
            LatencyMs = done?.LatencyMs,
            RagCondition = trace.Condition,
        });

        var versions = await db.FindIndexVersionsAsync(
            [.. citations.Select(c => c.ChunkId)], rag.Value.Mode == RagMode.Remote, ct);
        foreach (var citation in citations.DistinctBy(c => c.ChunkId))
        {
            if (!versions.TryGetValue(citation.ChunkId, out var version))
            {
                LogMissingChunk(logger, citation.ChunkId);
                continue;
            }

            db.MessageCitations.Add(new MessageCitation
            {
                MessageId = assistantMessageId,
                IndexVersion = version,
                ChunkId = citation.ChunkId,
                Rank = citation.N,
                Score = trace.Scores.GetValueOrDefault(citation.ChunkId),
            });
        }

        await db.SaveChangesAsync(ct);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Sohbet akışı hata verdi.")]
    private static partial void LogStreamFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Yarım kalan cevap kaydedilemedi.")]
    private static partial void LogSaveFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Atıf yapılan parça veritabanında yok, atıf kaydedilmedi: {ChunkId}")]
    private static partial void LogMissingChunk(ILogger logger, string chunkId);
}
