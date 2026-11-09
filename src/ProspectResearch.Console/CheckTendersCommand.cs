using System.Globalization;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Relevance;

// No "namespace" line on purpose (see AdminCommands.cs).

/// <summary>
/// The "check-tenders" command: runs the AI check of the tenders no hard rule decides (E7c, Q5: the kind of
/// work and a verdict per rental type; Core's TenderChecker) by hand. The API does the same after each collection when ANTHROPIC_API_KEY is set; the
/// console's "collect" doesn't, because the AI costs money: run this on purpose.
///   dotnet run --project src/ProspectResearch.Console -- check-tenders --dry-run   (how many, the most it can cost; no AI call)
///   dotnet run --project src/ProspectResearch.Console -- check-tenders --max 3     (a first test with 3 notices)
///   dotnet run --project src/ProspectResearch.Console -- check-tenders             (all of them)
/// --model haiku: the cheaper model instead of Sonnet (the default, chosen on the test set in Q5).
/// --limit NOK: the monthly limit (default 100, like the API's "Ai:MonthlyLimitNok"); the check stops before
/// a call that could pass it. Add "--database &lt;path&gt;" for another database file. The key comes from the
/// ANTHROPIC_API_KEY environment variable and is never printed.
/// </summary>
public static class CheckTendersCommand
{
    public static async Task RunAsync(string[] args)
    {
        var databasePath = OptionValue(args, "--database");
        var dryRun = args.Contains("--dry-run");
        var model = OptionValue(args, "--model")?.ToLowerInvariant() == "haiku" ? AiPrices.HaikuModel : AiPrices.SonnetModel;

        int? max = null;
        if (OptionValue(args, "--max") is { } maxText)
        {
            if (!int.TryParse(maxText, out var parsed) || parsed < 1)
            {
                Console.WriteLine("--max takes a whole number of notices, e.g. --max 3.");
                return;
            }
            max = parsed;
        }

        var limit = 100m;
        if (OptionValue(args, "--limit") is { } limitText
            && (!decimal.TryParse(limitText, NumberStyles.Number, CultureInfo.InvariantCulture, out limit) || limit < 0))
        {
            Console.WriteLine("--limit takes an amount in NOK, e.g. --limit 50.");
            return;
        }

        // Read the key from the environment; it's only handed to the classifier, never printed.
        var apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey) && !dryRun)
        {
            Console.WriteLine("ANTHROPIC_API_KEY is not set. Set it, restart the terminal, or use --dry-run.");
            return;
        }

        // Make sure the database has the latest tables (including TenderChecks and AiCalls).
        await new CompanyRepository(databasePath).MigrateDatabaseAsync();

        var spending = new AiSpending(limit, databasePath);
        var checker = new TenderChecker(new ClaudeTenderClassifier(apiKey ?? "", model), new EventStore(databasePath),
            new TenderCheckStore(databasePath), spending);

        var toCheck = await checker.ListToCheckAsync();
        var shown = max is { } m ? toCheck.Take(m).ToList() : toCheck;
        var calls = (shown.Count + TenderChecker.BatchSize - 1) / TenderChecker.BatchSize;
        Console.WriteLine($"Notices no hard rule decides and that need a check: {toCheck.Count}"
            + (max != null ? $" (this run: {shown.Count})" : ""));
        Console.WriteLine($"Calls to {model}: {calls}, at most NOK {checker.MaxCostNok(shown):0.00} (usually far less)");
        Console.WriteLine($"Spent this month: NOK {await spending.SpentThisMonthNokAsync():0.00} of the limit NOK {limit:0}");

        if (dryRun || shown.Count == 0)
        {
            return;
        }

        Console.WriteLine();
        try
        {
            var summary = await checker.CheckAsync(new PrintProgress(), max);
            Console.WriteLine($"Done: {summary}");
        }
        catch (TenderCheckFailedException ex)
        {
            Console.WriteLine($"The AI check failed: {ex.Message} What was checked before is saved.");
        }
    }

    // Prints each progress line straight away.
    private class PrintProgress : IProgress<string>
    {
        public void Report(string value)
        {
            Console.WriteLine(value);
        }
    }

    // The value after an option, e.g. "--max 3" gives "3". Null if it isn't there.
    private static string? OptionValue(string[] args, string option)
    {
        var index = Array.IndexOf(args, option);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
