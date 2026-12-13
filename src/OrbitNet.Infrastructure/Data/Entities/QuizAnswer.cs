namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class QuizAnswer
{
    public Guid AttemptId { get; set; }
    public Guid QuestionId { get; set; }
    public int SelectedIndex { get; set; }
    public bool IsCorrect { get; set; }
    public DateTimeOffset AnsweredAt { get; set; }
}
