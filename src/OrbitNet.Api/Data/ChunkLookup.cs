using Microsoft.EntityFrameworkCore;
using OrbitNet.Infrastructure.Data;

namespace OrbitNet.Api.Data;

internal static class ChunkLookup
{
    /// <summary>
    /// RAG arayüzleri yalnızca chunk_id taşır; yabancı anahtar için indeks sürümünü bulur.
    /// <paramref name="activeOnly"/> true ise yalnızca etkin sürümde aranır (Remote mod: eski sürüme geri düşülmez).
    /// Değilse etkin sürüm varsa o, yoksa en yeni sürüm seçilir.
    /// </summary>
    public static async Task<Dictionary<string, int>> FindIndexVersionsAsync(
        this OrbitNetDbContext db, IReadOnlyCollection<string> chunkIds, bool activeOnly, CancellationToken ct)
    {
        var rows = await db.Chunks
            .Where(c => chunkIds.Contains(c.ChunkId))
            .Join(db.IndexVersions, c => c.IndexVersion, v => v.Id, (c, v) => new { c.ChunkId, v.Id, v.IsActive })
            .Where(r => !activeOnly || r.IsActive)
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.ChunkId, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(r => r.IsActive).ThenByDescending(r => r.Id).First().Id,
                StringComparer.Ordinal);
    }
}
