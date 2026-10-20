using System.Globalization;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Tests.Models;

/// <summary>
/// Tests for MoneyText, which writes amounts like 10_112_892_000 as "NOK 10.1 bn".
/// The signals and the Excel file use these texts, so they must stay short and look the same on every PC.
/// </summary>
public class MoneyTextTests
{
    // A [Theory] is one test that runs once per [InlineData] line: (amount, expected text).
    [Theory]
    [InlineData(10_112_892_000, "NOK 10.1 bn")] // billions: always one decimal
    [InlineData(1_000_000_000, "NOK 1.0 bn")]
    [InlineData(2_500_000, "NOK 2.5 M")]        // millions: one decimal...
    [InlineData(2_000_000, "NOK 2 M")]          // ...but no ".0"
    [InlineData(45_300, "NOK 45 k")]            // thousands: no decimals
    [InlineData(1_000, "NOK 1 k")]
    [InlineData(999, "NOK 999")]                // under a thousand: the plain amount
    [InlineData(0, "NOK 0")]
    public void Format_PicksTheRightUnit(long amount, string expected)
    {
        Assert.Equal(expected, MoneyText.Format(amount));
    }

    // Losses are negative amounts: the unit is picked by the size, and the minus sign is kept.
    [Theory]
    [InlineData(-3_400_000, "NOK -3.4 M")]
    [InlineData(-45_300, "NOK -45 k")]
    [InlineData(-500, "NOK -500")]
    public void Format_NegativeAmounts_KeepTheMinusSign(long amount, string expected)
    {
        Assert.Equal(expected, MoneyText.Format(amount));
    }

    // A [Fact] is a single test with no inputs.
    // A Norwegian Windows writes decimals with a comma ("2,5"); MoneyText must still write "2.5".
    [Fact]
    public void Format_UsesADecimalPoint_EvenOnANorwegianComputer()
    {
        // Arrange: pretend this PC is set to Norwegian (only for this test; it's put back below).
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("nb-NO");
        try
        {
            // Act
            var text = MoneyText.Format(2_500_000);

            // Assert
            Assert.Equal("NOK 2.5 M", text);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
