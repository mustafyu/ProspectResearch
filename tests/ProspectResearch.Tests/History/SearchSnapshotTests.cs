using ProspectResearch.Core.AI;
using ProspectResearch.Core.History;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Search;
using ProspectResearch.Core.Signals;

namespace ProspectResearch.Tests.History;

/// <summary>
/// Tests for SearchSnapshot, which saves a search result as JSON text and reads it back.
/// Reopening a saved search must show exactly what the user saw, so everything has to survive the trip.
/// </summary>
public class SearchSnapshotTests
{
    // A result with everything filled in: company details, signals, an AI reason with evidence, warnings.
    private static SearchResult SampleResult()
    {
        var revenue = new Signal { Text = "High revenue: NOK 150 M in 2025", Points = 2, Source = DataSources.BrregAccounts };
        var bygg = new Prospect
        {
            Company = new Company
            {
                OrgNumber = "912345678",
                Name = "Bygg og Rør AS",
                EmployeeCount = 80,
                IndustryCode = "41.200",
                FoundedDate = new DateOnly(2005, 3, 14),
                ContactName = "Kari Nordmann",
                ContactRole = "Daglig leder",
                Website = "https://www.bygg.no",
                Email = "post@bygg.no",
                EmailSource = DataSources.CompanyWebsite,
                AccountsYear = 2025,
                Revenue = 150_000_000,
                PreviousRevenue = 120_000_000,
                Profit = -2_000_000,
            },
            Signals = [revenue],
            Reasons = [new Reason { Text = "Revenue is growing fast", Evidence = [revenue] }],
            Confidence = "high",
            GoodFit = true,
        };
        var maler = new Prospect { Company = new Company { OrgNumber = "998877665", Name = "Maler AS" } };

        var result = new SearchResult
        {
            Prospects = [bygg, maler],
            AiRanking = new AiRankingResult
            {
                Model = "claude-haiku-4-5",
                InputTokens = 1200,
                OutputTokens = 800,
                EstimatedCostUsd = 0.0052m, // "m" makes it a decimal: exact, like money should be
                RankedProspects = [bygg, maler],
            },
        };
        result.Warnings.Add("Couldn't reach www.bygg.no");
        return result;
    }

    // Save and load again, like writing to and reading from the database.
    private static SearchResult SaveAndLoad(SearchResult result)
    {
        return SearchSnapshot.FromJson(SearchSnapshot.ToJson(result));
    }

    [Fact]
    public void SaveAndLoad_KeepsTheCompaniesInOrder()
    {
        var loaded = SaveAndLoad(SampleResult());

        Assert.Equal(["Bygg og Rør AS", "Maler AS"], loaded.Prospects.Select(p => p.Company.Name));
    }

    [Fact]
    public void SaveAndLoad_KeepsEveryDetailOfEveryCompany()
    {
        var original = SampleResult();

        var loaded = SaveAndLoad(original);

        // Assert.Equivalent compares all properties, all the way down: company details, signals,
        // reasons and their evidence, confidence and the AI's verdict.
        Assert.Equivalent(original.Prospects, loaded.Prospects);
    }

    [Fact]
    public void SaveAndLoad_KeepsWarningsAndAiUsage()
    {
        var loaded = SaveAndLoad(SampleResult());

        Assert.Equal(["Couldn't reach www.bygg.no"], loaded.Warnings);
        Assert.NotNull(loaded.AiRanking);
        Assert.Equal("claude-haiku-4-5", loaded.AiRanking.Model);
        Assert.Equal(1200, loaded.AiRanking.InputTokens);
        Assert.Equal(800, loaded.AiRanking.OutputTokens);
        Assert.Equal(0.0052m, loaded.AiRanking.EstimatedCostUsd);
    }

    [Fact]
    public void SaveAndLoad_WithoutAi_StaysWithoutAi()
    {
        var result = SampleResult();
        result.AiRanking = null;

        Assert.Null(SaveAndLoad(result).AiRanking);
    }

    [Fact]
    public void ToJson_SavesEachCompanyOnlyOnce()
    {
        // The AI part of a result also lists all the companies; the snapshot must not save them twice.
        var json = SearchSnapshot.ToJson(SampleResult());

        // Split by the org number: one occurrence gives two pieces.
        Assert.Equal(2, json.Split("912345678").Length);
    }

    [Fact]
    public void SaveAndLoad_KeepsTheStructureOfEveryFact()
    {
        // Real facts from the rules, with kind, code, values, date, link and reliability.
        var company = new Company { OrgNumber = "912345678", Name = "Bygg AS", EmployeeCount = 80, IndustryCode = "41.000",
            AccountsYear = 2025, Revenue = 125_000_000, PreviousRevenue = 100_000_000 };
        var result = new SearchResult { Prospects = [new Prospect { Company = company, Signals = SignalDetector.Detect(company) }] };

        var loaded = SaveAndLoad(result);

        Assert.Equivalent(result.Prospects[0].Signals, loaded.Prospects[0].Signals);
        Assert.Contains(loaded.Prospects[0].Signals, s => s.Kind == SignalKind.Timing && s.Code == "growth.fast");
    }

    [Fact]
    public void FromJson_SearchSavedBeforeFactsHadKinds_StillLoads()
    {
        // The shape of a snapshot saved before 2026-10-23: signals with only Text, Points and Source.
        const string oldJson = """
            {"Prospects":[{"Company":{"OrgNumber":"912345678","Name":"Bygg AS"},
              "Signals":[{"Text":"Large company: 80 employees","Points":3,"Source":"Brønnøysundregistrene"}],
              "Reasons":[],"Confidence":"","GoodFit":null}],
             "Warnings":[],"Ai":null}
            """;

        var signal = Assert.Single(SearchSnapshot.FromJson(oldJson).Prospects[0].Signals);

        Assert.Equal("Large company: 80 employees", signal.Text);
        Assert.Equal(SignalKind.Unknown, signal.Kind);       // the website shows the plain text for these
        Assert.Equal(Reliability.Unknown, signal.Reliability);
        Assert.Equal("", signal.Code);
        Assert.Empty(signal.Values);
    }

    [Fact]
    public void FromJson_EmptySnapshot_SaysSoClearly()
    {
        Assert.Throws<InvalidDataException>(() => SearchSnapshot.FromJson("null"));
    }
}
