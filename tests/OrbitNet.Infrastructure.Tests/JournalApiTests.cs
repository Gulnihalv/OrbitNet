using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using OrbitNet.Infrastructure.Data;

namespace OrbitNet.Infrastructure.Tests;

public sealed partial class ApiContractTests
{
    [Fact]
    public async Task Progress_ReportsStatsBadgesAndActivity()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await ResetProgressAsync(factory);
        await ResetActivityAsync(factory);

        var empty = await ReadAsync(await client.GetAsync("/api/me/progress"));

        var stats = empty.GetProperty("stats");
        Assert.Equal(0, stats.GetProperty("streakDays").GetInt32());
        Assert.Equal(0, stats.GetProperty("tasksCompleted").GetInt32());
        Assert.Equal(9, stats.GetProperty("tasksTotal").GetInt32());
        Assert.Equal(JsonValueKind.Null, stats.GetProperty("quizAccuracy").ValueKind);
        Assert.All(empty.GetProperty("badges").EnumerateArray(), b => Assert.False(b.GetProperty("earned").GetBoolean()));
        Assert.Empty(empty.GetProperty("recentActivity").EnumerateArray());

        foreach (var key in TaskKeys)
        {
            Assert.True(await CheckAsync(client, key, "fixture-cevap"));
        }

        // Sahte üretecin doğru şıkları bilinmediği için sorular tek tek denenir.
        var quiz = await CreateQuizAsync(client);
        var correct = await CorrectAnswersAsync(factory, quiz);
        await CompleteAsync(client, quiz, correct);

        var body = await ReadAsync(await client.GetAsync("/api/me/progress"));

        stats = body.GetProperty("stats");
        Assert.Equal(body.GetProperty("totalPoints").GetInt32(), stats.GetProperty("totalPoints").GetInt32());
        Assert.Equal(1, stats.GetProperty("streakDays").GetInt32());
        Assert.Equal(3, stats.GetProperty("tasksCompleted").GetInt32());
        Assert.Equal(1.0, stats.GetProperty("quizAccuracy").GetDouble());
        Assert.Equal(
            [("ilk-inis", true), ("tam-quiz", true)],
            body.GetProperty("badges").EnumerateArray()
                .Select(b => (b.GetProperty("kind").GetString()!, b.GetProperty("earned").GetBoolean())));

        var activity = body.GetProperty("recentActivity").EnumerateArray().ToList();
        Assert.Equal(5, activity.Count);
        Assert.All(activity, a => Assert.Equal(FirstChapter, a.GetProperty("chapterSlug").GetString()));
        Assert.Equal(
            ["chapter_completed", "quiz_attempt", "task_completed", "task_completed", "task_completed"],
            activity.Select(a => a.GetProperty("type").GetString()).Order());
    }

    [Fact]
    public async Task Progress_Streak_CountsUserMessages()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await ResetProgressAsync(factory);
        await ResetActivityAsync(factory);

        await AskAsync(client, new { message = "soru" });

        var body = await ReadAsync(await client.GetAsync("/api/me/progress"));
        Assert.Equal(1, body.GetProperty("stats").GetProperty("streakDays").GetInt32());
    }

    [Fact]
    public async Task Progress_WithoutLogin_Returns401()
    {
        await using var factory = CreateFactory("Production");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/me/progress");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Startup_WithoutWebRoot_ServesApi()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        await using var factory = CreateFactory(webRoot: missing);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/chapters")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/bolumler")).StatusCode);
    }

    /// <summary>Test kullanıcısının sohbet ve quiz geçmişi diğer testlerden kalmasın.</summary>
    private static async Task ResetActivityAsync(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var userId = (await db.Users.SingleAsync(u => u.GithubId == -1)).Id;
        db.QuizAnswers.RemoveRange(
            db.QuizAnswers.Where(a => db.QuizAttempts.Any(t => t.Id == a.AttemptId && t.UserId == userId)));
        db.QuizAttempts.RemoveRange(db.QuizAttempts.Where(a => a.UserId == userId));
        foreach (var conversation in db.Conversations.Where(c => c.UserId == userId))
        {
            conversation.UserId = null;
        }

        db.XpEvents.RemoveRange(db.XpEvents.Where(e => e.UserId == userId));
        await db.SaveChangesAsync();
    }

    private static async Task<int[]> CorrectAnswersAsync(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory, JsonElement quiz)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        return [.. quiz.GetProperty("questions").EnumerateArray()
            .Select(q => db.QuizQuestions.Find(q.GetProperty("id").GetGuid())!.CorrectIndex)];
    }
}
