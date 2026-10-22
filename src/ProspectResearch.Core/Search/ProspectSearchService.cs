using System.Text.Json;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Enrichment;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Signals;

namespace ProspectResearch.Core.Search;

/// <summary>
/// The whole prospect search in one place: fetch companies, fill in their contact info
/// (reusing what the database already knows), save them, score them with signals, and sort them best-first.
///
/// It never reads input or prints anything. That's the app's job. So the console app
/// and the web app can both use exactly the same search.
/// </summary>
public class ProspectSearchService
{
    // Upper limit for SearchOptions.MaxResults. Each company can need its own lookups
    // (Brønnøysund roles, website, email), so this keeps every search reasonably quick and polite.
    public const int MaxResultsLimit = 100;

    // Upper limit for SearchOptions.ProductDescription. The description goes into the AI request, so a very long
    // text would make every AI search cost much more. One or two sentences is all the AI needs.
    public const int MaxProductDescriptionLength = 500;

    // Saved contact info and accounts are reused for this long, then looked up again so they don't go stale.
    private static readonly TimeSpan MaxAgeOfSavedInfo = TimeSpan.FromDays(30);

    // Shown to the user when Brønnøysund can't be reached (after the retries in BrregHttp).
    private const string BrregUnavailableMessage =
        "Couldn't get data from Brønnøysund right now. Check your internet connection, or try again in a few minutes.";

    private readonly BrregClient _brreg;
    private readonly BrregAccountsClient _accounts;
    private readonly CompanyRepository _repository;
    private readonly WebsiteFinder _websiteFinder;
    private readonly EmailFinder _emailFinder;

    // Optional: without a ranker (null), searches just use the signal ranking.
    private readonly ProspectRanker? _ranker;

    // A constructor runs when someone writes "new ProspectSearchService(...)".
    // The service gets its helpers handed in instead of creating them itself. This is called
    // "dependency injection": the app decides how the helpers are set up, and the web app
    // will rely on exactly this later.
    public ProspectSearchService(
        BrregClient brreg,
        BrregAccountsClient accounts,
        CompanyRepository repository,
        WebsiteFinder websiteFinder,
        EmailFinder emailFinder,
        ProspectRanker? ranker = null)
    {
        _brreg = brreg;
        _accounts = accounts;
        _repository = repository;
        _websiteFinder = websiteFinder;
        _emailFinder = emailFinder;
        _ranker = ranker;
    }

    /// <summary>
    /// All Norwegian municipalities, so the app can let the user pick one.
    /// </summary>
    /// Throws a SearchFailedException (with a message for the user) if Brønnøysund can't be reached.
    /// </summary>
    public async Task<List<Municipality>> GetMunicipalitiesAsync()
    {
        try
        {
            return await _brreg.GetMunicipalitiesAsync();
        }
        catch (Exception ex) when (IsLookupProblem(ex))
        {
            throw new SearchFailedException(BrregUnavailableMessage, ex);
        }
    }

