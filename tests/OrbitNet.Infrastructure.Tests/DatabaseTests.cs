using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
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
            "chapters", "chapter_tasks", "user_chapter_progress", "user_task_progress", "xp_events", "quizzes", "quiz_questions",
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
        Assert.Contains(indexes, i => i.Contains("chapter_tasks USING btree (chapter_id)", StringComparison.Ordinal));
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
        var content = await File.ReadAllTextAsync(TestContent.ChaptersPath);
        await SeedAsync(content);
        await SeedAsync(content);

        await using var again = CreateContext();
        var chapters = await again.Chapters.Include(c => c.Tasks).ToListAsync();
        Assert.Equal(3, chapters.Count);
        Assert.All(chapters, c => Assert.Equal(3, c.Tasks.Count));
    }

    [Fact]
    public async Task ChapterSeeder_UpdatesByKey_AndRemovesDeletedTasks()
    {
        await SeedAsync(Content(TaskSeed("bir"), TaskSeed("iki")));
        await SeedAsync(Content(TaskSeed("iki", goal: "yeni hedef"), TaskSeed("uc")));

        await using var db = CreateContext();
        var tasks = await db.ChapterTasks.OrderBy(t => t.Ordinal).ToListAsync();
        Assert.Equal(["iki", "uc"], tasks.Select(t => t.Key));
        Assert.Equal("yeni hedef", tasks[0].Goal);
        Assert.Equal(1, await db.Chapters.CountAsync());
    }

    [Fact]
    public async Task ChapterSeeder_WhenDeletedTaskHasProgress_FailsWithoutWriting()
    {
        await SeedAsync(Content(TaskSeed("bir"), TaskSeed("iki")));
        await using (var db = CreateContext())
        {
            var user = new User { Id = Guid.NewGuid(), GithubId = 7, GithubLogin = "astronot" };
            db.Users.Add(user);
            db.UserTaskProgress.Add(new UserTaskProgress
            {
                UserId = user.Id,
                ChapterId = (await db.Chapters.SingleAsync()).Id,
                TaskKey = "bir",
                Status = ProgressStatus.InProgress,
            });
            await db.SaveChangesAsync();
        }

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => SeedAsync(Content(TaskSeed("iki", goal: "yeni hedef"))));

        Assert.Contains("bir", exception.Message, StringComparison.Ordinal);
        await using var read = CreateContext();
        Assert.Equal(2, await read.ChapterTasks.CountAsync());
        Assert.DoesNotContain(await read.ChapterTasks.ToListAsync(), t => t.Goal == "yeni hedef");
    }

    [Theory]
    [InlineData("boşluk yok")]
    [InlineData("{{_}} ve {{_}}")]
    public async Task ChapterSeeder_WithoutExactlyOneBlank_Fails(string code)
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => SeedAsync(Content(TaskSeed("bir", code: code))));

        Assert.Contains("test/bir", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChapterSeeder_WithDuplicateKey_Fails() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => SeedAsync(Content(TaskSeed("bir"), TaskSeed("bir"))));

    [Fact]
    public async Task RealContent_IsValid()
    {
        await using var stream = File.OpenRead(TestContent.RealChaptersPath);

        await ChapterSeeder.ValidateAsync(stream, CancellationToken.None);
    }

    [Theory]
    [InlineData("""
        "palette":"ice"
        """, """
        "palette":"lava"
        """, "planet.palette")]
    [InlineData("""
        "palette":"ice"
        """, """
        "palette":"Ice"
        """, "planet.palette")]
    [InlineData("""
        "seed":7,
        """, "", "seed")]
    [InlineData("""
        "planet":{"seed":7,"palette":"ice"},
        """, "", "planet")]
    [InlineData("""
        "title":
        """, """
        "titel":"x","title":
        """, "titel")]
    [InlineData("""
        "palette":"ice"
        """, """
        "palette":"ice","ring":true
        """, "ring")]
    [InlineData("""
        "hints":
        """, """
        "hnits":[],"hints":
        """, "hnits")]
    public async Task ChapterSeeder_WithBadPlanetOrUnknownField_Fails(string find, string replace, string expected)
    {
        var json = Content(TaskSeed("bir"));
        Assert.Contains(find, json, StringComparison.Ordinal);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => SeedAsync(json.Replace(find, replace, StringComparison.Ordinal)));

        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
        await using var db = CreateContext();
        Assert.Equal(0, await db.Chapters.CountAsync());
    }

    [Fact]
    public async Task ChapterSeeder_WithDuplicateSlug_Fails()
    {
        var chapter = Content(TaskSeed("bir"))[1..^1];

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => SeedAsync($"[{chapter},{chapter}]"));

        Assert.Contains("slug", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChapterSeeder_WithDuplicateOrdinal_Fails()
    {
        var chapter = Content(TaskSeed("bir"))[1..^1];
        var other = chapter.Replace("\"slug\":\"test\"", "\"slug\":\"diger\"", StringComparison.Ordinal);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => SeedAsync($"[{chapter},{other}]"));

        Assert.Contains("ordinal", exception.Message, StringComparison.Ordinal);
        await using var db = CreateContext();
        Assert.Equal(0, await db.Chapters.CountAsync());
    }

    [Fact]
    public async Task PlanetMigration_FillsExistingRows_AndSeederOverwrites()
    {
        await using (var db = CreateContext())
        {
            await db.GetService<IMigrator>().MigrateAsync("ChapterTasks");
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO chapters (ordinal, slug, title, intro_text, outro_text) VALUES (1, 'test', 't', 'g', 'c')");
            await db.Database.MigrateAsync();
            Assert.Equal(PlanetPalette.Verdant, Planet.FromJson((await db.Chapters.SingleAsync()).Planet).Palette);
        }

        await SeedAsync(Content(TaskSeed("bir")));

        await using var read = CreateContext();
        Assert.Equal(new Planet(7, PlanetPalette.Ice), Planet.FromJson((await read.Chapters.SingleAsync()).Planet));
    }

    private async Task SeedAsync(string json)
    {
        await using var db = CreateContext();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        await ChapterSeeder.SeedAsync(db, stream, CancellationToken.None);
    }

    private static string Content(params object[] tasks) => JsonSerializer.Serialize(new[]
    {
        new
        {
            ordinal = 1,
            slug = "test",
            title = "Test",
            introText = "giriş",
            outroText = "çıkış",
            planet = new { seed = 7, palette = "ice" },
            tasks,
        },
    });

    private static object TaskSeed(string key, string goal = "hedef", string code = "{{_}}") => new
    {
        key,
        url = "https://learn.microsoft.com/ef/core/test",
        sectionAnchor = "a",
        goal,
        summary = "özet",
        starterQuestions = new[] { "soru?" },
        exercise = new
        {
            prompt = "doldur",
            code,
            acceptedAnswers = new[] { "x" },
            hints = new[] { "ipucu" },
            solution = "çözüm",
        },
    };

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
