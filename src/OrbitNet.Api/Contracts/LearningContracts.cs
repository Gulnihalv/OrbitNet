using System.Text.Json.Serialization;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Api.Contracts;

public sealed record ChapterSummary(
    int Ordinal,
    string Slug,
    string Title,
    string? UnlockRule,
    Planet Planet,
    int TaskCount,
    int TasksCompleted,
    ChapterProgressResponse? Progress);

public sealed record ChapterDetail(
    int Ordinal,
    string Slug,
    string Title,
    string IntroText,
    string OutroText,
    string? UnlockRule,
    Planet Planet,
    IReadOnlyList<ChapterTaskResponse> Tasks,
    ChapterProgressResponse? Progress,
    QuizRules Quiz,
    int? CompletionPoints);

public sealed record ChapterTaskResponse(
    string Key,
    string Goal,
    string Summary,
    string Url,
    string SectionAnchor,
    IReadOnlyList<string> StarterQuestions,
    ExerciseResponse Exercise,
    TaskProgressResponse? Progress);

/// <summary>Kabul edilen cevaplar, ipuçları ve çözüm burada yer almaz.</summary>
public sealed record ExerciseResponse(string Prompt, string Code, int HintCount);

public sealed record TaskProgressResponse(string Status, int HintsUsed, bool SolutionRevealed);

public sealed record TaskCheckRequest(string? Answer);

/// <summary><c>PointsEarned</c> yalnızca görev bu cevapla ilk kez tamamlandıysa ve kullanıcı girişliyse 0'dan büyüktür.</summary>
public sealed record TaskCheckResponse(bool Correct, int PointsEarned);

/// <summary><c>Index</c> 0'dan başlar; ipucu sayısına eşitse çözüm istenmiş olur.</summary>
public sealed record TaskHintRequest([property: JsonRequired] int Index);

/// <summary><c>Answer</c> yalnızca çözümde doludur.</summary>
public sealed record TaskHintResponse(string Text, bool IsSolution, string? Answer);

public sealed record ChapterProgressResponse(
    string Status, int BestScore, bool QuizPassed, DateTimeOffset? CompletedAt);

/// <summary><c>ChapterId</c> bölümün slug'ıdır.</summary>
public sealed record CreateQuizRequest(string? ChapterId);

public sealed record QuizResponse(
    Guid Id, string ChapterId, IReadOnlyList<QuizQuestionResponse> Questions, QuizRules Rules);

/// <summary>Quiz'in sabitleri; arayüz bunları kendi başına bilmez.</summary>
public sealed record QuizRules(int QuestionCount, int PassScore, int PointsPerCorrectAnswer);

/// <summary>Doğru cevap ve açıklama soru cevaplanmadan verilmez.</summary>
public sealed record QuizQuestionResponse(Guid Id, string Question, IReadOnlyList<string> Options);

public sealed record QuizAnswerRequest(
    [property: JsonRequired] Guid QuestionId,
    [property: JsonRequired] int SelectedIndex);

/// <summary>
/// <c>Attempt</c> yalnızca son soru cevaplanınca doludur. <c>PointsEarned</c> bu cevabın puanıdır;
/// yanlış cevapta ve girişsizde 0'dır.
/// </summary>
public sealed record QuizAnswerResponse(
    bool IsCorrect,
    int CorrectIndex,
    string Explanation,
    string SourceQuote,
    QuizAttemptSummary? Attempt,
    int PointsEarned);

/// <summary><c>Score</c> doğru cevap sayısıdır. Girişsiz denemede <c>PointsEarned</c> 0'dır.</summary>
public sealed record QuizAttemptSummary(int Score, int QuestionCount, int PointsEarned, bool Passed);
