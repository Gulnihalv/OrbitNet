using OrbitNet.Core.Rag;
using OrbitNet.Infrastructure.Rag.Remote;

namespace OrbitNet.Infrastructure.Rag;

/// <summary><c>Rag</c> yapılandırma bölümü.</summary>
public sealed class RagOptions
{
    public const string SectionName = "Rag";

    /// <summary><c>Fake</c>: yerel sahte adımlar. <c>Remote</c>: Python RAG servisi.</summary>
    public RagMode Mode { get; set; } = RagMode.Fake;

    /// <summary>Yalnızca <see cref="RagMode.Remote"/> modunda kullanılır.</summary>
    public RemoteRagOptions Remote { get; set; } = new();

    /// <summary>Her adım için seçilen implementasyonun adı.</summary>
    public RagStepOptions Steps { get; set; } = new();

    /// <summary>Adımlar arasında geçirilen sabit sayılar.</summary>
    public RagPipelineOptions Pipeline { get; set; } = new();
}

/// <summary>Adım adı → implementasyon adı. Geçerli adlar <see cref="RagStepCatalog"/> içinde tanımlıdır.</summary>
public sealed class RagStepOptions
{
    public string? QueryRewriter { get; set; }
    public string? Retriever { get; set; }
    public string? Reranker { get; set; }
    public string? ContextBuilder { get; set; }
    public string? AnswerGenerator { get; set; }
    public string? QuizGenerator { get; set; }
}

public enum RagMode
{
    Fake,
    Remote,
}
