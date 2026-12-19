using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Web;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrbitNet.Core.Quiz;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Infrastructure.Tests;

/// <summary>GitHub girişi, günlük limitler, bütçe sigortası ve sunucudan dönen puanlar.</summary>
public sealed partial class ApiContractTests
{
    /// <summary>Europe/Istanbul gece yarısından (21:00 UTC) hemen önce.</summary>
    private static readonly DateTimeOffset BeforeMidnight = new(2030, 1, 10, 20, 59, 0, TimeSpan.Zero);

    private WebApplicationFactory<Program> CreateLimitFactory(
        string environment, FakeClock clock, Dictionary<string, string> settings, Action<IServiceCollection>? services = null) =>
        CreateFactory(
            environment,
            s =>
            {
                s.AddSingleton<TimeProvider>(clock);
                services?.Invoke(s);
            },
            settings: settings);

    private static async Task ResetUsageAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        await db.RateLimitEvents.ExecuteDeleteAsync();
        // Bütçe testlerinin sahte saatle yazdığı mesajlar birbirinin toplamına karışmasın.
        await db.Messages.Where(m => m.CreatedAt >= FakeEra).ExecuteDeleteAsync();
        await db.Conversations.Where(c => c.CreatedAt >= FakeEra).ExecuteDeleteAsync();
    }

    /// <summary>OAuth bağıl çerezi SameSite=None olduğu için yalnızca https üzerinden geri gelir.</summary>
    private static readonly WebApplicationFactoryClientOptions HttpsNoRedirect =
        new() { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") };

    private static readonly DateTimeOffset FakeEra = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static async Task<HttpResponseMessage> PostChatAsync(HttpClient client, string message = "DbContext nedir?")
    {
        var response = await client.PostAsJsonAsync("/api/chat", new { message });
        if (response.IsSuccessStatusCode)
        {
            // Akış okunmadan kapatılırsa cevap yarım kalır; testler tam akışı bekler.
            await response.Content.ReadAsStringAsync();
        }

        return response;
    }

    private static async Task<JsonElement> ProblemAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    // --- günlük hak ---

    [Fact]
    public async Task Chat_WithoutLogin_IsLimitedPerDay_ThenResetsAtIstanbulMidnight()
    {
        await PrepareDatabaseAsync();
        var clock = new FakeClock(BeforeMidnight);
        await using var factory = CreateLimitFactory("Production", clock, new() { ["Limits:AnonymousQuestionsPerDay"] = "2" });
        using var client = factory.CreateClient();
        await ResetUsageAsync(factory);

        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(client)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(client)).StatusCode);
        var limited = await PostChatAsync(client);

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal("application/problem+json", limited.Content.Headers.ContentType?.MediaType);
        var problem = await ProblemAsync(limited);
        Assert.Equal(429, problem.GetProperty("status").GetInt32());
        Assert.Equal("daily_limit", problem.GetProperty("code").GetString());
        Assert.Equal("60", limited.Headers.GetValues("Retry-After").Single());

        clock.Now = BeforeMidnight.AddMinutes(1);
        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(client)).StatusCode);
    }

    [Fact]
    public async Task Chat_WithoutLogin_DeletingCookie_DoesNotResetLimit()
    {
        await PrepareDatabaseAsync();
        var clock = new FakeClock(BeforeMidnight);
        await using var factory = CreateLimitFactory("Production", clock, new() { ["Limits:AnonymousQuestionsPerDay"] = "1" });
        await ResetUsageAsync(factory);
        using var first = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(first)).StatusCode);

        using var withoutCookie = factory.CreateClient();
        using var tampered = factory.CreateClient();
        tampered.DefaultRequestHeaders.Add("Cookie", $"orbitnet_anon={Guid.NewGuid():N}.sahte-imza");

        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostChatAsync(withoutCookie)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostChatAsync(tampered)).StatusCode);
    }

    [Fact]
    public async Task Chat_WithTamperedCookie_IssuesNewSignedCookie()
    {
        await PrepareDatabaseAsync();
        await using var factory = CreateLimitFactory(
            "Production", new FakeClock(BeforeMidnight), new() { ["Limits:AnonymousQuestionsPerDay"] = "10000" });
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", $"orbitnet_anon={Guid.NewGuid():N}.sahte-imza");

        var response = await PostChatAsync(client);

        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("orbitnet_anon=", StringComparison.Ordinal));
        Assert.DoesNotContain("sahte-imza", cookie, StringComparison.Ordinal);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Chat_SignedIn_IsLimitedPerUser_AndRejectedRequestsSaveNothing()
    {
        var clock = new FakeClock(BeforeMidnight);
        await using var factory = CreateLimitFactory("Development", clock, new() { ["Limits:UserQuestionsPerDay"] = "2" });
        using var client = factory.CreateClient();
        await ResetUsageAsync(factory);
        await PostChatAsync(client);
        await PostChatAsync(client);
        var before = await CountConversationsAsync(factory);

        var limited = await PostChatAsync(client, "üçüncü");

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal(before, await CountConversationsAsync(factory));
        var me = await client.GetFromJsonAsync<JsonElement>("/api/me");
        Assert.Equal(0, me.GetProperty("limits").GetProperty("questions").GetProperty("remaining").GetInt32());
    }

    [Fact]
    public async Task Chat_UnknownConversation_Returns404_WithoutSpendingTheLimit()
    {
        var clock = new FakeClock(BeforeMidnight);
        await using var factory = CreateLimitFactory("Development", clock, new() { ["Limits:UserQuestionsPerDay"] = "1" });
        using var client = factory.CreateClient();
        await ResetUsageAsync(factory);

        var missing = await client.PostAsJsonAsync("/api/chat", new { message = "x", conversationId = Guid.NewGuid() });
        var invalid = await client.PostAsJsonAsync("/api/chat", new { message = "" });

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(client)).StatusCode);
    }

    [Fact]
    public async Task Limits_ReportRemaining_ForAnonymousAndSignedIn()
    {
        await PrepareDatabaseAsync();
        var clock = new FakeClock(BeforeMidnight);
        var settings = new Dictionary<string, string>
        {
            ["Limits:AnonymousQuestionsPerDay"] = "5",
            ["Limits:UserQuestionsPerDay"] = "30",
            ["Limits:UserQuizzesPerDay"] = "5",
        };
        await using var anonymousFactory = CreateLimitFactory("Production", clock, settings);
        await using var userFactory = CreateLimitFactory("Development", clock, settings);
        await ResetUsageAsync(anonymousFactory);
        using var anonymous = anonymousFactory.CreateClient();
        using var user = userFactory.CreateClient();

        var before = await anonymous.GetFromJsonAsync<JsonElement>("/api/limits");
        await PostChatAsync(anonymous);
        var after = await anonymous.GetFromJsonAsync<JsonElement>("/api/limits");
        var me = await user.GetFromJsonAsync<JsonElement>("/api/me");

        Assert.Equal(5, before.GetProperty("questions").GetProperty("remaining").GetInt32());
        Assert.Equal(4, after.GetProperty("questions").GetProperty("remaining").GetInt32());
        Assert.Equal(5, after.GetProperty("questions").GetProperty("limit").GetInt32());
        Assert.Equal(BeforeMidnight.AddMinutes(1), after.GetProperty("resetsAt").GetDateTimeOffset());
        var limits = me.GetProperty("limits");
        Assert.Equal(30, limits.GetProperty("questions").GetProperty("limit").GetInt32());
        Assert.Equal(5, limits.GetProperty("quizzes").GetProperty("limit").GetInt32());
    }

    [Fact]
    public async Task Quiz_IsLimitedPerDay_AndFailedGenerationIsRefunded()
    {
        var clock = new FakeClock(BeforeMidnight);
        await using var factory = CreateLimitFactory("Development", clock, new() { ["Limits:UserQuizzesPerDay"] = "1" });
        using var client = factory.CreateClient();
        await ResetUsageAsync(factory);

        (await client.PostAsJsonAsync("/api/quizzes", new { chapterId = FirstChapter })).EnsureSuccessStatusCode();
        var limited = await client.PostAsJsonAsync("/api/quizzes", new { chapterId = FirstChapter });

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal("daily_limit", (await ProblemAsync(limited)).GetProperty("code").GetString());

        await using var failing = CreateLimitFactory(
            "Development", clock, new() { ["Limits:UserQuizzesPerDay"] = "1" },
            s => s.AddSingleton<IQuizGenerator, EmptyQuizGenerator>());
        using var failingClient = failing.CreateClient();
        await ResetUsageAsync(failing);
        for (var i = 0; i < 2; i++)
        {
            var response = await failingClient.PostAsJsonAsync("/api/quizzes", new { chapterId = FirstChapter });
            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        }
    }

    // --- bütçe sigortası ---

    [Fact]
    public async Task Chat_WhenDailyTokenBudgetIsSpent_Returns503_UntilNextDay_AndKeepsUserLimit()
    {
        var clock = new FakeClock(BeforeMidnight);
        await using var factory = CreateLimitFactory(
            "Development", clock, new() { ["Budget:DailyTokenLimit"] = "100", ["Limits:UserQuestionsPerDay"] = "3" });
        using var client = factory.CreateClient();
        await ResetUsageAsync(factory);
        await SeedAssistantUsageAsync(factory, BeforeMidnight.AddHours(-1), input: 60, output: 30);
        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(client)).StatusCode);

        await SeedAssistantUsageAsync(factory, BeforeMidnight.AddHours(-2), input: 5, output: 5);
        var refused = await PostChatAsync(client);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, refused.StatusCode);
        var problem = await ProblemAsync(refused);
        Assert.Equal("daily_budget", problem.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        Assert.Equal("60", refused.Headers.GetValues("Retry-After").Single());
        var me = await client.GetFromJsonAsync<JsonElement>("/api/me");
        Assert.Equal(2, me.GetProperty("limits").GetProperty("questions").GetProperty("remaining").GetInt32());

        clock.Now = BeforeMidnight.AddMinutes(1);
        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(client)).StatusCode);
    }

    [Fact]
    public async Task Chat_WhenEstimatedCostIsSpent_Returns503()
    {
        var clock = new FakeClock(BeforeMidnight);
        await using var factory = CreateLimitFactory(
            "Development",
            clock,
            new()
            {
                ["Budget:DailyTokenLimit"] = "0",
                ["Budget:DailyCostLimitUsd"] = "1",
                ["Budget:InputUsdPerMillionTokens"] = "1",
                ["Budget:OutputUsdPerMillionTokens"] = "5",
            });
        using var client = factory.CreateClient();
        await ResetUsageAsync(factory);
        await SeedAssistantUsageAsync(factory, BeforeMidnight.AddHours(-1), input: 500_000, output: 80_000);
        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(client)).StatusCode);

        await SeedAssistantUsageAsync(factory, BeforeMidnight.AddHours(-1), input: 100_000, output: 0);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await PostChatAsync(client)).StatusCode);
    }

    [Fact]
    public async Task Chat_IncompleteAnswers_DoNotCountTowardBudget()
    {
        var clock = new FakeClock(BeforeMidnight);
        await using var factory = CreateLimitFactory("Development", clock, new() { ["Budget:DailyTokenLimit"] = "100" });
        using var client = factory.CreateClient();
        await ResetUsageAsync(factory);
        await SeedAssistantUsageAsync(factory, BeforeMidnight.AddHours(-1), input: null, output: null);

        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(client)).StatusCode);
    }

    // --- GitHub girişi ---

    [Fact]
    public async Task Login_WithoutGitHubSettings_Returns503()
    {
        await using var factory = CreateFactory("Production");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/auth/login");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Login_InDevelopment_RedirectsBackWithoutGitHub()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient(HttpsNoRedirect);

        var response = await client.GetAsync("/auth/login?returnUrl=/sohbet");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/sohbet", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task GitHubLogin_LinksAnonymousConversations_CreatesUserOnce_AndLogsOut()
    {
        await PrepareDatabaseAsync();
        await using var factory = CreateGitHubFactory(out var github);
        using var client = factory.CreateClient(HttpsNoRedirect);
        using var other = factory.CreateClient(HttpsNoRedirect);
        await ResetUsageAsync(factory);

        var mine = await AskAndGetConversationAsync(client);
        var strangers = await AskAndGetConversationAsync(other);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);

        var home = await SignInAsync(client, "/sohbet");

        Assert.Equal("/sohbet", home);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/me");
        Assert.Equal("octo", me.GetProperty("login").GetString());
        Assert.Equal("https://avatars.example/octo.png", me.GetProperty("avatarUrl").GetString());
        var userId = me.GetProperty("id").GetGuid();
        var list = await client.GetFromJsonAsync<JsonElement>("/api/conversations");
        Assert.Contains(list.EnumerateArray(), c => c.GetProperty("id").GetGuid() == mine);
        Assert.DoesNotContain(list.EnumerateArray(), c => c.GetProperty("id").GetGuid() == strangers);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
            var linked = await db.Conversations.AsNoTracking().SingleAsync(c => c.Id == mine);
            Assert.Equal(userId, linked.UserId);
            Assert.Null(linked.AnonId);
            var foreign = await db.Conversations.AsNoTracking().SingleAsync(c => c.Id == strangers);
            Assert.Null(foreign.UserId);
        }

        // Aynı hesapla ikinci giriş yeni kullanıcı açmaz; değişen profil güncellenir.
        github.Login = "octo-yeni";
        await client.PostAsync("/auth/logout", null);
        await SignInAsync(client, "/");
        var again = await client.GetFromJsonAsync<JsonElement>("/api/me");
        Assert.Equal(userId, again.GetProperty("id").GetGuid());
        Assert.Equal("octo-yeni", again.GetProperty("login").GetString());

        var logout = await client.PostAsync("/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);
    }

    [Theory]
    [InlineData("//evil.example", "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("/bolumler/x", "/bolumler/x")]
    public async Task GitHubLogin_OnlyRedirectsToLocalPaths(string returnUrl, string expected)
    {
        await PrepareDatabaseAsync();
        await using var factory = CreateGitHubFactory(out _);
        using var client = factory.CreateClient(HttpsNoRedirect);

        Assert.Equal(expected, await SignInAsync(client, returnUrl));
    }

    [Fact]
    public async Task GitHubLogin_AnonymousLimitStaysSeparateFromUserLimit()
    {
        await PrepareDatabaseAsync();
        await using var factory = CreateGitHubFactory(out _, new() { ["Limits:AnonymousQuestionsPerDay"] = "1", ["Limits:UserQuestionsPerDay"] = "2" });
        using var client = factory.CreateClient(HttpsNoRedirect);
        await ResetUsageAsync(factory);
        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(client)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostChatAsync(client)).StatusCode);

        await SignInAsync(client, "/");

        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(client)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostChatAsync(client)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostChatAsync(client)).StatusCode);
    }

    private WebApplicationFactory<Program> CreateGitHubFactory(
        out FakeGitHub github, Dictionary<string, string>? extra = null)
    {
        var fake = github = new FakeGitHub();
        var settings = new Dictionary<string, string>
        {
            ["Auth:GitHub:ClientId"] = "test-client",
            ["Auth:GitHub:ClientSecret"] = "test-secret",
            ["Limits:AnonymousQuestionsPerDay"] = "10000",
        };
        foreach (var (key, value) in extra ?? [])
        {
            settings[key] = value;
        }

        // Backchannel, OAuth'un kendi post-configure adımında kurulur; BackchannelHttpHandler artık etkisizdir.
        return CreateFactory(
            "Production",
            s => s.PostConfigure<OAuthOptions>("GitHub", o => o.Backchannel = new HttpClient(fake)),
            settings: settings);
    }

    /// <summary>Giriş akışının tamamı: yönlendirme, callback, çerez. Son yönlendirmenin adresini döner.</summary>
    private static async Task<string?> SignInAsync(HttpClient client, string returnUrl)
    {
        var login = await client.GetAsync($"/auth/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        Assert.True(login.StatusCode == HttpStatusCode.Redirect, await login.Content.ReadAsStringAsync());
        var authorize = login.Headers.Location!;
        Assert.Equal("github.com", authorize.Host);
        var query = HttpUtility.ParseQueryString(authorize.Query);
        Assert.Equal("test-client", query["client_id"]);
        Assert.Empty(query["scope"] ?? string.Empty);

        var callback = await client.GetAsync(
            $"/auth/callback?code=kod&state={Uri.EscapeDataString(query["state"]!)}");
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        return callback.Headers.Location?.OriginalString;
    }

    private static async Task<Guid> AskAndGetConversationAsync(HttpClient client)
    {
        var events = await AskAsync(client, new { message = "DbContext nedir?" });
        return events[0].Data.GetProperty("conversationId").GetGuid();
    }

    private static async Task<int> CountConversationsAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>().Conversations.CountAsync();
    }

    private static async Task SeedAssistantUsageAsync(
        WebApplicationFactory<Program> factory, DateTimeOffset at, int? input, int? output)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var conversation = new Conversation { Id = Guid.NewGuid(), CreatedAt = at };
        db.Conversations.Add(conversation);
        db.Messages.Add(new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = "assistant",
            Content = "cevap",
            CreatedAt = at,
            IsComplete = input is not null,
            InputTokens = input,
            OutputTokens = output,
        });
        await db.SaveChangesAsync();
    }

    // --- sunucudan dönen puanlar ---

    [Fact]
    public async Task TaskCheck_ReturnsEarnedPoints_OnlyOnFirstCompletion()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await ResetProgressAsync(factory);
        await SetExerciseAsync(factory, new TaskExercise("soru", "a {{_}} b", ["dogru"], ["ipucu"], "cozum"));
        var path = $"/api/chapters/{FirstChapter}/tasks/{TaskKeys[0]}";

        var wrong = await ReadAsync(await client.PostAsJsonAsync($"{path}/check", new { answer = "yanlis" }));
        await ReadAsync(await client.PostAsJsonAsync($"{path}/hints", new { index = 0 }));
        var hinted = await ReadAsync(await client.PostAsJsonAsync($"{path}/check", new { answer = "dogru" }));
        var repeated = await ReadAsync(await client.PostAsJsonAsync($"{path}/check", new { answer = "dogru" }));

        Assert.Equal(0, wrong.GetProperty("pointsEarned").GetInt32());
        Assert.Equal(10, hinted.GetProperty("pointsEarned").GetInt32());
        Assert.Equal(0, repeated.GetProperty("pointsEarned").GetInt32());
    }

    [Fact]
    public async Task TaskCheck_WithoutLogin_EarnsNothing()
    {
        await PrepareDatabaseAsync();
        await using var factory = CreateFactory("Production");
        using var client = factory.CreateClient();

        var result = await ReadAsync(await client.PostAsJsonAsync(
            $"/api/chapters/{FirstChapter}/tasks/{TaskKeys[0]}/check", new { answer = "fixture-cevap" }));

        Assert.True(result.GetProperty("correct").GetBoolean());
        Assert.Equal(0, result.GetProperty("pointsEarned").GetInt32());
    }

    [Fact]
    public async Task Quiz_ReturnsRules_AndPointsPerAnswer_AndChapterCompletionPoints()
    {
        await using var factory = CreateFactory(settings: new Dictionary<string, string> { ["Quiz:PassScore"] = "4" });
        using var client = factory.CreateClient();
        await ResetProgressAsync(factory);

        var chapter = await client.GetFromJsonAsync<JsonElement>($"/api/chapters/{FirstChapter}");
        Assert.Equal(JsonValueKind.Null, chapter.GetProperty("completionPoints").ValueKind);
        var rules = chapter.GetProperty("quiz");
        Assert.Equal(5, rules.GetProperty("questionCount").GetInt32());
        Assert.Equal(4, rules.GetProperty("passScore").GetInt32());
        Assert.Equal(10, rules.GetProperty("pointsPerCorrectAnswer").GetInt32());

        var quiz = await CreateQuizAsync(client);
        Assert.Equal(4, quiz.GetProperty("rules").GetProperty("passScore").GetInt32());
        var correct = await CorrectAnswersAsync(factory, quiz);
        var wrong = await ReadAsync(await AnswerAsync(client, quiz, 0, (correct[0] + 1) % 2));
        var right = await ReadAsync(await AnswerAsync(client, quiz, 1, correct[1]));

        Assert.False(wrong.GetProperty("isCorrect").GetBoolean());
        Assert.Equal(0, wrong.GetProperty("pointsEarned").GetInt32());
        Assert.Equal(10, right.GetProperty("pointsEarned").GetInt32());
    }

    [Fact]
    public async Task Quiz_WithoutLogin_AnswersEarnNoPoints()
    {
        await PrepareDatabaseAsync();
        await using var factory = CreateFactory("Production");
        using var client = factory.CreateClient();
        var quiz = await CreateQuizAsync(client);
        var correct = await CorrectAnswersAsync(factory, quiz);

        var answer = await ReadAsync(await AnswerAsync(client, quiz, 0, correct[0]));

        Assert.True(answer.GetProperty("isCorrect").GetBoolean());
        Assert.Equal(0, answer.GetProperty("pointsEarned").GetInt32());
    }

    private sealed class FakeClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class EmptyQuizGenerator : IQuizGenerator
    {
        public Task<IReadOnlyList<QuizQuestionDraft>> GenerateAsync(QuizRequest request, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<QuizQuestionDraft>>([]);
    }

    /// <summary>GitHub'ın token ve kullanıcı uçlarını taklit eder; ağa çıkılmaz.</summary>
    internal sealed class FakeGitHub : HttpMessageHandler
    {
        public string Login { get; set; } = "octo";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsoluteUri;
            var json = path.StartsWith("https://github.com/login/oauth/access_token", StringComparison.Ordinal)
                ? """{"access_token":"jeton","token_type":"bearer","scope":""}"""
                : path.StartsWith("https://api.github.com/user", StringComparison.Ordinal)
                    ? $$"""{"id":4242,"login":"{{Login}}","avatar_url":"https://avatars.example/octo.png"}"""
                    : null;
            return Task.FromResult(json is null
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json"),
                });
        }
    }
}
