using System.Security.Cryptography;
using System.Text;
using ProspectResearch.Core.Events;

namespace ProspectResearch.Core.Relevance;

/// <summary>
/// The AI's answer about one tender or award notice whose kind of work the rules couldn't tell (E7c): one row
/// in the "TenderChecks" table, per source and notice ID (an award with three winners is one notice, checked
/// once). Kept apart from TriggerEvents, so a new collection run can't overwrite it. TextHash says which text
/// was checked: if the notice's title, description or codes change, it's checked again.
/// EventOverview uses it when the rules say Unclear (see TenderRules.WithCheck).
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

    /// <summary>Which model answered, and when (UTC).</summary>
    public string Model { get; set; } = "";
    public DateTime CheckedAt { get; set; }

    /// <summary>
    /// The version of the check (the prompt in ClaudeTenderClassifier). It's part of the fingerprint, so raising
    /// it when the prompt changes makes every notice be checked again with the new prompt (about NOK 0.10).
    /// 2 (2026-11-06): craft work counts as renovation; equipment and module hire is "unclear".
    /// </summary>
    public const int Version = 2;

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
