using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.Fit;

namespace ProspectResearch.Core.Relevance;

/// <summary>
/// Asks Claude about some tender notices, all in one call (E7c, Q5): only the notices' public text goes out
/// (title, CPV codes and the short description, already without e-mail addresses and phone numbers). The
/// answer is structured JSON: for each notice a quote copied from its text, the kind of work (WorkKind),
/// whether it's a tender to hire equipment, and a verdict per rental type (yes / no / unsure), by the rules of
/// docs/RELEVANCE_GUIDE.md. TenderChecker then drops answers whose quote isn't in the text.
/// The model is Sonnet or Haiku (AiPrices; chosen on the test set, Q5). Thinking is off and the answer is short.
/// The API key comes from ANTHROPIC_API_KEY (never logged or printed).
/// </summary>
public class ClaudeTenderClassifier : ITenderClassifier
{
    // Enough room for 20 answers of about 100 tokens; the answer is cut off (and not used) if it needs more.
    private const int MaxOutputTokens = 4000;

    // The guide (docs/RELEVANCE_GUIDE.md) in the AI's words. Raise TenderCheck.Version when this changes.
    private const string SystemPrompt = """
        You read Norwegian public procurement notices (tenders and contract awards) for equipment rental firms.
        The firms rent six kinds of equipment: lifts (aerial work platforms), siteHuts (site huts and site
        offices), scaffolding, dehumidifiers (building dryers), toilets (site toilets) and lightingTowers (mobile
        lighting towers). For each notice, answer:
        - quote: a few words copied exactly from the notice's title or description that show what the work is;
        - kind: the kind of work:
          building = new buildings or building structures (schools, nursing homes, housing, halls);
          renovation = work in or on existing buildings (alteration, refurbishment, installations, interiors);
          civilWorks = roads, bridges, pipes and water, groundworks, harbours, outdoor areas;
          demolition = taking buildings or structures down;
          electricalLighting = electrical installation, street lights, charging stations;
          telecom = broadband, fibre, mobile masts, communication systems;
          services = operation and maintenance contracts, inspection, servicing, cleaning, consultancy, design,
          IT, and deliveries of goods without building work;
          unclear = the text doesn't make it clear;
        - equipmentHire: true if the notice is a tender to hire or rent equipment (scaffolding, site huts,
          modules, barracks, lifts, ...) rather than to do building work;
        - for each of the six types, "yes", "no" or "unsure": would this work probably use this equipment, so a
          firm renting it wants to know about it?

        Rules for all six types:
        - Always "no": service (inspection, servicing equipment, operation, deliveries), supply only (goods
          without building work), consultancy and design, and IT, even when the notice has a construction CPV code.
        - Physical repair and rehabilitation is building work (bridges, pipes, roofs, concrete), even when it is
          called maintenance ("vedlikehold"): judge it like any other building or civil work.
        - Framework agreements: judge them by the work. Building or craft work (carpentry, painting, plumbing,
          electrical installation, roofing) can be "yes"; service only is "no".
        - A tender to hire equipment: "yes" for the equipment being hired, "no" for the other types (hired site
          huts or modules: toilets "unsure").

        Per type:
        - lifts: "yes" for work at height: new buildings, renovation, facades, roofs; electrical, lighting and
          ventilation only as installation work at height. "no" for ground work, pipes, roads; electrical,
          lighting or ventilation service; plumbing framework agreements. Electrician framework agreements and
          bridges: "unsure".
        - scaffolding: "yes" for facades, roofs, masonry, outside painting, new buildings, building demolition,
          and bridges (new and rehabilitation). "no" for interiors only and ground work.
        - siteHuts: "yes" for any site with a crew for weeks: building, civil works, roads, pipes, demolition;
          broadband only with a crew on site for weeks. "no" for services, supplies, short jobs, and broadband
          subsidy competitions.
        - toilets: like siteHuts, plus short outdoor jobs.
        - dehumidifiers: "yes" for drying a building: new buildings, renovation with wet work inside a building
          (concrete, plastering, floors, wet rooms), water damage. "no" for civil works and outdoor work (roads,
          parks, pipes, water and sewage), for installing technical systems (plumbing, heating, ventilation,
          process equipment, lifts), and for framework agreements for one trade (glazing, plumbing, ventilation,
          electrical work, concrete repairs): running small jobs, not a building to dry. For these, answer "no",
          not "unsure". Framework agreements for general building work ("bygningsmessige arbeider") are not one
          trade: "yes".
        - lightingTowers: "yes" for outdoor civil works (roads, rail, groundworks, pipes, bridges, harbours) and
          outdoor building sites (new buildings, extensions, demolition, outside rehabilitation), which run
          through a winter. "no" for indoor work.
        - Road operation contracts ("driftskontrakt"): siteHuts, toilets and lightingTowers "unsure"; "no" for
          the other types.

        Use "unsure" when the title, CPV codes and description don't make it clear. Never guess. If you can't
        quote words that show what the work is, give an empty quote, kind "unclear" and "unsure" for all six.
        Answer for every notice, using its id.
        """;

