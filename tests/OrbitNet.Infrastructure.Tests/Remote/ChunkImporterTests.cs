using Microsoft.EntityFrameworkCore;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;
using OrbitNet.Infrastructure.Indexing.Import;
using OrbitNet.Infrastructure.Indexing.Output;
using Testcontainers.PostgreSql;

namespace OrbitNet.Infrastructure.Tests.Remote;

public sealed class ChunkImporterTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg18").Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    private OrbitNetDbContext CreateContext()
    {
        var builder = new DbContextOptionsBuilder<OrbitNetDbContext>();
        builder.UseOrbitNetPostgres(_postgres.GetConnectionString());
        return new OrbitNetDbContext(builder.Options);
    }

    private static ChunkRecord Record(string id, string path, int ordinal, string content = "İçerik.") => new()
    {
        Id = id, ContentHash = $"h-{id}-{content}", Repo = "dotnet/EntityFramework.Docs", Path = path,
        Url = $"https://learn.microsoft.com/en-us/ef/{path}#bolum", Title = path, HeadingPath = path,
        SectionAnchor = "bolum", Ordinal = ordinal, ContentType = "text", Product = "efcore", Version = "net10",
        CommitSha = "abc123", Content = content, TokenCount = 5, CharCount = content.Length,
    };

    private static async Task<string> WriteAsync(params ChunkRecord[] records)
    {
        var path = Path.Combine(Path.GetTempPath(), $"chunks-{Guid.NewGuid():N}.jsonl");
        await JsonlChunkWriter.WriteAsync(path, records);
        return path;
    }

    private static async Task<int[]> CountsAsync(OrbitNetDbContext db) =>
        [await db.IndexVersions.CountAsync(), await db.Documents.CountAsync(), await db.Chunks.CountAsync()];

    [Fact]
    public async Task Import_WritesActiveVersionWithoutEmbeddings()
    {
        var file = await WriteAsync(Record("c1", "a.md", 0), Record("c2", "a.md", 1), Record("c3", "b.md", 0));
        await using var db = CreateContext();

        var result = await ChunkImporter.ImportAsync(db, file, CancellationToken.None);

        Assert.True(result.VersionCreated);
        Assert.Equal((2, 3), (result.Documents, result.Chunks));
        var version = await db.IndexVersions.SingleAsync();
        Assert.Equal(("external:python", true), (version.EmbeddingModel, version.IsActive));
        var expectedHash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(file)));
        Assert.Equal(expectedHash, version.Strategy.GetProperty("chunks_sha256").GetString());
        var chunks = await db.Chunks.ToListAsync();
        Assert.All(chunks, c => Assert.Equal((version.Id, null), (c.IndexVersion, c.Embedding)));
        Assert.Equal("https://learn.microsoft.com/en-us/ef/a.md", (await db.Documents.FirstAsync(d => d.Path == "a.md")).Url);
    }

    [Fact]
    public async Task Import_SecondRun_ChangesNoRowCounts()
    {
        var file = await WriteAsync(Record("c1", "a.md", 0), Record("c2", "b.md", 0));
        await using var db = CreateContext();
        await ChunkImporter.ImportAsync(db, file, CancellationToken.None);
        var before = await CountsAsync(db);

        await using var second = CreateContext();
        var result = await ChunkImporter.ImportAsync(second, file, CancellationToken.None);

        Assert.False(result.VersionCreated);
        Assert.Equal(before, await CountsAsync(second));
        Assert.True((await second.IndexVersions.SingleAsync()).IsActive);
    }

    [Fact]
    public async Task Import_ChangedFile_CreatesNewActiveVersion_KeepsOldOnesForCitations()
    {
        await using var db = CreateContext();
        var first = await ChunkImporter.ImportAsync(db, await WriteAsync(Record("c1", "a.md", 0)), CancellationToken.None);

        await using var second = CreateContext();
        var next = await ChunkImporter.ImportAsync(
            second, await WriteAsync(Record("c1", "a.md", 0, "Yeni içerik."), Record("c2", "a.md", 1)), CancellationToken.None);

        Assert.NotEqual(first.IndexVersionId, next.IndexVersionId);
        Assert.Equal(1, await second.Documents.CountAsync());
        Assert.Equal(
            [next.IndexVersionId], await second.IndexVersions.Where(v => v.IsActive).Select(v => v.Id).ToListAsync());
        Assert.Equal(1, await second.Chunks.CountAsync(c => c.IndexVersion == first.IndexVersionId));
        Assert.Equal(2, await second.Chunks.CountAsync(c => c.IndexVersion == next.IndexVersionId));
    }

    [Fact]
    public async Task Import_DuplicateIds_Throws()
    {
        var file = await WriteAsync(Record("c1", "a.md", 0), Record("c1", "b.md", 0));
        await using var db = CreateContext();

        await Assert.ThrowsAsync<InvalidDataException>(() => ChunkImporter.ImportAsync(db, file, CancellationToken.None));
    }

    [Fact]
    public async Task Import_RealChunksFile_IsIdempotent()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "chunks.jsonl");
        if (!File.Exists(file))
        {
            return;
        }

        await using var db = CreateContext();
        var result = await ChunkImporter.ImportAsync(db, file, CancellationToken.None);
        var before = await CountsAsync(db);

        await using var second = CreateContext();
        await ChunkImporter.ImportAsync(second, file, CancellationToken.None);

        Assert.Equal(before, await CountsAsync(second));
        Assert.Equal(result.Chunks, await second.Chunks.CountAsync());
    }
}
