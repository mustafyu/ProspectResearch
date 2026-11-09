using ProspectResearch.Core.Events;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Tests.Relevance;

/// <summary>
/// Tests for TenderRules, on real titles and CPV code lists from Doffin and TED (November 2026): title words
/// first, then the main CPV code (or the first specific one after a general main code), else Unclear; the
/// framework agreement flag; the hard rules (Q5) and equipment hire; and the AI's saved check.
/// </summary>
public class TenderRulesTests
{
    private static TenderClass Classify(string? cpv, string title, string? description = null, bool? framework = null) =>
        TenderRules.Classify(cpv, title, description, framework);

    // ---- Title words ----

    [Fact]
    public void Broadband_InTheTitle_IsTelecom()
    {
        var work = Classify("45231600,45000000,45200000,45232300", "IFK-26-01-RING Utbygging av bredbåndsinfrastruktur i Ringebu kommune");

        Assert.Equal(WorkKind.Telecom, work.Kind);
        Assert.Equal(WorkKindBasis.Title, work.Basis);
        Assert.Equal("bredbåndsinfrastruktur", work.BasisValue);
    }

    [Fact]
    public void Led_InTheTitle_IsLighting_ButNotInsideAnotherWord()
    {
        Assert.Equal(WorkKind.ElectricalLighting, Classify("31500000,45000000", "Ny LED-belysning - Hareid sjukeheim").Kind);
        // "ledning" (a pipe or cable) isn't LED: the CPV code decides.
        Assert.Equal(WorkKind.CivilWorks, Classify("45231300", "Ny vannledning i Storgata").Kind);
    }

    [Fact]
    public void SnowClearing_InTheTitle_IsServices()
    {
        Assert.Equal(WorkKind.Services, Classify("90620000,45000000", "Brøyting og strøing 2026–2030").Kind);
    }

    [Fact]
    public void Demolition_InTheTitle_IsDemolition_UnlessItsAlsoANewBuilding()
    {
        Assert.Equal(WorkKind.Demolition, Classify("45262600,45000000", "Sunndal kommune - Riving av kommunale bygg 2027").Kind);
        Assert.Equal(WorkKind.Demolition, Classify("45110000", "Rivearbeider Verkseier Furulunds vei 44").Kind);
        Assert.Equal(WorkKind.Building, Classify("45210000,45111000", "Totalentreprise for riving og nybygg").Kind);
        Assert.Equal(WorkKind.Building, Classify("45210000", "Turnkey contract for demolition and new construction").Kind);
    }

    [Fact]
    public void TheEnglishWordRiver_IsNotDemolition()
    {
        var work = Classify("45221000", "River bridge replacement");

        Assert.Equal(WorkKind.CivilWorks, work.Kind);
        Assert.Equal(WorkKindBasis.Cpv, work.Basis);
    }

    // ---- CPV codes ----

    [Fact]
    public void TheMainCpvCode_Decides_WithItsLongestPrefix()
    {
        Assert.Equal(WorkKind.Building, Classify("45210000,45212300,45000000", "3-UDE-2026 Oppføring av samisk tun").Kind);
        Assert.Equal(WorkKind.CivilWorks, Classify("45233100,45316000", "Haugsveien ny gang- og sykkelvei").Kind);
        Assert.Equal(WorkKind.Renovation, Classify("45343200", "Totalentreprise for installasjon av automatisk slokkeanlegg").Kind);
        Assert.Equal(WorkKind.ElectricalLighting, Classify("45316110", "Oppgradering i Nordbyveien").Kind);
        Assert.Equal(WorkKind.CivilWorks, Classify("45112000", "Anleggsentreprenørarbeid ved Holmenkollen").Kind);
    }

    [Fact]
    public void AGeneralMainCode_LooksAtTheNextSpecificCode()
    {
        var work = Classify("45000000,45200000,45262700", "Ombygging av Newton-rom");

        Assert.Equal(WorkKind.Renovation, work.Kind);
        Assert.Equal("45262700", work.BasisValue);
    }

    [Fact]
    public void ServicesAsTheMainCode_AreServices_EvenWithAConstructionCodeToo()
    {
        Assert.Equal(WorkKind.Services, Classify("50710000,50711000,45310000", "26250 Electrical contractor services, framework agreement.").Kind);
    }

    [Fact]
    public void OnlyGeneralCodes_OrNone_OrAMainCodeWithoutARule_AreUnclear()
    {
        Assert.Equal(WorkKind.Unclear, Classify("45000000,71000000", "Storavatnet bussanlegg").Kind);
        Assert.Equal(WorkKind.Unclear, Classify(null, "Prosjekt 1276801").Kind);
        Assert.Equal(WorkKind.Unclear, Classify("44211000,45000000", "Prosjekt 4471 Mjelde").Kind);
    }

