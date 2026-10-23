using System.Globalization;
using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Signals;
using static ProspectResearch.Tests.Signals.SignalTestHelpers;

namespace ProspectResearch.Tests.Signals;

/// <summary>
/// Tests for what SignalDetector puts on each fact besides the points (see SignalDetectorTests for those):
/// the kind (fit, timing, reach, risk), the code and values the website translates, the date, the link to
/// check it, and the reliability, including "may be outdated" for old roles and the "possibly a new leader" rule.
/// </summary>
public class SignalStructureTests
{
    private const string OrgNumber = "912345678";

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    // A company that triggers every kind of rule.
    private static Company FullCompany()
    {
        return new Company
        {
            OrgNumber = OrgNumber,
            Name = "Bygg AS",
            EmployeeCount = 80,
            IndustryCode = "41.000",
            FoundedDate = Today.AddYears(-20),
            ContactName = "Kari Nordmann",
            ContactRole = "Daglig leder",
            ContactRoleUpdated = Today.AddYears(-3),
            Website = "www.bygg.no",
            Email = "post@bygg.no",
            EmailSource = DataSources.CompanyWebsite,
            AccountsYear = 2025,
            Revenue = 125_000_000,
            PreviousRevenue = 100_000_000,
            Profit = -2_000_000,
        };
    }

    [Fact]
    public void EveryFact_HasAKindACodeAndALink()
    {
        var signals = SignalDetector.Detect(FullCompany());

        Assert.All(signals, s =>
        {
            Assert.NotEqual(SignalKind.Unknown, s.Kind);
            Assert.NotEqual("", s.Code);
            Assert.NotEqual(Reliability.Unknown, s.Reliability);
            Assert.NotNull(s.Url);
        });
    }

    [Theory]
    [InlineData("size.large", SignalKind.Fit)]
    [InlineData("industry.building", SignalKind.Fit)]
    [InlineData("age.established", SignalKind.Fit)]
    [InlineData("revenue.high", SignalKind.Fit)]
    [InlineData("growth.fast", SignalKind.Timing)]
    [InlineData("contact.named", SignalKind.Reach)]
    [InlineData("email.found", SignalKind.Reach)]
    [InlineData("profit.loss", SignalKind.Risk)]
    public void EachRule_HasItsKind(string code, SignalKind kind)
    {
        var signal = Assert.Single(SignalDetector.Detect(FullCompany()), s => s.Code == code);

        Assert.Equal(kind, signal.Kind);
    }

    [Fact]
    public void Growth_HasValuesTheWebsiteCanTranslate_AndIsDatedAtTheYearsEnd()
    {
        var growth = Assert.Single(SignalDetector.Detect(FullCompany()), s => s.Code == "growth.fast");

        Assert.Equal("25", growth.Values["percent"]);
        Assert.Equal("2024", growth.Values["fromYear"]);
        Assert.Equal("2025", growth.Values["toYear"]);
        Assert.Equal(new DateOnly(2025, 12, 31), growth.Date);
        Assert.Equal(DataSources.BrregAccounts, growth.Source);
        Assert.Equal(BrregLinks.CompanyPage(OrgNumber), growth.Url);
    }

    [Fact]
    public void Shrinking_GivesThePercentWithoutAMinus()
    {
        var company = FullCompany();
        company.Revenue = 80_000_000; // down 20% from 100 M

        var shrinking = Assert.Single(SignalDetector.Detect(company), s => s.Code == "growth.shrinking");

        Assert.Equal(SignalKind.Risk, shrinking.Kind);
        Assert.Equal("20", shrinking.Values["percent"]);
    }

    [Fact]
    public void Values_AreWrittenTheSameOnEveryComputer()
    {
        // A Norwegian PC writes "2 000 000"; the values must stay "2000000" so the website can format them itself.
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("nb-NO");
        try
        {
            var loss = Assert.Single(SignalDetector.Detect(FullCompany()), s => s.Code == "profit.loss");
            Assert.Equal("2000000", loss.Values["amount"]);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Email_IsConfirmed_AndLinksToTheWebsite()
    {
        var email = Assert.Single(SignalDetector.Detect(FullCompany()), s => s.Code == "email.found");

        Assert.Equal(Reliability.Confirmed, email.Reliability);
        Assert.Equal("https://www.bygg.no", email.Url); // "https://" added, so it's a working link
        Assert.Equal("post@bygg.no", email.Values["email"]);
    }

    // ---- The contact person: outdated roles and possibly new leaders ----

    [Theory]
    [InlineData(6, Reliability.Outdated)]   // not changed in 6 years: may no longer be true
    [InlineData(5, Reliability.Outdated)]   // exactly 5 years
    [InlineData(3, Reliability.Registry)]
    public void Contact_NotChangedForYears_MayBeOutdated(int yearsAgo, Reliability expected)
    {
        var company = FullCompany();
        company.ContactRoleUpdated = Today.AddYears(-yearsAgo);

        var contact = Assert.Single(SignalDetector.Detect(company), s => s.Code == "contact.named");

        Assert.Equal(expected, contact.Reliability);
        Assert.Equal(company.ContactRoleUpdated, contact.Date);
    }

    [Theory]
    [InlineData(-2, true)]    // changed 2 months ago: possibly a new leader
    [InlineData(-11, true)]
    [InlineData(-13, false)]  // more than a year ago: not news any more
    public void Contact_ChangedWithinAYear_IsATimingFact(int monthsAgo, bool expected)
    {
        var company = FullCompany();
        company.ContactRoleUpdated = Today.AddMonths(monthsAgo);

        var signals = SignalDetector.Detect(company);
        var newLeader = signals.SingleOrDefault(s => s.Code == "contact.recentlyChanged");

        Assert.Equal(expected, newLeader != null);
        if (newLeader != null)
        {
            Assert.Equal(SignalKind.Timing, newLeader.Kind);
            Assert.Equal(1, newLeader.Points);
            Assert.Equal("Daglig leder", newLeader.Values["role"]);
        }
    }

    [Fact]
    public void Contact_WithoutAChangeDate_IsJustRegistry()
    {
        var company = FullCompany();
        company.ContactRoleUpdated = null;

        var signals = SignalDetector.Detect(company);

        Assert.Equal(Reliability.Registry, Assert.Single(signals, s => s.Code == "contact.named").Reliability);
        Assert.DoesNotContain(signals, s => s.Code == "contact.recentlyChanged");
    }

    [Fact]
    public void Missing_ContactAndWebsite_AreReachFacts()
    {
        var signals = SignalDetector.Detect(new Company { OrgNumber = OrgNumber });

        Assert.Equal(SignalKind.Reach, Assert.Single(signals, s => s.Code == "contact.missing").Kind);
        Assert.Equal(SignalKind.Reach, Assert.Single(signals, s => s.Code == "website.missing").Kind);
        // Old points unchanged: these two are still the only signals, -1 each.
        Assert.Equal(-2, signals.Sum(s => s.Points));
    }

    [Fact]
    public void PointsFor_StillFindsFactsByTheirEnglishText()
    {
        // The English text is kept for Claude, Excel/CSV and the console.
        Assert.Equal(3, PointsFor(FullCompany(), "Large company"));
    }
}
