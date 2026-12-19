namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class RateLimitEvent
{
    public long Id { get; set; }
    public required string IpHash { get; set; }
    public Guid? UserId { get; set; }

    /// <summary>Girişsiz isteklerde imzalı çerezdeki kimlik; girişli isteklerde null.</summary>
    public Guid? AnonId { get; set; }

    public required string Kind { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
