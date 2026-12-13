namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class Quiz
{
    public Guid Id { get; set; }

    /// <summary>1. bölümde giriş yapmadan quiz çözülebildiği için boş olabilir.</summary>
    public Guid? UserId { get; set; }

    public int ChapterId { get; set; }
    public List<string> SourceChunkIds { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
}
