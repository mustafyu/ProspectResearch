using ProspectResearch.Core.AI;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Relevance;
using ProspectResearch.Tests.Collector;

namespace ProspectResearch.Tests.Relevance;

/// <summary>
/// Tests for TenderChecker on a test database with a pretend AI (FakeTenderClassifier): only recent notices no
/// hard rule decides are sent, once per notice; answers are saved and used when events are read; a quote that
/// isn't in the text doesn't count; a checked notice isn't sent again unless its text changes; and the monthly
/// limit stops the check before a call.
/// </summary>
public class TenderCheckerTests : IAsyncLifetime
{
    private static readonly TimeProvider Clock = CollectorTestHelpers.ClockAt(new DateTimeOffset(2026, 11, 6, 10, 0, 0, TimeSpan.Zero));
    private static readonly DateOnly Today = new(2026, 11, 6);

    private TestDatabase _db = null!;
    private EventStore _events = null!;
    private TenderCheckStore _checks = null!;
    private readonly FakeTenderClassifier _ai = new();

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _events = new EventStore(_db.DatabasePath, Clock);
        _checks = new TenderCheckStore(_db.DatabasePath);

        await _events.SaveAsync(
        [
            Tender("t-unclear", "Storavatnet bussanlegg", "45000000,71000000", deadline: Today.AddDays(10)), // to check
            Tender("t-clear", "Tverrgående vegoppmerking", "45233221", deadline: Today.AddDays(10)),      // a hard rule
            Tender("t-past", "Gammel hall", "45000000", deadline: Today.AddDays(-1)),                     // deadline passed
            Award("a-two", "Prosjekt 1276801", "914366240", Today.AddDays(-5)),                           // two winners,
            Award("a-two", "Prosjekt 1276801", "959870373", Today.AddDays(-5)),                           // one notice
            Award("a-old", "Prosjekt 999", "914366240", Today.AddDays(-60)),                              // not recent
        ]);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    private static TriggerEvent Tender(string id, string title, string cpv, DateOnly deadline) => new()
    {
        Source = DataSources.Doffin, SourceId = id, Type = EventType.OpenTender, Title = title, CpvCodes = cpv,
        Description = $"{title}. Beskrivelse av arbeidet.", PublishedOn = Today.AddDays(-20), Deadline = deadline, BuyerName = "Eksempel kommune",
    };

    private static TriggerEvent Award(string id, string title, string winner, DateOnly published) => new()
    {
        Source = DataSources.Doffin, SourceId = id, Type = EventType.ContractWon, Title = title, CpvCodes = "45000000",
        PublishedOn = published, ContractorOrgNumber = winner, BuyerName = "Eksempel kommune",
    };

    private TenderChecker Checker(decimal limitNok = 100m) =>
        new(_ai, _events, _checks, new AiSpending(limitNok, _db.DatabasePath, Clock), Clock);

    // The rows as the search reads them, with the saved checks.
    private async Task<List<EventRow>> Rows() =>
        await new EventOverview(_events, new OrganisationStore(_db.DatabasePath), new MunicipalityPointStore(_db.DatabasePath), _checks)
            .ListAsync(Today.AddDays(-180));

    [Fact]
    public async Task OnlyRecentNoticesNoHardRuleDecides_AreChecked_OncePerNotice()
    {
        var toCheck = await Checker().ListToCheckAsync();

        Assert.Equal(["Prosjekt 1276801", "Storavatnet bussanlegg"], toCheck.Select(e => e.Title).Order());
    }

    [Fact]
    public async Task TheAnswers_AreSaved_AndUsedWhenTheEventsAreRead()
    {
        _ai.AnswersByTitle["Storavatnet bussanlegg"] = (WorkKind.CivilWorks, "bussanlegg");

        var summary = await Checker().CheckAsync();

        Assert.Equal(1, summary.Calls);                     // both notices in one call
        Assert.Equal(1, summary.Checked);                   // the other notice got no answer: tried again next run
        Assert.Equal(1, summary.Decided);
        var row = (await Rows()).Single(r => r.Event.SourceId == "t-unclear");
        Assert.Equal(WorkKind.CivilWorks, row.Work!.Kind);
        Assert.Equal(WorkKindBasis.Ai, row.Work.Basis);
        Assert.Equal("bussanlegg", row.Work.BasisValue);
    }

    [Fact]
    public async Task AQuoteThatIsntInTheText_DoesntCount()
    {
        _ai.AnswersByTitle["Storavatnet bussanlegg"] = (WorkKind.Building, "ny skole");

        var summary = await Checker().CheckAsync();

        Assert.Equal(0, summary.Decided);
        Assert.Equal(WorkKind.Unclear, (await Rows()).Single(r => r.Event.SourceId == "t-unclear").Work!.Kind);
    }

