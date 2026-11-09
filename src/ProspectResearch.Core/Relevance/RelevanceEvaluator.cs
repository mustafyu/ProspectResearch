using System.Text.Json;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;

namespace ProspectResearch.Core.Relevance;

/// <summary>What today's code does with one notice for one rental type, and why.</summary>
public record RelevanceDecision(bool Shown, string Reason);

/// <summary>One rental type's score in a run.</summary>
/// <param name="Shown">Rows shown (that count for this type).</param>
/// <param name="WronglyShown">Shown, but labelled bad.</param>
/// <param name="Good">Rows labelled good.</param>
/// <param name="Missed">Labelled good, but hidden.</param>
/// <param name="UsikkerHidden">Labelled usikker (should be shown), but hidden.</param>
public record TypeScore(RentalCategory Rental, int Shown, int WronglyShown, int Good, int Missed, int UsikkerHidden)
{
    /// <summary>Of the rows shown, the share labelled good or usikker (1 when nothing is shown).</summary>
    public double Precision => Shown == 0 ? 1 : (double)(Shown - WronglyShown) / Shown;

    /// <summary>Of the rows labelled good, the share shown (1 when there are none).</summary>
    public double Recall => Good == 0 ? 1 : (double)(Good - Missed) / Good;
}

/// <summary>
/// One evaluation run: the scores per type, and every decision (notice ID → type → shown + reason), so the
/// next run can list exactly which rows changed. Saved as JSON next to the run's report in docs/test-runs/.
/// </summary>
public record RelevanceRun
{
    public required string Name { get; init; }
    public required DateOnly Date { get; init; }
    public required int Items { get; init; }
    public required List<TypeScore> Scores { get; init; }
    public required Dictionary<string, Dictionary<RentalCategory, RelevanceDecision>> Decisions { get; init; }

    /// <summary>The AI verdicts file the run used (relative to the repository root), or null for rules only.</summary>
    public string? VerdictsFile { get; init; }

    /// <summary>"A" or "B" if the run only measured one half of the set (RelevanceSet.HalfOf, Q7); null = the whole set.</summary>
    public string? Half { get; init; }

    /// <summary>Reads a saved run.</summary>
    public static RelevanceRun Load(string path) =>
        JsonSerializer.Deserialize<RelevanceRun>(File.ReadAllText(path), RelevanceSet.JsonOptions)!;

    /// <summary>Writes the run as JSON.</summary>
    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this, RelevanceSet.JsonOptions) + "\n");
}

/// <summary>One row whose decision changed between two runs.</summary>
public record RelevanceChange(string Id, string Title, RentalCategory Rental, RelevanceLabel Label, bool NowShown,
    string OldReason, string NewReason)
{
    /// <summary>True if the change moves the row towards its label (shown when it should be, or hidden when bad).</summary>
    public bool IsBetter => NowShown ? Label != RelevanceLabel.Bad : Label == RelevanceLabel.Bad;
}

/// <summary>
/// Measures the search's content decisions against the labelled test set (the quality review, 2026-11-09;
/// docs/RELEVANCE_GUIDE.md), so every change to rules, mappings or the AI prompt comes with numbers:
/// precision and recall per rental type, the rows that changed since the previous run, and a gate (precision
/// 80 %+, recall 90 %+, and no type worse than before). It runs the search's real FitFilter on each notice,
/// placed inside the delivery area, so only the content decides (distance and the big-contractor setting are
/// left out, as in the review). No database, no internet: everything comes from the set, and the AI's
/// verdicts (Q5) from a saved verdicts file (RelevanceSet.LoadVerdicts), so a run costs nothing.
/// The console's "evaluate-relevance" runs it and saves the run in docs/test-runs/.
/// </summary>
public static class RelevanceEvaluator
{
    /// <summary>The targets per type.</summary>
    public const double MinPrecision = 0.80;
    public const double MinRecall = 0.90;

    // A place every notice is "at", with a depot right there: the delivery area always says yes.
    private static readonly GeoPoint Here = new(59.91, 10.75);
    private static readonly Depot HereDepot = new("Test", "0301", Here);

    /// <summary>One notice of the set as the saved event the search reads (placed in Oslo, inside the area).</summary>
    public static TriggerEvent ToEvent(RelevanceItem item)
    {
        var (source, sourceId) = SplitId(item.Id);
        return new TriggerEvent
        {
            Source = source, SourceId = sourceId, Type = item.Type, Title = item.Title, BuyerName = item.BuyerName,
            CpvCodes = item.CpvCodes, Description = item.Description, IsFrameworkAgreement = item.IsFrameworkAgreement,
            ContractorOrgNumber = item.ContractorOrgNumber, CountyNumber = "03", MunicipalityNumber = "0301",
        };
    }

