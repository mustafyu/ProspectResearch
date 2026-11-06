using System.Text.Json;
using ProspectResearch.Core.Doffin;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Tests.Doffin;

/// <summary>
/// Tests for DoffinNoticeMapper, mostly on real Doffin notices saved in Fixtures/doffin-search-page.json
/// (from the phase 1 test). Each notice was picked for one case: a tender in one county, a tender "anywhere",
/// a tender in two counties, an award with one winner, an award where one company won three lots, and an
/// advisory and a cancelled notice that must give no events.
/// </summary>
public class DoffinNoticeMapperTests
{
    // The fixture, read once for all tests ("static" = shared by the whole class).
    private static readonly List<DoffinNotice> Fixture =
        JsonSerializer.Deserialize<DoffinSearchResponse>(File.ReadAllText(FakeDoffin.FixturePath))!.Hits!;

    private static List<TriggerEvent> EventsFor(string id)
    {
        return DoffinNoticeMapper.ToEvents(Fixture.Single(n => n.Id == id));
    }

    // A made-up notice for cases the fixture doesn't have. Only for the fields a test is about.
    private static DoffinNotice MadeUp(string json)
    {
        return JsonSerializer.Deserialize<DoffinNotice>(json)!;
    }

    // ---- Tenders ----

    [Fact]
    public void Tender_BecomesAnOpenTender_WithEverythingDoffinSays()
    {
        var tender = Assert.Single(EventsFor("2025-117569"));

        Assert.Equal(EventType.OpenTender, tender.Type);
        Assert.Equal(DataSources.Doffin, tender.Source);
        Assert.Equal("2025-117569", tender.SourceId);
        Assert.Equal("https://www.doffin.no/notices/2025-117569", tender.SourceUrl);
        Assert.Equal("Barneskole på Sem", tender.Title);
        Assert.Equal(new DateOnly(2025, 11, 20), tender.PublishedOn);
        Assert.Equal(new DateOnly(2026, 1, 8), tender.Deadline);  // 22:59 UTC = 23:59 in Norway, the same day
        Assert.Equal(100_000_000m, tender.ValueNok);
        Assert.Equal("Notodden kommune", tender.BuyerName);
        Assert.Equal("938583986", tender.BuyerOrgNumber);
        Assert.Equal("40", tender.CountyNumber);                  // NO094 = Telemark
        Assert.Null(tender.ContractorName);
    }

    [Fact]
    public void Tender_AnywhereOrInTwoCounties_LeavesTheCountyEmpty()
    {
        Assert.Null(Assert.Single(EventsFor("2025-118876")).CountyNumber); // "anyw": Statsbygg on Svalbard
        Assert.Null(Assert.Single(EventsFor("2025-117859")).CountyNumber); // Rogaland and Agder
    }

    [Fact]
    public void Tender_WithoutAValue_LeavesItEmpty()
    {
        Assert.Null(Assert.Single(EventsFor("2025-118876")).ValueNok);
    }

    [Fact]
    public void Deadline_JustAfterMidnightInNorway_IsTheNorwegianDay()
    {
        // 23:30 UTC on 5 January = 00:30 on 6 January in Norway (winter time, UTC+1).
        var notice = MadeUp("""
            {"id": "2026-1", "type": "ANNOUNCEMENT_OF_COMPETITION", "publicationDate": "2025-12-01",
             "deadline": "2026-01-05T23:30:00Z"}
            """);

        Assert.Equal(new DateOnly(2026, 1, 6), Assert.Single(DoffinNoticeMapper.ToEvents(notice)).Deadline);
    }

    [Fact]
    public void Value_InAnotherCurrency_IsLeftOut()
    {
        var notice = MadeUp("""
            {"id": "2026-1", "type": "ANNOUNCEMENT_OF_COMPETITION", "publicationDate": "2025-12-01",
             "estimatedValue": {"amount": 1000000, "currencyCode": "EUR"}}
            """);

        Assert.Null(Assert.Single(DoffinNoticeMapper.ToEvents(notice)).ValueNok);
    }

    // ---- Awards and winners ----