    /// <summary>
    /// Runs a full search and returns the prospects, best first.
    /// Throws an ArgumentException if the options don't make sense, and a SearchFailedException
    /// (with a message for the user) if Brønnøysund can't be reached.
    /// Problems with single companies don't stop the search: they end up in result.Warnings.
    /// </summary>
    /// <param name="progress">Optional. If given, the search reports how far it has come
    /// (e.g. "Looking up contact info 12/30"), so the app can show it while waiting.</param>
    public async Task<SearchResult> SearchAsync(SearchOptions options, IProgress<SearchProgress>? progress = null)
    {
        Validate(options);

        var result = new SearchResult();

        // 1. Fetch all matching companies from Brønnøysund (largest first, up to ProspectSelector.MaxCandidates).
        //    Without them there's nothing to do, so a failure here stops the search with a clear message.
        Report(progress, SearchSteps.FetchingCompanies, "Fetching companies from Brønnøysund");
        List<Company> candidates;
        try
        {
            candidates = await _brreg.SearchCompaniesAsync(
                options.MunicipalityNumber,
                options.IndustryCodes,
                options.MinEmployees,
                options.MaxEmployees,
                ProspectSelector.MaxCandidates);
        }
        catch (Exception ex) when (IsLookupProblem(ex))
        {
            throw new SearchFailedException(BrregUnavailableMessage, ex);
        }

        // 2. Narrow them down before the lookups (see ProspectSelector): only real construction companies,
        //    then the best few times N by the free facts (size, industry, age).
        candidates = ProspectSelector.OnlyMainIndustry(candidates, options.IndustryCodes);
        var shortlist = ProspectSelector.PickBest(candidates, options.MaxResults * ProspectSelector.ShortlistFactor);

        // 3. Accounts (revenue, growth, profit) for the shortlist: a quick lookup, and some of the strongest
        //    signals. Then the final N, now with the accounts counted. Saved info is reused when recent enough.
        var savedCompanies = await _repository.GetSavedCompaniesAsync(shortlist.Select(c => c.OrgNumber).ToList());
        await FillInAccountsAsync(shortlist, savedCompanies, result, progress);
        var companies = ProspectSelector.PickBest(shortlist, options.MaxResults);

        // 4. Contact info (person, website, email) only for the final N: these lookups are the slow part.
        //    The rest of the shortlist keeps the contact info saved earlier, because saving (below)
        //    overwrites every value of a company we already had.
        KeepSavedContactInfo(shortlist.Except(companies).ToList(), savedCompanies);
        await FillInContactInfoAsync(companies, savedCompanies, result, progress);

        // 5. Save the whole shortlist: new companies are added, ones we already had are updated.
        //    The accounts we just looked up are then reused by the next search in this area.
        Report(progress, SearchSteps.Saving, "Saving");
        var (added, updated) = await _repository.SaveAsync(shortlist);
        result.CompaniesAdded = added;
        result.CompaniesUpdated = updated;

        // 6. Score each company with all signals, and sort from highest to lowest score.
        result.Prospects = companies
            .Select(c => new Prospect { Company = c, Signals = SignalDetector.Detect(c) })
            .OrderByDescending(p => p.Score)
            .ToList();

        // 7. Optional: let the AI rank the best prospects for what the user sells, and write reasons.
        await RankWithAiAsync(options.ProductDescription.Trim(), options.Language, result, progress);

        Report(progress, SearchSteps.Done, "Done");
        return result;
    }

    // Sends a progress update, if anyone asked for them. "?." skips the call when progress is null.
    // "step" is the code apps translate (see SearchSteps); "stage" is the same in English.
    private static void Report(
        IProgress<SearchProgress>? progress, string step, string stage, int done = 0, int total = 0)
    {
        progress?.Report(new SearchProgress { Step = step, Stage = stage, Done = done, Total = total });
    }

    // Sends the top prospects (by signal score) to the AI. If the AI step fails, the search
    // still succeeds with the signal ranking, and the user gets a warning explaining why.
    private async Task RankWithAiAsync(
        string productDescription, string language, SearchResult result, IProgress<SearchProgress>? progress)
    {
        if (_ranker == null || productDescription == "" || result.Prospects.Count == 0)
        {
            return;
        }

        Report(progress, SearchSteps.AiRanking, "AI is ranking the best prospects");

        // Take the first N for the AI, and keep the rest (if any) in signal order after them.
        var top = result.Prospects.Take(ProspectRanker.MaxProspects).ToList();
        var rest = result.Prospects.Skip(ProspectRanker.MaxProspects).ToList();

        try
        {
            var aiRanking = await _ranker.RankAsync(productDescription, top, language);
            result.Prospects = aiRanking.RankedProspects.Concat(rest).ToList();
            result.AiRanking = aiRanking;
        }
        catch (AiRankingFailedException ex)
        {
            result.Warnings.Add($"AI ranking didn't work: {ex.Message} Showing the signal ranking instead.");
        }
    }

