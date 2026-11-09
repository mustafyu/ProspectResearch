using System.Globalization;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Regions;

namespace ProspectResearch.Core.Nav;

/// <summary>
/// Turns one NAV job ad into a JobAd event ("lyser ut stilling"), given what Brønnøysund says about its
/// employer. The collector only calls it for contractors (see NavCollector). The event names the company,
/// not the branch: NAV gives the branch's org number, so its parent's is used, which links the ad to the
/// company's contracts. No ad text and no contact persons: only title, employer, where, when and the link.
/// </summary>
public static class NavAdMapper
{
    /// <summary>The ad's page on arbeidsplassen.nav.no, used when the ad has no link of its own.</summary>
    public static string AdUrl(string uuid)
    {
        return $"https://arbeidsplassen.nav.no/stillinger/stilling/{Uri.EscapeDataString(uuid)}";
    }

    /// <summary>
    /// The event for one ad. Null if the ad has no title or employer (nothing to show).
    /// </summary>
    /// <param name="uuid">NAV's ID for the ad.</param>
    /// <param name="content">The ad's content, from its entry.</param>
    /// <param name="employer">What Brønnøysund says about the employer's org number.</param>
    /// <param name="changedAt">When the feed says the ad last changed: the publication day if the ad has none.</param>
    public static TriggerEvent? ToEvent(string uuid, NavAdContent content, Organisation employer, DateTimeOffset changedAt)
    {
        if (string.IsNullOrWhiteSpace(content.Title) || content.Employer == null)
        {
            return null;
        }

        return new TriggerEvent
        {
            Source = DataSources.Nav,
            SourceId = uuid,
            SourceUrl = string.IsNullOrWhiteSpace(content.Link) ? AdUrl(uuid) : content.Link,
            Type = EventType.JobAd,
            Title = content.Title.Trim(),
            PublishedOn = Day(content.Published) ?? DateOnly.FromDateTime(changedAt.Date),
            Deadline = Day(content.ApplicationDue), // "Snarest" (as soon as possible) gives null
            BuyerName = "",                         // a job ad has no buyer
            ContractorOrgNumber = employer.ParentOrgNumber ?? employer.OrgNumber,
            ContractorName = content.Employer.Name?.Trim() ?? employer.Name,
            // Where the job is, as the ad says; else where the branch is registered.
            CountyNumber = Counties.NumberOf(content.WorkLocations?.FirstOrDefault()?.County) ?? employer.CountyNumber,
            // The occupation's STYRK08 code (E7e: office and sales jobs are filtered out in the search).
            OccupationCode = content.Categories?
                .FirstOrDefault(c => string.Equals(c.Type, "STYRK08", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.Code))?
                .Code?.Trim(),
        };
    }

    // "2026-11-05T00:00:00+01:00" → 5 November. Anything that doesn't start with a date gives null.
    private static DateOnly? Day(string? text)
    {
        if (text == null || text.Length < 10)
        {
            return null;
        }

        return DateOnly.TryParseExact(text[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;
    }
}
