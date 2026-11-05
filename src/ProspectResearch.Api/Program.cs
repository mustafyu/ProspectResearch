using ProspectResearch.Api.Auth;
using ProspectResearch.Api.Collector;
using ProspectResearch.Api.Endpoints;
using ProspectResearch.Api.Searches;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Doffin;
using ProspectResearch.Core.Enrichment;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.History;
using ProspectResearch.Core.Leads;
using ProspectResearch.Core.Nav;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Search;
using ProspectResearch.Core.Ted;
using ProspectResearch.Core.Usage;
using Scalar.AspNetCore;

// The web API for the website. Like the console app, this is only a "screen": it receives requests,
// hands them to Core's ProspectSearchService, and sends back JSON. No search logic lives here.

var builder = WebApplication.CreateBuilder(args);

// ---- 1. Register services ("dependency injection") ----
// We tell ASP.NET Core how to create each helper. Whenever something needs one (an endpoint, the worker),
// ASP.NET Core hands it in automatically, including the helpers *that* helper needs.
// "Singleton" means one shared instance for the whole time the API runs.

// The database location comes from appsettings.json ("Database:Path"). Empty means the default AppData folder.
var databasePath = builder.Configuration["Database:Path"];
builder.Services.AddSingleton(new CompanyRepository(databasePath));

// User accounts and logging in with a secure cookie (see Auth/AuthSetup.cs).
builder.AddCookieLogin(databasePath);

builder.Services.AddSingleton<BrregClient>();
builder.Services.AddSingleton<BrregAccountsClient>();
builder.Services.AddSingleton<PoliteWebClient>();
builder.Services.AddSingleton<WebsiteFinder>();
builder.Services.AddSingleton<EmailFinder>();

// The AI ranking is only switched on if a Claude API key is set. Configuration also reads environment
// variables, so this finds the same ANTHROPIC_API_KEY the console app uses. The key stays on the server:
// the website never sees it.
var apiKey = builder.Configuration["ANTHROPIC_API_KEY"];
if (!string.IsNullOrEmpty(apiKey))
{
    builder.Services.AddSingleton(new ProspectRanker(apiKey));
}

// ProspectSearchService's ranker parameter is optional, so without a registered ProspectRanker it gets null.
builder.Services.AddSingleton<ProspectSearchService>();

// Saved searches ("My searches"): every search and its result, kept in the database.
var searchHistory = new SearchHistory(databasePath);
builder.Services.AddSingleton(searchHistory);

// The AI limit for the free test period: how many searches with AI each user may start per month
// ("Limits:MonthlyAiSearches" in appsettings.json, 100 if it's missing). Admins have no limit.
var monthlyAiSearches = builder.Configuration.GetValue("Limits:MonthlyAiSearches", 100);
builder.Services.AddSingleton(new AiUsageService(searchHistory, monthlyAiSearches));

// Background searches: where running ones are kept, the queue, and the worker that runs them.
builder.Services.AddSingleton<SearchJobStore>();
builder.Services.AddSingleton<SearchQueue>();
builder.Services.AddHostedService<SearchWorker>();

// The event collector: fetches TED, Doffin, NAV and new companies in the background every few hours into the TriggerEvents
// table ("Collector" in appsettings.json; see Collector/CollectorWorker.cs). Each source is registered as an
// IEventCollector; the worker gets all of them and runs them in this order.
var eventStore = new EventStore(databasePath);
builder.Services.AddSingleton<IEventCollector>(new TedCollector(new TedClient(), eventStore));

// Doffin needs a key. Configuration also reads environment variables, so this finds DOFFIN_API_KEY.
// Without it, Doffin is skipped (with a warning below) and TED still runs.
var doffinKey = builder.Configuration["DOFFIN_API_KEY"];
if (!string.IsNullOrWhiteSpace(doffinKey))
{
    builder.Services.AddSingleton<IEventCollector>(new DoffinCollector(new DoffinClient(doffinKey), eventStore));
}