    // For each company: reuse the saved contact info if it's recent, otherwise look it up.
    private async Task FillInContactInfoAsync(
        List<Company> companies,
        Dictionary<string, Company> savedCompanies,
        SearchResult result,
        IProgress<SearchProgress>? progress)
    {
        for (var i = 0; i < companies.Count; i++)
        {
            var company = companies[i];
            Report(progress, SearchSteps.ContactInfo, "Looking up contact info", i, companies.Count);

            if (savedCompanies.TryGetValue(company.OrgNumber, out var saved) && IsRecent(saved.ContactInfoCheckedAt))
            {
                CopySavedContactInfo(saved, company);
                result.ContactInfoFromDatabase++;
            }
            else
            {
                // If the lookup fails for this one company, note it and carry on with the rest.
                // Its "checked at" date stays empty, so it's tried again next search.
                try
                {
                    await LookUpContactInfoAsync(company);
                    result.ContactInfoLookedUp++;
                }
                catch (Exception ex) when (IsLookupProblem(ex))
                {
                    result.Warnings.Add($"Couldn't look up contact info for {company.Name} ({company.OrgNumber}). It will be tried again next search.");
                }
            }
        }
    }

    // The "waterfall": each piece of contact info comes from the first source that has it,
    // and we always record which source that was.
    private async Task LookUpContactInfoAsync(Company company)
    {
        // Contact person: daglig leder, or the next best registered role (see BrregClient).
        var contact = await _brreg.GetContactPersonAsync(company.OrgNumber);
        if (contact != null)
        {
            company.ContactName = contact.Name;
            company.ContactRole = contact.Role;
            company.ContactRoleUpdated = contact.LastChanged;
        }

        // Website: Brønnøysund's if it has one (already filled in), otherwise try to find it ourselves.
        if (company.Website == "")
        {
            var website = await _websiteFinder.FindAsync(company);
            if (website != null)
            {
                company.Website = website;
                company.WebsiteSource = DataSources.WebsiteGuess;
            }
        }

        // Email: a general address from the company's own website, if we know the website.
        if (company.Website != "")
        {
            var email = await _emailFinder.FindGeneralEmailAsync(company.Website);
            if (email != null)
            {
                company.Email = email;
                company.EmailSource = DataSources.CompanyWebsite;
            }
        }

        company.ContactInfoCheckedAt = DateTime.UtcNow;
    }

    // For companies we don't look up this time: copy whatever contact info we saved earlier (also old info,
    // with its "checked at" date), so saving doesn't wipe it. A later search that picks them decides
    // whether it's recent enough to reuse.
    private static void KeepSavedContactInfo(List<Company> companies, Dictionary<string, Company> savedCompanies)
    {
        foreach (var company in companies)
        {
            if (savedCompanies.TryGetValue(company.OrgNumber, out var saved))
            {
                CopySavedContactInfo(saved, company);
            }
        }
    }

    // Copies contact info we saved earlier onto the fresh company from Brønnøysund.
    private static void CopySavedContactInfo(Company saved, Company company)
    {
        company.ContactName = saved.ContactName;
        company.ContactRole = saved.ContactRole;
        company.ContactRoleUpdated = saved.ContactRoleUpdated;
        company.Email = saved.Email;
        company.EmailSource = saved.EmailSource;
        company.ContactInfoCheckedAt = saved.ContactInfoCheckedAt;

        // Brønnøysund's website wins if it has one now. Otherwise keep the one we found earlier.
        if (company.Website == "")
        {
            company.Website = saved.Website;
            company.WebsiteSource = saved.WebsiteSource;
        }
    }

