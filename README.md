# Prospect Research

Lead research for **suppliers to construction**, starting with small and medium **equipment rental** firms (lifts, site huts, scaffolding, dehumidifiers, toilets, lighting towers): it shows **which contractors just got work or are about to**, so the supplier can make the first contact before competitors.

It isn't a lead database, and there are no scores. A contractor or project is only shown when **something happened recently**: an open tender, a contract won, an approved project, a job ad or a new leader. Every fact shows its source and date.

**Try it: [prospect-research-plum.vercel.app](https://prospect-research-plum.vercel.app)** (Norwegian and English). The search needs an account, and sign-up is by invitation: ask for test access on the [contact page](https://prospect-research-plum.vercel.app/en/contact).

<p>
  <img src="docs/images/search-desktop.png" alt="The search on a computer: what the firm rents, its depot and delivery distance, then the leads in a table with source links" width="70%">
  &nbsp;
  <img src="docs/images/search-phone.png" alt="The same leads on a phone, one block per lead" width="24%">
</p>
<sub>Screenshots with example data (made-up companies and notices).</sub>

> **Status:** live as a free, invite-only test version (December 2026): the API runs on Azure App Service, the website on Vercel. Next: interviews with rental firms, then the setup saved in settings and a details panel (Phase 3), and AI reading news (Phase 4). **[PRODUCT_DIRECTION.md](PRODUCT_DIRECTION.md) describes where it's going, and wins where this README disagrees.**

## Highlights

- **A background collector over five public sources.** Doffin, TED, NAV's job feed, Brønnøysund and Kartverket are read every 6 hours into the database, with retries, polite pacing and `Retry-After` respected. A search only filters what's stored, so it answers in well under a second.
- **Relevance with measured quality.** Rules (CPV codes, title words) remove the obvious mismatches; for the rest, Claude Sonnet gives a yes / no / unsure verdict per rental type, backed by a quote from the notice (no quote means "unsure", and the row is shown, tagged). Measured on a labelled test set of 263 real notices: **precision 85–91 % and recall 96–100 %** for all six rental types ([the run](docs/test-runs/2026-11-09-step7-v5-dehumidifiers.md), [the labelling guide](docs/RELEVANCE_GUIDE.md); labels written from the guide with Claude, about 50 checked by hand). A test fails the build if a change scores below the last saved run.
- **AI on a budget.** Every call is logged with its tokens and cost, with a hard monthly limit (NOK 100); about NOK 0.02 per notice. Without a key, or over the limit, the rules alone decide.
- **CI/CD and infrastructure as code.** Azure Pipelines builds and runs 300+ tests on every push; on `main` it deploys the Bicep infrastructure and the API, then smoke-tests `/health`. Docker Compose runs the whole stack locally with one command.
- **Secure by default.** Invite-only sign-up with ASP.NET Core Identity, HttpOnly cookies, account lockout and a login rate limit; keys live only in environment variables and Azure's secret store, never in git.
- **Bilingual, and works on phones.** Norwegian and English; on a phone the menu folds away and the results become one block per lead.

## What it does

1. **Collects events in the background** (every 6 hours) from open sources, for all of Norway:
   - open tenders and contracts won from **TED** and **Doffin** (24 months of awards the first time);
   - contractors' **job ads** from NAV;
   - **new contractor companies** and **new daglig leder** from Brønnøysund;
   - Brønnøysund facts about every winner and buyer (industry, size, revenue, branches, bankrupt or not), and Kartverket's municipality points for distances.
2. **Searches for a rental firm:** what they rent, their depot address(es) and how far they deliver (15/30/50 km or the whole county), big contractors on or off.
   - **Fit filter, yes or no** (no points): inside the delivery area (straight-line distance from the nearest depot), not bankrupt, not a big contractor (unless switched on), and the kind of work matches what they rent.
   - **Recent only:** open tenders until their deadline, everything else from the last 21 days.
   - **Sorted by timing:** open tenders (earliest deadline) → contracts won → job ads, new companies and new leaders. The same project from TED and Doffin is shown once.
   - A separate **risk flag** (green/yellow/red, from bankruptcy and the accounts) that never changes the order, and a **"Ny i området"** tag when the winner is based more than 100 km away with no branch nearby.
   - Every fact links to its source; the list also says how many events were hidden, and why ("Vis skjulte" lists the tenders hidden for their kind of work).
3. **Checks if each tender or contract fits what the firm rents:** hard rules on CPV codes and title words first (service contracts, supplies, consultancy, subsidy competitions…); the rest is read by Claude Sonnet, which answers yes, no or unsure per rental type with a quote from the text. Unsure rows are shown with an "Usikker" tag, and hidden ones can be listed with the reason. The AI never ranks.

The website is available in **Norwegian and English**.

## Architecture

```
Browser ──▶ Next.js website (web/) ──HTTP──▶ ASP.NET Core API (src/ProspectResearch.Api)
                                                   │
                                                   ▼
                                     ProspectResearch.Core (all the logic)
                                                   │
         collector (background, every 6 h) ◀───────┴───────▶ search (POST /api/leads)
           │                                                     │
           ▼                                                     │
  TED · Doffin · NAV · Brønnøysund · Kartverket                  │
           │                                                     │
           ▼                                                     ▼
                  SQLite database (events, organisations, municipality points, users)
```

- **Core** holds all the logic. The API and the console app are thin "screens" on top of it.
- The **collector** reads each source once and stores what it finds; a **search only filters the stored events**, so it answers in well under a second and costs nothing.

## Tech stack

| Part | Technology |
|---|---|
| Backend | C# / .NET 10, ASP.NET Core minimal APIs, Entity Framework Core + SQLite |
| Frontend | Next.js 16 (App Router), React 19, TypeScript, Tailwind CSS 4, shadcn/ui |
| AI | Claude API (Anthropic .NET SDK), structured JSON answers, cost logged per call |
| Tests | xUnit v3, with fakes for every outside service; a labelled test set for the relevance check |
| Hosting | API on Azure App Service (Linux), infrastructure in Bicep, CI/CD in Azure Pipelines; website on Vercel |
| Containers | Docker (multi-stage images), Docker Compose |
| Data | TED, Doffin, NAV job feed, Brønnøysund Register Centre (Enhetsregisteret, Regnskapsregisteret), Kartverket. Details: [docs/DATA_SOURCES.md](docs/DATA_SOURCES.md) |

## Project structure

```
ProspectResearch.slnx            .NET solution
global.json                      Makes `dotnet test` use Microsoft.Testing.Platform (needed by xUnit v3)
src/
  ProspectResearch.Core/         All logic, one folder per job:
    Ted/, Doffin/, Nav/            Clients and mappers for each event source
    Brreg/                         Brønnøysund API clients (organisations, changes, roles, accounts)
    Geo/                           Kartverket: municipality points, address search, distances
    Collector/                     The collectors that fill the events table, and the collection plan
    Events/                        The event model and its store (TriggerEvents, TenderBidders)
    Organisations/                 Brønnøysund facts about winners and buyers, new daglig leder
    Overview/                      Events as they're shown: where the work is, "Ny i området"
    Relevance/                     Rules and the Claude check (does the work fit what the firm rents?), the test set's evaluator
    AI/                            Logging every AI call's cost, and the monthly limit
    Review/                        The quality review export (notices as CSV, for labelling)
    Fit/                           The customer setup and the yes/no fit filter
    Leads/                         The search: recent, merged, ordered by timing, risk flag
    Accounts/                      User accounts and invite codes (ASP.NET Core Identity)
    Data/                          EF Core database and migrations
    Enrichment/, Outreach/         Website/email finders and LinkedIn links (kept for the contact section, Phase 3)
    Http/, Models/, Regions/       Shared retries, data classes, counties and NUTS codes
  ProspectResearch.Api/          Web API: endpoints, the collector worker, JSON contracts
  ProspectResearch.Console/      Console app: collect, events, leads and admin commands
tests/
  ProspectResearch.Tests/        Automatic tests for Core (folders mirror Core's) and the API's /health
infra/                           Bicep: the Azure App Service Plan and Web App (main.bicep, main.bicepparam)
azure-pipelines.yml              CI/CD: build and test on every push and pull request, deploy to Azure
Dockerfile, docker-compose.yml   The API image, and the whole stack locally (web/Dockerfile for the website)
docs/DATA_SOURCES.md             What each data source gives, with real numbers
docs/RELEVANCE_GUIDE.md          What counts as a good lead for each rental type (the test set's labels)
docs/test-runs/                  Every quality step's measured precision and recall
docs/AZURE_SETUP.md              Step by step: what to set up in the Azure portal and Azure DevOps
web/                             Next.js website
  src/app/[lang]/                Pages, under /no and /en
  src/components/                Search setup form, lead list, menu, forms...
  src/i18n/                      Norwegian and English texts
  src/lib/api.ts                 Client for the C# API
```

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org) 20 or newer (LTS recommended)
- A Doffin API key (free, Doffin's "Public API") as the environment variable `DOFFIN_API_KEY`. Without it, only TED is collected.

### Run it

Start the API and the website in two terminals, from the repository root:

```bash
# Terminal 1: the API → http://localhost:5080 (API test page: http://localhost:5080/scalar)
dotnet run --project src/ProspectResearch.Api
```

```bash
# Terminal 2: the website → http://localhost:3000
cd web
npm install      # first time only
npm run dev
```

Then open http://localhost:3000. The database is created automatically on first start.

**The first collection run takes a while** (TED's 24 months of awards about 30 minutes, NAV about 30 minutes, the Brønnøysund lookups 15–20 minutes); until it's done, searches find little. Later runs only fetch what's new.

> **Windows/PowerShell:** if `npm` is blocked by the execution policy, use `npm.cmd` instead, or run `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`.

The console app runs the same Core code without the website (run it without a command for the list):

```bash
dotnet run --project src/ProspectResearch.Console -- collect            # collect all sources now (or: collect ted / doffin / nav / brreg / organisations)
dotnet run --project src/ProspectResearch.Console -- events --county 15 # list a county's collected events
dotnet run --project src/ProspectResearch.Console -- leads --depot "Storgata 1, 6413 Molde" --radius 50 --rents scaffolding,lifts
dotnet run --project src/ProspectResearch.Console -- check-tenders --dry-run   # the AI check: how many, the most it can cost
dotnet run --project src/ProspectResearch.Console -- export-review             # the quality review's rows as CSV (docs/RELEVANCE_GUIDE.md)
dotnet run --project src/ProspectResearch.Console -- evaluate-relevance --name <step> --compare docs/test-runs/<previous>.json   # precision/recall per rental type, saved in docs/test-runs/
dotnet run --project src/ProspectResearch.Console -- check-relevance-set --model sonnet --dry-run   # the AI's verdicts for the test set (add --verdicts <file> to evaluate-relevance)
```

### Run it with Docker

Instead of the two terminals above, [Docker Desktop](https://www.docker.com/products/docker-desktop/) can run both parts, without .NET or Node.js installed:

```bash
docker compose up --build    # first time 5–10 minutes (downloads the base images) → http://localhost:3000
```

- `Dockerfile` (repository root) builds the API, with the console app in `/app/console`; `web/Dockerfile` builds the website (Next.js standalone output); `docker-compose.yml` starts both. The website reaches the API inside Docker as `http://api:8080`. The API is also on http://localhost:5080.
- The database lives in the Docker volume `api-data`, separate from the one on your PC, so it starts empty and keeps its data across restarts and rebuilds. `docker compose down -v` deletes it.
- Settings: copy `.env.example` to `.env`. The collector is on (`COLLECTOR_ENABLED=false` switches it off), `DOFFIN_API_KEY` comes from your environment, and the AI check is off (no Claude key is passed in).
- Admin commands run inside the container (always with `--database`):

  ```bash
  docker compose exec api dotnet console/ProspectResearch.Console.dll create-admin --database /data/prospects.db
  ```

Stop `dotnet run` and `npm run dev` first: they use the same ports.

### Run the tests

```bash
dotnet test
```

Stop the API first: the tests also build the API (for the `/health` test), and its files are locked while it runs. The tests make no internet calls and never touch your database.

### Configuration

| Setting | Where | Default |
|---|---|---|
| `DOFFIN_API_KEY` | Environment variable | Not set → Doffin is skipped |
| `NAV_API_TOKEN` | Environment variable | Not set → NAV's public test token (development only) |
| `ANTHROPIC_API_KEY` | Environment variable | Not set → the AI check of unclear tenders is skipped (they're shown) |
| `Ai:MonthlyLimitNok`, `Ai:UsdToNok` | `src/ProspectResearch.Api/appsettings.json` | `100` (hard stop), `12` |
| `Database:Path` | `src/ProspectResearch.Api/appsettings.json` | Empty → `%LOCALAPPDATA%\ProspectResearch\prospects.db` |
| `Collector:Enabled`, `Collector:EveryHours` | `src/ProspectResearch.Api/appsettings.json` | `true`, `6` |
| `Cors:AllowedOrigins` | `src/ProspectResearch.Api/appsettings.json` | `http://localhost:3000` |
| `API_URL` | `web/.env.local` (see `web/.env.example`) | `http://localhost:5080` |

Never commit API keys. Keys are read from the environment and stay on the server; the website never sees them.

The website forwards every `/api/...` request to the C# API (Next.js rewrites), so the browser only talks to one site. That keeps the login cookie simple and secure.

### Deploying to Azure

The API can run on Azure App Service. Three parts work together:

- **Tests** (`tests/ProspectResearch.Tests`, xUnit v3): unit tests for Core with fakes instead of real APIs (pretend TED, Doffin, NAV, Brønnøysund and Claude, and a pretend `HttpMessageHandler` for the retry and timeout handling in `Http/RetryingRequests`), throwaway SQLite files instead of the real database, and one test that starts the whole API in memory (`WebApplicationFactory`) and checks that `/health` answers 200. No test calls the internet or the AI.
- **Infrastructure as code** (`infra/main.bicep`, region North Europe, because the free trial has no App Service quota in Norway East and West Europe isn't accepting new customers): a Linux App Service Plan (F1 Free, because a free trial subscription has no B1 quota; B1 is the cheapest tier with "Always On", which keeps the background collector running, and the Bicep turns Always On on for every tier except F1) and a Web App running .NET 10, HTTPS only, FTP off, TLS 1.2, with App Service's health check on `/health`. Its settings: the database in `/home/data/prospects.db` (App Service storage that survives restarts), forwarded headers on (so the login rate limit sees each visitor's real address), the collector on. Secrets are `@secure()` parameters, read in `infra/main.bicepparam` from environment variables the pipeline sets, so they're never in git or in Azure's deployment history. Deploying again only changes what's different.
- **The pipeline** (`azure-pipelines.yml`, Azure Pipelines connected to this GitHub repository):
  1. **Build and test**, on every push and every pull request into `main`: restore, build (Release), run all tests (results in the run's Tests tab), publish the API (with the console app's admin commands in a `console` folder, for creating users on Azure through SSH) and zip it, and keep the zip and `infra/` as artifacts. A second job builds the API's Docker image (only built, never pushed), so the Docker setup can't break unnoticed.
  2. **Deploy**, only for pushes to `main`, never for pull requests: check the Bicep files, show what will change (`what-if`), deploy the infrastructure, deploy the same zip to the Web App, then a smoke test calls `https://<app>/health` until it answers 200 (or fails the run after 5 minutes). It runs in the `production` environment (deploy history, optional approval) and is the only stage that can read the secrets (variable group `prospectresearch-secrets`).

The one-time manual setup (resource group, budget alert, service connection, variable group, environment, connecting the pipeline) is in [docs/AZURE_SETUP.md](docs/AZURE_SETUP.md). On Azure, the Claude key is left empty for now, so the AI check is off and costs nothing (unclear notices are shown). The website is deployed separately on Vercel, connected to this repository; its `API_URL` setting points at the Azure API.

### Accounts

Sign-up is invite-only. Create the first admin account and invite codes with the console app:

```bash
dotnet run --project src/ProspectResearch.Console -- create-admin
dotnet run --project src/ProspectResearch.Console -- create-invite
dotnet run --project src/ProspectResearch.Console -- list-invites
dotnet run --project src/ProspectResearch.Console -- reset-password   # a user forgot their password
```

Add `--database <path>` to any of them to use another database file, for example a test database.

## API

| Method | Endpoint | Description |
|---|---|---|
| `POST` | `/api/leads` | The search: what you rent, depot addresses, radius, big contractors on/off → the leads, and what was hidden |
| `POST` | `/api/auth/register` | Create an account with an invite code, and log in |
| `POST` | `/api/auth/login` | Log in (sets a secure HttpOnly cookie) |
| `POST` | `/api/auth/logout` | Log out |
| `GET` | `/api/auth/me` | Who is logged in (401 if nobody) |
| `POST` | `/api/account/password` | Change my password (current + new) |
| `POST` | `/api/account/delete` | Delete my account (confirmed with the password) |

`/api/leads` needs a login (401 otherwise). Its depot addresses are looked up with Kartverket. Errors come back as problem-details JSON with a `codes` list the website translates, for example `["depotNotFound"]`.

Login is protected by an account lockout (15 minutes after 5 wrong passwords) and a rate limit (10 attempts per minute).

Try them at http://localhost:5080/scalar while the API runs.

## Data and privacy

- Only **open sources** with a public API or open licence: TED, Doffin, NAV's job feed, the Brønnøysund Register Centre, Kartverket. Never paywalled sources, Byggfakta, or pages `robots.txt` disallows.
- **As little personal data as possible:** no job ad texts or contact persons from NAV, no birth dates from Brønnøysund; for contractors only the current daglig leder's name is kept, to notice a new one.
- Every fact shown has its source and date.

## Roadmap

- [x] Earlier direction (software salespeople): search, enrichment, scoring, AI ranking, Excel. Replaced by the new search in November 2026
- [x] Website basics: Norwegian and English, login with invite codes, settings (change password, delete account), beta page
- [ ] **New direction** (see [PRODUCT_DIRECTION.md](PRODUCT_DIRECTION.md)):
  - [x] Check the data sources (TED, Doffin, NAV job feed, Kartverket) with real examples
  - [x] Events collected in the background, fit filter, sorting by timing (no points), distance from depots
  - [x] Quality review: a labelled test set, measured precision/recall per rental type, rules + Claude verdicts
  - [ ] Customer setup saved in settings, the final results page with a details panel, "Prosjekter jeg følger"
  - [ ] AI as researcher: news and press releases, with source and date
- [x] Hosting: API on Azure (Bicep + Azure Pipelines), website on Vercel, Docker for running it locally
- [x] Phone-friendly website: compact menu, results as blocks
- [ ] A first rental firm as tester; payments later
