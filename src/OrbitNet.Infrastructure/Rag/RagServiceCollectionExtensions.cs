using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrbitNet.Core.Quiz;
using OrbitNet.Core.Rag;
using OrbitNet.Infrastructure.Rag.Remote;

namespace OrbitNet.Infrastructure.Rag;

public static class RagServiceCollectionExtensions
{
    /// <summary>
    /// Her RAG adımını <c>Rag:Steps</c> ayarındaki adla seçilen implementasyonla kaydeder.
    /// Eksik/bilinmeyen adım adları ve geçersiz <c>Rag:Pipeline</c> değerleri açılışta hata verir.
    /// </summary>
    public static IServiceCollection AddOrbitNetRag(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RagOptions>()
            .Bind(configuration.GetSection(RagOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<RagOptions>, RagOptionsValidator>();

        services.AddSingleton(sp => sp.GetRequiredService<IOptions<RagOptions>>().Value.Pipeline);
        RagStepCatalog.Register(services);
        services.AddScoped<RagTrace>();
        services.AddHttpClient<RemoteRagClient>((sp, http) =>
        {
            // Zaman aşımını istemci kendisi uygular (akış boyunca olay başına); HttpClient.Timeout akışı kesmesin.
            http.Timeout = Timeout.InfiniteTimeSpan;
            var baseUrl = sp.GetRequiredService<IOptions<RagOptions>>().Value.Remote.BaseUrl;
            http.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/", UriKind.Absolute);
        });
        services.AddScoped<IRagServiceHealth>(sp => sp.GetRequiredService<RemoteRagClient>());
        // Quiz üretici typed HttpClient'a bağlı olduğundan scoped; Fake modda katalogdaki implementasyona düşer.
        services.AddScoped<IQuizGenerator>(sp =>
            sp.GetRequiredService<IOptions<RagOptions>>().Value.Mode == RagMode.Remote
                ? new RemoteQuizGenerator(sp.GetRequiredService<RemoteRagClient>())
                : RagStepCatalog.CreateQuizGenerator(sp));
        services.AddScoped<IRagPipeline>(sp =>
        {
            if (sp.GetRequiredService<IOptions<RagOptions>>().Value.Mode == RagMode.Remote)
            {
                return new RemoteRagPipeline(
                    sp.GetRequiredService<RemoteRagClient>(), sp.GetRequiredService<RagTrace>());
            }

            var trace = sp.GetRequiredService<RagTrace>();
            return new RagPipeline(
                new TracingQueryRewriter(sp.GetRequiredService<IQueryRewriter>(), trace),
                sp.GetRequiredService<IRetriever>(),
                new TracingReranker(sp.GetRequiredService<IReranker>(), trace),
                sp.GetRequiredService<IContextBuilder>(),
                sp.GetRequiredService<IAnswerGenerator>(),
                sp.GetRequiredService<RagPipelineOptions>());
        });

        return services;
    }
}

internal sealed class RagOptionsValidator : IValidateOptions<RagOptions>
{
    public ValidateOptionsResult Validate(string? name, RagOptions options)
    {
        var errors = new List<string>();

        // Remote modda adımlar Python servisinde çalışır; yerel adım seçimi gerekmez.
        if (options.Mode == RagMode.Remote)
        {
            var remote = options.Remote;
            if (!Uri.TryCreate(remote.BaseUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            {
                errors.Add("Rag:Remote:BaseUrl geçerli bir http(s) adresi olmalı.");
            }

            if (remote.Timeout <= TimeSpan.Zero || remote.QuizTimeout <= TimeSpan.Zero || remote.HealthTimeout <= TimeSpan.Zero)
            {
                errors.Add("Rag:Remote zaman aşımı değerleri pozitif olmalı.");
            }
        }
        else
        {
            errors.AddRange(RagStepCatalog.Validate(options.Steps));
        }

        var pipeline = options.Pipeline;
        if (pipeline.RetrieveTopK <= 0)
        {
            errors.Add("Rag:Pipeline:RetrieveTopK pozitif olmalı.");
        }

        if (pipeline.RerankTopN <= 0)
        {
            errors.Add("Rag:Pipeline:RerankTopN pozitif olmalı.");
        }

        if (pipeline.RerankTopN > pipeline.RetrieveTopK)
        {
            errors.Add("Rag:Pipeline:RerankTopN, RetrieveTopK değerinden büyük olamaz.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
