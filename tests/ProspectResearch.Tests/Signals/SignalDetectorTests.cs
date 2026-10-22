using ProspectResearch.Core.Models;
using ProspectResearch.Core.Signals;
using static ProspectResearch.Tests.Signals.SignalTestHelpers;

namespace ProspectResearch.Tests.Signals;

/// <summary>
/// Tests for SignalDetector's rules about the company itself: size, industry, contact info and age,
/// plus all rules together. The accounts rules are in SignalDetectorAccountsTests.
/// The points are first guesses that we'll tune with real salespeople. These tests make sure they
/// only change when we mean to: change a rule on purpose, then update its test here.
/// </summary>
public class SignalDetectorTests
{
    // ---- Size ----

    // "int? expectedPoints" can be null: null means "no signal at all".
    [Theory]
    [InlineData(0, null)]   // not registered: no signal either way
    [InlineData(9, null)]
    [InlineData(10, 1)]     // "Small company"
    [InlineData(19, 1)]
    [InlineData(20, 2)]     // "Mid-sized company"
    [InlineData(49, 2)]
    [InlineData(50, 3)]     // "Large company"
    [InlineData(800, 3)]
    public void Size_MoreEmployees_MorePoints(int employees, int? expectedPoints)
    {
        var company = new Company { EmployeeCount = employees };

        Assert.Equal(expectedPoints, PointsFor(company, "employees"));
    }

    // ---- Industry ----

    [Theory]
    [InlineData("41.200", 2)]    // general contractor
    [InlineData("42.110", 2)]    // civil engineering
    [InlineData("43.210", 1)]    // specialised trade
    [InlineData("68.100", null)] // not construction
    [InlineData("", null)]       // no code registered
    public void Industry_PointsByKindOfConstruction(string code, int? expectedPoints)
    {
        var company = new Company { IndustryCode = code };

        // Industry signals show the code in brackets, e.g. "General contractor (41.200): ...".
        Assert.Equal(expectedPoints, PointsFor(company, $"({code})"));
    }

    // ---- Contact ----

    [Fact]
    public void Contact_NamedPerson_PlusOne()
    {
        var company = new Company { ContactName = "Kari Nordmann", ContactRole = "Daglig leder" };

        var signal = SignalAbout(company, "Named contact");

        Assert.Equal(1, signal.Points);
        Assert.Equal("Named contact: Kari Nordmann (Daglig leder)", signal.Text);
    }

    [Fact]
    public void Contact_NoPerson_MinusOne()
    {
        Assert.Equal(-1, PointsFor(new Company(), "No contact person"));
    }

    [Fact]
    public void Website_Missing_MinusOne()
    {
        Assert.Equal(-1, PointsFor(new Company(), "No website"));
    }

    [Fact]
    public void Website_Found_NoSignal()
    {
        Assert.Null(PointsFor(new Company { Website = "https://www.firma.no" }, "website"));
    }

    [Fact]
    public void Email_Found_PlusOne_WithWhereItWasFound()
    {
        var company = new Company { Email = "post@firma.no", EmailSource = DataSources.CompanyWebsite };

        var signal = SignalAbout(company, "email");

        Assert.Equal(1, signal.Points);
        // The source must follow the fact, so the salesperson (and Claude) can see where it came from.
        Assert.Equal(DataSources.CompanyWebsite, signal.Source);
    }

    [Fact]
    public void Email_Missing_NoSignal()
    {
        Assert.Null(PointsFor(new Company(), "email"));
    }

    // ---- Age ----
    // Age depends on today's date, so the founding dates are counted back from today.

    [Theory]
    [InlineData(15, 0, 1)]     // founded 15 years ago: "Established company"
    [InlineData(10, 0, 1)]     // exactly 10 years ago today
    [InlineData(10, 1, null)]  // the 10th birthday is tomorrow: only 9 whole years so far
    [InlineData(5, 0, null)]   // 2 to 9 years: no signal either way
    [InlineData(2, 0, null)]   // exactly 2 years ago today
    [InlineData(2, 1, -1)]     // the 2nd birthday is tomorrow: "Very new company"
    [InlineData(0, -30, -1)]   // a month old
    public void Age_EstablishedIsGood_VeryNewIsBad(int yearsAgo, int extraDays, int? expectedPoints)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var company = new Company { FoundedDate = today.AddYears(-yearsAgo).AddDays(extraDays) };

        Assert.Equal(expectedPoints, PointsFor(company, "founded"));
    }

    [Fact]
    public void Age_NoFoundingDate_NoSignal()
    {
        Assert.Null(PointsFor(new Company(), "founded"));
    }

    // ---- All rules together ----

    [Fact]
    public void Detect_EmptyCompany_OnlyTheMissingContactSignals()
    {
        // A company we know nothing about must not crash. It only gets "no contact person" and "no website".
        var signals = SignalDetector.Detect(new Company());

        Assert.Equal(2, signals.Count);
        Assert.Equal(-2, signals.Sum(s => s.Points));
    }

    [Fact]
    public void DetectWithoutContactInfo_LeavesOutTheContactRules()
    {
        // An unknown company gets "no contact person" and "no website" from Detect, but nothing here:
        // before the contact lookup, those would say nothing about the company.
        Assert.Empty(SignalDetector.DetectWithoutContactInfo(new Company()));

        // The other rules still count: size, industry, age and accounts.
        var company = new Company { EmployeeCount = 80, IndustryCode = "41.000", AccountsYear = 2025, Revenue = 150_000_000 };
        Assert.Equal(3 + 2 + 2, SignalDetector.DetectWithoutContactInfo(company).Sum(s => s.Points));
    }

    [Fact]
    public void Detect_GreatProspect_AddsUpAllThePoints()
    {
        var company = new Company
        {
            EmployeeCount = 80,
            IndustryCode = "41.200",
            ContactName = "Kari Nordmann",
            ContactRole = "Daglig leder",
            Website = "https://www.firma.no",
            Email = "post@firma.no",
            EmailSource = DataSources.CompanyWebsite,
            FoundedDate = DateOnly.FromDateTime(DateTime.Today).AddYears(-20),
            AccountsYear = 2025,
            Revenue = 150_000_000,
            PreviousRevenue = 120_000_000, // +25%
            Profit = 5_000_000,
        };

        var signals = SignalDetector.Detect(company);

        // Large 3 + contractor 2 + contact 1 + email 1 + established 1 + high revenue 2 + fast-growing 2.
        Assert.Equal(12, signals.Sum(s => s.Points));
        // Assert.All runs the check on every item in the list: nothing negative here.
        Assert.All(signals, s => Assert.True(s.Points > 0));
    }
}
