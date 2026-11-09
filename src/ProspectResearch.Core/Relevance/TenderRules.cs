using System.Text.RegularExpressions;
using ProspectResearch.Core.Events;

namespace ProspectResearch.Core.Relevance;

/// <summary>
/// The rules that say what kind of work a tender or a contract is (E7b, "rules first"): plain code, no AI.
/// In order, the first that decides wins:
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
    /// The kind of work of a saved event, using the AI's check (E7c) when the rules can't tell: only a check of
    /// this very text (same TenderCheck.HashOf) that found a kind counts. Null for job ads etc., like Classify.
    /// </summary>
    public static TenderClass? Classify(TriggerEvent e, TenderCheck? check)
    {
        var rules = Classify(e);
        if (rules is { Kind: WorkKind.Unclear } && check is { Kind: { } kind } && check.TextHash == TenderCheck.HashOf(e))
        {
            return new TenderClass(kind, WorkKindBasis.Ai, check.Quote, rules.IsFrameworkAgreement);
        }
        return rules;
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

        // 1. A clear word in the title.
        foreach (var (pattern, kind) in TitleWords)
        {
            var match = pattern.Match(title);
            if (match.Success)
            {
                return new TenderClass(kind, WorkKindBasis.Title, match.Value, framework);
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
            return new TenderClass(fromCpv.Value.Kind, WorkKindBasis.Cpv, fromCpv.Value.Code, framework);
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

    [GeneratedRegex(@"\b(rammeavtale\w*|framework agreement\w*)", RegexOptions.IgnoreCase)]
    private static partial Regex Framework();
}
