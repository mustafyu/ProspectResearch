using System.Text;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Relevance;

// No "namespace" line on purpose (see AdminCommands.cs).

/// <summary>
/// The "relevance-set" command: turns a labelled review file (from "export-review", with the label columns
/// filled in and checked by the owner) into the test set the evaluator uses
/// (tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-set.json). For each labelled notice it copies the
/// facts the search judges it by from the database (title, CPV codes, description, framework flag, the first
/// winner's Brønnøysund facts, the saved AI check), so the set stays fixed while the database changes.
///   dotnet run --project src/ProspectResearch.Console -- relevance-set --labels output/review-labelled-2026-11-09-v2.csv --database &lt;copy of the database the review was exported from&gt;
/// Reads only; writes the set file (--out, default the fixture path above).
/// </summary>
public static class RelevanceSetCommand
{
    private const string DefaultOut = "tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-set.json";

    public static async Task RunAsync(string[] args)
    {
        var labels = OptionValue(args, "--labels");
        if (labels == null || !File.Exists(labels))
        {
            Console.WriteLine("--labels <file> is needed: a review file from export-review with the label columns filled in.");
            return;
        }
        var output = OptionValue(args, "--out") ?? DefaultOut;
        var databasePath = OptionValue(args, "--database");
        await new CompanyRepository(databasePath).MigrateDatabaseAsync();

        // Every saved tender and contract, by notice ID (the review's rows are recent, so two years is plenty).
        var events = (await new EventStore(databasePath).ListPublishedSinceAsync(DateOnly.FromDateTime(DateTime.Today).AddYears(-2)))
            .GroupBy(e => $"{e.Source}:{e.SourceId}")
            .ToDictionary(g => g.Key, g => g.ToList());
        var checks = await new TenderCheckStore(databasePath).GetAllAsync();
        var organisations = await new OrganisationStore(databasePath)
            .GetManyAsync(events.Values.SelectMany(l => l).Select(e => e.ContractorOrgNumber).OfType<string>());

        var rentals = Enum.GetValues<RentalCategory>();
        var items = new List<RelevanceItem>();
        var missing = 0;
        foreach (var row in ReadCsv(labels))
        {
            var id = row["id"];
            if (!events.TryGetValue(id, out var noticeEvents))
            {
                missing++;
                continue;
            }
            var e = noticeEvents.First();
            var winner = e.ContractorOrgNumber != null ? organisations.GetValueOrDefault(e.ContractorOrgNumber) : null;
            var (source, sourceId) = (e.Source, e.SourceId);
            var check = checks.GetValueOrDefault((source, sourceId));

            items.Add(new RelevanceItem
            {
                Id = id,
                AlsoOn = row.GetValueOrDefault("also_on") ?? "",
                Type = e.Type,
                Title = e.Title,
                BuyerName = e.BuyerName,
                Winners = row.GetValueOrDefault("winners") ?? "",
                CpvCodes = e.CpvCodes,
                Description = e.Description,
                IsFrameworkAgreement = e.IsFrameworkAgreement,
                ContractorOrgNumber = e.ContractorOrgNumber,
                ContractorFound = winner?.Found == true,
                ContractorIndustryCode = winner?.IndustryCode,
                ContractorBankrupt = winner is { IsBankrupt: true } || winner is { IsBeingWoundUp: true },
                AiChecked = check != null && check.TextHash == TenderCheck.HashOf(e),
                AiKind = check?.Kind,
                AiQuote = check?.Quote,
                Labels = rentals.ToDictionary(r => r, r => ParseLabel(row[$"label_{Code(r)}"], id, r)),
                OutcomeWhenMade = rentals.ToDictionary(r => r, r => row[$"today_{Code(r)}"]),
                Reason = row.GetValueOrDefault("reason") ?? "",
                Url = e.SourceUrl,
                ReviewPlaces = row.GetValueOrDefault("review_places") ?? "",
            });
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
        RelevanceSet.Save(output, items);
        Console.WriteLine($"{items.Count} labelled notices written to {Path.GetFullPath(output)}"
            + (missing > 0 ? $" ({missing} not found in this database: left out)" : ""));
    }

    private static RelevanceLabel ParseLabel(string text, string id, RentalCategory rental) => text.Trim().ToLowerInvariant() switch
    {
        "good" => RelevanceLabel.Good,
        "bad" => RelevanceLabel.Bad,
        "usikker" => RelevanceLabel.Usikker,
        _ => throw new InvalidOperationException($"{id}: label for {rental} is \"{text}\", not good, bad or usikker."),
    };

    // A rental type as a column name: SiteHuts → "siteHuts".
    private static string Code(RentalCategory rental) => char.ToLowerInvariant(rental.ToString()[0]) + rental.ToString()[1..];

    // The review file's rows as column name → text (";" between columns, quotes around cells with ";" or quotes).
    private static List<Dictionary<string, string>> ReadCsv(string path)
    {
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        var header = SplitLine(lines[0]);
        return lines.Skip(1).Where(l => l.Trim() != "")
            .Select(l => header.Zip(SplitLine(l)).ToDictionary(p => p.First, p => p.Second))
            .ToList();
    }

    private static List<string> SplitLine(string line)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else cell.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ';') { cells.Add(cell.ToString()); cell.Clear(); }
            else cell.Append(c);
        }
        cells.Add(cell.ToString());
        return cells;
    }

    private static string? OptionValue(string[] args, string option)
    {
        var index = Array.IndexOf(args, option);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
