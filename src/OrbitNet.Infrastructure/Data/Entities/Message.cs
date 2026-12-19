namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class Message
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public required string Role { get; set; }
    public required string Content { get; set; }
    public string? RewrittenQuery { get; set; }

    /// <summary>
    /// Asistan mesajı için: false ise akış delta'lardan sonra koptu. Tamamlanmamış cevaplar
    /// RAG servisine giden geçmişe girmez.
    /// </summary>
    public bool IsComplete { get; set; } = true;

    /// <summary>Yalnızca tamamlanmış asistan mesajlarında dolu (bütçe sigortası günlük toplamı buradan).</summary>
    public int? InputTokens { get; set; }

    public int? OutputTokens { get; set; }
    public long? LatencyMs { get; set; }

    /// <summary>RAG servisinin raporladığı deney koşulu; sahte modda boş.</summary>
    public string? RagCondition { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
