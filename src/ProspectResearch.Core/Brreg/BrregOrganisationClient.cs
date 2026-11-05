using System.Net;
using System.Net.Http.Json;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Regions;

namespace ProspectResearch.Core.Brreg;

/// <summary>
/// Looks up one organisation from our events (an award winner or a buyer) in Brønnøysund's Enhetsregisteret
/// and turns it into an Organisation: name, kind, industry, where it's registered, bankrupt or not, and for
/// contractors the counties of its sub-units (branches), which the "Ny i området" rule needs, and the latest
/// revenue (Regnskapsregisteret), which the "big contractor" rule needs.
/// OrganisationUpdater calls it for every org number in the events. Brønnøysund is open (no key).
/// Separate from BrregClient (contact person and company search, kept for the side panel's contact section, U3)
/// so each class has one job.
/// </summary>
public class BrregOrganisationClient
{
    private const string BaseUrl = "https://data.brreg.no/enhetsregisteret/api";

    // Sub-units are read 1,000 at a time; even the biggest contractors have fewer than that, but we page to be sure.
    private const int SubUnitPageSize = 1000;

    // A safety stop for the paging (10 pages = 10,000 sub-units, Brønnøysund's own limit per search).
    private const int MaxSubUnitPages = 10;

    private readonly HttpClient _http;
    private readonly BrregAccountsClient _accounts;

    /// <summary>Creates a client. The HttpClient is for tests (a pretend Brønnøysund); normally leave it out.</summary>
    public BrregOrganisationClient(HttpClient? http = null)
    {
        _http = http ?? BrregHttp.CreateClient();
        _accounts = new BrregAccountsClient(_http);
    }

    /// <summary>
    /// What Brønnøysund has about an org number. Tries it as a main unit (enhet) first, then as a sub-unit
    /// (underenhet), because notices sometimes give a branch's number. If it's neither, the result has
    /// Found = false. Throws HttpRequestException if Brønnøysund can't be reached (after retries).
    /// FetchedAt is left for the caller to set.
    /// </summary>
    public async Task<Organisation> GetAsync(string orgNumber)
    {
        var unit = await GetUnitAsync($"{BaseUrl}/enheter/{Uri.EscapeDataString(orgNumber)}");
        if (unit != null)
        {
            var organisation = FromUnit(orgNumber, unit, unit.BusinessAddress, isSubUnit: false);
            if (organisation.IsContractor)
            {
                var branches = await SubUnitMunicipalitiesAsync(orgNumber);
                organisation.SubUnitMunicipalities = string.Join(",", branches);
                organisation.SubUnitCounties = string.Join(",", branches.Select(Counties.OfMunicipality).OfType<string>().Distinct().Order());

                // The latest accounts: revenue for the "big contractor" rule (Fit/BigContractors), profit and
                // last year's revenue for the risk flag (Leads/RiskRule). If the accounts
                // register fails or sends something odd, the revenue just stays unknown: the company's other
                // facts are still right, and the weekly refresh tries again.
                try
                {
                    var accounts = await _accounts.GetLatestAccountsAsync(orgNumber);
                    organisation.RevenueNok = accounts?.Revenue;
                    organisation.RevenueYear = accounts == null ? null : accounts.Year;
                    organisation.ProfitNok = accounts?.Profit;
                    organisation.PreviousRevenueNok = accounts?.PreviousRevenue;
                }
                catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException)
                {
                    organisation.RevenueNok = null; // the other account numbers stay null too
                }
            }
            return organisation;
        }

        var subUnit = await GetUnitAsync($"{BaseUrl}/underenheter/{Uri.EscapeDataString(orgNumber)}");
        if (subUnit != null)
        {
            return FromUnit(orgNumber, subUnit, subUnit.LocationAddress, isSubUnit: true);
        }

        return new Organisation { OrgNumber = orgNumber, Found = false };
    }

    // One unit, or null if Brønnøysund doesn't have it (404 "not found", or 410 "gone" for a deleted unit).
    private async Task<BrregUnit?> GetUnitAsync(string url)
    {
        using var response = await BrregHttp.GetWithRetryAsync(_http, url);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            return null;
        }

        response.EnsureSuccessStatusCode(); // any other error (after retries) becomes an exception
        return await response.Content.ReadFromJsonAsync<BrregUnit>();
    }

    // The municipalities of all of a company's sub-units, sorted, each once: e.g. ["1506", "4601"].
    private async Task<List<string>> SubUnitMunicipalitiesAsync(string orgNumber)
    {
        var municipalities = new SortedSet<string>(); // a SortedSet keeps each value once, in order
        for (var page = 0; page < MaxSubUnitPages; page++)
        {
            var url = $"{BaseUrl}/underenheter?overordnetEnhet={Uri.EscapeDataString(orgNumber)}&size={SubUnitPageSize}&page={page}";
            using var response = await BrregHttp.GetWithRetryAsync(_http, url);
            response.EnsureSuccessStatusCode();
            var answer = await response.Content.ReadFromJsonAsync<BrregSubUnitsResponse>();

            foreach (var subUnit in answer?.Embedded?.SubUnits ?? [])
            {
                // Only branches in Norway's counties (not Svalbard or abroad).
                if (subUnit.LocationAddress?.MunicipalityNumber is { } municipality && Counties.OfMunicipality(municipality) != null)
                {
                    municipalities.Add(municipality);
                }
            }

            // Brønnøysund numbers pages from 0; stop after the last one.
            if (answer?.Page == null || page + 1 >= answer.Page.TotalPages)
            {
                break;
            }
        }

        return municipalities.ToList();
    }

    // Brønnøysund's format → our Organisation. "address" is the business address of a main unit, or the
    // location of a sub-unit.
    private static Organisation FromUnit(string orgNumber, BrregUnit unit, BrregAddress? address, bool isSubUnit)
    {
        return new Organisation
        {
            OrgNumber = orgNumber,
            Found = true,
            IsSubUnit = isSubUnit,
            ParentOrgNumber = isSubUnit ? unit.ParentOrgNumber : null,
            Name = string.IsNullOrWhiteSpace(unit.Name) ? null : unit.Name,
            OrganisationForm = unit.OrganisationForm?.Code,
            IndustryCode = string.IsNullOrWhiteSpace(unit.IndustryCode?.Code) ? null : unit.IndustryCode.Code,
            MunicipalityNumber = address?.MunicipalityNumber,
            MunicipalityName = string.IsNullOrWhiteSpace(address?.Municipality) ? null : address.Municipality,
            CountyNumber = Counties.OfMunicipality(address?.MunicipalityNumber),
            EmployeeCount = unit.EmployeeCount,
            IsBankrupt = unit.IsBankrupt,
            IsBeingWoundUp = unit.IsBeingWoundUp || unit.IsBeingWoundUpByForce,
        };
    }
}
