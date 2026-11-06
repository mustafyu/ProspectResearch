using System.Globalization;
using System.Text.Json;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Regions;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Core.Ted;

/// <summary>
/// Turns one TED notice into our own events (TriggerEvent), ready for EventStore:
/// a call for tenders → one OpenTender; a contract award → one ContractWon per winner.
/// Other notice types (early "prior information" notices, design contests, changes, ...) give no events.
/// Only plain rules, no guessing: whatever TED doesn't say stays null ("ikke kjent" on the website).
/// </summary>
public static class TedNoticeMapper
{
    // Notice types we turn into events. "-social" is the same notice for health and social services.
    private static readonly HashSet<string> TenderTypes = ["cn-standard", "cn-social"];
    private static readonly HashSet<string> AwardTypes = ["can-standard", "can-social"];

    /// <summary>The notice's page on TED, for the website's "Sjekk" link. TED has no Norwegian version.</summary>
    public static string NoticeUrl(string publicationNumber)
    {
        return $"https://ted.europa.eu/en/notice/-/detail/{Uri.EscapeDataString(publicationNumber)}";
    }

    /// <summary>Whether a notice is a contract award, whose winners are best read from its full file.</summary>
    public static bool IsAward(TedNotice notice)
    {
        return AwardTypes.Contains(notice.NoticeType ?? "");
    }

    /// <summary>
    /// The events in one notice. Empty for notice types we don't use, and for a notice without an ID or a
    /// readable publication date (the collector counts those, so a change in TED's format shows up).
    /// </summary>
    /// <param name="notice">The notice from TED's search.</param>
    /// <param name="awardParties">For awards: the winners read from the notice's full file (TedAwardXml).
    /// Null if the file couldn't be fetched; then only the winners' names are used (see Winners).</param>
    public static List<TriggerEvent> ToEvents(TedNotice notice, TedAwardParties? awardParties = null)
    {
        var noticeType = notice.NoticeType ?? "";
        var isTender = TenderTypes.Contains(noticeType);
        var isAward = AwardTypes.Contains(noticeType);
        var id = notice.PublicationNumber?.Trim();
        var publishedOn = ParseDate(notice.PublicationDate);

        if ((!isTender && !isAward) || string.IsNullOrEmpty(id) || publishedOn == null)
        {
            return [];
        }

        // What every event from this notice shares. The winner is added per event below.
        TriggerEvent NewEvent() => new()
        {
            Source = DataSources.Ted,
            SourceId = id,
            SourceUrl = NoticeUrl(id),
            Type = isTender ? EventType.OpenTender : EventType.ContractWon,
            Title = TedJson.First(notice.Title) ?? "",
            PublishedOn = publishedOn.Value,
            Deadline = isTender ? EarliestDate(notice.TenderDeadlines) : null,
            ValueNok = isTender
                ? ValueInNok(notice.EstimatedValue, notice.EstimatedValueCurrency) ?? ValueInNok(notice.TotalValue, notice.TotalValueCurrency)
                : ValueInNok(notice.ResultValue, notice.ResultValueCurrency) ?? ValueInNok(notice.TotalValue, notice.TotalValueCurrency),
            BuyerName = TedJson.First(notice.BuyerName) ?? "",
            BuyerOrgNumber = TedJson.First(notice.BuyerIdentifier), // EventStore cleans it up
            CountyNumber = County(notice),
            CpvCodes = CpvCodes(notice),
            Description = DescriptionText.Shorten(TedJson.First(notice.Description)),
            IsFrameworkAgreement = IsFrameworkAgreement(notice),
        };

        if (isTender)
        {
            return [NewEvent()];
        }

        var winners = Winners(notice, awardParties);
        if (winners.Count == 0)
        {
            // An award without a named winner: the contract was still awarded, so keep it, without a contractor.
            return [NewEvent()];
        }

        return winners.Select(winner =>
        {
            var e = NewEvent();
            e.ContractorOrgNumber = winner.OrgNumber;
            e.ContractorName = winner.Name;
            return e;
        }).ToList();
    }

