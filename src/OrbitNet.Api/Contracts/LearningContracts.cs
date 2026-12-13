using System.Text.Json.Serialization;

namespace OrbitNet.Api.Contracts;

public sealed record ChapterSummary(
    int Ordinal, string Slug, string Title, string? UnlockRule, ChapterProgressResponse? Progress);

public sealed record ChapterDetail(
    int Ordinal,
    string Slug,
    string Title,
    string IntroText,
    string OutroText,
    string? UnlockRule,
    IReadOnlyList<ChapterSectionResponse> Sections,
    ChapterProgressResponse? Progress);

public sealed record ChapterSectionResponse(string Url, string SectionAnchor);

public sealed record ChapterProgressResponse(
    string Status, int BestScore, bool QuizPassed, DateTimeOffset? CompletedAt);

/// <summary><c>ChapterId</c> bölümün slug'ıdır.</summary>
public sealed record CreateQuizRequest(string? ChapterId);

public sealed record QuizResponse(Guid Id, string ChapterId, IReadOnlyList<QuizQuestionResponse> Questions);

/// <summary>Doğru cevap ve açıklama soru cevaplanmadan verilmez.</summary>
public sealed record QuizQuestionResponse(Guid Id, string Question, IReadOnlyList<string> Options);

public sealed record QuizAnswerRequest(
    [property: JsonRequired] Guid QuestionId,
    [property: JsonRequired] int SelectedIndex);

/// <summary><c>Attempt</c> yalnızca son soru cevaplanınca doludur.</summary>
public sealed record QuizAnswerResponse(
    bool IsCorrect, int CorrectIndex, string Explanation, string SourceQuote, QuizAttemptSummary? Attempt);

/// <summary><c>Score</c> doğru cevap sayısıdır. Girişsiz denemede <c>PointsEarned</c> 0'dır.</summary>
public sealed record QuizAttemptSummary(int Score, int QuestionCount, int PointsEarned, bool Passed);
