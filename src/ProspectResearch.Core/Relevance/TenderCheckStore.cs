using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Core.Relevance;

/// <summary>
/// Reads and saves the AI's tender checks (the "TenderChecks" table). Like EventStore, every method opens its
/// own short-lived database connection.
/// </summary>
public class TenderCheckStore
{
    private readonly DbContextOptions<ProspectDbContext> _options;

    // "string? databasePath = null" is optional: leave it out to use the default location.
    public TenderCheckStore(string? databasePath = null)
    {
        _options = ProspectDbContext.CreateOptions(databasePath);
    }

    /// <summary>Every saved check, by source and source ID.</summary>
    public async Task<Dictionary<(string Source, string SourceId), TenderCheck>> GetAllAsync()
    {
        using var db = new ProspectDbContext(_options);
        var checks = await db.TenderChecks.AsNoTracking().ToListAsync();
        return checks.ToDictionary(c => (c.Source, c.SourceId));
    }

    /// <summary>Saves checks, replacing an earlier check of the same notice.</summary>
    public async Task SaveAsync(IEnumerable<TenderCheck> checks)
    {
        using var db = new ProspectDbContext(_options);
        foreach (var check in checks)
        {
            var saved = await db.TenderChecks.FindAsync(check.Source, check.SourceId);
            if (saved == null)
            {
                db.TenderChecks.Add(check);
            }
            else
            {
                db.Entry(saved).CurrentValues.SetValues(check);
            }
        }
        await db.SaveChangesAsync();
    }
}
