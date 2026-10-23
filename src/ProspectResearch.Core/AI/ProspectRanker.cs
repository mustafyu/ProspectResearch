using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.AI;

/// <summary>
/// Uses Claude to rank prospects for what the user sells, and to write up to 3 reasons for each,
/// with a confidence level. Claude only gets our own facts and signals, and every reason must point
/// to the signals it's based on. Reasons that don't are thrown away, so the AI can't invent evidence.
/// This is the only class that knows about the Claude API.
/// </summary>
public class ProspectRanker
{
    // Claude Haiku 4.5: Anthropic's cheapest current model, chosen for the MVP to keep costs low.
    // To try a stronger model, change it here (e.g. "claude-sonnet-5-5" or "claude-opus-5-5")
    // and update the prices below.
    public const string ModelId = "claude-haiku-4-5";

    // Haiku 4.5's price in US dollars per million tokens (Anthropic's price list, September 2026).
    // Only used to show an estimated cost after each call.
    private const decimal InputPricePerMillion = 1.00m;
    private const decimal OutputPricePerMillion = 5.00m;

    // Upper limit on the answer's length. Ranking 30 companies needs a few thousand tokens,
    // so this leaves plenty of room, and we only pay for the tokens actually used.
    private const int MaxOutputTokens = 16_000;

    // At most this many prospects go to the AI per search: the best ones by signal score.
    // This keeps the cost of every search small and predictable.
    public const int MaxProspects = 30;

    // The instructions Claude gets with every request. A """raw string""" can span many lines
    // and contain quotes without any escaping.
    private const string SystemPrompt = """
        You help a B2B salesperson in Norway decide which construction companies to contact first.

        You get a description of what the salesperson sells, and a list of companies. For each company
        you get facts and numbered signals (S1, S2, ...) from public registers and the company's website.
        Each signal has points showing whether our rules see it as positive or negative, and a kind:
        Fit (does the company match who the salesperson sells to), Timing (something happening now that makes
        it a good moment), Reach (can the salesperson get hold of the right person) or Risk (a reason to be careful).
        Facts marked "may be outdated" come from a register entry that hasn't changed in years: don't present
        them as certain.

        Your task:
        1. Rank ALL the companies from best to worst prospect for what the salesperson sells, best first.
           Return every company exactly once, identified by its org number.
        2. For each company, give up to 3 short, specific reasons (one sentence each) why it is or isn't
           a good prospect for this product. Pick the most convincing ones and use concrete numbers.
        3. Set goodFit to false if the company clearly doesn't match what's being sold.
        4. Set confidence to "high" when several strong signals agree and both accounts and a contact person
           are known, "medium" when some important information is missing, and "low" when there's little to go on.

        Rules:
        - Use ONLY the facts and signals given. Never invent numbers, projects, customers, news or sources.
        - Every reason must list the IDs of the signals it is based on (for example ["S1", "S3"]),
          and only signals of that same company.
        - Write the reasons in the language the request asks for, in plain words for a salesperson, without jargon.
          The facts and signals are given in English; translate what you use, but keep company names,
          numbers and sources exactly as they are.
        """;

    // The exact JSON shape Claude must answer in ("structured output"). The API guarantees the answer
    // matches it, so it can always be read into the classes in AiRankingDtos.cs.
    // Every object needs "additionalProperties": false (no extra fields allowed).
    private const string ResponseSchemaJson = """
        {
          "type": "object",
          "properties": {
            "prospects": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "orgNumber": { "type": "string" },
                  "goodFit": { "type": "boolean" },
                  "confidence": { "type": "string", "enum": ["high", "medium", "low"] },
                  "reasons": {
                    "type": "array",
                    "items": {
                      "type": "object",
                      "properties": {
                        "text": { "type": "string" },
                        "signalIds": { "type": "array", "items": { "type": "string" } }
                      },
                      "required": ["text", "signalIds"],
                      "additionalProperties": false
                    }
                  }
                },
                "required": ["orgNumber", "goodFit", "confidence", "reasons"],
                "additionalProperties": false
              }
            }
          },
          "required": ["prospects"],
          "additionalProperties": false
        }
        """;

