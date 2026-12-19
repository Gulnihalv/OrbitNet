using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;
using OrbitNet.Infrastructure.Indexing.Output;

namespace OrbitNet.Infrastructure.Indexing.Import;

public sealed record ChunkImportResult(int IndexVersionId, bool VersionCreated, int Documents, int Chunks);

/// <summary>
/// <c>chunks.jsonl</c>'i embedding'siz olarak Postgres'e yazar (parçalar Python servisinde indekslenir;
/// atıf ve quiz yabancı anahtarları bu satırlara bağlanır). Aynı dosya tekrar içe aktarılırsa
/// hiçbir tabloda satır sayısı değişmez.
/// </summary>
public static class ChunkImporter
{
    public const string EmbeddingModel = "external:python";

    public static async Task<ChunkImportResult> ImportAsync(OrbitNetDbContext db, string chunksPath, CancellationToken ct)
    {
        var records = await JsonlChunkReader.ReadAsync(chunksPath, ct);
        if (records.Count == 0)
        {
            throw new InvalidDataException($"{chunksPath} boş; içe aktarılacak parça yok.");
        }

        var duplicate = records.GroupBy(r => r.Id, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidDataException($"Yinelenen parça kimliği: {duplicate.Key}");
        }

        var fileHash = Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(chunksPath, ct)));

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var (version, created) = await FindOrCreateVersionAsync(db, records, fileHash, ct);
        var documents = await UpsertDocumentsAsync(db, records, ct);
        await UpsertChunksAsync(db, version.Id, records, documents, ct);

        // Tek etkin sürüm: yeni içe aktarılan; eskiler atıf geçmişi için yerinde kalır.
        foreach (var other in await db.IndexVersions.Where(v => v.Id != version.Id && v.IsActive).ToListAsync(ct))
        {
            other.IsActive = false;
        }

        version.IsActive = true;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new ChunkImportResult(version.Id, created, documents.Count, records.Count);
    }

    private static async Task<(IndexVersion Version, bool Created)> FindOrCreateVersionAsync(
        OrbitNetDbContext db, IReadOnlyList<ChunkRecord> records, string fileHash, CancellationToken ct)
    {
        var candidates = await db.IndexVersions.Where(v => v.EmbeddingModel == EmbeddingModel).ToListAsync(ct);
        var existing = candidates.FirstOrDefault(v =>
            v.Strategy.ValueKind == JsonValueKind.Object
            && v.Strategy.TryGetProperty("chunks_sha256", out var hash)
            && hash.GetString() == fileHash);
        if (existing is not null)
        {
            return (existing, false);
        }

        var version = new IndexVersion
        {
            EmbeddingModel = EmbeddingModel,
            Strategy = JsonSerializer.SerializeToElement(new
            {
                source = "chunks.jsonl",
                chunks_sha256 = fileHash,
                chunk_count = records.Count,
                commit_sha = records[0].CommitSha,
            }),
            IsActive = false,
        };
        db.IndexVersions.Add(version);
        await db.SaveChangesAsync(ct);
        return (version, true);
    }

    private static async Task<Dictionary<(string Repo, string Path), Document>> UpsertDocumentsAsync(
        OrbitNetDbContext db, IReadOnlyList<ChunkRecord> records, CancellationToken ct)
    {
        var existing = (await db.Documents.ToListAsync(ct)).ToDictionary(d => (d.Repo, d.Path));
        var now = DateTimeOffset.UtcNow;

        foreach (var group in records.GroupBy(r => (r.Repo, r.Path)))
        {
            var first = group.First();
            var contentHash = Hash(string.Join('\n', group.OrderBy(r => r.Ordinal).Select(r => r.ContentHash)));
            var url = first.Url.Split('#')[0];

            if (!existing.TryGetValue(group.Key, out var document))
            {
                document = new Document
                {
                    Repo = first.Repo, Path = first.Path, Url = url, Title = first.Title,
                    CommitSha = first.CommitSha, ContentHash = contentHash,
                };
                db.Documents.Add(document);
                existing[group.Key] = document;
            }
            else if (document.ContentHash != contentHash || document.CommitSha != first.CommitSha
                || document.Url != url || document.Title != first.Title)
            {
                document.Url = url;
                document.Title = first.Title;
                document.CommitSha = first.CommitSha;
                document.ContentHash = contentHash;
                document.IndexedAt = now;
            }
        }

        await db.SaveChangesAsync(ct);
        return existing;
    }

    private static async Task UpsertChunksAsync(
        OrbitNetDbContext db,
        int versionId,
        IReadOnlyList<ChunkRecord> records,
        Dictionary<(string Repo, string Path), Document> documents,
        CancellationToken ct)
    {
        var existing = (await db.Chunks.Where(c => c.IndexVersion == versionId).ToListAsync(ct))
            .ToDictionary(c => c.ChunkId, StringComparer.Ordinal);

        foreach (var r in records)
        {
            if (!existing.TryGetValue(r.Id, out var chunk))
            {
                chunk = new Chunk
                {
                    IndexVersion = versionId, ChunkId = r.Id, ContentHash = r.ContentHash, Path = r.Path,
                    Url = r.Url, Title = r.Title, HeadingPath = r.HeadingPath, SectionAnchor = r.SectionAnchor,
                    ContentType = r.ContentType, CommitSha = r.CommitSha, Content = r.Content,
                };
                db.Chunks.Add(chunk);
            }

            chunk.DocumentId = documents[(r.Repo, r.Path)].Id;
            chunk.ContentHash = r.ContentHash;
            chunk.Path = r.Path;
            chunk.Url = r.Url;
            chunk.Title = r.Title;
            chunk.HeadingPath = r.HeadingPath;
            chunk.SectionAnchor = r.SectionAnchor;
            chunk.Ordinal = r.Ordinal;
            chunk.ContentType = r.ContentType;
            chunk.Language = "en";
            chunk.Product = r.Product;
            chunk.Version = r.Version;
            chunk.CommitSha = r.CommitSha;
            chunk.Content = r.Content;
            chunk.TokenCount = r.TokenCount;
            chunk.CharCount = r.CharCount;
        }

        await db.SaveChangesAsync(ct);
    }

    private static string Hash(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)).AsSpan(0, 16));
}
