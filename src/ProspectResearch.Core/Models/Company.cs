namespace ProspectResearch.Core.Models;

/// <summary>
/// A company in our app. This is our own format, independent of where the data came from.
/// </summary>
public class Company
{
    // Norwegian organisation number (9 digits). Text, not a number, because it's an ID.
    public string OrgNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public int EmployeeCount { get; set; }

    // Industry (NACE) code, e.g. "41.200". Construction starts with 41, 42 or 43.
    public string IndustryCode { get; set; } = "";

    // What the industry code means, e.g. "Oppføring av bygninger".
    public string IndustryDescription { get; set; } = "";
    public string Address { get; set; } = "";
    public string Municipality { get; set; } = "";

    // When the company was founded (stiftelsesdato). Null if Brønnøysund doesn't have it.
    // DateOnly is a date without a time of day, e.g. 2005-03-14.
    public DateOnly? FoundedDate { get; set; }

    // ---- Contact info ----
    // Every value below also records where it came from, so the salesperson can check it.

    // The person to contact: usually the daglig leder, otherwise e.g. the board chair. Empty if none.
    public string ContactName { get; set; } = "";

    // Their role as Brønnøysund describes it, e.g. "Daglig leder" or "Styrets leder".
    public string ContactRole { get; set; } = "";

    // When Brønnøysund's record of that role was last changed. An old date means it may be out of date.
    public DateOnly? ContactRoleUpdated { get; set; }

    // Company website, and where we got it (see DataSources). Empty if none was found.
    public string Website { get; set; } = "";
    public string WebsiteSource { get; set; } = "";

    // A general company email like post@firma.no, and where we found it. Empty if none was found.
    public string Email { get; set; } = "";
    public string EmailSource { get; set; } = "";

    // When we last looked up the contact info above. Saved contact info is reused for a while,
    // then looked up again, so it doesn't go stale. Null = never looked up.
    public DateTime? ContactInfoCheckedAt { get; set; }

    // ---- Accounts (from Regnskapsregisteret) ----
    // Amounts are whole Norwegian kroner (NOK). "long" is a whole number that can hold
    // very big values (billions), and stored as a number it can be sorted and filtered.

    // The year of the latest accounts, e.g. 2025. Null if the company has no accounts we can use.
    public int? AccountsYear { get; set; }

    // Revenue (sum driftsinntekter) in AccountsYear, and in the year before.
    public long? Revenue { get; set; }
    public long? PreviousRevenue { get; set; }

    // Profit after tax (årsresultat) in AccountsYear. Negative means a loss.
    public long? Profit { get; set; }

    // When we last looked up the accounts. Like contact info, they're reused for a while.
    public DateTime? AccountsCheckedAt { get; set; }

    // Revenue growth from the previous year in percent, e.g. 23.2 means +23.2%. Null if we can't tell.
    // "=>" makes this calculated, not stored: EF Core only saves properties that have a "set".
    public double? RevenueGrowthPercent =>
        Revenue != null && PreviousRevenue > 0
            ? (Revenue.Value - PreviousRevenue.Value) * 100.0 / PreviousRevenue.Value
            : null;
}
