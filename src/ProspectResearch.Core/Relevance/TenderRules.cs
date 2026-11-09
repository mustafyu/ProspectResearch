using System.Text.RegularExpressions;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;

namespace ProspectResearch.Core.Relevance;

/// <summary>
/// The rules that say what kind of work a tender or a contract is (E7b, "rules first"): plain code, no AI.
/// In order, the first that decides wins:
/// 0. the hard rules (Q5, the quality review; docs/RELEVANCE_GUIDE.md): obvious junk and the guide's fixed
///    cases, decided here and never sent to the AI: tenders to hire equipment ("leie av stillas": only for
///    that category, tagged "Leie av utstyr"), road operation contracts, broadband/mobile subsidy
///    competitions, road marking, a service word in the title ("kjøleservice", "inspections"; not when the
///    title also says installation or rebuilding), and supplies/software/consultancy as the MAIN CPV code;
/// 1. a clear word in the title for work that isn't a building site for most rental firms: broadband/fiber
///    (Telecom), LED/lighting (ElectricalLighting), cleaning/snow clearing/operation and maintenance (Services),
///    and demolition ("riving", unless the title also says it's a new building);
/// 2. the main CPV code (Doffin lists it first; TED sends it separately), by its prefix (see CpvPrefixes);
/// 3. if the main code is a general one (45000000, 45200000, ...) or one no rule covers (44000000 materials,
///    71000000 design, ...), the first code after it that a rule covers (E7e: "PU-belegg" relining of water
///    pipes has a materials main code, then pipe codes);
///    but if that says civil works while the title names a building ("Ny sjukeheim", "sykkelvei ved X skole"),
///    the two disagree: Unclear;
/// 4. if the codes say nothing: building words in the title ("barnehage" → building, "ombygging" → renovation);
/// 5. otherwise Unclear: shown, and the AI check (E7c) can decide.
/// It also says whether it's a framework agreement: the source says so (TED), or the title or description does.
/// FIRST GUESSES (2026-11-06), checked on real titles: tune them with real lists, not opinions.
/// The fit filter and LeadEvent call it each time an event is read; nothing is saved.
/// </summary>
public static partial class TenderRules
{
    // Main CPV code prefixes → kind of work. The longest matching prefix wins, so "45316" (lighting) beats
    // "4531" (electrical), which beats "453" (installations). Codes from the EU's CPV 2008 list.
    private static readonly (string Prefix, WorkKind Kind)[] CpvPrefixes =
    [
        // 451: site preparation. 4511: demolition and earthmoving (45111: demolition, site preparation and
        // clearance; 45112: excavating and earthmoving; 45113: siteworks).
        ("4511", WorkKind.Demolition),
        ("45112", WorkKind.CivilWorks),
        ("45113", WorkKind.CivilWorks),
        ("451", WorkKind.CivilWorks),
        // 452: complete or part construction and civil engineering.
        ("4521", WorkKind.Building),        // buildings
        ("45223", WorkKind.Building),       // structures (incl. prefabricated buildings)
        ("4522", WorkKind.CivilWorks),      // bridges, tunnels, shafts
        ("452316", WorkKind.Telecom),       // communication lines
        ("452323", WorkKind.Telecom),       // telephone and communication lines, aerials, base stations
        ("4523", WorkKind.CivilWorks),      // pipelines, power lines, roads, rail, airfields
        ("4524", WorkKind.CivilWorks),      // water projects
        ("4525", WorkKind.CivilWorks),      // plants, mining, manufacturing
        ("452627", WorkKind.Renovation),    // building alteration
        ("4526", WorkKind.Building),        // roofs and special trades (scaffolding, concrete, masonry)
        // 453: building installation.
        ("45313", WorkKind.ElevatorWork),       // lift and escalator installation (E7e)
        ("45316", WorkKind.ElectricalLighting), // lighting and signalling (street lights)
        ("4531", WorkKind.ElectricalLighting),  // electrical installation
        ("45343", WorkKind.Renovation),         // fire-prevention installation (inside buildings)
        ("4534", WorkKind.CivilWorks),          // fencing, railings, safety equipment
        ("453", WorkKind.Renovation),           // insulation, plumbing, ventilation, lifts
        // 454: building completion (plastering, joinery, floors, painting, refurbishment).
        ("454", WorkKind.Renovation),
        // 455: hire of construction machinery with an operator.
        ("455", WorkKind.Services),
        // Not construction work as the main code (the notice only also has a 45 code).
        ("31", WorkKind.ElectricalLighting), // electrical machinery and lighting equipment
        ("32", WorkKind.Telecom),            // radio and telecom equipment
        ("64", WorkKind.Telecom),            // telecom services
        ("50", WorkKind.Services),           // repair and maintenance services
        ("77", WorkKind.Services),           // horticultural and park maintenance services
        ("79", WorkKind.Services),           // business services
        ("90", WorkKind.Services),           // cleaning, refuse, snow clearing
    ];

