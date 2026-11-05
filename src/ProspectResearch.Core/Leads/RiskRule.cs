using ProspectResearch.Core.Organisations;

namespace ProspectResearch.Core.Leads;

/// <summary>The risk flag's colour. Unknown when there are no accounts (new companies, tenders without a contractor).</summary>
public enum RiskLevel
{
    Unknown,
    Green,
    Yellow,
    Red,
}

/// <summary>The risk flag for one contractor: the colour and the fact behind it, with its source.</summary>
/// <param name="Level">Green, yellow, red or unknown.</param>
/// <param name="Reason">E.g. "Underskudd på NOK 3 M i 2025 (Regnskapsregisteret)"; null when unknown.</param>
public record RiskFlag(RiskLevel Level, string? Reason);

/// <summary>
/// The risk flag (PRODUCT_DIRECTION.md "Pipeline per search", step 4): green, yellow or red from the
/// contractor's latest accounts and Brønnøysund. It's shown next to a lead and NEVER changes the order.
/// FIRST GUESSES (2026-11-05), like the work types: tune them with a rental firm.
/// - Red: bankrupt or being wound up, or a loss bigger than 10 % of the revenue.
/// - Yellow: a smaller loss, or revenue down more than 20 % from the year before.
/// - Green: accounts without either.
/// </summary>
public static class RiskRule
{
    /// <summary>A loss bigger than this share of the revenue is red.</summary>
    public const decimal RedLossShare = 0.10m;

    /// <summary>Revenue falling by more than this share from the year before is yellow.</summary>
    public const decimal YellowRevenueDrop = 0.20m;

    /// <summary>The flag for a contractor (null = not known, e.g. a tender without a contractor).</summary>
    public static RiskFlag Assess(Organisation? contractor)
    {
        if (contractor is not { Found: true })
        {
            return new RiskFlag(RiskLevel.Unknown, null);
        }

        if (contractor.IsBankrupt)
        {
            return new RiskFlag(RiskLevel.Red, "Konkurs (Brønnøysund)");
        }
        if (contractor.IsBeingWoundUp)
        {
            return new RiskFlag(RiskLevel.Red, "Under avvikling (Brønnøysund)");
        }

        var year = contractor.RevenueYear;
        if (contractor.ProfitNok is { } profit && profit < 0)
        {
            var loss = $"Underskudd på {Millions(-profit)} i {year} (Regnskapsregisteret)";
            var revenue = contractor.RevenueNok ?? 0;
            return revenue > 0 && -profit > revenue * RedLossShare
                ? new RiskFlag(RiskLevel.Red, loss)
                : new RiskFlag(RiskLevel.Yellow, loss);
        }

        if (contractor is { RevenueNok: { } now, PreviousRevenueNok: { } before } && before > 0 && now < before * (1 - YellowRevenueDrop))
        {
            var drop = (int)Math.Round((before - now) * 100m / before);
            return new RiskFlag(RiskLevel.Yellow, $"Omsetning ned {drop} % fra {year - 1} til {year} (Regnskapsregisteret)");
        }

        if (contractor.ProfitNok != null)
        {
            return new RiskFlag(RiskLevel.Green, $"Overskudd i {year} (Regnskapsregisteret)");
        }

        return new RiskFlag(RiskLevel.Unknown, null); // no accounts yet (e.g. a new company)
    }

    // 3 400 000 → "NOK 3.4 M"; under a million → "NOK 850 k". InvariantCulture: always a dot, whatever
    // language Windows uses.
    private static string Millions(long amount)
    {
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        return amount >= 1_000_000
            ? "NOK " + (amount / 1_000_000m).ToString("0.#", invariant) + " M"
            : "NOK " + (amount / 1_000).ToString(invariant) + " k";
    }
}
