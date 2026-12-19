namespace OrbitNet.Core.Quiz;

/// <summary><paramref name="Sources"/>: bölümün kaynak sayfaları; sahte üretici yok sayar.</summary>
public sealed record QuizRequest(string ChapterSlug, int QuestionCount, IReadOnlyList<QuizSource>? Sources = null);

/// <summary>Quiz'in dayanacağı sayfa ve bölüm başlığı anchor'ı.</summary>
public sealed record QuizSource(string Url, string Anchor);
