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
    string Status, int BestScore, int CommunicationLevel, DateTimeOffset? CompletedAt);

/// <summary><c>ChapterId</c> bölümün slug'ıdır.</summary>
public sealed record CreateQuizRequest(string? ChapterId);

public sealed record QuizResponse(Guid Id, string ChapterId, IReadOnlyList<QuizQuestionResponse> Questions);

/// <summary>Doğru cevap ve açıklama deneme gönderilmeden verilmez.</summary>
public sealed record QuizQuestionResponse(Guid Id, string Question, IReadOnlyList<string> Options);

public sealed record QuizAttemptRequest(IReadOnlyList<QuizAnswer>? Answers);

public sealed record QuizAnswer(Guid QuestionId, int SelectedIndex);

/// <summary>
/// <c>Score</c> doğru cevap sayısıdır. Girişsiz denemede <c>PointsEarned</c> 0'dır ve
/// <c>CommunicationLevel</c> yalnızca bu denemenin yüzdesidir; ikisi de kaydedilmez.
/// </summary>
public sealed record QuizAttemptResponse(
    Guid Id,
    int Score,
    int QuestionCount,
    int PointsEarned,
    int CommunicationLevel,
    IReadOnlyList<QuizQuestionResult> Results);

public sealed record QuizQuestionResult(
    Guid QuestionId, int SelectedIndex, int CorrectIndex, bool IsCorrect, string Explanation, string SourceQuote);
