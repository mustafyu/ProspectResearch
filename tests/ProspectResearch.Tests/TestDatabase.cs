using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProspectResearch.Core.Accounts;
using ProspectResearch.Core.Data;

// The tests in sub-folders (like ProspectResearch.Tests.Accounts) can use this class without a "using".
namespace ProspectResearch.Tests;

/// <summary>
/// A throwaway database for tests that need one: a new SQLite file in Windows' temp folder, with the
/// same tables (migrations) and the same account rules (AddAccounts) as the real app.
/// It's deleted again when the test is done, and it never touches the real database.
/// Usage in a test class: create it in InitializeAsync, dispose it in DisposeAsync, and use NewScope()
/// to get services like AccountService, UserManager or ProspectDbContext. Classes that take a database
/// path (like SearchHistory) get DatabasePath.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly string _path;
    private readonly ServiceProvider _services;

    private TestDatabase(string path, ServiceProvider services)
    {
        _path = path;
        _services = services;
    }

    /// <summary>The test database file, for classes that take a database path, e.g. new SearchHistory(path).</summary>
    public string DatabasePath => _path;

    /// <summary>Creates a new, empty database file with all the app's tables.</summary>
    public static async Task<TestDatabase> CreateAsync()
    {
        // A new random file name for every test, so tests never see each other's data.
        // Always a full path: an empty path would mean the real database (see ProspectDbContext).
        var path = Path.Combine(Path.GetTempPath(), $"prospectresearch-test-{Guid.NewGuid():N}.db");

        // The same setup as the console app's admin commands (AdminCommands.cs).
        var services = new ServiceCollection();
        services.AddLogging(); // Identity writes log messages, so it needs logging to exist
        services.AddAccounts(path);

        var database = new TestDatabase(path, services.BuildServiceProvider());

        // Create the tables, exactly like the app does on start.
        await using var scope = database.NewScope();
        await scope.ServiceProvider.GetRequiredService<ProspectDbContext>().Database.MigrateAsync();

        return database;
    }

    /// <summary>
    /// A new "scope": one unit of work with its own database connection, like one request to the API.
    /// Use a new scope to check what was really saved, instead of what's still in memory.
    /// </summary>
    public AsyncServiceScope NewScope()
    {
        return _services.CreateAsyncScope();
    }

    /// <summary>Closes the database and deletes its files.</summary>
    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();

        // SQLite keeps closed connections open in a "pool" to reuse them; that would keep the file locked.
        SqliteConnection.ClearAllPools();

        // SQLite can also write two helper files next to the database: "-wal" and "-shm".
        foreach (var file in new[] { _path, _path + "-wal", _path + "-shm" })
        {
            try
            {
                File.Delete(file); // does nothing if the file doesn't exist
            }
            catch (IOException)
            {
                // Something else (like a virus scanner) still has it open. A leftover file in the temp
                // folder is harmless, so don't fail the test over it.
            }
        }
    }
}
