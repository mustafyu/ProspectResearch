using ProspectResearch.Api.Searches;
using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.History;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Outreach;
using ProspectResearch.Core.Search;

namespace ProspectResearch.Api.Contracts;

/// <summary>
/// Translates Core's classes into the API's JSON shapes (the contracts).
/// This is the only place that knows both sides.
/// </summary>
public static class ContractMapper
{
    /// <summary>Where a search is at, from the live job in memory (while it's waiting or running).</summary>
    public static SearchStatusResponse ToStatusResponse(SearchJob job)
    {
        var progress = new ProgressDto(job.Progress.Step, job.Progress.Stage, job.Progress.Done, job.Progress.Total);
        var result = job.Result == null ? null : ToDto(job.Result);

        // ToString() gives "Completed"; ToLowerInvariant() makes it "completed" for the JSON.
        return new SearchStatusResponse(job.Id, job.Status.ToString().ToLowerInvariant(), progress, job.Error, result);
    }

    /// <summary>Where a search is at, from the database (once it has completed or failed).</summary>
    public static SearchStatusResponse ToStatusResponse(SavedSearch saved)
    {
        // Reads the result snapshot: exactly what the user saw when the search finished.
        var result = saved.ReadResult();
        var count = result?.Prospects.Count ?? 0; // "??" uses 0 when there's no result
        var progress = new ProgressDto(SearchSteps.Done, "Done", count, count);

        return new SearchStatusResponse(
            saved.Id,
            saved.Status.ToString().ToLowerInvariant(),
            progress,
            saved.Error,
            result == null ? null : ToDto(result));
    }

    /// <summary>One row in "My searches". The municipality name comes from the municipality list.</summary>
    public static SearchSummaryDto ToDto(SearchSummary search, string municipalityName)
    {
        return new SearchSummaryDto(
            search.Id,
            search.CreatedAt,
            search.Status.ToString().ToLowerInvariant(),
            search.MunicipalityNumber,
            municipalityName,
            search.ProductDescription,
            search.ProspectCount);
    }

    public static SearchResultDto ToDto(SearchResult result)
    {
        // Select((prospect, index) => ...) also gives each item's position, which becomes its rank.
        var prospects = result.Prospects
            .Select((prospect, index) => ToDto(prospect, rank: index + 1))
            .ToList();

        var coverage = new CoverageDto(
            result.Prospects.Count,
            result.WithContactPerson,
            result.WithWebsite,
            result.WebsitesFoundOnWeb,
            result.WithEmail,
            result.WithRevenue);

        var ai = result.AiRanking == null
            ? null
            : new AiUsageDto(
                result.AiRanking.Model,
                result.AiRanking.InputTokens,
                result.AiRanking.OutputTokens,
                result.AiRanking.EstimatedCostUsd);

        return new SearchResultDto(prospects, result.Warnings, coverage, ai);
    }

    private static ProspectDto ToDto(Prospect prospect, int rank)
    {
        var company = prospect.Company;

        var contact = new ContactDto(
            company.ContactName,
            company.ContactRole,
            company.ContactRoleUpdated?.Year,
            company.Email,
            company.EmailSource,
            company.Website,
            company.WebsiteSource);

        var accounts = company.AccountsYear == null
            ? null
            : new AccountsDto(
                company.AccountsYear.Value,
                company.Revenue,
                company.PreviousRevenue,
                company.RevenueGrowthPercent,
                company.Profit);

        var reasons = prospect.Reasons
            .Select(r => new ReasonDto(r.Text, r.Evidence.Select(s => s.Source).Distinct().ToList()))
            .ToList();

        var signals = prospect.Signals.Select(ToDto).ToList();

        var links = new LinksDto(
            BrregLinks.CompanyPage(company.OrgNumber),
            LinkedInLinks.PeopleSearch(company.ContactName, company.Name),
            ToWebsiteLink(company.Website));

        return new ProspectDto(
            rank,
            company.OrgNumber,
            company.Name,
            prospect.Score,
            prospect.Confidence,
            prospect.GoodFit,
            company.IndustryCode,
            company.IndustryDescription,
            company.EmployeeCount,
            company.FoundedDate?.Year,
            company.Address,
            company.Municipality,
            contact,
            accounts,
            reasons,
            signals,
            links);
    }

    private static SignalDto ToDto(Signal signal)
    {
        return new SignalDto(
            signal.Text,
            signal.Points,
            signal.Source,
            EnumText(signal.Kind),
            signal.Code,
            signal.Values,
            signal.Date,
            signal.Url,
            EnumText(signal.Reliability));
    }

    // An enum as a word for the JSON: Timing → "timing". "Unknown" (old saved searches) becomes "".
    private static string EnumText(Enum value)
    {
        var text = value.ToString();
        return text == "Unknown" ? "" : char.ToLowerInvariant(text[0]) + text[1..];
    }

    // Brønnøysund often stores websites without "https://" (e.g. "www.firma.no"),
    // but a link on a web page needs it, or the browser treats it as a page on our own site.
    private static string? ToWebsiteLink(string website)
    {
        if (website == "")
        {
            return null;
        }

        return website.StartsWith("http://") || website.StartsWith("https://")
            ? website
            : "https://" + website;
    }
}
