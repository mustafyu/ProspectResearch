using ProspectResearch.Core.Overview;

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
}

/// <summary>The fit filter's answer for one event: yes/no, why not, and how far it is from the nearest depot.</summary>
/// <param name="Reason">FitReason.Fits, or why not.</param>
/// <param name="Detail">For BigContractor: why it counts as big, e.g. "over 200 ansatte (Brønnøysund)".</param>
/// <param name="DistanceKm">Straight-line km from the nearest depot, if the work's municipality is known.</param>
/// <param name="NearestDepot">That depot.</param>
public record FitResult(FitReason Reason, string? Detail = null, double? DistanceKm = null, Depot? NearestDepot = null)
{
    /// <summary>True if the event should be shown.</summary>
    public bool Fits => Reason == FitReason.Fits;
}

/// <summary>
/// The fit filter (E5, PRODUCT_DIRECTION.md "Pipeline per search", step 1): a plain yes/no per event for one
/// customer, no points. In order:
/// 1. the work must be in the customer's delivery area (DeliveryArea: depots + radius; an unknown place is a
///    "no", counted);
/// 2. the contractor must not be bankrupt or being wound up;
/// 3. the contractor must not be big, unless the customer wants to see those;
/// 4. the contractor's kind of work must use something the customer rents (WorkTypes).
/// Events without a contractor (an open tender, an award without a named winner) are only checked for the
/// place: every tender we collect is construction work. A contractor Brønnøysund hasn't been asked about yet
/// passes 2–4 (it's looked up within a few hours). Step 2 of the pipeline (a recent event) and the order by
/// timing belong to the search (E6).
/// </summary>
public static class FitFilter
{
    /// <summary>Whether one event fits the customer, and if not, why.</summary>
    public static FitResult Check(EventRow row, CustomerProfile profile)
    {
        var area = DeliveryArea.Check(row, profile);
        FitResult Result(FitReason reason, string? detail = null) => new(reason, detail, area.DistanceKm, area.NearestDepot);

        if (!area.Known)
        {
            return Result(FitReason.PlaceUnknown);
        }
        if (!area.Inside)
        {
            return Result(FitReason.OutsideArea);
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

        return WorkTypes.UsesAny(contractor.IndustryCode, profile.Rents)
            ? Result(FitReason.Fits)
            : Result(FitReason.WorkNotRented);
    }
}
