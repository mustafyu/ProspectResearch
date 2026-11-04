namespace ProspectResearch.Tests.Collector;

/// <summary>
/// Small helpers the collector tests share: a pretend clock that's stuck at one moment, and a progress
/// reporter that keeps the lines in a list so a test can count them.
/// </summary>
internal static class CollectorTestHelpers
{
    /// <summary>"Today" in the collector tests: 4 November 2026, at noon Norwegian time (11:00 UTC).</summary>
    public static readonly DateOnly Today = new(2026, 11, 4);

    /// <summary>A clock that always says noon on Today.</summary>
    public static readonly TimeProvider Clock = ClockAt(new DateTimeOffset(2026, 11, 4, 11, 0, 0, TimeSpan.Zero));

    /// <summary>A clock that always says the given moment.</summary>
    public static TimeProvider ClockAt(DateTimeOffset now) => new FixedClock(now);

    // ": TimeProvider" builds on .NET's clock class; only "what time is it now?" is changed.
    private class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

/// <summary>Collects progress lines in a list.</summary>
internal class ListProgress(List<string> lines) : IProgress<string>
{
    public void Report(string value) => lines.Add(value);
}