    [Fact]
    public void ABuildingInTheTitle_WithACivilWorksCode_IsUnclear_NotHidden()
    {
        Assert.Equal(WorkKind.Unclear, Classify("45233200,45000000", "Ny sjukeheim Bråvolltunet").Kind);
        Assert.Equal(WorkKind.Unclear, Classify("45233222", "Revheim skole - uværsskur").Kind);
        // "skolevei" is a road, not a school.
        Assert.Equal(WorkKind.CivilWorks, Classify("45233100", "Ny skolevei i Sola").Kind);
    }

    [Fact]
    public void WhenTheCodesSayNothing_BuildingWordsInTheTitleDecide()
    {
        Assert.Equal(WorkKind.Building, Classify("45000000,71000000", "Nye Orkdal helsetun").Kind);
        Assert.Equal(WorkKind.Building, Classify("71000000,45000000", "Totalentreprise Prosjektering og oppføring av bolig").Kind);
        Assert.Equal(WorkKind.Renovation, Classify("71200000", "ANSK-26-0059 Ombygging Christies gate 12").Kind);
        // A code that decides comes first: pipe rehabilitation is civil works.
        Assert.Equal(WorkKind.CivilWorks, Classify("45230000", "Frognerstranda gravefri rehabilitering").Kind);
    }

    [Fact]
    public void ServiceAgreementsAndCharging_AreDecidedByTheTitle()
    {
        Assert.Equal(WorkKind.Services, Classify("45259000", "Serviceavtale avfall- og tøysug for Helse Bergen").Kind);
        Assert.Equal(WorkKind.ElectricalLighting, Classify("45000000", "Beboerparkering, ladeanlegg for elbil").Kind);
    }

    // ---- Framework agreements ----

    [Fact]
    public void AFrameworkAgreement_IsFlagged_FromTheSourceTheTitleOrTheDescription()
    {
        Assert.True(Classify("45330000", "Rammeavtale for kjøp av rørleggertjenester").IsFrameworkAgreement);
        Assert.True(Classify("45330000", "Rørleggertjenester", framework: true).IsFrameworkAgreement);
        Assert.True(Classify("45330000", "Rørleggertjenester", "Kommunen skal inngå parallelle rammeavtaler med tre leverandører.").IsFrameworkAgreement);
        Assert.False(Classify("45330000", "Rørleggertjenester", framework: false).IsFrameworkAgreement);
    }

    // ---- Saved events ----

    [Fact]
    public void OnlyTendersAndContracts_AreClassified()
    {
        var tender = new TriggerEvent { Type = EventType.OpenTender, Title = "Utbygging av bredbånd", CpvCodes = "45231600" };
        var jobAd = new TriggerEvent { Type = EventType.JobAd, Title = "Tømrer" };

        Assert.Equal(WorkKind.Telecom, TenderRules.Classify(tender)!.Kind);
        Assert.Null(TenderRules.Classify(jobAd));
    }

    [Fact]
    public void MaintenanceAndOperationAgreements_AreServices()
    {
        Assert.Equal(WorkKind.Services, Classify(null, "VVS-pumper: kjøps-, drifts- og vedlikeholdsavtale").Kind);
        Assert.Equal(WorkKind.Services, Classify("45000000", "Driftsavtale for heisanlegg").Kind);
    }

    // ---- E7e ----

    [Fact]
    public void AMainCodeWithoutARule_IsSkipped_ForTheNextCodeWithOne()
    {
        // "PU-belegg": relining water pipes, with a materials main code (44) and pipe codes after it.
        var work = Classify("44000000,44100000,45000000,45200000,65111000,45252126,45230000",
            "RAMMEAVTALE PU – POLYURETAN (Gjennomføring av renovering av vannledninger med innvendig polyuretan)");

        Assert.Equal(WorkKind.CivilWorks, work.Kind);
        Assert.Equal("45252126", work.BasisValue);
    }

    [Fact]
    public void ElevatorInstallation_IsElevatorWork_WhichNoRentalUses()
    {
        var work = Classify("45313000,45313100,45300000", "Utskifting av eksisterende heis i Gjerdrum herredshus");

        Assert.Equal(WorkKind.ElevatorWork, work.Kind);
        Assert.False(ProspectResearch.Core.Fit.WorkTypes.UsesAny(work.Kind, Enum.GetValues<ProspectResearch.Core.Fit.RentalCategory>()));
        // A lifting-equipment main code (42) is skipped: the elevator code after it decides.
        Assert.Equal(WorkKind.ElevatorWork, Classify("42410000,45313000,42000000", "Utskiftning av heis - Martina Hansens Hospital").Kind);
    }

    // ---- Hard rules (Q5): decided here, never by the AI ----

    [Theory]
    [InlineData("Drift og utbedring av riksvei 13 Skare-Voss 2027-2032", "63700000,45223000")]
    [InlineData("Operation and improvement of national road 13 Skare-Voss 2027-2032", null)]
    [InlineData("Driftskontrakt veg 1507 Ålesund 2027-2032", "45233139")]
    public void RoadOperationContracts_AreAHardRule(string title, string? cpv)
    {
        var work = Classify(cpv, title);

        Assert.Equal(WorkKind.RoadOperation, work.Kind);
        Assert.True(work.IsHardRule);
    }

