using Microsoft.Extensions.Options;

namespace OrbitNet.Api.Limits;

/// <summary>"Bugün", ayardaki saat diliminin gece yarısından gece yarısına kadardır.</summary>
internal sealed class DayWindow(IOptions<LimitsOptions> options, TimeProvider time)
{
    private readonly TimeZoneInfo _zone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

    public (DateTimeOffset Start, DateTimeOffset End) Today()
    {
        var local = TimeZoneInfo.ConvertTime(time.GetUtcNow(), _zone).Date;
        return (Midnight(local), Midnight(local.AddDays(1)));
    }

    /// <summary>Kota yenilenince yeniden denemek için saniye cinsinden bekleme.</summary>
    public int SecondsUntilReset() => (int)Math.Ceiling((Today().End - time.GetUtcNow()).TotalSeconds);

    /// <summary>Npgsql yalnızca UTC <c>DateTimeOffset</c> kabul eder.</summary>
    private DateTimeOffset Midnight(DateTime localDate) =>
        new DateTimeOffset(localDate, _zone.GetUtcOffset(localDate)).ToUniversalTime();
}
