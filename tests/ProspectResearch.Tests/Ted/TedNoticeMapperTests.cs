using System.Text.Json;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Ted;

namespace ProspectResearch.Tests.Ted;

/// <summary>
/// Tests for TedNoticeMapper, mostly on real TED notices saved in Fixtures/ted-search-page.json (fetched
/// 2026-11-04 with TedClient's fields). Each notice was picked for one case: a tender without a deadline,
/// awards with two winners, more org numbers than names, no place of performance, several counties, an old
/// county code, and an early notice that must give no events.
/// </summary>
public class TedNoticeMapperTests
{
    // The fixture, read once for all tests ("static" = shared by the whole class).
    private static readonly List<TedNotice> Fixture = LoadFixture();

    private static List<TedNotice> LoadFixture()
    {
        return JsonSerializer.Deserialize<TedSearchResponse>(File.ReadAllText(FakeTed.FixturePath("ted-search-page.json")))!.Notices;
    }

    private static List<TriggerEvent> EventsFor(string publicationNumber)
    {
        return TedNoticeMapper.ToEvents(Fixture.Single(n => n.PublicationNumber == publicationNumber));
    }

    // A made-up notice for cases the fixture doesn't have. Only for the fields a test is about.
    private static TedNotice MadeUp(string json)
    {
        return JsonSerializer.Deserialize<TedNotice>(json)!;
    }

    // ---- Tenders ----

    [Fact]
    public void Tender_BecomesAnOpenTender_WithEverythingTedSays()
    {
        var tender = Assert.Single(EventsFor("728337-2026"));

        Assert.Equal(EventType.OpenTender, tender.Type);
        Assert.Equal(DataSources.Ted, tender.Source);
        Assert.Equal("728337-2026", tender.SourceId);
        Assert.Equal("https://ted.europa.eu/en/notice/-/detail/728337-2026", tender.SourceUrl);
        Assert.Equal("Framework agreement for fixed maths zones", tender.Title);
        Assert.Equal(new DateOnly(2026, 10, 21), tender.PublishedOn);
        Assert.Equal(new DateOnly(2026, 11, 3), tender.Deadline);
        Assert.Equal(14_400_000m, tender.ValueNok);
        Assert.Equal("Viken Vest innkjøpssamarbeid", tender.BuyerName);
        Assert.Equal("954597482", tender.BuyerOrgNumber);
        Assert.Null(tender.ContractorName);
        Assert.Null(tender.ContractorOrgNumber);
    }

    [Fact]
    public void Tender_WithoutDeadlineOrValue_LeavesThemEmpty()
    {
        var tender = Assert.Single(EventsFor("712748-2026"));

        Assert.Null(tender.Deadline);
        Assert.Null(tender.ValueNok);
        Assert.Equal("46", tender.CountyNumber); // Vestland
    }

    [Fact]
    public void Tender_WithSeveralLots_GetsTheEarliestDeadline()
    {
        var notice = MadeUp("""
            {"publication-number": "1-2026", "notice-type": "cn-standard", "publication-date": "2026-10-01+02:00",
             "deadline-receipt-tender-date-lot": ["2026-11-27Z", "2026-11-20Z", "2026-12-01Z"]}
            """);

        Assert.Equal(new DateOnly(2026, 11, 20), Assert.Single(TedNoticeMapper.ToEvents(notice)).Deadline);
    }

    [Fact]
    public void Value_InAnotherCurrency_IsLeftOut()
    {
        var notice = MadeUp("""
            {"publication-number": "1-2026", "notice-type": "cn-standard", "publication-date": "2026-10-01+02:00",
             "estimated-value-proc": "1000000", "estimated-value-cur-proc": "EUR"}
            """);

        Assert.Null(Assert.Single(TedNoticeMapper.ToEvents(notice)).ValueNok);
    }

    // ---- Awards and winners ----

    [Fact]
    public void Award_WithTwoWinners_GivesOneContractWonPerWinner()
    {
        var events = EventsFor("714650-2026");

        Assert.All(events, e => Assert.Equal(EventType.ContractWon, e.Type));
        Assert.Equal(
            [("943506698", "SOLLAND ELEKTRO AS"), ("981513886", "Rogaland Elektro AS")],
            events.Select(e => (e.ContractorOrgNumber, e.ContractorName)));
        Assert.All(events, e => Assert.Equal(120_000_000m, e.ValueNok)); // from "total-value"
        Assert.All(events, e => Assert.Null(e.Deadline));
    }

    [Fact]
    public void Award_UsesTheAwardedValue()
    {
        var award = Assert.Single(EventsFor("733370-2026"));

        Assert.Equal(113_254_080m, award.ValueNok); // "113254080.00"
        Assert.Equal("NO981929055MVA", award.ContractorOrgNumber); // as TED wrote it: EventStore cleans it up
    }

    [Fact]
    public void Award_WithMoreOrgNumbersThanNames_KeepsOnlyTheWinnersName()
    {
        // The search lists the org numbers of both bidders, but only names the winner. Without the notice's
        // full file we can't tell which number is the winner's, so we keep the name only.
        var award = Assert.Single(EventsFor("725241-2026"));

        Assert.Equal("BMO Entreprenør AS", award.ContractorName);
        Assert.Null(award.ContractorOrgNumber);
    }

