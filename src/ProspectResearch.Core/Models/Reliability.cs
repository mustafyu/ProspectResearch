namespace ProspectResearch.Core.Models;

/// <summary>
/// How much a fact (Signal) can be trusted, so the salesperson knows what to double-check:
///   Confirmed = seen on the company's own website (e.g. its email address)
///   Registry  = from an official register (Brønnøysund, Regnskapsregisteret)
///   Outdated  = from a register, but not updated for so long that it may no longer be true
///               (e.g. a CEO role last changed more than 5 years ago)
/// </summary>
public enum Reliability
{
    Unknown,    // saved before facts had a reliability (old saved searches)
    Confirmed,
    Registry,
    Outdated,
}
