using System.Globalization;
using System.Text;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Relevance;
using ProspectResearch.Core.Review;

// No "namespace" line on purpose (see AdminCommands.cs).

/// <summary>
/// The "export-review" command: writes the quality review's rows (Core's ReviewSet; docs/RELEVANCE_GUIDE.md)
/// to a CSV file for labelling: every recent tender and contract won near seven depots (Oslo 30 km, Drammen
/// 50 km, Bergen, Stavanger, Tromsø, Ålesund, Kristiansand 30 km), the ones just outside the radius, and a
/// random national sample from the other counties. For each of the six rental types it says what the search
/// does today, and has an empty label column (good / bad / usikker) plus one reason column to fill in.
///   dotnet run --project src/ProspectResearch.Console -- export-review
///   dotnet run --project src/ProspectResearch.Console -- export-review --sample 100 --seed 1 --out output/review.csv
/// The file uses ";" between columns and UTF-8 with a BOM, so Excel opens it with the Norwegian letters right.
/// Add "--database &lt;path&gt;" for another database file. Reads only; changes nothing.
/// </summary>
public static class ExportReviewCommand
{
    // The review places (agreed 2026-11-09): big cities and a few smaller places, all of Norway's regions.
    private static readonly (string Name, string Address, int RadiusKm)[] Places =
    [
        ("Oslo", "Karl Johans gate 1, 0154 Oslo", 30),
        ("Drammen", "Bragernes torg 1, 3017 Drammen", 50),
        ("Bergen", "Bryggen 1, 5003 Bergen", 30),
        ("Stavanger", "Klubbgata 1, 4006 Stavanger", 30),
        ("Tromsø", "Storgata 1, 9008 Tromsø", 30),
        ("Ålesund", "Kongens gate 1, 6002 Ålesund", 30),
        ("Kristiansand", "Markens gate 1, 4611 Kristiansand", 30),
    ];

    public static async Task RunAsync(string[] args)
    {
        var databasePath = OptionValue(args, "--database");
        var output = OptionValue(args, "--out") ?? Path.Combine("output", $"review-{DateTime.Now:yyyy-MM-dd}.csv");
        if (!int.TryParse(OptionValue(args, "--sample") ?? "100", out var sample) || sample < 0
            || !int.TryParse(OptionValue(args, "--seed") ?? "1", out var seed))
        {
            Console.WriteLine("--sample and --seed take whole numbers, e.g. --sample 100 --seed 1.");
            return;
        }

        await new CompanyRepository(databasePath).MigrateDatabaseAsync();

        // Find each place's depot address with Kartverket.
        var kartverket = new KartverketClient();
        var places = new List<ReviewPlace>();
        foreach (var (name, address, radius) in Places)
        {
            if (await kartverket.FindAddressAsync(address) is not { } found)
            {
                Console.WriteLine($"Kartverket didn't find \"{address}\"; {name} is left out.");
                continue;
            }
            places.Add(new ReviewPlace(name, new Depot(found.Text, found.MunicipalityNumber, found.Point), radius));
        }

        var points = new MunicipalityPointStore(databasePath);
        var overview = new EventOverview(new EventStore(databasePath), new OrganisationStore(databasePath), points,
            new TenderCheckStore(databasePath));
        var today = DateOnly.FromDateTime(DateTime.Now);
        var rows = await new ReviewSet(overview, points).BuildAsync(places, sample, seed, today);

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
        await File.WriteAllTextAsync(output, ToCsv(rows), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        Console.WriteLine($"{rows.Count} notices ({rows.Count(r => r.Type == EventType.OpenTender)} tenders, "
            + $"{rows.Count(r => r.Type == EventType.ContractWon)} contracts won) written to {Path.GetFullPath(output)}");
        foreach (var group in rows.GroupBy(r => r.ReviewPlaces.Split("; ")[0]))
        {
            Console.WriteLine($"  {group.Key}: {group.Count()}");
        }
    }

    // The rows as CSV: the facts, then per rental type today's outcome and an empty label, then one reason.
    private static string ToCsv(List<ReviewRow> rows)
    {
        var rentals = Enum.GetValues<RentalCategory>();
        var header = new List<string>
        {
            "id", "also_on", "type", "title", "buyer", "winners", "value_nok", "date", "place", "km", "review_places",
            "cpv", "description", "work_today", "framework", "url",
        };
        header.AddRange(rentals.Select(r => $"today_{Code(r)}"));
        header.AddRange(rentals.Select(r => $"label_{Code(r)}"));
        header.Add("reason");

        var csv = new StringBuilder();
        csv.AppendLine(string.Join(";", header));
        foreach (var r in rows)
        {
            var cells = new List<string?>
            {
                r.Id, r.AlsoOn, r.Type == EventType.OpenTender ? "anbud" : "vant kontrakt", r.Title, r.Buyer, r.Winners,
                r.ValueNok?.ToString("0", CultureInfo.InvariantCulture), r.Date?.ToString("yyyy-MM-dd"), r.Place,
                r.DistanceKm?.ToString("0.0", CultureInfo.InvariantCulture), r.ReviewPlaces, r.CpvCodes, r.Description,
                r.Work, r.IsFrameworkAgreement ? "ja" : "", r.Url,
            };
            cells.AddRange(rentals.Select(rental => r.Outcomes[rental]));
            cells.AddRange(rentals.Select(_ => ""));
            cells.Add("");
            csv.AppendLine(string.Join(";", cells.Select(Cell)));
        }
        return csv.ToString();
    }

    // One CSV cell: in quotes when it holds ";", quotes or line breaks (quotes inside doubled).
    private static string Cell(string? value)
    {
        var text = (value ?? "").Replace("\r", " ").Replace("\n", " ");
        return text.Contains(';') || text.Contains('"') ? $"\"{text.Replace("\"", "\"\"")}\"" : text;
    }

    // A rental type as a column name: SiteHuts → "siteHuts".
    private static string Code(RentalCategory rental)
    {
        var name = rental.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    // The value after an option, e.g. "--sample 100" gives "100". Null if it isn't there.
    private static string? OptionValue(string[] args, string option)
    {
        var index = Array.IndexOf(args, option);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
