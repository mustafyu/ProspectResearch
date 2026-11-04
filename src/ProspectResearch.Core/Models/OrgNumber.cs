namespace ProspectResearch.Core.Models;

/// <summary>
/// Cleans up Norwegian organisation numbers that come from outside sources. TED and Doffin write the same
/// number in several ways ("959870373", "914 366 240", "NO913536770MVA"); we always store the plain 9 digits.
/// Anything that isn't a valid org number (8 digits, a name, a typo) becomes null, so it's never linked to
/// the wrong company.
/// </summary>
public static class OrgNumber
{
    // Brønnøysund's check digit: the first 8 digits are multiplied by these weights (the "modulus 11" rule).
    private static readonly int[] Weights = { 3, 2, 7, 6, 5, 4, 3, 2 };

    /// <summary>
    /// The 9-digit org number in this text, or null if there isn't a valid one.
    /// Spaces, the "NO" prefix and the "MVA" (VAT) ending are ignored.
    /// </summary>
    public static string? Normalise(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        // Keep only the digits: "NO 913 536 770 MVA" -> "913536770".
        var digits = new string(text.Where(char.IsAsciiDigit).ToArray());
        return digits.Length == 9 && HasValidCheckDigit(digits) ? digits : null;
    }

    // The last digit must match the one calculated from the first eight, or the number has a typo.
    private static bool HasValidCheckDigit(string digits)
    {
        var sum = 0;
        for (var i = 0; i < Weights.Length; i++)
        {
            sum += (digits[i] - '0') * Weights[i]; // "digits[i] - '0'" turns the character '7' into the number 7
        }

        var remainder = sum % 11;
        var expected = remainder == 0 ? 0 : 11 - remainder;

        // A calculated check digit of 10 is impossible: Brønnøysund never hands out such numbers.
        return expected != 10 && digits[8] - '0' == expected;
    }
}