    // The winners as (org number, name) pairs.
    // Best: the notice's full file, which says who signed a contract (awardParties).
    // Without it, TED's search fields. Careful: "winner-identifier" lists the org number of EVERY company that
    // bid, while "winner-name" only names the real winners (checked on 5 notices, 2026-11-04). So:
    // - the same number of each: everyone who bid won, so we pair them up (1st with 1st, ...);
    // - otherwise: only the names. We can't tell which org number is the winner's, and we never guess
    //   (E2 looks the names up in Brønnøysund).
    private static List<(string? OrgNumber, string? Name)> Winners(TedNotice notice, TedAwardParties? awardParties)
    {
        if (awardParties is { Winners.Count: > 0 })
        {
            return awardParties.Winners.Select(winner => (winner.OrgNumber, winner.Name)).ToList();
        }

        // The same bidder can appear once per lot: keep each org number once, in order.
        var ids = TedJson.Texts(notice.WinnerIdentifiers)
            .DistinctBy(raw => OrgNumber.Normalise(raw) ?? raw)
            .ToList();
        var names = TedJson.Texts(notice.WinnerNames);

        if (ids.Count == names.Count)
        {
            // Zip pairs the 1st with the 1st, the 2nd with the 2nd, ...
            return ids.Zip(names, (orgNumber, name) => ((string?)orgNumber, (string?)name)).ToList();
        }

        return names.Select(name => ((string?)null, (string?)name)).ToList();
    }

    // The county of the work. Rules, in order:
    // 1. The place of performance names exactly one county → that one.
    // 2. It names none (only "NOR", "anyw" or an old merged county) → the buyer's county, if known.
    // 3. It names several (about 6 % of notices) → the buyer's county if it's one of them, else null.
    // The CPV codes, main code first, without repeats ("45231300,45232400"); null if TED gave none.
    private static string? CpvCodes(TedNotice notice)
    {
        var codes = TedJson.Texts(notice.MainCpv).Concat(TedJson.Texts(notice.CpvCodes)).Select(c => c.Trim()).Distinct().ToList();
        return codes.Count > 0 ? string.Join(",", codes) : null;
    }

    // True if any lot is a framework agreement, false if TED says none is, null if TED doesn't say.
    private static bool? IsFrameworkAgreement(TedNotice notice)
    {
        var lots = TedJson.Texts(notice.FrameworkLots);
        return lots.Count == 0 ? null : lots.Any(kind => !string.Equals(kind, "none", StringComparison.OrdinalIgnoreCase));
    }

    private static string? County(TedNotice notice)
    {
        var placeCounties = TedJson.Texts(notice.PlaceOfPerformance)
            .Select(NutsCounties.CountyFor)
            .OfType<string>() // drops the nulls
            .Distinct()
            .ToList();
        var buyerCounty = NutsCounties.CountyFor(TedJson.First(notice.BuyerPlaceCode));

        return placeCounties.Count switch
        {
            1 => placeCounties[0],
            0 => buyerCounty,
            _ => placeCounties.Contains(buyerCounty ?? "") ? buyerCounty : null,
        };
    }

    // A value, but only when TED says it's in NOK: we never convert currencies or assume one.
    private static decimal? ValueInNok(JsonElement value, JsonElement currency)
    {
        if (!string.Equals(TedJson.First(currency), "NOK", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // InvariantCulture reads "1500000.50" with a dot, whatever language Windows is set to.
        return decimal.TryParse(TedJson.First(value), NumberStyles.Float, CultureInfo.InvariantCulture, out var amount) && amount > 0
            ? amount
            : null;
    }

    // The earliest of several dates (one per lot), e.g. ["2026-11-27Z", "2026-11-20Z"] → 20 November.
    private static DateOnly? EarliestDate(JsonElement dates)
    {
        return TedJson.Texts(dates).Select(ParseDate).Where(date => date != null).Min();
    }

    // TED writes dates with a time zone after them: "2026-10-15+02:00" or "2026-11-20Z". The date itself is
    // the first 10 characters.
    private static DateOnly? ParseDate(string? text)
    {
        if (text == null || text.Length < 10)
        {
            return null;
        }

        return DateOnly.TryParseExact(text[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }
}
