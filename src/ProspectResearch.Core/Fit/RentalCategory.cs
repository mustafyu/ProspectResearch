namespace ProspectResearch.Core.Fit;

/// <summary>
/// What an equipment rental firm rents out (PRODUCT_DIRECTION.md, the MVP customers). The customer picks
/// these in their setup; WorkTypes says which contractors need each one. Saved as text if ever stored.
/// </summary>
public enum RentalCategory
{
    /// <summary>Lifts and work platforms (lift, arbeidsplattform).</summary>
    Lifts,

    /// <summary>Site huts and site setup (brakkerigg, anleggsbrakker).</summary>
    SiteHuts,

    /// <summary>Scaffolding (stillas).</summary>
    Scaffolding,

    /// <summary>Dehumidifiers and building dryers (byggtørkere, avfuktere).</summary>
    Dehumidifiers,

    /// <summary>Site toilets (anleggstoaletter).</summary>
    Toilets,

    /// <summary>Lighting towers (lysmaster).</summary>
    LightingTowers,
}
