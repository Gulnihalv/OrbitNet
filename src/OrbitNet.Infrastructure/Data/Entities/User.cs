namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class User
{
    public Guid Id { get; set; }
    public long GithubId { get; set; }
    public required string GithubLogin { get; set; }
    public string? AvatarUrl { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
