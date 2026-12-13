namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class QuizAttempt
{
    public Guid Id { get; set; }
    public Guid QuizId { get; set; }
    public Guid? UserId { get; set; }
    public int Score { get; set; }

    /// <summary>Son soru cevaplanana kadar boştur; <see cref="Score"/> de o zaman yazılır.</summary>
    public DateTimeOffset? CompletedAt { get; set; }
}
