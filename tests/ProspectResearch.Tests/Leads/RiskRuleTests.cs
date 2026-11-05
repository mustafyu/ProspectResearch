using ProspectResearch.Core.Leads;
using ProspectResearch.Core.Organisations;

namespace ProspectResearch.Tests.Leads;

/// <summary>
/// Tests for the risk flag: red for bankrupt or a big loss, yellow for a small loss or a big revenue drop,
/// green otherwise, unknown without accounts; each with the fact and its source.
/// </summary>
public class RiskRuleTests
{
    private static Organisation Accounts(long? revenue, long? profit, long? previousRevenue = null) => new()
    {
        OrgNumber = "914366240", Found = true, RevenueNok = revenue, ProfitNok = profit, PreviousRevenueNok = previousRevenue, RevenueYear = 2025,
    };

    [Fact]
    public void Bankrupt_IsRed()
    {
        var bankrupt = Accounts(50_000_000, 1_000_000);
        bankrupt.IsBankrupt = true;

        Assert.Equal(new RiskFlag(RiskLevel.Red, "Konkurs (Brønnøysund)"), RiskRule.Assess(bankrupt));
    }

    [Fact]
    public void ALossOfMoreThanATenthOfTheRevenue_IsRed()
    {
        Assert.Equal(new RiskFlag(RiskLevel.Red, "Underskudd på NOK 6.5 M i 2025 (Regnskapsregisteret)"),
            RiskRule.Assess(Accounts(50_000_000, -6_500_000)));
    }

    [Fact]
    public void ASmallerLoss_IsYellow()
    {
        Assert.Equal(new RiskFlag(RiskLevel.Yellow, "Underskudd på NOK 850 k i 2025 (Regnskapsregisteret)"),
            RiskRule.Assess(Accounts(50_000_000, -850_000)));
    }

    [Fact]
    public void RevenueDownMoreThanAFifth_IsYellow()
    {
        Assert.Equal(new RiskFlag(RiskLevel.Yellow, "Omsetning ned 35 % fra 2024 til 2025 (Regnskapsregisteret)"),
            RiskRule.Assess(Accounts(65_000_000, 2_000_000, previousRevenue: 100_000_000)));
    }

    [Fact]
    public void AProfit_WithoutABigDrop_IsGreen()
    {
        Assert.Equal(new RiskFlag(RiskLevel.Green, "Overskudd i 2025 (Regnskapsregisteret)"),
            RiskRule.Assess(Accounts(90_000_000, 2_000_000, previousRevenue: 100_000_000))); // down 10 %: fine
    }

    [Fact]
    public void NoAccounts_OrNoContractor_IsUnknown()
    {
        Assert.Equal(RiskLevel.Unknown, RiskRule.Assess(Accounts(null, null)).Level); // e.g. a new company
        Assert.Equal(RiskLevel.Unknown, RiskRule.Assess(null).Level);                 // e.g. an open tender
    }
}
