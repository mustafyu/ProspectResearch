# Data sources (checked 2026-11-03)

What the sources in [PRODUCT_DIRECTION.md](../PRODUCT_DIRECTION.md) really give, measured with read-only calls on real data for the MVP region **Møre og Romsdal** (last 12 months, construction = CPV 45000000). Use these numbers when designing the UI: "ikke kjent" is normal for several fields.

## Summary

| Source | Access | Møre og Romsdal, 12 months | Strong | Weak |
|---|---|---|---|---|
| **Doffin** | Free key (`DOFFIN_API_KEY`), 30 req/min | 171 open tenders, 28 awards | deadline 100 %, description 100 %, buyer org no. 100 %, small jobs (from NOK 0.8 M) | place = county only |
| **TED** | Open, no key | 62 open tenders, 19 awards | winner + org no. 100 %, bids 100 % | start date 16–27 %, town 11–18 % |
| **NAV job feed** | Public test token; own token for production | ~5 % of all ads | employer org no. 78 % | occupation groups don't identify contractors |
| **Brønnøysund** | Open | – | company data, sub-units, changes feeds | role "last changed" alone isn't reliable |
| **Kartverket** | Open | – | address, town and municipality → coordinates | straight line ≠ road distance |

**Both Doffin and TED are needed:** of 27 TED award winners, 19 are also in Doffin, 8 are only in TED. De-duplicate events (e.g. by winner org number + buyer + date).

## Doffin (Norwegian tenders and awards, incl. the small ones)

- **Endpoint:** `GET https://api.doffin.no/public/v2/search`. Product **"Public API"** on DFØ's developer portal (not "Notices API", which is for publishing).
- **Key:** environment variable `DOFFIN_API_KEY`, sent as the header `Ocp-Apim-Subscription-Key`. **Never in code, logs, output or git.**
- **Limit:** 30 requests per minute. On **429**, wait for the `Retry-After` header. Up to 100 hits per page (`numHitsPerPage`, `page`).
- **Filters that work:** `location` (NUTS, Møre og Romsdal = `NO0A3`), `cpvCode` (hierarchical: `45000000` = all construction), `type` (`COMPETITION`, `RESULT`), `issueDateFrom` (YYYY-MM-DD), `status` (`ACTIVE`). `fromDate` is ignored.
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

**Winner IDs** are Norwegian org numbers, but in several formats: `959870373`, `914 366 240`, `NO913536770MVA` (VAT format). Keep the 9 digits; anything else (8 digits, a name) = no org number.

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

## NAV job feed (pam-stilling-feed)

- **Endpoints:** `GET https://pam-stilling-feed.nav.no/api/v1/feed` (pages of 1,000, follow `next_url`), `GET /api/v1/feedentry/{uuid}` (one ad). Start from a date with the `If-Modified-Since` header (otherwise the feed starts in 2023).
- **Token:** `GET /api/publicToken` gives a public token **for experiments only** (rotates). For production, register as a consumer by emailing nav.team.arbeidsplassen@nav.no (accept the terms; give company name, contact email, phone, contact person).
- **Fields:** `ad_content.employer` (`name`, `orgnr`, `homepage`), `workLocations[]` (`address`, `city`, `postalCode`, `municipal`, `county`), `occupationCategories[]` (`level1`, `level2`), `published`, `expires`, `title`. Inactive ads have no content.
- **500 active ads from one week:** employer org number 78 %, county 78 %, postal code 72 %, street address 63 %; ~5 % in Møre og Romsdal.
- **Contractors must be recognised by org number** (matched to Brønnøysund industry 41/42/43): the occupation group "Håndverkere" mixes carpenters with marine mechanics. The same ad can appear more than once: de-duplicate by `uuid`.

## Brønnøysund (already used)

- Companies: `/enhetsregisteret/api/enheter/{orgnr}` (business address `forretningsadresse.kommunenummer`; the first two digits = county, Møre og Romsdal = 15), main industry `naeringskode1`.
- Sub-units (local branches): `/enhetsregisteret/api/underenheter?overordnetEnhet={orgnr}` (`beliggenhetsadresse.kommunenummer`).
- **Changes feeds:** `/enhetsregisteret/api/oppdateringer/enheter?dato=...` (new / changed / deleted companies, ~7,700 changes per day for all Norway) and `/enhetsregisteret/api/oppdateringer/roller?afterTime=...` (role changes). Store CEO names and compare to detect a real change.

## Kartverket (distance)

- Address → coordinates: `https://ws.geonorge.no/adresser/v1/sok?sok=...` (e.g. a depot).
- Town name → coordinates: `https://ws.geonorge.no/stedsnavn/v1/navn?sok=...&utkoordsys=4258` (e.g. "Sunndalsøra", type "Tettsted").
- Municipality → a point inside it: `https://ws.geonorge.no/kommuneinfo/v1/kommuner/{number}` (`punktIOmrade`).
- **Decision (2026-11-03):** show **straight-line distance, clearly labelled** ("ca. 115 km i luftlinje"). Road distance (fjords, ferries) later if the rental firms ask for it; it needs a routing service.
