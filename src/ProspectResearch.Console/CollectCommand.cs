using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Doffin;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Nav;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Ted;

// No "namespace" line on purpose (see AdminCommands.cs).

/// <summary>
/// The "collect" command: runs one collection by hand, in the same order as the API's CollectorWorker
/// (see CollectorStep): Doffin and TED, then Kartverket's municipality points and the Brønnøysund facts about
/// the winners and buyers (OrganisationUpdater), then NAV's job ads and new companies, the facts for their new
/// names, and last a new daglig leder at the contractors we follow (LeaderWatcher).
///   dotnet run --project src/ProspectResearch.Console -- collect                 (everything)
///   dotnet run --project src/ProspectResearch.Console -- collect ted             (only TED)
///   dotnet run --project src/ProspectResearch.Console -- collect doffin          (only Doffin)
///   dotnet run --project src/ProspectResearch.Console -- collect nav             (only NAV job ads)
///   dotnet run --project src/ProspectResearch.Console -- collect brreg           (new companies, points, facts, leaders)
///   dotnet run --project src/ProspectResearch.Console -- collect organisations   (only the points and the Brønnøysund facts)
/// The first time each source fetches 24 months (TED about half an hour: one polite request per award;
/// Doffin about 5 minutes; NAV 3 weeks of job ads, 1–1.5 hours; Brønnøysund 10–15 minutes); after that, only
/// what's new. Doffin needs the DOFFIN_API_KEY environment variable; NAV uses NAV_API_TOKEN if it's set,
/// otherwise NAV's public test token.
/// Add "--from-scratch" to read the whole 24 months again, e.g. to fill in TED's bidders for awards that
/// were collected before the collector saved them.
/// Ctrl+C stops it; every finished month is already saved, and the next run continues from there.
/// Add "--database &lt;path&gt;" to collect into another database file, e.g. a test database.
/// Each step's start and end is saved like the API does (CollectorRunStore), so the search page shows it.
/// The API does the same every 6 hours (CollectorWorker), so this is for testing and for a first fill.
/// </summary>
public static class CollectCommand
{
    public static async Task RunAsync(string[] args)
    {
        var databasePath = OptionValue(args, "--database");

        // "collect ted" / "collect doffin": the word after "collect", unless it's an option like "--database".
        var onlySource = args.Length > 1 && !args[1].StartsWith("--") ? args[1].ToLowerInvariant() : null;
        if (onlySource is not (null or "ted" or "doffin" or "nav" or "brreg" or "organisations"))
        {
            Console.WriteLine($"Unknown source \"{args[1]}\". Use \"collect\", or \"collect\" + ted, doffin, nav, brreg or organisations.");
            return;
        }

        var fromScratch = args.Contains("--from-scratch");
        var store = new EventStore(databasePath);
        var organisations = new OrganisationStore(databasePath);
        var brregChanges = new BrregChangesClient();
        var runs = new CollectorRunStore(databasePath);

        // The tender sources: Doffin first (most tenders, a few minutes), then TED.
        var tenderSources = new List<IEventCollector>();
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
                tenderSources.Add(new DoffinCollector(new DoffinClient(doffinKey), store, fromScratch: fromScratch));
            }
        }
        if (onlySource is null or "ted")
        {
            tenderSources.Add(new TedCollector(new TedClient(), store, fromScratch: fromScratch));
        }

        // The openers: NAV's job ads and new companies.
        var openers = new List<IEventCollector>();
        if (onlySource is null or "nav")
        {
            // The token is read from the environment and only handed to NavClient: never printed.
            var navToken = Environment.GetEnvironmentVariable("NAV_API_TOKEN");
            if (string.IsNullOrWhiteSpace(navToken))
            {
                Console.WriteLine("NAV_API_TOKEN is not set, so NAV's public test token is used (fine for development).");
            }
            openers.Add(new NavCollector(new NavClient(navToken), new BrregOrganisationClient(), store,
                organisations, new SeenJobAdStore(databasePath), fromScratch: fromScratch));
        }
        if (onlySource is null or "brreg")
        {
            openers.Add(new NewCompanyCollector(brregChanges, store, fromScratch: fromScratch));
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

        var lookUp = onlySource is null or "brreg" or "organisations";
        var updater = new OrganisationUpdater(new BrregOrganisationClient(), organisations, store);

        // 1. Doffin and TED.
        foreach (var source in tenderSources)
        {
            await StepAsync(runs, CollectorStep.Of(source), () => RunOneAsync(source, stop.Token), stop.Token);
        }

        // 2. The municipality points (only missing ones; the first time about 357, under a minute), then the
        //    Brønnøysund facts about the (new) winners and buyers.
        if (lookUp)
        {
            await StepAsync(runs, CollectorStep.MunicipalityPoints, () => RunPointsAsync(databasePath, stop.Token), stop.Token);
            await StepAsync(runs, CollectorStep.Organisations, () => RunOrganisationsAsync(updater, stop.Token), stop.Token);
        }

        // 3. NAV's job ads and new companies, then the facts for their new names (only those: quick).
        foreach (var source in openers)
        {
            await StepAsync(runs, CollectorStep.Of(source), () => RunOneAsync(source, stop.Token), stop.Token);
        }
        if (onlySource is null or "brreg")
        {
            await StepAsync(runs, CollectorStep.Organisations, () => RunOrganisationsAsync(updater, stop.Token), stop.Token);
        }

        // 4. A new daglig leder at the contractors we follow (needs the facts above).
        if (onlySource is null or "brreg")
        {
            var watcher = new LeaderWatcher(brregChanges, organisations, store, new FeedCursorStore(databasePath));
            await StepAsync(runs, CollectorStep.Leaders, () => RunLeadersAsync(watcher, stop.Token), stop.Token);
        }
    }

    // Runs one step unless Ctrl+C was pressed, and saves when it started and how it ended (not when it was
    // stopped by Ctrl+C: then it simply counts as cut off). "run" returns true if the step went well.
    private static async Task StepAsync(CollectorRunStore runs, string step, Func<Task<bool>> run, CancellationToken stopToken)
    {
        if (stopToken.IsCancellationRequested)
        {
            return;
        }

        await runs.StartedAsync(step);
        var succeeded = await run();
        if (!stopToken.IsCancellationRequested)
        {
            await runs.FinishedAsync(step, succeeded);
        }
    }

    // Fetches the missing municipality points (Kartverket), and prints what it did.
    private static async Task<bool> RunPointsAsync(string? databasePath, CancellationToken stopToken)
    {
        Console.WriteLine();
        Console.WriteLine("Fetching missing municipality points (Kartverket)...");
        try
        {
            await new MunicipalityPointUpdater(new KartverketClient(), new MunicipalityPointStore(databasePath))
                .UpdateAsync(new PrintProgress(), stopToken);
            return true;
        }
        catch (OperationCanceledException) when (stopToken.IsCancellationRequested)
        {
            Console.WriteLine("Stopped. The points fetched so far are saved.");
            return false;
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"Kartverket failed: {ex.Message}. Distances wait until the next run.");
            return false;
        }
    }

    // Checks the followed contractors for a new daglig leder, and prints what it did.
    private static async Task<bool> RunLeadersAsync(LeaderWatcher watcher, CancellationToken stopToken)
    {
        Console.WriteLine();
        Console.WriteLine("Checking the followed contractors for a new daglig leder (Brønnøysund)...");
        try
        {
            var summary = await watcher.UpdateAsync(new PrintProgress(), stopToken);
            Console.WriteLine($"Done: {summary}");
            return true;
        }
        catch (OperationCanceledException) when (stopToken.IsCancellationRequested)
        {
            Console.WriteLine("Stopped. Run \"collect brreg\" to continue.");
            return false;
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"Checking leaders failed: {ex.Message}. Run \"collect brreg\" again later.");
            return false;
        }
    }

    // Looks up the winners and buyers that are new or a week old in Brønnøysund, and prints what it did.
    private static async Task<bool> RunOrganisationsAsync(OrganisationUpdater updater, CancellationToken stopToken)
    {
        Console.WriteLine();
        Console.WriteLine("Looking up winners and buyers in Brønnøysund...");
        try
        {
            var summary = await updater.UpdateAsync(new PrintProgress(), stopToken);
            Console.WriteLine($"Done: {summary}");
            return true;
        }
        catch (OperationCanceledException) when (stopToken.IsCancellationRequested)
        {
            Console.WriteLine("Stopped. What was looked up so far is saved; run \"collect organisations\" to continue.");
            return false;
        }
    }

    // Runs one source and prints what it did. A failing source doesn't stop the next one.
    private static async Task<bool> RunOneAsync(IEventCollector collector, CancellationToken stopToken)
    {
        Console.WriteLine();
        Console.WriteLine($"Collecting from {collector.Source} (Norwegian construction notices)...");
        try
        {
            var summary = await collector.CollectAsync(new PrintProgress(), stopToken);
            Console.WriteLine($"Done: {summary}");
            return true;
        }
        catch (OperationCanceledException) when (stopToken.IsCancellationRequested)
        {
            Console.WriteLine("Stopped. The months above are saved; run \"collect\" again to continue.");
            return false;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            // The source is down, too slow or refused us (e.g. Doffin 401 = wrong key). The months above are saved.
            Console.WriteLine($"Collecting from {collector.Source} failed: {ex.Message}");
            Console.WriteLine("The months above are saved; run \"collect\" again later to continue.");
            return false;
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
