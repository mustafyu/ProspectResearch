using ProspectResearch.Core.Models;
using ProspectResearch.Core.Signals;
using static ProspectResearch.Tests.Signals.SignalTestHelpers;

namespace ProspectResearch.Tests.Signals;

/// <summary>
/// Tests for SignalDetector's rules about the annual accounts (from Regnskapsregisteret):
/// revenue, growth from the year before, and losses. The other rules are in SignalDetectorTests.
/// </summary>
public class SignalDetectorAccountsTests
{
    // A company with accounts for 2025, and optionally 2024's revenue (for growth) and the profit.
    private static Company WithAccounts(long revenue, long? previousRevenue = null, long? profit = null)
    {
        return new Company { AccountsYear = 2025, Revenue = revenue, PreviousRevenue = previousRevenue, Profit = profit };
    }

    // The "L" makes the numbers longs (big whole numbers), the type Revenue uses.
    [Theory]
    [InlineData(150_000_000L, 2)]   // "High revenue"
    [InlineData(100_000_000L, 2)]
    [InlineData(99_999_999L, 1)]    // "Solid revenue"
    [InlineData(20_000_000L, 1)]
    [InlineData(19_999_999L, null)]
    public void Revenue_HigherIsBetter(long revenue, int? expectedPoints)
    {
        // Revenue signals say "revenue: NOK ...", e.g. "High revenue: NOK 150 M in 2025".
        Assert.Equal(expectedPoints, PointsFor(WithAccounts(revenue), "revenue:"));
    }

    [Theory]
    [InlineData(125_000_000L, 2)]    // +25%: "Fast-growing"
    [InlineData(120_000_000L, 2)]    // exactly +20%
    [InlineData(110_000_000L, 1)]    // +10%: "Growing"
    [InlineData(105_000_000L, 1)]    // exactly +5%
    [InlineData(104_000_000L, null)] // +4%: no signal either way
    [InlineData(90_000_000L, null)]  // -10%: no signal either way
    [InlineData(85_000_000L, -1)]    // exactly -15%: "Shrinking"
    public void Growth_ComparedToLastYear(long revenue, int? expectedPoints)
    {
        var company = WithAccounts(revenue, previousRevenue: 100_000_000);

        // Growth signals end with the two years, e.g. "Growing: revenue up 10% from 2024 to 2025".
        Assert.Equal(expectedPoints, PointsFor(company, "from 2024 to 2025"));
    }

    [Fact]
    public void Growth_TextsShowThePercent()
    {
        var growing = WithAccounts(125_000_000, previousRevenue: 100_000_000);
        var shrinking = WithAccounts(80_000_000, previousRevenue: 100_000_000);

        Assert.Equal("Fast-growing: revenue up 25% from 2024 to 2025", SignalAbout(growing, "from 2024").Text);
        // "down 20%", not "down -20%": the word "down" already says it's negative.
        Assert.Equal("Shrinking: revenue down 20% from 2024 to 2025", SignalAbout(shrinking, "from 2024").Text);
    }

    [Fact]
    public void Growth_NoRevenueLastYear_NoSignal()
    {
        Assert.Null(PointsFor(WithAccounts(50_000_000), "from 2024 to 2025"));
    }

    [Theory]
    [InlineData(-2_000_000L, -1)]  // a loss: "Loss-making"
    [InlineData(0L, null)]
    [InlineData(3_000_000L, null)] // a profit: no signal either way
    public void Profit_LossIsBad(long profit, int? expectedPoints)
    {
        Assert.Equal(expectedPoints, PointsFor(WithAccounts(50_000_000, profit: profit), "Loss-making"));
    }

    [Fact]
    public void Accounts_SignalsSayTheyComeFromTheAccountsRegister()
    {
        var company = WithAccounts(150_000_000, previousRevenue: 100_000_000, profit: -1_000_000);

        // All accounts signals mention the year 2025; no other rule does for this company.
        var accountsSignals = SignalDetector.Detect(company).Where(s => s.Text.Contains("2025")).ToList();

        Assert.Equal(3, accountsSignals.Count); // high revenue, fast-growing, loss-making
        Assert.All(accountsSignals, s => Assert.Equal(DataSources.BrregAccounts, s.Source));
    }

    [Fact]
    public void Accounts_NoRevenue_NoAccountsSignals()
    {
        // Without revenue the accounts aren't usable, so not even the loss counts.
        var company = new Company { Profit = -1_000_000 };

        Assert.DoesNotContain(SignalDetector.Detect(company), s => s.Source == DataSources.BrregAccounts);
    }
}
