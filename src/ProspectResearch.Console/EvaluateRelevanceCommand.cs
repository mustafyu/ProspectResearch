using System.Globalization;
using System.Text;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Relevance;

// No "namespace" line on purpose (see AdminCommands.cs).

/// <summary>
/// The "evaluate-relevance" command: measures what the search shows and hides against the labelled test set
/// (Core's RelevanceEvaluator; the standing rule in CLAUDE.md "How we work"): precision and recall per rental
/// type, the rows that changed since a previous run, and the gate. Saves the run as
/// docs/test-runs/YYYY-MM-DD-&lt;name&gt;.md (for reading) and .json (for the next comparison).
///   dotnet run --project src/ProspectResearch.Console -- evaluate-relevance --name baseline
///   dotnet run --project src/ProspectResearch.Console -- evaluate-relevance --name step5 --compare docs/test-runs/2026-11-09-baseline.json
/// --verdicts &lt;file&gt;: use the AI's saved verdicts (from "check-relevance-set", Q5), e.g.
/// tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-verdicts-sonnet.json.
/// Exit code 1 when the gate fails (a type under 80 % precision or 90 % recall, or worse than the compared run).
/// --half A|B: measure one half only (RelevanceSet.HalfOf: A for tuning, B held out; Q7).
/// No database, no internet, no AI: only the set file (and the verdicts file).
/// </summary>
public static class EvaluateRelevanceCommand
{
    private const string DefaultSet = "tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-set.json";
    private const string RunsFolder = "docs/test-runs";

    public static Task<int> RunAsync(string[] args)
    {
        var setPath = OptionValue(args, "--set") ?? DefaultSet;
        var name = OptionValue(args, "--name") ?? "run";
        var compare = OptionValue(args, "--compare");
        var verdictsPath = OptionValue(args, "--verdicts");
        var half = OptionValue(args, "--half")?.ToUpperInvariant();
        if (half is not (null or "A" or "B"))
        {
            Console.WriteLine("--half takes A or B.");
            return Task.FromResult(2);
        }
        var date = OptionValue(args, "--date") is { } d ? DateOnly.Parse(d, CultureInfo.InvariantCulture) : DateOnly.FromDateTime(DateTime.Today);
        if (!File.Exists(setPath))
        {
            Console.WriteLine($"The test set {setPath} doesn't exist. Run from the repository root, or pass --set.");
            return Task.FromResult(2);
        }

        if (verdictsPath != null && !File.Exists(verdictsPath))
        {
            Console.WriteLine($"The verdicts file {verdictsPath} doesn't exist (make it with check-relevance-set).");
            return Task.FromResult(2);
        }

        var items = RelevanceSet.Load(setPath).Where(i => half == null || RelevanceSet.HalfOf(i) == half).ToList();
        var verdicts = verdictsPath != null ? RelevanceSet.LoadVerdicts(verdictsPath) : null;
        var run = RelevanceEvaluator.Evaluate(items, name, date, verdicts, verdictsPath?.Replace('\\', '/')) with { Half = half };
        var previous = compare != null ? RelevanceRun.Load(compare) : null;
        var changes = previous != null ? RelevanceEvaluator.Changes(previous, run, items) : [];
        var failures = RelevanceEvaluator.GateFailures(run, previous);

        var command = "dotnet run --project src/ProspectResearch.Console -- evaluate-relevance " + string.Join(" ", args.Skip(1));
        var report = Report(run, previous, changes, failures, setPath, command);
        Console.WriteLine(report);

        Directory.CreateDirectory(RunsFolder);
        var basePath = Path.Combine(RunsFolder, $"{date:yyyy-MM-dd}-{name}");
        File.WriteAllText(basePath + ".md", report, new UTF8Encoding(false));
        run.Save(basePath + ".json");
        Console.WriteLine($"Saved {basePath}.md and .json");
        return Task.FromResult(failures.Count == 0 ? 0 : 1);
    }

    // The run as Markdown: command, scores (with the previous run's), gate, and the changed rows.
    private static string Report(RelevanceRun run, RelevanceRun? previous, List<RelevanceChange> changes, List<string> failures,
        string setPath, string command)
    {
        var md = new StringBuilder();
        md.AppendLine($"# Relevance run: {run.Name} ({run.Date:yyyy-MM-dd})");
        md.AppendLine();
        md.AppendLine($"- **Command:** `{command.Trim()}`");
        md.AppendLine($"- **Test set:** `{setPath}` ({run.Items} notices; labels per `docs/RELEVANCE_GUIDE.md`, checked by the owner)");
        md.AppendLine($"- **Compared with:** {(previous == null ? "nothing (first run)" : $"`{previous.Name}` ({previous.Date:yyyy-MM-dd})")}");
        if (run.Half != null)
        {
            md.AppendLine($"- **Half:** {run.Half} only ({(run.Half == "A" ? "the tuning half" : "the held-out half")}; RelevanceSet.HalfOf)");
        }
        md.AppendLine($"- **AI verdicts:** {(run.VerdictsFile == null ? "none (rules only)" : $"`{run.VerdictsFile}`")}");
        md.AppendLine("- **Counting:** shown rows labelled good or usikker are right; precision = right / shown; recall = good shown / good. Rows hidden by distance or the big-contractor setting when the set was made don't count.");
        md.AppendLine();
        md.AppendLine("| Type | Shown | Wrongly shown | Precision | Good | Missed | Recall | Usikker hidden |");
        md.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var s in run.Scores)
        {
            var before = previous?.Scores.FirstOrDefault(p => p.Rental == s.Rental);
            string P(double now, double? then) => then is { } t && Math.Abs(t - now) > 1e-9 ? $"{t:P0} → **{now:P0}**" : $"{now:P0}";
            md.AppendLine($"| {s.Rental} | {s.Shown} | {s.WronglyShown} | {P(s.Precision, before?.Precision)} | {s.Good} | {s.Missed} | {P(s.Recall, before?.Recall)} | {s.UsikkerHidden} |");
        }
        md.AppendLine();
        md.AppendLine(failures.Count == 0
            ? "**Gate: PASSED** (every type at precision 80 %+ and recall 90 %+, none worse than before)."
            : "**Gate: NOT PASSED**\n\n" + string.Join("\n", failures.Select(f => $"- {f}")));

        if (previous != null)
        {
            md.AppendLine();
            md.AppendLine($"## Rows that changed ({changes.Count}: {changes.Count(c => c.IsBetter)} better, {changes.Count(c => !c.IsBetter)} worse)");
            md.AppendLine();
            if (changes.Count > 0)
            {
                md.AppendLine("| Type | Notice | Label | Now | Before | Now (why) |");
                md.AppendLine("|---|---|---|---|---|---|");
                foreach (var c in changes.OrderBy(c => c.IsBetter).ThenBy(c => c.Rental).ThenBy(c => c.Title))
                {
                    md.AppendLine($"| {c.Rental} | {Cell(c.Title)} ({c.Id}) | {c.Label} | {(c.NowShown ? "shown" : "hidden")}{(c.IsBetter ? "" : " ⚠")} | {Cell(c.OldReason)} | {Cell(c.NewReason)} |");
                }
            }
        }
        return md.ToString();
    }

    private static string Cell(string text) => text.Replace("|", "/").Replace("\n", " ");

    private static string? OptionValue(string[] args, string option)
    {
        var index = Array.IndexOf(args, option);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