// NAV's job ads: only contractors' ads are kept (each employer is looked up in Brønnøysund). Our own NAV
// token comes from NAV_API_TOKEN; without it, NAV's public test token is used (a warning below).
var organisationStore = new OrganisationStore(databasePath);
var navToken = builder.Configuration["NAV_API_TOKEN"];
builder.Services.AddSingleton<IEventCollector>(new NavCollector(
    new NavClient(navToken), new BrregOrganisationClient(), eventStore, organisationStore, new SeenJobAdStore(databasePath)));

// Newly registered contractor companies (Brønnøysund), as "Ny bedrift" events.
var brregChanges = new BrregChangesClient();
builder.Services.AddSingleton<IEventCollector>(new NewCompanyCollector(brregChanges, eventStore));

// After the sources, the worker looks up new winners and buyers in Brønnøysund (see Organisations/), and
// then checks the followed contractors for a new daglig leder.
builder.Services.AddSingleton(new OrganisationUpdater(new BrregOrganisationClient(), organisationStore, eventStore));
var kartverket = new KartverketClient();
var municipalityPoints = new MunicipalityPointStore(databasePath);
builder.Services.AddSingleton(new MunicipalityPointUpdater(kartverket, municipalityPoints));
builder.Services.AddSingleton(new LeaderWatcher(brregChanges, organisationStore, eventStore, new FeedCursorStore(databasePath)));
builder.Services.AddHostedService<CollectorWorker>();

// The new search (POST /api/leads, see Endpoints/LeadEndpoints.cs): reads the collected events, and finds the
// users' depot addresses with Kartverket.
builder.Services.AddSingleton(kartverket);
builder.Services.AddSingleton(new LeadSearch(new EventOverview(eventStore, organisationStore, municipalityPoints)));

// A small in-memory cache (used for the municipality list).
builder.Services.AddMemoryCache();

// OpenAPI describes all endpoints in a standard format; Scalar turns that into a test page.
builder.Services.AddOpenApi();

// CORS: browsers only let a web page call an API on another address (here: localhost:3000 → localhost:5080)
// if the API says that's allowed. The allowed website addresses are in appsettings.json.
// "Content-Disposition" is exposed so the website can read the download's file name.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("Content-Disposition")));

var app = builder.Build();

// ---- 2. Start up ----

// Make sure the database exists and has the latest layout before the first request comes in.
await app.Services.GetRequiredService<CompanyRepository>().MigrateDatabaseAsync();

// Searches only run while the API runs, so any search the database still calls "waiting" or "running"
// was cut off by the last restart (or a crash). Mark them as failed, so they don't look stuck forever.
var interrupted = await app.Services.GetRequiredService<SearchHistory>().MarkInterruptedAsync();
if (interrupted > 0)
{
    app.Logger.LogWarning("{Count} searches were cut off by a restart and marked as failed.", interrupted);
}

if (string.IsNullOrEmpty(apiKey))
{
    app.Logger.LogWarning("ANTHROPIC_API_KEY is not set: searches will skip the AI ranking.");
}
else
{
    app.Logger.LogInformation("AI ranking is on ({Model}).", ProspectRanker.ModelId);
}

if (string.IsNullOrWhiteSpace(doffinKey))
{
    app.Logger.LogWarning("DOFFIN_API_KEY is not set: the collector skips Doffin and only reads TED.");
}

if (string.IsNullOrWhiteSpace(navToken))
{
    app.Logger.LogWarning("NAV_API_TOKEN is not set: job ads are read with NAV's public test token (fine for development, not for production).");
}

// ---- 3. How requests are handled ----

if (app.Environment.IsDevelopment())
{
    // While developing: the API description at /openapi/v1.json and the test page at /scalar.
    app.MapOpenApi();
    app.MapScalarApiReference();
}
else
{
    // On a real server, always use secure https.
    app.UseHttpsRedirection();
}

// The order matters: each step runs before the next, for every request.
app.UseCors();
app.UseRateLimiter();    // turn away too many login attempts
app.UseAuthentication(); // read the login cookie: who is calling?
app.UseAuthorization();  // check what they're allowed to do

app.MapProspectEndpoints();
app.MapLeadEndpoints();
app.MapAuthEndpoints();
app.MapAccountEndpoints();

app.Run();