    // General codes that say nothing about the kind of work: look further down the list.
    private static readonly HashSet<string> GeneralCodes =
        ["45000000", "45100000", "45200000", "45300000", "45400000", "45500000"];

    /// <summary>
    /// The kind of work of one saved event, or null for events that aren't a tender or a contract (job ads,
    /// new companies, new leaders: the fit filter checks the company's industry for those).
    /// </summary>
    public static TenderClass? Classify(TriggerEvent e)
    {
        return e.Type is EventType.OpenTender or EventType.ContractWon
            ? Classify(e.CpvCodes, e.Title, e.Description, e.IsFrameworkAgreement)
            : null;
    }

    /// <summary>
    /// The kind of work of a saved event, with the AI's check (E7c, Q5) of this very text (same
    /// TenderCheck.HashOf): its kind when the rules can't tell, and its verdict per rental type (TenderClass.Ai,
    /// which Fit/TenderFit uses unless a hard rule decides). Null for job ads etc., like Classify.
    /// </summary>
    public static TenderClass? Classify(TriggerEvent e, TenderCheck? check)
    {
        var rules = Classify(e);
        if (rules == null || check == null || check.TextHash != TenderCheck.HashOf(e))
        {
            return rules;
        }
        var work = rules.Kind == WorkKind.Unclear && check.Kind is { } kind
            ? new TenderClass(kind, WorkKindBasis.Ai, check.Quote, rules.IsFrameworkAgreement)
            : rules;
        return work with { Ai = check.ToVerdicts() };
    }

    /// <summary>
    /// The kind of work from a notice's CPV codes ("45231600,45000000", main code first; null if unknown),
    /// title, description and the source's framework flag (null if the source doesn't say).
    /// </summary>
    public static TenderClass Classify(string? cpvCodes, string title, string? description, bool? isFrameworkAgreement)
    {
        var framework = isFrameworkAgreement == true
            || Framework().IsMatch(title)
            || (description != null && Framework().IsMatch(description));

        // 0. The hard rules (Q5).
        if (HardRule(cpvCodes, title, description, framework) is { } hard)
        {
            return hard with { IsHardRule = true };
        }

        // 1. A clear word in the title. A service word ("renhold", "brøyting") is a hard rule too.
        foreach (var (pattern, kind) in TitleWords)
        {
            var match = pattern.Match(title);
            if (match.Success)
            {
                return new TenderClass(kind, WorkKindBasis.Title, match.Value, framework) { IsHardRule = kind == WorkKind.Services };
            }
        }
        if (Demolition().Match(title) is { Success: true } demolition && !NewBuilding().IsMatch(title))
        {
            return new TenderClass(WorkKind.Demolition, WorkKindBasis.Title, demolition.Value, framework);
        }

        // 2.–3. The main CPV code, or the first specific one after a general main code.
        var fromCpv = FromCpv(cpvCodes);
        if (fromCpv != null)
        {
            // The title names a building but the code says civil works ("Ny sjukeheim" with a road-surface code,
            // or "gang- og sykkelvei ved X skole"): the two disagree, so don't hide it; the AI check can decide.
            if (fromCpv.Value.Kind == WorkKind.CivilWorks && BuildingNoun().IsMatch(title))
            {
                return new TenderClass(WorkKind.Unclear, WorkKindBasis.None, null, framework);
            }
            // Lift installation (E7e) is decided for good; the other codes can be overruled by the AI's verdict.
            return new TenderClass(fromCpv.Value.Kind, WorkKindBasis.Cpv, fromCpv.Value.Code, framework)
            {
                IsHardRule = fromCpv.Value.Kind == WorkKind.ElevatorWork,
            };
        }

        // 4. The codes say nothing: words in the title about building work.
        foreach (var (pattern, kind) in BuildingWords)
        {
            var match = pattern.Match(title);
            if (match.Success)
            {
                return new TenderClass(kind, WorkKindBasis.Title, match.Value, framework);
            }
        }

        // 5. Nothing decided it.
        return new TenderClass(WorkKind.Unclear, WorkKindBasis.None, null, framework);
    }

