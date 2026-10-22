using ProspectResearch.Core.Models;
using ProspectResearch.Core.Search;

namespace ProspectResearch.Tests.Search;

/// <summary>
/// Tests for ProspectSelector, which picks which companies make the list before the slow lookups:
/// the best ones by their signals (not the first ones alphabetically), only real construction companies,
/// and accounts can lift a company onto the list.
/// </summary>
public class ProspectSelectorTests
{
    private static Company NewCompany(string name, int employees, string industryCode = "41.000")
    {
        return new Company { OrgNumber = name, Name = name, EmployeeCount = employees, IndustryCode = industryCode };
    }

    private static List<string> Names(List<Company> companies)
    {
        return companies.Select(c => c.Name).ToList();
    }

    // ---- PickBest ----

    [Fact]
    public void PickBest_PicksTheBest_NotTheFirstAlphabetically()
    {
        // Brønnøysund used to give us companies in alphabetical order; the best one here starts with "Ø".
        var companies = new List<Company>
        {
            NewCompany("A Bygg AS", 12),
            NewCompany("B Maler AS", 15, "43.341"),
            NewCompany("Østlandet Entreprenør AS", 85),
        };

        Assert.Equal(["Østlandet Entreprenør AS"], Names(ProspectSelector.PickBest(companies, 1)));
    }

    [Fact]
    public void PickBest_GrowthCanLiftACompanyOntoTheList()
    {
        // Same size and industry, but one grew 25% last year.
        var flat = NewCompany("Flat AS", 30);
        var growing = NewCompany("Vekst AS", 30);
        growing.AccountsYear = 2025;
        growing.Revenue = 125_000_000;
        growing.PreviousRevenue = 100_000_000;

        Assert.Equal(["Vekst AS"], Names(ProspectSelector.PickBest([flat, growing], 1)));
    }

    [Fact]
    public void PickBest_Ties_GoToTheLargerCompany_ThenByName()
    {
        // All three get the same points (mid-sized + general contractor).
        var companies = new List<Company> { NewCompany("C AS", 25), NewCompany("A AS", 40), NewCompany("B AS", 40) };

        Assert.Equal(["A AS", "B AS", "C AS"], Names(ProspectSelector.PickBest(companies, 3)));
    }

    [Fact]
    public void PickBest_AskingForMoreThanThereAre_GivesAll()
    {
        var companies = new List<Company> { NewCompany("A AS", 12), NewCompany("B AS", 20) };

        Assert.Equal(2, ProspectSelector.PickBest(companies, 60).Count);
    }

    // ---- OnlyMainIndustry ----

    [Fact]
    public void OnlyMainIndustry_DropsCompaniesWhoseMainIndustryIsntConstruction()
    {
        // Brønnøysund also matches secondary codes: a cable factory (27.320) can come along.
        var companies = new List<Company>
        {
            NewCompany("Bygg AS", 50, "41.000"),
            NewCompany("Anlegg AS", 50, "42.110"),
            NewCompany("Elektro AS", 50, "43.210"),
            NewCompany("Kabelfabrikk AS", 500, "27.320"),
        };

        var kept = ProspectSelector.OnlyMainIndustry(companies, ["41", "42", "43"]);

        Assert.Equal(["Bygg AS", "Anlegg AS", "Elektro AS"], Names(kept));
    }

    [Fact]
    public void OnlyMainIndustry_FollowsTheChosenCodes()
    {
        var companies = new List<Company> { NewCompany("Bygg AS", 50, "41.000"), NewCompany("Elektro AS", 50, "43.210") };

        Assert.Equal(["Elektro AS"], Names(ProspectSelector.OnlyMainIndustry(companies, ["43"])));
    }
}
