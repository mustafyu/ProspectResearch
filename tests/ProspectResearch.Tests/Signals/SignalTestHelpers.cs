using ProspectResearch.Core.Models;
using ProspectResearch.Core.Signals;

namespace ProspectResearch.Tests.Signals;

/// <summary>
/// Shared helpers for the SignalDetector tests (SignalDetectorTests and SignalDetectorAccountsTests).
/// SignalDetector always runs all its rules, so every company also gets signals from rules a test
/// isn't about (for example "No website found"). These helpers pick out the one signal a test is about,
/// by words in its text.
/// The test files use them with "using static", so they can write PointsFor(...) instead of
/// SignalTestHelpers.PointsFor(...).
/// </summary>
internal static class SignalTestHelpers
{
    /// <summary>
    /// The points of the one signal whose text contains these words, or null if there's no such signal.
    /// </summary>
    public static int? PointsFor(Company company, string words)
    {
        var matches = SignalDetector.Detect(company).Where(s => s.Text.Contains(words)).ToList();

        // Assert.Single fails the test if there's more than one match, and otherwise gives back that one.
        return matches.Count == 0 ? null : Assert.Single(matches).Points;
    }

    /// <summary>
    /// The one signal whose text contains these words. The test fails if there isn't exactly one.
    /// </summary>
    public static Signal SignalAbout(Company company, string words)
    {
        return Assert.Single(SignalDetector.Detect(company), s => s.Text.Contains(words));
    }
}
