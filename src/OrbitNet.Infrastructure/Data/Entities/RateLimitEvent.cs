namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class RateLimitEvent
{
    public long Id { get; set; }
    public required string IpHash { get; set; }
    public Guid? UserId { get; set; }
    public required string Kind { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
