using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Organisations;

namespace ProspectResearch.Tests.Fit;

/// <summary>
/// Tests for the big-contractor rule: on the list of big groups, over 200 employees, or over NOK 500 M in
/// revenue; each with the fact line saying why.
/// </summary>
public class BigContractorsTests
{
    private static Organisation Company(string name, int? employees = 20, long? revenue = 30_000_000) => new()
    {
        OrgNumber = "914366240", Found = true, Name = name, EmployeeCount = employees, RevenueNok = revenue, RevenueYear = 2025,
    };

    [Theory]
    [InlineData("VEIDEKKE ENTREPRENØR AS")]
    [InlineData("Backe Romerike AS")]      // a group's local company, any letter case
    [InlineData("AF GRUPPEN NORGE AS")]
    [InlineData("NCC NORGE AS")]
    [InlineData("BRAVIDA NORGE AS")]
    [InlineData("ASSEMBLIN CAVERION NORGE AS")] // 118 employees and no revenue in Brønnøysund: only the name tells
    [InlineData("GK NORGE AS")]
    public void TheBigGroups_AreBig_WhateverTheirSize(string name)
    {
        Assert.Equal("en av de store entreprenørene", BigContractors.Reason(Company(name, employees: 40)));
    }

    [Fact]
    public void MoreThan200Employees_IsBig()
    {
        Assert.Equal("over 200 ansatte (Brønnøysund)", BigContractors.Reason(Company("EKSEMPEL BYGG AS", employees: 201)));
    }

    [Fact]
    public void MoreThan500MillionInRevenue_IsBig()
    {
        Assert.Equal("omsetning over NOK 500 M (2025, Regnskapsregisteret)",
            BigContractors.Reason(Company("EKSEMPEL BYGG AS", employees: 120, revenue: 650_000_000)));
    }

    [Theory]
    [InlineData("EKSEMPEL BYGG AS")]
    [InlineData("NCCO BYGG AS")]  // starts with "NCC" but isn't NCC
    [InlineData("AFTEN BYGG AS")] // starts with "AF" but isn't AF
    public void ASmallOrMediumContractor_IsNotBig(string name)
    {
        Assert.Null(BigContractors.Reason(Company(name, employees: 200, revenue: 500_000_000))); // exactly at the limits
    }

    [Fact]
    public void NothingKnown_IsNotBig()
    {
        Assert.Null(BigContractors.Reason(null));
        Assert.Null(BigContractors.Reason(new Organisation { OrgNumber = "959870373", Found = false }));
    }

    [Fact]
    public void ASmallFirmWhoseNameStartsWithGk_IsNotBig()
    {
        Assert.Null(BigContractors.Reason(Company("GK BYGG AS", employees: 6)));
    }
}
