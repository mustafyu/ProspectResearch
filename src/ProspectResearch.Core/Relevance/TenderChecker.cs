using System.Text.RegularExpressions;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Leads;

namespace ProspectResearch.Core.Relevance;

/// <summary>What one run of the AI check did.</summary>
/// <param name="Candidates">Notices to check: recent, no hard rule decides them, not checked in this version yet.</param>
/// <param name="Checked">How many got an answer (saved).</param>
/// <param name="Decided">Of those, how many the AI could sort (a kind with a quote found in the text).</param>
/// <param name="Calls">Calls to Claude.</param>
/// <param name="CostNok">What those calls cost.</param>
/// <param name="StoppedAtLimit">True if it stopped because the next call could pass the monthly limit.</param>
/// <param name="Problems">Calls whose answer couldn't be used (cut off, declined, unreadable): retried next run.</param>
public record TenderCheckSummary(int Candidates, int Checked, int Decided, int Calls, decimal CostNok, bool StoppedAtLimit, int Problems)
{
    public override string ToString() =>
        $"AI check: {Candidates} to check, {Checked} checked ({Decided} sorted), {Calls} calls, NOK {CostNok:0.00}"
        + (Problems > 0 ? $", {Problems} unusable answers" : "")
        + (StoppedAtLimit ? ", STOPPED at the monthly limit" : "");
}

/// <summary>
/// The AI check (E7c, Q5): asks the AI about the tenders and contracts that no hard rule decides (TenderRules:
/// not obvious junk, not equipment hire, ...): the kind of work and a verdict per rental type. Saves its
/// answers (TenderChecks), which EventOverview then uses.
/// - Only what the search can show: open tenders until their deadline and recent contracts (LeadSearch.IsRecent).
/// - Each notice once (an award with three winners is one notice), and again only if its text changes.
/// - BatchSize notices per call; before each call, the most it can cost is checked against the monthly limit
///   (AiSpending, a hard stop), and every call's real cost is logged.
/// - An answer only counts if its quote is really in the notice's text; otherwise the notice stays unclear
///   (and shown). Nothing is hidden because the AI failed or the limit was reached.
/// The API's CollectorWorker runs it after the tender sources; the console's "check-tenders" by hand.
/// </summary>
public class TenderChecker
{
    /// <summary>Notices per call to the AI.</summary>
    public const int BatchSize = 20;

    // How far back to read: open tenders can be published months before their deadline (like LeadSearch).
    private const int ReadBackDays = 180;

    private readonly ITenderClassifier _classifier;
    private readonly EventStore _events;
    private readonly TenderCheckStore _checks;
    private readonly AiSpending _spending;
    private readonly TimeProvider _clock;

    public TenderChecker(ITenderClassifier classifier, EventStore events, TenderCheckStore checks, AiSpending spending,
        TimeProvider? clock = null)
    {
        _classifier = classifier;
        _events = events;
        _checks = checks;
        _spending = spending;
        _clock = clock ?? TimeProvider.System;
    }

    /// <summary>
    /// The notices that need a check now, one event per notice: recent tenders and contracts that no hard rule
    /// decides and that have no check of their current text (in this version).
    /// </summary>
    public async Task<List<TriggerEvent>> ListToCheckAsync()
    {
        var today = CollectionPlan.TodayInNorway(_clock);
        var events = await _events.ListPublishedSinceAsync(today.AddDays(-ReadBackDays));
        var checks = await _checks.GetAllAsync();

        return events
            .Where(e => e.Type is EventType.OpenTender or EventType.ContractWon)
            .Where(e => LeadSearch.IsRecent(e, today))
            .Where(e => TenderRules.Classify(e) is { IsHardRule: false })
            .Where(e => !checks.TryGetValue((e.Source, e.SourceId), out var check) || check.TextHash != TenderCheck.HashOf(e))
            .GroupBy(e => (e.Source, e.SourceId))
            .Select(g => g.First())
            .ToList();
    }

    /// <summary>The most the next run can cost, if every batch is checked (for "check-tenders --dry-run").</summary>
    public decimal MaxCostNok(IReadOnlyList<TriggerEvent> toCheck)
    {
        return toCheck.Chunk(BatchSize).Sum(batch => _classifier.MaxCostNok(ToCheck(batch)));
    }

