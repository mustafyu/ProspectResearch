using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using ProspectResearch.Core.AI;

namespace ProspectResearch.Core.Relevance;

/// <summary>
/// Asks Claude (Haiku, the cheapest model) what kind of work some tender notices are (E7c), all in one call:
/// only the notices' public text goes out (title, CPV codes and the short description, already without e-mail
/// addresses and phone numbers). The answer is structured JSON: for each notice a kind from WorkKind and a
/// short quote copied from its text. TenderChecker then drops answers whose quote isn't in the text.
/// Thinking is switched off and the answer is short, so a call of 20 notices costs a few øre.
/// The API key comes from ANTHROPIC_API_KEY (never logged or printed).
/// </summary>
public class ClaudeTenderClassifier : ITenderClassifier
{
    // Enough room for 20 short answers; the answer is cut off (and not used) if it needs more.
    private const int MaxOutputTokens = 2000;

    private const string SystemPrompt = """
        You sort Norwegian public procurement notices by the kind of work, for equipment rental firms (lifts,
        scaffolding, site huts, toilets, dehumidifiers, lighting towers). For each notice, choose one kind:
        - building: new buildings or building structures (schools, nursing homes, housing, halls)
        - renovation: work in or on existing buildings (alteration, refurbishment, installations, interiors)
        - civilWorks: roads, bridges, pipes and water, groundworks, harbours, outdoor areas
        - demolition: taking buildings or structures down
        - electricalLighting: electrical installation, street lights, charging stations
        - telecom: broadband, fibre, mobile masts, communication systems
        - services: operation and maintenance contracts for roads or facilities, cleaning, consultancy, planning,
          surveys, and deliveries of goods without building work
        - unclear: the text doesn't make it clear
        Craft work on or in buildings (painting, plumbing, glazing, carpentry, locks, floors, ventilation) is
        renovation, also when it is called services ("tjenester") or is a framework agreement.
        Hiring or renting equipment, scaffolding, modular buildings, barracks or site huts is "unclear".
        Give a quote: a few words copied exactly from that notice's title or description that show the kind.
        If you can't quote words that show it, use "unclear" with an empty quote. Never guess.
        Answer for every notice, using its id.
        """;

    // The answer's shape. Structured output makes Claude follow it exactly.
    private const string ResponseSchemaJson = """
        {
          "type": "object",
          "properties": {
            "results": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "id": { "type": "string" },
                  "kind": { "type": "string", "enum": ["building", "renovation", "civilWorks", "demolition", "electricalLighting", "telecom", "services", "unclear"] },
                  "quote": { "type": "string" }
                },
                "required": ["id", "kind", "quote"],
                "additionalProperties": false
              }
            }
          },
          "required": ["results"],
          "additionalProperties": false
        }
        """;

    private readonly AnthropicClient _client;
    private readonly decimal _usdToNok;

    public ClaudeTenderClassifier(string apiKey, decimal usdToNok = AiPrices.DefaultUsdToNok)
    {
        _client = new AnthropicClient { ApiKey = apiKey };
        _usdToNok = usdToNok;
    }

    /// <inheritdoc />
    public decimal MaxCostNok(IReadOnlyList<TenderToCheck> tenders)
    {
        // About 3 characters per token for Norwegian; counting 2 keeps the estimate on the high side.
        var characters = SystemPrompt.Length + BuildUserMessage(tenders).Length + ResponseSchemaJson.Length;
        return AiPrices.HaikuCostNok(characters / 2, MaxOutputTokens, _usdToNok);
    }

    /// <inheritdoc />
    public async Task<ClassifierResult> ClassifyAsync(IReadOnlyList<TenderToCheck> tenders, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(BuildUserMessage(tenders), cancellationToken);

        var inputTokens = response.Usage.InputTokens;
        var outputTokens = response.Usage.OutputTokens;
        var cost = AiPrices.HaikuCostNok(inputTokens, outputTokens, _usdToNok);
        ClassifierResult Result(IReadOnlyList<TenderAnswer> answers, string? problem = null) =>
            new(answers, AiPrices.HaikuModel, inputTokens, outputTokens, cost, problem);

        // "max_tokens" = the answer was cut off; "refusal" = Claude declined. Then the JSON can't be trusted.
        if (response.StopReason == "max_tokens")
        {
            return Result([], "The answer was cut off (too long).");
        }
        if (response.StopReason == "refusal")
        {
            return Result([], "Claude declined to answer.");
        }

        // The answer comes as one or more content blocks; the text ones hold our JSON.
        var json = string.Concat(response.Content.Select(block => block.Value).OfType<TextBlock>().Select(t => t.Text));
        var answers = ParseAnswer(json);
        return answers == null ? Result([], "The answer couldn't be read.") : Result(answers);
    }

