using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Core.Geo;

/// <summary>
/// Saves and reads the "MunicipalityPoints" table. Like the other stores, every method opens its own
/// short-lived database connection.
/// </summary>
public class MunicipalityPointStore
{
    private readonly DbContextOptions<ProspectDbContext> _options;

    // "string? databasePath = null" is optional: leave it out to use the default location.
    public MunicipalityPointStore(string? databasePath = null)
    {
        _options = ProspectDbContext.CreateOptions(databasePath);
    }

    /// <summary>Every saved municipality point, by municipality number.</summary>
    public async Task<Dictionary<string, MunicipalityPoint>> GetAllAsync()
    {
        using var db = new ProspectDbContext(_options);
        return await db.MunicipalityPoints.AsNoTracking().ToDictionaryAsync(p => p.Number);
    }

    /// <summary>Adds the points, or replaces saved ones with the same number.</summary>
    public async Task SaveAsync(IReadOnlyCollection<MunicipalityPoint> points)
    {
        if (points.Count == 0)
        {
            return;
        }

        using var db = new ProspectDbContext(_options);
        var numbers = points.Select(p => p.Number).ToList();
        var saved = await db.MunicipalityPoints.Where(p => numbers.Contains(p.Number)).ToDictionaryAsync(p => p.Number);
        foreach (var point in points.DistinctBy(p => p.Number))
        {
            if (saved.TryGetValue(point.Number, out var existing))
            {
                db.Entry(existing).CurrentValues.SetValues(point);
            }
            else
            {
                db.MunicipalityPoints.Add(point);
            }
        }
        await db.SaveChangesAsync();
    }
}
