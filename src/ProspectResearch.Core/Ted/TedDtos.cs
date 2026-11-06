using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProspectResearch.Core.Ted;

// These classes mirror the JSON that TED's search API sends and receives (POST /v3/notices/search).
// [JsonPropertyName("...")] links each property to its name in the JSON.
// TedClient fills them; TedNoticeMapper turns a TedNotice into our own TriggerEvent.

/// <summary>What we ask TED: a search query, which fields to send back, and which page.</summary>
internal class TedSearchRequest
{
    [JsonPropertyName("query")]
    public string Query { get; set; } = "";

    [JsonPropertyName("fields")]
    public string[] Fields { get; set; } = [];

    [JsonPropertyName("limit")]
    public int Limit { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }
}

/// <summary>One page of search results.</summary>
public class TedSearchResponse
{
    [JsonPropertyName("notices")]
    public List<TedNotice> Notices { get; set; } = new();

    // How many notices match the whole search (all pages together).
    [JsonPropertyName("totalNoticeCount")]
    public int TotalNoticeCount { get; set; }
}

/// <summary>
/// One TED notice (a tender, an award, ...), with only the fields TedClient asks for.
/// TED sends many fields in different shapes depending on the notice: a plain text, a list (one value per
/// lot), or an object with one entry per language ({"eng": [...]}). Those fields are kept as a raw
/// JsonElement (a piece of JSON we read ourselves) and read with TedJson.Texts, so a shape we haven't seen
/// doesn't break the whole page. A field that's missing has ValueKind "Undefined".
/// </summary>
public class TedNotice
{
    // The notice's ID, e.g. "714650-2026". Also part of its web address.
    [JsonPropertyName("publication-number")]
    public string? PublicationNumber { get; set; }

    // "cn-standard" = a call for tenders, "can-standard" = a contract award, "pin-only" = early notice, ...
    [JsonPropertyName("notice-type")]
    public string? NoticeType { get; set; }

    // When TED published it, with a time zone: "2026-10-15+02:00".
    [JsonPropertyName("publication-date")]
    public string? PublicationDate { get; set; }

    // The procedure's title, per language. For Norwegian notices TED only has it in English.
    [JsonPropertyName("title-proc")]
    public JsonElement Title { get; set; }

    [JsonPropertyName("buyer-name")]
    public JsonElement BuyerName { get; set; }

    // The buyer's org number, in whatever format the buyer typed ("948 243 113").
    [JsonPropertyName("organisation-identifier-buyer")]
    public JsonElement BuyerIdentifier { get; set; }

    // The buyer's place code (NUTS), e.g. "NO081" = Oslo.
    [JsonPropertyName("buyer-country-sub")]
    public JsonElement BuyerPlaceCode { get; set; }

    // Where the work is done: place codes like "NO0A2", plus "NOR" (Norway) or "anyw" (anywhere).
    [JsonPropertyName("place-of-performance")]
    public JsonElement PlaceOfPerformance { get; set; }

    // The bid deadline, one per lot: "2026-11-20Z".
    [JsonPropertyName("deadline-receipt-tender-date-lot")]
    public JsonElement TenderDeadlines { get; set; }

    // Tenders: the buyer's estimate for the whole procedure, and its currency.
    [JsonPropertyName("estimated-value-proc")]
    public JsonElement EstimatedValue { get; set; }

    [JsonPropertyName("estimated-value-cur-proc")]
    public JsonElement EstimatedValueCurrency { get; set; }

    // Awards: the total value of the contracts awarded in this notice, and its currency.
    [JsonPropertyName("result-value-notice")]
    public JsonElement ResultValue { get; set; }

    [JsonPropertyName("result-value-cur-notice")]
    public JsonElement ResultValueCurrency { get; set; }

    // Tenders and awards: a total value TED fills in when the two above are missing.
    [JsonPropertyName("total-value")]
    public JsonElement TotalValue { get; set; }

    [JsonPropertyName("total-value-cur")]
    public JsonElement TotalValueCurrency { get; set; }

    // Awards: org numbers (any format) and names. Despite its name, "winner-identifier" has the org number of
    // every company that bid; "winner-name" only names the winners. So the two lists don't always line up
    // (see TedNoticeMapper.Winners, and TedAwardXml for the exact winners).
    [JsonPropertyName("winner-identifier")]
    public JsonElement WinnerIdentifiers { get; set; }

    [JsonPropertyName("winner-name")]
    public JsonElement WinnerNames { get; set; }

    // The procedure's main CPV code, e.g. ["45231300"] (E7b: the kind of work, see Relevance/TenderRules).
    [JsonPropertyName("main-classification-proc")]
    public JsonElement MainCpv { get; set; }

    // Every CPV code of the notice, main and additional, per lot (with repeats).
    [JsonPropertyName("classification-cpv")]
    public JsonElement CpvCodes { get; set; }

    // The procedure's description, per language ({"eng": "..."}; English for Norwegian notices).
    [JsonPropertyName("description-proc")]
    public JsonElement Description { get; set; }

    // Per lot: "none" (not a framework agreement), or a kind of framework agreement ("fa-wo-rc", "fa-mix", ...).
    [JsonPropertyName("framework-agreement-lot")]
    public JsonElement FrameworkLots { get; set; }
}

/// <summary>
/// Reads TED's raw JSON fields as plain texts, whatever their shape.
/// </summary>
internal static class TedJson
{
    /// <summary>
    /// All the texts in a field, in order, without empty ones: "a" → [a]; ["a", "b"] → [a, b];
    /// 25000000 → ["25000000"]; {"eng": ["a", "b"]} → [a, b]. For a per-language object only the first
    /// language is read, because TED repeats the same values in each language.
    /// </summary>
    public static List<string> Texts(JsonElement field)
    {
        var texts = new List<string>();
        Collect(field, texts);
        return texts;
    }

    /// <summary>The first text in a field, or null if it has none.</summary>
    public static string? First(JsonElement field)
    {
        return Texts(field).FirstOrDefault();
    }

    private static void Collect(JsonElement field, List<string> texts)
    {
        switch (field.ValueKind)
        {
            case JsonValueKind.String:
                var text = field.GetString()?.Trim();
                if (!string.IsNullOrEmpty(text))
                {
                    texts.Add(text);
                }
                break;

            case JsonValueKind.Number:
                // GetRawText gives the number exactly as TED wrote it, e.g. "25000000" or "1.5E7".
                texts.Add(field.GetRawText());
                break;

            case JsonValueKind.Array:
                foreach (var item in field.EnumerateArray())
                {
                    Collect(item, texts);
                }
                break;

            case JsonValueKind.Object:
                // Only the first language (see the summary above).
                foreach (var language in field.EnumerateObject())
                {
                    Collect(language.Value, texts);
                    break;
                }
                break;

            // Undefined (missing), null, true/false: nothing to read.
        }
    }
}
