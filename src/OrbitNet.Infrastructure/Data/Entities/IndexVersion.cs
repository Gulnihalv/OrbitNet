using System.Text.Json;

namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class IndexVersion
{
    public int Id { get; set; }
    public JsonElement Strategy { get; set; }
    public required string EmbeddingModel { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public bool IsActive { get; set; }
}