    /// <summary>
    /// What the search's code does today with one notice for one rental type. "verdict" = the AI's answer for
    /// it (Q5), if the run uses a verdicts file; otherwise the kind-of-work check saved when the set was made.
    /// </summary>
    public static RelevanceDecision Decide(RelevanceItem item, RentalCategory rental, RelevanceVerdict? verdict = null)
    {
        var e = ToEvent(item);
        var (source, sourceId) = (e.Source, e.SourceId);
        var check = verdict != null
            ? new TenderCheck
            {
                Source = source, SourceId = sourceId, Kind = verdict.Kind, Quote = verdict.Quote, Verdicts = verdict.Verdicts,
                IsEquipmentHire = verdict.IsEquipmentHire, Model = verdict.Model, TextHash = TenderCheck.HashOf(e),
            }
            : item.AiChecked
            ? new TenderCheck { Source = source, SourceId = sourceId, Kind = item.AiKind, Quote = item.AiQuote, TextHash = TenderCheck.HashOf(e) }
            : null;
        var work = TenderRules.Classify(e, check);
        var contractor = item.ContractorOrgNumber == null ? null : new Organisation
        {
            OrgNumber = item.ContractorOrgNumber, Found = item.ContractorFound, IndustryCode = item.ContractorIndustryCode,
            IsBankrupt = item.ContractorBankrupt, Name = item.Winners,
        };
        var row = new EventRow(e, "03", false, contractor, null, "0301", "Test", Here, WorkPlaceBasis.Source, work);
        var profile = new CustomerProfile
        {
            Rents = new HashSet<RentalCategory> { rental }, Depots = [HereDepot], RadiusKm = 30, IncludeBigContractors = true,
        };

        var fit = FitFilter.Check(row, profile);
        var basis = work == null ? "" : $" — {work.Kind} ({work.Basis}{(work.BasisValue is { } v ? $": {v}" : "")})";
        if (work != null && TenderFit.DecidedByAi(work))
        {
            basis = $" — AI {work.Ai!.For(rental).ToString().ToLowerInvariant()}{(work.Ai.Quote is { } q ? $": «{q}»" : "")}";
        }
        return new RelevanceDecision(fit.Fits, (fit.Fits ? (fit.IsUnsure ? "shown (usikker)" : "shown") : $"hidden: {fit.Reason}") + basis);
    }

    /// <summary>
    /// Runs today's code over the whole set; with the AI's verdicts (and the file they came from, for the
    /// record) if given.
    /// </summary>
    public static RelevanceRun Evaluate(IReadOnlyList<RelevanceItem> items, string name, DateOnly date,
        IReadOnlyDictionary<string, RelevanceVerdict>? verdicts = null, string? verdictsFile = null)
    {
        var decisions = items.ToDictionary(i => i.Id, i => Enum.GetValues<RentalCategory>()
            .ToDictionary(r => r, r => Decide(i, r, verdicts?.GetValueOrDefault(i.Id))));
        var scores = Enum.GetValues<RentalCategory>().Select(rental =>
        {
            int shown = 0, wrong = 0, good = 0, missed = 0, unsureHidden = 0;
            foreach (var item in items.Where(i => i.CountsFor(rental)))
            {
                var isShown = decisions[item.Id][rental].Shown;
                var label = item.Labels[rental];
                if (isShown) { shown++; if (label == RelevanceLabel.Bad) wrong++; }
                if (label == RelevanceLabel.Good) { good++; if (!isShown) missed++; }
                if (label == RelevanceLabel.Usikker && !isShown) unsureHidden++;
            }
            return new TypeScore(rental, shown, wrong, good, missed, unsureHidden);
        }).ToList();

        return new RelevanceRun
        {
            Name = name, Date = date, Items = items.Count, Scores = scores, Decisions = decisions,
            VerdictsFile = verdicts != null ? verdictsFile : null,
        };
    }

    /// <summary>The rows (that count) whose decision changed from the previous run to this one.</summary>
    public static List<RelevanceChange> Changes(RelevanceRun previous, RelevanceRun current, IReadOnlyList<RelevanceItem> items)
    {
        var changes = new List<RelevanceChange>();
        foreach (var item in items)
        {
            if (!previous.Decisions.TryGetValue(item.Id, out var before))
            {
                continue; // new in the set: nothing to compare with
            }
            foreach (var rental in Enum.GetValues<RentalCategory>().Where(item.CountsFor))
            {
                var now = current.Decisions[item.Id][rental];
                if (before.TryGetValue(rental, out var then) && then.Shown != now.Shown)
                {
                    changes.Add(new RelevanceChange(item.Id, item.Title, rental, item.Labels[rental], now.Shown, then.Reason, now.Reason));
                }
            }
        }
        return changes;
    }

    /// <summary>
    /// Why the run doesn't pass the gate: a type under the targets, or worse than the previous run. Empty = passes.
    /// </summary>
    public static List<string> GateFailures(RelevanceRun current, RelevanceRun? previous)
    {
        var failures = new List<string>();
        foreach (var score in current.Scores)
        {
            if (score.Precision < MinPrecision)
            {
                failures.Add($"{score.Rental}: precision {score.Precision:P0} is under {MinPrecision:P0}");
            }
            if (score.Recall < MinRecall)
            {
                failures.Add($"{score.Rental}: recall {score.Recall:P0} is under {MinRecall:P0}");
            }
            var before = previous?.Scores.FirstOrDefault(s => s.Rental == score.Rental);
            if (before != null && score.Precision < before.Precision - 1e-9)
            {
                failures.Add($"{score.Rental}: precision fell from {before.Precision:P0} to {score.Precision:P0}");
            }
            if (before != null && score.Recall < before.Recall - 1e-9)
            {
                failures.Add($"{score.Rental}: recall fell from {before.Recall:P0} to {score.Recall:P0}");
            }
        }
        return failures;
    }

    // "Doffin:2026-117171" → ("Doffin", "2026-117171").
    private static (string Source, string SourceId) SplitId(string id)
    {
        var colon = id.IndexOf(':');
        return colon < 0 ? ("", id) : (id[..colon], id[(colon + 1)..]);
    }
}
