using System.Net;
using System.Text.Json;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Brreg;

/// <summary>
/// Talks to Regnskapsregisteret, Brønnøysund's register of annual accounts, and turns
/// its answer into an AccountsSummary. This is the only class that knows that API's format.
/// </summary>
public class BrregAccountsClient
{
    private const string BaseUrl = "https://data.brreg.no/regnskapsregisteret/regnskap";

    // This HttpClient has our 30-second timeout (see BrregHttp).
    private readonly HttpClient _http;

    /// <summary>
    /// Creates a client. The HttpClient is optional: BrregOrganisationClient shares its own (so tests can
    /// give both a pretend Brønnøysund); leave it out to get one with our 30-second timeout.
    /// </summary>
    public BrregAccountsClient(HttpClient? http = null)
    {
        _http = http ?? BrregHttp.CreateClient();
    }

    /// <summary>
    /// Returns the key numbers from the company's latest accounts, or null if it has none
    /// (e.g. foreign branches and new companies often don't).
    /// </summary>
    public async Task<AccountsSummary?> GetLatestAccountsAsync(string orgNumber)
    {
        using var httpResponse = await BrregHttp.GetWithRetryAsync(_http, $"{BaseUrl}/{Uri.EscapeDataString(orgNumber)}");

        // No accounts registered: that's a normal answer, not an error.
        if (httpResponse.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        httpResponse.EnsureSuccessStatusCode();

        // Companies without accounts can get an empty answer, so check before reading it as JSON.
        var json = await httpResponse.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        var allAccounts = JsonSerializer.Deserialize<List<BrregAccounts>>(json) ?? new List<BrregAccounts>();

        // Prefer the company's own accounts. Group accounts (KONSERN) include sister companies,
        // so they'd make the company look bigger than it is. Use them only if there's nothing else.
        var ownAccounts = allAccounts.Where(a => a.Type == "SELSKAP").ToList();
        var accounts = ownAccounts.Count > 0 ? ownAccounts : allAccounts;

        // Newest year first. "!" tells C# that Period and To aren't null here: the Where line checked that.
        var byYear = accounts
            .Where(a => a.Period?.To != null && a.IncomeStatement != null)
            .OrderByDescending(a => a.Period!.To)
            .ToList();

        if (byYear.Count == 0)
        {
            return null;
        }

        var latest = byYear[0];
        var latestYear = latest.Period!.To!.Value.Year;

        // Growth only makes sense against the year just before, so skip it if there's a gap.
        var previous = byYear.Count > 1 && byYear[1].Period!.To!.Value.Year == latestYear - 1
            ? byYear[1]
            : null;

        return new AccountsSummary
        {
            Year = latestYear,
            Revenue = ToWholeKroner(latest.IncomeStatement?.OperatingResult?.Income?.TotalRevenue),
            PreviousRevenue = ToWholeKroner(previous?.IncomeStatement?.OperatingResult?.Income?.TotalRevenue),
            Profit = ToWholeKroner(latest.IncomeStatement?.Profit),
        };
    }

    // The register reports amounts with øre (like "7564935000.00"). We round to whole kroner.
    private static long? ToWholeKroner(decimal? amount)
    {
        return amount == null ? null : (long)Math.Round(amount.Value);
    }
}
