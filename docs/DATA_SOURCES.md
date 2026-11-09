# Data sources (checked 2026-11-03)

What the sources in [PRODUCT_DIRECTION.md](../PRODUCT_DIRECTION.md) really give, measured with read-only calls on real data (construction = CPV 45000000). The detailed field checks were done in **Møre og Romsdal** (last 12 months); since we sell in **all of Norway** (decided 2026-11-03), the volumes per county are in [All of Norway, per county](#all-of-norway-per-county). Use these numbers when designing the UI: "ikke kjent" is normal for several fields.

## Summary

| Source | Access | Møre og Romsdal, 12 months | Strong | Weak |
|---|---|---|---|---|
| **Doffin** | Free key (`DOFFIN_API_KEY`), 30 req/min | 171 open tenders, 28 awards | deadline 100 %, description 100 %, buyer org no. 100 %, small jobs (from NOK 0.8 M) | place = county only |
| **TED** | Open, no key | 62 open tenders, 19 awards | winner + org no. from each award's full file (87 % nationally), bids 100 % | start date 16–27 %, town 11–18 %; the search's winner field lists every bidder |
| **NAV job feed** | Public test token; own token for production | ~5 % of all ads | employer org no. 78 % | occupation groups don't identify contractors |
| **Brønnøysund** | Open | – | company data, sub-units, changes feeds | role "last changed" alone isn't reliable |
| **Kartverket** | Open | – | address, town and municipality → coordinates | straight line ≠ road distance |
| **Matrikkelen** (building permits) | Open, CC BY 4.0 | 93 projects in 4 weeks, 661 in 12 months | permit status, building type, municipality, map point; daily files | no contractor or applicant, no date of the status change |
| **Municipal postlists / eInnsyn** | Blocked by robots.txt | – | – | not usable |
| **Municipal + county news** | Open HTML pages (RSS blocked) | 67 articles in 4 weeks (4 sites), ~4 real building events | sometimes names the contractor and the start | keyword filter alone is noisy |

**Both Doffin and TED are needed:** of 27 TED award winners in Møre og Romsdal, 19 are also in Doffin, 8 are only in TED. Nationally (12 months), 272 of the 811 different winner org numbers are only in TED. De-duplicate events (e.g. by winner org number + buyer + date). *Correction (2026-11-05, recounted after collecting 24 months of both into the database): the counts above came from TED's search field `winner-identifier`, which lists every bidder (see "TED winners" below). With the real winners, **TED adds very few winners beyond Doffin**: of TED's 782 different winners, 770 are also Doffin winners and only 12 are only in TED; Doffin has 166 winners that TED doesn't. TED's remaining value is the list of everyone who bid (in its award files), for "likely bidders" on open tenders. Open tenders now: Doffin 262, TED 94.*

**Collected, 24 months, all of Norway (2026-11-05):**

| | Doffin | TED |
|---|---|---|
| Open tenders (events) | 6,830 | 2,931 |
| …with a deadline / a value in NOK | 99.8 % / 45 % | 77 % / 47 % |
| …no county (anywhere, several counties or none given) | 16 % | 11 % |
| "Contract won" events | 1,776 | 1,621 |
| …with name + org number / name only / no winner | 1,710 / 50 / 16 | 1,405 / 39 / 177 |
| …no county | 24 % | 13 % |
| First backfill | 3.4 min (one request per 100 notices) | ~30 min (one extra request per award) |

The missing counties are filled from the buyer's address in Brønnøysund (E2b).

## All of Norway, per county

Measured 2026-11-03 for the last 12 months (construction, CPV 45000000). Doffin and TED use NUTS codes for the place; Matrikkelen uses Brønnøysund's county numbers. A notice for several counties is counted in each (132 Doffin notices). "Matrikkelen projects" = buildings that got permit status RA or IG (garages, sheds and cabins left out), grouped by property; see [Matrikkelen](#matrikkelen-building-permits).

| County | NUTS | Nr | Doffin tenders | … last 4 weeks | Doffin awards | TED tenders | TED awards | Matrikkelen projects, 4 weeks | … 12 months |
|---|---|---|---|---|---|---|---|---|---|
| Vestland | NO0A2 | 46 | 485 | 45 | 74 | 194 | 69 | 195 | 1,436 |
| Trøndelag | NO060 | 50 | 331 | 20 | 36 | 151 | 33 | 139 | 1,009 |
| Nordland | NO071 | 18 | 294 | 32 | 21 | 108 | 21 | 45 | 291 |
| Rogaland | NO0A1 | 11 | 288 | 20 | 71 | 150 | 62 | 178 | 1,533 |
| Innlandet | NO020 | 34 | 269 | 29 | 26 | 116 | 28 | 82 | 680 |
| Oslo | NO081 | 03 | 257 | 30 | 108 | 184 | 117 | 75 | 483 |
| Akershus | NO084 | 32 | 232 | 11 | 73 | 125 | 72 | 136 | 1,227 |
| Troms | NO072 | 55 | 205 | 17 | 22 | 77 | 21 | 19 | 266 |
| Møre og Romsdal | NO0A3 | 15 | 171 | 16 | 28 | 62 | 19 | 93 | 661 |
| Finnmark | NO073 | 56 | 169 | 8 | 21 | 70 | 17 | 14 | 127 |
| Agder | NO092 | 42 | 165 | 16 | 33 | 79 | 27 | 101 | 915 |
| Buskerud | NO085 | 33 | 147 | 12 | 35 | 85 | 32 | 77 | 555 |
| Østfold | NO083 | 31 | 124 | 10 | 41 | 83 | 43 | 52 | 540 |
| Telemark | NO094 | 40 | 114 | 10 | 20 | 53 | 13 | 33 | 295 |
| Vestfold | NO093 | 39 | 88 | 6 | 19 | 64 | 21 | 48 | 459 |
| Svalbard | – | 21 | – | – | – | – | – | 0 | 7 |
| **No county given** | `anyw` / `NOR` | – | 207 | 20 | 66 | 122 | 64 | – | – |
| **Norway (each notice once)** | | | **3,401** | | **628** | **1,525** | **595** | **1,287** | **10,484** |

- **Volume:** about 65 Doffin construction tenders a week nationally (~300 in the last 4 weeks), plus ~1,300 new permit projects per 4 weeks in Matrikkelen. Vestland, Trøndelag, Rogaland and Akershus are the biggest; Vestfold, Telemark and Finnmark the smallest.
- **No county:** 6 % of Doffin tenders (`anyw` = "anywhere", e.g. Bane NOR, purchasing groups) and 8 % of TED tenders (only the country code `NOR`) give no county. Fall back to the buyer's business address (Brønnøysund).
- **NUTS → county (verified by the buyers in each code, e.g. NO084 = Bærum, Lillestrøm, Asker):** the table above. The 2024 NUTS codes match the 15 counties one to one.
- **Winners nationally:** Doffin awards have a winner on all 628 notices, with an org number for 943 of 962 winners (98 %). TED (corrected 2026-11-04, from the award files, 24 months): 1,137 award notices give 1,621 winners, 1,405 of them (87 %) with name + org number, 39 with a name only, and 177 awards with no winner named; 782 different winners. (The first count, "1,277 of 1,296 winners", counted every bidder.)

## Doffin (Norwegian tenders and awards, incl. the small ones)

- **Endpoint:** `GET https://api.doffin.no/public/v2/search`. Product **"Public API"** on DFØ's developer portal (not "Notices API", which is for publishing).
- **Key:** environment variable `DOFFIN_API_KEY`, sent as the header `Ocp-Apim-Subscription-Key`. **Never in code, logs, output or git.**
- **Limit:** 30 requests per minute. On **429**, wait for the `Retry-After` header. Up to 100 hits per page (`numHitsPerPage`, `page`).
- **At most 1,000 hits per query** ("Unable to access more than the top 1000 hits"): all of Norway has ~4,600 construction notices a year, so the collector asks **one month at a time** (`issueDateFrom` + `issueDateTo`, ~170–510 per month) and checks `numHitsTotal` before paging.
- **Filters that work:** `location` (NUTS, Møre og Romsdal = `NO0A3`), `cpvCode` (hierarchical: `45000000` = all construction), `type` (`COMPETITION`, `RESULT`), `issueDateFrom` and `issueDateTo` (YYYY-MM-DD), `status` (`ACTIVE`). `fromDate` is ignored.
- **Result fields:** `id`, `buyer[]` (name + `organizationId`), `heading`, `description`, `locationId[]` (NUTS), `estimatedValue` (amount, currency), `type` (e.g. `ANNOUNCEMENT_OF_COMPETITION`, `ANNOUNCEMENT_OF_CONCLUSION_OF_CONTRACT`, `ADVISORY_NOTICE`, `CANCELLED_OR_MISSING_CONCLUSION_OF_CONTRACT`), `status`, `issueDate`, `deadline`, `publicationDate`, `receivedTenders`, `cpvCodes[]`, `lots[]` (`heading`, `description`, `winner[]` with name + `organizationId`), `doffinClassicUrl`.

Møre og Romsdal, construction, 12 months: **218 notices** = 171 open tenders, 28 awards, 16 advisory notices, 3 cancelled.

| Field | Open tenders (171) | Awards (28) |
|---|---|---|
| Deadline | 171 (100 %) | 7 |
| Estimated value | 95 (56 %); median NOK 11 M, from 0.8 M to 750 M | 17 (61 %); median 18 M |
| Number of bids received | – | 25 (89 %) |
| Description (full text) | 171 (100 %) | 28 (100 %) |
| Buyer org number | 171 (100 %) | 28 (100 %) |
| Winner org number | – | 32 of 33 winners |
| Place finer than the county | **0** | **0** |

→ **Place:** use the buyer's municipality (buyer org number → Brønnøysund address) or the description text. → The full description is good input for the AI step (start date, site) later.

## TED (EU tenders and awards)

- **Endpoint:** `POST https://api.ted.europa.eu/v3/notices/search`, open, no key. Body: `query` (expert search), `fields[]`, `limit` (≤ 100), `page`. Unknown fields give an error listing all ~1,800 valid field names.
- **Query:** `place-of-performance=NO0A3 AND classification-cpv=45000000 AND publication-date>=YYYYMMDD`.
- **Useful fields:** `notice-type` (`cn-standard` tender, `can-standard` award, `pin-only` prior information), `publication-date`, `notice-title`, `buyer-name`, `deadline-receipt-tender-date-lot`, `estimated-value-proc`, `winner-name`, `winner-identifier`, `received-submissions-type-val`, `contract-duration-start-date-lot`, `contract-duration-period-lot`, `place-of-performance-city-lot`, `place-of-performance-post-code-lot`, `place-performance-street-lot`.

Møre og Romsdal, construction, 12 months: **92 notices** = 62 open tenders, 19 awards, 11 prior information.

| Field | Open tenders (62) | Awards (19) |
|---|---|---|
| Tender deadline | 52 (84 %) | – |
| Estimated value | 44 (71 %) | 8 (42 %) |
| Winner name + org number | – | 19 (100 %) |
| Number of bids received | – | 19 (100 %) |
| Start date | 17 (27 %) | 3 (16 %) |
| Duration | 43 (69 %) | 7 (37 %) |
| Town of the work | 11 (18 %) | 2 (11 %) |
| Street address | 9 (15 %) | 0 |

All of Norway, 12 months: 2,360 construction notices (1,525 tenders, 595 awards, 191 prior information); query `buyer-country=NOR AND classification-cpv=45000000 AND publication-date>=...`, 24 pages of 100, no hit cap met. The field `place-of-performance` returns the NUTS codes (plus `NOR`).

**Winner IDs** are Norwegian org numbers, but in several formats: `959870373`, `914 366 240`, `NO913536770MVA` (VAT format). Keep the 9 digits and check the last (mod-11) digit; anything else (8 digits, a name, a typo) = no org number (`Models/OrgNumber.Normalise`).

**TED winners: the search can't tell winners from bidders (found 2026-11-04).** Despite its name, the search field `winner-identifier` holds the org number of **every company that bid**; `winner-name` only names the real winners. Checked against 5 award files: in 725241-2026 two companies bid and only BMO Entreprenør AS won; in 750446-2026 five bid and one won; when every bidder won (714650-2026, 734131-2026) the two lists are the same length. The exact winners are in each award's full file (eForms XML, `https://ted.europa.eu/en/notice/{id}/xml`, allowed by robots.txt): signed contract (`SettledContract`) → winning tender (`LotTender`) → bidder (`TenderingParty`) → company (`Organization`, name + org number). The collector reads that file for every award (`Ted/TedAwardXml`), one request per award: the 24-month backfill took about 30 minutes, later runs under a minute. Using the search field alone gave 2,664 "contract won" events in 24 months; the files give 1,621, so about 1,040 were bidders that lost. The files also list every bidder, which E2 can use for "likely bidders" on open tenders.

## "Ny i området": award winners from outside the county

The rule (see PRODUCT_DIRECTION.md): a contractor winner (main industry 41/42/43) whose business address is in another county **and** that has no sub-unit (underenhet) in the project's county.

| Awards in Møre og Romsdal, 12 months | TED | Doffin |
|---|---|---|
| Winners | 28 | 33 |
| Not contractors (equipment suppliers on the same notice) | 13 | 9 |
| Contractors with a head office in the county | 12 | 18 |
| Contractors from outside, with a branch in the county (Bravida, GK) | 2 | 2 |
| **Ny i området** | **1** | **3** |
| No usable org number | 2 | 1 |

The naive check ("head office outside the county") would have tagged 10 TED winners, 9 of them wrongly. Found: **BMO Elektro AS** (Bergen), **Stenseth Maskin AS** (Orkland), **Minel Land Elektriske AS** (Nordre Land).

**All of Norway, 12 months, with the real winners (2026-11-05, code: `Overview/NewInAreaRule`, Brønnøysund facts for 1,206 winners and buyers):** 296 of 1,522 award events (19 %) get the tag (TED and Doffin counted separately, so a project on both counts twice). Møre og Romsdal: 4 = exactly the three companies above (BMO Elektro twice: on both TED and Doffin). **But neighbouring counties inflate it:** Oslo 89 of 299 (46 of them contractors from Akershus, 14 from Buskerud) and Akershus 66 of 178 (23 from Oslo, 17 from Buskerud). A contractor from Lillestrøm working in Oslo isn't new in the area, so the county test is too rough around Oslo; a distance test (head office → the work, with Kartverket) would fix it. Elsewhere it's 4–23 per county.

**By distance (2026-11-05, option A, `Overview/NewInAreaRule`, Kartverket municipality points):** when the work's municipality is known (a local buyer's), the winner's address must be more than 100 km away in a straight line with no branch within 100 km; when only the county is known (most tenders: national buyers like Statsbygg give no municipality), more than 100 km from the *nearest* municipality in that county and no branch in it. All of Norway, 12 months: **95 of 1,522 award events (6 %)**, down from 296; Oslo 89 → 23, Akershus 66 → 7, Østfold 22 → 0. Møre og Romsdal: 3 (BMO Elektro from Bergen, twice, and Minel Land Elektriske from Nordre Land); Stenseth Maskin (Orkland, within 100 km of the county's edge) is no longer tagged: the rule leans towards a missed tag over a wrong one.

