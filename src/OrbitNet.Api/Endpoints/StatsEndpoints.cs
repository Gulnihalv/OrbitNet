using Microsoft.EntityFrameworkCore;
using OrbitNet.Api.Contracts;
using OrbitNet.Infrastructure.Data;

namespace OrbitNet.Api.Endpoints;

public static class StatsEndpoints
{
    public static IEndpointRouteBuilder MapStatsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/stats").WithTags("Stats");
        group.MapGet("", GetAsync).WithName("GetStats").Produces<StatsResponse>();
        return app;
    }

    private static async Task<IResult> GetAsync(OrbitNetDbContext db, CancellationToken ct)
    {
        var active = await db.IndexVersions.AsNoTracking()
            .Where(v => v.IsActive)
            .OrderByDescending(v => v.Id)
            .FirstOrDefaultAsync(ct);

        var documents = 0;
        var chunks = 0;
        if (active is not null)
        {
            var activeChunks = db.Chunks.Where(c => c.IndexVersion == active.Id);
            chunks = await activeChunks.CountAsync(ct);
            documents = await activeChunks.Select(c => c.DocumentId).Distinct().CountAsync(ct);
        }

        var latest = await db.EvalRuns
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Select(r => new EvalRunStats(
                r.IndexVersion, r.Condition, r.Split, r.RecallAt5, r.Mrr, r.NdcgAt10,
                r.Groundedness, r.AnswerCorrectness, r.CostUsd, r.LatencyMs, r.CreatedAt))
            .FirstOrDefaultAsync(ct);

        return TypedResults.Ok(new StatsResponse(
            new IndexStats(active?.Id, active?.EmbeddingModel, documents, chunks), latest));
    }
}
