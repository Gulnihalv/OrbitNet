using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Infrastructure.Fakes;

/// <summary>
/// Sahte parçaları pasif bir indeks sürümü olarak veritabanına yazar; atıflar ve quiz soruları
/// <c>chunks</c> tablosuna yabancı anahtarla bağlı olduğu için gerekli. Tekrar çalıştırılabilir.
/// </summary>
public static class FakeIndexSeeder
{
    private const string Fake = "fake";

    public static async Task SeedAsync(OrbitNetDbContext db, CancellationToken ct)
    {
        var ids = FakeChunkStore.Chunks.Select(c => c.ChunkId).ToList();
        if (await db.Chunks.AnyAsync(c => ids.Contains(c.ChunkId), ct))
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var version = new IndexVersion
        {
            Strategy = JsonSerializer.SerializeToElement(new { source = Fake }),
            EmbeddingModel = Fake,
            IsActive = false,
        };
        var document = new Document
        {
            Repo = Fake,
            Path = "fake-chunks.json",
            Url = "https://learn.microsoft.com/ef/core/",
            Title = "Sahte parçalar",
            CommitSha = Fake,
            ContentHash = Hash(Fake),
        };
        db.IndexVersions.Add(version);
        db.Documents.Add(document);
        await db.SaveChangesAsync(ct);

        db.Chunks.AddRange(FakeChunkStore.Chunks.Select((chunk, i) => new Chunk
        {
            IndexVersion = version.Id,
            DocumentId = document.Id,
            ChunkId = chunk.ChunkId,
            ContentHash = Hash(chunk.Content),
            Path = document.Path,
            Url = chunk.Url,
            Title = chunk.Title,
            HeadingPath = chunk.HeadingPath,
            SectionAnchor = string.Empty,
            Ordinal = i,
            ContentType = "text",
            Language = "tr",
            CommitSha = Fake,
            Content = chunk.Content,
            TokenCount = 0,
            CharCount = chunk.Content.Length,
        }));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static string Hash(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)).AsSpan(0, 16));
}
