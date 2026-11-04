# Product direction (October 2026)

This file explains a **change of direction** for Prospect Research. Read it before changing search, signals, ranking or the results UI. Where the current code or README disagrees with this file, **this file wins**.

## The change in one sentence

We no longer help *software salespeople* find *construction companies* ranked by points. We help **suppliers to construction** (first: small and medium **equipment rental** firms) see **which contractors just got work or are about to**, so they can make the first contact before competitors.

## Who is who

- **Customer / user (pays us):** a supplier to construction. MVP: small/medium equipment rental firms (lifts, site huts/brakkerigg, scaffolding, dehumidifiers, toilets, lighting towers). Later: scaffolding, containers/waste, building materials, machine dealers, staffing.
- **Prospect (shown in the list):** a **contractor (entreprenør)** or a **project** that will need equipment.
- Suppliers chase contractors, not the other way round. Big contractors (AF, Veidekke, Skanska, NCC) have multi-year framework agreements with the big rental chains (e.g. Veidekke ↔ Ramirent/Cramo, ~NOK 300m/yr). **Our target is small and medium contractors**, who rent per order from whoever reaches them first.

## Core idea: events, not points

A company is only shown if **something happened recently** (an event/trigger). Static facts (size, age, revenue) are background, never the reason to show a lead.

**Remove the points system** (`SignalDetector` points, `Prospect.Score`, rank numbers). Points were arbitrary and the customer cannot trust a number they don't understand.

### Event types (MVP)

| Event | Source | Value to customer |
|---|---|---|
| Open tender (anbud) | Doffin / TED | Highest – contractors price site setup (rigg) into their bid now |
| Contract won (tildeling) | Doffin / TED, press releases | High – contractor plans the site before start |
| Approved project (rammetillatelse), contractor not chosen | Matrikkelen (Kartverket), news | Medium – early signal, "follow" |
| Job ads (contractor hiring) | NAV job feed | Low – relationship opener |
| New company / new daglig leder | Brønnøysund | Low – relationship opener |

Zoning plans that start > ~1 year out are **not** in the main list (only "Prosjekter jeg følger").

### Tag: "Ny i området" (a rule, no AI; added 2026-11-03)

Shown on a **contract won** row when the winner is based far from the project site, so it has no local base and likely needs local equipment and site setup. The tag is shown only when **all** of these are true:
1. The winner is a **contractor**: its main industry code (Brønnøysund) starts with 41, 42 or 43. Without this, equipment suppliers that win lots on the same notice (e.g. fire equipment, pumps) would get the tag.
2. The winner's **business address** (Brønnøysund) is in a **different county** than the project site (from the notice's place of performance, or the buyer's municipality).
3. The winner has **no sub-unit (underenhet)** with an address in the project's county. Big contractors registered in Oslo often have local branches (e.g. Bravida, GK); they are not new in the area.

The row's fact line says why, with the source: e.g. "Hovedkontor i Bergen, ingen avdeling i Møre og Romsdal (Brønnøysund)". Measured in Phase 1 (Møre og Romsdal, 12 months): 1 of 15 contractor winners in TED and 3 of 23 in Doffin (BMO Elektro AS from Bergen, Stenseth Maskin AS from Orkland, Minel Land Elektriske AS from Nordre Land). Rare, but a strong lead.

### Pipeline per search

1. **Fit filter (yes/no, no points):** within the depot's delivery radius; type of work matches what the customer rents; small/medium contractor (big ones hidden by default, with a note); not bankrupt / being wound up.
   - **Big contractor (decided 2026-11-03):** on a fixed list (AF, Veidekke, Skanska, NCC, Backe, Betonmast, …) **or** more than 200 employees **or** revenue over NOK 500 M. Revenue is included because employee counts in Brønnøysund are unreliable.
2. **Must have ≥ 1 recent event** (roughly last 3 weeks; tenders until their deadline).
3. **Sort by timing:** open tenders (earliest deadline) → contracts won (earliest construction start) → approved projects (earliest start) → job ads / new leader (newest first).
4. **Risk is a separate flag** (green/yellow/red from accounts: loss, falling revenue, bankruptcy announcements). It never changes the order.

## Data sources (in order)

*Checked with real Møre og Romsdal data on 2026-11-03: see [docs/DATA_SOURCES.md](docs/DATA_SOURCES.md) for endpoints, filters and how often each field is filled.*

**Step 1 – structured APIs, no AI needed (build these first):**
- **TED** search API (open, no key; `POST /v3/notices/search`) – Norwegian above-threshold tenders and awards.
- **Doffin** (free API key via its developer portal) – Norwegian tenders and awards. *Verify that a read/search API for published notices exists.*
- **NAV job feed** (`pam-stilling-feed`, open) – job ads.
- **Brønnøysund** (already used) – company data, roles (daglig leder + change date), accounts, announcements/updates. Store the CEO's name and compare next time to detect a real CEO change (the role group's `lastChanged` alone is not reliable).
- **Kartverket address search** (free) – geocode depot and site for distance. *Verify endpoint.*
- **Matrikkelen building points** (Kartverket, open data, CC BY 4.0) – **approved projects come from here, not from municipal case records** (decided 2026-11-03): each building's permit status (RA = rammetillatelse, IG = igangsettingstillatelse), type, municipality and map point, files updated daily. It has no applicant or contractor ("Entreprenør: ikke kjent"), and no date for the status change, so the collector stores each status and notices the changes itself.

**Step 2 – public web text (AI extracts the facts):** county/municipality/Statens vegvesen/Kystverket news pages, press releases (NTB Kommunikasjon, Mynewsdesk), contractors' own news pages.

