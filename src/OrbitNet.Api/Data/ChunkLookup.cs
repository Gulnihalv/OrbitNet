using Microsoft.EntityFrameworkCore;
using OrbitNet.Infrastructure.Data;

namespace OrbitNet.Api.Data;

internal static class ChunkLookup
{
    /// <summary>
    /// RAG arayüzleri yalnızca chunk_id taşır; yabancı anahtar için indeks sürümünü bulur.
    /// Etkin sürüm varsa o, yoksa en yeni sürüm seçilir.
    /// </summary>
    public static async Task<Dictionary<string, int>> FindIndexVersionsAsync(
        this OrbitNetDbContext db, IReadOnlyCollection<string> chunkIds, CancellationToken ct)
    {
        var rows = await db.Chunks
            .Where(c => chunkIds.Contains(c.ChunkId))
            .Join(db.IndexVersions, c => c.IndexVersion, v => v.Id, (c, v) => new { c.ChunkId, v.Id, v.IsActive })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.ChunkId, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(r => r.IsActive).ThenByDescending(r => r.Id).First().Id,
                StringComparer.Ordinal);
    }
}