    private readonly AnthropicClient _client;

    public ProspectRanker(string apiKey)
    {
        _client = new AnthropicClient { ApiKey = apiKey };
    }

    /// <summary>
    /// Ranks the prospects for what the user sells and fills in their reasons, confidence and fit.
    /// The reasons are written in the given language: "no" (Norwegian) or "en" (English).
    /// Throws an AiRankingFailedException (with a message for the user) if it doesn't work.
    /// </summary>
    public async Task<AiRankingResult> RankAsync(string productDescription, List<Prospect> prospects, string language)
    {
        var response = await SendAsync(BuildUserMessage(productDescription, prospects, language));

        // Check why Claude stopped before using the answer. "max_tokens" means the answer was cut off,
        // and "refusal" means Claude declined. In both cases the JSON can't be trusted.
        if (response.StopReason == "max_tokens")
        {
            throw new AiRankingFailedException("The AI's answer was cut off because it was too long. Try fewer companies.");
        }
        if (response.StopReason == "refusal")
        {
            throw new AiRankingFailedException("The AI declined to answer this request.");
        }

        // The answer comes as one or more content blocks. We want the text ones (that's our JSON).
        var json = string.Concat(response.Content.Select(block => block.Value).OfType<TextBlock>().Select(t => t.Text));

        AiRankingResponse? answer;
        try
        {
            answer = JsonSerializer.Deserialize<AiRankingResponse>(json);
        }
        catch (JsonException ex)
        {
            throw new AiRankingFailedException("The AI's answer couldn't be read.", ex);
        }

        var inputTokens = response.Usage.InputTokens;
        var outputTokens = response.Usage.OutputTokens;

        return new AiRankingResult
        {
            RankedProspects = ApplyAnswer(answer ?? new AiRankingResponse(), prospects),
            Model = ModelId,
            InputTokens = inputTokens,
            OutputTokens = outputTokens,
            EstimatedCostUsd = (inputTokens * InputPricePerMillion + outputTokens * OutputPricePerMillion) / 1_000_000m,
        };
    }

    // Sends one request to Claude, and turns the library's technical errors into messages for the user.
    // The library already retries temporary problems (rate limits, server errors) a couple of times by itself.
    private async Task<Message> SendAsync(string userMessage)
    {
        var request = new MessageCreateParams
        {
            Model = ModelId,
            MaxTokens = MaxOutputTokens,
            System = SystemPrompt,
            Messages = [new() { Role = Role.User, Content = userMessage }],
            OutputConfig = new OutputConfig
            {
                Format = new JsonOutputFormat
                {
                    Schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(ResponseSchemaJson)!,
                },
            },
        };

        // Several "catch" blocks: the first one that matches the error runs. Most specific first.
        try
        {
            return await _client.Messages.Create(request);
        }
        catch (AnthropicUnauthorizedException ex)
        {
            throw new AiRankingFailedException("The Claude API key was rejected. Check ANTHROPIC_API_KEY.", ex);
        }
        catch (AnthropicRateLimitException ex)
        {
            throw new AiRankingFailedException("Claude is getting too many requests right now. Try again in a minute.", ex);
        }
        catch (Anthropic5xxException ex)
        {
            throw new AiRankingFailedException("Claude is having problems right now. Try again in a few minutes.", ex);
        }
        catch (AnthropicIOException ex)
        {
            throw new AiRankingFailedException("Couldn't reach Claude. Check your internet connection.", ex);
        }
        catch (AnthropicApiException ex)
        {
            throw new AiRankingFailedException($"Claude returned an error: {ex.Message}", ex);
        }
    }

