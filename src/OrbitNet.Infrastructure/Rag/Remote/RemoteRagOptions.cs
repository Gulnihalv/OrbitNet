namespace OrbitNet.Infrastructure.Rag.Remote;

/// <summary><c>Rag:Remote</c> yapılandırma bölümü: Python RAG servisine bağlantı.</summary>
public sealed class RemoteRagOptions
{
    public const string SectionName = "Rag:Remote";

    public string BaseUrl { get; set; } = "http://localhost:8001";

    /// <summary>Cevap akışında: yanıt başlığı ve ardışık iki olay arasında beklenebilecek en uzun süre.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Quiz üretimi tek yanıtta döndüğü için daha uzun bekler.</summary>
    public TimeSpan QuizTimeout { get; set; } = TimeSpan.FromSeconds(90);

    /// <summary><c>/health</c> denetimi için.</summary>
    public TimeSpan HealthTimeout { get; set; } = TimeSpan.FromSeconds(3);
}
