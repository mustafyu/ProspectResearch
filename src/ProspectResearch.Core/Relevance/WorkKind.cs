namespace ProspectResearch.Core.Relevance;

/// <summary>
/// What kind of work a tender or a contract is (E7b), worked out by TenderRules from its CPV codes and title.
/// The fit filter matches it against what a rental firm rents (Fit/WorkTypes): a broadband rollout needs
/// site huts and toilets, not scaffolding. Saved as text nowhere: it's worked out each time it's read, so
/// better rules apply to old events too.
/// </summary>
public enum WorkKind
{
    /// <summary>The rules can't tell (e.g. only the general code 45000000). Shown; the AI check (E7c) can decide.</summary>
    Unclear,

    /// <summary>New buildings and building structures (CPV 4521, 45223, roofs and special trades 4526).</summary>
    Building,

    /// <summary>Work inside or on existing buildings: alteration, installations, finishing (CPV 452627, 453, 454).</summary>
    Renovation,

    /// <summary>Roads, rail, bridges, pipelines, water, groundworks (CPV 451, 4522, 4523, 4524, 4525, 4534).</summary>
    CivilWorks,

    /// <summary>Demolition (CPV 45111, or "riving" in the title).</summary>
    Demolition,

    /// <summary>Electrical installation and lighting, e.g. street lights or LED (CPV 4531, 31; "LED", "belysning").</summary>
    ElectricalLighting,

    /// <summary>Telecom lines and broadband (CPV 452316, 452323, 32, 64; "bredbånd", "fiber").</summary>
    Telecom,

    /// <summary>Operation, maintenance, cleaning and snow clearing: services, not a building site (CPV 50, 77, 79, 90).</summary>
    Services,

    /// <summary>
    /// Installing or replacing lifts and elevators in buildings (CPV 45313; E7e). Elevator companies work inside
    /// the shaft, so no rental category uses it.
    /// </summary>
    ElevatorWork,
}

/// <summary>Where a WorkKind comes from, so the page can say why something was hidden.</summary>
public enum WorkKindBasis
{
    /// <summary>Nothing decided it (Unclear).</summary>
    None,

    /// <summary>A word in the title, e.g. "bredbånd".</summary>
    Title,

    /// <summary>A CPV code, e.g. "45231600".</summary>
    Cpv,

    /// <summary>The AI check (E7c), with a quote from the notice's text, e.g. "legging av fiberkabel".</summary>
    Ai,
}

/// <summary>
/// TenderRules' answer for one tender or contract: the kind of work, why (a title word or a CPV code), and
/// whether it's a framework agreement (shown with a "Rammeavtale" tag).
/// </summary>
/// <param name="Kind">The kind of work.</param>
/// <param name="Basis">What decided it.</param>
/// <param name="BasisValue">The word or code that decided it, e.g. "bredbånd" or "45231600"; null for None.</param>
/// <param name="IsFrameworkAgreement">True if the source or the title/description says it's a framework agreement.</param>
public record TenderClass(WorkKind Kind, WorkKindBasis Basis, string? BasisValue, bool IsFrameworkAgreement);
