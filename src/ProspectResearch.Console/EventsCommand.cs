using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Regions;

// No "namespace" line on purpose (see AdminCommands.cs).

/// <summary>
/// The "events" command: lists the collected events in one county, so the data can be checked before the
/// website shows it. Open tenders first (earliest deadline first), then contracts won (newest first), with
/// the "Ny i området" tag and where each fact comes from, then contractors' job ads (one line per company),
/// new contractor companies and new daglig leder.
///   dotnet run --project src/ProspectResearch.Console -- events --county 15
///   dotnet run --project src/ProspectResearch.Console -- events --county 15 --days 60
///   dotnet run --project src/ProspectResearch.Console -- events --county 15 --rents lifts,scaffolding
/// --days: how far back (publication day), default 28. Add "--database &lt;path&gt;" for another database file.
/// --rents: show only what fits a rental firm in that county that rents these (the fit filter, Fit/FitFilter):
/// lifts, site-huts, scaffolding, dehumidifiers, toilets, lighting-towers. Big contractors are hidden then,
/// unless "--include-big" is added; what was hidden is counted at the end.
/// Run "collect" first: without it there are no events, and without its Brønnøysund step the counties from
/// buyers' addresses and the "Ny i området" tags are missing.
/// </summary>
public static class EventsCommand
{
    private const int DefaultDays = 28;

    // The --rents names → what the firm rents.
    private static readonly Dictionary<string, RentalCategory> RentalNames = new()
    {
        ["lifts"] = RentalCategory.Lifts,
        ["site-huts"] = RentalCategory.SiteHuts,
        ["scaffolding"] = RentalCategory.Scaffolding,
        ["dehumidifiers"] = RentalCategory.Dehumidifiers,
        ["toilets"] = RentalCategory.Toilets,
        ["lighting-towers"] = RentalCategory.LightingTowers,
    };

