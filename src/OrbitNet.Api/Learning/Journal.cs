using OrbitNet.Api.Contracts;

namespace OrbitNet.Api.Learning;

/// <summary>Keşif günlüğünün hesapları. Veritabanı görmez; girdiler sorgulardan gelir.</summary>
public static class Journal
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    /// <summary>Rozet listesi sabittir; yeni rozet eklemek buraya bir kural eklemektir.</summary>
    private static readonly (string Kind, Func<BadgeFacts, bool> Earned)[] BadgeRules =
    [
        ("ilk-inis", f => f.CompletedChapters > 0),
        ("tam-quiz", f => f.PerfectQuizzes > 0),
    ];

    public static IReadOnlyList<BadgeResponse> Badges(BadgeFacts facts) =>
        [.. BadgeRules.Select(r => new BadgeResponse(r.Kind, r.Earned(facts)))];

    /// <summary>
    /// İstanbul takvimine göre art arda etkin gün sayısı. Bugün henüz etkinlik yoksa seri bozulmuş
    /// sayılmaz, dünden geriye sayılır.
    /// </summary>
    public static int StreakDays(IEnumerable<DateTimeOffset> activity, DateTimeOffset now)
    {
        var days = activity.Select(Day).ToHashSet();
        var day = Day(now);
        if (!days.Contains(day))
        {
            day = day.AddDays(-1);
        }

        var streak = 0;
        while (days.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }

        return streak;
    }

    /// <summary>Hiç cevap yoksa null.</summary>
    public static double? Accuracy(int correct, int answered) => answered == 0 ? null : (double)correct / answered;

    private static DateOnly Day(DateTimeOffset moment) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, Istanbul).DateTime);
}

public sealed record BadgeFacts(int CompletedChapters, int PerfectQuizzes);