    [Fact]
    public void Award_WithItsFullFile_TakesTheWinnersFromTheSignedContracts()
    {
        var notice = Fixture.Single(n => n.PublicationNumber == "725241-2026");
        var parties = TedAwardXml.Read(File.ReadAllText(FakeTed.FixturePath("ted-notice-725241-2026.xml")));

        var award = Assert.Single(TedNoticeMapper.ToEvents(notice, parties));

        Assert.Equal(("976098412", "BMO Entreprenør AS"), (award.ContractorOrgNumber, award.ContractorName));
    }

    [Fact]
    public void Award_WithAFullFileWithoutWinners_FallsBackToTheSearchNames()
    {
        var notice = Fixture.Single(n => n.PublicationNumber == "725241-2026");

        var award = Assert.Single(TedNoticeMapper.ToEvents(notice, new TedAwardParties([], [])));

        Assert.Equal("BMO Entreprenør AS", award.ContractorName);
    }

    [Fact]
    public void Award_WithTheSameWinnerForTwoLots_GivesOneEvent_WithItsName()
    {
        var notice = MadeUp("""
            {"publication-number": "1-2026", "notice-type": "can-standard", "publication-date": "2026-10-01+02:00",
             "winner-identifier": ["959870373", "NO959870373MVA"], "winner-name": {"eng": ["Aursnes Bygg AS"]}}
            """);

        var award = Assert.Single(TedNoticeMapper.ToEvents(notice));
        Assert.Equal(("959870373", "Aursnes Bygg AS"), (award.ContractorOrgNumber, award.ContractorName));
    }

    [Fact]
    public void Award_WithoutWinner_IsKept_WithoutAContractor()
    {
        var notice = MadeUp("""
            {"publication-number": "1-2026", "notice-type": "can-standard", "publication-date": "2026-10-01+02:00"}
            """);

        var award = Assert.Single(TedNoticeMapper.ToEvents(notice));
        Assert.Null(award.ContractorOrgNumber);
        Assert.Null(award.ContractorName);
    }

    // ---- County ----

    [Theory]
    [InlineData("714650-2026", "11")]  // the work is in Rogaland, the buyer (Statsbygg) in Oslo: the work wins
    [InlineData("725241-2026", "03")]  // Oslo, plus "anyw" (anywhere), which is ignored
    [InlineData("733370-2026", "18")]  // no county for the work, only "NOR": the buyer's county (Nordland)
    [InlineData("728337-2026", "33")]  // Buskerud and Telemark: the buyer is in Buskerud, one of them
    [InlineData("741144-2026", null)]  // Buskerud and Innlandet, the buyer in Oslo: can't tell
    [InlineData("667982-2024", null)]  // Viken (before 2024): several of today's counties
    public void County_FollowsThePlaceOfPerformance_ThenTheBuyer(string publicationNumber, string? expected)
    {
        Assert.All(EventsFor(publicationNumber), e => Assert.Equal(expected, e.CountyNumber));
    }

    // ---- Notices that give no events ----

    [Fact]
    public void EarlyNotice_GivesNoEvents()
    {
        Assert.Empty(EventsFor("711328-2026")); // "pin-only": a market dialogue, no tender yet
    }

    [Theory]
    [InlineData("""{"notice-type": "cn-standard", "publication-date": "2026-10-01+02:00"}""")]                              // no ID
    [InlineData("""{"publication-number": "1-2026", "notice-type": "cn-standard", "publication-date": "1. oktober"}""")] // unreadable date
    public void NoticeWithoutIdOrDate_GivesNoEvents(string json)
    {
        Assert.Empty(TedNoticeMapper.ToEvents(MadeUp(json)));
    }

    [Fact]
    public void EveryNoticeInTheFixture_CanBeRead()
    {
        // 9 notices: 1 early notice (no events), 4 tenders, 4 awards with 2 + 1 + 1 + 1 winners.
        Assert.Equal(9, Fixture.Count);
        Assert.Equal(9, Fixture.Sum(n => TedNoticeMapper.ToEvents(n).Count));
    }

    // ---- Kind of work (E7b) ----

    [Fact]
    public void Tender_KeepsTheMainCpvFirst_TheFrameworkFlag_AndAShortDescription()
    {
        var notice = MadeUp("""
            {"publication-number": "757028-2026", "notice-type": "cn-standard", "publication-date": "2026-11-02+01:00",
             "main-classification-proc": ["50710000"],
             "classification-cpv": ["50710000", "50711000", "45310000", "50710000", "45310000"],
             "framework-agreement-lot": ["fa-mix", "none"],
             "description-proc": {"eng": "The competition is for a framework agreement. Questions: post@example.no"}}
            """);

        var tender = Assert.Single(TedNoticeMapper.ToEvents(notice));

        Assert.Equal("50710000,50711000,45310000", tender.CpvCodes);
        Assert.True(tender.IsFrameworkAgreement); // one lot is a framework agreement
        Assert.Equal("The competition is for a framework agreement. Questions:", tender.Description);
    }

    [Fact]
    public void Tender_WithoutTheNewFields_LeavesThemEmpty()
    {
        var tender = Assert.Single(EventsFor("728337-2026")); // fetched before the collector asked for them

        Assert.Null(tender.CpvCodes);
        Assert.Null(tender.Description);
        Assert.Null(tender.IsFrameworkAgreement);
    }
}