    [Fact]
    public async Task ACheckedNotice_IsntCheckedAgain_UnlessItsTextChanges()
    {
        _ai.AnswersByTitle["Storavatnet bussanlegg"] = (null, null); // checked, but the AI couldn't tell
        _ai.AnswersByTitle["Prosjekt 1276801"] = (null, null);
        await Checker().CheckAsync();

        Assert.Empty(await Checker().ListToCheckAsync());

        var changed = Tender("t-unclear", "Storavatnet bussanlegg, endret", "45000000,71000000", deadline: Today.AddDays(10));
        await _events.SaveAsync([changed]);
        Assert.Equal(["Storavatnet bussanlegg, endret"], (await Checker().ListToCheckAsync()).Select(e => e.Title));
    }

    [Fact]
    public async Task TheMonthlyLimit_StopsTheCheck_BeforeACall()
    {
        var spending = new AiSpending(0.10m, _db.DatabasePath, Clock);
        await spending.LogAsync("tenderCheck", AiPrices.HaikuModel, 0, 0, 0.08m); // already spent this month
        _ai.MaxCostPerCall = 0.05m;                                              // 0.08 + 0.05 > 0.10

        var summary = await Checker(0.10m).CheckAsync();

        Assert.True(summary.StoppedAtLimit);
        Assert.Empty(_ai.Calls);
    }

    [Fact]
    public async Task EveryCall_IsLogged_EvenWhenItsAnswerCantBeUsed()
    {
        _ai.Problem = "The answer was cut off (too long).";

        var summary = await Checker().CheckAsync();

        Assert.Equal(1, summary.Problems);
        Assert.Equal(0, summary.Checked);
        Assert.Equal(summary.CostNok, await new AiSpending(100m, _db.DatabasePath, Clock).SpentThisMonthNokAsync());
        Assert.NotEmpty(await Checker().ListToCheckAsync()); // tried again next run
    }

    [Fact]
    public async Task TheMonth_IsTheNorwegianMonth()
    {
        // 23:30 UTC on 31 October is 00:30 on 1 November in Norway: it counts in November.
        await new AiSpending(100m, _db.DatabasePath, CollectorTestHelpers.ClockAt(new DateTimeOffset(2026, 10, 31, 23, 30, 0, TimeSpan.Zero)))
            .LogAsync("tenderCheck", AiPrices.HaikuModel, 0, 0, 1m);
        await new AiSpending(100m, _db.DatabasePath, CollectorTestHelpers.ClockAt(new DateTimeOffset(2026, 10, 31, 22, 30, 0, TimeSpan.Zero)))
            .LogAsync("tenderCheck", AiPrices.HaikuModel, 0, 0, 5m); // 23:30 on 31 October in Norway

        Assert.Equal(1m, await new AiSpending(100m, _db.DatabasePath, Clock).SpentThisMonthNokAsync());
    }

    [Fact]
    public void AQuote_IsFound_IgnoringCaseSpacesAndQuotationMarks()
    {
        var e = new TriggerEvent { Title = "Ny  barnehage på Sem", Description = "Riving av eksisterende bygg." };

        Assert.True(TenderChecker.IsInText("«ny barnehage»", e));
        Assert.True(TenderChecker.IsInText("RIVING av", e));
        Assert.False(TenderChecker.IsInText("ny skole", e));
        Assert.False(TenderChecker.IsInText("  ", e));
    }

    [Fact]
    public void AnAnswerWithoutAQuoteInTheText_HasEveryVerdictUnsure()
    {
        var e = Tender("t-x", "Storavatnet bussanlegg", "45000000", deadline: Today);
        var verdicts = new Dictionary<ProspectResearch.Core.Fit.RentalCategory, Verdict> { [ProspectResearch.Core.Fit.RentalCategory.Lifts] = Verdict.No };

        var made = TenderChecker.ToCheck(e, new TenderAnswer("1", WorkKind.Building, "ny skole", verdicts, IsEquipmentHire: true), "m", DateTime.UtcNow);
        var found = TenderChecker.ToCheck(e, new TenderAnswer("1", WorkKind.CivilWorks, "bussanlegg", verdicts), "m", DateTime.UtcNow);

        Assert.Null(made.Kind);
        Assert.False(made.IsEquipmentHire);
        Assert.All(made.ToVerdicts()!.PerType.Values, v => Assert.Equal(Verdict.Unsure, v));
        Assert.Equal(6, made.ToVerdicts()!.PerType.Count);
        Assert.Equal("lifts:no", found.Verdicts);
        Assert.Equal(Verdict.No, found.ToVerdicts()!.For(ProspectResearch.Core.Fit.RentalCategory.Lifts));
    }
}
