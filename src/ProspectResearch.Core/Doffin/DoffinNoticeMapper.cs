using System.Globalization;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Regions;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Core.Doffin;

/// <summary>
/// Turns one Doffin notice into our own events (TriggerEvent), ready for EventStore:
/// a call for tenders → one OpenTender; a contract award → one ContractWon per winner.
/// Other notice types (advisory notices, cancelled awards, qualification schemes, ...) give no events.
/// Only plain rules, no guessing: whatever Doffin doesn't say stays null ("ikke kjent" on the website).
/// The same procurement can also be on TED (big ones are on both); we keep both events, each with its own
/// source, and the search shows them as one row (E6).
/// </summary>
public static class DoffinNoticeMapper
{
    private const string TenderType = "ANNOUNCEMENT_OF_COMPETITION";
    private const string AwardType = "ANNOUNCEMENT_OF_CONCLUSION_OF_CONTRACT";

    // Doffin's dates are in UTC; a deadline at 00:30 Norwegian time is still "yesterday" in UTC.
    private static readonly TimeZoneInfo Norway = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    /// <summary>The notice's page on Doffin, for the website's "Sjekk" link.</summary>
    public static string NoticeUrl(string id)
    {
        return $"https://www.doffin.no/notices/{Uri.EscapeDataString(id)}";
    }

    /// <summary>
    /// The events in one notice. Empty for notice types we don't use, and for a notice without an ID or a
    /// readable publication date (the collector counts those, so a change in Doffin's format shows up).
    /// </summary>
    public static List<TriggerEvent> ToEvents(DoffinNotice notice)
    {
        var isTender = notice.Type == TenderType;
        var isAward = notice.Type == AwardType;
        var id = notice.Id?.Trim();
        // The publication day; if it's missing, the day the buyer sent it in.
        var publishedOn = ParseDay(notice.PublicationDate) ?? ParseDay(notice.IssueDate);

        if ((!isTender && !isAward) || string.IsNullOrEmpty(id) || publishedOn == null)
        {
            return [];
        }

        var buyer = notice.Buyers?.FirstOrDefault();

        // What every event from this notice shares. The winner is added per event below.
        TriggerEvent NewEvent() => new()
        {
            Source = DataSources.Doffin,
            SourceId = id,
            SourceUrl = NoticeUrl(id),
            Type = isTender ? EventType.OpenTender : EventType.ContractWon,
            Title = notice.Heading?.Trim() ?? "",
            PublishedOn = publishedOn.Value,
            Deadline = isTender ? NorwegianDay(notice.Deadline) : null,
            ValueNok = ValueInNok(notice.EstimatedValue),
            BuyerName = buyer?.Name?.Trim() ?? "",
            BuyerOrgNumber = buyer?.OrganizationId, // EventStore cleans it up
            CountyNumber = County(notice.PlaceCodes),
            CpvCodes = notice.CpvCodes is { Count: > 0 } codes ? string.Join(",", codes.Select(c => c.Trim()).Distinct()) : null,
            Description = DescriptionText.Shorten(notice.Description),
        };

        if (isTender)
        {
            return [NewEvent()];
        }

        var winners = Winners(notice);
        if (winners.Count == 0)
        {
            // An award without a named winner: the contract was still awarded, so keep it, without a contractor.
            return [NewEvent()];
        }

        return winners.Select(winner =>
        {
            var e = NewEvent();
            e.ContractorOrgNumber = winner.OrganizationId;
            e.ContractorName = winner.Name?.Trim();
            return e;
        }).ToList();
    }

    // Every lot's winners, each company once (the same company often wins several lots), in order.
    private static List<DoffinOrganisation> Winners(DoffinNotice notice)
    {
        return (notice.Lots ?? [])
            .SelectMany(lot => lot.Winners ?? [])
            .Where(winner => !string.IsNullOrWhiteSpace(winner.OrganizationId) || !string.IsNullOrWhiteSpace(winner.Name))
            // Same company = same org number, or the same name if it has none (upper case: "AS" = "as").
            .DistinctBy(winner => OrgNumber.Normalise(winner.OrganizationId) ?? winner.Name?.Trim().ToUpperInvariant())
            .ToList();
    }

    // The county of the work: only when the place codes name exactly one county. "anyw" (anywhere), several
    // counties or none give null; E2b then uses the buyer's address from Brønnøysund instead.
    private static string? County(List<string>? placeCodes)
    {
        var counties = (placeCodes ?? [])
            .Select(NutsCounties.CountyFor)
            .OfType<string>() // drops the nulls
            .Distinct()
            .ToList();
        return counties.Count == 1 ? counties[0] : null;
    }

    // A value, but only when Doffin says it's in NOK: we never convert currencies or assume one.
    private static decimal? ValueInNok(DoffinValue? value)
    {
        return value is { Amount: > 0 } && string.Equals(value.CurrencyCode, "NOK", StringComparison.OrdinalIgnoreCase)
            ? value.Amount
            : null;
    }

    // "2025-12-03" or "2025-12-01T14:37:03Z" → 3 December / 1 December (the first 10 characters).
    private static DateOnly? ParseDay(string? text)
    {
        if (text == null || text.Length < 10)
        {
            return null;
        }

        return DateOnly.TryParseExact(text[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;
    }

    // A UTC time like "2026-01-05T23:30:00Z" → its day in Norway (6 January, since Norway is 1–2 hours ahead).
    private static DateOnly? NorwegianDay(string? utcText)
    {
        if (!DateTimeOffset.TryParse(utcText, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time))
        {
            return null;
        }

        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, Norway).DateTime);
    }
}
