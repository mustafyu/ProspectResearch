namespace ProspectResearch.Core.Organisations;

/// <summary>
/// What Brønnøysund says about one organisation that appears in our events: an award winner (contractor)
/// or a buyer. One row in the "Organisations" table, kept fresh by OrganisationUpdater (looked up again
/// after a week). The events themselves stay exactly as the sources wrote them; facts that need
/// Brønnøysund (the county from a buyer's address, the "Ny i området" tag) are worked out when the events
/// are read (see Overview/EventOverview).
/// </summary>
public class Organisation
{
    // Industry code groups for construction: 41 buildings, 42 civil engineering, 43 specialised trades.
    private static readonly string[] ContractorIndustryGroups = ["41", "42", "43"];

    // Organisation forms of local public bodies: municipality, county authority, municipal and county
    // enterprises, inter-municipal company. Their address tells where they build; national bodies
    // (Statsbygg, Forsvarsbygg, Statens vegvesen, ...) build all over Norway, so theirs doesn't.
    private static readonly HashSet<string> LocalPublicForms = ["KOMM", "FYLK", "KF", "FKF", "IKS"];

    /// <summary>The 9-digit org number (the key).</summary>
    public string OrgNumber { get; set; } = "";

    /// <summary>False if Brønnøysund has no unit with this number (a typo in the notice, or deleted).</summary>
    public bool Found { get; set; }

    /// <summary>True if the number is a sub-unit (underenhet, a branch), not a main unit.</summary>
    public bool IsSubUnit { get; set; }

    /// <summary>For a sub-unit: the org number of the company it belongs to. NAV's job ads give the branch's
    /// number, so this links an ad to the same company as its contracts.</summary>
    public string? ParentOrgNumber { get; set; }

    public string? Name { get; set; }

    /// <summary>Brønnøysund's code for the kind of organisation: "AS", "ENK", "KOMM", "FYLK", ...</summary>
    public string? OrganisationForm { get; set; }

    /// <summary>The main industry code, e.g. "42.130" (bridges and tunnels).</summary>
    public string? IndustryCode { get; set; }

    /// <summary>Where it's registered: the business address (a sub-unit: its location) as a 4-digit number.</summary>
    public string? MunicipalityNumber { get; set; }

    /// <summary>The municipality's name as Brønnøysund writes it, e.g. "KONGSBERG".</summary>
    public string? MunicipalityName { get; set; }

    /// <summary>The county of that address (the municipality number's first 2 digits), e.g. "33".</summary>
    public string? CountyNumber { get; set; }

    public int? EmployeeCount { get; set; }

    /// <summary>Contractors only: revenue in NOK from the latest annual accounts (Regnskapsregisteret), and
    /// the year. Null if there are no accounts (new companies, foreign branches). Used for "big contractor".</summary>
    public long? RevenueNok { get; set; }
    public int? RevenueYear { get; set; }

    /// <summary>Contractors only, from the same accounts: profit after tax (negative = a loss), and the
    /// revenue the year before (null if that year is missing). Used for the risk flag (Leads/RiskRule).</summary>
    public long? ProfitNok { get; set; }
    public long? PreviousRevenueNok { get; set; }

    public bool IsBankrupt { get; set; }

    /// <summary>Being wound up (avvikling), voluntarily or by force.</summary>
    public bool IsBeingWoundUp { get; set; }

    /// <summary>
    /// The counties where the organisation has sub-units (branches), as "03,46", for "Ny i området".
    /// Only looked up for contractors; empty for others.
    /// </summary>
    public string SubUnitCounties { get; set; } = "";

    /// <summary>
    /// The municipalities where the organisation has sub-units (branches), as "1506,4601": the "Ny i området"
    /// rule measures the distance from these to the work. Only looked up for contractors; empty for others.
    /// </summary>
    public string SubUnitMunicipalities { get; set; } = "";

    /// <summary>When we last asked Brønnøysund (UTC).</summary>
    public DateTime FetchedAt { get; set; }

    /// <summary>A contractor: its main industry code is in group 41, 42 or 43.</summary>
    public bool IsContractor => IndustryCode != null && ContractorIndustryGroups.Any(IndustryCode.StartsWith);

    /// <summary>A municipality, county authority or their enterprises (see LocalPublicForms above).</summary>
    public bool IsLocalPublicBody => OrganisationForm != null && LocalPublicForms.Contains(OrganisationForm);

    /// <summary>Whether it has a sub-unit (branch) in this county.</summary>
    public bool HasSubUnitIn(string countyNumber)
    {
        return SubUnitCounties.Split(',', StringSplitOptions.RemoveEmptyEntries).Contains(countyNumber);
    }
}
