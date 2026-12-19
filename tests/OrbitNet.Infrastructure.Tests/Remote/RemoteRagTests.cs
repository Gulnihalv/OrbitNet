using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrbitNet.Core.Rag;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;
using OrbitNet.Infrastructure.Indexing.Import;
using OrbitNet.Infrastructure.Indexing.Output;

namespace OrbitNet.Infrastructure.Tests.Remote;

/// <summary>Rag:Mode=Remote: API, sahte Python sunucusu ve gerçek Postgres ile.</summary>
public sealed class RemoteRagTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IAsyncLifetime
{
    private const string FirstChapter = "test-bolum-1";
    private const string KnownChunk = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa1";
    private const string OtherChunk = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa2";
    private const string UnknownChunk = "ffffffffffffffffffffffffffffffff";

    private FakeRagServer _server = null!;

    public async Task InitializeAsync()
    {
        _server = await FakeRagServer.StartAsync();
        await using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        await db.Database.MigrateAsync();
        await ChunkImporter.ImportAsync(db, await WriteChunksAsync(Chunks()), CancellationToken.None);
        _chunksSha = ActiveHash(await db.IndexVersions.SingleAsync(v => v.IsActive));
        _server.ChunksSha256 = _chunksSha;
    }

    private string _chunksSha = string.Empty;

    private static string ActiveHash(IndexVersion version) => version.Strategy.GetProperty("chunks_sha256").GetString()!;

    public async Task DisposeAsync() => await _server.DisposeAsync();

