using Microsoft.Extensions.DependencyInjection;
using OrbitNet.Core.Quiz;
using OrbitNet.Core.Rag;
using OrbitNet.Infrastructure.Fakes;

namespace OrbitNet.Infrastructure.Rag;

/// <summary>
/// Her adım için ad → implementasyon eşlemesinin tek yeri.
/// Gerçek bir implementasyon eklemek, ilgili adımın eşlemesine bir satır eklemektir.
/// </summary>
internal static class RagStepCatalog
{
    private static readonly RagStep<IQueryRewriter> QueryRewriter = new(
        "QueryRewriter", o => o.QueryRewriter,
        new()
        {
            ["Fake"] = _ => new FakeQueryRewriter(),
        });

    private static readonly RagStep<IRetriever> Retriever = new(
        "Retriever", o => o.Retriever,
        new()
        {
            ["Fake"] = _ => new FakeRetriever(),
        });

    private static readonly RagStep<IReranker> Reranker = new(
        "Reranker", o => o.Reranker,
        new()
        {
            ["PassThrough"] = _ => new PassThroughReranker(),
        });

    private static readonly RagStep<IContextBuilder> ContextBuilder = new(
        "ContextBuilder", o => o.ContextBuilder,
        new()
        {
            ["Fake"] = _ => new FakeContextBuilder(),
        });

    private static readonly RagStep<IAnswerGenerator> AnswerGenerator = new(
        "AnswerGenerator", o => o.AnswerGenerator,
        new()
        {
            ["Fake"] = _ => new FakeAnswerGenerator(),
        });

    private static readonly RagStep<IQuizGenerator> QuizGenerator = new(
        "QuizGenerator", o => o.QuizGenerator,
        new()
        {
            ["Fake"] = _ => new FakeQuizGenerator(),
        });

    /// <summary>Seçili quiz üretici implementasyonunu çözer (Remote modda kullanılmaz).</summary>
    public static IQuizGenerator CreateQuizGenerator(IServiceProvider sp) => QuizGenerator.Resolve(sp);

    /// <summary>Her adımı, seçili implementasyonu ayardan çözen bir fabrikayla kaydeder.</summary>
    public static void Register(IServiceCollection services)
    {
        QueryRewriter.Register(services);
        Retriever.Register(services);
        Reranker.Register(services);
        ContextBuilder.Register(services);
        AnswerGenerator.Register(services);
    }

    /// <summary>Eksik ya da bilinmeyen adım adlarını hata iletisi olarak döndürür.</summary>
    public static IEnumerable<string> Validate(RagStepOptions options)
    {
        foreach (var error in new[]
        {
            QueryRewriter.Validate(options), Retriever.Validate(options), Reranker.Validate(options),
            ContextBuilder.Validate(options), AnswerGenerator.Validate(options), QuizGenerator.Validate(options),
        })
        {
            if (error is not null)
            {
                yield return error;
            }
        }
    }

    private sealed class RagStep<TService>(
        string name,
        Func<RagStepOptions, string?> selected,
        Dictionary<string, Func<IServiceProvider, TService>> implementations)
        where TService : class
    {
        private readonly Dictionary<string, Func<IServiceProvider, TService>> _implementations =
            new(implementations, StringComparer.OrdinalIgnoreCase);

        public void Register(IServiceCollection services) => services.AddSingleton(Resolve);

        public TService Resolve(IServiceProvider sp)
        {
            var chosen = selected(sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<RagOptions>>().Value.Steps);
            return _implementations[chosen!](sp);
        }

        public string? Validate(RagStepOptions options)
        {
            var chosen = selected(options);
            var known = string.Join(", ", _implementations.Keys);

            if (string.IsNullOrWhiteSpace(chosen))
            {
                return $"Rag:Steps:{name} ayarı eksik. Geçerli değerler: {known}.";
            }

            return _implementations.ContainsKey(chosen)
                ? null
                : $"Rag:Steps:{name} için bilinmeyen değer '{chosen}'. Geçerli değerler: {known}.";
        }
    }
}