*Correction (2026-11-04): the TED column counted every bidder as a winner (see "TED winners" above). From the award files, the same period has 20 real TED winners in Møre og Romsdal, not 28; the breakdown above isn't recounted yet. BMO Elektro AS is confirmed as a real TED winner (418579-2026), so the TED "Ny i området" result stands. The Doffin column is not affected: Doffin names the winner per lot.*

## NAV job feed (pam-stilling-feed)

- **Endpoints:** `GET https://pam-stilling-feed.nav.no/api/v1/feed` (pages of 1,000, follow `next_url`), `GET /api/v1/feedentry/{uuid}` (one ad). Start from a date with the `If-Modified-Since` header (otherwise the feed starts in 2023).
- **Token:** `GET /api/publicToken` gives a public token **for experiments only** (rotates). For production, register as a consumer by emailing nav.team.arbeidsplassen@nav.no (accept the terms; give company name, contact email, phone, contact person).
- **Fields:** `ad_content.employer` (`name`, `orgnr`, `homepage`), `workLocations[]` (`address`, `city`, `postalCode`, `municipal`, `county`), `occupationCategories[]` (`level1`, `level2`), `published`, `expires`, `title`. Inactive ads have no content.
- **500 active ads from one week:** employer org number 78 %, county 78 %, postal code 72 %, street address 63 %; ~5 % in Møre og Romsdal.
- **Contractors must be recognised by org number** (matched to Brønnøysund industry 41/42/43): the occupation group "Håndverkere" mixes carpenters with marine mechanics. The same ad can appear more than once: de-duplicate by `uuid`.
- **The feed only names the business** (`_feed_entry`: `businessName`, `municipal`, `status`); the org number is only in each ad's entry, so every new ad costs one request. `If-Modified-Since` must be a correct HTTP date (a wrong weekday is ignored, and the feed then starts in 2023). The public token comes from `/api/publicToken` as a line of text plus the token.
- **Collected, 3 weeks, all of Norway (2026-11-05, `Collector/NavCollector`):** 7,237 open ads checked in 50 minutes; **172 (2.4 %) from contractors**, from 127 companies (20 of them also won a contract in the last 24 months). Every one has a county; 76 have a dated application deadline (others say e.g. "Snarest"). Most per county: Vestland 28, Akershus 21, Rogaland 18, Oslo 17; Møre og Romsdal 14 (11 companies, mostly small local builders).
- **NAV gives the branch's org number** (a sub-unit), so the ad is linked to its parent company (the same number its contracts use).
- **Why so few:** checked by business name, most "construction-sounding" employers that weren't kept are rightly not contractors (builders' merchants, manufacturers, municipal building departments). A few related trades are registered under other codes: construction staffing (78.200, e.g. Baas Entreprenør), landscaping (81.300, anleggsgartnere), concrete products (23.630). Whether they count is for the fit filter (E5), by what the customer rents.

