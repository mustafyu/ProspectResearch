using ProspectResearch.Core.Search;

namespace ProspectResearch.Tests.Search;

/// <summary>
/// Tests for ProspectSearchService.Validate, which turns away search options that can't work, with a clear
/// message. The API calls it before queueing a search, so a bad form answers "400" straight away.
/// Here: the employee range (min/max), the industry codes (and that the default is contractors),
/// and the length of the product description.
/// </summary>
public class SearchValidationTests
{
    // Options that are fine; each test changes only what it's about.
    private static SearchOptions ValidOptions()
    {
        return new SearchOptions { MunicipalityNumber = "0301", MinEmployees = 10 };
    }

    [Theory]
    [InlineData(null)] // no upper limit
    [InlineData(10)]   // the same as the minimum: exactly 10 employees
    [InlineData(199)]
    public void EmployeeRange_ThatCanWork_IsAccepted(int? maxEmployees)
    {
        var options = ValidOptions();
        options.MaxEmployees = maxEmployees;

        // Validate throws if something is wrong; no exception means it's accepted.
        ProspectSearchService.Validate(options);
    }

    [Theory]
    [InlineData(9)]  // lower than the minimum (10)
    [InlineData(-1)] // negative
    public void MaxEmployees_LowerThanMin_IsRefused(int maxEmployees)
    {
        var options = ValidOptions();
        options.MaxEmployees = maxEmployees;

        var error = Assert.Throws<ArgumentException>(() => ProspectSearchService.Validate(options));
        Assert.Contains("lower than minimum", error.Message);
    }

    [Theory]
    [InlineData("41")]
    [InlineData("43.2")]
    public void IndustryCodes_LikeRealCodes_AreAccepted(string code)
    {
        var options = ValidOptions();
        options.IndustryCodes = [code];

        ProspectSearchService.Validate(options);
    }

    [Theory]
    [InlineData("")]
    [InlineData("41&size=10000")] // someone trying to sneak something into the Brønnøysund address
    [InlineData("bygg")]
    public void IndustryCodes_ThatArentCodes_AreRefused(string code)
    {
        var options = ValidOptions();
        options.IndustryCodes = [code];

        Assert.Throws<ArgumentException>(() => ProspectSearchService.Validate(options));
    }

    [Fact]
    public void ProductDescription_UpToTheLimit_IsAccepted()
    {
        var options = ValidOptions();
        options.ProductDescription = new string('x', ProspectSearchService.MaxProductDescriptionLength);

        ProspectSearchService.Validate(options);
    }

    [Fact]
    public void ProductDescription_TooLong_IsRefused()
    {
        // It goes into the AI request, so a very long text would make the AI search cost much more.
        var options = ValidOptions();
        options.ProductDescription = new string('x', ProspectSearchService.MaxProductDescriptionLength + 1);

        Assert.Throws<ArgumentException>(() => ProspectSearchService.Validate(options));
    }

    [Fact]
    public void Default_SearchesContractorsOnly()
    {
        // Building (41) and civil (42) contractors; specialised trades (43: electricians, painters...) aren't included.
        Assert.Equal(["41", "42"], new SearchOptions().IndustryCodes);
    }

    [Fact]
    public void NoIndustryCodes_IsRefused()
    {
        var options = ValidOptions();
        options.IndustryCodes = [];

        Assert.Throws<ArgumentException>(() => ProspectSearchService.Validate(options));
    }
}
