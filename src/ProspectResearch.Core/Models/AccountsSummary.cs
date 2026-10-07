namespace ProspectResearch.Core.Models;

/// <summary>
/// The key numbers from a company's latest annual accounts, in whole Norwegian kroner (NOK).
/// </summary>
public class AccountsSummary
{
    // The year the accounts are for, e.g. 2025.
    public int Year { get; set; }

    // Revenue (sum driftsinntekter) that year, and the year before. Null if not reported.
    public long? Revenue { get; set; }
    public long? PreviousRevenue { get; set; }

    // Profit after tax (årsresultat). Negative means a loss.
    public long? Profit { get; set; }
}
