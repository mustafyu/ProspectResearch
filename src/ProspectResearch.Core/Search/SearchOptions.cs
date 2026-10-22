using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Search;

/// <summary>
/// What to search for. The app (console now, web later) fills one of these in
/// and hands it to ProspectSearchService. Every option except the municipality has a sensible default.
/// </summary>
public class SearchOptions
{
    // 4-digit municipality number, e.g. "0301" for Oslo. Required: there's no default.
    public string MunicipalityNumber { get; set; } = "";

    // Industry code prefixes to include. The default is all of construction:
    // 41 = buildings, 42 = civil engineering, 43 = specialised trades.
    public List<string> IndustryCodes { get; set; } = new() { "41", "42", "43" };

    // Skip companies with fewer employees than this.
    public int MinEmployees { get; set; } = 10;

    // What the user sells, in their own words, e.g. "project-management software for contractors".
    // Used by the AI ranking step. If it's empty, that step is skipped (and costs nothing).
    public string ProductDescription { get; set; } = "";

    // How many companies end up on the list: the best ones among all matches (see ProspectSelector).
    // Each one needs slow lookups (contact person, website, email), so the service limits this
    // (see ProspectSearchService.MaxResultsLimit).
    public int MaxResults { get; set; } = 20;

    // The language the AI writes its reasons in: "no" (Norwegian) or "en" (English).
    // The website sends the page's language; the console app uses the default.
    public string Language { get; set; } = Languages.English;
}
