using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace OrbitNet.Infrastructure.Tests.Remote;

/// <summary>Python RAG servisinin yerine geçen, gerçek bir TCP bağlantısı üzerinden konuşan sahte sunucu.</summary>
public sealed class FakeRagServer : IAsyncDisposable
{
    private readonly WebApplication _app;

    public string BaseUrl { get; }

    /// <summary>Son <c>/answer</c> isteğinin gövdesi.</summary>
    public JsonElement LastAnswerRequest { get; private set; }

    /// <summary>Son <c>/quiz</c> isteğinin gövdesi.</summary>
    public JsonElement LastQuizRequest { get; private set; }

    /// <summary><c>/answer</c> yanıtını yazar; varsayılan: boş 200 akış.</summary>
    public Func<HttpContext, Task> OnAnswer { get; set; } = _ => Task.CompletedTask;

    public Func<HttpContext, Task> OnQuiz { get; set; } = _ => Task.CompletedTask;

    public int HealthStatus { get; set; } = 200;

    /// <summary><c>/health</c> gövdesindeki chunksSha256; null ise alan gönderilmez.</summary>
    public string? ChunksSha256 { get; set; }

    private FakeRagServer(WebApplication app, string baseUrl)
    {
        _app = app;
        BaseUrl = baseUrl;
    }

    public static async Task<FakeRagServer> StartAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();
        FakeRagServer? server = null;

        app.MapPost("/answer", async (HttpContext ctx) =>
        {
            server!.LastAnswerRequest = (await JsonDocument.ParseAsync(ctx.Request.Body)).RootElement.Clone();
            ctx.Response.ContentType = "text/event-stream";
            await server.OnAnswer(ctx);
        });
        app.MapPost("/quiz", async (HttpContext ctx) =>
        {
            server!.LastQuizRequest = (await JsonDocument.ParseAsync(ctx.Request.Body)).RootElement.Clone();
            await server.OnQuiz(ctx);
        });
        app.MapGet("/health", async (HttpContext ctx) =>
        {
            ctx.Response.StatusCode = server!.HealthStatus;
            if (server.HealthStatus == 200)
            {
                await ctx.Response.WriteAsJsonAsync(server.ChunksSha256 is { } hash ? new { chunksSha256 = hash } : (object)new { });
            }
        });

        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        server = new FakeRagServer(app, address);
        return server;
    }

    /// <summary>Tek bir SSE olayı yazar ve hemen gönderir.</summary>
    public static async Task WriteEventAsync(HttpContext ctx, string name, object data)
    {
        await ctx.Response.WriteAsync($"event: {name}\ndata: {JsonSerializer.Serialize(data, JsonSerializerOptions.Web)}\n\n");
        await ctx.Response.Body.FlushAsync();
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();
}
