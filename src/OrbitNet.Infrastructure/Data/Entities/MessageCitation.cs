namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class MessageCitation
{
    public Guid MessageId { get; set; }
    public int IndexVersion { get; set; }
    public required string ChunkId { get; set; }
    public int Rank { get; set; }
    public double Score { get; set; }
}
