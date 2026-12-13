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
public sealed class ApiContractTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string FirstChapter = "ef-core-dbcontext";

    private WebApplicationFactory<Program> CreateFactory(
        string environment = "Development",
        Action<IServiceCollection>? services = null,
        string? webRoot = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("Llm:Provider", "Ollama");
            builder.UseSetting("Llm:Model", "test-model");
            builder.UseSetting("ConnectionStrings:Postgres", postgres.ConnectionString);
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
    public async Task QuizAttempt_ScoresAnswers_AndUpdatesPointsAndProgress()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        // Veritabanı testler arasında ortak; ilerleme sıfırdan başlamalı.
        await using (var cleanup = factory.Services.CreateAsyncScope())
        {
            await cleanup.ServiceProvider.GetRequiredService<OrbitNetDbContext>().UserChapterProgress.ExecuteDeleteAsync();
        }

        var before = await client.GetFromJsonAsync<JsonElement>("/api/me/progress");
        var startPoints = before.GetProperty("totalPoints").GetInt32();

        // FakeQuizGenerator'ın doğru seçenekleri: 1, 1, 0, 1, 0.
        var first = await SolveAsync(client, [1, 1, 0, 0, 1]);

        Assert.Equal(3, first.GetProperty("score").GetInt32());
        Assert.Equal(30, first.GetProperty("pointsEarned").GetInt32());
        Assert.Equal(60, first.GetProperty("communicationLevel").GetInt32());

        // Daha kötü bir deneme puan ekler ama en iyi skoru düşürmez.
        var second = await SolveAsync(client, [1, 0, 1, 0, 1]);

        Assert.Equal(10, second.GetProperty("pointsEarned").GetInt32());
        Assert.Equal(60, second.GetProperty("communicationLevel").GetInt32());

        var after = await client.GetFromJsonAsync<JsonElement>("/api/me/progress");
        Assert.Equal(startPoints + 40, after.GetProperty("totalPoints").GetInt32());
        var progress = after.GetProperty("chapters")[0].GetProperty("progress");
        Assert.Equal("completed", progress.GetProperty("status").GetString());
        Assert.Equal(3, progress.GetProperty("bestScore").GetInt32());
        Assert.Equal(60, progress.GetProperty("communicationLevel").GetInt32());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var attemptId = first.GetProperty("id").GetGuid().ToString();
        Assert.Equal(30, db.XpEvents.Single(e => e.RefId == attemptId).Points);
    }

    [Fact]
    public async Task Quiz_HidesAnswers_AndRejectsIncompleteAttempt()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var quiz = await CreateQuizAsync(client);
        Assert.DoesNotContain("correctIndex", quiz.GetRawText(), StringComparison.Ordinal);

        var response = await client.PostAsJsonAsync(
            $"/api/quizzes/{quiz.GetProperty("id").GetGuid()}/attempts", new { answers = Array.Empty<object>() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task QuizAttempt_IsAllowedOnlyOncePerQuiz_EvenConcurrently()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var quiz = await CreateQuizAsync(client);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SubmitAsync(client, quiz, [1, 1, 0, 1, 0])));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var quizId = quiz.GetProperty("id").GetGuid();
        var attempt = db.QuizAttempts.Single(a => a.QuizId == quizId);
        Assert.Single(db.XpEvents.Where(e => e.RefId == attempt.Id.ToString()));
    }

    [Fact]
    public async Task QuizAttempt_WithoutLogin_ReturnsScore_ButSavesNoPointsOrProgress()
    {
        // Production'da migration ve seed çalışmadığı için veri önce Development ile hazırlanır.
        await using (var development = CreateFactory())
        {
            using var _ = development.CreateClient();
        }

        await using var factory = CreateFactory("Production");
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var xpBefore = db.XpEvents.Count();
        var progressBefore = db.UserChapterProgress.Count();

        var quiz = await CreateQuizAsync(client);
        var response = await SubmitAsync(client, quiz, [1, 1, 0, 0, 1]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3, result.GetProperty("score").GetInt32());
        Assert.Equal(0, result.GetProperty("pointsEarned").GetInt32());
        Assert.Equal(60, result.GetProperty("communicationLevel").GetInt32());
        Assert.Equal(xpBefore, db.XpEvents.Count());
        Assert.Equal(progressBefore, db.UserChapterProgress.Count());
        Assert.Equal(
            HttpStatusCode.Conflict, (await SubmitAsync(client, quiz, [1, 1, 0, 1, 0])).StatusCode);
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
        Assert.Equal(3, chapter.GetProperty("sections").GetArrayLength());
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
    public async Task OpenApi_ContainsAllEndpoints_AndChatEventSchemas()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var paths = document.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToHashSet();
        Assert.Subset(paths, new HashSet<string>
        {
            "/api/chat", "/api/conversations/{id}", "/api/chapters", "/api/chapters/{slug}", "/api/quizzes",
            "/api/quizzes/{id}/attempts", "/api/me", "/api/me/progress", "/api/messages/{id}/feedback", "/api/stats",
        });
        var schemas = document.GetProperty("components").GetProperty("schemas");
        Assert.True(schemas.TryGetProperty("ChatStreamEvents", out _));
        Assert.True(schemas.TryGetProperty("ChatMetaData", out _));
        Assert.True(schemas.TryGetProperty("Citation", out _));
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

    private static async Task<JsonElement> SolveAsync(HttpClient client, int[] selected)
    {
        var response = await SubmitAsync(client, await CreateQuizAsync(client), selected);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<HttpResponseMessage> SubmitAsync(HttpClient client, JsonElement quiz, int[] selected)
    {
        var answers = quiz.GetProperty("questions").EnumerateArray()
            .Select((q, i) => new { questionId = q.GetProperty("id").GetGuid(), selectedIndex = selected[i] });
        return client.PostAsJsonAsync($"/api/quizzes/{quiz.GetProperty("id").GetGuid()}/attempts", new { answers });
    }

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
