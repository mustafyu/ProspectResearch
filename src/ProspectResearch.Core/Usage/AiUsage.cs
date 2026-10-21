namespace ProspectResearch.Core.Usage;

/// <summary>
/// A user's AI searches this month: how many they've used, how many they may use, and when the
/// count starts again. Made by AiUsageService.
/// </summary>
/// <param name="Used">AI searches started this month (failed ones and ones without AI don't count).</param>
/// <param name="Limit">How many they may start per month. Null means no limit (admins).</param>
/// <param name="ResetsAtUtc">When the next month starts (midnight on the 1st, Norwegian time), in UTC.</param>
public record AiUsage(int Used, int? Limit, DateTime ResetsAtUtc)
{
    /// <summary>True if the user may start another search with AI now.</summary>
    public bool CanStartAiSearch => Limit == null || Used < Limit;
}

/// <summary>Error codes for the limits, so the website can show its own translated text.</summary>
public static class UsageErrors
{
    public const string MonthlyLimitReached = "monthlyLimitReached"; // all AI searches this month are used
}
