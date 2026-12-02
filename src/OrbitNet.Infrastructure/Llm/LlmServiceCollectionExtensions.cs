using Anthropic;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OllamaSharp;

namespace OrbitNet.Infrastructure.Llm;

public static class LlmServiceCollectionExtensions
{
    private const string DefaultOllamaEndpoint = "http://localhost:11434";

    /// <summary>
    /// <c>Llm:Provider</c> ayarına göre <see cref="IChatClient"/> kaydeder ve
    /// loglama + OpenTelemetry ara katmanlarını ekler.
    /// </summary>
    public static IServiceCollection AddOrbitNetLlm(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<LlmOptions>()
            .Bind(configuration.GetSection(LlmOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Model), "Llm:Model ayarı boş olamaz.")
            .Validate(
                o => o.Provider != LlmProvider.Anthropic || !string.IsNullOrWhiteSpace(o.ApiKey),
                "Llm:Provider Anthropic iken Llm:ApiKey (dotnet user-secrets / ortam değişkeni) gerekli.")
            .ValidateOnStart();

        services.AddChatClient(sp => CreateInnerClient(sp.GetRequiredService<IOptions<LlmOptions>>().Value))
            .UseLogging()
            .UseOpenTelemetry();

        return services;
    }

    private static IChatClient CreateInnerClient(LlmOptions options) => options.Provider switch
    {
        LlmProvider.Ollama => new OllamaApiClient(
            new Uri(string.IsNullOrWhiteSpace(options.Endpoint) ? DefaultOllamaEndpoint : options.Endpoint),
            options.Model),

        LlmProvider.Anthropic => CreateAnthropicClient(options),

        _ => throw new InvalidOperationException($"Desteklenmeyen Llm:Provider değeri: {options.Provider}"),
    };

    private static IChatClient CreateAnthropicClient(LlmOptions options)
    {
        IAnthropicClient client = new AnthropicClient { ApiKey = options.ApiKey! };
        if (!string.IsNullOrWhiteSpace(options.Endpoint))
        {
            client = client.WithOptions(o => o with { BaseUrl = options.Endpoint });
        }

        return client.AsIChatClient(options.Model);
    }
}
