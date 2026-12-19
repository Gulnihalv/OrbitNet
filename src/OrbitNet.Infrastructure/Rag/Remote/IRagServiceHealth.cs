namespace OrbitNet.Infrastructure.Rag.Remote;

/// <summary>Python servisinin <c>GET /health</c> sonucu. <paramref name="ChunksSha256"/>: servisin yüklediği chunks.jsonl'in SHA-256'sı (küçük harf hex).</summary>
public sealed record RagServiceStatus(bool Reachable, string? ChunksSha256);

/// <summary>Python RAG servisinin durumu; <c>/health</c> ucu Remote modda kullanır.</summary>
public interface IRagServiceHealth
{
    Task<RagServiceStatus> CheckAsync(CancellationToken ct);
}