    private WebApplicationFactory<Program> CreateFactory(
        string? baseUrl = null, string timeout = "00:00:05", string quizTimeout = "00:00:05") =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Llm:Provider", "Ollama");
            builder.UseSetting("Llm:Model", "test-model");
            builder.UseSetting("ConnectionStrings:Postgres", postgres.ConnectionString);
            builder.UseSetting("Content:ChaptersPath", TestContent.ChaptersPath);
            builder.UseSetting("Rag:Mode", "Remote");
            builder.UseSetting("Rag:Remote:BaseUrl", baseUrl ?? _server.BaseUrl);
            builder.UseSetting("Rag:Remote:Timeout", timeout);
            builder.UseSetting("Rag:Remote:QuizTimeout", quizTimeout);
            builder.UseSetting("Rag:Remote:HealthTimeout", "00:00:01");
        });

    private static List<ChunkRecord> Chunks() =>
    [
        Chunk(KnownChunk, "core/a.md", "a-bolumu", 0),
        Chunk(OtherChunk, "core/b.md", "b-bolumu", 0),
    ];

    private static ChunkRecord Chunk(string id, string path, string anchor, int ordinal) => new()
    {
        Id = id, ContentHash = id, Repo = "dotnet/EntityFramework.Docs", Path = path,
        Url = $"https://learn.microsoft.com/en-us/ef/{path}#{anchor}", Title = $"Başlık {path}",
        HeadingPath = $"Başlık {path} > {anchor}", SectionAnchor = anchor, Ordinal = ordinal,
        ContentType = "text", Product = "efcore", Version = "net10", CommitSha = "abc123",
        Content = "Parça içeriği.", TokenCount = 3, CharCount = 14,
    };

    private static async Task<string> WriteChunksAsync(IEnumerable<ChunkRecord> records)
    {
        var path = Path.Combine(Path.GetTempPath(), $"chunks-{Guid.NewGuid():N}.jsonl");
        await JsonlChunkWriter.WriteAsync(path, records);
        return path;
    }

    private static Func<HttpContext, Task> Script(params (string Name, object Data)[] events) => async ctx =>
    {
        foreach (var (name, data) in events)
        {
            await FakeRagServer.WriteEventAsync(ctx, name, data);
        }
    };

    private static object Meta() => new { rewrittenQuery = "dbcontext lifetime", condition = "hybrid+rerank" };

    private static object Citations(params string[] ids) => new
    {
        items = ids.Select((id, i) => new
        {
            n = i + 1, chunkId = id, url = "https://learn.microsoft.com/en-us/ef/core/a#a-bolumu",
            title = "Başlık", headingPath = "Başlık > a", quote = $"alıntı {i + 1}",
        }),
    };

    private static object Done() => new { usage = new { inputTokens = 812, outputTokens = 64 }, latencyMs = 2310 };

    private static async Task<List<(string Name, JsonElement Data)>> AskAsync(HttpClient client, object body)
    {
        using var response = await client.PostAsJsonAsync("/api/chat", body);
        await using var stream = await response.Content.ReadAsStreamAsync();
        var events = new List<(string, JsonElement)>();
        await foreach (var item in SseParser.Create(stream).EnumerateAsync())
        {
            events.Add((item.EventType, JsonDocument.Parse(item.Data).RootElement));
        }

        return events;
    }

    private static async Task<List<RagEvent>> RunPipelineAsync(Remote.FakeRagServer server, RagQuery query, Infrastructure.Rag.RagTrace trace)
    {
        using var http = new HttpClient { BaseAddress = new Uri(server.BaseUrl + "/") };
        var options = Microsoft.Extensions.Options.Options.Create(new Infrastructure.Rag.RagOptions());
        var client = new Infrastructure.Rag.Remote.RemoteRagClient(
            http, options, Microsoft.Extensions.Logging.Abstractions.NullLogger<Infrastructure.Rag.Remote.RemoteRagClient>.Instance);
        var events = new List<RagEvent>();
        await foreach (var e in new Infrastructure.Rag.Remote.RemoteRagPipeline(client, trace).AskAsync(query, CancellationToken.None))
        {
            events.Add(e);
        }

        return events;
    }

    private static RagQuery Query(int historyCount = 0) => new(
        "DbContext neden kısa ömürlü?",
        [.. Enumerable.Range(0, historyCount).Select(i => new ChatTurn(i % 2 == 0 ? "user" : "assistant", $"m{i}"))],
        "net10", FirstChapter, "intermediate");

    [Fact]
    public async Task Pipeline_MapsEvents_AndWritesTrace()
    {
        _server.OnAnswer = Script(
            ("meta", Meta()), ("citations", Citations(KnownChunk)),
            ("delta", new { text = "Merhaba " }), ("delta", new { text = "dünya" }), ("done", Done()));
        var trace = new Infrastructure.Rag.RagTrace();

        var events = await RunPipelineAsync(_server, Query(), trace);

        Assert.Collection(
            events,
            e => Assert.Equal(new Citation(1, KnownChunk, "Başlık", "Başlık > a", "https://learn.microsoft.com/en-us/ef/core/a#a-bolumu", "alıntı 1"), Assert.IsType<CitationsEvent>(e).Citations.Single()),
            e => Assert.Equal("Merhaba ", Assert.IsType<DeltaEvent>(e).Text),
            e => Assert.Equal("dünya", Assert.IsType<DeltaEvent>(e).Text),
            e => Assert.Equal(new DoneEvent(812, 64, 2310), e));
        Assert.Equal("dbcontext lifetime", trace.RewrittenQuery);
        Assert.Equal("hybrid+rerank", trace.Condition);
        Assert.Equal((812, 64, 2310L), (trace.InputTokens, trace.OutputTokens, trace.LatencyMs));
        Assert.Equal(FirstChapter, _server.LastAnswerRequest.GetProperty("chapterSlug").GetString());
        Assert.Equal("DbContext neden kısa ömürlü?", _server.LastAnswerRequest.GetProperty("question").GetString());
    }

    [Fact]
    public async Task Pipeline_SendsAtMostSixHistoryMessages_OldestDropped()
    {
        _server.OnAnswer = Script(("meta", Meta()), ("refusal", new { reason = "not_found" }), ("done", Done()));

        await RunPipelineAsync(_server, Query(historyCount: 9), new Infrastructure.Rag.RagTrace());

        var history = _server.LastAnswerRequest.GetProperty("history");
        Assert.Equal(6, history.GetArrayLength());
        Assert.Equal("m3", history[0].GetProperty("content").GetString());
    }

    [Fact]
    public async Task Pipeline_Refusal_MapsReasonThenDone()
    {
        _server.OnAnswer = Script(("meta", Meta()), ("refusal", new { reason = "out_of_scope" }), ("done", Done()));

        var events = await RunPipelineAsync(_server, Query(), new Infrastructure.Rag.RagTrace());

        Assert.Equal("out_of_scope", Assert.IsType<RefusalEvent>(events[0]).Reason);
        Assert.IsType<DoneEvent>(events[1]);
    }

    [Fact]
    public async Task Pipeline_IgnoresUnknownEvents()
    {
        _server.OnAnswer = Script(("meta", Meta()), ("ping", new { }), ("refusal", new { reason = "not_found" }), ("done", Done()));

        var events = await RunPipelineAsync(_server, Query(), new Infrastructure.Rag.RagTrace());

        Assert.Equal(2, events.Count);
    }

    [Fact]
    public async Task Chat_StreamsMappedEvents_AndLinksCitationToActiveVersion()
    {
        _server.OnAnswer = Script(
            ("meta", Meta()), ("citations", Citations(KnownChunk)),
            ("delta", new { text = "Cevap" }), ("done", Done()));
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var events = await AskAsync(client, new { message = "DbContext nedir?", chapterId = FirstChapter });

        Assert.Equal(["meta", "citations", "delta", "done"], events.Select(e => e.Name));
        Assert.Equal("alıntı 1", events[1].Data[0].GetProperty("snippet").GetString());
        Assert.Equal(812, events[^1].Data.GetProperty("usage").GetProperty("inputTokens").GetInt32());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var messageId = events[0].Data.GetProperty("messageId").GetGuid();
        var citation = await db.MessageCitations.SingleAsync(c => c.MessageId == messageId);
        var activeVersion = await db.IndexVersions.Where(v => v.IsActive).Select(v => v.Id).SingleAsync();
        Assert.Equal((activeVersion, KnownChunk), (citation.IndexVersion, citation.ChunkId));
        var conversationId = events[0].Data.GetProperty("conversationId").GetGuid();
        Assert.Equal("dbcontext lifetime",
            await db.Messages.Where(m => m.ConversationId == conversationId && m.Role == "user")
                .Select(m => m.RewrittenQuery).SingleAsync());
    }

    [Fact]
    public async Task Chat_Refusal_PassesThroughReason()
    {
        _server.OnAnswer = Script(("meta", Meta()), ("refusal", new { reason = "out_of_scope" }), ("done", Done()));
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var events = await AskAsync(client, new { message = "Python nedir?" });

        Assert.Equal(["meta", "refusal", "done"], events.Select(e => e.Name));
        Assert.Equal("out_of_scope", events[1].Data.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Chat_UnknownChunkId_DoesNotBreakAnswer_AndSkipsThatCitation()
    {
        _server.OnAnswer = Script(
            ("meta", Meta()), ("citations", Citations(KnownChunk, UnknownChunk)),
            ("delta", new { text = "Cevap" }), ("done", Done()));
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var events = await AskAsync(client, new { message = "soru" });

        Assert.Equal("done", events[^1].Name);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var messageId = events[0].Data.GetProperty("messageId").GetGuid();
        Assert.Equal([KnownChunk], await db.MessageCitations.Where(c => c.MessageId == messageId).Select(c => c.ChunkId).ToListAsync());
        Assert.True(await db.Messages.AnyAsync(m => m.Id == messageId));
    }

    [Fact]
    public async Task Chat_ErrorEvent_SendsErrorAndSavesNoAssistantMessage()
    {
        _server.OnAnswer = Script(("meta", Meta()), ("error", new { message = "embedding çöktü" }));

        var (events, assistantCount) = await AskAndCountAssistantMessagesAsync(CreateFactory());

        Assert.Equal("error", events[^1].Name);
        Assert.Equal("Dil servisine ulaşılamadı.", events[^1].Data.GetProperty("message").GetString());
        Assert.Equal(0, assistantCount);
    }

    [Fact]
    public async Task Chat_ServiceDown_SendsErrorAndSavesNoAssistantMessage()
    {
        var (events, assistantCount) = await AskAndCountAssistantMessagesAsync(CreateFactory("http://127.0.0.1:1"));

        Assert.Equal("error", events[^1].Name);
        Assert.Equal("Dil servisine ulaşılamadı.", events[^1].Data.GetProperty("message").GetString());
        Assert.Equal(0, assistantCount);
    }

    [Fact]
    public async Task Chat_Timeout_SendsErrorAndSavesNoAssistantMessage()
    {
        _server.OnAnswer = async ctx => await Task.Delay(TimeSpan.FromSeconds(10), ctx.RequestAborted);

        var (events, assistantCount) = await AskAndCountAssistantMessagesAsync(CreateFactory(timeout: "00:00:00.3"));

        Assert.Equal("error", events[^1].Name);
        Assert.Equal(0, assistantCount);
    }

    [Fact]
    public async Task Chat_StallBetweenEvents_TimesOut()
    {
        _server.OnAnswer = async ctx =>
        {
            await FakeRagServer.WriteEventAsync(ctx, "meta", Meta());
            await Task.Delay(TimeSpan.FromSeconds(10), ctx.RequestAborted);
        };

        var (events, _) = await AskAndCountAssistantMessagesAsync(CreateFactory(timeout: "00:00:00.3"));

        Assert.Equal("error", events[^1].Name);
    }

    [Fact]
    public async Task Chat_StreamEndsWithoutDone_SendsError_AndKeepsPartialAnswer()
    {
        _server.OnAnswer = Script(("meta", Meta()), ("citations", Citations(KnownChunk)), ("delta", new { text = "Yarım" }));

        var (events, assistantCount) = await AskAndCountAssistantMessagesAsync(CreateFactory());

        Assert.Equal(["meta", "citations", "delta", "error"], events.Select(e => e.Name));
        Assert.Equal(1, assistantCount);
    }

    [Fact]
    public async Task Chat_ConnectionDropsMidStream_SendsError()
    {
        _server.OnAnswer = async ctx =>
        {
            await FakeRagServer.WriteEventAsync(ctx, "meta", Meta());
            await FakeRagServer.WriteEventAsync(ctx, "delta", new { text = "Yarım" });
            ctx.Abort();
        };

        var (events, _) = await AskAndCountAssistantMessagesAsync(CreateFactory());

        Assert.Equal("error", events[^1].Name);
        Assert.DoesNotContain(events, e => e.Name == "done");
    }

    private static async Task<(List<(string Name, JsonElement Data)> Events, int AssistantCount)>
        AskAndCountAssistantMessagesAsync(WebApplicationFactory<Program> factory)
    {
        await using var _ = factory;
        using var client = factory.CreateClient();
        var events = await AskAsync(client, new { message = "soru" });

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var conversationId = events[0].Data.GetProperty("conversationId").GetGuid();
        return (events, await db.Messages.CountAsync(m => m.ConversationId == conversationId && m.Role == "assistant"));
    }

    // --- quiz ---

    private static object QuizQuestion(
        string chunkId = KnownChunk, int correctIndex = 1, string[]? options = null) => new
        {
            question = "Soru?",
            options = options ?? ["A", "B", "C", "D"],
            correctIndex,
            explanation = "Açıklama.",
            sourceQuote = "Alıntı.",
            chunkId,
        };

    private static Func<HttpContext, Task> QuizResponse(params object[] questions) =>
        ctx => ctx.Response.WriteAsJsonAsync(new { questions });

    private static object[] FiveQuestions() => [.. Enumerable.Range(0, 5).Select(_ => QuizQuestion())];

    private static async Task<HttpResponseMessage> CreateQuizAsync(WebApplicationFactory<Program> factory)
    {
        await using var _ = factory;
        using var client = factory.CreateClient();
        return await client.PostAsJsonAsync("/api/quizzes", new { chapterId = FirstChapter });
    }

    [Fact]
    public async Task Quiz_ValidResponse_IsStoredWithChunkLinks_AndSendsChapterSources()
    {
        _server.OnQuiz = QuizResponse(FiveQuestions());
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/quizzes", new { chapterId = FirstChapter });

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(5, body.GetProperty("questions").GetArrayLength());
        Assert.Equal(5, _server.LastQuizRequest.GetProperty("count").GetInt32());
        Assert.Equal(FirstChapter, _server.LastQuizRequest.GetProperty("chapterSlug").GetString());
        var source = _server.LastQuizRequest.GetProperty("sources")[0];
        Assert.Equal("https://learn.microsoft.com/ef/core/test", source.GetProperty("url").GetString());
        Assert.Equal("bolum-1", source.GetProperty("anchor").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var quizId = body.GetProperty("id").GetGuid();
        Assert.All(await db.QuizQuestions.Where(q => q.QuizId == quizId).ToListAsync(), q => Assert.Equal(KnownChunk, q.ChunkId));
    }

    public static TheoryData<string, Func<object[]>> InvalidQuizzes() => new()
    {
        { "az soru", () => [.. FiveQuestions().Take(4)] },
        { "fazla soru", () => [.. FiveQuestions(), QuizQuestion()] },
        { "correctIndex büyük", () => [.. FiveQuestions().Take(4), QuizQuestion(correctIndex: 4)] },
        { "correctIndex negatif", () => [.. FiveQuestions().Take(4), QuizQuestion(correctIndex: -1)] },
        { "3 seçenek", () => [.. FiveQuestions().Take(4), QuizQuestion(options: ["A", "B", "C"])] },
        { "boş seçenek", () => [.. FiveQuestions().Take(4), QuizQuestion(options: ["A", "B", "C", " "])] },
        { "bilinmeyen chunkId", () => [.. FiveQuestions().Take(4), QuizQuestion(chunkId: UnknownChunk)] },
    };

    [Theory]
    [MemberData(nameof(InvalidQuizzes))]
    public async Task Quiz_InvalidResponse_Returns502AndStoresNothing(string _, Func<object[]> questions)
    {
        _server.OnQuiz = QuizResponse(questions());
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var before = await db.Quizzes.CountAsync();

        var response = await client.PostAsJsonAsync("/api/quizzes", new { chapterId = FirstChapter });

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(before, await db.Quizzes.CountAsync());
    }

    [Fact]
    public async Task Quiz_ServiceDown_Returns502()
    {
        var response = await CreateQuizAsync(CreateFactory("http://127.0.0.1:1"));

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Fact]
    public async Task Quiz_Timeout_Returns502()
    {
        _server.OnQuiz = async ctx => await Task.Delay(TimeSpan.FromSeconds(10), ctx.RequestAborted);

        var response = await CreateQuizAsync(CreateFactory(quizTimeout: "00:00:00.3"));

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    // --- health ---

    [Fact]
    public async Task Health_RemoteMode_ReportsPythonService()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("python", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("rag").GetString());
    }

    [Fact]
    public async Task Health_RemoteMode_PythonDown_Returns503()
    {
        await using var factory = CreateFactory("http://127.0.0.1:1");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Health_RemoteMode_PythonUnhealthy_Returns503()
    {
        _server.HealthStatus = 500;
        try
        {
            await using var factory = CreateFactory();
            using var client = factory.CreateClient();

            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health")).StatusCode);
        }
        finally
        {
            _server.HealthStatus = 200;
        }
    }

    [Fact]
    public async Task Health_RemoteMode_MatchingChunksHash_IsHealthy()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var body = await (await client.GetAsync("/health")).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("Healthy", body.GetProperty("status").GetString());
    }

    [Theory]
    [InlineData("farkli", "farklı chunks.jsonl")]
    [InlineData(null, "chunksSha256 bildirmiyor")]
    public async Task Health_RemoteMode_HashMismatch_IsDegradedWithMessage(string? pythonHash, string expectedMessage)
    {
        _server.ChunksSha256 = pythonHash;
        try
        {
            await using var factory = CreateFactory();
            using var client = factory.CreateClient();

            var response = await client.GetAsync("/health");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Degraded", body.GetProperty("status").GetString());
            Assert.Contains(expectedMessage, body.GetProperty("message").GetString());
        }
        finally
        {
            _server.ChunksSha256 = _chunksSha;
        }
    }

    [Fact]
    public async Task Health_RemoteMode_NoActiveVersion_IsDegraded()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        await WithoutActiveVersionAsync(factory, async () =>
        {
            var body = await (await client.GetAsync("/health")).Content.ReadFromJsonAsync<JsonElement>();

            Assert.Equal("Degraded", body.GetProperty("status").GetString());
            Assert.Contains("Etkin indeks sürümü yok", body.GetProperty("message").GetString());
        });
    }

    // --- tamamlanmamış cevap, kalıcı kolonlar, yalnız aktif sürüm ---

    [Fact]
    public async Task Chat_Done_FillsAssistantColumns()
    {
        _server.OnAnswer = Script(("meta", Meta()), ("delta", new { text = "Cevap" }), ("done", Done()));
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var events = await AskAsync(client, new { message = "soru" });

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var message = await db.Messages.SingleAsync(m => m.Id == events[0].Data.GetProperty("messageId").GetGuid());
        Assert.Equal((true, 812, 64, 2310L, "hybrid+rerank"),
            (message.IsComplete, message.InputTokens, message.OutputTokens, message.LatencyMs, message.RagCondition));
    }

    [Fact]
    public async Task Chat_CutAfterDelta_SavesIncompleteMessage_AndExcludesItFromNextHistory()
    {
        _server.OnAnswer = Script(("meta", Meta()), ("delta", new { text = "Yarım cevap" }));
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var first = await AskAsync(client, new { message = "ilk soru" });
        Assert.Equal("error", first[^1].Name);
        var conversationId = first[0].Data.GetProperty("conversationId").GetGuid();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
            var partial = await db.Messages.SingleAsync(m => m.ConversationId == conversationId && m.Role == "assistant");
            Assert.Equal(("Yarım cevap", false, null), (partial.Content, partial.IsComplete, partial.InputTokens));
        }

        var conversation = await client.GetFromJsonAsync<JsonElement>($"/api/conversations/{conversationId}");
        Assert.False(conversation.GetProperty("messages")[1].GetProperty("isComplete").GetBoolean());

        _server.OnAnswer = Script(("meta", Meta()), ("refusal", new { reason = "not_found" }), ("done", Done()));
        await AskAsync(client, new { message = "ikinci soru", conversationId });

        var history = _server.LastAnswerRequest.GetProperty("history").EnumerateArray()
            .Select(h => h.GetProperty("content").GetString()).ToList();
        Assert.Equal(["ilk soru"], history);
    }

    [Fact]
    public async Task Chat_CitationOnlyInInactiveVersion_IsNotSaved()
    {
        const string oldChunk = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb1";
        await using var factory = CreateFactory();
        await AddInactiveVersionChunkAsync(factory, oldChunk);
        _server.OnAnswer = Script(
            ("meta", Meta()), ("citations", Citations(KnownChunk, oldChunk)), ("delta", new { text = "Cevap" }), ("done", Done()));
        using var client = factory.CreateClient();

        var events = await AskAsync(client, new { message = "soru" });

        Assert.Equal("done", events[^1].Name);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var messageId = events[0].Data.GetProperty("messageId").GetGuid();
        Assert.Equal([KnownChunk], await db.MessageCitations.Where(c => c.MessageId == messageId).Select(c => c.ChunkId).ToListAsync());
    }

    [Fact]
    public async Task Chat_NoActiveVersion_SavesNoCitationsButKeepsAnswer()
    {
        _server.OnAnswer = Script(
            ("meta", Meta()), ("citations", Citations(KnownChunk)), ("delta", new { text = "Cevap" }), ("done", Done()));
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        await WithoutActiveVersionAsync(factory, async () =>
        {
            var events = await AskAsync(client, new { message = "soru" });

            Assert.Equal("done", events[^1].Name);
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
            var messageId = events[0].Data.GetProperty("messageId").GetGuid();
            Assert.Empty(await db.MessageCitations.Where(c => c.MessageId == messageId).ToListAsync());
            Assert.True(await db.Messages.AnyAsync(m => m.Id == messageId));
        });
    }

    [Fact]
    public async Task Quiz_ChunkOnlyInInactiveVersion_Returns502()
    {
        const string oldChunk = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb2";
        await using var factory = CreateFactory();
        await AddInactiveVersionChunkAsync(factory, oldChunk);
        _server.OnQuiz = QuizResponse([.. FiveQuestions().Take(4), QuizQuestion(chunkId: oldChunk)]);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/quizzes", new { chapterId = FirstChapter });

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    private static async Task AddInactiveVersionChunkAsync(WebApplicationFactory<Program> factory, string chunkId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        if (await db.Chunks.AnyAsync(c => c.ChunkId == chunkId))
        {
            return;
        }

        var version = new IndexVersion { EmbeddingModel = "external:python", Strategy = JsonSerializer.SerializeToElement(new { old = true }), IsActive = false };
        var document = new Document
        {
            Repo = "old", Path = $"old/{chunkId}.md", Url = "https://learn.microsoft.com/old", Title = "Eski",
            CommitSha = "old", ContentHash = "old",
        };
        db.IndexVersions.Add(version);
        db.Documents.Add(document);
        await db.SaveChangesAsync();
        db.Chunks.Add(new Chunk
        {
            IndexVersion = version.Id, ChunkId = chunkId, DocumentId = document.Id, ContentHash = chunkId,
            Path = document.Path, Url = document.Url, Title = "Eski", HeadingPath = "Eski", SectionAnchor = "eski",
            ContentType = "text", CommitSha = "old", Content = "Eski içerik.",
        });
        await db.SaveChangesAsync();
    }

    /// <summary>Etkin sürümleri geçici olarak pasifleştirir; sonunda eski haline getirir.</summary>
    private static async Task WithoutActiveVersionAsync(WebApplicationFactory<Program> factory, Func<Task> body)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var activeIds = await db.IndexVersions.Where(v => v.IsActive).Select(v => v.Id).ToListAsync();
        await db.IndexVersions.Where(v => activeIds.Contains(v.Id)).ExecuteUpdateAsync(s => s.SetProperty(v => v.IsActive, false));
        try
        {
            await body();
        }
        finally
        {
            await db.IndexVersions.Where(v => activeIds.Contains(v.Id)).ExecuteUpdateAsync(s => s.SetProperty(v => v.IsActive, true));
        }
    }
}
