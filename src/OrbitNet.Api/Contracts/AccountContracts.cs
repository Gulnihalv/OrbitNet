namespace OrbitNet.Api.Contracts;

public sealed record MeResponse(
    Guid Id, string Login, string? AvatarUrl, CommunicationLevel CommunicationLevel, LimitsResponse Limits);

/// <summary>Bugünkü kalan haklar. <c>ResetsAt</c> yeni günün (Europe/Istanbul) başlangıcıdır.</summary>
public sealed record LimitsResponse(UsageLimit Questions, UsageLimit Quizzes, DateTimeOffset ResetsAt);

public sealed record UsageLimit(int Limit, int Remaining);

/// <summary>Genel iletişim seviyesi: tamamlanan bölüm sayısı / toplam bölüm sayısı.</summary>
public sealed record CommunicationLevel(int Current, int Max);

public sealed record ProgressResponse(
    int TotalPoints,
    int CompletedChapters,
    IReadOnlyList<ProgressChapter> Chapters,
    IReadOnlyList<ProgressAttempt> QuizHistory,
    ProgressStats Stats,
    IReadOnlyList<BadgeResponse> Badges,
    IReadOnlyList<ActivityResponse> RecentActivity);

/// <summary><c>QuizAccuracy</c> 0 ile 1 arasındadır; hiç soru cevaplanmadıysa null.</summary>
public sealed record ProgressStats(
    int TotalPoints, int StreakDays, int TasksCompleted, int TasksTotal, double? QuizAccuracy);

public sealed record BadgeResponse(string Kind, bool Earned);

/// <summary><c>ChapterSlug</c> olayın bölümü bulunamıyorsa null.</summary>
public sealed record ActivityResponse(string Type, string? ChapterSlug, int Points, DateTimeOffset CreatedAt);

public sealed record ProgressChapter(string Slug, string Title, ChapterProgressResponse? Progress);

public sealed record ProgressAttempt(
    Guid Id, string ChapterId, int Score, int QuestionCount, DateTimeOffset CompletedAt);

/// <summary><c>Rating</c>: 1 (👍) ya da -1 (👎).</summary>
public sealed record FeedbackRequest(int Rating, string? Reason = null, string? Comment = null);

public sealed record StatsResponse(IndexStats Index, EvalRunStats? LatestEvalRun);

/// <summary>Etkin indeks sürümünün sayıları; etkin sürüm yoksa sıfır.</summary>
public sealed record IndexStats(int? IndexVersion, string? EmbeddingModel, int Documents, int Chunks);

public sealed record EvalRunStats(
    int IndexVersion,
    string Condition,
    string Split,
    double? RecallAt5,
    double? Mrr,
    double? NdcgAt10,
    double? Groundedness,
    double? AnswerCorrectness,
    decimal? CostUsd,
    long? LatencyMs,
    DateTimeOffset CreatedAt);
