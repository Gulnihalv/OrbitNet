using System.Text.Json;

namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class EvalRun
{
    public long Id { get; set; }
    public int IndexVersion { get; set; }
    public required string Condition { get; set; }
    public required string Split { get; set; }
    public JsonElement Config { get; set; }
    public double? RecallAt5 { get; set; }
    public double? Mrr { get; set; }
    public double? NdcgAt10 { get; set; }
    public double? Groundedness { get; set; }
    public double? AnswerCorrectness { get; set; }
    public decimal? CostUsd { get; set; }
    public long? LatencyMs { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
