using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Ted;

// No "namespace" line on purpose (see AdminCommands.cs).

/// <summary>
/// The "collect" command: runs the event collector once by hand, printing one line per month.
///   dotnet run --project src/ProspectResearch.Console -- collect
/// The first time it fetches 24 months of TED notices (about half an hour: one polite request per award);
/// after that, only what's new.
/// Ctrl+C stops it; every finished month is already saved, and the next run continues from there.
/// Add "--database &lt;path&gt;" to collect into another database file, e.g. a test database.
/// The API does the same every 6 hours (CollectorWorker), so this is for testing and for a first fill.
/// </summary>
public static class CollectCommand
{
    public static async Task RunAsync(string[] args)
    {
        var databasePath = OptionValue(args, "--database");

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

        var collector = new TedCollector(new TedClient(), new EventStore(databasePath));
        var progress = new PrintProgress();

        Console.WriteLine("Collecting from TED (Norwegian construction notices)...");
        try
        {
            var summary = await collector.CollectAsync(progress, stop.Token);
            Console.WriteLine();
            Console.WriteLine($"Done: {summary}");
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            Console.WriteLine("Stopped. The months above are saved; run \"collect\" again to continue.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            // TED is down, too slow or refused us. The months above are saved.
            Console.WriteLine($"Collecting from TED failed: {ex.Message}");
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
