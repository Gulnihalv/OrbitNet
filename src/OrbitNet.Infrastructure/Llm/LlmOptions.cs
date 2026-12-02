namespace OrbitNet.Infrastructure.Llm;

public enum LlmProvider
{
    Ollama,
    Anthropic,
}

/// <summary><c>Llm</c> yapılandırma bölümü. <see cref="ApiKey"/> yalnızca user-secrets / ortam değişkeninden gelir.</summary>
public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    public LlmProvider Provider { get; set; } = LlmProvider.Ollama;

    /// <summary>Model adı (örn. Ollama'da çekilen model ya da Claude Haiku model kimliği).</summary>
    public string Model { get; set; } = "";

    /// <summary>Ollama için sunucu adresi; Anthropic için isteğe bağlı taban adres.</summary>
    public string? Endpoint { get; set; }

    /// <summary>Yalnızca Anthropic için. Repoya girmez.</summary>
    public string? ApiKey { get; set; }
}