## Brønnøysund (already used)

- Companies: `/enhetsregisteret/api/enheter/{orgnr}` (business address `forretningsadresse.kommunenummer`; the first two digits = county, Møre og Romsdal = 15), main industry `naeringskode1`.
- Sub-units (local branches): `/enhetsregisteret/api/underenheter?overordnetEnhet={orgnr}` (`beliggenhetsadresse.kommunenummer`).
- **Changes feeds:** `/enhetsregisteret/api/oppdateringer/enheter?dato=...` (new / changed / deleted companies, ~7,700 changes per day for all Norway) and `/enhetsregisteret/api/oppdateringer/roller?afterTime=...` (role changes). Store CEO names and compare to detect a real change.
- **New contractor companies (E4, 2026-11-05):** one search, no feed needed: `/enheter?naeringskode=41,42,43&fraRegistreringsdatoEnhetsregisteret=...&tilRegistreringsdatoEnhetsregisteret=...`. Over 4 weeks: 478 hits = 192 sole traders (ENK), 170 AS, 87 bankruptcy estates (KBO: not new businesses) and 29 foreign branches (NUF). We keep AS, ASA, ANS and DA (`organisasjonsform=AS,ASA,ANS,DA`): about **40 a week** nationally (115 in the last 3 weeks; Akershus 19, Vestland 13, Trøndelag 10).
- **Role change feed:** about 3,000 organisations a day (17,409 in a week), any role, any industry; each line only says *that* an organisation's roles changed (`data.organisasjonsnummer`, `time`), so the roles are read again (`/enheter/{n}/roller`, group `DAGL`, the person's name; Brønnøysund also sends the birth date, which we never read). Pages of 500, read on with the last `time`.
- **New daglig leder (E4):** we follow the contractors in our events (870 after the first run: winners, job-ad companies, new companies), record their current daglig leder once, and compare when the feed lists them. In a real week, 53 followed companies had role changes; with the same leader they give no event (the "last changed" date alone would have flagged all 53).

