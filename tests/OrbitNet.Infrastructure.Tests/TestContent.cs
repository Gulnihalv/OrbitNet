namespace OrbitNet.Infrastructure.Tests;

/// <summary>
/// Testlerin kendi bölüm içeriği. Testler content/chapters.json'daki anahtar, metin ya da cevaplara bağlanmaz.
/// </summary>
internal static class TestContent
{
    /// <summary>Yalnızca testler için; gerçek bir anahtar değildir.</summary>
    public const string Secret = "test-only-secret";

    public static string ChaptersPath { get; } = Path.Combine(AppContext.BaseDirectory, "Fixtures", "chapters.json");

    /// <summary>Gerçek içeriğin kopyası; yalnızca doğrulayıcıdan geçirilir.</summary>
    public static string RealChaptersPath { get; } = Path.Combine(AppContext.BaseDirectory, "Content", "chapters.json");
}
