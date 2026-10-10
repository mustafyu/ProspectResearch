using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Data;

/// <summary>
/// Describes our database for Entity Framework (EF) Core: which tables exist and where the file is.
/// Only code in the Data folder should use this class directly.
/// </summary>
// ": DbContext" means our class is built on top of EF's DbContext and gets all its features.
public class ProspectDbContext : DbContext
{
    // By default the database file lives in your user's AppData folder, e.g.
    // C:\Users\<you>\AppData\Local\ProspectResearch\prospects.db
    // It's outside the project, so it can never be committed, and it stays the same
    // no matter which folder you run the program from.
    public static readonly string DefaultDatabasePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ProspectResearch",
        "prospects.db");

    // Where this particular context reads and writes. A server can choose its own location.
    private readonly string _databasePath;

    // Without a path: use the default. (The "dotnet ef" migration tool also uses this one.)
    // ": this(...)" means "run the other constructor below with this value".
    public ProspectDbContext() : this(DefaultDatabasePath)
    {
    }

    // With a path: use that file instead, e.g. one set in the web API's settings.
    public ProspectDbContext(string databasePath)
    {
        _databasePath = databasePath;
    }

    // The "Companies" table. Each Company object is one row.
    // "=>" is a shortcut for a property that just returns something.
    public DbSet<Company> Companies => Set<Company>();

    // EF calls this to ask "which database should I use?"
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        // Make sure the folder exists before SQLite tries to create the file.
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_databasePath))!);

        options.UseSqlite($"Data Source={_databasePath}");
    }

    // EF calls this to ask "what do the tables look like?"
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Company>(company =>
        {
            // The org number is unique for every company, so we use it as the key.
            // "c => c.OrgNumber" means "given a company c, use its OrgNumber".
            company.HasKey(c => c.OrgNumber);
        });
    }
}
