using System.Net.Http.Json;

namespace ProspectResearch.Core;

/// <summary>
/// Talks to Brønnøysund's Enhetsregisteret API and turns its answers into Company objects.
/// This is the only class that knows the API's web address and JSON format.
/// </summary>
public class BrregClient
{
    // "const" means this value never changes.
    private const string BaseUrl = "https://data.brreg.no/enhetsregisteret/api";

    // HttpClient is .NET's built-in way to call websites from code.
    private readonly HttpClient _http = new HttpClient();

    /// <summary>
    /// Searches for companies by name and returns the first match, or null if none was found.
    /// </summary>
    public async Task<Company?> SearchByNameAsync(string name)
    {
        // EscapeDataString makes spaces and ÆØÅ safe to put in a web address.
        var url = $"{BaseUrl}/enheter?navn={Uri.EscapeDataString(name)}&size=1";

        // Download the JSON and fill in our BrregSearchResponse classes from it.
        var response = await _http.GetFromJsonAsync<BrregSearchResponse>(url);

        // "?." means: only continue if the thing on the left is not null.
        var firstUnit = response?.Embedded?.Units.FirstOrDefault();
        if (firstUnit == null)
        {
            return null;
        }

        return ToCompany(firstUnit);
    }

    // Translates Brønnøysund's format into our own Company class.
    private static Company ToCompany(BrregUnit unit)
    {
        return new Company
        {
            OrgNumber = unit.OrgNumber,
            Name = unit.Name,
            // "??" means: if the left side is null, use the right side instead.
            EmployeeCount = unit.EmployeeCount ?? 0,
            IndustryCode = unit.IndustryCode?.Code ?? "",
            Address = FormatAddress(unit.BusinessAddress),
            Municipality = unit.BusinessAddress?.Municipality ?? ""
        };
    }

    // Joins the address parts into one line, e.g. "Peter Møllers vei 8, 0585 OSLO".
    private static string FormatAddress(BrregAddress? address)
    {
        if (address == null)
        {
            return "";
        }

        var street = string.Join(", ", address.Lines);
        return $"{street}, {address.PostalCode} {address.PostalPlace}";
    }
}
