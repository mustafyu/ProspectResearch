using System.Globalization;

namespace ProspectResearch.Core.Models;

/// <summary>
/// Writes amounts of money as short, readable text: 10_112_892_000 → "NOK 10.1 bn".
/// </summary>
public static class MoneyText
{
    public static string Format(long amount)
    {
        // InvariantCulture always uses "." as the decimal point, so the text looks the same
        // on every computer (a Norwegian PC would otherwise write "10,1").
        var culture = CultureInfo.InvariantCulture;
        var size = Math.Abs(amount);

        if (size >= 1_000_000_000)
        {
            return "NOK " + (amount / 1_000_000_000.0).ToString("0.0", culture) + " bn";
        }
        if (size >= 1_000_000)
        {
            return "NOK " + (amount / 1_000_000.0).ToString("0.#", culture) + " M";
        }
        if (size >= 1_000)
        {
            return "NOK " + (amount / 1_000.0).ToString("0", culture) + " k";
        }

        return "NOK " + amount.ToString(culture);
    }
}
