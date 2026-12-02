using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrbitNet.Core.Quiz;
using OrbitNet.Core.Rag;

namespace OrbitNet.Infrastructure.Fakes;

public static class RagServiceCollectionExtensions
{
    /// <summary>
    /// Her RAG adımını ayrı kaydeder, böylece tek tek değiştirilebilir.
    /// <c>Rag:UseFakes</c> true ise sahte implementasyonlar kullanılır; false iken
    /// adımlar henüz kaydedilmez (gerçek implementasyonlar sonraki görevlerde gelecek).
    /// </summary>
    public static IServiceCollection AddOrbitNetRag(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(RagOptions.SectionName).Get<RagOptions>() ?? new RagOptions();

        services.AddSingleton<RagPipelineOptions>();
        services.AddScoped<IRagPipeline, RagPipeline>();

        if (options.UseFakes)
        {
            services.AddSingleton<IQueryRewriter, FakeQueryRewriter>();
            services.AddSingleton<IRetriever, FakeRetriever>();
            services.AddSingleton<IReranker, PassThroughReranker>();
            services.AddSingleton<IContextBuilder, FakeContextBuilder>();
            services.AddSingleton<IAnswerGenerator>(_ => new FakeAnswerGenerator());
            services.AddSingleton<IQuizGenerator, FakeQuizGenerator>();
        }

        return services;
    }
}
