using System.Globalization;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Relevance;

// No "namespace" line on purpose (see AdminCommands.cs).

/// <summary>
/// The "check-relevance-set" command (Q5): asks the AI about the test set's notices, exactly as the real check
/// does (Core's ClaudeTenderClassifier and TenderChecker.ToCheck, batches of 20; only notices no hard rule
/// decides), and saves the answers as a verdicts file next to the set. "evaluate-relevance --verdicts" then
/// measures them for free, as often as needed. Run it once per model to compare them:
///   dotnet run --project src/ProspectResearch.Console -- check-relevance-set --model sonnet --dry-run
///   dotnet run --project src/ProspectResearch.Console -- check-relevance-set --model sonnet --max 3
///   dotnet run --project src/ProspectResearch.Console -- check-relevance-set --model haiku
/// Writes tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-verdicts-&lt;model&gt;.json (--out for another file).
/// Every call is logged in the database's AiCalls (the real database unless --database), so it counts towards
/// the monthly limit (--limit NOK, default 100); it stops before a call that could pass it. The key comes from
/// ANTHROPIC_API_KEY and is never printed.
/// </summary>
public static class CheckRelevanceSetCommand
{
    private const string DefaultSet = "tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-set.json";

    public static async Task RunAsync(string[] args)
    {
        var model = (OptionValue(args, "--model") ?? "sonnet").ToLowerInvariant() switch
        {
            "sonnet" => AiPrices.SonnetModel,
            "haiku" => AiPrices.HaikuModel,
            _ => null,
        };
        if (model == null)
        {
            Console.WriteLine("--model takes sonnet or haiku.");
            return;
        }
        var shortName = model == AiPrices.SonnetModel ? "sonnet" : "haiku";
        var setPath = OptionValue(args, "--set") ?? DefaultSet;
        var output = OptionValue(args, "--out") ?? Path.Combine(Path.GetDirectoryName(setPath)!, $"relevance-verdicts-{shortName}.json");
        var databasePath = OptionValue(args, "--database");
        var dryRun = args.Contains("--dry-run");
        var max = OptionValue(args, "--max") is { } maxText && int.TryParse(maxText, out var m) && m > 0 ? m : (int?)null;
        var limit = 100m;
        if (OptionValue(args, "--limit") is { } limitText
            && (!decimal.TryParse(limitText, NumberStyles.Number, CultureInfo.InvariantCulture, out limit) || limit < 0))
        {
            Console.WriteLine("--limit takes an amount in NOK, e.g. --limit 50.");
            return;
        }
        if (!File.Exists(setPath))
        {
            Console.WriteLine($"The test set {setPath} doesn't exist. Run from the repository root, or pass --set.");
            return;
        }

        var apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey) && !dryRun)
        {
            Console.WriteLine("ANTHROPIC_API_KEY is not set. Set it, restart the terminal, or use --dry-run.");
            return;
        }

        // The notices the real check would send: no hard rule decides them.
        var events = RelevanceSet.Load(setPath)
            .Select(item => (item.Id, Event: RelevanceEvaluator.ToEvent(item)))
            .Where(n => TenderRules.Classify(n.Event) is { IsHardRule: false })
            .ToList();
        if (max is { } most)
        {
            events = events.Take(most).ToList();
        }

        var classifier = new ClaudeTenderClassifier(apiKey ?? "", model);
        var batches = events.Chunk(TenderChecker.BatchSize).ToList();
        var maxCost = batches.Sum(b => classifier.MaxCostNok(ToCheck(b)));
        await new CompanyRepository(databasePath).MigrateDatabaseAsync();
        var spending = new AiSpending(limit, databasePath);
        Console.WriteLine($"Notices to check: {events.Count} in {batches.Count} calls to {model}, at most NOK {maxCost:0.00} (usually far less)");
        Console.WriteLine($"Spent this month: NOK {await spending.SpentThisMonthNokAsync():0.00} of the limit NOK {limit:0}");
        if (dryRun || events.Count == 0)
        {
            return;
        }

        var verdicts = new Dictionary<string, RelevanceVerdict>();
        var cost = 0m;
        long inputTokens = 0, outputTokens = 0;
        foreach (var batch in batches)
        {
            var tenders = ToCheck(batch);
            if (!await spending.CanSpendAsync(classifier.MaxCostNok(tenders)))
            {
                Console.WriteLine($"Stopped: the next call could pass the monthly AI limit of NOK {limit:0}. Nothing saved.");
                return;
            }
            ClassifierResult result;
            try
            {
                result = await classifier.ClassifyAsync(tenders);
            }
            catch (TenderCheckFailedException ex)
            {
                Console.WriteLine($"The AI check failed: {ex.Message} Nothing saved.");
                return;
            }
            await spending.LogAsync("relevanceSet", result.Model, result.InputTokens, result.OutputTokens, result.CostNok);
            cost += result.CostNok;
            inputTokens += result.InputTokens;
            outputTokens += result.OutputTokens;
            Console.WriteLine($"  call: {result.InputTokens} input + {result.OutputTokens} output tokens, NOK {result.CostNok:0.000}"
                + (result.Problem != null ? $" ({result.Problem})" : ""));
            if (result.Problem != null)
            {
                Console.WriteLine("An answer couldn't be used. Nothing saved; run it again.");
                return;
            }

            var answers = result.Answers.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First());
            for (var i = 0; i < batch.Length; i++)
            {
                if (answers.TryGetValue(tenders[i].Id, out var answer))
                {
                    var check = TenderChecker.ToCheck(batch[i].Event, answer, result.Model, DateTime.UtcNow);
                    verdicts[batch[i].Id] = new RelevanceVerdict(check.Model, check.Kind, check.Quote, check.Verdicts, check.IsEquipmentHire);
                }
            }
        }

        RelevanceSet.SaveVerdicts(output, verdicts);
        var noQuote = verdicts.Values.Count(v => v.Quote == null);
        Console.WriteLine($"Done: {verdicts.Count} of {events.Count} notices answered ({noQuote} without a quote found in the text: all unsure).");
        Console.WriteLine($"Tokens: {inputTokens} input + {outputTokens} output; cost NOK {cost:0.00}. Saved {Path.GetFullPath(output)}");
    }

    // A batch as the AI reads it, with short IDs ("1", "2", ...) for this call (like TenderChecker).
    private static List<TenderToCheck> ToCheck(IEnumerable<(string Id, ProspectResearch.Core.Events.TriggerEvent Event)> batch)
    {
        return batch.Select((n, i) => new TenderToCheck((i + 1).ToString(), n.Event.Title, n.Event.Description, n.Event.CpvCodes)).ToList();
    }

    private static string? OptionValue(string[] args, string option)
    {
        var index = Array.IndexOf(args, option);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
