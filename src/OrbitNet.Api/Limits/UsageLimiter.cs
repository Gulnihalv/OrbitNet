using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Contracts;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;

namespace OrbitNet.Api.Limits;

/// <summary>Günlük soru ve quiz haklarını <c>rate_limit_events</c> satırlarını sayarak uygular.</summary>
internal sealed class UsageLimiter(
    OrbitNetDbContext db,
    AnonymousIdentity anonymous,
    DayWindow day,
    IOptions<LimitsOptions> options,
    TimeProvider time)
{
    public const string QuestionKind = "chat";
    public const string QuizKind = "quiz";

    /// <summary>Hakkı düşer. Hak kalmadıysa null döner. Dönen kayıt, işlem başarısız olursa iade edilir.</summary>
    public async Task<RateLimitEvent?> TryConsumeAsync(
        HttpContext http, ClaimsPrincipal user, string kind, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var limit = LimitFor(userId is not null, kind);
        var usage = new RateLimitEvent
        {
            IpHash = anonymous.IpHash(http),
            UserId = userId,
            AnonId = userId is null ? anonymous.GetOrCreate(http) : null,
            Kind = kind,
            CreatedAt = time.GetUtcNow(),
        };

        // Önce yaz, sonra say: aynı anda gelen istekler birbirinin kaydını görür, hak aşılmaz.
        db.RateLimitEvents.Add(usage);
        await db.SaveChangesAsync(ct);

        if (await CountAsync(userId, usage.AnonId, usage.IpHash, kind, ct) <= limit)
        {
            return usage;
        }

        db.RateLimitEvents.Remove(usage);
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task RefundAsync(RateLimitEvent usage, CancellationToken ct)
    {
        db.RateLimitEvents.Remove(usage);
        await db.SaveChangesAsync(ct);
    }

    public async Task<LimitsResponse> GetAsync(HttpContext http, ClaimsPrincipal user, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var signedIn = userId is not null;
        var anonId = signedIn ? null : anonymous.Read(http);
        var ipHash = anonymous.IpHash(http);

        async Task<UsageLimit> StatusAsync(string kind)
        {
            var limit = LimitFor(signedIn, kind);
            var used = await CountAsync(userId, anonId, ipHash, kind, ct);
            return new UsageLimit(limit, Math.Max(0, limit - used));
        }

        return new LimitsResponse(await StatusAsync(QuestionKind), await StatusAsync(QuizKind), day.Today().End);
    }

    private int LimitFor(bool signedIn, string kind)
    {
        var o = options.Value;
        return (signedIn, kind) switch
        {
            (true, QuestionKind) => o.UserQuestionsPerDay,
            (true, _) => o.UserQuizzesPerDay,
            (false, QuestionKind) => o.AnonymousQuestionsPerDay,
            _ => o.AnonymousQuizzesPerDay,
        };
    }

    /// <summary>Girişsizde aynı çerez ya da aynı IP özeti olan günün tüm kayıtları sayılır.</summary>
    private async Task<int> CountAsync(Guid? userId, Guid? anonId, string ipHash, string kind, CancellationToken ct)
    {
        var (start, end) = day.Today();
        var today = db.RateLimitEvents.Where(e => e.Kind == kind && e.CreatedAt >= start && e.CreatedAt < end);
        return userId is { } id
            ? await today.CountAsync(e => e.UserId == id, ct)
            : await today.CountAsync(
                e => e.UserId == null && (e.IpHash == ipHash || (anonId != null && e.AnonId == anonId)), ct);
    }
}
