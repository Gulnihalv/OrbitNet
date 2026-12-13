namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class XpEvent
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public required string Type { get; set; }
    public int Points { get; set; }
    public string? RefId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
