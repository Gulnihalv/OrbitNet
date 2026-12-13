using OrbitNet.Api.Learning;

namespace OrbitNet.Infrastructure.Tests;

public sealed class JournalTests
{
    // İstanbul UTC+3'tür: 21:00 UTC yerel gece yarısıdır.
    private static readonly DateTimeOffset Now = At("2026-12-14T12:00:00Z");

    [Theory]
    [InlineData(0)]
    [InlineData(1, "2026-12-14T08:00:00Z")]
    [InlineData(1, "2026-12-13T08:00:00Z")] // bugün boş: dünden sayılır
    [InlineData(0, "2026-12-12T08:00:00Z")] // dün de boş: seri bitmiş
    [InlineData(3, "2026-12-14T08:00:00Z", "2026-12-13T08:00:00Z", "2026-12-12T08:00:00Z")]
    [InlineData(2, "2026-12-14T08:00:00Z", "2026-12-13T08:00:00Z", "2026-12-11T08:00:00Z")] // boşluk
    [InlineData(1, "2026-12-14T08:00:00Z", "2026-12-14T09:00:00Z")] // aynı gün bir sayılır
    public void StreakDays_CountsConsecutiveDays(int expected, params string[] activity) =>
        Assert.Equal(expected, Journal.StreakDays(activity.Select(At), Now));

    [Theory]
    [InlineData("2026-12-12T21:00:00Z", 1)] // İstanbul'da 13'ü 00:00 → dün
    [InlineData("2026-12-12T20:59:59Z", 0)] // İstanbul'da 12'si 23:59 → önceki gün
    public void StreakDays_UsesIstanbulDayBoundary(string activity, int expected) =>
        Assert.Equal(expected, Journal.StreakDays([At(activity)], Now));

    [Fact]
    public void StreakDays_TakesTodayFromIstanbul()
    {
        // UTC'de 13'ü, İstanbul'da 14'ü.
        var now = At("2026-12-13T22:00:00Z");

        Assert.Equal(2, Journal.StreakDays([At("2026-12-13T21:30:00Z"), At("2026-12-13T12:00:00Z")], now));
    }

    [Theory]
    [InlineData(0, 0, false, false)]
    [InlineData(1, 0, true, false)]
    [InlineData(0, 1, false, true)]
    [InlineData(3, 2, true, true)]
    public void Badges_FollowTheirRules(int chapters, int perfectQuizzes, bool firstLanding, bool fullQuiz) =>
        Assert.Equal(
            [("ilk-inis", firstLanding), ("tam-quiz", fullQuiz)],
            Journal.Badges(new BadgeFacts(chapters, perfectQuizzes)).Select(b => (b.Kind, b.Earned)));

    [Theory]
    [InlineData(0, 0, null)]
    [InlineData(0, 4, 0.0)]
    [InlineData(3, 4, 0.75)]
    public void Accuracy_IsNullWithoutAnswers(int correct, int answered, double? expected) =>
        Assert.Equal(expected, Journal.Accuracy(correct, answered));

    private static DateTimeOffset At(string iso) =>
        DateTimeOffset.Parse(iso, System.Globalization.CultureInfo.InvariantCulture);
}
