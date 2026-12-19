using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrbitNet.Core.Rag;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;
using OrbitNet.Infrastructure.Fakes;
using Testcontainers.PostgreSql;

namespace OrbitNet.Infrastructure.Tests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg18").Build();

    public string ConnectionString => _postgres.GetConnectionString();

    public Task InitializeAsync() => _postgres.StartAsync();

    public async Task DisposeAsync() => await _postgres.DisposeAsync();
}

/// <summary>API uçları; sahte RAG hattı ve gerçek Postgres ile.</summary>
public sealed partial class ApiContractTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string FirstChapter = "test-bolum-1";

    private WebApplicationFactory<Program> CreateFactory(
        string environment = "Development",
        Action<IServiceCollection>? services = null,
        string? webRoot = null,
        IReadOnlyDictionary<string, string>? settings = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("Llm:Provider", "Ollama");
            builder.UseSetting("Llm:Model", "test-model");
            builder.UseSetting("ConnectionStrings:Postgres", postgres.ConnectionString);
            builder.UseSetting("Content:ChaptersPath", TestContent.ChaptersPath);
            builder.UseSetting("Limits:Secret", TestContent.Secret);
            // Limit testleri kendi değerlerini verir; diğer testler günlük hakka takılmasın.
            builder.UseSetting("Limits:AnonymousQuestionsPerDay", "10000");
            builder.UseSetting("Limits:AnonymousQuizzesPerDay", "10000");
            builder.UseSetting("Limits:UserQuestionsPerDay", "10000");
            builder.UseSetting("Limits:UserQuizzesPerDay", "10000");
            foreach (var (key, value) in settings ?? new Dictionary<string, string>())
            {
                builder.UseSetting(key, value);
            }
            if (webRoot is not null)
            {
                builder.UseSetting(WebHostDefaults.WebRootKey, webRoot);
            }

            builder.ConfigureTestServices(s =>
            {
                s.AddSingleton<IAnswerGenerator>(new FakeAnswerGenerator(TimeSpan.Zero));
                services?.Invoke(s);
            });
        });

    [Fact]
    public async Task Chat_StreamsEventsInOrder_AndPersistsConversation()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var events = await AskAsync(client, new { message = "DbContext nedir?", chapterId = FirstChapter });

        var names = events.Select(e => e.Name).ToList();
        Assert.Equal(["meta", "citations"], names.Take(2));
        Assert.Equal("done", names[^1]);
        Assert.True(names.Count > 4);
        Assert.All(names.Skip(2).SkipLast(1), n => Assert.Equal("delta", n));

        var conversationId = events[0].Data.GetProperty("conversationId").GetGuid();
        var messageId = events[0].Data.GetProperty("messageId").GetGuid();
        Assert.Equal(1, events[1].Data[0].GetProperty("n").GetInt32());
        Assert.True(events[^1].Data.GetProperty("usage").TryGetProperty("inputTokens", out _));

        var conversation = await client.GetFromJsonAsync<JsonElement>($"/api/conversations/{conversationId}");
        Assert.Equal(FirstChapter, conversation.GetProperty("chapterId").GetString());
        var messages = conversation.GetProperty("messages").EnumerateArray().ToList();
        Assert.Equal(["user", "assistant"], messages.Select(m => m.GetProperty("role").GetString()));
        Assert.Equal(messageId, messages[1].GetProperty("id").GetGuid());
        Assert.Equal(
            string.Concat(events.Where(e => e.Name == "delta").Select(e => e.Data.GetProperty("text").GetString())),
            messages[1].GetProperty("content").GetString());
        Assert.Equal(events[1].Data.GetArrayLength(), messages[1].GetProperty("citations").GetArrayLength());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        Assert.All(db.MessageCitations.Where(c => c.MessageId == messageId), c => Assert.True(c.Score > 0));
        Assert.Equal("DbContext nedir?", db.Messages.Single(m => m.ConversationId == conversationId && m.Role == "user").RewrittenQuery);
    }

    [Fact]
    public async Task Chat_WithNoResults_SendsRefusalInsteadOfCitations()
    {
        await using var factory = CreateFactory(services: s => s.AddSingleton<IRetriever, EmptyRetriever>());
        using var client = factory.CreateClient();

        var events = await AskAsync(client, new { message = "Python nedir?" });

        Assert.Equal(["meta", "refusal", "done"], events.Select(e => e.Name));
        Assert.Equal("no_results", events[1].Data.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Chat_WhenGenerationFails_SendsErrorEvent_WithoutLeakingDetails()
    {
        await using var factory = CreateFactory(services: s => s.AddSingleton<IAnswerGenerator, FailingGenerator>());
        using var client = factory.CreateClient();

        var events = await AskAsync(client, new { message = "soru" });

        Assert.Equal(["meta", "citations", "delta", "error"], events.Select(e => e.Name));
        Assert.Equal("llm_unavailable", events[^1].Data.GetProperty("code").GetString());
        Assert.DoesNotContain("gizli", events[^1].Data.GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Chat_WhenClientDisconnects_CancelsGeneration_AndKeepsPartialAnswer()
    {
        var generator = new EndlessGenerator();
        await using var factory = CreateFactory(services: s => s.AddSingleton<IAnswerGenerator>(generator));
        using var client = factory.CreateClient();
        Guid messageId;

        using (var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat"))
        {
            request.Content = JsonContent.Create(new { message = "soru" });
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            await using var stream = await response.Content.ReadAsStreamAsync();
            await using var events = SseParser.Create(stream).EnumerateAsync().GetAsyncEnumerator();
            Assert.True(await events.MoveNextAsync());
            messageId = JsonDocument.Parse(events.Current.Data).RootElement.GetProperty("messageId").GetGuid();
            while (events.Current.EventType != "delta")
            {
                Assert.True(await events.MoveNextAsync());
            }
        }

        await generator.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Message? saved = null;
        for (var i = 0; i < 100 && saved is null; i++)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            saved = await scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>().Messages.FindAsync(messageId);
            await Task.Delay(100);
        }

        Assert.StartsWith("parça", saved?.Content, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "message": " " }""", HttpStatusCode.BadRequest)]
    [InlineData("""{ "message": "soru", "chapterId": "yok" }""", HttpStatusCode.BadRequest)]
    [InlineData("""{ "message": "soru", "conversationId": "7f0c1b0e-0000-4000-8000-000000000000" }""", HttpStatusCode.NotFound)]
    [InlineData("""{ bozuk""", HttpStatusCode.BadRequest)]
    public async Task Chat_WithInvalidRequest_ReturnsProblemDetails(string body, HttpStatusCode expected)
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            "/api/chat", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task QuizAnswer_ReturnsResultImmediately_AndLocksQuestion()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await ResetProgressAsync(factory);
        var quiz = await CreateQuizAsync(client);

        // FakeQuizGenerator'ın doğru seçenekleri: 1, 1, 0, 1, 0.
        var right = await ReadAsync(await AnswerAsync(client, quiz, 0, 1));
        var wrong = await ReadAsync(await AnswerAsync(client, quiz, 1, 0));

        Assert.True(right.GetProperty("isCorrect").GetBoolean());
        Assert.False(wrong.GetProperty("isCorrect").GetBoolean());
        Assert.Equal(1, wrong.GetProperty("correctIndex").GetInt32());
        Assert.NotEmpty(wrong.GetProperty("explanation").GetString()!);
        Assert.NotEmpty(wrong.GetProperty("sourceQuote").GetString()!);
        Assert.Equal(JsonValueKind.Null, right.GetProperty("attempt").ValueKind);

        // Cevap kilitlidir; fikir değiştirilemez.
        Assert.Equal(HttpStatusCode.Conflict, (await AnswerAsync(client, quiz, 1, 1)).StatusCode);

        var progress = await ChapterProgressAsync(client);
        Assert.Equal("in_progress", progress.GetProperty("status").GetString());
        Assert.Equal(0, progress.GetProperty("bestScore").GetInt32());
        Assert.False(progress.GetProperty("quizPassed").GetBoolean());
    }

    [Fact]
    public async Task QuizAnswer_OnLastQuestion_ReturnsSummary_AndRecordsPointsOnce()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await ResetProgressAsync(factory);
        var startPoints = await TotalPointsAsync(client);

        var quiz = await CreateQuizAsync(client);
        for (var i = 0; i < 4; i++)
        {
            var partial = await ReadAsync(await AnswerAsync(client, quiz, i, FirstOptionScoresThree[i]));
            Assert.Equal(JsonValueKind.Null, partial.GetProperty("attempt").ValueKind);
        }

        // Deneme bitmeden puan yazılmaz ve geçmişte görünmez.
        Assert.Equal(startPoints, await TotalPointsAsync(client));

        var last = await ReadAsync(await AnswerAsync(client, quiz, 4, FirstOptionScoresThree[4]));
        var summary = last.GetProperty("attempt");
        Assert.Equal(3, summary.GetProperty("score").GetInt32());
        Assert.Equal(5, summary.GetProperty("questionCount").GetInt32());
        Assert.Equal(30, summary.GetProperty("pointsEarned").GetInt32());
        Assert.True(summary.GetProperty("passed").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await AnswerAsync(client, quiz, 4, 0)).StatusCode);

        // Daha kötü bir deneme puan ekler; en iyi skoru ve geçildi bilgisini bozmaz.
        var second = await SolveAsync(client, [1, 0, 1, 0, 1]);
        Assert.Equal(10, second.GetProperty("pointsEarned").GetInt32());
        Assert.False(second.GetProperty("passed").GetBoolean());

        Assert.Equal(startPoints + 40, await TotalPointsAsync(client));
        var progress = await ChapterProgressAsync(client);
        Assert.Equal("in_progress", progress.GetProperty("status").GetString());
        Assert.Equal(3, progress.GetProperty("bestScore").GetInt32());
        Assert.True(progress.GetProperty("quizPassed").GetBoolean());
        Assert.Equal(JsonValueKind.Null, progress.GetProperty("completedAt").ValueKind);
    }

    [Fact]
    public async Task QuizAnswer_UsesPassScoreFromConfiguration()
    {
        await using var factory = CreateFactory().WithWebHostBuilder(b => b.UseSetting("Quiz:PassScore", "4"));
        using var client = factory.CreateClient();

        var summary = await SolveAsync(client, FirstOptionScoresThree);

        Assert.Equal(3, summary.GetProperty("score").GetInt32());
        Assert.False(summary.GetProperty("passed").GetBoolean());
    }

    [Fact]
    public async Task Startup_WithInvalidPassScore_Fails()
    {
        await using var factory = CreateFactory().WithWebHostBuilder(b => b.UseSetting("Quiz:PassScore", "6"));

        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }

    [Theory]
    [InlineData("""{ "selectedIndex": 0 }""")]
    [InlineData("""{ "questionId": "QUESTION" }""")]
    [InlineData("""{ "questionId": "7f0c1b0e-0000-4000-8000-000000000000", "selectedIndex": 0 }""")]
    [InlineData("""{ "questionId": "QUESTION", "selectedIndex": -1 }""")]
    [InlineData("""{ "questionId": "QUESTION", "selectedIndex": 99 }""")]
    public async Task QuizAnswer_WithInvalidRequest_Returns400(string body)
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var quiz = await CreateQuizAsync(client);
        Assert.DoesNotContain("correctIndex", quiz.GetRawText(), StringComparison.Ordinal);
        var questionId = quiz.GetProperty("questions")[0].GetProperty("id").GetString()!;

        var response = await client.PostAsync(
            $"/api/quizzes/{quiz.GetProperty("id").GetGuid()}/answers",
            new StringContent(
                body.Replace("QUESTION", questionId, StringComparison.Ordinal),
                System.Text.Encoding.UTF8,
                "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task QuizAnswer_SameQuestionConcurrently_AcceptsOnlyOne()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var quiz = await CreateQuizAsync(client);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => AnswerAsync(client, quiz, 0, 1)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task QuizAnswer_AllQuestionsConcurrently_CompletesOneAttempt()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var quiz = await CreateQuizAsync(client);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(i => AnswerAsync(client, quiz, i, FirstOptionScoresThree[i])));
        var results = await Task.WhenAll(responses.Select(ReadAsync));

        var summary = Assert.Single(
            results.Select(r => r.GetProperty("attempt")), a => a.ValueKind != JsonValueKind.Null);
        Assert.Equal(3, summary.GetProperty("score").GetInt32());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var quizId = quiz.GetProperty("id").GetGuid();
        var attempt = db.QuizAttempts.Single(a => a.QuizId == quizId);
        Assert.Equal(5, db.QuizAnswers.Count(a => a.AttemptId == attempt.Id));
        Assert.Single(db.XpEvents.Where(e => e.RefId == attempt.Id.ToString()));
    }

    [Fact]
    public async Task QuizAnswer_WithoutLogin_ReturnsScore_ButSavesNoPointsOrProgress()
    {
        await PrepareDatabaseAsync();
        await using var factory = CreateFactory("Production");
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var xpBefore = db.XpEvents.Count();
        var progressBefore = db.UserChapterProgress.Count();

        var quiz = await CreateQuizAsync(client);
        var summary = await CompleteAsync(client, quiz, FirstOptionScoresThree);

        Assert.Equal(3, summary.GetProperty("score").GetInt32());
        Assert.Equal(0, summary.GetProperty("pointsEarned").GetInt32());
        Assert.True(summary.GetProperty("passed").GetBoolean());
        Assert.Equal(xpBefore, db.XpEvents.Count());
        Assert.Equal(progressBefore, db.UserChapterProgress.Count());
        Assert.Equal(HttpStatusCode.Conflict, (await AnswerAsync(client, quiz, 0, 0)).StatusCode);
    }

    [Fact]
    public async Task QuizAnswer_StartedWithoutLogin_CannotBeContinuedAfterLogin()
    {
        await PrepareDatabaseAsync();
        await using var anonymousFactory = CreateFactory("Production");
        using var anonymous = anonymousFactory.CreateClient();
        await using var factory = CreateFactory();
        using var loggedIn = factory.CreateClient();
        var quiz = await CreateQuizAsync(anonymous);
        (await AnswerAsync(anonymous, quiz, 0, 1)).EnsureSuccessStatusCode();

        var response = await AnswerAsync(loggedIn, quiz, 1, 1);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Conversations_AreListedNewestFirst_WithPaging_AndOnlyOwn()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var userId = (await client.GetFromJsonAsync<JsonElement>("/api/me")).GetProperty("id").GetGuid();
        var longQuestion = new string('a', 59) + "😀 devamı";
        // Diğer testlerin sohbetlerinden yeni olsun diye gelecekte.
        var start = new DateTimeOffset(2100, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var own = Enumerable.Range(0, 3).Select(_ => Guid.NewGuid()).ToList();
        var foreign = Guid.NewGuid();
        var anonymous = Guid.NewGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
            var other = new User { Id = Guid.NewGuid(), GithubId = 43, GithubLogin = "digeri" };
            db.Users.Add(other);
            var chapterId = db.Chapters.Single(c => c.Slug == FirstChapter).Id;
            for (var i = 0; i < own.Count; i++)
            {
                db.Conversations.Add(new Conversation
                {
                    Id = own[i],
                    UserId = userId,
                    ChapterId = i == 0 ? chapterId : null,
                    CreatedAt = start.AddHours(i),
                });
                db.Messages.Add(NewMessage(own[i], "user", i == 0 ? longQuestion : $"soru {i}", start.AddHours(i)));
            }

            db.Messages.Add(NewMessage(own[0], "assistant", "cevap", start.AddMinutes(1)));
            db.Messages.Add(NewMessage(own[0], "user", "ikinci soru", start.AddMinutes(2)));
            db.Conversations.Add(new Conversation { Id = foreign, UserId = other.Id, CreatedAt = start.AddDays(1) });
            db.Conversations.Add(new Conversation { Id = anonymous, CreatedAt = start.AddDays(2) });
            await db.SaveChangesAsync();
        }

        var first = await client.GetFromJsonAsync<JsonElement>("/api/conversations?limit=2");
        Assert.Equal([own[2], own[1]], first.EnumerateArray().Select(c => c.GetProperty("id").GetGuid()));

        // UTC olmayan imleç de kabul edilir.
        var cursor = first[1].GetProperty("createdAt").GetDateTimeOffset().ToOffset(TimeSpan.FromHours(3));
        var second = await client.GetFromJsonAsync<JsonElement>(
            $"/api/conversations?limit=2&before={Uri.EscapeDataString(cursor.ToString("O"))}");
        var oldest = second[0];
        Assert.Equal(own[0], oldest.GetProperty("id").GetGuid());
        Assert.Equal(FirstChapter, oldest.GetProperty("chapterId").GetString());
        Assert.Equal(new string('a', 59), oldest.GetProperty("title").GetString());
        Assert.Equal(start, oldest.GetProperty("createdAt").GetDateTimeOffset());
        Assert.Equal(start.AddMinutes(2), oldest.GetProperty("lastMessageAt").GetDateTimeOffset());

        var all = await client.GetFromJsonAsync<JsonElement>("/api/conversations?limit=1000");
        var ids = all.EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ToList();
        Assert.True(ids.Count <= 50);
        Assert.DoesNotContain(foreign, ids);
        Assert.DoesNotContain(anonymous, ids);
    }

    [Fact]
    public async Task Feedback_AndReadEndpoints_Work()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var events = await AskAsync(client, new { message = "soru" });
        var messageId = events[0].Data.GetProperty("messageId").GetGuid();

        var feedback = await client.PostAsJsonAsync($"/api/messages/{messageId}/feedback", new { rating = -1, reason = "wrong_source" });
        Assert.Equal(HttpStatusCode.NoContent, feedback.StatusCode);

        var me = await client.GetFromJsonAsync<JsonElement>("/api/me");
        Assert.Equal("test-astronot", me.GetProperty("login").GetString());

        var chapters = await client.GetFromJsonAsync<JsonElement>("/api/chapters");
        Assert.Equal(3, chapters.GetArrayLength());
        var chapter = await client.GetFromJsonAsync<JsonElement>($"/api/chapters/{FirstChapter}");
        Assert.Equal(3, chapter.GetProperty("tasks").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/chapters/yok")).StatusCode);

        var stats = await client.GetFromJsonAsync<JsonElement>("/api/stats");
        Assert.Equal(0, stats.GetProperty("index").GetProperty("chunks").GetInt32());
    }

    [Fact]
    public async Task OtherUsersConversation_IsNotVisible()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var conversationId = Guid.NewGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
            var owner = new User { Id = Guid.NewGuid(), GithubId = 42, GithubLogin = "baskasi" };
            db.Users.Add(owner);
            db.Conversations.Add(new Conversation { Id = conversationId, UserId = owner.Id });
            await db.SaveChangesAsync();
        }

        var response = await client.GetAsync($"/api/conversations/{conversationId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Chapters_ReturnPlanet()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var list = await client.GetFromJsonAsync<JsonElement>("/api/chapters");
        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/chapters/{FirstChapter}");

        Assert.Equal(
            [(11, "ember"), (22, "ocean"), (33, "ice")],
            list.EnumerateArray().Select(c => ReadPlanet(c.GetProperty("planet"))));
        Assert.Equal((11, "ember"), ReadPlanet(detail.GetProperty("planet")));

        static (int, string?) ReadPlanet(JsonElement planet) =>
            (planet.GetProperty("seed").GetInt32(), planet.GetProperty("palette").GetString());
    }

    [Fact]
    public async Task OpenApi_ContainsAllEndpoints_AndChatEventSchemas()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var paths = document.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToHashSet();
        Assert.Subset(paths, new HashSet<string>
        {
            "/api/chat", "/api/conversations/{id}", "/api/chapters", "/api/chapters/{slug}", "/api/quizzes",
            "/api/quizzes/{id}/answers", "/api/conversations",
            "/api/chapters/{slug}/tasks/{key}/check", "/api/chapters/{slug}/tasks/{key}/hints", "/api/me", "/api/me/progress", "/api/messages/{id}/feedback", "/api/stats",
        });
        var schemas = document.GetProperty("components").GetProperty("schemas");
        Assert.True(schemas.TryGetProperty("ChatStreamEvents", out _));
        Assert.True(schemas.TryGetProperty("ChatMetaData", out _));
        Assert.True(schemas.TryGetProperty("Citation", out _));
        Assert.Equal(
            ["verdant", "desert", "ice", "ember", "ocean"],
            schemas.GetProperty("PlanetPalette").GetProperty("enum").EnumerateArray().Select(v => v.GetString()));
    }

    [Fact]
    public async Task Production_HasNoTestUser_AndNoDevEndpoints_EvenWithFrontend()
    {
        var webRoot = Directory.CreateTempSubdirectory("orbitnet-web-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(webRoot.FullName, "index.html"), "<title>OrbitNet</title>");
            await using var factory = CreateFactory("Production", webRoot: webRoot.FullName);
            using var client = factory.CreateClient();

            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me/progress")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/conversations")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/dev/llm-ping")).StatusCode);
            Assert.Contains("OrbitNet", await client.GetStringAsync("/harita"), StringComparison.Ordinal);
        }
        finally
        {
            webRoot.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task LlmPing_ReturnsAnswerFromChatClient()
    {
        await using var factory = CreateFactory(services: s => s.AddSingleton<IChatClient, StubChatClient>());
        using var client = factory.CreateClient();

        var ping = await client.GetFromJsonAsync<JsonElement>("/api/dev/llm-ping");

        Assert.Equal("pong", ping.GetProperty("answer").GetString());
        Assert.Equal("test-model", ping.GetProperty("model").GetString());
    }

    private static async Task<List<(string Name, JsonElement Data)>> AskAsync(HttpClient client, object body)
    {
        using var response = await client.PostAsJsonAsync("/api/chat", body);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        await using var stream = await response.Content.ReadAsStreamAsync();

        var events = new List<(string, JsonElement)>();
        await foreach (var item in SseParser.Create(stream).EnumerateAsync())
        {
            events.Add((item.EventType, JsonDocument.Parse(item.Data).RootElement));
        }

        return events;
    }

    private static async Task<JsonElement> CreateQuizAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/quizzes", new { chapterId = FirstChapter });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>FakeQuizGenerator'da 3 doğru veren seçimler.</summary>
    private static readonly int[] FirstOptionScoresThree = [1, 1, 0, 0, 1];

    /// <summary>Yeni bir quiz çözer ve deneme özetini döner.</summary>
    private static async Task<JsonElement> SolveAsync(HttpClient client, int[] selected) =>
        await CompleteAsync(client, await CreateQuizAsync(client), selected);

    private static async Task<JsonElement> CompleteAsync(HttpClient client, JsonElement quiz, int[] selected)
    {
        var last = default(JsonElement);
        for (var i = 0; i < selected.Length; i++)
        {
            last = await ReadAsync(await AnswerAsync(client, quiz, i, selected[i]));
        }

        return last.GetProperty("attempt");
    }

    private static Task<HttpResponseMessage> AnswerAsync(
        HttpClient client, JsonElement quiz, int question, int selectedIndex) =>
        client.PostAsJsonAsync(
            $"/api/quizzes/{quiz.GetProperty("id").GetGuid()}/answers",
            new { questionId = quiz.GetProperty("questions")[question].GetProperty("id").GetGuid(), selectedIndex });

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<int> TotalPointsAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/me/progress")).GetProperty("totalPoints").GetInt32();

    private static async Task<JsonElement> ChapterProgressAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/chapters/{FirstChapter}")).GetProperty("progress");

    /// <summary>Veritabanı testler arasında ortak; ilerleme sıfırdan başlamalı.</summary>
    private static async Task ResetProgressAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        await db.UserTaskProgress.ExecuteDeleteAsync();
        await db.UserChapterProgress.ExecuteDeleteAsync();
    }

    /// <summary>Production'da migration ve seed çalışmadığı için veri önce Development ile hazırlanır.</summary>
    private async Task PrepareDatabaseAsync()
    {
        await using var development = CreateFactory();
        using var _ = development.CreateClient();
    }

    private static Message NewMessage(Guid conversationId, string role, string content, DateTimeOffset at) =>
        new() { Id = Guid.NewGuid(), ConversationId = conversationId, Role = role, Content = content, CreatedAt = at };

    private sealed class EmptyRetriever : IRetriever
    {
        public Task<IReadOnlyList<RetrievedChunk>> RetrieveAsync(
            RewrittenQuery query, RetrievalOptions options, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<RetrievedChunk>>([]);
    }

    private sealed class FailingGenerator : IAnswerGenerator
    {
        public async IAsyncEnumerable<string> GenerateAsync(
            RagQuery query, BuiltContext context, [EnumeratorCancellation] CancellationToken ct)
        {
            yield return "yarım";
            await Task.Yield();
            throw new HttpRequestException("gizli ayrıntı");
        }
    }

    private sealed class EndlessGenerator : IAnswerGenerator
    {
        public TaskCompletionSource Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async IAsyncEnumerable<string> GenerateAsync(
            RagQuery query, BuiltContext context, [EnumeratorCancellation] CancellationToken ct)
        {
            using var registration = ct.Register(() => Cancelled.TrySetResult());
            while (true)
            {
                yield return "parça ";
                await Task.Delay(20, ct);
            }
        }
    }

    private sealed class StubChatClient : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "pong")));

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
