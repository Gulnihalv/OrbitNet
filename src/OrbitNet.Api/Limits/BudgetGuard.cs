using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OrbitNet.Infrastructure.Data;

namespace OrbitNet.Api.Limits;

/// <summary>Günün toplam token ya da tahmini maliyeti ayardaki sınırı geçtiyse yeni sorular kabul edilmez.</summary>
internal sealed class BudgetGuard(
    OrbitNetDbContext db, DayWindow day, IOptions<BudgetOptions> options)
{
    private const decimal TokensPerPrice = 1_000_000m;

    public async Task<bool> IsExhaustedAsync(CancellationToken ct)
    {
        var budget = options.Value;
        if (budget.DailyTokenLimit <= 0 && budget.DailyCostLimitUsd <= 0)
        {
            return false;
        }

        var (start, end) = day.Today();
        var usage = await db.Messages
            .Where(m => m.Role == "assistant" && m.CreatedAt >= start && m.CreatedAt < end)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Input = g.Sum(m => (long?)m.InputTokens) ?? 0,
                Output = g.Sum(m => (long?)m.OutputTokens) ?? 0,
            })
            .SingleOrDefaultAsync(ct);
        var input = usage?.Input ?? 0;
        var output = usage?.Output ?? 0;

        if (budget.DailyTokenLimit > 0 && input + output >= budget.DailyTokenLimit)
        {
            return true;
        }

        var cost = (input * budget.InputUsdPerMillionTokens + output * budget.OutputUsdPerMillionTokens)
            / TokensPerPrice;
        return budget.DailyCostLimitUsd > 0 && cost >= budget.DailyCostLimitUsd;
    }
}
