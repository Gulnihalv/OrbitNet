using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace OrbitNet.Infrastructure.Tests;

public sealed class ApiEndpointTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg18").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    private static WebApplicationFactory<Program> CreateFactory(string environment, string? connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("Llm:Provider", "Ollama");
            builder.UseSetting("Llm:Model", "test-model");
            // Boş değer, Development'ta geliştiricinin user-secrets'ındaki veritabanının kullanılmasını engeller.
            builder.UseSetting("ConnectionStrings:Postgres", connectionString ?? string.Empty);
            builder.UseSetting("Content:ChaptersPath", TestContent.ChaptersPath);
            builder.UseSetting("Limits:Secret", TestContent.Secret);
            // Limit testleri kendi değerlerini verir; diğer testler günlük hakka takılmasın.
            builder.UseSetting("Limits:AnonymousQuestionsPerDay", "10000");
            builder.UseSetting("Limits:AnonymousQuizzesPerDay", "10000");
            builder.UseSetting("Limits:UserQuestionsPerDay", "10000");
            builder.UseSetting("Limits:UserQuizzesPerDay", "10000");
        });

    [Fact]
    public async Task Health_WithReachablePostgres_ReturnsOk()
    {
        await using var factory = CreateFactory("Production", _postgres.GetConnectionString());
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Health_WithoutConnectionString_Returns503()
    {
        await using var factory = CreateFactory("Production", null);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Health_WithUnreachablePostgres_Returns503()
    {
        await using var factory = CreateFactory(
            "Production",
            "Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Theory]
    [InlineData("Development", true)]
    [InlineData("Production", false)]
    public async Task Startup_AppliesMigrations_OnlyInDevelopment(string environment, bool expected)
    {
        await using var factory = CreateFactory(environment, _postgres.GetConnectionString());
        using var client = factory.CreateClient();
        await client.GetAsync("/health");

        await using var connection = new NpgsqlConnection(_postgres.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT to_regclass('public.chapters') IS NOT NULL", connection);

        Assert.Equal(expected, await command.ExecuteScalarAsync());

        if (expected)
        {
            await using var count = new NpgsqlCommand("SELECT count(*) FROM chapters", connection);
            Assert.Equal(3L, await count.ExecuteScalarAsync());
        }
    }

    [Fact]
    public async Task LlmPing_IsNotRegisteredOutsideDevelopment()
    {
        await using var factory = CreateFactory("Production", null);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/dev/llm-ping");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
