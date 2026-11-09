using ProspectResearch.Core.Events;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Core.Fit;

/// <summary>Why an event doesn't fit a customer (or that it does). Each "no" is counted under the list.</summary>
public enum FitReason
{
    /// <summary>It fits: show it.</summary>
    Fits,

    /// <summary>The work is outside the customer's delivery area (see DeliveryArea).</summary>
    OutsideArea,

    /// <summary>Nobody knows where the work is (no municipality or county from the source or a local buyer).</summary>
    PlaceUnknown,

    /// <summary>The contractor is bankrupt or being wound up.</summary>
    Bankrupt,

    /// <summary>A big contractor, and the customer hasn't asked to see those.</summary>
    BigContractor,

    /// <summary>The contractor's kind of work doesn't use anything the customer rents (or it isn't a contractor).</summary>
    WorkNotRented,

    /// <summary>
    /// A tender's or contract's kind of work (TenderRules, e.g. broadband or snow clearing) doesn't use anything
    /// the customer rents. These can be shown on request ("Vis skjulte"), with the reason.
    /// </summary>
    WorkKindNotRented,

    /// <summary>A job ad for work that isn't on a building site (office, sales, ...; SiteJobs, E7e).</summary>
    JobNotOnSite,

    /// <summary>A job ad, a new company or a new leader, and the customer hasn't switched those on.</summary>
    OpenersOff,
}

/// <summary>The fit filter's answer for one event: yes/no, why not, and how far it is from the nearest depot.</summary>
/// <param name="Reason">FitReason.Fits, or why not.</param>
/// <param name="Detail">For BigContractor: why it counts as big, e.g. "over 200 ansatte (Brønnøysund)".</param>
/// <param name="DistanceKm">Straight-line km from the nearest depot, if the work's municipality is known.</param>
/// <param name="NearestDepot">That depot.</param>
/// <param name="IsUnsure">
/// Shown, but nobody can tell whether the work uses what the customer rents (TenderFit said Unsure: the AI
/// couldn't tell, or a case the guide leaves open): tagged "usikker" (Q5).
/// </param>
public record FitResult(FitReason Reason, string? Detail = null, double? DistanceKm = null, Depot? NearestDepot = null,
    bool IsUnsure = false)
{
    /// <summary>True if the event should be shown.</summary>
    public bool Fits => Reason == FitReason.Fits;
}

/// <summary>
/// The fit filter (E5, PRODUCT_DIRECTION.md "Pipeline per search", step 1): a plain yes/no per event for one
/// customer, no points. In order:
/// 1. the work must be in the customer's delivery area (DeliveryArea: depots + radius; an unknown place is a
///    "no", counted);
/// 1b. job ads, new companies and new leaders only if the customer has switched them on (IncludeOpeners), and
///    job ads only for work on a building site (SiteJobs);
/// 2. the contractor must not be bankrupt or being wound up;
/// 3. the contractor must not be big, unless the customer wants to see those;
/// 4. the work must use something the customer rents: for tenders and contracts TenderFit (the hard rules,
///    the AI's verdict per rental type, or the kind of work; Q5), checked right after the place; for the rest,
///    and for contracts nobody can tell about, the contractor's industry (WorkTypes).
/// A contractor Brønnøysund hasn't been asked about yet passes 2–4 (it's looked up within a few hours). Step 2 of the pipeline (a recent event) and the order by
/// timing belong to the search (E6).
/// </summary>
public static class FitFilter
{
    /// <summary>Whether one event fits the customer, and if not, why.</summary>
    public static FitResult Check(EventRow row, CustomerProfile profile)
    {
        var area = DeliveryArea.Check(row, profile);

        // Tenders and contracts: the kind of work and the verdict for what the customer rents. (Null for job
        // ads, new companies and new leaders.)
        var work = row.Work ?? TenderRules.Classify(row.Event);
        var verdict = work == null ? null : TenderFit.Judge(work, profile.Rents);

        FitResult Result(FitReason reason, string? detail = null) =>
            new(reason, detail, area.DistanceKm, area.NearestDepot, reason == FitReason.Fits && verdict == Verdict.Unsure);

        if (!area.Known)
        {
            return Result(FitReason.PlaceUnknown);
        }
        if (!area.Inside)
        {
            return Result(FitReason.OutsideArea);
        }

        if (verdict == Verdict.No)
        {
            return Result(FitReason.WorkKindNotRented);
        }

        // Job ads, new companies and new leaders only when the customer has switched them on.
        var isOpener = row.Event.Type is EventType.JobAd or EventType.NewCompany or EventType.NewLeader;
        if (isOpener && !profile.IncludeOpeners)
        {
            return Result(FitReason.OpenersOff);
        }

        // Job ads: only jobs on a building site (by the ad's occupation code).
        if (row.Event.Type == EventType.JobAd && !SiteJobs.IsOnSite(row.Event.OccupationCode))
        {
            return Result(FitReason.JobNotOnSite);
        }

        var contractor = row.Contractor;
        if (row.Event.ContractorOrgNumber == null || contractor is not { Found: true })
        {
            return Result(FitReason.Fits); // no contractor, or not looked up yet
        }

        if (contractor.IsBankrupt || contractor.IsBeingWoundUp)
        {
            return Result(FitReason.Bankrupt);
        }

        if (!profile.IncludeBigContractors && BigContractors.Reason(contractor) is { } whyBig)
        {
            return Result(FitReason.BigContractor, whyBig);
        }

        // The work already said yes (or usikker); otherwise the contractor's industry decides.
        if (verdict != null)
        {
            return Result(FitReason.Fits);
        }
        // Job ads, new companies and new leaders use the stricter trade list (E7e).
        return WorkTypes.UsesAny(contractor.IndustryCode, profile.Rents, forOpener: isOpener)
            ? Result(FitReason.Fits)
            : Result(FitReason.WorkNotRented);
    }
}
