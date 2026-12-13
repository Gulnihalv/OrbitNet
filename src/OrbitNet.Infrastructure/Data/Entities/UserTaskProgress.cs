namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class UserTaskProgress
{
    public Guid UserId { get; set; }
    public int ChapterId { get; set; }
    public required string TaskKey { get; set; }

    /// <summary><c>in_progress</c> ya da <c>completed</c>.</summary>
    public required string Status { get; set; }

    public int HintsUsed { get; set; }
    public bool SolutionRevealed { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