    // For each company: reuse the saved accounts if they're recent, otherwise look them up.
    // Accounts only change once a year, but we still re-check now and then to pick up new years.
    private async Task FillInAccountsAsync(
        List<Company> companies,
        Dictionary<string, Company> savedCompanies,
        SearchResult result,
        IProgress<SearchProgress>? progress)
    {
        for (var i = 0; i < companies.Count; i++)
        {
            var company = companies[i];
            Report(progress, SearchSteps.Accounts, "Looking up accounts", i, companies.Count);

            if (savedCompanies.TryGetValue(company.OrgNumber, out var saved) && IsRecent(saved.AccountsCheckedAt))
            {
                company.AccountsYear = saved.AccountsYear;
                company.Revenue = saved.Revenue;
                company.PreviousRevenue = saved.PreviousRevenue;
                company.Profit = saved.Profit;
                company.AccountsCheckedAt = saved.AccountsCheckedAt;
                result.AccountsFromDatabase++;
            }
            else
            {
                // Same as for contact info: one failing company doesn't stop the search.
                try
                {
                    var accounts = await _accounts.GetLatestAccountsAsync(company.OrgNumber);
                    if (accounts != null)
                    {
                        company.AccountsYear = accounts.Year;
                        company.Revenue = accounts.Revenue;
                        company.PreviousRevenue = accounts.PreviousRevenue;
                        company.Profit = accounts.Profit;
                    }
                    company.AccountsCheckedAt = DateTime.UtcNow;
                    result.AccountsLookedUp++;
                }
                catch (Exception ex) when (IsLookupProblem(ex))
                {
                    result.Warnings.Add($"Couldn't look up accounts for {company.Name} ({company.OrgNumber}). It will be tried again next search.");
                }
            }
        }
    }

    // The kinds of errors a lookup can run into: the site couldn't be reached or answered
    // with an error (HttpRequestException), it took too long (TaskCanceledException), or it
    // sent something that isn't the JSON we expected (JsonException).
    // Anything else is a bug in our own code, and should NOT be hidden.
    private static bool IsLookupProblem(Exception ex)
    {
        return ex is HttpRequestException or TaskCanceledException or JsonException;
    }

    // True if the info was checked less than MaxAgeOfSavedInfo ago.
    // UtcNow is the current time in UTC (world time), so it doesn't jump with summer time.
    private static bool IsRecent(DateTime? checkedAt)
    {
        return checkedAt != null && DateTime.UtcNow - checkedAt.Value < MaxAgeOfSavedInfo;
    }

    /// <summary>
    /// Throws an ArgumentException with a clear message if the options can't work.
    /// SearchAsync calls it first, and an app can call it itself to reject bad input straight away
    /// (the web API does this before it queues a search).
    /// </summary>
    // "throw" stops the method immediately and hands the error to whoever called it.
    public static void Validate(SearchOptions options)
    {
        var number = options.MunicipalityNumber;
        if (number.Length != 4 || !number.All(char.IsDigit))
        {
            throw new ArgumentException($"Municipality number must be 4 digits, but was \"{number}\".");
        }

        if (options.IndustryCodes.Count == 0)
        {
            throw new ArgumentException("Choose at least one industry code.");
        }

        // Codes are digits with an optional dot, e.g. "41" or "43.2". Anything else can't be an industry code.
        if (options.IndustryCodes.Any(code => code == "" || !code.All(c => char.IsDigit(c) || c == '.')))
        {
            throw new ArgumentException("Industry codes must look like \"41\" or \"43.2\".");
        }

        if (options.MinEmployees < 0)
        {
            throw new ArgumentException("Minimum employees can't be negative.");
        }

        if (options.MaxEmployees < options.MinEmployees)
        {
            // Also catches a negative maximum. (A null maximum means "no limit", and compares as false.)
            throw new ArgumentException("Maximum employees can't be lower than minimum employees.");
        }

        if (options.MaxResults < 1 || options.MaxResults > MaxResultsLimit)
        {
            throw new ArgumentException($"Max results must be between 1 and {MaxResultsLimit}.");
        }

        if (options.ProductDescription.Trim().Length > MaxProductDescriptionLength)
        {
            throw new ArgumentException($"The product description can be at most {MaxProductDescriptionLength} characters.");
        }

        if (!Languages.IsSupported(options.Language))
        {
            throw new ArgumentException($"Language must be \"{Languages.Norwegian}\" or \"{Languages.English}\".");
        }
    }
}
