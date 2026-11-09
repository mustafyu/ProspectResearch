using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Leads;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Tests.Leads;

/// <summary>
/// Tests for LeadSearch on a test database: only fitting, recent events become leads; a contractor's events
/// are one lead; the order is tenders by deadline, then contracts won, then the openers; and what the fit
/// filter hid is counted.
/// </summary>
public class LeadSearchTests : IAsyncLifetime
{
    private static readonly DateOnly Today = new(2026, 11, 5);

    private TestDatabase _db = null!;
    private EventStore _events = null!;
    private OrganisationStore _organisations = null!;

    private static readonly CustomerProfile ScaffoldingInMoreOgRomsdal = new()
    {
        Rents = new HashSet<RentalCategory> { RentalCategory.Scaffolding },
        Depots = [new Depot("Storgata 1, 6413 MOLDE", "1506", new GeoPoint(62.737, 7.159))],
        RadiusKm = 50,
    };

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _events = new EventStore(_db.DatabasePath);
        _organisations = new OrganisationStore(_db.DatabasePath);

        await _organisations.SaveAsync(
        [
            new Organisation { OrgNumber = "914366240", Found = true, Name = "EKSEMPEL BYGG AS", IndustryCode = "41.000", CountyNumber = "15", ProfitNok = 2_000_000, RevenueNok = 40_000_000, RevenueYear = 2025 },
            new Organisation { OrgNumber = "959870373", Found = true, Name = "GRAVING AS", IndustryCode = "43.120", CountyNumber = "15" },
        ]);
        await _events.SaveAsync(
        [
            Event("t-late", EventType.OpenTender, "Skole", deadline: new DateOnly(2026, 12, 1)),
            Event("t-soon", EventType.OpenTender, "Barnehage", deadline: new DateOnly(2026, 11, 20)),
            Event("t-past", EventType.OpenTender, "Gammel", deadline: new DateOnly(2026, 11, 1)),        // deadline passed
            Event("t-oslo", EventType.OpenTender, "Oslo", deadline: new DateOnly(2026, 11, 20), county: "03"), // outside the area
            Event("a-1", EventType.ContractWon, "Bygg", winner: "914366240", published: new DateOnly(2026, 10, 30)),
            Event("j-1", EventType.JobAd, "Tømrer", winner: "914366240", published: new DateOnly(2026, 11, 3)),
            Event("j-old", EventType.JobAd, "Snekker", winner: "914366240", published: new DateOnly(2026, 9, 1)), // not recent
            Event("a-2", EventType.ContractWon, "Grøft", winner: "959870373", published: new DateOnly(2026, 11, 2)), // groundworks: no scaffolding
        ]);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    private static TriggerEvent Event(string id, EventType type, string title, DateOnly? deadline = null, string? winner = null,
        DateOnly? published = null, string county = "15") => new()
    {
        Source = DataSources.Doffin, SourceId = id, Type = type, Title = title, Deadline = deadline, CountyNumber = county,
        PublishedOn = published ?? new DateOnly(2026, 10, 20), ContractorOrgNumber = winner, BuyerName = "Eksempel kommune",
    };

    private async Task<LeadSearchResult> Search(CustomerProfile? profile = null) =>
        await new LeadSearch(new EventOverview(_events, _organisations, new MunicipalityPointStore(_db.DatabasePath)))
            .SearchAsync(profile ?? ScaffoldingInMoreOgRomsdal, Today);

    [Fact]
    public async Task Leads_AreTendersByDeadline_ThenContractors()
    {
        var result = await Search();

        Assert.Equal(["Barnehage", "Skole", "EKSEMPEL BYGG AS"], result.Leads.Select(l => l.Name));
        Assert.Equal([LeadCategory.OpenTender, LeadCategory.OpenTender, LeadCategory.ContractWon], result.Leads.Select(l => l.Category));
    }

    [Fact]
    public async Task AContractorsRecentEvents_AreOneLead_ContractWonFirst()
    {
        var builder = (await Search(ScaffoldingInMoreOgRomsdal with { IncludeOpeners = true })).Leads.Single(l => l.OrgNumber == "914366240");

        Assert.Equal([EventType.ContractWon, EventType.JobAd], builder.Events.Select(e => e.Type)); // the old job ad isn't recent
        Assert.Equal(RiskLevel.Green, builder.Risk.Level);
    }

    [Fact]
    public async Task ALead_IsNamedAsInBrønnøysund_NotAsTheSourceWroteIt()
    {
        // A recruiter posted the job ad: the recruiter's name, the client's org number.
        var byRecruiter = Event("j-2", EventType.JobAd, "Elektriker", winner: "914366240", published: new DateOnly(2026, 11, 4));
        byRecruiter.ContractorName = "Eksempel Rekruttering AS";
        await _events.SaveAsync([byRecruiter]);

        var builder = (await Search()).Leads.Single(l => l.OrgNumber == "914366240");

        Assert.Equal("EKSEMPEL BYGG AS", builder.Name);
    }

    [Fact]
    public async Task WhatTheFitFilterHid_IsCounted()
    {
        var hidden = (await Search()).Hidden;

        Assert.Equal((1, 0), hidden[FitReason.OutsideArea]);   // the Oslo tender (no company)
        Assert.Equal((1, 1), hidden[FitReason.WorkNotRented]); // the groundworks company
    }