**Step 3 – later/harder:** municipal building cases and post journals (fragmented; only ~17 of 357 municipalities on eInnsyn). *Checked 2026-11-03: eInnsyn's API, the Public 360 postlists (Molde, Kristiansund) and the municipal websites' `/innsyn` pages all disallow robots, so this is out unless we get an agreement (e.g. an eInnsyn API key from Digdir).*

**Never:** paywalled news, Byggfakta (blocks crawlers), anything disallowed by `robots.txt`.

## Role of the AI (keep costs low)

The AI is a **background researcher**, not a chat window and not the ranker.
- Extract who / what / where / when / value from unstructured text, link to an org number, and **only state facts with a source and date** ("ikke kjent" instead of guessing).
- Write one "why it fits" line and an optional first message.
- Ranking stays rule-based and predictable.

Cost rules: APIs are parsed with plain code; use templates instead of AI where possible; keyword-filter text before sending it to the AI; process each text once and cache the result; cheapest model (Haiku); set a monthly spending limit.

## MVP scope

- **All of Norway (changed 2026-11-03; was Møre og Romsdal only).** We sell to rental firms in every county, and collect TED, Doffin and Matrikkelen for all of Norway. Each customer still only sees their own area (depot + radius). Web-text sources (news, press releases) are added county by county.
- Customer setup: what they rent (multi-select + free text), depot address(es), delivery radius (15/30/50 km/whole county), include big contractors (off by default).
- Output: results page + (later) a weekly email. Start with a one-time paid list; monthly subscription (no lock-in) later.

## Results UI (see design canvas "Søkeresultat v2")

**List (full width, one straight list, no sections). Columns:**
1. **Firma / prosjekt** – name, one-line "what happened", small grey line (size · home · value).
2. **Hva skjedde** – event tag: *Åpent anbud, Vant kontrakt, Godkjent prosjekt, Lyser ut stilling, Ny leder*.
3. **Hvor** – area of the work + distance from the selected depot.
4. **Status** – a **fact**, never an instruction: *Anbudsfrist 10. nov*, *Byggestart november*, *Entreprenør velges i vinter*, *Løpende*.

Group several weak job-ad events into one row ("2 firma i området lyser ut stillinger"). Under the list: how many big contractors were hidden and how many early plans were moved to "Prosjekter jeg følger".

**Side panel opens only on click** (list behind is blurred). Sections in order:
1. Hva har skjedd – events with source, date, "Sjekk" link
2. Key facts – hvor jobben er, avstand fra ditt depot, byggestart, varighet, prosjektverdi, byggherre
3. Trolig behov · anslag – equipment tags (AI estimate, always labelled) + one "why it fits" line
4. Kontakt – daglig leder (+ since when), phone, general email, website, LinkedIn search
5. Forslag til hva du kan si – optional message + Kopier
6. Om firmaet – employees, revenue, growth, profit, founded, org.nr, risk dot
7. Buttons: Kontaktet / Ikke relevant (projects: Følg prosjektet)

Do **not** show: score, rank number, coverage stats, many toggles, empty "–" columns, companies with no event.

## Wording and legal rules

- UI in Norwegian, plain and neutral. **Never pressure the user** ("Ring nå", "Ta kontakt før…" are banned). Show facts; the user decides.
- Every fact shows source + date. If unsure, say "ikke kjent".
- Only collect **general** company emails (post@, firmapost@…). Under Norwegian marketing law, emailing a named person's work address requires consent.
- Person names (daglig leder) are personal data under GDPR: only from public registers, with a privacy policy.

## Concrete code changes

- `Signals/SignalDetector` → **`TriggerDetector`** returning events `{Type, Date, Source, SourceUrl, Text, Value?, Site?, Start?}`.
- Add **`FitFilter`** (yes/no + reason) and remove `Prospect.Score`.
- Search by **region/radius from depot**, not one municipality; don't lock industries to 41/42 – let what the customer rents decide relevant work types.
- New clients: `TedClient`, `DoffinClient`, `NavJobsClient`, geocoding client.
- Update the README "What it does" section to this direction.

## Open questions (verify, don't assume)

- Does Doffin publicly show who is bidding before award? (Probably not – then the tender lead says "local contractors are probably bidding".)
- Which fields (site, start date, value) can actually be filled reliably? Adjust the UI to the data.
- When do rental firms get contacted – during bidding, after award, or only at need? Ask the first rental firm.

### Answers so far (2026-10-27, desk research)

**Who is bidding before the award?** No. The buyer can keep the bids and the bid list secret until a winner is chosen (offentleglova § 23). Once the winner is chosen, the names come out: the award notice on Doffin or TED shows the winner, and you can ask the buyer for a copy of the other bids. So an open tender is a *project* lead: show "local contractors are probably bidding" (e.g. contractors who won similar tenders in the area before).

**Which fields can be filled reliably?**

| Field | Reliable? |
|---|---|
| Winner's name and org number | Yes, in award notices |
| Who's buying, type of work, tender deadline | Yes |
| Number of bids received | Often |
| Value | Often, but sometimes only an estimate |
| Exact work address | Weak. Usually only the town or county |
| Start date | Weak. Often missing |

The bigger catch: small public jobs below the threshold, and all private projects, never show up on Doffin or TED, and those are exactly the small contractors we target. So the design needs "ikke kjent" for the start date, the town instead of a street address, and news and press releases (step 2) to fill the gaps.

**When do rental firms make contact?** Not answerable from desk research. One clue: public tenders ask contractors to price site setup (rigg) inside their bid, so contractors need rental prices while they're still bidding, and there's probably some contact at that stage. Still to ask the first rental firm.
