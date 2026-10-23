namespace ProspectResearch.Core.Models;

/// <summary>
/// What a fact (Signal) says about a company, so the website can group facts and later let the user
/// say what matters most to them:
///   Fit    = does the company match who the salesperson sells to? (size, type of work, age, revenue)
///   Timing = is something happening now that makes it a good moment? (growth, a possible new leader)
///   Reach  = can the salesperson get hold of the right person? (contact person, email, website)
///   Risk   = is there a reason to be careful? (very new, shrinking, loss-making)
/// </summary>
public enum SignalKind
{
    Unknown,    // saved before facts had kinds (old saved searches): the website shows the plain text then
    Fit,
    Timing,
    Reach,
    Risk,
}
