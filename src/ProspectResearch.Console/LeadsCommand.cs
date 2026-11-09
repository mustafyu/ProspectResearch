using System.Globalization;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Leads;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Regions;
using ProspectResearch.Core.Relevance;

// No "namespace" line on purpose (see AdminCommands.cs).

/// <summary>
/// The "leads" command: runs the new search (Core's LeadSearch) for a rental firm and prints the list the
/// website will show ("Søkeresultat v2", PRODUCT_DIRECTION.md): one row per lead with the four columns
/// Firma / prosjekt · Hva skjedde · Hvor · Status, the risk flag and the sources, then what was hidden.
///   dotnet run --project src/ProspectResearch.Console -- leads --depot "Storgata 1, 6413 Molde" --radius 50 --rents scaffolding,lifts
///   dotnet run --project src/ProspectResearch.Console -- leads --depot "Storgata 1, 6413 Molde; Kongens gate 1, 7011 Trondheim" --radius county --rents toilets --include-big
/// --depot: one or more addresses, separated by ";" (found with Kartverket; check the address it prints).
/// --radius: km in a straight line (e.g. 15, 30, 50) or "county" (the whole county of each depot); default 50.
/// --rents: lifts, site-huts, scaffolding, dehumidifiers, toilets, lighting-towers. Add "--database &lt;path&gt;"
/// for another database file, "--include-openers" to also show job ads, new companies and new leaders (off by
/// default), and "--show-hidden" to also list the tenders and contracts hidden for their kind
/// of work (E7b). Run "collect" first. The texts are Norwegian, as on the website.
/// </summary>
public static class LeadsCommand
{
    private static readonly CultureInfo Norwegian = CultureInfo.GetCultureInfo("nb-NO");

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
        var depotTexts = (OptionValue(args, "--depot") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var radiusText = OptionValue(args, "--radius") ?? "50";
        int? radius = radiusText.Equals("county", StringComparison.OrdinalIgnoreCase) ? null : int.TryParse(radiusText, out var km) ? km : -1;
        var rents = (OptionValue(args, "--rents") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (rents.Any(name => !RentalNames.ContainsKey(name.ToLowerInvariant())))
        {
            Console.WriteLine($"--rents takes these, separated by commas: {string.Join(", ", RentalNames.Keys)}.");
            return;
        }

        // Find each depot address with Kartverket, and say what was found (it may pick a neighbouring address).
        var kartverket = new KartverketClient();
        var depots = new List<Depot>();
        foreach (var text in depotTexts)
        {
            if (await kartverket.FindAddressAsync(text) is not { } found)
            {
                Console.WriteLine($"Kartverket found no address for \"{text}\". Try e.g. \"Storgata 1, 6413 Molde\".");
                return;
            }
            Console.WriteLine($"Depot: {found.Text} ({found.MunicipalityName})");
            depots.Add(new Depot(found.Text, found.MunicipalityNumber, found.Point));
        }

        var profile = new CustomerProfile
        {
            Rents = rents.Select(name => RentalNames[name.ToLowerInvariant()]).ToHashSet(),
            Depots = depots,
            RadiusKm = radius,
            IncludeBigContractors = args.Contains("--include-big"),
            IncludeOpeners = args.Contains("--include-openers"),
        };
        if (profile.Validate() is { Count: > 0 } problems)
        {
            Console.WriteLine($"The setup isn't complete ({string.Join(", ", problems)}). Example: leads --depot \"Storgata 1, 6413 Molde\" --radius 50 --rents scaffolding,lifts");
            return;
        }

        var databasePath = OptionValue(args, "--database");
        // Make sure the database has the latest tables and columns (a new version may have added some).
        await new ProspectResearch.Core.Data.CompanyRepository(databasePath).MigrateDatabaseAsync();
        // The municipality points (for distances) are fetched once; the first time takes under a minute.
        var points = new MunicipalityPointStore(databasePath);
        if ((await points.GetAllAsync()).Count == 0)
        {
            Console.WriteLine("Fetching the municipality points from Kartverket (once, under a minute)...");
            await new MunicipalityPointUpdater(kartverket, points).UpdateAsync();
        }

        var search = new LeadSearch(new EventOverview(new EventStore(databasePath), new OrganisationStore(databasePath), points,
            new TenderCheckStore(databasePath)));
        var today = DateOnly.FromDateTime(DateTime.Now);
        var result = await search.SearchAsync(profile, today);

        var area = radius is { } r ? $"{r} km fra depot (luftlinje)" : "hele fylket rundt depot";
        Console.WriteLine($"{area} · utleie: {string.Join(", ", rents)} · {result.Leads.Count} leads ({today:yyyy-MM-dd})");
        Console.WriteLine($"{"Firma / prosjekt",-44} {"Hva skjedde",-16} {"Hvor",-22} {"Status",-22} Risiko");

        foreach (var group in result.Leads.GroupBy(lead => lead.Category))
        {
            Console.WriteLine();
            Console.WriteLine(Heading(group.Key));
            foreach (var lead in group)
            {
                PrintLead(lead);
            }
        }

        Console.WriteLine();
        Console.WriteLine("Skjult av filteret (siste 3 uker / åpne anbud):");
        foreach (var (reason, count) in result.Hidden.OrderBy(h => h.Key))
        {
            Console.WriteLine($"  {HiddenText(reason)}: {count.Events} hendelser ({count.Companies} firma)");
        }

        // "Vis skjulte": what the kind of work hid, with why.
        if (args.Contains("--show-hidden") && result.HiddenLeads.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("SKJULT FOR ARBEIDSTYPE:");
            foreach (var lead in result.HiddenLeads)
            {
                PrintLead(lead);
            }
        }
    }

    // One lead: the four columns on one line, then a few short lines with the other facts.
    private static void PrintLead(Lead lead)
    {
        var main = lead.Main;
        Console.WriteLine($"  {Shorten(lead.Name, 42),-42} {Tag(main.Type),-16} {Shorten(Place(main), 22),-22} {Shorten(Status(main), 22),-22} {Risk(lead.Risk)}");

        var details = new List<string>();
        if (main.Type is EventType.OpenTender or EventType.ContractWon && !string.IsNullOrEmpty(main.BuyerName))
        {
            details.Add($"oppdragsgiver {main.BuyerName}");
        }
        if (main.ValueNok is { } value)
        {
            // A framework agreement with several winners: the value is the whole agreement's.
            details.Add(main.WinnersOnNotice > 1
                ? $"{MoneyText.Format((long)value)} (hele avtalen, {main.WinnersOnNotice} leverandører)"
                : MoneyText.Format((long)value));
        }
        details.Add(PlaceDetail(main));
        details.Add("kilde: " + string.Join(" + ", main.Sources.Select(s => s.Source)));
        if (main.Work is { } work)
        {
            details.Add(WorkText(work));
        }
        Console.WriteLine($"      {string.Join(" · ", details)}");

        if (lead.Category != LeadCategory.OpenTender && main.Type == EventType.ContractWon && !string.IsNullOrEmpty(main.Title))
        {
            Console.WriteLine($"      {Shorten(main.Title, 90)}");
        }
        // A notice with several winners: who they are.
        if (lead.Winners.Count > 0)
        {
            var names = string.Join(", ", lead.Winners.Take(5)) + (lead.Winners.Count > 5 ? $" og {lead.Winners.Count - 5} til" : "");
            Console.WriteLine($"      {lead.Winners.Count} leverandører: {names}");
        }
        if (lead.Events.Select(e => e.NewInAreaReason).FirstOrDefault(r => r != null) is { } newInArea)
        {
            Console.WriteLine($"      [Ny i området] {newInArea}");
        }
        foreach (var other in lead.Events.Skip(1).Take(3))
        {
            Console.WriteLine($"      + {Tag(other.Type)}: {Shorten(other.Title, 60)} ({Status(other)})");
        }
        if (lead.Risk.Reason != null)
        {
            Console.WriteLine($"      risiko: {lead.Risk.Reason}");
        }
    }

    // The "Hvor" column: the municipality and km from the nearest depot, or the county.
    private static string Place(LeadEvent e) => e.PlaceName != null && e.DistanceKm is { } km
        ? $"{e.PlaceName} · {Math.Round(km):0} km"
        : e.PlaceBasis == WorkPlaceBasis.BuyersHeadOffice
            ? "sted ikke kjent"
            : Counties.NameOf(e.CountyNumber) ?? "sted ikke kjent";

    // Where the place comes from, and that distances are straight lines.
    private static string PlaceDetail(LeadEvent e) => e.PlaceBasis switch
    {
        WorkPlaceBasis.Source when e.DistanceKm != null => $"luftlinje fra depot {e.NearestDepot?.Name}",
        WorkPlaceBasis.Buyer => $"sted: oppdragsgivers kommune, luftlinje fra depot {e.NearestDepot?.Name}",
        WorkPlaceBasis.Company => $"sted: firmaets adresse, luftlinje fra depot {e.NearestDepot?.Name}",
        WorkPlaceBasis.County => $"sted: Oslo (fylke og kommune), luftlinje fra depot {e.NearestDepot?.Name}",
        WorkPlaceBasis.BuyersHeadOffice => $"sted ikke kjent: kunngjøringen nevner bare fylket der oppdragsgiver har hovedkontor ({Counties.NameOf(e.CountyNumber)})",
        _ => e.CountyFromBuyer ? "fylke: oppdragsgivers adresse, avstand ikke kjent" : "avstand ikke kjent",
    };

    private static string Heading(LeadCategory category) => category switch
    {
        LeadCategory.OpenTender => "ÅPNE ANBUD (frist først)",
        LeadCategory.ContractWon => "VANT KONTRAKT (nyeste først)",
        LeadCategory.ApprovedProject => "GODKJENTE PROSJEKTER",
        _ => "STILLINGER, NYE FIRMA OG NYE LEDERE (nyeste først)",
    };

    // The "Hva skjedde" tag (PRODUCT_DIRECTION.md "Results UI").
    private static string Tag(EventType type) => type switch
    {
        EventType.OpenTender => "Åpent anbud",
        EventType.ContractWon => "Vant kontrakt",
        EventType.ApprovedProject => "Godkjent prosjekt",
        EventType.JobAd => "Lyser ut stilling",
        EventType.NewLeader => "Ny leder",
        EventType.NewCompany => "Ny bedrift",
        _ => type.ToString(),
    };

    // The "Status" column: a fact with a date, never an instruction.
    private static string Status(LeadEvent e) => e.Type switch
    {
        EventType.OpenTender => e.Deadline is { } d ? $"Anbudsfrist {Day(d)}" : "Frist ikke kjent",
        EventType.ContractWon => $"Tildelt {Day(e.PublishedOn)}",
        EventType.JobAd => e.Deadline is { } d ? $"Søknadsfrist {Day(d)}" : $"Publisert {Day(e.PublishedOn)}",
        EventType.NewLeader => $"Fra {Day(e.PublishedOn)}",
        EventType.NewCompany => $"Registrert {Day(e.PublishedOn)}",
        _ => Day(e.PublishedOn),
    };

    private static string Risk(RiskFlag risk) => risk.Level switch
    {
        RiskLevel.Green => "grønn",
        RiskLevel.Yellow => "gul",
        RiskLevel.Red => "rød",
        _ => "–",
    };

    // The kind of work and why, e.g. "arbeid: bredbånd/tele (tittel: «bredbånd»)", plus [Rammeavtale].
    private static string WorkText(TenderClass work)
    {
        var kind = work.Kind switch
        {
            WorkKind.Building => "bygg",
            WorkKind.Renovation => "rehabilitering/innvendig",
            WorkKind.CivilWorks => "anlegg",
            WorkKind.Demolition => "riving",
            WorkKind.ElectricalLighting => "elektro/belysning",
            WorkKind.Telecom => "bredbånd/tele",
            WorkKind.Services => "drift/tjenester",
            WorkKind.ElevatorWork => "heisarbeid",
            WorkKind.SubsidyCompetition => "tilskuddskonkurranse",
            WorkKind.SupplyOrConsultancy => "leveranse/rådgivning",
            WorkKind.RoadOperation => "driftskontrakt for vei",
            WorkKind.EquipmentHire => "leie av utstyr",
            _ => "uklart",
        };
        var basis = work.Basis switch
        {
            WorkKindBasis.Title => $" (tittel: «{work.BasisValue}»)",
            WorkKindBasis.Cpv => $" (CPV {work.BasisValue})",
            WorkKindBasis.Description => $" (beskrivelse: «{work.BasisValue}»)",
            WorkKindBasis.Ai => $" (AI: «{work.BasisValue}»)",
            _ => "",
        };
        return $"arbeid: {kind}{basis}" + (work.IsFrameworkAgreement ? " · [Rammeavtale]" : "")
            + (work.IsEquipmentHire ? " · [Leie av utstyr]" : "");
    }

    private static string HiddenText(FitReason reason) => reason switch
    {
        FitReason.WorkKindNotRented => "arbeidstype dere ikke leier ut til (vis med --show-hidden)",
        FitReason.JobNotOnSite => "stillinger som ikke er på byggeplass (kontor, salg ...)",
        FitReason.OpenersOff => "stillingsannonser, nye firma og nye ledere (vis med --include-openers)",
        FitReason.OutsideArea => "utenfor området",
        FitReason.PlaceUnknown => "sted ikke kjent",
        FitReason.Bankrupt => "konkurs eller under avvikling",
        FitReason.BigContractor => "store entreprenører (vis med --include-big)",
        FitReason.WorkNotRented => "arbeid som ikke bruker det du leier ut",
        _ => reason.ToString(),
    };

    // 10. nov.
    private static string Day(DateOnly day) => day.ToString("d. MMM", Norwegian);

    private static string Shorten(string text, int length) => text.Length <= length ? text : text[..(length - 1)] + "…";

    private static string? OptionValue(string[] args, string option)
    {
        var index = Array.IndexOf(args, option);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
