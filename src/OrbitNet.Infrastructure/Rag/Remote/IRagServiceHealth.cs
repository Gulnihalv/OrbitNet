namespace OrbitNet.Infrastructure.Rag.Remote;

/// <summary>Python RAG servisinin ulaşılabilirliği; <c>/health</c> ucu Remote modda kullanır.</summary>
public interface IRagServiceHealth
{
    Task<bool> IsHealthyAsync(CancellationToken ct);
}
