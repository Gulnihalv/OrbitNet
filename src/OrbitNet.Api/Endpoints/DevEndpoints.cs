using System.Diagnostics;
using Anthropic.Exceptions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OrbitNet.Infrastructure.Llm;

namespace OrbitNet.Api.Endpoints;

/// <summary>Yalnızca Development ortamında kaydedilir.</summary>
public static class DevEndpoints
{
    private const string PingQuestion = "Tek cümleyle cevapla: .NET nedir?";

    public static IEndpointRouteBuilder MapDevEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/dev").WithTags("Dev");
        group.MapGet("/llm-ping", LlmPingAsync).WithName("LlmPing");
        return app;
    }

    private static async Task<IResult> LlmPingAsync(
        IChatClient chatClient,
        IOptions<LlmOptions> options,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var response = await chatClient.GetResponseAsync(PingQuestion, cancellationToken: cancellationToken);
            stopwatch.Stop();

            return Results.Ok(new LlmPingResponse(
                response.Text,
                response.ModelId ?? options.Value.Model,
                options.Value.Provider.ToString(),
                stopwatch.ElapsedMilliseconds));
        }
        catch (Exception ex) when (ex is HttpRequestException or AnthropicException)
        {
            return Results.Problem(
                title: "LLM'e ulaşılamadı.",
                detail: ex.Message,
                statusCode: StatusCodes.Status502BadGateway);
        }
    }

    public sealed record LlmPingResponse(string Answer, string Model, string Provider, long ElapsedMs);
}
