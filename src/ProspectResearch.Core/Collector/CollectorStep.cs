namespace ProspectResearch.Core.Collector;

/// <summary>
/// The steps of one collection run, as short codes. CollectorRunStore saves when each step last ran under
/// these codes, and the website translates them ("ted" → "TED", "organisations" → "Firmaopplysninger").
/// The order here is the order CollectorWorker (API) and CollectCommand (console) run them in:
///   1. the tender sources (Doffin first: it has most of the tenders and takes minutes, TED takes longer),
///   2. Kartverket's municipality points and the Brønnøysund facts about the winners and buyers, so
///      distances, risk flags and the big contractor check work as early as possible, then the AI check of
///      the tenders the rules can't sort (E7c; only when ANTHROPIC_API_KEY is set),
///   3. the slower openers (NAV's job ads, new companies), then the Brønnøysund facts for their new names,
///   4. new daglig leder (needs the facts).
/// </summary>
public static class CollectorStep
{
    public const string Doffin = "doffin";
    public const string Ted = "ted";
    public const string MunicipalityPoints = "municipalityPoints";
    public const string Organisations = "organisations";
    public const string TenderChecks = "tenderChecks";
    public const string Nav = "nav";
    public const string NewCompanies = "newCompanies";
    public const string Leaders = "leaders";

    /// <summary>The step code of an event source.</summary>
    public static string Of(IEventCollector collector) => collector switch
    {
        DoffinCollector => Doffin,
        TedCollector => Ted,
        NavCollector => Nav,
        NewCompanyCollector => NewCompanies,
        // A new source without its own code yet: its name still identifies it.
        _ => collector.Source,
    };
}
