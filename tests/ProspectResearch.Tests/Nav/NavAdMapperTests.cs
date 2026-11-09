using System.Text.Json;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Nav;
using ProspectResearch.Core.Organisations;

namespace ProspectResearch.Tests.Nav;

/// <summary>
/// Tests for NavAdMapper on real NAV ads saved in Fixtures/ (contact persons and ad texts removed): the event
/// names the company (the branch's parent), takes the county from where the job is, and reads the dates.
/// </summary>
public class NavAdMapperTests
{
    // Sawi Bygg's branch in Bærum (as Brønnøysund has it): a contractor whose company is 915789870.
    private static readonly Organisation SawiBranch = new()
    {
        OrgNumber = "915819109", Found = true, IsSubUnit = true, ParentOrgNumber = "915789870",
        Name = "SAWI BYGG AS", IndustryCode = "41.000", CountyNumber = "32",
    };

    private static readonly DateTimeOffset ChangedAt = new(2026, 11, 4, 7, 36, 0, TimeSpan.FromHours(1));

    private static NavAdContent Content(string uuid)
    {
        var json = File.ReadAllText(FakeNav.FixturePath($"nav-entry-{uuid}.json"));
        return JsonSerializer.Deserialize<NavAdEntry>(json)!.Content!;
    }

    [Fact]
    public void Ad_BecomesAJobAd_ForTheCompany_NotTheBranch()
    {
        const string uuid = "6d76d298-d567-4662-a7a2-4a0d9db4c86f";

        var jobAd = NavAdMapper.ToEvent(uuid, Content(uuid), SawiBranch, ChangedAt)!;

        Assert.Equal(EventType.JobAd, jobAd.Type);
        Assert.Equal(DataSources.Nav, jobAd.Source);
        Assert.Equal(uuid, jobAd.SourceId);
        Assert.Equal($"https://arbeidsplassen.nav.no/stillinger/stilling/{uuid}", jobAd.SourceUrl);
        Assert.Equal("Snekker", jobAd.Title);
        Assert.Equal(("915789870", "Sawi Bygg As"), (jobAd.ContractorOrgNumber, jobAd.ContractorName));
        Assert.Equal(new DateOnly(2026, 11, 4), jobAd.PublishedOn);
        Assert.Equal(new DateOnly(2026, 11, 25), jobAd.Deadline); // the application deadline
        Assert.Equal("32", jobAd.CountyNumber);                    // AKERSHUS, from the ad's work place
        Assert.Equal("", jobAd.BuyerName);
    }

    [Fact]
    public void Ad_WithSeveralWorkPlaces_TakesTheFirst()
    {
        const string uuid = "229d7713-2236-40c6-989e-d62f12529ca0"; // Akershus and Oslo

        Assert.Equal("32", NavAdMapper.ToEvent(uuid, Content(uuid), SawiBranch, ChangedAt)!.CountyNumber);
    }

    [Fact]
    public void Deadline_Snarest_IsLeftEmpty()
    {
        const string uuid = "01782521-9832-40f4-8e47-a82f78e207fc"; // "applicationDue": "Snarest"

        Assert.Null(NavAdMapper.ToEvent(uuid, Content(uuid), SawiBranch, ChangedAt)!.Deadline);
    }

    [Fact]
    public void Ad_WithoutAWorkPlaceCounty_UsesWhereTheBranchIs()
    {
        var content = new NavAdContent { Title = "Tømrer", Employer = new NavEmployer { Name = "Sawi Bygg As" } };

        Assert.Equal("32", NavAdMapper.ToEvent("x", content, SawiBranch, ChangedAt)!.CountyNumber);
    }

    [Fact]
    public void Ad_WithoutTitle_GivesNoEvent()
    {
        Assert.Null(NavAdMapper.ToEvent("x", new NavAdContent { Employer = new NavEmployer() }, SawiBranch, ChangedAt));
    }

    [Fact]
    public void TheOccupationCode_IsTheStyrk08Code()
    {
        const string uuid = "6d76d298-d567-4662-a7a2-4a0d9db4c86f";
        var content = Content(uuid);
        content.Categories =
        [
            new NavCategory { Type = "ESCO", Code = "http://data.europa.eu/esco/occupation/x" },
            new NavCategory { Type = "STYRK08", Code = "7115" },
        ];

        Assert.Equal("7115", NavAdMapper.ToEvent(uuid, content, SawiBranch, ChangedAt)!.OccupationCode);
        content.Categories = null;
        Assert.Null(NavAdMapper.ToEvent(uuid, content, SawiBranch, ChangedAt)!.OccupationCode);
    }
}
