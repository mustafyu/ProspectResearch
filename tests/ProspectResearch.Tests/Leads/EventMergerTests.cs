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
}
