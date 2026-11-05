using ProspectResearch.Core.Organisations;

namespace ProspectResearch.Tests.Organisations;

/// <summary>
/// Tests for Organisation's yes/no questions: is it a contractor, is it a local public body (whose address
/// says where it builds), and does it have a branch in a county.
/// </summary>
public class OrganisationTests
{
    [Theory]
    [InlineData("41.200", true)]  // buildings
    [InlineData("42.130", true)]  // bridges and tunnels
    [InlineData("43.210", true)]  // electrical installation
    [InlineData("46.630", false)] // wholesale of machinery: an equipment supplier
    [InlineData("71.123", false)] // engineering consultancy
    [InlineData(null, false)]
    public void IsContractor_OnlyForIndustryGroups41To43(string? industryCode, bool expected)
    {
        Assert.Equal(expected, new Organisation { IndustryCode = industryCode }.IsContractor);
    }

    [Theory]
    [InlineData("KOMM", true)]  // municipality
    [InlineData("FYLK", true)]  // county authority
    [InlineData("IKS", true)]   // inter-municipal company
    [InlineData("ORGL", false)] // a state body like Statens vegvesen: builds all over Norway
    [InlineData("SF", false)]   // a state enterprise like Statsbygg
    [InlineData("AS", false)]
    [InlineData(null, false)]
    public void IsLocalPublicBody_OnlyForMunicipalitiesAndCountiesAndTheirEnterprises(string? form, bool expected)
    {
        Assert.Equal(expected, new Organisation { OrganisationForm = form }.IsLocalPublicBody);
    }

    [Fact]
    public void HasSubUnitIn_ReadsTheSavedCountyList()
    {
        var organisation = new Organisation { SubUnitCounties = "03,46" };

        Assert.True(organisation.HasSubUnitIn("46"));
        Assert.False(organisation.HasSubUnitIn("15"));
        Assert.False(new Organisation().HasSubUnitIn("03")); // no branches saved
    }
}
