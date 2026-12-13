using System.Text.Json;

namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class QuizAttempt
{
    public Guid Id { get; set; }
    public Guid QuizId { get; set; }
    public Guid? UserId { get; set; }
    public JsonElement Answers { get; set; }
    public int Score { get; set; }
    public DateTimeOffset CompletedAt { get; set; }
}
