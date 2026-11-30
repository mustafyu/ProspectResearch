using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace ProspectResearch.Tests.Api;

/// <summary>
/// Tests for the API's /health endpoint, which Azure App Service and the deploy pipeline's smoke test use.
/// WebApplicationFactory starts the whole API in memory (the real Program.cs, no network port) and gives a
/// client that sends requests straight to it. The API gets its own throwaway database file, no collector
/// and no API keys, so the test never touches the real database or the internet.
/// </summary>
public class HealthEndpointTests : IAsyncLifetime
{
    // A new database file for this test only; the API creates it on start (its start-up migration).
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"prospectresearch-test-{Guid.NewGuid():N}.db");

    private WebApplicationFactory<Program> _api = null!;

    // xUnit's "stop" signal for the running test, so a hanging request can be cancelled.
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync()
    {
        // UseSetting overrides the API's settings, like appsettings.json or environment variables would.
        _api = new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
        {
            web.UseSetting("Database:Path", _databasePath);
            web.UseSetting("Collector:Enabled", "false"); // no background calls to TED, Doffin, NAV, ...
            web.UseSetting("DOFFIN_API_KEY", "");
            web.UseSetting("NAV_API_TOKEN", "");
            web.UseSetting("ANTHROPIC_API_KEY", "");
        });
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await _api.DisposeAsync();

        // Like TestDatabase: let go of pooled connections, then delete the file and SQLite's helper files.
        SqliteConnection.ClearAllPools();
        foreach (var file in new[] { _databasePath, _databasePath + "-wal", _databasePath + "-shm" })
        {
            try
            {
                File.Delete(file);
            }
            catch (IOException)
            {
                // Still open by something else (e.g. a virus scanner): a leftover temp file is harmless.
            }
        }
    }

    [Fact]
    public async Task Health_Answers200Healthy_WithoutLogin()
    {
        using var client = _api.CreateClient();

        using var response = await client.GetAsync("/health", Cancel);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(Cancel));
        // The API used the test's database (it created it on start), not the real one.
        Assert.True(File.Exists(_databasePath));
    }
}
