using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OrbitNet.Core.Quiz;
using OrbitNet.Core.Rag;
using OrbitNet.Infrastructure.Fakes;
using OrbitNet.Infrastructure.Rag;
using OrbitNet.Infrastructure.Rag.Remote;

namespace OrbitNet.Infrastructure.Tests;

public class RagRegistrationTests
{
    private static Dictionary<string, string?> Defaults() => new()
    {
        ["Rag:Steps:QueryRewriter"] = "Fake",
        ["Rag:Steps:Retriever"] = "Fake",
        ["Rag:Steps:Reranker"] = "PassThrough",
        ["Rag:Steps:ContextBuilder"] = "Fake",
        ["Rag:Steps:AnswerGenerator"] = "Fake",
        ["Rag:Steps:QuizGenerator"] = "Fake",
        ["Rag:Pipeline:RetrieveTopK"] = "20",
        ["Rag:Pipeline:RerankTopN"] = "4",
    };

    private static IHost BuildHost(Dictionary<string, string?> settings) =>
        Host.CreateDefaultBuilder()
            .ConfigureServices((_, services) =>
            {
                var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
                services.AddOrbitNetRag(configuration);
            })
            .Build();

    [Fact]
    public async Task DefaultSettings_ResolveEveryStep()
    {
        using var host = BuildHost(Defaults());
        await host.StartAsync();
        using var scope = host.Services.CreateScope();
        var sp = scope.ServiceProvider;

        Assert.IsType<FakeQueryRewriter>(sp.GetRequiredService<IQueryRewriter>());
        Assert.IsType<FakeRetriever>(sp.GetRequiredService<IRetriever>());
        Assert.IsType<PassThroughReranker>(sp.GetRequiredService<IReranker>());
        Assert.IsType<FakeContextBuilder>(sp.GetRequiredService<IContextBuilder>());
        Assert.IsType<FakeAnswerGenerator>(sp.GetRequiredService<IAnswerGenerator>());
        Assert.IsType<FakeQuizGenerator>(sp.GetRequiredService<IQuizGenerator>());
        Assert.NotNull(sp.GetRequiredService<IRagPipeline>());
        Assert.Equal(new RagPipelineOptions(20, 4), sp.GetRequiredService<RagPipelineOptions>());
        await host.StopAsync();
    }

    [Fact]
    public async Task PipelineValues_AreBoundFromConfiguration()
    {
        var settings = Defaults();
        settings["Rag:Pipeline:RetrieveTopK"] = "30";
        settings["Rag:Pipeline:RerankTopN"] = "6";
        using var host = BuildHost(settings);
        await host.StartAsync();

        Assert.Equal(new RagPipelineOptions(30, 6), host.Services.GetRequiredService<RagPipelineOptions>());
        await host.StopAsync();
    }

    [Fact]
    public async Task UnknownStepName_FailsOnStart()
    {
        var settings = Defaults();
        settings["Rag:Steps:Retriever"] = "Olmayan";
        using var host = BuildHost(settings);

        var ex = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
        Assert.Contains("Rag:Steps:Retriever", ex.Message);
        Assert.Contains("Olmayan", ex.Message);
    }

    [Fact]
    public async Task MissingStepName_FailsOnStart()
    {
        var settings = Defaults();
        settings.Remove("Rag:Steps:Reranker");
        using var host = BuildHost(settings);

        var ex = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
        Assert.Contains("Rag:Steps:Reranker", ex.Message);
    }

    [Theory]
    [InlineData("0", "0")]
    [InlineData("-1", "4")]
    [InlineData("20", "0")]
    [InlineData("4", "20")]
    public async Task InvalidPipelineValues_FailOnStart(string retrieveTopK, string rerankTopN)
    {
        var settings = Defaults();
        settings["Rag:Pipeline:RetrieveTopK"] = retrieveTopK;
        settings["Rag:Pipeline:RerankTopN"] = rerankTopN;
        using var host = BuildHost(settings);

        var ex = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
        Assert.Contains("Rag:Pipeline", ex.Message);
    }

    [Fact]
    public async Task RemoteMode_ResolvesRemoteAdapters_WithoutStepSettings()
    {
        using var host = BuildHost(new Dictionary<string, string?> { ["Rag:Mode"] = "Remote", ["Rag:Pipeline:RetrieveTopK"] = "20", ["Rag:Pipeline:RerankTopN"] = "4" });
        await host.StartAsync();
        using var scope = host.Services.CreateScope();

        Assert.IsType<RemoteRagPipeline>(scope.ServiceProvider.GetRequiredService<IRagPipeline>());
        Assert.IsType<RemoteQuizGenerator>(scope.ServiceProvider.GetRequiredService<IQuizGenerator>());
        await host.StopAsync();
    }

    [Theory]
    [InlineData("Rag:Remote:BaseUrl", "yanlis-adres")]
    [InlineData("Rag:Remote:Timeout", "00:00:00")]
    [InlineData("Rag:Remote:QuizTimeout", "-00:00:01")]
    public async Task RemoteMode_InvalidSettings_FailOnStart(string key, string value)
    {
        var settings = Defaults();
        settings["Rag:Mode"] = "Remote";
        settings[key] = value;
        using var host = BuildHost(settings);

        var ex = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
        Assert.Contains("Rag:Remote", ex.Message);
    }
}
