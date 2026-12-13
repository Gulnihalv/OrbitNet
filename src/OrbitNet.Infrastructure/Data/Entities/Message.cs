namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class Message
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public required string Role { get; set; }
    public required string Content { get; set; }
    public string? RewrittenQuery { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
