using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Doffin;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Ted;

// No "namespace" line on purpose (see AdminCommands.cs).

/// <summary>
/// The "collect" command: runs the event collectors once by hand, printing one line per month.
///   dotnet run --project src/ProspectResearch.Console -- collect          (TED, then Doffin)
///   dotnet run --project src/ProspectResearch.Console -- collect ted      (only TED)
///   dotnet run --project src/ProspectResearch.Console -- collect doffin   (only Doffin)
/// The first time each source fetches 24 months (TED about half an hour: one polite request per award;
/// Doffin about 5 minutes); after that, only what's new. Doffin needs the DOFFIN_API_KEY environment variable.
/// Ctrl+C stops it; every finished month is already saved, and the next run continues from there.
/// Add "--database &lt;path&gt;" to collect into another database file, e.g. a test database.
/// The API does the same every 6 hours (CollectorWorker), so this is for testing and for a first fill.
/// </summary>
public static class CollectCommand
{
    public static async Task RunAsync(string[] args)
    {
        var databasePath = OptionValue(args, "--database");

        // "collect ted" / "collect doffin": the word after "collect", unless it's an option like "--database".
        var onlySource = args.Length > 1 && !args[1].StartsWith("--") ? args[1].ToLowerInvariant() : null;
        if (onlySource is not (null or "ted" or "doffin"))
        {
            Console.WriteLine($"Unknown source \"{args[1]}\". Use \"collect\", \"collect ted\" or \"collect doffin\".");
            return;
        }

        var store = new EventStore(databasePath);
        var collectors = new List<IEventCollector>();
        if (onlySource is null or "ted")
        {
            collectors.Add(new TedCollector(new TedClient(), store));
        }
        if (onlySource is null or "doffin")
        {
            // The key is read from the environment and only handed to DoffinClient: never printed.
            var doffinKey = Environment.GetEnvironmentVariable("DOFFIN_API_KEY");
            if (string.IsNullOrWhiteSpace(doffinKey))
            {
                Console.WriteLine("DOFFIN_API_KEY is not set, so Doffin is skipped. (Set it, then restart the terminal.)");
            }
            else
            {
                collectors.Add(new DoffinCollector(new DoffinClient(doffinKey), store));
            }
        }

        // Make sure the database has the latest tables (including TriggerEvents).
        await new CompanyRepository(databasePath).MigrateDatabaseAsync();

        // Ctrl+C normally kills the program at once. Instead, ask the collector to stop politely:
        // "e.Cancel = true" keeps the program alive, and the token tells the collector to stop.
        using var stop = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            stop.Cancel();
            Console.WriteLine("Stopping after the current request...");
        };

        foreach (var collector in collectors)
        {
            if (stop.IsCancellationRequested)
            {
                break;
            }
            await RunOneAsync(collector, stop.Token);
        }
    }

    // Runs one source and prints what it did. A failing source doesn't stop the next one.
    private static async Task RunOneAsync(IEventCollector collector, CancellationToken stopToken)
    {
        Console.WriteLine();
        Console.WriteLine($"Collecting from {collector.Source} (Norwegian construction notices)...");
        try
        {
            var summary = await collector.CollectAsync(new PrintProgress(), stopToken);
            Console.WriteLine($"Done: {summary}");
        }
        catch (OperationCanceledException) when (stopToken.IsCancellationRequested)
        {
            Console.WriteLine("Stopped. The months above are saved; run \"collect\" again to continue.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            // The source is down, too slow or refused us (e.g. Doffin 401 = wrong key). The months above are saved.
            Console.WriteLine($"Collecting from {collector.Source} failed: {ex.Message}");
            Console.WriteLine("The months above are saved; run \"collect\" again later to continue.");
        }
    }

    // Prints each progress line straight away (in order, unlike .NET's Progress<T>).
    private class PrintProgress : IProgress<string>
    {
        public void Report(string value)
        {
            Console.WriteLine(value);
        }
    }

    // The value after an option, e.g. "--database test.db" gives "test.db". Null if it isn't there.
    private static string? OptionValue(string[] args, string option)
    {
        var index = Array.IndexOf(args, option);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
