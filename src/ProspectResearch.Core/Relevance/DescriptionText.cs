using System.Text.RegularExpressions;

namespace ProspectResearch.Core.Relevance;

/// <summary>
/// Shortens a tender's description before it's saved (E7b, decided 2026-11-05): about 600 characters are
/// enough for the rules and the AI check, and e-mail addresses and phone numbers are removed first, because
/// buyers often put a contact person's details in the text (least personal data, see PRODUCT_DIRECTION.md).
/// The TED and Doffin mappers call it.
/// </summary>
public static partial class DescriptionText
{
    /// <summary>The longest description we keep, in characters (plus "…" when it's cut).</summary>
    public const int MaxLength = 600;

    /// <summary>
    /// The description without e-mail addresses and phone numbers, with spaces tidied up, cut at a word
    /// boundary near MaxLength. Null for an empty text.
    /// </summary>
    public static string? Shorten(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var cleaned = Email().Replace(text, " ");
        cleaned = Phone().Replace(cleaned, " ");
        cleaned = Spaces().Replace(cleaned, " ").Trim();
        if (cleaned.Length <= MaxLength)
        {
            return cleaned == "" ? null : cleaned;
        }

        // Cut at the last space before the limit, so no word is cut in half.
        var cut = cleaned.LastIndexOf(' ', MaxLength);
        return cleaned[..(cut > 0 ? cut : MaxLength)] + "…";
    }

    // "[GeneratedRegex]" lets .NET build each pattern once, when the program is compiled.

    // Anything@anything.something, e.g. "kari.nordmann@kommune.no".
    [GeneratedRegex(@"\S+@\S+\.\S+")]
    private static partial Regex Email();

    // Norwegian phone numbers: 8 digits, together or as "12 34 56 78" or "123 45 678", optionally after "+47"
    // or "0047". Org numbers ("938 583 986") and amounts ("100 000 000") have other groupings, so they stay.
    [GeneratedRegex(@"(\+47|0047)?\s?\b(\d{8}|\d{2} \d{2} \d{2} \d{2}|\d{3} \d{2} \d{3})\b")]
    private static partial Regex Phone();

    // Any run of whitespace (spaces, line breaks, tabs).
    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
