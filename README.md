# Prospect Research

Lead research for **suppliers to construction**, starting with small and medium **equipment rental** firms (lifts, site huts, scaffolding, dehumidifiers, toilets, lighting towers): it shows **which contractors just got work or are about to**, so the supplier can make the first contact before competitors.

It isn't a lead database, and there are no scores. A contractor or project is only shown when **something happened recently**: an open tender, a contract won, an approved project, a job ad or a new leader. Every fact shows its source and date.

> **Status:** changing direction (November 2026). The code below still has the earlier flow (finding and ranking construction companies for software salespeople); it's being rebuilt step by step. **[PRODUCT_DIRECTION.md](PRODUCT_DIRECTION.md) describes where it's going, and wins where this README disagrees.** Runs locally; not hosted yet. Sign-up is invite-only.

## Where it's going

1. **Collects events in the background** from open sources: tenders and awards (TED, Doffin), job ads (NAV), and company changes (Brønnøysund). Later: news and press releases, read by AI, which only states facts with a source and date.
2. **Fit filter, yes or no** (no points): within the customer's delivery radius from their depot, the kind of work matches what they rent, small or medium contractor, not bankrupt.
3. **Sorted by timing:** open tenders (earliest deadline) → contracts won → approved projects → job ads and new leaders. Risk (loss, falling revenue) is a separate flag that never changes the order.
4. **First region: Møre og Romsdal.**

## What the current code does (earlier direction)

1. **Finds companies** in a chosen municipality from the Brønnøysund Register Centre (contractors: industry codes 41 building and 42 civil engineering), within the employee range you choose, skipping bankrupt companies and ones being wound up.
2. **Picks the best ones**, not the first ones: all matching companies are fetched (up to 1,000, largest first), only those whose *main* industry is one of those are kept, and they're narrowed down by size, industry, age and then their accounts, before the slow lookups below.
3. **Enriches them** with:
   - the contact person (daglig leder, or the board chair / contact person when there's none),
   - revenue, profit and growth from the Register of Company Accounts,
   - the company website (from the register, or found and verified by the org number on the site),
   - a general company email (like `post@company.no`) from the company's own website.
4. **Scores them** with transparent rules ("signals"): size, industry, revenue, growth, age, contact info.
5. **Ranks them with AI** (optional): Claude ranks the top 30 for what you sell and writes up to three reasons each, plus a confidence level. Claude only sees our collected facts, and every reason must point to one of them. Reasons without evidence are discarded.
6. **Shows the results** on a website (sortable, filterable table with a details panel) and exports **Excel** and **CSV**.

The website is available in **Norwegian and English**.

## Architecture

```
Browser ──▶ Next.js website (web/) ──HTTP──▶ ASP.NET Core API (src/ProspectResearch.Api)
                                                   │
                                                   ▼
                                     ProspectResearch.Core (all the logic)
                                       │            │             │
                                       ▼            ▼             ▼
                            Brønnøysund APIs   company websites   Claude API
                                       │
                                       ▼
                                 SQLite database (cache of companies and contact info)
```

- **Core** holds all the logic. The API and the console app are thin "screens" on top of it.
- Searches run **in the background** on the API; the website polls their progress.
- Contact info and accounts are cached in the database and refreshed after 30 days.

## Tech stack

| Part | Technology |
|---|---|
| Backend | C# / .NET 10, ASP.NET Core minimal APIs, Entity Framework Core + SQLite |
| Frontend | Next.js 16 (App Router), React 19, TypeScript, Tailwind CSS 4, shadcn/ui |
| AI | Claude API via the official `Anthropic` .NET SDK (Claude Haiku 4.5, structured JSON output) |
| Exports | ClosedXML (Excel), CSV |
| Tests | xUnit v3 |
| Data | Brønnøysund Register Centre (Enhetsregisteret, Regnskapsregisteret), company websites |

## Project structure

```
ProspectResearch.slnx            .NET solution
global.json                      Makes `dotnet test` use Microsoft.Testing.Platform (needed by xUnit v3)
src/
  ProspectResearch.Core/         All logic, one folder per job:
    Brreg/                         Brønnøysund API clients (companies, roles, accounts)
    Enrichment/                    Website and email finders (polite crawling, robots.txt)
    Signals/                       Scoring rules
    AI/                            Claude ranking
    Search/                        The whole search flow (ProspectSearchService)
    History/                       Saved searches and their result snapshots ("My searches")
    Data/                          EF Core database, repository, migrations
    Export/                        Excel and CSV
    Models/, Regions/, Outreach/   Data classes, municipality search, LinkedIn links
  ProspectResearch.Api/          Web API: endpoints, background search jobs, JSON contracts
  ProspectResearch.Console/      Console app (the original V1)
tests/
  ProspectResearch.Tests/        Automatic tests for Core (folders mirror Core's)
web/                             Next.js website
  src/app/[lang]/                Pages, under /no and /en
  src/components/                Search form, results table, details panel, menu...
  src/i18n/                      Norwegian and English texts
  src/lib/api.ts                 Client for the C# API
```

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org) 20 or newer (LTS recommended)
- Optional: a Claude API key, for AI ranking. Without it, searches use the signal ranking only.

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

