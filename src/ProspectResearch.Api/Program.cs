using ProspectResearch.Api.Auth;
using ProspectResearch.Api.Collector;
using ProspectResearch.Api.Endpoints;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Doffin;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Leads;
using ProspectResearch.Core.Nav;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Relevance;
using ProspectResearch.Core.Ted;
using Scalar.AspNetCore;

// The web API for the website. Like the console app, this is only a "screen": it receives requests,
// hands them to Core (LeadSearch for the search, Accounts for logging in), and sends back JSON. No search
// logic lives here. It also runs the event collector in the background (Collector/CollectorWorker.cs).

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

// The event collector: fetches Doffin, TED, NAV and new companies in the background every few hours into the
// TriggerEvents table ("Collector" in appsettings.json; see Collector/CollectorWorker.cs for the order).
var eventStore = new EventStore(databasePath);
var tenderSources = new List<IEventCollector>();

// Doffin needs a key. Configuration also reads environment variables, so this finds DOFFIN_API_KEY.
// Without it, Doffin is skipped (with a warning below) and TED still runs.
var doffinKey = builder.Configuration["DOFFIN_API_KEY"];
if (!string.IsNullOrWhiteSpace(doffinKey))
{
    tenderSources.Add(new DoffinCollector(new DoffinClient(doffinKey), eventStore));
}
tenderSources.Add(new TedCollector(new TedClient(), eventStore));

// NAV's job ads: only contractors' ads are kept (each employer is looked up in Brønnøysund). Our own NAV
// token comes from NAV_API_TOKEN; without it, NAV's public test token is used (a warning below).
var organisationStore = new OrganisationStore(databasePath);
var navToken = builder.Configuration["NAV_API_TOKEN"];
var navCollector = new NavCollector(
    new NavClient(navToken), new BrregOrganisationClient(), eventStore, organisationStore, new SeenJobAdStore(databasePath));

// Newly registered contractor companies (Brønnøysund), as "Ny bedrift" events.
var brregChanges = new BrregChangesClient();
var newCompanyCollector = new NewCompanyCollector(brregChanges, eventStore);
builder.Services.AddSingleton(new CollectorSources(tenderSources, [navCollector, newCompanyCollector]));

// When each step last ran: the worker saves it, and the search shows it (see Collector/CollectorRun).
builder.Services.AddSingleton(new CollectorRunStore(databasePath));

// Between and after the sources, the worker fetches Kartverket's municipality points, looks up new winners and
// buyers in Brønnøysund (see Organisations/), and checks the followed contractors for a new daglig leder.
builder.Services.AddSingleton(new OrganisationUpdater(new BrregOrganisationClient(), organisationStore, eventStore));
var kartverket = new KartverketClient();
var municipalityPoints = new MunicipalityPointStore(databasePath);
builder.Services.AddSingleton(new MunicipalityPointUpdater(kartverket, municipalityPoints));
builder.Services.AddSingleton(new LeaderWatcher(brregChanges, organisationStore, eventStore, new FeedCursorStore(databasePath)));
builder.Services.AddHostedService<CollectorWorker>();

// The new search (POST /api/leads, see Endpoints/LeadEndpoints.cs): reads the collected events, and finds the
// users' depot addresses with Kartverket.
builder.Services.AddSingleton(kartverket);
var tenderChecks = new TenderCheckStore(databasePath);
builder.Services.AddSingleton(new LeadSearch(new EventOverview(eventStore, organisationStore, municipalityPoints, tenderChecks)));

// The AI check of the tenders no hard rule decides (E7c, Q5; see Relevance/TenderChecker): the kind of work and
// a verdict per rental type. Only with a Claude key (ANTHROPIC_API_KEY, read from the environment and never
// logged); without it the rules alone decide. Every call is logged, and the check stops at the monthly limit
// ("Ai" in appsettings.json; "Ai:TenderCheckModel" = claude-sonnet-5-5 or claude-haiku-5-5).
var anthropicKey = builder.Configuration["ANTHROPIC_API_KEY"];
if (!string.IsNullOrWhiteSpace(anthropicKey))
{
    var usdToNok = builder.Configuration.GetValue("Ai:UsdToNok", AiPrices.DefaultUsdToNok);
    var monthlyLimitNok = builder.Configuration.GetValue("Ai:MonthlyLimitNok", 100m);
    var model = builder.Configuration.GetValue("Ai:TenderCheckModel", AiPrices.SonnetModel)!;
    builder.Services.AddSingleton(new TenderChecker(new ClaudeTenderClassifier(anthropicKey, model, usdToNok), eventStore, tenderChecks,
        new AiSpending(monthlyLimitNok, databasePath)));
}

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

// Health checks: "/health" answers 200 "Healthy" while the API runs (mapped below). Azure App Service pings
// it to see that the app is alive, and the deploy pipeline calls it as a smoke test after each deploy.
builder.Services.AddHealthChecks();

var app = builder.Build();

// ---- 2. Start up ----

// Make sure the database exists and has the latest layout before the first request comes in.
await app.Services.GetRequiredService<CompanyRepository>().MigrateDatabaseAsync();

if (string.IsNullOrWhiteSpace(doffinKey))
{
    app.Logger.LogWarning("DOFFIN_API_KEY is not set: the collector skips Doffin and only reads TED.");
}

if (string.IsNullOrWhiteSpace(anthropicKey))
{
    app.Logger.LogWarning("ANTHROPIC_API_KEY is not set: the AI check of unclear tenders is skipped (they're shown).");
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

app.MapLeadEndpoints();
app.MapAuthEndpoints();
app.MapAccountEndpoints();

// No login needed and no data shown: only "Healthy" (200) or "Unhealthy" (503). The database is already
// checked at start-up (the migration above), so a running API means a working database.
app.MapHealthChecks("/health");

app.Run();

// The code above is compiled into a hidden "Program" class. Declaring it public here lets the tests start
// the API in memory with WebApplicationFactory<Program> (tests/.../Api/HealthEndpointTests.cs).
public partial class Program { }
