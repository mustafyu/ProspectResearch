using ProspectResearch.Core.Models;

namespace ProspectResearch.Tests.Models;

/// <summary>
/// Tests for OrgNumber.Normalise, which turns the org numbers TED and Doffin give us into plain 9 digits,
/// and refuses anything that isn't a valid number. The examples are real formats seen in TED award notices.
/// </summary>
public class OrgNumberTests
{
    [Theory]
    [InlineData("959870373", "959870373")]      // already clean
    [InlineData("914 366 240", "914366240")]    // with spaces
    [InlineData("NO913536770MVA", "913536770")] // VAT (MVA) format
    [InlineData(" 959870373 ", "959870373")]    // spaces around it
    public void Normalise_KeepsTheNineDigits(string text, string expected)
    {
        Assert.Equal(expected, OrgNumber.Normalise(text));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("18034797")]          // 8 digits: seen in TED, not an org number
    [InlineData("Aursnes Bygg AS")]   // a name instead of a number
    [InlineData("9598703730")]        // 10 digits
    [InlineData("959870374")]         // a typo: the last (check) digit doesn't match
    public void Normalise_RefusesWhatIsNotAValidOrgNumber(string? text)
    {
        Assert.Null(OrgNumber.Normalise(text));
    }
}
