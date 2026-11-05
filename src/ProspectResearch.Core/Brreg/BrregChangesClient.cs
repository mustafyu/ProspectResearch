using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using ProspectResearch.Core.Regions;

namespace ProspectResearch.Core.Brreg;

/// <summary>A contractor company that was newly registered in Enhetsregisteret.</summary>
public record NewContractor(
    string OrgNumber, string Name, string OrganisationForm, string IndustryCode, string IndustryDescription,
    string? MunicipalityNumber, string? CountyNumber, DateOnly RegisteredOn);

/// <summary>A company's current daglig leder (CEO): the name, and since when (Brønnøysund's "last changed").</summary>
public record CurrentLeader(string Name, DateOnly? Since);

/// <summary>An organisation whose roles changed, from Brønnøysund's role change feed.</summary>
public record RoleChange(string OrgNumber, DateTimeOffset Time);

/// <summary>
/// Reads what changes in Brønnøysund's Enhetsregisteret (E4): newly registered contractor companies, the
/// feed of organisations whose roles changed, and one company's current daglig leder. NewCompanyCollector
/// and LeaderWatcher use it. Brønnøysund is open (no key). Only names are read from the roles: never a
/// person's birth date, which Brønnøysund also sends.
/// </summary>
public class BrregChangesClient
{
    private const string BaseUrl = "https://data.brreg.no/enhetsregisteret/api";

    /// <summary>
    /// The company forms counted as "new companies": aksjeselskap, allmennaksjeselskap, ansvarlig selskap
    /// (ANS, DA). Left out (decided 2026-11-05): sole traders (ENK: one-person firms named after a person),
    /// bankruptcy estates (KBO: not new businesses) and foreign branches (NUF).
    /// </summary>
    public const string CompanyForms = "AS,ASA,ANS,DA";

    /// <summary>How many role changes to read per request (Brønnøysund's feed allows up to 500 here).</summary>
    public const int RoleChangePageSize = 500;

    private const int PageSize = 1000;
    private const int MaxPages = 10;

    private readonly HttpClient _http;

    /// <summary>Creates a client. The HttpClient is for tests (a pretend Brønnøysund); normally leave it out.</summary>
    public BrregChangesClient(HttpClient? http = null)
    {
        _http = http ?? BrregHttp.CreateClient();
    }

    /// <summary>
    /// Contractor companies (industry 41, 42 or 43, of the forms in CompanyForms, not bankrupt or being wound
    /// up) registered between two days, both included. About 40 a week in all of Norway.
    /// </summary>
    public async Task<List<NewContractor>> SearchNewContractorsAsync(DateOnly registeredFrom, DateOnly registeredTo)
    {
        var from = registeredFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var to = registeredTo.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var found = new List<NewContractor>();

        for (var page = 0; page < MaxPages; page++)
        {
            var url = $"{BaseUrl}/enheter?naeringskode=41,42,43&organisasjonsform={CompanyForms}"
                + $"&fraRegistreringsdatoEnhetsregisteret={from}&tilRegistreringsdatoEnhetsregisteret={to}"
                + $"&konkurs=false&underAvvikling=false&underTvangsavviklingEllerTvangsopplosning=false"
                + $"&size={PageSize}&page={page}";
            using var response = await BrregHttp.GetWithRetryAsync(_http, url);
            response.EnsureSuccessStatusCode();
            var answer = await response.Content.ReadFromJsonAsync<BrregSearchResponse>();

            foreach (var unit in answer?.Embedded?.Units ?? [])
            {
                if (unit.RegisteredOn is { } registeredOn && !string.IsNullOrEmpty(unit.OrgNumber))
                {
                    var municipality = unit.BusinessAddress?.MunicipalityNumber;
                    found.Add(new NewContractor(unit.OrgNumber, unit.Name, unit.OrganisationForm?.Code ?? "",
                        unit.IndustryCode?.Code ?? "", unit.IndustryCode?.Description ?? "",
                        municipality, Counties.OfMunicipality(municipality), registeredOn));
                }
            }

            // Brønnøysund numbers pages from 0; stop after the last one.
            if (answer?.Page == null || page + 1 >= answer.Page.TotalPages)
            {
                break;
            }
        }

        return found;
    }

    /// <summary>
    /// Up to RoleChangePageSize organisations whose roles changed after a time, oldest first. Ask again
    /// with the last one's time to read on; an empty list means everything is read.
    /// </summary>
    public async Task<List<RoleChange>> ReadRoleChangesAsync(DateTimeOffset after)
    {
        // Brønnøysund wants the time like "2026-11-04T01:30:20.305Z" (UTC, with milliseconds).
        var afterText = after.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        var url = $"{BaseUrl}/oppdateringer/roller?afterTime={afterText}&size={RoleChangePageSize}";
        using var response = await BrregHttp.GetWithRetryAsync(_http, url);
        response.EnsureSuccessStatusCode();
        var changes = await response.Content.ReadFromJsonAsync<List<BrregRoleChange>>() ?? [];

        return changes
            .Where(change => !string.IsNullOrEmpty(change.Data?.OrgNumber))
            .Select(change => new RoleChange(change.Data!.OrgNumber!, change.Time))
            .ToList();
    }

    /// <summary>
    /// The company's current daglig leder, or null if it has none (or Brønnøysund doesn't know the company).
    /// A daglig leder that is a company instead of a person also counts as none.
    /// </summary>
    public async Task<CurrentLeader?> GetCurrentLeaderAsync(string orgNumber)
    {
        using var response = await BrregHttp.GetWithRetryAsync(_http, $"{BaseUrl}/enheter/{Uri.EscapeDataString(orgNumber)}/roller");
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var roles = await response.Content.ReadFromJsonAsync<BrregRolesResponse>();

        foreach (var group in roles?.RoleGroups ?? [])
        {
            if (group.Type.Code != "DAGL")
            {
                continue;
            }

            var leader = group.Roles.FirstOrDefault(role =>
                role.Type.Code == "DAGL" && !role.Deregistered && role.Resigned != true && role.Person != null);
            if (leader != null)
            {
                return new CurrentLeader(PersonName(leader.Person!.Name), group.LastChanged);
            }
        }

        return null;
    }

    // "KARI" "" "NORDMANN" → "KARI NORDMANN" (Brønnøysund writes names in capitals; we keep them as they are).
    private static string PersonName(BrregPersonName name)
    {
        return string.Join(" ", new[] { name.FirstName, name.MiddleName, name.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)));
    }
}