    public static async Task RunAsync(string[] args)
    {
        var county = OptionValue(args, "--county");
        if (Counties.NameOf(county) is not { } countyName)
        {
            Console.WriteLine("Give a county number with --county, e.g. \"events --county 15\". The counties:");
            foreach (var number in Counties.Numbers)
            {
                Console.WriteLine($"  {number}  {Counties.NameOf(number)}");
            }
            return;
        }

        var days = DefaultDays;
        if (OptionValue(args, "--days") is { } daysText && (!int.TryParse(daysText, out days) || days is < 1 or > 800))
        {
            Console.WriteLine("--days must be a whole number from 1 to 800.");
            return;
        }

        // --rents: the customer's setup for the fit filter (null = show everything).
        CustomerProfile? profile = null;
        if (OptionValue(args, "--rents") is { } rentsText)
        {
            var names = rentsText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var unknown = names.Where(name => !RentalNames.ContainsKey(name.ToLowerInvariant())).ToList();
            if (names.Length == 0 || unknown.Count > 0)
            {
                Console.WriteLine($"--rents takes these, separated by commas: {string.Join(", ", RentalNames.Keys)}.");
                return;
            }
            profile = new CustomerProfile
            {
                Rents = names.Select(name => RentalNames[name.ToLowerInvariant()]).ToHashSet(),
                Counties = new HashSet<string> { county! }, // "!": checked above (a known county)
                IncludeBigContractors = args.Contains("--include-big"),
            };
        }

        var databasePath = OptionValue(args, "--database");
        // Make sure the database has the latest tables and columns (a new version may have added some).
        await new ProspectResearch.Core.Data.CompanyRepository(databasePath).MigrateDatabaseAsync();
        var overview = new EventOverview(new EventStore(databasePath), new OrganisationStore(databasePath));
        var today = DateOnly.FromDateTime(DateTime.Now);
        var allRows = await overview.ListAsync(today.AddDays(-days), county);

        // The fit filter: keep what fits, count what doesn't (by reason).
        var results = allRows.Select(row => (Row: row, Fit: profile == null ? new FitResult(FitReason.Fits) : FitFilter.Check(row, profile))).ToList();
        var rows = results.Where(r => r.Fit.Fits).Select(r => r.Row).ToList();

        Console.WriteLine($"{countyName}: events published in the last {days} days"
            + (profile == null ? "" : $", that fit a firm renting {string.Join(", ", profile.Rents)}"));

        // Open tenders: the deadline hasn't passed (or isn't given), earliest deadline first.
        var tenders = rows
            .Where(r => r.Event.Type == EventType.OpenTender && (r.Event.Deadline == null || r.Event.Deadline >= today))
            .OrderBy(r => r.Event.Deadline ?? DateOnly.MaxValue)
            .ToList();
        Console.WriteLine();
        Console.WriteLine($"Open tenders ({tenders.Count}):");
        foreach (var row in tenders)
        {
            var deadline = row.Event.Deadline is { } d ? $"frist {d:yyyy-MM-dd}" : "frist ikke kjent";
            Console.WriteLine($"  {deadline}  {Shorten(row.Event.Title, 70)}");
            Console.WriteLine($"      {row.Event.BuyerName}{ValueText(row.Event.ValueNok)}{CountyNote(row)} · {row.Event.Source} {row.Event.PublishedOn:yyyy-MM-dd}");
        }

        // Contracts won: newest first; the "Ny i området" ones are marked.
        var awards = rows.Where(r => r.Event.Type == EventType.ContractWon).ToList();
        Console.WriteLine();
        Console.WriteLine($"Contracts won ({awards.Count}, of them Ny i området: {awards.Count(r => r.NewInAreaReason != null)}):");
        foreach (var row in awards)
        {
            var winner = row.Event.ContractorName ?? row.Contractor?.Name ?? "vinner ikke kjent";
            var orgNumber = row.Event.ContractorOrgNumber is { } number ? $" ({number})" : "";
            Console.WriteLine($"  {row.Event.PublishedOn:yyyy-MM-dd}  {winner}{orgNumber}");
            Console.WriteLine($"      {Shorten(row.Event.Title, 70)} · {row.Event.BuyerName}{ValueText(row.Event.ValueNok)}{CountyNote(row)} · {row.Event.Source}");
            if (row.NewInAreaReason != null)
            {
                Console.WriteLine($"      [Ny i området] {row.NewInAreaReason}");
            }
        }

        // Job ads: one line per company (several ads from one company are one lead), newest ad first.
        var jobAds = rows.Where(r => r.Event.Type == EventType.JobAd).ToList();
        var byCompany = jobAds
            .GroupBy(r => r.Event.ContractorOrgNumber ?? r.Event.ContractorName ?? "")
            .OrderByDescending(company => company.Max(r => r.Event.PublishedOn))
            .ToList();
        Console.WriteLine();
        Console.WriteLine($"Job ads from contractors ({jobAds.Count} ads from {byCompany.Count} companies):");
        foreach (var company in byCompany)
        {
            var newest = company.MaxBy(r => r.Event.PublishedOn)!.Event;
            var titles = string.Join(", ", company.Select(r => r.Event.Title).Distinct().Take(3));
            Console.WriteLine($"  {newest.PublishedOn:yyyy-MM-dd}  {newest.ContractorName} ({newest.ContractorOrgNumber}): {company.Count()} ad(s)");
            Console.WriteLine($"      {Shorten(titles, 80)} · NAV");
        }

        // New companies and new daglig leder (Brønnøysund): newest first.
        PrintBrregSection("New contractor companies", rows.Where(r => r.Event.Type == EventType.NewCompany));
        PrintBrregSection("New daglig leder at followed contractors", rows.Where(r => r.Event.Type == EventType.NewLeader));

        // What the fit filter hid, by reason (PRODUCT_DIRECTION.md: "how many big contractors were hidden").
        if (profile != null)
        {
            Console.WriteLine();
            Console.WriteLine("Hidden by the fit filter:");
            foreach (var reason in results.Where(r => !r.Fit.Fits).GroupBy(r => r.Fit.Reason))
            {
                var companies = reason.Select(r => r.Row.Event.ContractorOrgNumber).Distinct().Count();
                Console.WriteLine($"  {reason.Key}: {reason.Count()} events ({companies} companies)");
            }
        }

        var notLookedUp = awards.Count(r => r.Event.ContractorOrgNumber != null && r.Contractor == null);
        if (notLookedUp > 0)
        {
            Console.WriteLine();
            Console.WriteLine($"{notLookedUp} winners aren't looked up in Brønnøysund yet: run \"collect organisations\" for their tags.");
        }
    }

    // A list of Brønnøysund events (new companies or new leaders), newest first.
    private static void PrintBrregSection(string heading, IEnumerable<EventRow> section)
    {
        var rows = section.OrderByDescending(r => r.Event.PublishedOn).ToList();
        Console.WriteLine();
        Console.WriteLine($"{heading} ({rows.Count}):");
        foreach (var row in rows)
        {
            Console.WriteLine($"  {row.Event.PublishedOn:yyyy-MM-dd}  {row.Event.ContractorName} ({row.Event.ContractorOrgNumber})");
            Console.WriteLine($"      {row.Event.Title} · Brønnøysund");
        }
    }

    // ", NOK 12 M" or nothing.
    private static string ValueText(decimal? valueNok)
    {
        return valueNok is { } value ? $", {MoneyText.Format((long)value)}" : "";
    }

    // Says so when the county isn't from the notice but from the buyer's address.
    private static string CountyNote(EventRow row)
    {
        return row.CountyFromBuyer ? " (sted: oppdragsgivers adresse)" : "";
    }

    private static string Shorten(string text, int length)
    {
        return text.Length <= length ? text : text[..(length - 1)] + "…";
    }

    // The value after an option, e.g. "--county 15" gives "15". Null if it isn't there.
    private static string? OptionValue(string[] args, string option)
    {
        var index = Array.IndexOf(args, option);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
