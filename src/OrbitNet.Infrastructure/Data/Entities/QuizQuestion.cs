using System.Text.Json;

namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class QuizQuestion
{
    public Guid Id { get; set; }
    public Guid QuizId { get; set; }
    public required string Question { get; set; }
    public JsonElement Options { get; set; }
    public int CorrectIndex { get; set; }
    public required string Explanation { get; set; }
    public required string SourceQuote { get; set; }
    public int IndexVersion { get; set; }
    public required string ChunkId { get; set; }
}
