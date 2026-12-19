namespace OrbitNet.Infrastructure.Rag.Remote;

/// <summary>Python RAG servisine ulaşılamadı, zaman aşımı oldu ya da sözleşmeye uymayan yanıt geldi.</summary>
public sealed class RemoteRagException : Exception
{
    public RemoteRagException()
    {
    }

    public RemoteRagException(string message)
        : base(message)
    {
    }

    public RemoteRagException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