## Matrikkelen (building permits)

Kartverket's building register, the source for "Godkjent prosjekt" events (decided 2026-11-03).

- **Access:** open data, **CC BY 4.0** (commercial use allowed; credit "Kartverket"). Geonorge metadata: "Åpne data", "Ingen begrensninger på bruk". An older product sheet (2019) said "Norge digitalt-begrenset"; the current metadata wins.
- **Download:** one GML/SOSI/FGDB file per municipality (updated **daily**), per county and for Norway (**weekly**), listed in the Atom feed `https://nedlasting.geonorge.no/geonorge/ATOM-feeds/MatrikkelenBygning_AtomFeedGML.xml` (e.g. `Basisdata_15_More_og_Romsdal_25833_MatrikkelenBygning_GML.zip`, 34 MB zipped, 440 MB unzipped). Read it straight from the zip, building by building (all of Norway took ~15 minutes on this PC).
- **Fields per building:** `bygningsnummer`, `bygningsstatus`, `bygningstype` (3 digits; first digit 1 = housing, 2 = industry/warehouse/farm, 3 = office/shop, 4 = transport, 5 = hotel/restaurant, 6 = school/culture/sport, 7 = health, 8 = emergency services), `kommunenummer` + `kommunenavn`, `representasjonspunkt` (map point, EUREF89 UTM 33), `oppdateringsdato`, and `bruksenhet` → `matrikkelenhetId` (the property) and `adresseId`.
- **Status codes:** RA = rammetillatelse, IG = igangsettingstillatelse, MB = midlertidig brukstillatelse, FA = ferdigattest, TB = tatt i bruk (also MF, MT, GR, FS, IP).
- **Missing:** no applicant, no contractor, no size, no start date, and **no date of the status change** (`oppdateringsdato` is the building's last change of any kind). The history of statuses is only in "Matrikkelen – Bygningspunkt Utvidet", which needs access from Kartverket. → The collector stores each building's status and notices the change itself (new RA, RA → IG).
- **IG vs RA:** IG usually means the contractor has been chosen already; RA often means it hasn't. Both are "Godkjent prosjekt" with "Entreprenør: ikke kjent".
- **Møre og Romsdal, last 4 weeks:** 188 buildings updated with RA/IG; without garages, sheds and cabins 119 buildings = **93 projects** (25 semi-detached houses, 23 single houses, 14 warehouses, 9 terraced houses, 6 farm/fishing buildings, 3 apartment blocks, 3 industry, 3 sports halls, ...). Largest: 8 semi-detached houses in Kristiansund, 6 terraced houses in Ørsta.
- **All of Norway, 12 months:** 10,484 projects (15,014 buildings), of them 1,849 with RA. By type: housing 6,752, industry/warehouse/farm 2,526, school/culture/sport 311, office/shop 238, hotel/restaurant 167, transport 129, other 271.

## Municipal case records and postlists (not usable)

- **eInnsyn** (`einnsyn.no`): the website disallows `/sok` and `/api/`, and `api.einnsyn.no/robots.txt` says `Disallow: /`. Its API uses API keys; using it would need an agreement with Digdir.
- **Public 360 portals** (`molde.pj.360online.com`, `kristiansund.pj.360online.com`): `Disallow: /`.
- **Municipal websites** (Acos): `/innsyn` is disallowed. Ålesund shows building cases only in its map portal, and its 2024/2025 cases are missing there.
- → Building permits come from Matrikkelen instead; news fills in names.

## News (public pages, no AI)

Tested 2026-11-03 on the county (`mrfylke.no/nyheiter/`) and Ålesund, Molde and Kristiansund (`/aktuelt/`). All four run the same website system (Acos), so one reader fits all of them, and probably many other municipalities.

- **robots.txt:** news pages are allowed; the RSS feed (`/artikkelRSS.aspx`) and `/innsyn` are disallowed. List pages: `?Side=2`, `?Side=3`, ...; the article date is in `byline__published-date-value` (municipal articles often only have `byline__edited-date-value`).
- **4 weeks:** 67 articles; a keyword filter (kontrakt, tildel, entreprenør, totalentreprise, anbod/anbud, byggestart, riving, ferjekai, ...) matched 20; **about 4 were real building events**. So the keyword filter alone is ~20 % precise: an AI step must sort the matches.
- **Real events found:**
  - *Ørsta KKS* (county): six contractors bid on the totalentreprise; contract to be signed in November; building starts early 2027. On Doffin too, but the news adds the bid count and timing.
  - *Fjellgata, Ålesund*: "Blindheim Maskin og Transport AS" starts the work on 20 October. **Not on Doffin**: the news found a contractor and a start date we'd otherwise miss.
  - *Demolition at Brusdalsvatnet*: work going on, no contractor named.
  - *Orta ferjekai*: tender after the design work, finished 2029 → "Prosjekter jeg følger".
- **NTB Kommunikasjon** (press releases): RSS `https://kommunikasjon.ntb.no/rss/releases/latest` has only the newest 25 (about one day), so it must be read several times a day. Nothing about building in Møre og Romsdal on the test day. Mynewsdesk and contractors' own news pages are not measured yet.
- **Paywalled local papers** (Sunnmørsposten, Romsdals Budstikke, Tidens Krav, ...) are never used.

**AI extraction test (run 2026-11-04):** each of the 20 matches was sent to Claude Haiku 5.5 (`claude-haiku-5-5`, $0.10 / $0.50 per million tokens) with a fixed JSON schema (event type, project, place, buyer, contractor, start, value, exact quote), and code checked that the quote is really in the article.

- **Cost:** 47,033 input + 2,850 output tokens = **$0.006 (about NOK 0.07)** for 20 articles.
- **Found all 4 real events**, with the right type: Ørsta KKS (tender, six bids, building starts early 2027), Fjellgata (work starting, contractor "Blindheim Maskin og Transport AS", 20 October), Brusdalsvatnet (demolition going on, contractor "ikke kjent") and Orta ferjekai (planned project).
- **One more real one** I had missed by hand: Ålesund plans up to 12 small houses on three municipal plots, start planned 2027 (planned project → "Prosjekter jeg følger").
- **No guessed contractors:** every unnamed contractor came back as "ikke kjent". All 20 quotes were found word for word in their article.
- **One false positive:** a budget article ("Vil ha meir pengar til sjukehus og fylkesvegar") came back as an open tender, but **with an empty quote**. Rule for the real version: an event without a non-empty quote that is found in the text is dropped. With that rule the result was 5 of 5 right.
- The other 14 matches (ferry timetables, grants, budgets, a condolence notice) were correctly "not a building event": the AI step fixes the keyword filter's ~20 % precision.

## Kartverket (distance)

- Address → coordinates: `https://ws.geonorge.no/adresser/v1/sok?sok=...` (e.g. a depot).
- Town name → coordinates: `https://ws.geonorge.no/stedsnavn/v1/navn?sok=...&utkoordsys=4258` (e.g. "Sunndalsøra", type "Tettsted").
- Municipality → a point inside it: `https://ws.geonorge.no/kommuneinfo/v1/kommuner/{number}` (`punktIOmrade`).
- **Decision (2026-11-03):** show **straight-line distance, clearly labelled** ("ca. 115 km i luftlinje"). Road distance (fjords, ferries) later if the rental firms ask for it; it needs a routing service.

## Kind of work: CPV codes and title words (E7b, 2026-11-06)

Not every tender with a construction code (CPV 45) is a building site: broadband rollouts, LED replacements, service agreements and road operation contracts carry 45 codes too. The rules in `Relevance/TenderRules` sort each tender and contract into a kind of work, and the fit filter only hides what doesn't use what the customer rents. No AI yet (E7c).

- **What the sources give:** Doffin sends `cpvCodes` (main code first, then the general parent codes it adds itself) and a Norwegian `description`. TED sends `main-classification-proc`, `classification-cpv` (per lot, with repeats), `description-proc` (English) and `framework-agreement-lot` ("none", "fa-wo-rc", "fa-mix", ...). Doffin doesn't say whether it's a framework agreement; the title or description usually does ("rammeavtale").
- **Main codes are often not 45:** of 371 open tenders on 2026-11-06, 277 have a 45 main code; the rest have 50 (maintenance services, 19), 44 (materials and structures, 12), 71 (design, 8), 42 (machinery, 8), 32 (telecom equipment, 7), 31 (lighting equipment, 7) and others.
- **Rules, in order:** clear title words (broadband/fiber, LED/lighting/charging, snow clearing/cleaning/service agreements, demolition) → the main CPV code by its longest prefix (or the first specific one after a general main code) → building words in the title when the codes say nothing → otherwise unclear (shown). A building noun in the title with a civil-works code ("Ny sjukeheim" with a road-surface code) counts as unclear, not hidden.
- **Real results** (all sources refilled with codes and descriptions; depot in the city centre, 30 km, scaffolding and lifts):

  | City | Shown | Hidden for the kind of work | Shown, kind unclear |
  |---|---|---|---|
  | Oslo | 81 | 16 | 7 |
  | Bergen | 36 | 25 | 8 |
  | Stavanger | 11 | 8 | 3 |

  Hidden by hand-check: pipe and water works, cycle paths and roads, road operation contracts, consultancy and maintenance service framework agreements (HVAC, electrical), telecom and alarm systems. Two early mistakes found and fixed: a fire-prevention installation code (45343) was read as fencing, and "Rivearbeider" / CPV 45110000 weren't read as demolition.
- **Unclear ones left** are mostly design-and-build tenders with a design (71) or machinery (42) main code, "drift og utbedring" road contracts, and TED-only notices with English titles: the AI check (E7c) is meant for these.
- **Old events** collected before E7b have no codes: they count as unclear (shown) until `collect --from-scratch` (Doffin ~4 min, TED ~30 min).

## AI check of unclear tenders (E7c, 2026-11-06)

What the rules can't sort is read by `claude-haiku-5-5` (`Relevance/TenderChecker` + `ClaudeTenderClassifier`): 20 notices per call, title + CPV codes + the short description, thinking off, structured JSON with a kind and a quote. An answer only counts if its quote is found in the notice's text. Answers are saved per notice (`TenderChecks`) and only redone when the text or the check's version changes. Every call is logged with tokens and cost (`AiCalls`), and the check stops before a call that could pass the monthly limit (NOK 100).

- **Cost (real, all of Norway):** 100 notices = 5 calls, about 30,000 input + 4,000 output tokens = **NOK 0.06**. A first test of 3 notices: 1,511 + 152 tokens, NOK 0.003. After the first run only new notices are checked, so the monthly cost is a few kroner at most.
- **First prompt, hand-checked (97 notices):** 92 sorted with a quote, 5 left unclear. Two systematic mistakes: craft framework agreements ("Rammeavtale på malertjenester", "rørleggertjenester") were called services because of the word "tjenester", and tenders to *hire* scaffolding or modular buildings were called services or building. Fixed in prompt version 2: craft work on buildings is renovation, hiring equipment, scaffolding or modules is unclear (shown). Version 2: 88 of 100 sorted, the craft agreements are renovation, the hire tenders are shown.
- **Effect** (depot in the centre, 30 km, scaffolding and lifts; rules → rules + AI): Oslo 81 → 80 shown, unclear 7 → 0; Bergen 36 → 30 shown, unclear 8 → 1; Stavanger 11 → 10 shown, unclear 3 → 0. What the AI hid, each with its quote: buying food gas, pipe pressure testing, road operation contracts, airport asphalt, service agreements (automation, fences), a pedestrian bridge (civil works; whether bridges need scaffolding is a question for the rental firm).
- **Found on the way:** public tenders to **hire** scaffolding ("STILLAS – leie av stillas"), modular buildings and barracks exist. They are direct sales opportunities for a rental firm, not leads about contractors. Not built; a question for the rental firm interviews.

## The lists checked by hand before the rental firm interviews (E7d, 2026-11-08)

One depot in each city centre (Oslo, Bergen, Stavanger), 30 km, two setups: scaffolding + lifts, and site huts + toilets. Data: the real database with Doffin refilled (codes and descriptions) and the AI check run (37 notices, NOK 0.02).

- **Found and fixed:**
  - **The same tender 2–3 times.** Doffin publishes corrections and moved deadlines as new notices; TED and Doffin weren't merged when their deadlines differed or when one buyer had two tenders on the same deadline ("Himlingsarbeider 2571/2572"). Now: within one source, only the newest notice with the same buyer and title is kept; TED and Doffin are also merged on the buyer plus a project number both titles have ("1263101", "U2940", "EFU-10988"; a year alone doesn't count).
  - **Oslo rows without a distance** (25 of 79): Oslo is both a county and a municipality, so "county Oslo" now gives the place (Oslo, "fylke og kommune"). Bergen and Stavanger keep their county-only rows (national buyers like Statens vegvesen, Helse Vest).
  - **A framework agreement's value on every winner** ("NOK 500 M" on four ventilation firms): now "NOK 500 M (hele avtalen, 4 leverandører)".
  - **Big installers shown as small:** Bravida, Caverion, Assemblin and GK's group companies are on the big contractor list (Assemblin Caverion Norge has 118 employees and no revenue in Brønnøysund, so only its name tells).
  - Rules: "vedlikeholdsavtale"/"driftsavtale" = services; "demolition and new construction" = building.