    [Fact]
    public void BroadbandSubsidyCompetitions_AreAHardRule_ButOrdinaryBroadbandWorkIsnt()
    {
        var subsidy = Classify("45231600", "IFK-26-01-GA Utbygging av bredbåndsinfrastruktur i Gausdal kommune",
            "Fylkeskommunen gir støtte til utbyggere i områder uten godt nok bredbånd.");
        var work = Classify("45231600", "Utbygging av bredbånd i Gausdal", "Graving og legging av rør.");

        Assert.Equal(WorkKind.SubsidyCompetition, subsidy.Kind);
        Assert.True(subsidy.IsHardRule);
        Assert.Equal(WorkKind.Telecom, work.Kind);
        Assert.False(work.IsHardRule); // the AI may still judge it
    }

    [Fact]
    public void RoadMarking_AndServiceWords_AreServices_UnlessTheTitleSaysWorks()
    {
        Assert.Equal(WorkKind.Services, Classify("45233221", "Tverrgående vegoppmerking Innlandet 2027-2029").Kind);
        Assert.Equal(WorkKind.Services, Classify("45330000", "Rammeavtale håndverkertjenester: Kjøleservice").Kind);
        Assert.Equal(WorkKind.Services, Classify(null, "Inspections, service, maintenance and repairs of fire alarms").Kind);
        // "installering" says there's installation work too: not a hard rule.
        var mixed = Classify("71300000,50700000", "Parallelle rammeavtaler for modernisering, installering, service og vedlikehold");
        Assert.False(mixed.IsHardRule);
    }

    [Fact]
    public void Supplies_Software_OrConsultancy_AsTheMainCode_AreAHardRule()
    {
        Assert.Equal(WorkKind.SupplyOrConsultancy, Classify("71351000,45120000", "Setningsmålinger og terrengscanninger").Kind);
        Assert.Equal(WorkKind.SupplyOrConsultancy, Classify("32410000,45314000", "Skjermløsning for driftssentralen").Kind);
        // Only the MAIN code counts: design-and-build with 71 after a general code isn't consultancy.
        Assert.Equal(WorkKind.Unclear, Classify("45000000,71000000", "Storavatnet bussanlegg").Kind);
        // A works word in the title leaves it to the other rules.
        Assert.False(Classify("48900000,32500000", "Kontrakt Entreprise 5401 Sikkerhetssystemer").IsHardRule);
    }

    [Fact]
    public void EquipmentHire_IsForTheHiredCategoryOnly()
    {
        var huts = Classify("44200000,45223000", "Leie av brakkemoduler - Tordenskjolds gate skole");
        var scaffolding = Classify("44212000,45262120", "STILLAS", "Konkurranse om leie av stillas i forbindelse med revisjonsstans.");

        Assert.Equal((WorkKind.EquipmentHire, ProspectResearch.Core.Fit.RentalCategory.SiteHuts), (huts.Kind, huts.HiredCategory!.Value));
        Assert.True(huts.IsEquipmentHire);
        Assert.Equal(ProspectResearch.Core.Fit.RentalCategory.Scaffolding, scaffolding.HiredCategory);
        Assert.Equal(WorkKindBasis.Description, scaffolding.Basis);
    }

    [Fact]
    public void ABuildingTender_ThatMentionsHiringScaffolding_IsntEquipmentHire()
    {
        var work = Classify("45210000", "Rehabilitering av fasade, Storgata 1", "Entreprenøren står for leie av stillas og lift.");

        Assert.Equal(WorkKind.Building, work.Kind);
    }

    // ---- The AI's saved check ----

    [Fact]
    public void TheAiVerdicts_AreAttached_OnlyForACheckOfThisVeryText()
    {
        var e = new TriggerEvent
        {
            Source = "Doffin", SourceId = "1", Type = EventType.OpenTender, Title = "Ny barnehage", CpvCodes = "45214100",
        };
        var check = new TenderCheck
        {
            Source = "Doffin", SourceId = "1", TextHash = TenderCheck.HashOf(e), Quote = "Ny barnehage",
            Verdicts = "lifts:yes,scaffolding:no",
        };

        var work = TenderRules.Classify(e, check)!;
        var stale = TenderRules.Classify(e, new TenderCheck { TextHash = "old", Verdicts = "lifts:no" })!;

        Assert.Equal(WorkKind.Building, work.Kind); // the rules' kind stays (they could tell)
        Assert.Equal(Verdict.Yes, work.Ai!.For(ProspectResearch.Core.Fit.RentalCategory.Lifts));
        Assert.Equal(Verdict.No, work.Ai.For(ProspectResearch.Core.Fit.RentalCategory.Scaffolding));
        Assert.Equal(Verdict.Unsure, work.Ai.For(ProspectResearch.Core.Fit.RentalCategory.Toilets)); // not given
        Assert.Null(stale.Ai);
    }
}