    [Fact]
    public async Task AContractWon_IsShownForContractWonDays_ThenNoLonger()
    {
        // Two more contractors' awards: one published exactly ContractWonDays ago, one a day before that.
        // (Valid org numbers: EventStore drops ones that fail the mod-11 check.)
        await _organisations.SaveAsync(
        [
            new Organisation { OrgNumber = "910000004", Found = true, Name = "AKKURAT BYGG AS", IndustryCode = "41.000", CountyNumber = "15" },
            new Organisation { OrgNumber = "910000012", Found = true, Name = "FOR SENT BYGG AS", IndustryCode = "41.000", CountyNumber = "15" },
        ]);
        await _events.SaveAsync(
        [
            Event("a-edge", EventType.ContractWon, "Hall", winner: "910000004", published: Today.AddDays(-LeadSearch.ContractWonDays)),
            Event("a-old", EventType.ContractWon, "Hall", winner: "910000012", published: Today.AddDays(-LeadSearch.ContractWonDays - 1)),
        ]);

        var names = (await Search()).Leads.Select(l => l.Name).ToList();

        Assert.Contains("AKKURAT BYGG AS", names);
        Assert.DoesNotContain("FOR SENT BYGG AS", names);
    }

    [Fact]
    public async Task TendersHiddenForTheirKindOfWork_AreCounted_AndListedSeparately()
    {
        var broadband = Event("t-fiber", EventType.OpenTender, "Utbygging av bredbånd", deadline: new DateOnly(2026, 11, 25));
        broadband.CpvCodes = "45231600,45000000";
        await _events.SaveAsync([broadband]);

        var result = await Search();

        Assert.DoesNotContain("Utbygging av bredbånd", result.Leads.Select(l => l.Name));
        Assert.Equal((1, 0), result.Hidden[FitReason.WorkKindNotRented]);
        var hidden = Assert.Single(result.HiddenLeads);
        Assert.Equal("Utbygging av bredbånd", hidden.Name);
        Assert.Equal(WorkKind.Telecom, hidden.Main.Work!.Kind);
    }

    [Fact]
    public async Task AContractWithSeveralWinners_SaysHowManyShareTheValue()
    {
        // One framework agreement notice, two winners, one value for the whole agreement.
        await _organisations.SaveAsync(
        [
            new Organisation { OrgNumber = "910000004", Found = true, Name = "AKKURAT BYGG AS", IndustryCode = "41.000", CountyNumber = "15" },
        ]);
        var first = Event("a-frame", EventType.ContractWon, "Rammeavtale bygg", winner: "914366240", published: new DateOnly(2026, 11, 2));
        var second = Event("a-frame", EventType.ContractWon, "Rammeavtale bygg", winner: "910000004", published: new DateOnly(2026, 11, 2));
        first.ValueNok = second.ValueNok = 500_000_000;
        await _events.SaveAsync([first, second]);

        var leads = (await Search()).Leads;

        var shared = leads.Single(l => l.OrgNumber == "910000004").Main;
        Assert.Equal(2, shared.WinnersOnNotice);
        Assert.Equal(1, leads.Single(l => l.Name == "Barnehage").Main.WinnersOnNotice); // a tender
    }

    [Fact]
    public async Task AContractWonByThreeCompanies_IsOneRow_ListingTheWinners()
    {
        // One framework agreement notice, three building contractors in Møre og Romsdal.
        await _organisations.SaveAsync(
        [
            new Organisation { OrgNumber = "910000004", Found = true, Name = "AKKURAT BYGG AS", IndustryCode = "41.000", CountyNumber = "15" },
            new Organisation { OrgNumber = "910000012", Found = true, Name = "FOR SENT BYGG AS", IndustryCode = "41.000", CountyNumber = "15" },
        ]);
        var notice = new[] { "914366240", "910000004", "910000012" }
            .Select(winner => Event("a-three", EventType.ContractWon, "Rammeavtale byggarbeider", winner: winner, published: new DateOnly(2026, 11, 3)))
            .ToList();
        await _events.SaveAsync(notice);

        var leads = (await Search()).Leads;

        var row = Assert.Single(leads, l => l.Winners.Count > 0);
        Assert.Equal("Rammeavtale byggarbeider", row.Name);
        Assert.Equal(LeadCategory.ContractWon, row.Category);
        Assert.Equal(["AKKURAT BYGG AS", "EKSEMPEL BYGG AS", "FOR SENT BYGG AS"], row.Winners);
        Assert.DoesNotContain(leads, l => l.OrgNumber == "910000004"); // no separate row for a winner
    }

    [Fact]
    public async Task JobAds_AreHiddenByDefault_AndCounted()
    {
        var result = await Search();

        var builder = result.Leads.Single(l => l.OrgNumber == "914366240");
        Assert.DoesNotContain(builder.Events, e => e.Type == EventType.JobAd);
        Assert.Equal(1, result.Hidden[FitReason.OpenersOff].Events); // the recent job ad (the old one isn't recent)
    }

    [Fact]
    public async Task AnIncompleteSetup_IsRefused()
    {
        var empty = ScaffoldingInMoreOgRomsdal with { Rents = new HashSet<RentalCategory>() };

        await Assert.ThrowsAsync<ArgumentException>(() =>
            new LeadSearch(new EventOverview(_events, _organisations, new MunicipalityPointStore(_db.DatabasePath))).SearchAsync(empty, Today));
    }
}