    // Writes what the user sells and every company's facts and signals as plain text for Claude.
    private static string BuildUserMessage(string productDescription, List<Prospect> prospects, string language)
    {
        // "no" → Norwegian Bokmål (the written Norwegian most businesses use), anything else → English.
        var reasonLanguage = language == Languages.Norwegian ? "Norwegian (Bokmål)" : "English";

        var lines = new List<string>
        {
            $"What I sell: {productDescription}",
            $"Write the reasons in: {reasonLanguage}",
            "",
            $"Companies ({prospects.Count}):",
            "",
        };

        foreach (var prospect in prospects)
        {
            var company = prospect.Company;
            var founded = company.FoundedDate?.Year.ToString() ?? "unknown";

            lines.Add($"Company: {company.Name} (org.nr {company.OrgNumber})");
            lines.Add($"Industry: {company.IndustryCode} {company.IndustryDescription}");
            lines.Add($"Employees: {company.EmployeeCount} | Founded: {founded} | Municipality: {company.Municipality}");

            if (company.Revenue != null)
            {
                var growth = company.RevenueGrowthPercent == null ? "" : $" ({company.RevenueGrowthPercent:+0;-0;0}% from previous year)";
                var profit = company.Profit == null ? "unknown" : MoneyText.Format(company.Profit.Value);
                lines.Add($"Revenue {company.AccountsYear}: {MoneyText.Format(company.Revenue.Value)}{growth} | Profit: {profit}");
            }
            else
            {
                lines.Add("Accounts: none available");
            }

            var contact = company.ContactName == "" ? "none" : company.ContactRole;
            lines.Add($"Contact person: {contact} | Website: {YesNo(company.Website)} | General email: {YesNo(company.Email)}");

            // Number the signals S1, S2, ... so Claude can point to them in its reasons.
            // E.g. "S3 (+2, Timing): Fast-growing: revenue up 25% from 2024 to 2025 [Regnskapsregisteret ...]"
            lines.Add("Signals:");
            for (var i = 0; i < prospect.Signals.Count; i++)
            {
                var signal = prospect.Signals[i];
                var outdated = signal.Reliability == Reliability.Outdated ? " (may be outdated)" : "";
                lines.Add($"S{i + 1} ({signal.Points:+0;-0;0}, {signal.Kind}): {signal.Text}{outdated} [{signal.Source}]");
            }
            lines.Add("");
        }

        return string.Join("\n", lines);
    }

    // Puts Claude's answer onto our prospects, in Claude's order, keeping only reasons backed by real signals.
    private static List<Prospect> ApplyAnswer(AiRankingResponse answer, List<Prospect> prospects)
    {
        // A lookup from org number to prospect. Each one is removed once it's placed, so a company
        // Claude mentions twice (or an org number it made up) is simply skipped.
        var notYetRanked = prospects.ToDictionary(p => p.Company.OrgNumber);
        var ranked = new List<Prospect>();

        foreach (var item in answer.Prospects)
        {
            if (!notYetRanked.Remove(item.OrgNumber, out var prospect))
            {
                continue;
            }

            prospect.GoodFit = item.GoodFit;
            prospect.Confidence = item.Confidence;
            prospect.Reasons = item.Reasons
                .Select(reason => ToReason(reason, prospect))
                .Where(reason => reason.Evidence.Count > 0) // no evidence = not kept
                .Take(3)
                .ToList();

            ranked.Add(prospect);
        }

        // Companies Claude left out keep their signal order, after the ranked ones.
        ranked.AddRange(prospects.Where(p => notYetRanked.ContainsKey(p.Company.OrgNumber)));

        // Companies that clearly don't fit go last. OrderBy keeps the order within each group the same.
        return ranked.OrderBy(p => p.GoodFit == false).ToList();
    }

    // Turns Claude's reason into ours, looking up the signal IDs it gave ("S2" = the 2nd signal).
    // IDs that don't exist for this company are ignored.
    private static Reason ToReason(AiReason aiReason, Prospect prospect)
    {
        var evidence = new List<Signal>();

        foreach (var id in aiReason.SignalIds.Distinct())
        {
            // id[1..] means "the text after the first character": "S2" → "2".
            if (id.StartsWith("S") && int.TryParse(id[1..], out var number)
                && number >= 1 && number <= prospect.Signals.Count)
            {
                evidence.Add(prospect.Signals[number - 1]);
            }
        }

        return new Reason { Text = aiReason.Text, Evidence = evidence };
    }

    private static string YesNo(string value)
    {
        return value == "" ? "no" : "yes";
    }
}
