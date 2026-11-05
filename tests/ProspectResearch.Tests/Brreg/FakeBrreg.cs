using System.Net;
using System.Text;

namespace ProspectResearch.Tests.Brreg;

/// <summary>
/// A pretend Brønnøysund for tests: answers from a list of addresses → JSON set up by the test, and
/// 404 "not found" for everything else. ": HttpMessageHandler" builds on the class that HttpClient sends
/// every request through, so BrregOrganisationClient can't tell the difference. It writes down every
/// address asked for. The JSON uses Brønnøysund's own field names, with made-up companies.
/// </summary>
internal class FakeBrreg : HttpMessageHandler
{
    private readonly Dictionary<string, string> _answers = new();

    /// <summary>Every address asked for (path and query, e.g. "/enhetsregisteret/api/enheter/914366240").</summary>
    public List<string> Requests { get; } = [];

    /// <summary>Answers this address (path and query, without "https://data.brreg.no") with this JSON.</summary>
    public FakeBrreg Answer(string pathAndQuery, string json)
    {
        _answers[pathAndQuery] = json;
        return this; // so a test can chain .Answer(...).Answer(...)
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var pathAndQuery = request.RequestUri!.PathAndQuery;
        Requests.Add(pathAndQuery);
        var response = _answers.TryGetValue(pathAndQuery, out var json)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") }
            : new HttpResponseMessage(HttpStatusCode.NotFound);
        return Task.FromResult(response);
    }

    /// <summary>A main unit (enhet) as Brønnøysund sends it, with only the fields we read.</summary>
    // "$$$" lets the JSON contain "{" and "}}" as plain text; {{{name}}} puts a value in.
    public static string Unit(string orgNumber, string name, string form, string industryCode, string municipalityNumber,
        string municipalityName, bool bankrupt = false)
    {
        var konkurs = bankrupt ? "true" : "false";
        return $$$"""
            {"organisasjonsnummer": "{{{orgNumber}}}", "navn": "{{{name}}}",
             "organisasjonsform": {"kode": "{{{form}}}", "beskrivelse": "..."},
             "naeringskode1": {"kode": "{{{industryCode}}}", "beskrivelse": "..."},
             "antallAnsatte": 25, "konkurs": {{{konkurs}}}, "underAvvikling": false,
             "underTvangsavviklingEllerTvangsopplosning": false,
             "forretningsadresse": {"kommune": "{{{municipalityName}}}", "kommunenummer": "{{{municipalityNumber}}}"}}
            """;
    }

    /// <summary>A sub-unit (underenhet, a branch) as Brønnøysund sends it, with only the fields we read.</summary>
    public static string SubUnit(string orgNumber, string name, string parentOrgNumber, string industryCode,
        string municipalityNumber, string municipalityName)
    {
        return $$$"""
            {"organisasjonsnummer": "{{{orgNumber}}}", "navn": "{{{name}}}", "overordnetEnhet": "{{{parentOrgNumber}}}",
             "naeringskode1": {"kode": "{{{industryCode}}}"},
             "beliggenhetsadresse": {"kommune": "{{{municipalityName}}}", "kommunenummer": "{{{municipalityNumber}}}"}}
            """;
    }

    /// <summary>
    /// A company's roles (/enheter/{n}/roller) with one daglig leder, as Brønnøysund sends them (with a birth
    /// date, which our code must never read). Made-up names.
    /// </summary>
    public static string Roles(string firstName, string lastName, string lastChanged)
    {
        return $$$"""
            {"rollegrupper": [
              {"type": {"kode": "DAGL", "beskrivelse": "Daglig leder"}, "sistEndret": "{{{lastChanged}}}",
               "roller": [{"type": {"kode": "DAGL", "beskrivelse": "Daglig leder"}, "avregistrert": false,
                           "person": {"fodselsdato": "1980-01-01", "navn": {"fornavn": "{{{firstName}}}", "etternavn": "{{{lastName}}}" } } }]},
              {"type": {"kode": "STYR", "beskrivelse": "Styre"}, "sistEndret": "2020-01-01", "roller": []}
            ]}
            """;
    }

    /// <summary>One page of the role change feed: these org numbers, changed at these times (oldest first).</summary>
    public static string RoleChanges(params (string OrgNumber, string Time)[] changes)
    {
        var items = changes.Select((c, i) => $$$"""{"id": "{{{i + 1}}}", "time": "{{{c.Time}}}", "data": {"organisasjonsnummer": "{{{c.OrgNumber}}}"}, "type": "no.brreg.enhetsregisteret.rolle.oppdatert"}""");
        return "[" + string.Join(",", items) + "]";
    }

    /// <summary>A page of a company's sub-units (underenheter), each in one municipality.</summary>
    public static string SubUnitPage(int pageNumber, int totalPages, params string[] municipalityNumbers)
    {
        var units = string.Join(",", municipalityNumbers.Select(m => $$$"""{"beliggenhetsadresse": {"kommunenummer": "{{{m}}}"}}"""));
        return $$$"""{"_embedded": {"underenheter": [{{{units}}}]}, "page": {"number": {{{pageNumber}}}, "totalPages": {{{totalPages}}} }}""";
    }
}
