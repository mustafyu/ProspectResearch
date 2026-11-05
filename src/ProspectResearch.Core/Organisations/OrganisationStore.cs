using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Core.Organisations;

/// <summary>
/// Saves and reads the "Organisations" table (what Brønnøysund says about winners and buyers), and the
/// "KnownLeaders" table (the current daglig leder of the contractors LeaderWatcher follows).
/// Like EventStore, every method opens its own short-lived database connection, so one OrganisationStore
/// can be shared by the whole app.
/// </summary>
public class OrganisationStore
{
    private readonly DbContextOptions<ProspectDbContext> _options;

    // "string? databasePath = null" is optional: leave it out to use the default location.
    public OrganisationStore(string? databasePath = null)
    {
        _options = ProspectDbContext.CreateOptions(databasePath);
    }

    private ProspectDbContext CreateDb()
    {
        return new ProspectDbContext(_options);
    }

    /// <summary>The saved organisations for these org numbers, by org number. Ones not saved are missing.</summary>
    public async Task<Dictionary<string, Organisation>> GetManyAsync(IEnumerable<string> orgNumbers)
    {
        var wanted = orgNumbers.Distinct().ToList();
        using var db = CreateDb();
        return await db.Organisations
            .AsNoTracking()
            .Where(o => wanted.Contains(o.OrgNumber))
            .ToDictionaryAsync(o => o.OrgNumber);
    }

    /// <summary>When each saved organisation was last looked up (UTC), by org number.</summary>
    public async Task<Dictionary<string, (DateTime FetchedAt, bool Found)>> ListFetchedAtAsync()
    {
        using var db = CreateDb();
        return await db.Organisations
            .AsNoTracking()
            .ToDictionaryAsync(o => o.OrgNumber, o => (o.FetchedAt, o.Found));
    }

    /// <summary>The known daglig leder of these companies, by org number. Companies without a row are missing.</summary>
    public async Task<Dictionary<string, KnownLeader>> GetLeadersAsync(IEnumerable<string> orgNumbers)
    {
        var wanted = orgNumbers.Distinct().ToList();
        using var db = CreateDb();
        return await db.KnownLeaders
            .AsNoTracking()
            .Where(l => wanted.Contains(l.OrgNumber))
            .ToDictionaryAsync(l => l.OrgNumber);
    }

    /// <summary>Adds the known leaders, or replaces the saved ones for the same companies.</summary>
    public async Task SaveLeadersAsync(IReadOnlyCollection<KnownLeader> leaders)
    {
        if (leaders.Count == 0)
        {
            return;
        }

        using var db = CreateDb();
        var numbers = leaders.Select(l => l.OrgNumber).ToList();
        var saved = await db.KnownLeaders.Where(l => numbers.Contains(l.OrgNumber)).ToDictionaryAsync(l => l.OrgNumber);
        foreach (var leader in leaders.DistinctBy(l => l.OrgNumber))
        {
            if (saved.TryGetValue(leader.OrgNumber, out var existing))
            {
                db.Entry(existing).CurrentValues.SetValues(leader);
            }
            else
            {
                db.KnownLeaders.Add(leader);
            }
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Adds the organisations, or replaces them if they're already saved (newer facts win).</summary>
    public async Task SaveAsync(IReadOnlyCollection<Organisation> organisations)
    {
        if (organisations.Count == 0)
        {
            return;
        }

        using var db = CreateDb();
        var numbers = organisations.Select(o => o.OrgNumber).ToList();
        var saved = await db.Organisations.Where(o => numbers.Contains(o.OrgNumber)).ToDictionaryAsync(o => o.OrgNumber);

        foreach (var organisation in organisations)
        {
            if (saved.TryGetValue(organisation.OrgNumber, out var existing))
            {
                db.Entry(existing).CurrentValues.SetValues(organisation); // copy every value onto the saved row
            }
            else
            {
                db.Organisations.Add(organisation);
            }
        }

        await db.SaveChangesAsync();
    }
}
