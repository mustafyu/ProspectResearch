using ProspectResearch.Core.Regions;

namespace ProspectResearch.Tests.Regions;

/// <summary>
/// Tests for Counties: county names by number, and the county a municipality number belongs to.
/// </summary>
public class CountiesTests
{
    [Fact]
    public void NameOf_GivesTheCountysName_OrNull()
    {
        Assert.Equal("Møre og Romsdal", Counties.NameOf("15"));
        Assert.Equal("Oslo", Counties.NameOf("03"));
        Assert.Null(Counties.NameOf("30")); // Viken, before 2024
        Assert.Null(Counties.NameOf(null));
    }

    [Theory]
    [InlineData("MØRE OG ROMSDAL", "15")] // as NAV writes it
    [InlineData("Akershus", "32")]
    [InlineData(" oslo ", "03")]
    [InlineData("VIKEN", null)]          // before 2024
    [InlineData("", null)]
    [InlineData(null, null)]
    public void NumberOf_FindsTheCountyByName_InAnyLetterCase(string? name, string? expected)
    {
        Assert.Equal(expected, Counties.NumberOf(name));
    }

    [Fact]
    public void Numbers_AreAll15Counties()
    {
        Assert.Equal(15, Counties.Numbers.Count);
    }

    [Theory]
    [InlineData("3303", "33")] // Kongsberg → Buskerud
    [InlineData("1563", "15")] // Sunndal → Møre og Romsdal
    [InlineData("0301", "03")] // Oslo
    [InlineData("2111", null)] // Svalbard: not a county
    [InlineData("3003", null)] // an old Viken number
    [InlineData("33", null)]   // not 4 digits
    [InlineData("33a3", null)]
    [InlineData(null, null)]
    public void OfMunicipality_IsTheFirstTwoDigits_WhenThatsACounty(string? municipalityNumber, string? expected)
    {
        Assert.Equal(expected, Counties.OfMunicipality(municipalityNumber));
    }
}
