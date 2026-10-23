using System.Text.Json;
using System.Text.Json.Serialization;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Search;

namespace ProspectResearch.Core.History;

/// <summary>
/// Turns a search result into JSON text for the database, and back. Only what the results page and
/// the Excel/CSV downloads need is saved: the companies (with their signals and AI reasons), the warnings
/// and the AI usage.
/// Note: the companies are saved in our own C# shape (Company, Prospect...). If a property is renamed
/// later, old snapshots just come back with that one value empty.
/// </summary>
public static class SearchSnapshot
{
    // Enums (like a fact's Kind) are saved as text ("Timing"), not as numbers (2). Then adding or reordering
    // values later can't change the meaning of searches saved earlier.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() },
    };

    // What's actually saved. A separate shape (instead of the whole SearchResult) keeps the JSON small:
    // SearchResult's AI part also holds a second copy of all the companies, which we don't need.
    private record Snapshot(List<Prospect> Prospects, List<string> Warnings, AiUsage? Ai);

    private record AiUsage(string Model, long InputTokens, long OutputTokens, decimal EstimatedCostUsd);

    /// <summary>The result as JSON text.</summary>
    public static string ToJson(SearchResult result)
    {
        var ai = result.AiRanking == null
            ? null
            : new AiUsage(
                result.AiRanking.Model,
                result.AiRanking.InputTokens,
                result.AiRanking.OutputTokens,
                result.AiRanking.EstimatedCostUsd);

        return JsonSerializer.Serialize(new Snapshot(result.Prospects, result.Warnings, ai), JsonOptions);
    }

    /// <summary>The result again, from JSON made by ToJson.</summary>
    public static SearchResult FromJson(string json)
    {
        // "?? throw": if the JSON is just "null", that's a bug somewhere, so say so clearly.
        // Searches saved before facts had a kind, code etc. still load: those fields just get their defaults
        // (Kind and Reliability "Unknown", Code ""), and the website shows the fact's plain text then.
        var snapshot = JsonSerializer.Deserialize<Snapshot>(json, JsonOptions)
            ?? throw new InvalidDataException("The saved search result is empty.");

        var result = new SearchResult { Prospects = snapshot.Prospects };
        result.Warnings.AddRange(snapshot.Warnings);

        if (snapshot.Ai != null)
        {
            result.AiRanking = new AiRankingResult
            {
                Model = snapshot.Ai.Model,
                InputTokens = snapshot.Ai.InputTokens,
                OutputTokens = snapshot.Ai.OutputTokens,
                EstimatedCostUsd = snapshot.Ai.EstimatedCostUsd,
            };
        }

        return result;
    }
}
