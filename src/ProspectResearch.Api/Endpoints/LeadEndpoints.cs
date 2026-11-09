using ProspectResearch.Api.Contracts;
using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Leads;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Regions;

namespace ProspectResearch.Api.Endpoints;

/// <summary>
/// The new search (E6c): POST /api/leads. Logged-in users send their setup (what they rent, depot addresses,
/// radius, big contractors on/off) and get the leads back at once: the search only reads the events the
/// collector already stored (Core's LeadSearch), so it takes well under a second and costs nothing. The answer
/// also says when each collection step last ran (CollectorRunStore), so the page can show how fresh the data is.
/// Errors come as problem details with codes the website translates:
/// 400 "unknownRental", "noRentals", "noDepots", "tooManyDepots", "depotNotFound", "depotOutsideCounties",
/// "badRadius"; 503 "mapServiceDown" (Kartverket can't be reached to find a depot).
/// </summary>
public static class LeadEndpoints
{
    /// <summary>The most depots one search may have (each is one request to Kartverket).</summary>
    public const int MaxDepots = 5;

    // "this IEndpointRouteBuilder app" makes this an extension method: Program.cs calls app.MapLeadEndpoints().
    public static void MapLeadEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/leads", SearchAsync).RequireAuthorization();
    }

    private static async Task<IResult> SearchAsync(LeadSearchRequest request, KartverketClient kartverket, LeadSearch search,
        CollectorRunStore runs, CancellationToken cancellationToken)
    {
        // What they rent: the website sends the RentalCategory names in camelCase ("siteHuts").
        var rents = new HashSet<RentalCategory>();
        foreach (var name in request.Rents ?? [])
        {
            if (!Enum.TryParse<RentalCategory>(name, ignoreCase: true, out var category) || !Enum.IsDefined(category))
            {
                return ProblemResults.WithCodes(400, $"Unknown rental: {name}", ["unknownRental"]);
            }
            rents.Add(category);
        }

        var addresses = (request.Depots ?? []).Select(a => a?.Trim() ?? "").Where(a => a != "").Distinct().ToList();
        if (addresses.Count > MaxDepots)
        {
            return ProblemResults.WithCodes(400, $"At most {MaxDepots} depots.", ["tooManyDepots"]);
        }

        // Find each depot with Kartverket.
        var found = new List<FoundAddress>();
        try
        {
            foreach (var address in addresses)
            {
                if (await kartverket.FindAddressAsync(address, cancellationToken) is not { } match)
                {
                    return ProblemResults.WithCodes(400, $"No address found for \"{address}\".", ["depotNotFound"]);
                }
                found.Add(match);
            }
        }
        catch (HttpRequestException)
        {
            return ProblemResults.WithCodes(503, "Kartverket can't be reached to find the depot.", ["mapServiceDown"]);
        }

        var profile = new CustomerProfile
        {
            Rents = rents,
            Depots = found.Select(f => new Depot(f.Text, f.MunicipalityNumber, f.Point)).ToList(),
            RadiusKm = request.RadiusKm,
            IncludeBigContractors = request.IncludeBigContractors,
            IncludeOpeners = request.IncludeOpeners,
        };
        if (profile.Validate() is { Count: > 0 } problems)
        {
            return ProblemResults.WithCodes(400, "The setup isn't complete.", problems);
        }

        var today = CollectionPlan.TodayInNorway(TimeProvider.System);
        var result = await search.SearchAsync(profile, today);
        var collection = await runs.ListAsync();

        return Results.Ok(new LeadSearchResponse(
            today,
            found.Select(f => new DepotDto(f.Text, NewInAreaRule.Town(f.MunicipalityName))).ToList(),
            result.Leads.Select(ToDto).ToList(),
            result.Hidden.OrderBy(h => h.Key).Select(h => new HiddenDto(Code(h.Key), h.Value.Events, h.Value.Companies)).ToList(),
            result.HiddenLeads.Select(ToDto).ToList(),
            collection.Select(r => new CollectorRunDto(r.Step, r.SucceededAt, r.IsRunning, r.LastRunFailed)).ToList()));
    }

    private static LeadDto ToDto(Lead lead)
    {
        return new LeadDto(Code(lead.Category), lead.Name, lead.OrgNumber, new RiskDto(Code(lead.Risk.Level), lead.Risk.Reason),
            lead.Events.Select(ToDto).ToList(), lead.Winners.ToList());
    }

    private static LeadEventDto ToDto(LeadEvent e)
    {
        return new LeadEventDto(
            Code(e.Type), e.Title, e.PublishedOn, e.Deadline, e.ValueNok, e.WinnersOnNotice, e.BuyerName,
            Counties.NameOf(e.CountyNumber), e.PlaceName, Code(e.PlaceBasis),
            e.DistanceKm is { } km ? Math.Round(km, 1) : null, e.NearestDepot?.Name, e.NewInAreaReason,
            e.Work is { } work
                ? new WorkDto(Code(work.Kind), Code(work.Basis), work.BasisValue, work.IsFrameworkAgreement, work.IsEquipmentHire,
                    TenderFit.DecidedByAi(work), work.Ai?.Quote)
                : null,
            e.IsUnsure,
            e.Sources.Select(s => new SourceDto(s.Source, s.Url)).ToList());
    }

    // An enum value as the camelCase code the website translates: OpenTender → "openTender".
    private static string Code(Enum value)
    {
        var text = value.ToString();
        return char.ToLowerInvariant(text[0]) + text[1..];
    }
}
