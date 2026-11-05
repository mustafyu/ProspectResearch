using System.Net.Http.Json;
using System.Text.Json.Serialization;
using ProspectResearch.Core.Http;

namespace ProspectResearch.Core.Geo;

/// <summary>A municipality: its 4-digit number and name.</summary>
public record MunicipalityName(string Number, string Name);

/// <summary>An address Kartverket found, with where it is: e.g. a rental firm's depot.</summary>
public record FoundAddress(string Text, string MunicipalityNumber, string MunicipalityName, GeoPoint Point);

/// <summary>
/// Talks to Kartverket's open map services (ws.geonorge.no, no key): every municipality and a point inside
/// each one (kommuneinfo), and address search (adresser) for the rental firms' depots. Used to work out
/// straight-line distances (Fit/DeliveryArea, "Ny i området"). This is the only class that knows their
/// addresses and JSON.
/// </summary>
public class KartverketClient
{
    private const string MunicipalitiesUrl = "https://ws.geonorge.no/kommuneinfo/v1/kommuner";
    private const string AddressSearchUrl = "https://ws.geonorge.no/adresser/v1/sok";

    private readonly HttpClient _http;

    /// <summary>Creates a client. The HttpClient is for tests (a pretend Kartverket); normally leave it out.</summary>
    public KartverketClient(HttpClient? http = null)
    {
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    }

    /// <summary>Every municipality in Norway (about 357), with number and Norwegian name.</summary>
    public async Task<List<MunicipalityName>> ListMunicipalitiesAsync(CancellationToken cancellationToken = default)
    {
        using var response = await RetryingRequests.SendAsync(_http, () => new HttpRequestMessage(HttpMethod.Get, MunicipalitiesUrl), "Kartverket", cancellationToken);
        var list = await response.Content.ReadFromJsonAsync<List<KartverketMunicipality>>(cancellationToken) ?? [];
        return list
            .Where(m => !string.IsNullOrEmpty(m.Number))
            .Select(m => new MunicipalityName(m.Number!, m.NameNorwegian ?? m.Name ?? m.Number!))
            .ToList();
    }

    /// <summary>
    /// A point inside the municipality (Kartverket's "punktIOmrade": always inside, not always the middle).
    /// Null if Kartverket doesn't know the number.
    /// </summary>
    public async Task<GeoPoint?> GetMunicipalityPointAsync(string municipalityNumber, CancellationToken cancellationToken = default)
    {
        var url = $"{MunicipalitiesUrl}/{Uri.EscapeDataString(municipalityNumber)}";
        try
        {
            using var response = await RetryingRequests.SendAsync(_http, () => new HttpRequestMessage(HttpMethod.Get, url), "Kartverket", cancellationToken);
            var municipality = await response.Content.ReadFromJsonAsync<KartverketMunicipality>(cancellationToken);
            // GeoJSON writes a point as [longitude, latitude]: the other way round from how we say it.
            return municipality?.Point?.Coordinates is [var longitude, var latitude, ..] ? new GeoPoint(latitude, longitude) : null;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    /// <summary>
    /// The address that best matches what the user typed, e.g. "Storgata 1, 6413 Molde": first an exact search,
    /// then a forgiving one (it allows small typos, but can then pick a neighbouring address, so show the user
    /// which address was found). Null if nothing matches.
    /// </summary>
    public async Task<FoundAddress?> FindAddressAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        foreach (var fuzzy in new[] { "false", "true" })
        {
            var url = $"{AddressSearchUrl}?sok={Uri.EscapeDataString(text.Trim())}&fuzzy={fuzzy}&treffPerSide=1";
            using var response = await RetryingRequests.SendAsync(_http, () => new HttpRequestMessage(HttpMethod.Get, url), "Kartverket", cancellationToken);
            var answer = await response.Content.ReadFromJsonAsync<KartverketAddressAnswer>(cancellationToken);
            if (answer?.Addresses?.FirstOrDefault() is { Point: { } point, MunicipalityNumber: { } number } hit)
            {
                var place = string.Join(" ", new[] { hit.PostalCode, hit.PostalPlace }.Where(p => !string.IsNullOrEmpty(p)));
                return new FoundAddress($"{hit.Text}, {place}".Trim(' ', ','), number, hit.MunicipalityName ?? "", new GeoPoint(point.Latitude, point.Longitude));
            }
        }

        return null;
    }

    // ---- Kartverket's JSON (only the fields we read) ----

    private class KartverketMunicipality
    {
        [JsonPropertyName("kommunenummer")] public string? Number { get; set; }
        [JsonPropertyName("kommunenavn")] public string? Name { get; set; }
        [JsonPropertyName("kommunenavnNorsk")] public string? NameNorwegian { get; set; }
        [JsonPropertyName("punktIOmrade")] public KartverketGeoJsonPoint? Point { get; set; }
    }

    private class KartverketGeoJsonPoint
    {
        [JsonPropertyName("coordinates")] public double[]? Coordinates { get; set; }
    }

    private class KartverketAddressAnswer
    {
        [JsonPropertyName("adresser")] public List<KartverketAddress>? Addresses { get; set; }
    }

    private class KartverketAddress
    {
        [JsonPropertyName("adressetekst")] public string? Text { get; set; }
        [JsonPropertyName("postnummer")] public string? PostalCode { get; set; }
        [JsonPropertyName("poststed")] public string? PostalPlace { get; set; }
        [JsonPropertyName("kommunenummer")] public string? MunicipalityNumber { get; set; }
        [JsonPropertyName("kommunenavn")] public string? MunicipalityName { get; set; }
        [JsonPropertyName("representasjonspunkt")] public KartverketLatLon? Point { get; set; }
    }

    private class KartverketLatLon
    {
        [JsonPropertyName("lat")] public double Latitude { get; set; }
        [JsonPropertyName("lon")] public double Longitude { get; set; }
    }
}
