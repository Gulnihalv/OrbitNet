using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using OrbitNet.Core.Rag;

namespace OrbitNet.Infrastructure.Fakes;

/// <summary>Hazır Türkçe markdown cevabı kelime kelime akıtır.</summary>
public sealed partial class FakeAnswerGenerator(TimeSpan? delay = null) : IAnswerGenerator
{
    private static readonly TimeSpan DefaultDelay = TimeSpan.FromMilliseconds(30);

    private const string Answer = """
        EF Core'da `DbContext`, veritabanıyla bir oturumu temsil eder [1]. ASP.NET Core'da `AddDbContext` ile kaydedilir ve varsayılan olarak *scoped* yaşam süresine sahiptir [1].

        ```csharp
        builder.Services.AddDbContext<OrbitDbContext>(options =>
            options.UseNpgsql(connectionString));
        ```

        Yalnızca okuma yapacağınız sorgularda `AsNoTracking` kullanarak değişiklik izleme maliyetinden kurtulabilirsiniz [2]. Şema değişiklikleri için `dotnet ef migrations add` ve `dotnet ef database update` komutlarını kullanırsınız [3].
        """;

    private readonly TimeSpan _delay = delay ?? DefaultDelay;

    public async IAsyncEnumerable<string> GenerateAsync(
        RagQuery query, BuiltContext context, [EnumeratorCancellation] CancellationToken ct)
    {
        foreach (var piece in WordsAndWhitespace().Split(Answer).Where(p => p.Length > 0))
        {
            ct.ThrowIfCancellationRequested();
            if (_delay > TimeSpan.Zero)
            {
                await Task.Delay(_delay, ct);
            }

            yield return piece;
        }
    }

    // Boşlukları da ayrı parça olarak korur; birleştirince metin aynen çıkar.
    [GeneratedRegex(@"(\s+)")]
    private static partial Regex WordsAndWhitespace();
}
