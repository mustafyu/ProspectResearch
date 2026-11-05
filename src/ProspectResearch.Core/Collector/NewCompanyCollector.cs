using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Collector;

/// <summary>
/// Collects newly registered contractor companies from Brønnøysund as "Ny bedrift" events (E4): one search
/// per run (BrregChangesClient.SearchNewContractorsAsync; only AS, ASA, ANS and DA, see its CompanyForms).
/// A new company only counts as recent for about three weeks, so the first run looks 3 weeks back; later runs
/// start a week before the newest one saved. About 40 new contractor companies a week in all of Norway.
/// </summary>
public class NewCompanyCollector : IEventCollector
{
    /// <summary>How far back the first run looks.</summary>
    public const int WindowDays = 21;

    private readonly BrregChangesClient _brreg;
    private readonly EventStore _events;
    private readonly TimeProvider _time;
    private readonly bool _fromScratch;

    // The TimeProvider is the clock; tests pass a pretend one. Leave it out to use the real clock.
    // "fromScratch" looks the whole 3 weeks back again.
    public NewCompanyCollector(BrregChangesClient brreg, EventStore events, TimeProvider? time = null, bool fromScratch = false)
    {
        _brreg = brreg;
        _events = events;
        _time = time ?? TimeProvider.System;
        _fromScratch = fromScratch;
    }

    /// <inheritdoc />
    public string Source => DataSources.Brreg;

    /// <inheritdoc />
    public async Task<CollectionSummary> CollectAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var today = CollectionPlan.TodayInNorway(_time);
        var windowStart = today.AddDays(-WindowDays);
        var latest = _fromScratch ? null : await _events.LatestPublishedOnAsync(Source, EventType.NewCompany);
        var from = latest == null || latest.Value.AddDays(-CollectionPlan.OverlapDays) < windowStart
            ? windowStart
            : latest.Value.AddDays(-CollectionPlan.OverlapDays);

        cancellationToken.ThrowIfCancellationRequested();
        var companies = await _brreg.SearchNewContractorsAsync(from, today);
        var (added, updated) = await _events.SaveAsync(companies.Select(ToEvent));
        progress?.Report($"{Source}: {companies.Count} contractor companies registered {from:yyyy-MM-dd} – {today:yyyy-MM-dd}");

        return new CollectionSummary
        {
            Source = Source, From = from, To = today,
            NoticesRead = companies.Count, EventsAdded = added, EventsUpdated = updated,
        };
    }

    /// <summary>The "Ny bedrift" event for one new company, e.g. "Nyregistrert: Oppføring av bygninger".</summary>
    public static TriggerEvent ToEvent(NewContractor company)
    {
        return new TriggerEvent
        {
            Source = DataSources.Brreg,
            SourceId = company.OrgNumber, // one "new company" event per company
            SourceUrl = BrregLinks.CompanyPage(company.OrgNumber),
            Type = EventType.NewCompany,
            Title = string.IsNullOrWhiteSpace(company.IndustryDescription)
                ? "Nyregistrert bedrift"
                : $"Nyregistrert: {company.IndustryDescription}",
            PublishedOn = company.RegisteredOn,
            BuyerName = "",
            ContractorOrgNumber = company.OrgNumber,
            ContractorName = company.Name,
            CountyNumber = company.CountyNumber,
            MunicipalityNumber = company.MunicipalityNumber,
        };
    }
}
