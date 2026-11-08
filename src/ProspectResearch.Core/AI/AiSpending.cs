using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Core.AI;

/// <summary>
/// Logs every call to Claude (the "AiCalls" table) and says how much was spent this month, so callers can
/// stop BEFORE a call that could pass the monthly limit (E7c: NOK 100, a hard stop). A month is a calendar
/// month in Norwegian time. Like EventStore, every method opens its own short-lived database connection.
/// Takes a TimeProvider so tests can set the date.
/// </summary>
public class AiSpending
{
    private static readonly TimeZoneInfo Norway = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    private readonly DbContextOptions<ProspectDbContext> _options;
    private readonly TimeProvider _clock;

    /// <summary>The most that may be spent in one month, in NOK.</summary>
    public decimal MonthlyLimitNok { get; }

    // "string? databasePath = null" is optional: leave it out to use the default location.
    public AiSpending(decimal monthlyLimitNok, string? databasePath = null, TimeProvider? clock = null)
    {
        MonthlyLimitNok = monthlyLimitNok;
        _options = ProspectDbContext.CreateOptions(databasePath);
        _clock = clock ?? TimeProvider.System;
    }

    /// <summary>What was spent since the 1st of this month (Norwegian time), in NOK.</summary>
    public async Task<decimal> SpentThisMonthNokAsync()
    {
        var since = StartOfMonthUtc();
        using var db = new ProspectDbContext(_options);
        // SQLite can't add up decimals in the database, so the month's costs are added up here.
        var costs = await db.AiCalls.AsNoTracking().Where(c => c.At >= since).Select(c => c.CostNok).ToListAsync();
        return costs.Sum();
    }

    /// <summary>True if a call that costs at most this much still fits under the monthly limit.</summary>
    public async Task<bool> CanSpendAsync(decimal maxCostNok)
    {
        return await SpentThisMonthNokAsync() + maxCostNok <= MonthlyLimitNok;
    }

    /// <summary>Logs one call (its time is set to now).</summary>
    public async Task LogAsync(string purpose, string model, long inputTokens, long outputTokens, decimal costNok)
    {
        using var db = new ProspectDbContext(_options);
        db.AiCalls.Add(new AiCall
        {
            At = _clock.GetUtcNow().UtcDateTime,
            Purpose = purpose,
            Model = model,
            InputTokens = inputTokens,
            OutputTokens = outputTokens,
            CostNok = costNok,
        });
        await db.SaveChangesAsync();
    }

    // Midnight on the 1st of this month in Norway, as UTC.
    private DateTime StartOfMonthUtc()
    {
        var nowInNorway = TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), Norway);
        var firstOfMonth = new DateTime(nowInNorway.Year, nowInNorway.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(firstOfMonth, Norway);
    }
}