    /// <summary>
    /// Checks the notices that need it (at most "max" of them, e.g. 3 for a first test), batch by batch, and
    /// saves the answers. Stops before a call that could pass the monthly limit. Throws
    /// TenderCheckFailedException if the AI can't be reached (what was saved before stays saved).
    /// </summary>
    public async Task<TenderCheckSummary> CheckAsync(IProgress<string>? progress = null, int? max = null,
        CancellationToken cancellationToken = default)
    {
        var toCheck = await ListToCheckAsync();
        if (max is { } limit)
        {
            toCheck = toCheck.Take(limit).ToList();
        }

        int checkedCount = 0, decided = 0, calls = 0, problems = 0;
        var cost = 0m;
        var stoppedAtLimit = false;

        foreach (var batch in toCheck.Chunk(BatchSize))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tenders = ToCheck(batch);

            if (!await _spending.CanSpendAsync(_classifier.MaxCostNok(tenders)))
            {
                stoppedAtLimit = true;
                progress?.Report($"Stopped: the next call could pass the monthly AI limit of NOK {_spending.MonthlyLimitNok:0}.");
                break;
            }

            var result = await _classifier.ClassifyAsync(tenders, cancellationToken);
            calls++;
            cost += result.CostNok;
            // Paid for even when the answer can't be used, so it's always logged.
            await _spending.LogAsync("tenderCheck", result.Model, result.InputTokens, result.OutputTokens, result.CostNok);

            if (result.Problem != null)
            {
                problems++;
                progress?.Report($"AI answer not used ({result.Problem}); these notices are tried again next run.");
                continue;
            }

            var checks = Checks(batch, tenders, result);
            await _checks.SaveAsync(checks);
            checkedCount += checks.Count;
            decided += checks.Count(c => c.Kind != null);
            progress?.Report($"AI check: {checkedCount} of {toCheck.Count} notices, NOK {cost:0.00} so far");
        }

        return new TenderCheckSummary(toCheck.Count, checkedCount, decided, calls, cost, stoppedAtLimit, problems);
    }

    // The batch's notices as the AI reads them, with short IDs ("1", "2", ...) for this call.
    private static List<TenderToCheck> ToCheck(IReadOnlyList<TriggerEvent> batch)
    {
        return batch.Select((e, i) => new TenderToCheck((i + 1).ToString(), e.Title, e.Description, e.CpvCodes)).ToList();
    }

    // The answers as checks to save. A notice the AI didn't answer about isn't saved (tried again next run).
    private List<TenderCheck> Checks(IReadOnlyList<TriggerEvent> batch, List<TenderToCheck> tenders, ClassifierResult result)
    {
        var answers = result.Answers.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First());
        var checks = new List<TenderCheck>();
        for (var i = 0; i < batch.Count; i++)
        {
            if (answers.TryGetValue(tenders[i].Id, out var answer))
            {
                checks.Add(ToCheck(batch[i], answer, result.Model, _clock.GetUtcNow().UtcDateTime));
            }
        }
        return checks;
    }

    /// <summary>
    /// One answer as the check to save. An answer whose quote isn't in the notice's text counts as "couldn't
    /// tell": no kind, no hire flag, and every verdict "unsure" (shown, tagged "usikker"). Also used for the
    /// test set (the console's "check-relevance-set"), so it's judged exactly like the real thing.
    /// </summary>
    public static TenderCheck ToCheck(TriggerEvent e, TenderAnswer answer, string model, DateTime checkedAtUtc)
    {
        var quoteFound = answer.Quote != null && IsInText(answer.Quote, e);
        var verdicts = quoteFound
            ? answer.Verdicts
            : Enum.GetValues<RentalCategory>().ToDictionary(r => r, _ => Verdict.Unsure);
        return new TenderCheck
        {
            Source = e.Source,
            SourceId = e.SourceId,
            TextHash = TenderCheck.HashOf(e),
            Kind = quoteFound ? answer.Kind : null,
            Quote = quoteFound ? answer.Quote : null,
            Verdicts = verdicts == null ? null : TenderCheck.FormatVerdicts(verdicts),
            IsEquipmentHire = quoteFound && answer.IsEquipmentHire,
            Model = model,
            CheckedAt = checkedAtUtc,
        };
    }

    /// <summary>
    /// True if the quote is in the notice's title or description, ignoring upper/lower case and extra spaces.
    /// A quote that isn't there could be made up, so it doesn't count.
    /// </summary>
    public static bool IsInText(string quote, TriggerEvent e)
    {
        var wanted = Normalise(quote);
        return wanted.Length > 0 && Normalise($"{e.Title} {e.Description}").Contains(wanted);
    }

    // Lower case, and every run of whitespace as one space; quotation marks around a quote are dropped.
    private static string Normalise(string text)
    {
        return Regex.Replace(text.Trim().Trim('"', '«', '»', '“', '”').ToLowerInvariant(), @"\s+", " ");
    }
}
