using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrbitNet.Core.Rag;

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
        services.AddScoped<IRagPipeline, RagPipeline>();

        return services;
    }
}

internal sealed class RagOptionsValidator : IValidateOptions<RagOptions>
{
    public ValidateOptionsResult Validate(string? name, RagOptions options)
    {
        var errors = RagStepCatalog.Validate(options.Steps).ToList();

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