    // The answer's shape. Structured output makes Claude follow it exactly. The quote comes first, so the
    // verdicts are written after the evidence.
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
                  "quote": { "type": "string" },
                  "kind": { "type": "string", "enum": ["building", "renovation", "civilWorks", "demolition", "electricalLighting", "telecom", "services", "unclear"] },
                  "equipmentHire": { "type": "boolean" },
                  "lifts": { "type": "string", "enum": ["yes", "no", "unsure"] },
                  "siteHuts": { "type": "string", "enum": ["yes", "no", "unsure"] },
                  "scaffolding": { "type": "string", "enum": ["yes", "no", "unsure"] },
                  "dehumidifiers": { "type": "string", "enum": ["yes", "no", "unsure"] },
                  "toilets": { "type": "string", "enum": ["yes", "no", "unsure"] },
                  "lightingTowers": { "type": "string", "enum": ["yes", "no", "unsure"] }
                },
                "required": ["id", "quote", "kind", "equipmentHire", "lifts", "siteHuts", "scaffolding", "dehumidifiers", "toilets", "lightingTowers"],
                "additionalProperties": false
              }
            }
          },
          "required": ["results"],
          "additionalProperties": false
        }
        """;

    private readonly AnthropicClient _client;
    private readonly string _model;
    private readonly decimal _usdToNok;

    /// <param name="apiKey">The Claude API key (ANTHROPIC_API_KEY).</param>
    /// <param name="model">AiPrices.SonnetModel (the default, Q5) or AiPrices.HaikuModel.</param>
    /// <param name="usdToNok">NOK per USD for the cost (on the high side).</param>
    public ClaudeTenderClassifier(string apiKey, string model = AiPrices.SonnetModel, decimal usdToNok = AiPrices.DefaultUsdToNok)
    {
        // Fail early for a model we have no prices for (the monthly limit needs them).
        AiPrices.CostNok(model, 0, 0, usdToNok);
        _client = new AnthropicClient { ApiKey = apiKey };
        _model = model;
        _usdToNok = usdToNok;
    }

    /// <summary>The model this classifier asks.</summary>
    public string Model => _model;

    /// <inheritdoc />
    public decimal MaxCostNok(IReadOnlyList<TenderToCheck> tenders)
    {
        // About 3 characters per token for Norwegian; counting 2 keeps the estimate on the high side.
        var characters = SystemPrompt.Length + BuildUserMessage(tenders).Length + ResponseSchemaJson.Length;
        return AiPrices.CostNok(_model, characters / 2, MaxOutputTokens, _usdToNok);
    }

    /// <inheritdoc />
    public async Task<ClassifierResult> ClassifyAsync(IReadOnlyList<TenderToCheck> tenders, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(BuildUserMessage(tenders), cancellationToken);

        var inputTokens = response.Usage.InputTokens;
        var outputTokens = response.Usage.OutputTokens;
        var cost = AiPrices.CostNok(_model, inputTokens, outputTokens, _usdToNok);
        ClassifierResult Result(IReadOnlyList<TenderAnswer> answers, string? problem = null) =>
            new(answers, _model, inputTokens, outputTokens, cost, problem);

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
    /// The answers from Claude's JSON: an unknown kind or "unclear" becomes null; an empty quote becomes null;
    /// the verdicts are read per rental type (an unknown value is left out, which counts as unsure).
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
                string.IsNullOrWhiteSpace(r.Quote) ? null : r.Quote.Trim(),
                Verdicts(r),
                r.EquipmentHire == true))
            .ToList();
    }

    // The six verdicts of one result; null if it has none (an answer in the old shape).
    private static Dictionary<RentalCategory, Verdict>? Verdicts(ResultJson r)
    {
        var texts = new Dictionary<RentalCategory, string?>
        {
            [RentalCategory.Lifts] = r.Lifts,
            [RentalCategory.SiteHuts] = r.SiteHuts,
            [RentalCategory.Scaffolding] = r.Scaffolding,
            [RentalCategory.Dehumidifiers] = r.Dehumidifiers,
            [RentalCategory.Toilets] = r.Toilets,
            [RentalCategory.LightingTowers] = r.LightingTowers,
        };
        var verdicts = new Dictionary<RentalCategory, Verdict>();
        foreach (var (rental, text) in texts)
        {
            if (Enum.TryParse<Verdict>(text, ignoreCase: true, out var verdict) && Enum.IsDefined(verdict))
            {
                verdicts[rental] = verdict;
            }
        }
        return verdicts.Count == 0 ? null : verdicts;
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
            Model = _model,
            MaxTokens = MaxOutputTokens,
            System = SystemPrompt,
            // Sorting short texts needs no thinking: switched off, it costs fewer tokens. Sonnet 5.5 doesn't
            // accept "disabled"; "between_tools" is its lowest setting (no thinking without tools).
            Thinking = _model == AiPrices.SonnetModel ? new ThinkingConfigBetweenTools() : new ThinkingConfigDisabled(),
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

        [JsonPropertyName("quote")]
        public string? Quote { get; set; }

        [JsonPropertyName("kind")]
        public string? Kind { get; set; }

        [JsonPropertyName("equipmentHire")]
        public bool? EquipmentHire { get; set; }

        [JsonPropertyName("lifts")]
        public string? Lifts { get; set; }

        [JsonPropertyName("siteHuts")]
        public string? SiteHuts { get; set; }

        [JsonPropertyName("scaffolding")]
        public string? Scaffolding { get; set; }

        [JsonPropertyName("dehumidifiers")]
        public string? Dehumidifiers { get; set; }

        [JsonPropertyName("toilets")]
        public string? Toilets { get; set; }

        [JsonPropertyName("lightingTowers")]
        public string? LightingTowers { get; set; }
    }
}
