using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Infrastructure.Tests;

public sealed partial class ApiContractTests
{
    private const string SecondChapter = "test-bolum-2";

    private static readonly string[] TaskKeys =
        ["gorev-1-1", "gorev-1-2", "gorev-1-3"];

    [Fact]
    public async Task Chapter_ReturnsTasks_WithoutAnswersHintsOrSolution()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await ResetProgressAsync(factory);
        await SetExerciseAsync(factory, new TaskExercise(
            "soru", "a {{_}} b", ["gizli-cevap"], ["gizli-ipucu-1", "gizli-ipucu-2"], "gizli-cozum"));

        var body = await client.GetStringAsync($"/api/chapters/{FirstChapter}");

        Assert.DoesNotContain("gizli", body, StringComparison.Ordinal);
        Assert.DoesNotContain("acceptedAnswers", body, StringComparison.Ordinal);
        var tasks = JsonDocument.Parse(body).RootElement.GetProperty("tasks");
        Assert.Equal(TaskKeys, tasks.EnumerateArray().Select(t => t.GetProperty("key").GetString()));
        var task = tasks[0];
        Assert.Equal(2, task.GetProperty("starterQuestions").GetArrayLength());
        Assert.Equal(2, task.GetProperty("exercise").GetProperty("hintCount").GetInt32());
        Assert.Equal("a {{_}} b", task.GetProperty("exercise").GetProperty("code").GetString());
        Assert.Equal(JsonValueKind.Null, task.GetProperty("progress").ValueKind);
    }

    [Theory]
    [InlineData("AddDbContextFactory<Blog>", true)]
    [InlineData("  Add DbContext\tFactory < Blog >\r\n", true)]
    [InlineData("adddbcontextfactory<Blog>", false)]
    [InlineData("AddDbContext<Blog>", false)]
    public async Task TaskCheck_IgnoresWhitespace_ButNotCase(string answer, bool expected)
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await ResetProgressAsync(factory);
        await SetExerciseAsync(factory, new TaskExercise(
            "soru", "{{_}}", ["AddDbContextFactory <Blog>"], ["ipucu"], "çözüm"));

        Assert.Equal(expected, await CheckAsync(client, TaskKeys[0], answer));

        var progress = await TaskProgressAsync(client, 0);
        Assert.Equal(expected ? "completed" : "in_progress", progress.GetProperty("status").GetString());
    }

    [Fact]
    public async Task TaskHints_ComeInOrder_AndSolutionCompletesTask()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await ResetProgressAsync(factory);
        var points = await TotalPointsAsync(client);

        var first = await ReadAsync(await HintAsync(client, TaskKeys[0], 0));
        var second = await ReadAsync(await HintAsync(client, TaskKeys[0], 1));
        await ReadAsync(await HintAsync(client, TaskKeys[0], 0));

        Assert.Contains("Birinci ipucu", first.GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.Contains("İkinci ipucu", second.GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.False(second.GetProperty("isSolution").GetBoolean());
        Assert.Equal(JsonValueKind.Null, second.GetProperty("answer").ValueKind);
        var progress = await TaskProgressAsync(client, 0);
        Assert.Equal("in_progress", progress.GetProperty("status").GetString());
        Assert.Equal(2, progress.GetProperty("hintsUsed").GetInt32());
        Assert.False(progress.GetProperty("solutionRevealed").GetBoolean());

        var solution = await ReadAsync(await HintAsync(client, TaskKeys[0], 2));

        Assert.True(solution.GetProperty("isSolution").GetBoolean());
        Assert.Equal("fixture-cevap", solution.GetProperty("answer").GetString());
        progress = await TaskProgressAsync(client, 0);
        Assert.Equal("completed", progress.GetProperty("status").GetString());
        Assert.Equal(3, progress.GetProperty("hintsUsed").GetInt32());
        Assert.True(progress.GetProperty("solutionRevealed").GetBoolean());
        Assert.True(await CheckAsync(client, TaskKeys[0], "fixture-cevap"));
        Assert.Equal(points, await TotalPointsAsync(client));

        Assert.Equal(HttpStatusCode.BadRequest, (await HintAsync(client, TaskKeys[0], 3)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await HintAsync(client, TaskKeys[0], -1)).StatusCode);
    }

    [Fact]
    public async Task TaskPoints_DependOnHints_AndAreGivenOnce()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await ResetProgressAsync(factory);
        var points = await TotalPointsAsync(client);

        var checks = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => CheckAsync(client, TaskKeys[0], "fixture-cevap")));
        Assert.All(checks, Assert.True);
        Assert.Equal(points + 15, await TotalPointsAsync(client));

        await ReadAsync(await HintAsync(client, TaskKeys[1], 0));
        await CheckAsync(client, TaskKeys[1], "fixture-cevap");
        await CheckAsync(client, TaskKeys[1], "fixture-cevap");
        Assert.Equal(points + 25, await TotalPointsAsync(client));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Chapter_CompletesOnce_WhenTasksAndQuizAreDone_InEitherOrder(bool quizFirst)
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await ResetProgressAsync(factory);
        Assert.Equal(0, await CommunicationLevelAsync(client));
        var points = await TotalPointsAsync(client);

        if (quizFirst)
        {
            await SolveAsync(client, FirstOptionScoresThree);
        }

        await CheckAsync(client, TaskKeys[0], "fixture-cevap");
        await CheckAsync(client, TaskKeys[1], "fixture-cevap");
        Assert.Equal("in_progress", (await ChapterProgressAsync(client)).GetProperty("status").GetString());
        await CheckAsync(client, TaskKeys[2], "fixture-cevap");

        if (!quizFirst)
        {
            Assert.Equal("in_progress", (await ChapterProgressAsync(client)).GetProperty("status").GetString());
            await SolveAsync(client, FirstOptionScoresThree);
        }

        var progress = await ChapterProgressAsync(client);
        Assert.Equal("completed", progress.GetProperty("status").GetString());
        var completedAt = progress.GetProperty("completedAt").GetDateTimeOffset();
        Assert.Equal(1, await CommunicationLevelAsync(client));
        // 3 görev × 15 + 3 doğru × 10 + bölüm 50.
        Assert.Equal(points + 125, await TotalPointsAsync(client));
        var summary = (await client.GetFromJsonAsync<JsonElement>("/api/chapters"))[0];
        Assert.Equal(3, summary.GetProperty("taskCount").GetInt32());
        Assert.Equal(3, summary.GetProperty("tasksCompleted").GetInt32());

        await SolveAsync(client, FirstOptionScoresThree);
        await CheckAsync(client, TaskKeys[2], "fixture-cevap");

        Assert.Equal(points + 155, await TotalPointsAsync(client));
        Assert.Equal(completedAt, (await ChapterProgressAsync(client)).GetProperty("completedAt").GetDateTimeOffset());
        await ResetProgressAsync(factory);
    }

    [Fact]
    public async Task Chapter_WhenLastTaskAndLastAnswerArriveTogether_IsCompleted()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        for (var round = 0; round < 5; round++)
        {
            await ResetProgressAsync(factory);
            await CheckAsync(client, TaskKeys[0], "fixture-cevap");
            await CheckAsync(client, TaskKeys[1], "fixture-cevap");
            var quiz = await CreateQuizAsync(client);
            for (var i = 0; i < 4; i++)
            {
                (await AnswerAsync(client, quiz, i, FirstOptionScoresThree[i])).EnsureSuccessStatusCode();
            }

            await Task.WhenAll(
                AnswerAsync(client, quiz, 4, FirstOptionScoresThree[4]),
                CheckAsync(client, TaskKeys[2], "fixture-cevap"));

            Assert.Equal("completed", (await ChapterProgressAsync(client)).GetProperty("status").GetString());
        }

        await ResetProgressAsync(factory);
    }

    [Fact]
    public async Task Tasks_WithoutLogin_WorkOnlyInFirstChapter_AndSaveNothing()
    {
        await PrepareDatabaseAsync();
        await using var factory = CreateFactory("Production");
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var before = (db.XpEvents.Count(), db.UserTaskProgress.Count(), db.UserChapterProgress.Count());

        Assert.True(await CheckAsync(client, TaskKeys[0], "fixture-cevap"));
        var solution = await ReadAsync(await HintAsync(client, TaskKeys[0], 2));

        Assert.True(solution.GetProperty("isSolution").GetBoolean());
        Assert.Equal(before, (db.XpEvents.Count(), db.UserTaskProgress.Count(), db.UserChapterProgress.Count()));
        var check = await client.PostAsJsonAsync(
            $"/api/chapters/{SecondChapter}/tasks/gorev-2-1/check", new { answer = "fixture-cevap" });
        var hint = await client.PostAsJsonAsync(
            $"/api/chapters/{SecondChapter}/tasks/gorev-2-1/hints", new { index = 0 });
        Assert.Equal(HttpStatusCode.Unauthorized, check.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, hint.StatusCode);
    }

    [Theory]
    [InlineData("yok/tasks/gorev-1-1/check", """{ "answer": "x" }""", HttpStatusCode.NotFound)]
    [InlineData("test-bolum-1/tasks/yok/check", """{ "answer": "x" }""", HttpStatusCode.NotFound)]
    [InlineData("test-bolum-1/tasks/gorev-1-1/check", """{ "answer": " " }""", HttpStatusCode.BadRequest)]
    [InlineData("test-bolum-1/tasks/gorev-1-1/hints", "{}", HttpStatusCode.BadRequest)]
    public async Task Tasks_WithInvalidRequest_ReturnProblemDetails(string path, string body, HttpStatusCode expected)
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/chapters/{path}", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>İlk bölümün ilk görevini değiştirir; sonraki fabrika açılışında seeder geri yazar.</summary>
    private static async Task SetExerciseAsync(WebApplicationFactory<Program> factory, TaskExercise exercise)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        var task = await db.ChapterTasks.SingleAsync(t => t.Key == TaskKeys[0]);
        task.Exercise = exercise.ToJson();
        await db.SaveChangesAsync();
    }

    private static async Task<bool> CheckAsync(HttpClient client, string key, string answer) =>
        (await ReadAsync(await client.PostAsJsonAsync(
            $"/api/chapters/{FirstChapter}/tasks/{key}/check", new { answer })))
        .GetProperty("correct").GetBoolean();

    private static Task<HttpResponseMessage> HintAsync(HttpClient client, string key, int index) =>
        client.PostAsJsonAsync($"/api/chapters/{FirstChapter}/tasks/{key}/hints", new { index });

    private static async Task<JsonElement> TaskProgressAsync(HttpClient client, int task) =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/chapters/{FirstChapter}"))
        .GetProperty("tasks")[task].GetProperty("progress");

    private static async Task<int> CommunicationLevelAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/me"))
        .GetProperty("communicationLevel").GetProperty("current").GetInt32();
}
