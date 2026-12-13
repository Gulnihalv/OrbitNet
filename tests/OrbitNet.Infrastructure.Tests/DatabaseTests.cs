using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace OrbitNet.Infrastructure.Tests;

public sealed class DatabaseTests : IAsyncLifetime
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

    [Fact]
    public async Task Migration_AppliesAllTablesAndIndexes()
    {
        await using var db = CreateContext();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.False(db.Database.HasPendingModelChanges());

        var tables = await db.Database
            .SqlQueryRaw<string>("SELECT tablename::text AS \"Value\" FROM pg_tables WHERE schemaname = 'public'")
            .ToListAsync();
        string[] expected =
        [
            "documents", "chunks", "index_versions", "users", "conversations", "messages", "message_citations",
            "chapters", "chapter_sections", "user_chapter_progress", "xp_events", "quizzes", "quiz_questions",
            "quiz_attempts", "feedback", "eval_runs", "rate_limit_events",
        ];
        Assert.Subset(tables.ToHashSet(), expected.ToHashSet());

        var indexes = await db.Database
            .SqlQueryRaw<string>("SELECT indexdef AS \"Value\" FROM pg_indexes WHERE schemaname = 'public'")
            .ToListAsync();
        Assert.Contains(indexes, i => i.Contains("USING hnsw (embedding vector_cosine_ops)", StringComparison.Ordinal));
        Assert.Contains(indexes, i => i.Contains("USING gin (search_vector)", StringComparison.Ordinal));
        Assert.Contains(indexes, i => i.Contains("(index_version, version, product)", StringComparison.Ordinal));
        Assert.Contains(indexes, i => i.Contains("(index_version, content_hash)", StringComparison.Ordinal));
        Assert.Contains(indexes, i => i.Contains("chapter_sections USING btree (chapter_id)", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Chunk_WithEmbedding_IsReadBackByCosineDistance()
    {
        await using (var db = CreateContext())
        {
            var (documentId, versionId) = await AddDocumentAndVersionAsync(db);
            db.Chunks.AddRange(
                NewChunk(versionId, documentId, new string('a', 32), Embedding(0)),
                NewChunk(versionId, documentId, new string('b', 32), Embedding(1)));
            await db.SaveChangesAsync();
        }

        await using var read = CreateContext();
        var query = Embedding(1);
        var nearest = await read.Chunks
            .OrderBy(c => c.Embedding!.CosineDistance(query))
            .Select(c => new { c.ChunkId, c.Embedding, Distance = c.Embedding!.CosineDistance(query) })
            .FirstAsync();

        Assert.Equal(new string('b', 32), nearest.ChunkId);
        Assert.Equal(0, nearest.Distance, 6);
        Assert.Equal(query.ToArray(), nearest.Embedding!.ToArray());
    }

    [Fact]
    public async Task SameChunkId_CanExistInTwoIndexVersions()
    {
        var chunkId = new string('c', 32);
        await using var db = CreateContext();
        var (documentId, firstVersion) = await AddDocumentAndVersionAsync(db);
        var secondVersion = await AddVersionAsync(db);

        db.Chunks.AddRange(
            NewChunk(firstVersion, documentId, chunkId),
            NewChunk(secondVersion, documentId, chunkId));
        await db.SaveChangesAsync();

        Assert.Equal(2, await db.Chunks.CountAsync(c => c.ChunkId == chunkId));

        db.ChangeTracker.Clear();
        db.Chunks.Add(NewChunk(firstVersion, documentId, chunkId));
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
    }

    [Fact]
    public async Task ChapterSeeder_SeedsThreeChapters_AndIsIdempotent()
    {
        await using (var db = CreateContext())
        {
            await ChapterSeeder.SeedAsync(db, CancellationToken.None);
        }

        await using var again = CreateContext();
        await ChapterSeeder.SeedAsync(again, CancellationToken.None);

        var chapters = await again.Chapters.Include(c => c.Sections).ToListAsync();
        Assert.Equal(3, chapters.Count);
        Assert.All(chapters, c => Assert.InRange(c.Sections.Count, 2, 3));
    }

    private static async Task<(long DocumentId, int VersionId)> AddDocumentAndVersionAsync(OrbitNetDbContext db)
    {
        var document = new Document
        {
            Repo = "dotnet/EntityFramework.Docs",
            Path = "core/test.md",
            Url = "https://learn.microsoft.com/ef/core/test",
            Title = "Test",
            CommitSha = "abc",
            ContentHash = new string('0', 32),
        };
        db.Documents.Add(document);
        var versionId = await AddVersionAsync(db);
        return (document.Id, versionId);
    }

    private static async Task<int> AddVersionAsync(OrbitNetDbContext db)
    {
        var version = new IndexVersion
        {
            Strategy = JsonSerializer.SerializeToElement(new { chunker = "docfx" }),
            EmbeddingModel = "test",
        };
        db.IndexVersions.Add(version);
        await db.SaveChangesAsync();
        return version.Id;
    }

    private static Vector Embedding(int axis)
    {
        var values = new float[OrbitNetDbContext.EmbeddingDimensions];
        values[axis] = 1;
        return new Vector(values);
    }

    private static Chunk NewChunk(int versionId, long documentId, string chunkId, Vector? embedding = null) => new()
    {
        IndexVersion = versionId,
        DocumentId = documentId,
        ChunkId = chunkId,
        ContentHash = new string('1', 32),
        Path = "core/test.md",
        Url = "https://learn.microsoft.com/ef/core/test#a",
        Title = "Test",
        HeadingPath = "Test > A",
        SectionAnchor = "a",
        ContentType = "text",
        CommitSha = "abc",
        Content = "content",
        TokenCount = 1,
        CharCount = 7,
        Embedding = embedding,
    };
}
