namespace ProspectResearch.Core.History;

/// <summary>
/// One row in the "My searches" list: a saved search without its (large) result snapshot.
/// SearchHistory.ListOwnedAsync reads only these columns, so the list stays fast with many searches.
/// </summary>
// A "record" is a short way to write a small class that just holds data.
public record SearchSummary(
    Guid Id,
    DateTime CreatedAt,
    SearchStatus Status,
    string MunicipalityNumber,
    string ProductDescription,
    int ProspectCount);
