using ProspectResearch.Core.Models;
using ProspectResearch.Core.Regions;

namespace ProspectResearch.Tests.Regions;

/// <summary>
/// Tests for MunicipalityFinder, which turns what the user types ("bergen", "4601") into municipalities.
/// It searches a list we give it, so the tests use a small list instead of asking Brønnøysund.
/// </summary>
public class MunicipalityFinderTests
{
    // A small test list, written like Brønnøysund writes names: in capital letters.
    // It has the tricky cases: the same name twice (HERØY), and a name that starts another (SANDE, SANDEFJORD).
    private static readonly List<Municipality> Municipalities =
    [
        new() { Number = "0301", Name = "OSLO" },
        new() { Number = "4601", Name = "BERGEN" },
        new() { Number = "3226", Name = "AURSKOG-HØLAND" },
        new() { Number = "1515", Name = "HERØY" },
        new() { Number = "1818", Name = "HERØY" },
        new() { Number = "1514", Name = "SANDE" },
        new() { Number = "3907", Name = "SANDEFJORD" },
    ];

    // The tests only compare numbers: it's shorter than comparing whole objects.
    private static List<string> FindNumbers(string search)
    {
        return MunicipalityFinder.Find(Municipalities, search).Select(m => m.Number).ToList();
    }

    [Fact]
    public void Find_ByNumber()
    {
        Assert.Equal(["4601"], FindNumbers("4601"));
    }

    [Fact]
    public void Find_UnknownNumber_FindsNothing()
    {
        // A 4-digit search is only looked up as a number, never as the start of a name.
        Assert.Empty(FindNumbers("9999"));
    }

    [Theory]
    [InlineData("bergen")]
    [InlineData("Bergen")]
    [InlineData("BERGEN")]
    [InlineData("  bergen  ")] // spaces before and after are ignored
    public void Find_ByName_IgnoresCapitalsAndSpaces(string search)
    {
        Assert.Equal(["4601"], FindNumbers(search));
    }

    [Fact]
    public void Find_NorwegianLetters_IgnoreCapitalsToo()
    {
        // "ø" must match "Ø", just like "e" matches "E". Both Herøy come back.
        Assert.Equal(["1515", "1818"], FindNumbers("herøy"));
    }

    [Fact]
    public void Find_StartOfName()
    {
        Assert.Equal(["3226"], FindNumbers("aurskog"));
    }

    [Fact]
    public void Find_StartOfSeveralNames_FindsAllOfThem()
    {
        Assert.Equal(["1514", "3907"], FindNumbers("sand"));
    }

    [Fact]
    public void Find_ExactName_WinsOverLongerNames()
    {
        // "sande" is the whole name SANDE, so SANDEFJORD (which only starts with it) is left out.
        Assert.Equal(["1514"], FindNumbers("sande"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Find_EmptySearch_FindsNothing(string search)
    {
        Assert.Empty(FindNumbers(search));
    }

    [Fact]
    public void Find_NoMatch_FindsNothing()
    {
        Assert.Empty(FindNumbers("narnia"));
    }
}