    [Fact]
    public void Award_WithOneWinner_GivesOneContractWon()
    {
        var award = Assert.Single(EventsFor("2025-118792"));

        Assert.Equal(EventType.ContractWon, award.Type);
        Assert.Equal(("912854892", "c&m brannsikring as"), (award.ContractorOrgNumber, award.ContractorName));
        Assert.Equal("940 101 808", award.BuyerOrgNumber); // as Doffin wrote it: EventStore cleans it up
        Assert.Equal("55", award.CountyNumber);             // NO072 = Troms
        Assert.Null(award.Deadline);
    }

    [Fact]
    public void Award_WhereOneCompanyWonSeveralLots_GivesOneEventPerCompany()
    {
        // Troll Entreprenør won three lots, Trond Tverå AS one: two companies, two events.
        var events = EventsFor("2025-119293");

        Assert.Equal(["997970977", "912665143"], events.Select(e => e.ContractorOrgNumber));
        Assert.All(events, e => Assert.Null(e.Deadline)); // awards have no bid deadline, even if Doffin sends one
    }

    [Fact]
    public void Award_WithoutWinner_IsKept_WithoutAContractor()
    {
        var notice = MadeUp("""
            {"id": "2026-1", "type": "ANNOUNCEMENT_OF_CONCLUSION_OF_CONTRACT", "publicationDate": "2025-12-01",
             "lots": [{"winner": []}, {"winner": null}]}
            """);

        var award = Assert.Single(DoffinNoticeMapper.ToEvents(notice));
        Assert.Null(award.ContractorOrgNumber);
        Assert.Null(award.ContractorName);
    }

    // ---- Notices that give no events ----

    [Theory]
    [InlineData("2025-118874")] // advisory notice: a market dialogue, no tender yet
    [InlineData("2025-118718")] // cancelled: the contract was never awarded
    public void OtherNoticeTypes_GiveNoEvents(string id)
    {
        Assert.Empty(EventsFor(id));
    }

    [Theory]
    [InlineData("""{"type": "ANNOUNCEMENT_OF_COMPETITION", "publicationDate": "2025-12-01"}""")]               // no ID
    [InlineData("""{"id": "2026-1", "type": "ANNOUNCEMENT_OF_COMPETITION", "publicationDate": "1. desember"}""")] // unreadable date
    public void NoticeWithoutIdOrDate_GivesNoEvents(string json)
    {
        Assert.Empty(DoffinNoticeMapper.ToEvents(MadeUp(json)));
    }

    [Fact]
    public void NoticeWithoutPublicationDate_UsesTheDayItWasIssued()
    {
        var notice = MadeUp("""
            {"id": "2026-1", "type": "ANNOUNCEMENT_OF_COMPETITION", "issueDate": "2025-12-01T14:37:03Z"}
            """);

        Assert.Equal(new DateOnly(2025, 12, 1), Assert.Single(DoffinNoticeMapper.ToEvents(notice)).PublishedOn);
    }

    [Fact]
    public void EveryNoticeInTheFixture_CanBeRead()
    {
        // 7 notices: 3 tenders, 2 awards (1 + 2 companies), an advisory and a cancelled notice.
        Assert.Equal(7, Fixture.Count);
        Assert.Equal(6, Fixture.Sum(n => DoffinNoticeMapper.ToEvents(n).Count));
    }

    // ---- Kind of work (E7b) ----

    [Fact]
    public void Tender_KeepsItsCpvCodes_MainFirst_AndAShortDescription()
    {
        var tender = Assert.Single(EventsFor("2025-117569"));

        Assert.Equal("45262700,45210000,71200000", tender.CpvCodes);
        Assert.StartsWith("Notodden kommune (org.nr. 938 583 986) skal bygge om Heddal", tender.Description);
        Assert.True(tender.Description!.Length <= 601);
        Assert.Null(tender.IsFrameworkAgreement); // Doffin doesn't say: the rules look for "rammeavtale" instead
    }

    [Fact]
    public void Description_LosesEmailsAndPhoneNumbers()
    {
        var notice = MadeUp("""
            {"id": "2026-1", "type": "ANNOUNCEMENT_OF_COMPETITION", "heading": "Skole", "publicationDate": "2026-11-01",
             "cpvCodes": ["45214200"], "description": "Kontakt Kari på kari@kommune.no eller 91234567."}
            """);

        var tender = Assert.Single(DoffinNoticeMapper.ToEvents(notice));

        Assert.Equal("Kontakt Kari på eller .", tender.Description);
    }
}
