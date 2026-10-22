using ProspectResearch.Core.Models;
using ProspectResearch.Core.Signals;

namespace ProspectResearch.Core.Search;

/// <summary>
/// Picks which companies make it onto the list, before the slow lookups. A municipality can have
/// hundreds of matching companies (Oslo: 630 with 10+ employees), but looking up a company's contact
/// person, website and email takes seconds. So ProspectSearchService narrows them down in steps:
///   1. all candidates from Brønnøysund (up to MaxCandidates, largest first),
///   2. only companies whose MAIN industry is one we search for,
///   3. the best ShortlistFactor × N by the free facts (size, industry, age) → look up their accounts (fast),
///   4. the best N including the accounts → look up their contact info (slow).
/// Pure functions: no lookups and no database, so they're easy to test.
/// </summary>
public static class ProspectSelector
{
    /// <summary>The most candidates asked from Brønnøysund for one search (its biggest page size is 10,000).</summary>
    public const int MaxCandidates = 1000;

    /// <summary>How many times N get their accounts looked up before the final N are chosen.</summary>
    public const int ShortlistFactor = 3;

    /// <summary>
    /// Keeps only companies whose main industry code starts with one of the codes, e.g. "41".
    /// Brønnøysund's search also matches a company's secondary codes, which brings in companies
    /// that aren't really construction companies (e.g. a cable factory that also does installation).
    /// </summary>
    public static List<Company> OnlyMainIndustry(List<Company> companies, List<string> industryCodes)
    {
        return companies
            .Where(c => industryCodes.Any(code => c.IndustryCode.StartsWith(code)))
            .ToList();
    }

    /// <summary>
    /// The best "count" companies by the signals we know before looking up contact info
    /// (see SignalDetector.DetectWithoutContactInfo). Ties go to the larger company, then by name,
    /// so the same input always gives the same list.
    /// </summary>
    public static List<Company> PickBest(List<Company> companies, int count)
    {
        return companies
            .OrderByDescending(c => SignalDetector.DetectWithoutContactInfo(c).Sum(s => s.Points))
            .ThenByDescending(c => c.EmployeeCount)
            .ThenBy(c => c.Name)
            .Take(count)
            .ToList();
    }
}