- **The lists after the fixes:**

  | City | Scaffolding + lifts | Site huts + toilets | Without a distance |
  |---|---|---|---|
  | Oslo | 72 (27 tenders, 7 contracts won, 40 job ads/new companies/leaders) | 79 (30, 9, 42) | 0 |
  | Bergen | 32 (14, 1, 17) | 47 (26, 1, 21) | 9 / 17 |
  | Stavanger | 11 (7, 1, 3) | 18 (13, 1, 5) | 6 / 7 |

- **Contracts won by window** (rows = contractors; same depots and setups, 2026-11-08):

  | City | 21 days | 60 days | 90 days |
  |---|---|---|---|
  | Oslo | 7 / 9 | 10 / 15 | 13 / 19 |
  | Bergen | 1 / 1 | 2 / 4 | 2 / 4 |
  | Stavanger | 1 / 1 | 3 / 4 | 6 / 7 |

  (scaffolding + lifts / site huts + toilets.) Outside Oslo, 21 days gives about one contract won per list.
- **Left as it is:** two different contracts with near-identical titles (Bærum kulturhus: steelwork and stage technology) stay two rows; TED's "qualification phase" notice next to its first notice (different title and value) isn't merged.

## Oslo list tightened after a hand read (E7e, 2026-11-08)