> **Windows/PowerShell:** if `npm` is blocked by the execution policy, use `npm.cmd` instead, or run `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`.

The console app still works on its own:

```bash
dotnet run --project src/ProspectResearch.Console
```

### Run the tests

```bash
dotnet test
```

While the API is running, use `dotnet test --project tests/ProspectResearch.Tests` instead: a plain `dotnet test` also builds the API, whose files are locked while it runs. The tests make no AI or internet calls and never touch your database.

### Configuration

| Setting | Where | Default |
|---|---|---|
| `ANTHROPIC_API_KEY` | Environment variable | Not set → AI ranking is skipped |
| `Database:Path` | `src/ProspectResearch.Api/appsettings.json` | Empty → `%LOCALAPPDATA%\ProspectResearch\prospects.db` |
| `Cors:AllowedOrigins` | `src/ProspectResearch.Api/appsettings.json` | `http://localhost:3000` |
| `Limits:MonthlyAiSearches` | `src/ProspectResearch.Api/appsettings.json` | `100` AI searches per user per month (admins: no limit) |
| `API_URL` | `web/.env.local` (see `web/.env.example`) | `http://localhost:5080` |

Never commit API keys. The key is read from the environment and stays on the server; the website never sees it.

The website forwards every `/api/...` request to the C# API (Next.js rewrites), so the browser only talks to one site. That keeps the login cookie simple and secure.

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
| `GET` | `/api/municipalities` | All Norwegian municipalities |
| `GET` | `/api/searches` | My searches, newest first |
| `GET` | `/api/searches/usage` | My AI searches this month, and my limit |
| `POST` | `/api/searches` | Start a search (runs in the background); returns its ID |
| `GET` | `/api/searches/{id}` | Progress, and the results when done |
| `GET` | `/api/searches/{id}/excel` | Results as Excel |
| `GET` | `/api/searches/{id}/csv` | Results as CSV |
| `POST` | `/api/auth/register` | Create an account with an invite code, and log in |
| `POST` | `/api/auth/login` | Log in (sets a secure HttpOnly cookie) |
| `POST` | `/api/auth/logout` | Log out |
| `GET` | `/api/auth/me` | Who is logged in (401 if nobody) |
| `POST` | `/api/account/password` | Change my password (current + new) |
| `POST` | `/api/account/delete` | Delete my account and all my searches (confirmed with the password) |

The `/api/searches` endpoints need a login (401 otherwise), and each user only sees their own searches: someone else's search answers 404, like one that doesn't exist. `/api/municipalities` is public.

Every search is saved in the database with a snapshot of its result, so reopening it (or downloading its Excel/CSV) is free and survives restarts. While a search runs, its live progress comes from memory. Searches cut off by a restart are marked as failed when the API starts.

Searches with AI ranking (the ones that cost money) count against a monthly limit per user, `Limits:MonthlyAiSearches` (100 during the free test period). It resets at midnight on the 1st, Norwegian time. Searches without AI are unlimited, failed searches don't count, and admins have no limit. At the limit, starting an AI search answers 429 with the code `monthlyLimitReached`.

Login is protected by an account lockout (15 minutes after 5 wrong passwords) and a rate limit (10 attempts per minute). Errors come back as problem-details JSON with a `codes` list, for example `["inviteUsed"]`.

Try them at http://localhost:5080/scalar while the API runs.

## Data and privacy

- Company data comes from **public registers** (the Brønnøysund Register Centre) and companies' **own public websites**.
- Only **general** company email addresses are collected (`post@`, `firmapost@`, ...), never personal ones.
- Website visits are polite: the crawler identifies itself, respects `robots.txt`, and only opens a couple of pages per company.
- With AI ranking on, the collected company facts are sent to Anthropic's Claude API to write the reasons.

## Roadmap

- [x] Console app (V1): search, enrichment, signals, AI ranking, Excel
- [x] Web API with background searches
- [x] Website: search, live progress, results table, details, Excel/CSV download
- [x] Norwegian and English
- [x] AI reasons and progress texts in the user's language
- [x] Login with invite codes; searching needs a login, and each user only sees their own searches
- [x] Searches saved per user ("My searches")
- [x] Settings (change password, delete account) and a monthly AI search limit
- [x] Free test version (beta) page
- [ ] **New direction** (see [PRODUCT_DIRECTION.md](PRODUCT_DIRECTION.md)):
  - [ ] Check the data sources (TED, Doffin, NAV job feed, Kartverket) with real examples
  - [ ] Events collected in the background, fit filter, sorting by timing (no points)
  - [ ] Customer setup (what you rent, depot, radius) and the new results page
  - [ ] AI as researcher: news and press releases, with source and date
- [ ] Hosting, then a first rental firm in Møre og Romsdal as tester; payments later
