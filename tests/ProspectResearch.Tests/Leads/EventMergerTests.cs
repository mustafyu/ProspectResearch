using ProspectResearch.Core.Events;
using ProspectResearch.Core.Leads;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Overview;

namespace ProspectResearch.Tests.Leads;

/// <summary>
/// Tests for EventMerger: the same tender or award from TED and Doffin becomes one lead event with both
/// links and Doffin's (Norwegian) title, but only when it's safe: never two events from one source, never
/// when a source has two candidates, never awards far apart in time.
/// </summary>
public class EventMergerTests
{
    private static readonly DateOnly Deadline = new(2026, 12, 14);

    private static EventRow Row(string source, string id, EventType type, string title, DateOnly? deadline = null,
        string buyer = "964983003", string? winner = null, DateOnly? published = null, decimal? value = null) => new(
        new TriggerEvent
        {
            Source = source, SourceId = id, SourceUrl = $"https://{source.ToLowerInvariant()}.example/{id}", Type = type, Title = title,
            PublishedOn = published ?? new DateOnly(2026, 11, 4), Deadline = deadline, BuyerOrgNumber = buyer,
            ContractorOrgNumber = winner, ValueNok = value,
        },
        "15", false, null, null);

    [Fact]
    public void TheSameTender_OnTedAndDoffin_IsMerged_WithDoffinsTitle()
    {
        var merged = EventMerger.Merge(
        [
            Row(DataSources.Ted, "1-2026", EventType.OpenTender, "Sundgotmarka nursery", Deadline, value: 40_000_000),
            Row(DataSources.Doffin, "2026-1", EventType.OpenTender, "Sundgotmarka barnehage", Deadline),
        ]);

        var tender = Assert.Single(merged);
        Assert.Equal("Sundgotmarka barnehage", tender.Title);
        Assert.Equal([DataSources.Doffin, DataSources.Ted], tender.Sources.Select(s => s.Source));
        Assert.Equal(40_000_000m, tender.ValueNok); // Doffin had none: TED's is kept
    }

    [Fact]
    public void TwoTendersFromOneBuyer_WithTheSameDeadline_AreNotMerged()
    {
        // Two Doffin tenders and one TED tender match: which TED one belongs to which? Don't guess.
        var merged = EventMerger.Merge(
        [
            Row(DataSources.Doffin, "2026-1", EventType.OpenTender, "Skole A", Deadline),
            Row(DataSources.Doffin, "2026-2", EventType.OpenTender, "Skole B", Deadline),
            Row(DataSources.Ted, "1-2026", EventType.OpenTender, "School A", Deadline),
        ]);

        Assert.Equal(3, merged.Count);
    }

    [Fact]
    public void TheSameAward_CloseInTime_IsMerged_ButNotMonthsApart()
    {
        var close = EventMerger.Merge(
        [
            Row(DataSources.Doffin, "2026-9", EventType.ContractWon, "Bru", winner: "914366240", published: new DateOnly(2026, 10, 20)),
            Row(DataSources.Ted, "9-2026", EventType.ContractWon, "Bridge", winner: "914366240", published: new DateOnly(2026, 10, 24)),
        ]);
        var farApart = EventMerger.Merge(
        [
            Row(DataSources.Doffin, "2026-9", EventType.ContractWon, "Bru", winner: "914366240", published: new DateOnly(2026, 3, 1)),
            Row(DataSources.Ted, "9-2026", EventType.ContractWon, "Bridge", winner: "914366240", published: new DateOnly(2026, 10, 24)),
        ]);

        Assert.Single(close);
        Assert.Equal(2, farApart.Count);
    }

    [Fact]
    public void OtherEvents_PassThrough()
    {
        var merged = EventMerger.Merge(
        [
            Row(DataSources.Nav, "ad-1", EventType.JobAd, "Tømrer", winner: "914366240"),
            Row(DataSources.Doffin, "2026-1", EventType.OpenTender, "Skole", deadline: null), // no deadline: never merged
        ]);

        Assert.Equal(2, merged.Count);
    }

