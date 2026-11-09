using System.Security.Cryptography;
using System.Text;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;

namespace ProspectResearch.Core.Relevance;

/// <summary>
/// The AI's answer about one tender or award notice (E7c, Q5): one row in the "TenderChecks" table, per source
/// and notice ID (an award with three winners is one notice, checked once). It holds the kind of work (used
/// when the rules say Unclear) and, since version 3, a verdict per rental type (used unless a hard rule
/// decides; see Fit/TenderFit). Kept apart from TriggerEvents, so a new collection run can't overwrite it.
/// TextHash says which text was checked: if the notice's title, description or codes change, it's checked again.
/// EventOverview hands it to TenderRules.Classify(e, check).
/// </summary>
public class TenderCheck
{
    /// <summary>The source and the source's ID of the notice, e.g. "Doffin" + "2026-117171". Together the key.</summary>
    public string Source { get; set; } = "";
    public string SourceId { get; set; } = "";

    /// <summary>A fingerprint of the checked text (HashOf).</summary>
    public string TextHash { get; set; } = "";

    /// <summary>The kind of work the AI found, or null if it couldn't tell (or gave no quote from the text).</summary>
    public WorkKind? Kind { get; set; }

    /// <summary>The words from the notice the AI based it on (always found in the text), or null.</summary>
    public string? Quote { get; set; }

    /// <summary>
    /// The verdict per rental type, as text: "lifts:yes,siteHuts:no,scaffolding:unsure,..." (null for checks
    /// before version 3). A verdict without a quote found in the text is saved as "unsure".
    /// </summary>
    public string? Verdicts { get; set; }

    /// <summary>True if the AI says the notice is a tender to hire equipment (tag "Leie av utstyr").</summary>
    public bool IsEquipmentHire { get; set; }

    /// <summary>Which model answered, and when (UTC).</summary>
    public string Model { get; set; } = "";
    public DateTime CheckedAt { get; set; }

    /// <summary>
    /// The version of the check (the prompt in ClaudeTenderClassifier). It's part of the fingerprint, so raising
    /// it when the prompt changes makes every notice be checked again with the new prompt (about NOK 0.10).
    /// 2 (2026-11-06): craft work counts as renovation; equipment and module hire is "unclear".
    /// 3 (2026-11-09, Q5): also a verdict per rental type, by the rules of docs/RELEVANCE_GUIDE.md.
    /// 4 (2026-11-09, Q7): dehumidifiers "no" for outdoor work, installing technical systems and one-trade
    /// framework agreements.
    /// 5 (2026-11-09, Q7): general building work framework agreements are not one trade (dehumidifiers yes).
    /// </summary>
    public const int Version = 5;

    /// <summary>The saved verdicts as AiVerdicts (with the quote and the hire flag), or null if there are none.</summary>
    public AiVerdicts? ToVerdicts()
    {
        if (string.IsNullOrWhiteSpace(Verdicts))
        {
            return null;
        }
        var perType = new Dictionary<RentalCategory, Verdict>();
        foreach (var part in Verdicts.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var pair = part.Split(':');
            if (pair.Length == 2 && Enum.TryParse<RentalCategory>(pair[0], ignoreCase: true, out var rental)
                && Enum.TryParse<Verdict>(pair[1], ignoreCase: true, out var verdict))
            {
                perType[rental] = verdict;
            }
        }
        return new AiVerdicts(perType, Quote, IsEquipmentHire);
    }

    /// <summary>Verdicts as the saved text: "lifts:yes,siteHuts:no,...", in RentalCategory order.</summary>
    public static string FormatVerdicts(IReadOnlyDictionary<RentalCategory, Verdict> verdicts)
    {
        return string.Join(",", Enum.GetValues<RentalCategory>()
            .Where(verdicts.ContainsKey)
            .Select(r => $"{Code(r.ToString())}:{verdicts[r].ToString().ToLowerInvariant()}"));
    }

    // "SiteHuts" -> "siteHuts".
    private static string Code(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    /// <summary>
    /// A short fingerprint of the text the AI reads (title, description, CPV codes) and the check's Version:
    /// the same text always gives the same fingerprint, a changed text (or a new version) another one.
    /// </summary>
    public static string HashOf(TriggerEvent e)
    {
        var text = $"v{Version}\n{e.Title}\n{e.Description}\n{e.CpvCodes}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes)[..16]; // 16 hex characters are plenty to tell texts apart
    }
}
