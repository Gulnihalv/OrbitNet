using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace OrbitNet.Infrastructure.Rag.Remote;

/// <summary>
/// Python RAG servisinin HTTP istemcisi (typed HttpClient). Yalnızca taşıma ve ayrıştırma yapar;
/// RAG mantığı servistedir. Tüm hatalar <see cref="RemoteRagException"/> olarak çıkar.
/// </summary>
internal sealed partial class RemoteRagClient : IRagServiceHealth
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly RemoteRagOptions _options;
    private readonly ILogger<RemoteRagClient> _logger;

    public RemoteRagClient(HttpClient http, IOptions<RagOptions> options, ILogger<RemoteRagClient> logger)
    {
        _http = http;
        _options = options.Value.Remote;
        _logger = logger;
    }

    /// <summary>
    /// <c>POST /answer</c> akışını okur. Akış <c>done</c> ya da <c>error</c> olmadan biterse hata fırlatır.
    /// Zaman aşımı yanıt başlığı ve her olay için ayrı ayrı uygulanır.
    /// </summary>
    public async IAsyncEnumerable<RemoteEvent> AnswerAsync(
        RemoteAnswerRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        using var message = new HttpRequestMessage(HttpMethod.Post, "answer") { Content = JsonContent.Create(request, options: Json) };
        message.Headers.Accept.ParseAdd("text/event-stream");

        HttpResponseMessage response;
        try
        {
            timeout.CancelAfter(_options.Timeout);
            response = await _http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        }
        catch (Exception ex) when (IsTransportFailure(ex, ct))
        {
            throw Wrap(ex, "Python servisine bağlanılamadı.");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new RemoteRagException($"Python servisi {(int)response.StatusCode} döndürdü.");
            }

            Stream stream;
            try
            {
                stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            }
            catch (Exception ex) when (IsTransportFailure(ex, ct))
            {
                throw Wrap(ex, "Python akışı açılamadı.");
            }

            await using var _ = stream;
            await using var items = SseParser.Create(stream).EnumerateAsync(timeout.Token).GetAsyncEnumerator(timeout.Token);
            var finished = false;
            while (true)
            {
                SseItem<string> item;
                try
                {
                    timeout.CancelAfter(_options.Timeout);
                    if (!await items.MoveNextAsync())
                    {
                        break;
                    }

                    item = items.Current;
                    timeout.CancelAfter(Timeout.InfiniteTimeSpan);
                }
                catch (Exception ex) when (IsTransportFailure(ex, ct))
                {
                    throw Wrap(ex, "Python akışı koptu.");
                }

                var parsed = Parse(item);
                if (parsed.Error is { } error)
                {
                    LogServiceError(_logger, error);
                    throw new RemoteRagException("Python servisi hata bildirdi.");
                }

                if (parsed.Event is { } e)
                {
                    finished = e is RemoteDoneEvent;
                    yield return e;
                    if (finished)
                    {
                        yield break;
                    }
                }
            }

            if (!finished)
            {
                throw new RemoteRagException("Python akışı 'done' olayı olmadan sona erdi.");
            }
        }
    }

    /// <summary><c>POST /quiz</c>.</summary>
    public async Task<RemoteQuizResponse> QuizAsync(RemoteQuizRequest request, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(_options.QuizTimeout);
        try
        {
            using var response = await _http.PostAsJsonAsync("quiz", request, Json, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                throw new RemoteRagException($"Python servisi {(int)response.StatusCode} döndürdü.");
            }

            return await response.Content.ReadFromJsonAsync<RemoteQuizResponse>(Json, timeout.Token)
                ?? throw new RemoteRagException("Python quiz yanıtı boş.");
        }
        catch (Exception ex) when (IsTransportFailure(ex, ct) || ex is JsonException)
        {
            throw Wrap(ex, "Python quiz yanıtı alınamadı.");
        }
    }

    /// <summary><c>GET /health</c>: 200 dönerse ulaşılabilir; gövdedeki <c>chunksSha256</c> okunur (yoksa null).</summary>
    public async Task<RagServiceStatus> CheckAsync(CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(_options.HealthTimeout);
        try
        {
            using var response = await _http.GetAsync("health", timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                return new RagServiceStatus(false, null);
            }

            try
            {
                var body = await response.Content.ReadFromJsonAsync<RemoteHealth>(Json, timeout.Token);
                return new RagServiceStatus(true, body?.ChunksSha256);
            }
            catch (JsonException)
            {
                return new RagServiceStatus(true, null);
            }
        }
        catch (Exception ex) when (IsTransportFailure(ex, ct))
        {
            LogHealthFailed(_logger, ex);
            return new RagServiceStatus(false, null);
        }
    }

    private (RemoteEvent? Event, string? Error) Parse(SseItem<string> item)
    {
        try
        {
            switch (item.EventType)
            {
                case "meta":
                    return (new RemoteMetaEvent(Read<RemoteMeta>(item)), null);
                case "citations":
                    return (new RemoteCitationsEvent(Read<RemoteCitations>(item)), null);
                case "delta":
                    return (new RemoteDeltaEvent(Read<RemoteDelta>(item)), null);
                case "refusal":
                    return (new RemoteRefusalEvent(Read<RemoteRefusal>(item)), null);
                case "done":
                    return (new RemoteDoneEvent(Read<RemoteDone>(item)), null);
                case "error":
                    return (null, Read<RemoteError>(item).Message ?? "(iletisiz)");
                default:
                    LogUnknownEvent(_logger, item.EventType);
                    return (null, null);
            }
        }
        catch (JsonException ex)
        {
            throw new RemoteRagException($"'{item.EventType}' olayı sözleşmeye uymuyor.", ex);
        }
    }

    private static T Read<T>(SseItem<string> item) =>
        JsonSerializer.Deserialize<T>(item.Data, Json) ?? throw new JsonException("Boş olay verisi.");

    private static bool IsTransportFailure(Exception ex, CancellationToken caller) =>
        !caller.IsCancellationRequested && ex is HttpRequestException or OperationCanceledException or IOException;

    // Çağıranın iptali IsTransportFailure ile zaten dışlanır; buraya yalnızca taşıma hataları ve zaman aşımı gelir.
    private static RemoteRagException Wrap(Exception ex, string message) =>
        new(ex is OperationCanceledException ? $"{message} (zaman aşımı)" : message, ex);

    [LoggerMessage(Level = LogLevel.Error, Message = "Python RAG servisi hata olayı gönderdi: {Message}")]
    private static partial void LogServiceError(ILogger logger, string message);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Bilinmeyen Python olayı yok sayıldı: {EventType}")]
    private static partial void LogUnknownEvent(ILogger logger, string eventType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Python RAG servisi sağlık denetimi başarısız.")]
    private static partial void LogHealthFailed(ILogger logger, Exception exception);
}
