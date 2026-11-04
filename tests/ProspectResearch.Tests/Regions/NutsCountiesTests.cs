using ProspectResearch.Core.Regions;

namespace ProspectResearch.Tests.Regions;

/// <summary>
/// Tests for NutsCounties: TED's place codes must give the right county, and codes that don't name one of
/// today's counties (the whole country, "anywhere", the old merged counties) must give null, never a guess.
/// </summary>
public class NutsCountiesTests
{
    [Theory]
    [InlineData("NO081", "03")] // Oslo
    [InlineData("NO0A1", "11")] // Rogaland
    [InlineData("NO0A3", "15")] // Møre og Romsdal
    [InlineData("NO071", "18")] // Nordland
    [InlineData("NO083", "31")] // Østfold
    [InlineData("NO084", "32")] // Akershus
    [InlineData("NO085", "33")] // Buskerud
    [InlineData("NO020", "34")] // Innlandet
    [InlineData("NO093", "39")] // Vestfold
    [InlineData("NO094", "40")] // Telemark
    [InlineData("NO092", "42")] // Agder
    [InlineData("NO0A2", "46")] // Vestland
    [InlineData("NO060", "50")] // Trøndelag
    [InlineData("NO072", "55")] // Troms
    [InlineData("NO073", "56")] // Finnmark
    [InlineData("no0a3", "15")] // small letters
    public void CountyFor_TodaysCounties(string nutsCode, string expected)
    {
        Assert.Equal(expected, NutsCounties.CountyFor(nutsCode));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("NOR")]   // the whole country
    [InlineData("anyw")]  // anywhere
    [InlineData("NOZZZ")] // "extra-regio": not in any county
    [InlineData("NO082")] // Viken (before 2024): now Østfold, Akershus and Buskerud
    [InlineData("NO091")] // Vestfold og Telemark (before 2024)
    [InlineData("NO074")] // Troms og Finnmark (before 2024)
    [InlineData("SE110")] // Stockholm
    public void CountyFor_NoSingleCounty_GivesNull(string? nutsCode)
    {
        Assert.Null(NutsCounties.CountyFor(nutsCode));
    }
}