The user read all 89 Oslo rows (scaffolding + lifts, 30 km) and found about 20 useful: 51 rows were job ads and new companies from trades that don't use scaffolding or lifts (tiles, plumbing, heat pumps), plus office jobs.

- **NAV's occupation field (checked on real entries):** every ad entry has `categoryList` with an ESCO, a JANZZ and a **STYRK08** code (e.g. 2261 dentist, 7115 carpenter), and `occupationCategories` (e.g. "Helse og sosial / Tannhelse"). Only the STYRK08 code is stored. Site jobs = 7xxx (crafts), 83xx (machine operators, drivers), 93xx (construction labourers), 1323/3123 (construction managers, foremen). Refetching three weeks of ads (7,646, about 35 minutes) gave 183 of 199 contractor ads a code.
- **SN2025 trade codes (Brønnøysund, 2026-11-08):** 41.000 Oppføring av bygninger (25,431 companies), 43.410 Takarbeid (1,626), 43.420 Annen spesialisert byggevirksomhet ved oppføring av bygninger (277), 43.340 Maler- og glassarbeid (5,065), 43.910 **Murerarbeid** (1,216; in SN2007 43.91 was roofing), 43.990 Annen spesialisert bygge- og anleggsvirksomhet (3,648).
- **Oslo after the changes** (same depot and setup, data from 8 November): **46 rows: 27 open tenders, 4 contracts won, 15 other signals** (job ads, new companies, new leaders). Hidden: 24 events from trades that don't fit, 10 office/sales jobs, 23 tenders and contracts for work that doesn't use scaffolding or lifts (PU relining of water pipes is now one of them: civil works by its pipe code), 3 big contractors. The ventilation framework agreement is one row: "NOK 800 M (hele avtalen, 7 leverandører)" with the winners' names. 6 national-buyer tenders show "sted ikke kjent" instead of a distance to the head office.
