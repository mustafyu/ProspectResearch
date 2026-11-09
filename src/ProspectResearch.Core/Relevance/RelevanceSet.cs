using System.Text.Json;
using System.Text.Json.Serialization;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;

namespace ProspectResearch.Core.Relevance;

/// <summary>A label from the quality review (docs/RELEVANCE_GUIDE.md): should a firm renting this type see the row?</summary>
public enum RelevanceLabel
{
    /// <summary>Should be shown.</summary>
    Good,

    /// <summary>Should be hidden.</summary>
    Bad,

    /// <summary>Can't tell from the text: should be shown, tagged "usikker".</summary>
    Usikker,
}

/// <summary>
/// One labelled notice in the test set: the facts the search judges it by (copied from the database when the
/// set was made, so the set stays fixed while the database changes), the owner-checked label per rental type,
/// and what the search did with it then. RelevanceEvaluator runs today's code on these facts.
/// </summary>
public record RelevanceItem
{
    /// <summary>"Doffin:2026-117171": the source and its notice ID.</summary>
    public required string Id { get; init; }

    public string AlsoOn { get; init; } = "";
    public required EventType Type { get; init; }
    public required string Title { get; init; }
    public string BuyerName { get; init; } = "";
    public string Winners { get; init; } = "";
    public string? CpvCodes { get; init; }
    public string? Description { get; init; }

    /// <summary>The source's own framework flag (TED), as saved on the event.</summary>
    public bool? IsFrameworkAgreement { get; init; }

    /// <summary>The (first) winner of a contract won, and what Brønnøysund said about it.</summary>
    public string? ContractorOrgNumber { get; init; }
    public bool ContractorFound { get; init; }
    public string? ContractorIndustryCode { get; init; }
    public bool ContractorBankrupt { get; init; }

    /// <summary>The kind-of-work AI check saved for the notice when the set was made (E7c), if any.</summary>
    public bool AiChecked { get; init; }
    public WorkKind? AiKind { get; init; }
    public string? AiQuote { get; init; }

    /// <summary>The labels, per rental type (owner-checked).</summary>
    public required Dictionary<RentalCategory, RelevanceLabel> Labels { get; init; }

    /// <summary>What the search did when the set was made ("shown", "hidden: …"), per rental type.</summary>
    public required Dictionary<RentalCategory, string> OutcomeWhenMade { get; init; }

    /// <summary>The labeller's one-line reason.</summary>
    public string Reason { get; init; } = "";

    public string Url { get; init; } = "";
    public string ReviewPlaces { get; init; } = "";

    /// <summary>
    /// False for a type whose row was hidden by distance or by the big-contractor setting when the set was made:
    /// that's not about the content, so it isn't counted.
    /// </summary>
    public bool CountsFor(RentalCategory rental) =>
        !OutcomeWhenMade.TryGetValue(rental, out var outcome)
        || !(outcome.Contains(nameof(FitReason.OutsideArea)) || outcome.Contains(nameof(FitReason.BigContractor)));
}

/// <summary>
/// The AI's answer about one notice of the test set (Q5), saved in a verdicts file next to the set
/// (relevance-verdicts-&lt;model&gt;.json, by the console's "check-relevance-set"), so evaluation runs are free
/// and give the same numbers every time. The same fields as a saved TenderCheck.
/// </summary>
/// <param name="Model">The model that answered.</param>
/// <param name="Kind">The kind of work, or null (couldn't tell, or no quote found in the text).</param>
/// <param name="Quote">The words it's based on (found in the text), or null.</param>
/// <param name="Verdicts">The verdicts as TenderCheck saves them: "lifts:yes,siteHuts:no,...".</param>
/// <param name="IsEquipmentHire">True if the AI says it's a tender to hire equipment.</param>
public record RelevanceVerdict(string Model, WorkKind? Kind, string? Quote, string? Verdicts, bool IsEquipmentHire);

/// <summary>
/// Reads and writes the test set (tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-set.json) and its
/// AI verdict files, as JSON with the enums as text so they're readable and diff well in git.
/// </summary>
public static class RelevanceSet
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // keep æ, ø, å readable
    };

    /// <summary>The set's items, from a file.</summary>
    public static List<RelevanceItem> Load(string path)
    {
        return JsonSerializer.Deserialize<List<RelevanceItem>>(File.ReadAllText(path), Options) ?? [];
    }

    /// <summary>Writes the set's items to a file.</summary>
    public static void Save(string path, IEnumerable<RelevanceItem> items)
    {
        File.WriteAllText(path, JsonSerializer.Serialize(items.ToList(), Options) + "\n");
    }

    /// <summary>The AI's verdicts for the set's notices, by notice ID ("Doffin:2026-117171").</summary>
    public static Dictionary<string, RelevanceVerdict> LoadVerdicts(string path)
    {
        return JsonSerializer.Deserialize<Dictionary<string, RelevanceVerdict>>(File.ReadAllText(path), Options) ?? [];
    }

    /// <summary>Writes the AI's verdicts for the set's notices.</summary>
    public static void SaveVerdicts(string path, IReadOnlyDictionary<string, RelevanceVerdict> verdicts)
    {
        File.WriteAllText(path, JsonSerializer.Serialize(verdicts, Options) + "\n");
    }

    /// <summary>
    /// Which half of the set a notice is in (Q7): "A" (for tuning) or "B" (held out, to check that a change also
    /// works on notices it wasn't tuned on). By the buyer's name, so the TED and Doffin copies of a notice land
    /// in the same half. Always the same for the same notice.
    /// </summary>
    public static string HalfOf(RelevanceItem item)
    {
        var buyer = new string(item.BuyerName.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(buyer));
        return hash[0] % 2 == 0 ? "A" : "B";
    }

    /// <summary>The options used for the set, also for a run's JSON (see RelevanceEvaluator).</summary>
    public static JsonSerializerOptions JsonOptions => Options;
}
