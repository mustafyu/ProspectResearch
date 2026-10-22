using ProspectResearch.Core.Search;

namespace ProspectResearch.Core.History;

/// <summary>
/// One search a user ran, saved in the database ("SavedSearches" table): what they searched for,
/// how it went, and a snapshot of the result exactly as they saw it. Reopening a search reads the
/// snapshot, so it's free: no new lookups and no new AI costs.
/// SearchHistory saves and loads these; the rest of the app doesn't touch the table directly.
/// </summary>
public class SavedSearch
{
    // The same ID the website uses in the address (/app/searches/{id}).
    public Guid Id { get; set; }

    // Who started it (AspNetUsers.Id). Only they can see it. Deleting the user deletes their searches.
    public string OwnerUserId { get; set; } = "";

    // Always UTC (world time), like every time we store. The website shows it in the user's own time.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // When it completed or failed. Null while it's still waiting or running.
    public DateTime? FinishedAt { get; set; }

    public SearchStatus Status { get; set; } = SearchStatus.Queued;

    // ---- What was searched for: a copy of the search's SearchOptions ----

    public string MunicipalityNumber { get; set; } = "";
    public List<string> IndustryCodes { get; set; } = new(); // saved as a small JSON list, e.g. ["41","42"]
    public int MinEmployees { get; set; }
    public int? MaxEmployees { get; set; }                  // null = no upper limit
    public int MaxResults { get; set; }
    public string ProductDescription { get; set; } = "";     // empty = searched without AI
    public string Language { get; set; } = "";

    // ---- The outcome ----

    // How many companies the result has, for the "My searches" list (without reading the whole snapshot).
    public int ProspectCount { get; set; }

    // What the AI ranking cost, as estimated after the call. Null if the AI didn't run. For usage limits (W6).
    public decimal? AiCostUsd { get; set; }

    // A message for the user when Status is Failed.
    public string? Error { get; set; }

    // The result as JSON text (see SearchSnapshot). Null until the search has completed.
    public string? ResultJson { get; set; }

    /// <summary>Copies the search options into a new saved search (status Queued).</summary>
    public static SavedSearch Create(Guid id, string ownerUserId, SearchOptions options)
    {
        return new SavedSearch
        {
            Id = id,
            OwnerUserId = ownerUserId,
            MunicipalityNumber = options.MunicipalityNumber,
            IndustryCodes = options.IndustryCodes.ToList(), // ToList makes a copy, not a shared list
            MinEmployees = options.MinEmployees,
            MaxEmployees = options.MaxEmployees,
            MaxResults = options.MaxResults,
            ProductDescription = options.ProductDescription,
            Language = options.Language,
        };
    }

    /// <summary>The saved result, or null if the search hasn't completed.</summary>
    public SearchResult? ReadResult()
    {
        return ResultJson == null ? null : SearchSnapshot.FromJson(ResultJson);
    }
}
