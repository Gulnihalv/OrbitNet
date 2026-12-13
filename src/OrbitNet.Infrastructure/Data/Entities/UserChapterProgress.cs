namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class UserChapterProgress
{
    public Guid UserId { get; set; }
    public int ChapterId { get; set; }
    public required string Status { get; set; }
    public int BestScore { get; set; }
    public int CommunicationLevel { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