    /// <summary>
    /// The answers from Claude's JSON: an unknown kind or "unclear" becomes null; an empty quote becomes null.
    /// Null if the JSON can't be read at all.
    /// </summary>
    public static List<TenderAnswer>? ParseAnswer(string json)
    {
        AnswerJson? answer;
        try
        {
            answer = JsonSerializer.Deserialize<AnswerJson>(json);
        }
        catch (JsonException)
        {
            return null;
        }
        if (answer?.Results == null)
        {
            return null;
        }

        return answer.Results
            .Where(r => !string.IsNullOrWhiteSpace(r.Id))
            .Select(r => new TenderAnswer(
                r.Id!,
                Enum.TryParse<WorkKind>(r.Kind, ignoreCase: true, out var kind) && kind != WorkKind.Unclear ? kind : null,
                string.IsNullOrWhiteSpace(r.Quote) ? null : r.Quote.Trim()))
            .ToList();
    }

    /// <summary>The notices as Claude reads them, one block each with its id.</summary>
    public static string BuildUserMessage(IReadOnlyList<TenderToCheck> tenders)
    {
        var text = new StringBuilder();
        foreach (var t in tenders)
        {
            text.AppendLine($"<notice id=\"{t.Id}\">");
            text.AppendLine($"Title: {t.Title}");
            text.AppendLine($"CPV codes: {t.CpvCodes ?? "none"}");
            text.AppendLine($"Description: {t.Description ?? "none"}");
            text.AppendLine("</notice>");
        }
        return text.ToString();
    }

    // Sends one request, and turns the library's errors into a TenderCheckFailedException with a clear message
    // (never the request itself, whose headers hold the key). The library already retries rate limits and
    // server errors a couple of times by itself.
    private async Task<Message> SendAsync(string userMessage, CancellationToken cancellationToken)
    {
        var request = new MessageCreateParams
        {
            Model = AiPrices.HaikuModel,
            MaxTokens = MaxOutputTokens,
            System = SystemPrompt,
            // Sorting short texts needs no thinking: switched off, it costs fewer tokens.
            Thinking = new ThinkingConfigDisabled(),
            Messages = [new() { Role = Role.User, Content = userMessage }],
            OutputConfig = new OutputConfig
            {
                Format = new JsonOutputFormat
                {
                    Schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(ResponseSchemaJson)!,
                },
            },
        };

        try
        {
            return await _client.Messages.Create(request, cancellationToken);
        }
        catch (AnthropicUnauthorizedException ex)
        {
            throw new TenderCheckFailedException("The Claude API key was refused. Check ANTHROPIC_API_KEY.", ex);
        }
        catch (AnthropicRateLimitException ex)
        {
            throw new TenderCheckFailedException("Claude is getting too many requests right now.", ex);
        }
        catch (Anthropic5xxException ex)
        {
            throw new TenderCheckFailedException("Claude is having problems right now.", ex);
        }
        catch (AnthropicIOException ex)
        {
            throw new TenderCheckFailedException("Couldn't reach Claude.", ex);
        }
        catch (AnthropicApiException ex)
        {
            throw new TenderCheckFailedException($"Claude returned an error: {ex.Message}", ex);
        }
    }

    // The JSON shapes of Claude's answer (see ResponseSchemaJson).
    private class AnswerJson
    {
        [JsonPropertyName("results")]
        public List<ResultJson>? Results { get; set; }
    }

    private class ResultJson
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("kind")]
        public string? Kind { get; set; }

        [JsonPropertyName("quote")]
        public string? Quote { get; set; }
    }
}
