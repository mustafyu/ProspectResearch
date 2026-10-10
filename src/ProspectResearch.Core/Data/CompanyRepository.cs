using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Data;

/// <summary>
/// Saves and loads companies in the database.
/// The rest of the app uses this class instead of EF Core directly, so if the database
/// changes later (e.g. SQLite to PostgreSQL), only the Data folder has to change.
/// </summary>
public class CompanyRepository
{
    // Which database file to use. The console uses the default; the web API can pass its own.
    private readonly string _databasePath;

    // "string? databasePath = null" is optional: leave it out to use the default location.
    public CompanyRepository(string? databasePath = null)
    {
        _databasePath = string.IsNullOrWhiteSpace(databasePath)
            ? ProspectDbContext.DefaultDatabasePath
            : databasePath;
    }

    // Every method opens its own short-lived connection to the database through this.
    private ProspectDbContext CreateDb()
    {
        return new ProspectDbContext(_databasePath);
    }

    /// <summary>
    /// Creates the database, or updates its layout, by running any migrations that haven't run yet.
    /// Safe to call every time the program starts: if everything is up to date, it does nothing.
    /// </summary>
    public async Task MigrateDatabaseAsync()
    {
        using var db = CreateDb();
        await db.Database.MigrateAsync();
    }

    /// <summary>
    /// Returns the companies already saved for these org numbers, as a lookup from org number to company.
    /// Org numbers we haven't saved yet are simply missing from the lookup.
    /// </summary>
    public async Task<Dictionary<string, Company>> GetSavedCompaniesAsync(List<string> orgNumbers)
    {
        using var db = CreateDb();

        // AsNoTracking: we only read these, so EF doesn't need to keep watching them for changes.
        return await db.Companies
            .AsNoTracking()
            .Where(c => orgNumbers.Contains(c.OrgNumber))
            .ToDictionaryAsync(c => c.OrgNumber);
    }

    /// <summary>
    /// Saves companies. Org numbers not in the database yet are added; ones already there are updated
    /// with the latest values. Returns how many were added and how many were updated.
    /// </summary>
    public async Task<(int Added, int Updated)> SaveAsync(List<Company> companies)
    {
        // A DbContext is meant to be short-lived: open it, do one job, and let "using" close it.
        using var db = CreateDb();

        // Find out which of these companies are already saved, with one database query.
        // Select:       take just the org number from each company.
        // Where:        keep only rows whose org number is in our list.
        // ToDictionary: make a lookup table from org number to saved company.
        var orgNumbers = companies.Select(c => c.OrgNumber).ToList();
        var alreadySaved = await db.Companies
            .Where(c => orgNumbers.Contains(c.OrgNumber))
            .ToDictionaryAsync(c => c.OrgNumber);

        var added = 0;
        var updated = 0;

        foreach (var company in companies)
        {
            // TryGetValue: if the org number is in the lookup, put the saved company in "saved".
            if (alreadySaved.TryGetValue(company.OrgNumber, out var saved))
            {
                // Copy every value from the fresh company onto the saved row.
                db.Entry(saved).CurrentValues.SetValues(company);
                updated++;
            }
            else
            {
                db.Companies.Add(company);
                added++;
            }
        }

        // Nothing is written to the file until here. EF then writes all the changes in one go.
        await db.SaveChangesAsync();

        return (added, updated);
    }
}
