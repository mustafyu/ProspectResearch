using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Search;

namespace ProspectResearch.Core.History;

/// <summary>
/// Saves users' searches in the database and reads them back: a new search, its result or error,
/// one search (only for its owner), and the "My searches" list.
/// Like CompanyRepository, every method opens its own short-lived database connection, so one
/// SearchHistory can be shared by the whole app (the API's endpoints and its background worker).
/// </summary>
public class SearchHistory
{
    /// <summary>The most searches the "My searches" list shows. Paging can come later.</summary>
    public const int ListLimit = 100;

    // Shown for searches that were cut off by a restart.
    private const string InterruptedMessage = "This search was stopped because the server restarted. Please start it again.";

    private readonly DbContextOptions<ProspectDbContext> _options;

    // "string? databasePath = null" is optional: leave it out to use the default location.
    public SearchHistory(string? databasePath = null)
    {
        _options = ProspectDbContext.CreateOptions(databasePath);
    }

    private ProspectDbContext CreateDb()
    {
        return new ProspectDbContext(_options);
    }

    /// <summary>Saves a new search, with status Queued. The owner must be an existing user.</summary>
    public async Task AddAsync(Guid id, string ownerUserId, SearchOptions options)
    {
        using var db = CreateDb();
        db.SavedSearches.Add(SavedSearch.Create(id, ownerUserId, options));
        await db.SaveChangesAsync();
    }

    /// <summary>Marks a search as running (the background worker has started it).</summary>
    public async Task MarkRunningAsync(Guid id)
    {
        await UpdateAsync(id, search => search.Status = SearchStatus.Running);
    }

    /// <summary>Saves the result of a completed search: the snapshot, the company count and the AI cost.</summary>
    public async Task SaveResultAsync(Guid id, SearchResult result)
    {
        await UpdateAsync(id, search =>
        {
            search.Status = SearchStatus.Completed;
            search.FinishedAt = DateTime.UtcNow;
            search.ResultJson = SearchSnapshot.ToJson(result);
            search.ProspectCount = result.Prospects.Count;
            search.AiCostUsd = result.AiRanking?.EstimatedCostUsd; // "?." gives null if the AI didn't run
        });
    }

    /// <summary>Saves why a search failed. The message is shown to the user.</summary>
    public async Task SaveFailureAsync(Guid id, string error)
    {
        await UpdateAsync(id, search =>
        {
            search.Status = SearchStatus.Failed;
            search.FinishedAt = DateTime.UtcNow;
            search.Error = error;
        });
    }

    /// <summary>
    /// The search with this ID, but only if it belongs to this user; otherwise null.
    /// Someone else's search is treated exactly like one that doesn't exist.
    /// </summary>
    public async Task<SavedSearch?> GetOwnedAsync(Guid id, string? userId)
    {
        if (userId == null)
        {
            return null;
        }

        using var db = CreateDb();
        // AsNoTracking: we only read it, so EF doesn't need to keep watching it for changes.
        return await db.SavedSearches
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && s.OwnerUserId == userId);
    }

    /// <summary>The user's searches, newest first (at most ListLimit), without their result snapshots.</summary>
    public async Task<List<SearchSummary>> ListOwnedAsync(string userId)
    {
        using var db = CreateDb();
        return await db.SavedSearches
            .Where(s => s.OwnerUserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .Take(ListLimit)
            // Select reads only these columns from the database, not the large ResultJson.
            .Select(s => new SearchSummary(s.Id, s.CreatedAt, s.Status, s.MunicipalityNumber, s.ProductDescription, s.ProspectCount))
            .ToListAsync();
    }

    /// <summary>
    /// How many searches with AI this user started since a moment (UTC), for the monthly AI limit.
    /// Counted: AI searches that are waiting, running, or completed with the AI step done.
    /// Not counted: searches without a product description (they skip the AI and are free), failed
    /// searches, and completed ones where the AI didn't run (e.g. it failed and the signal ranking was used).
    /// </summary>
    public async Task<int> CountAiSearchesSinceAsync(string userId, DateTime sinceUtc)
    {
        using var db = CreateDb();
        return await db.SavedSearches.CountAsync(s =>
            s.OwnerUserId == userId
            && s.CreatedAt >= sinceUtc
            && s.ProductDescription != ""
            && (s.Status == SearchStatus.Queued
                || s.Status == SearchStatus.Running
                || (s.Status == SearchStatus.Completed && s.AiCostUsd != null)));
    }

    /// <summary>
    /// Marks every search that was still waiting or running as failed. Call it when the app starts:
    /// searches only run while the app runs, so any unfinished ones were cut off by a restart.
    /// Returns how many searches it marked.
    /// </summary>
    public async Task<int> MarkInterruptedAsync()
    {
        using var db = CreateDb();
        var unfinished = await db.SavedSearches
            .Where(s => s.Status == SearchStatus.Queued || s.Status == SearchStatus.Running)
            .ToListAsync();

        foreach (var search in unfinished)
        {
            search.Status = SearchStatus.Failed;
            search.FinishedAt = DateTime.UtcNow;
            search.Error = InterruptedMessage;
        }

        await db.SaveChangesAsync();
        return unfinished.Count;
    }

    // Loads one search, lets "change" change it, and saves it.
    // "Action<SavedSearch>" is a method passed as a value: here, the change to make.
    private async Task UpdateAsync(Guid id, Action<SavedSearch> change)
    {
        using var db = CreateDb();

        // A search that isn't saved is a bug in the caller (AddAsync wasn't called first), so say so loudly.
        var search = await db.SavedSearches.FindAsync(id)
            ?? throw new InvalidOperationException($"Search {id} isn't saved, so it can't be updated.");

        change(search);
        await db.SaveChangesAsync();
    }
}
