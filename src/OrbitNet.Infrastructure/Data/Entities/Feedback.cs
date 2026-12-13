namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class Feedback
{
    public long Id { get; set; }
    public Guid MessageId { get; set; }
    public int Rating { get; set; }
    public string? Reason { get; set; }
    public string? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