    // ---- E7d: duplicates found in the real lists ----

    [Fact]
    public void ATenderPublishedAgainBySameSource_IsShownOnce_TheNewestNotice()
    {
        var merged = EventMerger.Merge(
        [
            Row(DataSources.Doffin, "2026-1", EventType.OpenTender, "E0015EBE - Klostergarasjen - rehabilitering", new DateOnly(2026, 11, 9), published: new DateOnly(2026, 10, 20)),
            Row(DataSources.Doffin, "2026-2", EventType.OpenTender, "E0015EBE – Klostergarasjen – rehabilitering", new DateOnly(2026, 11, 11), published: new DateOnly(2026, 10, 28)),
        ]);

        var tender = Assert.Single(merged);
        Assert.Equal(new DateOnly(2026, 11, 11), tender.Deadline); // the newer notice moved the deadline
    }

    [Fact]
    public void TwoDifferentTendersWithTheSameTitle_FromDifferentBuyers_StayTwo()
    {
        var merged = EventMerger.Merge(
        [
            Row(DataSources.Doffin, "2026-1", EventType.OpenTender, "Rammeavtale tømrertjenester", Deadline, buyer: "964983003"),
            Row(DataSources.Doffin, "2026-2", EventType.OpenTender, "Rammeavtale tømrertjenester", Deadline, buyer: "938583986"),
        ]);

        Assert.Equal(2, merged.Count);
    }

    [Fact]
    public void TedAndDoffin_WithTheSameProjectNumber_AreMerged_EvenWithDifferentDeadlines()
    {
        var merged = EventMerger.Merge(
        [
            Row(DataSources.Doffin, "2026-1", EventType.OpenTender, "1263101 UiO HSH Fasaderehabilitering - Totalentreprise", new DateOnly(2026, 11, 10)),
            Row(DataSources.Ted, "1-2026", EventType.OpenTender, "1263101 UiO HSH Facade renovation - Turnkey contract", new DateOnly(2026, 11, 12)),
        ]);

        var tender = Assert.Single(merged);
        Assert.Equal([DataSources.Doffin, DataSources.Ted], tender.Sources.Select(s => s.Source));
    }

    [Fact]
    public void TwoTendersOnTheSameDeadline_AreToldApart_ByTheirProjectNumbers()
    {
        var merged = EventMerger.Merge(
        [
            Row(DataSources.Doffin, "2026-1", EventType.OpenTender, "Entreprise 2571 Himlingsarbeider 1 - Nye Aker", Deadline),
            Row(DataSources.Doffin, "2026-2", EventType.OpenTender, "Entreprise 2572 Himlingsarbeider 2 - Nye Aker", Deadline),
            Row(DataSources.Ted, "1-2026", EventType.OpenTender, "Contract 2571 Ceiling works 1 - New Aker", Deadline),
            Row(DataSources.Ted, "2-2026", EventType.OpenTender, "Contract 2572 Ceiling works 2 - New Aker", Deadline),
        ]);

        Assert.Equal(["Entreprise 2571 Himlingsarbeider 1 - Nye Aker", "Entreprise 2572 Himlingsarbeider 2 - Nye Aker"],
            merged.Select(e => e.Title).Order());
        Assert.All(merged, e => Assert.Equal(2, e.Sources.Count));
    }

    [Fact]
    public void ProjectNumbers_AreCodesWithDigits_NotYears()
    {
        Assert.Equal(["U2940", "EFU-10988"], EventMerger.ProjectNumbers("U2940 EFU-10988 Storetveit skole - anskaffelse"));
        Assert.Equal(["114-BYM-2025"], EventMerger.ProjectNumbers("114-BYM-2025 - Anskaffelse av entreprenør"));
        Assert.Empty(EventMerger.ProjectNumbers("Brøyting og strøing 2026"));
        Assert.Empty(EventMerger.ProjectNumbers("Rv.13 Freim - Djupevik")); // "13" is too short
    }
}
