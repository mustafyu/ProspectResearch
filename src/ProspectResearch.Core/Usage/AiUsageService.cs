using ProspectResearch.Core.Accounts;
using ProspectResearch.Core.History;

namespace ProspectResearch.Core.Usage;

/// <summary>
/// The AI search limit: how many searches with AI ranking (the ones that cost money) a user may start
/// per month, and how many they've used. Searches without AI are free and unlimited.
/// During the free test period every user gets the same limit (from the settings), and admins have none.
/// When payments come (P1), LimitFor is the one place that changes: it will read the user's plan.
/// </summary>
public class AiUsageService
{
    // Months follow Norwegian time: the count starts again at midnight on the 1st in Norway.
    private static readonly TimeZoneInfo Norway = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    private readonly SearchHistory _history;
    private readonly int _monthlyLimit;
    private readonly TimeProvider _time;

    /// <param name="history">Where the searches are saved (they're counted from there).</param>
    /// <param name="monthlyLimit">AI searches per user per month during the test period. 0 = no AI at all.</param>
    /// <param name="time">The clock. Leave it out to use the real one; tests pass a fake one to pick the date.</param>
    public AiUsageService(SearchHistory history, int monthlyLimit, TimeProvider? time = null)
    {
        // A negative limit is a mistake in the settings: stop right away instead of acting strangely later.
        if (monthlyLimit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(monthlyLimit), "The monthly AI search limit can't be negative.");
        }

        _history = history;
        _monthlyLimit = monthlyLimit;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>The user's AI searches this month, their limit, and when the count starts again.</summary>
    public async Task<AiUsage> GetUsageAsync(AppUser user)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var used = await _history.CountAiSearchesSinceAsync(user.Id, MonthStartUtc(now));

        return new AiUsage(used, LimitFor(user), NextMonthStartUtc(now));
    }

    // How many AI searches this user may start per month. Null = no limit.
    // The one place that decides it: when payments come, this reads the user's plan instead.
    private int? LimitFor(AppUser user)
    {
        return user.IsAdmin ? null : _monthlyLimit;
    }

    /// <summary>The start of the month this moment is in (midnight on the 1st, Norwegian time), in UTC.</summary>
    public static DateTime MonthStartUtc(DateTime utcNow)
    {
        var norwegianNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, Norway);
        var firstOfMonth = new DateTime(norwegianNow.Year, norwegianNow.Month, 1);

        return TimeZoneInfo.ConvertTimeToUtc(firstOfMonth, Norway);
    }

    /// <summary>The start of the next month (midnight on the 1st, Norwegian time), in UTC.</summary>
    public static DateTime NextMonthStartUtc(DateTime utcNow)
    {
        var norwegianNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, Norway);
        var firstOfNextMonth = new DateTime(norwegianNow.Year, norwegianNow.Month, 1).AddMonths(1);

        return TimeZoneInfo.ConvertTimeToUtc(firstOfNextMonth, Norway);
    }
}