    // Step 0: the hard rules (Q5), or null if none decides. Each was checked on the labelled test set: it hides
    // no row labelled good there (docs/test-runs/).
    private static TenderClass? HardRule(string? cpvCodes, string title, string? description, bool framework)
    {
        if (EquipmentHire(title, description) is { } hire)
        {
            return new TenderClass(WorkKind.EquipmentHire, hire.Basis, hire.Words, framework) { HiredCategory = hire.Category };
        }
        if (RoadOperation().Match(title) is { Success: true } road)
        {
            return new TenderClass(WorkKind.RoadOperation, WorkKindBasis.Title, road.Value, framework);
        }
        // A broadband or mobile rollout that only hands out subsidies: the title says broadband, the title or
        // the description says subsidy.
        if (Telecom().IsMatch(title) && Subsidy().Match($"{title} {description}") is { Success: true } subsidy)
        {
            return new TenderClass(WorkKind.SubsidyCompetition, WorkKindBasis.Title, subsidy.Value, framework);
        }
        if (RoadMarking().Match(title) is { Success: true } marking)
        {
            return new TenderClass(WorkKind.Services, WorkKindBasis.Title, marking.Value, framework);
        }
        if (ServiceWord().Match(title) is { Success: true } service && !WorksWord().IsMatch(title))
        {
            return new TenderClass(WorkKind.Services, WorkKindBasis.Title, service.Value, framework);
        }
        // The MAIN code (the first) says supplies, software or consultancy; a works word in the title
        // ("Entreprise 5401 Sikkerhetssystemer", "installering") leaves it to the other rules.
        var main = (cpvCodes ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
        if (main != null && SupplyMainCodes.Any(main.StartsWith) && !WorksWord().IsMatch(title))
        {
            return new TenderClass(WorkKind.SupplyOrConsultancy, WorkKindBasis.Cpv, main, framework);
        }
        return null;
    }

    // A tender to hire equipment, and which category: "Leie av brakkemoduler" (the title), or a title that only
    // names the equipment ("STILLAS") with "leie av stillas" in the description. Not a building tender whose
    // description mentions hiring scaffolding: then the title doesn't name the equipment.
    private static (RentalCategory Category, string Words, WorkKindBasis Basis)? EquipmentHire(string title, string? description)
    {
        var match = Hire().Match(title);
        var basis = WorkKindBasis.Title;
        if (!match.Success && description != null && EquipmentWord().IsMatch(title) && !WorksWord().IsMatch(title))
        {
            match = Hire().Match(description);
            basis = WorkKindBasis.Description;
        }
        if (!match.Success)
        {
            return null;
        }
        var equipment = match.Groups["equipment"].Value.ToLowerInvariant();
        RentalCategory category =
            equipment.StartsWith("stillas") || equipment.StartsWith("scaffold") ? RentalCategory.Scaffolding
            : equipment.StartsWith("toalett") || equipment.StartsWith("toilet") ? RentalCategory.Toilets
            : equipment.StartsWith("lift") || equipment.StartsWith("personløfter") ? RentalCategory.Lifts
            : equipment.StartsWith("avfukt") || equipment.StartsWith("dehumidif") || equipment.StartsWith("byggtørk") ? RentalCategory.Dehumidifiers
            : equipment.StartsWith("lystårn") || equipment.StartsWith("lysmast") || equipment.StartsWith("lighting") ? RentalCategory.LightingTowers
            : RentalCategory.SiteHuts; // brakker, moduler, rigg, containere, paviljonger
        return (category, match.Value, basis);
    }

    // Main CPV codes for supplies, software and consultancy (Q5): 24 chemicals (fire mist systems bought as
    // goods), 30 computer equipment, 32 radio/telecom equipment, 48 software, 71 architecture, engineering and
    // surveying. Not 31 (electrical equipment, often installed), 39 (furniture, also artificial turf pitches),
    // 42 (machinery, also ventilation contracts) or 44 (building materials, also relining and painting).
    private static readonly string[] SupplyMainCodes = ["24", "30", "32", "48", "71"];

    // The kind from the first code a rule covers, skipping general codes and codes no rule covers (the main
    // code comes first); null if the codes say nothing (none, or only general and uncovered codes).
    private static (WorkKind Kind, string Code)? FromCpv(string? cpvCodes)
    {
        var codes = (cpvCodes ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var code in codes)
        {
            if (GeneralCodes.Contains(code))
            {
                continue;
            }
            // The first code a rule covers decides; codes no rule covers are skipped.
            if (KindOfCode(code) is { } kind)
            {
                return (kind, code);
            }
        }
        return null;
    }

    // The kind for one CPV code by its longest matching prefix, or null if no rule covers it.
    private static WorkKind? KindOfCode(string code)
    {
        WorkKind? best = null;
        var bestLength = 0;
        foreach (var (prefix, kind) in CpvPrefixes)
        {
            if (code.StartsWith(prefix) && prefix.Length > bestLength)
            {
                best = kind;
                bestLength = prefix.Length;
            }
        }
        return best;
    }

    // Title words, Norwegian and English (TED's titles are English). "\b" = the start or end of a word, so
    // "fiber" matches "fiberutbygging" but "LED" doesn't match "ledning" (LED is also case-sensitive).
    private static readonly (Regex Pattern, WorkKind Kind)[] TitleWords =
    [
        (Telecom(), WorkKind.Telecom),
        (Lighting(), WorkKind.ElectricalLighting),
        (Services(), WorkKind.Services),
    ];

    [GeneratedRegex(@"\b(bredbånd\w*|fiber\w*|fibre\w*|mobilnett\w*|mobilmast\w*|broadband)", RegexOptions.IgnoreCase)]
    private static partial Regex Telecom();

    [GeneratedRegex(@"\bLED\b|(?i:\w*belysning\b|\bgatelys\w*|\bveilys\w*|\blysanlegg\w*|\bladestasjon\w*|\bladepunkt\w*|\bladeanlegg\w*|\blighting\b|\bstreet ?lights?\b)")]
    private static partial Regex Lighting();

    [GeneratedRegex(@"\b(\w*brøyting\w*|vinterdrift|vintervedlikehold|renhold\w*|snørydding|drift og vedlikehold|vaktmester\w*|serviceavtale\w*|\w*vedlikeholdsavtale\w*|\w*driftsavtale\w*|snow clearing|cleaning|operation and maintenance)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Services();

    // Building words, used when the CPV codes say nothing (step 4). A building noun also marks a disagreement
    // with a civil-works code (step 2–3). Nouns as the end of a word: "ungdomsskole", "barnehage", but not
    // "skolevei" (a road).
    private static readonly (Regex Pattern, WorkKind Kind)[] BuildingWords =
    [
        (BuildingNoun(), WorkKind.Building),
        (NewBuilding(), WorkKind.Building),
        (Alteration(), WorkKind.Renovation),
    ];

    [GeneratedRegex(@"\b\w*(skole|skule|barnehage|sjukeheim|sykehjem|helsetun|omsorgsboliger|omsorgsbolig|boliger|bustader|kulturhus|hall|brannstasjon|rådhus|sykehus|sjukehus|kirke|kyrkje)\b", RegexOptions.IgnoreCase)]
    private static partial Regex BuildingNoun();

    [GeneratedRegex(@"\b(ombygging\w*|rehabilitering\w*|renovering\w*|renovation|refurbishment)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Alteration();

    // "rivearbeid", but not "rive\w*": that would match the English "river".
    [GeneratedRegex(@"\b(riving\w*|rivning\w*|rivearbeid\w*|rive|demolition)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Demolition();

    // A title about a new building as well ("Totalentreprise for riving og nybygg") isn't demolition work only.
    [GeneratedRegex(@"\b(nybygg\w*|oppføring|new build\w*|new construction)\b", RegexOptions.IgnoreCase)]
    private static partial Regex NewBuilding();

    // The equipment rental firms hire out, as a word.
    private const string Equipment = @"(?<equipment>stillas\w*|scaffold\w*|brakke\w*|modul\w*|rigg\w*|container\w*|paviljong\w*|barrack\w*|toalett\w*|toilets?|lift\w*|personløfter\w*|avfukt\w*|dehumidif\w*|byggtørk\w*|lystårn\w*|lysmast\w*|lighting towers?)";

    // "leie av brakkemoduler", "leige av stillas", "hire of site huts": up to three words between.
    [GeneratedRegex(@"\b(leie|leige|utleie|hire|rental|renting)( av| of)? (\w+ ){0,3}?" + Equipment, RegexOptions.IgnoreCase)]
    private static partial Regex Hire();

    [GeneratedRegex(@"\b" + Equipment, RegexOptions.IgnoreCase)]
    private static partial Regex EquipmentWord();

    // Road operation contracts: "Driftskontrakt for veg", "Drift og utbedring av riksvei 13", "Operation and
    // improvement of national road 13".
    [GeneratedRegex(@"\b(driftskontrakt\w*|drift og (vedlikehold|vedlikehald|utbedring) av (\w+ ){0,2}(riksve\w*|fylkesve\w*|ve[gi]\w*)|operation and (maintenance|improvement) of (\w+ ){0,2}roads?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RoadOperation();

    [GeneratedRegex(@"\b(tilskudd\w*|tilskot\w*|støtteberettig\w*|statsstøtte|offentlig støtte|støtte til utbygg\w*|subsid\w*|state aid)", RegexOptions.IgnoreCase)]
    private static partial Regex Subsidy();

    [GeneratedRegex(@"\b\w*(vegoppmerking|veioppmerking|vegmerking|road markings?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RoadMarking();

    // "Kjøleservice", "service og vedlikehold", "Inspections, service, ...", "kontroll og vedlikehold".
    [GeneratedRegex(@"\b\w*service\b|\binspeksjon\w*|\binspections?\b|\bkontroll(,| og) (service|vedlikehold)", RegexOptions.IgnoreCase)]
    private static partial Regex ServiceWord();

    // Words that say there's building or installation work after all.
    [GeneratedRegex(@"\b(\w*entreprise\w*|install\w*|montering\w*|ombygging\w*|modernisering\w*|utskifting\w*|nybygg\w*|rehabilitering\w*|oppgradering\w*)\b", RegexOptions.IgnoreCase)]
    private static partial Regex WorksWord();

    [GeneratedRegex(@"\b(rammeavtale\w*|framework agreement\w*)", RegexOptions.IgnoreCase)]
    private static partial Regex Framework();
}
