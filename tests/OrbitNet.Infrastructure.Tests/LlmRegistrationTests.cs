using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrbitNet.Infrastructure.Llm;

namespace OrbitNet.Infrastructure.Tests;

public class LlmRegistrationTests
{
    private static ServiceProvider Build(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOrbitNetLlm(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void Ollama_RegistersChatClientWithModelFromConfig()
    {
        using var sp = Build(new()
        {
            ["Llm:Provider"] = "Ollama",
            ["Llm:Model"] = "test-model",
            ["Llm:Endpoint"] = "http://localhost:11434",
        });

        var client = sp.GetRequiredService<IChatClient>();
        var metadata = client.GetService<ChatClientMetadata>();

        Assert.Equal("test-model", metadata?.DefaultModelId);
    }

    [Fact]
    public void Anthropic_RegistersChatClientWithModelFromConfig()
    {
        using var sp = Build(new()
        {
            ["Llm:Provider"] = "Anthropic",
            ["Llm:Model"] = "test-model",
            ["Llm:ApiKey"] = "dummy-key",
        });

        var client = sp.GetRequiredService<IChatClient>();
        var metadata = client.GetService<ChatClientMetadata>();

        Assert.Equal("test-model", metadata?.DefaultModelId);
    }

    [Fact]
    public void Anthropic_WithoutApiKey_FailsValidation()
    {
        using var sp = Build(new()
        {
            ["Llm:Provider"] = "Anthropic",
            ["Llm:Model"] = "test-model",
        });

        var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<LlmOptions>>();

        Assert.Throws<Microsoft.Extensions.Options.OptionsValidationException>(() => options.Value);
    }

    [Fact]
    public void MissingModel_FailsValidation()
    {
        using var sp = Build(new() { ["Llm:Provider"] = "Ollama" });

        var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<LlmOptions>>();

        Assert.Throws<Microsoft.Extensions.Options.OptionsValidationException>(() => options.Value);
    }
}
