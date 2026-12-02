namespace OrbitNet.Core.Rag;

/// <summary>Adımlar arasında geçirilen sabit sayılar; mantık içermez.</summary>
public sealed record RagPipelineOptions(int RetrieveTopK = 20, int RerankTopN = 4);
