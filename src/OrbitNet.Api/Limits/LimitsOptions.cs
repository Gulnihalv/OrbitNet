namespace OrbitNet.Api.Limits;

/// <summary>Günlük hak sayıları ve girişsiz kimliğin imza anahtarı. Gün sınırı <see cref="TimeZone"/> saatindedir.</summary>
public sealed class LimitsOptions
{
    public const string SectionName = "Limits";

    public int AnonymousQuestionsPerDay { get; set; } = 5;

    public int AnonymousQuizzesPerDay { get; set; } = 5;

    public int UserQuestionsPerDay { get; set; } = 30;

    public int UserQuizzesPerDay { get; set; } = 5;

    public string TimeZone { get; set; } = "Europe/Istanbul";

    /// <summary>
    /// Girişsiz çerezi imzalar ve IP özetine tuz olur. Development dışında zorunludur;
    /// repoya girmez (user-secrets ya da <c>Limits__Secret</c> ortam değişkeni).
    /// </summary>
    public string? Secret { get; set; }
}

/// <summary>
/// Global bütçe sigortası. Sınırlardan biri 0 ise o ölçüt kapalıdır. Kullanım,
/// tamamlanmış asistan mesajlarının token sayılarından hesaplanır.
/// </summary>
public sealed class BudgetOptions
{
    public const string SectionName = "Budget";

    public long DailyTokenLimit { get; set; }

    public decimal DailyCostLimitUsd { get; set; }

    /// <summary>Tahmini maliyet için: milyon token başına fiyat (USD).</summary>
    public decimal InputUsdPerMillionTokens { get; set; }

    public decimal OutputUsdPerMillionTokens { get; set; }
}
