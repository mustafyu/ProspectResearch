# Relevance run: step5-3-equipment-hire (2026-11-09)

- **Command:** `dotnet run --project src/ProspectResearch.Console -- evaluate-relevance --name step5-3-equipment-hire --compare docs/test-runs/2026-11-09-baseline.json`
- **Test set:** `tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-set.json` (263 notices; labels per `docs/RELEVANCE_GUIDE.md`, checked by the owner)
- **Compared with:** `baseline` (2026-11-09)
- **Counting:** shown rows labelled good or usikker are right; precision = right / shown; recall = good shown / good. Rows hidden by distance or the big-contractor setting when the set was made don't count.

| Type | Shown | Wrongly shown | Precision | Good | Missed | Recall | Usikker hidden |
|---|---|---|---|---|---|---|---|
| Lifts | 134 | 29 | 72 % → **78 %** | 74 | 4 | 95 % | 15 |
| SiteHuts | 204 | 43 | 70 % → **79 %** | 121 | 0 | 100 % | 0 |
| Scaffolding | 126 | 41 | 64 % → **67 %** | 57 | 8 | 86 % | 5 |
| Dehumidifiers | 120 | 48 | 56 % → **60 %** | 49 | 3 | 94 % | 2 |
| Toilets | 204 | 43 | 70 % → **79 %** | 118 | 0 | 100 % | 0 |
| LightingTowers | 140 | 36 | 68 % → **74 %** | 97 | 6 | 46 % → **94 %** | 3 |

**Gate: NOT PASSED**

- Lifts: precision 78 % is under 80 %
- SiteHuts: precision 79 % is under 80 %
- Scaffolding: precision 67 % is under 80 %
- Scaffolding: recall 86 % is under 90 %
- Dehumidifiers: precision 60 % is under 80 %
- Toilets: precision 79 % is under 80 %
- LightingTowers: precision 74 % is under 80 %

## Rows that changed (165: 145 better, 20 worse)

| Type | Notice | Label | Now | Before | Now (why) |
|---|---|---|---|---|---|
| LightingTowers | 1001475 Bærum kulturhus - Oppgradering av scenemaskineri - Stålentreprisen (Doffin:2026-117143) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Title: kulturhus) | shown — Building (Title: kulturhus) |
| LightingTowers | 1001475 Bærum kulturhus - Oppgradering av scenemaskineri, Sceneteknikk (Doffin:2026-117144) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Title: kulturhus) | shown — Building (Title: kulturhus) |
| LightingTowers | 114-BYM-2025 - Anskaffelse av entreprenør til utbedring av skatebowl i Oslo Skatehall (Doffin:2026-117319) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45212225) | shown — Building (Cpv: 45212225) |
| LightingTowers | 114-BYM-2025 - Anskaffelse av entreprenør til utbedring av skatebowl i Oslo Skatehall (Doffin:2026-116750) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Title: Skatehall) | shown — Building (Title: Skatehall) |
| LightingTowers | 20264855 Parallell rammeavtale - Bygningsmessige arbeider i Hamar, Lillehammer og Gjøvik (Doffin:2026-115910) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45262500) | shown — Building (Cpv: 45262500) |
| LightingTowers | 26257 Oppgradering tilfluktsrom, totalentreprise (Doffin:2026-116509) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | 26272 Ombygging Seiersten skole, totalentreprise (Doffin:2026-117139) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | ANSK-26-0089 Sceneteknikk til nytt Griegakademi i Bergen (Doffin:2026-116356) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45212322) | shown — Building (Cpv: 45212322) |
| LightingTowers | E0015EBE - Klostergarasjen - rehabilitering søyler (Doffin:2026-117295) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Faseinndelt totalentreprise for våtromsrehabilitering i Stovner senter 14-16 (Doffin:2026-116562) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45211300) | shown — Building (Cpv: 45211300) |
| LightingTowers | Framework agreement for construction work for old Oppland County. (TED:699050-2026) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Ai: construction work) | shown — Building (Ai: construction work) |
| LightingTowers | Framework agreement for construction works for hamar, stange and ringsaker areas. (TED:697271-2026) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Ai: construction works) | shown — Building (Ai: construction works) |
| LightingTowers | Konkurranse - C06742 - Ørland - 200130 Restore NAEW FOL Shelters for Frequency Converters and Dehumidifiers (Doffin:2026-117071) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Lambertseter skole - utførelsesentreprise - lettriving og miljøsanering (Doffin:2026-116151) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Legging av kjøredekke og vedlikehold/reparasjon av gulv, mur og betongarbeider i parkeringshus (Doffin:2026-115981) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Oppgradering av kantinekjøkken Nordkjosbotn videregående skole (ny utlysning) (Doffin:2026-116556) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45212500) | shown — Building (Cpv: 45212500) |
| LightingTowers | RA Branntetting til Helse Nord-Trøndelag (Doffin:2026-116882) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Cpv: 45261400) | shown — Building (Cpv: 45261400) |
| LightingTowers | Skogmo Vgs - Riving og ombygging av arealer (Doffin:2026-116554) | Bad | shown ⚠ | hidden: WorkKindNotRented — Demolition (Title: Riving) | shown — Demolition (Title: Riving) |
| LightingTowers | Varmepumpe Vestmyra skole – Fauske kommune (Doffin:2026-117075) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Title: skole) | shown — Building (Title: skole) |
| LightingTowers | Ventilasjonsentreprenør til Munkerud miljøbarnehage (Doffin:2026-115781) | Bad | shown ⚠ | hidden: WorkKindNotRented — Building (Title: miljøbarnehage) | shown — Building (Title: miljøbarnehage) |
| Lifts | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116384) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Lifts | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116169) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Lifts | E2 - Automasjon (Doffin:2026-116200) | Bad | hidden | shown — ElectricalLighting (Cpv: 31200000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 48900000) |
| Lifts | Expansion of the operations centre (TED:769813-2026) | Bad | hidden | shown — ElectricalLighting (Cpv: 31700000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 30200000) |
| Lifts | Inspections, service, maintenance and repairs of fire alarms and emergency lighting systems. (TED:695811-2026) | Bad | hidden | shown — ElectricalLighting (Title: lighting) | hidden: WorkKindNotRented — Services (Title: Inspections) |
| Lifts | Konkurranse - leie av modullbygg, Bardufoss - 101445  - ny utlysning (Doffin:2026-116198) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — EquipmentHire (Title: leie av modullbygg) |
| Lifts | Leie av brakkemoduler - Tordenskjolds gate skole (Doffin:2026-116986) | Bad | hidden | shown — Unclear (None) | hidden: WorkKindNotRented — EquipmentHire (Title: Leie av brakkemoduler) |
| Lifts | Mobile vanntåkeanlegg til bruk i kommunale boliger (Doffin:2026-116650) | Bad | hidden | shown — Renovation (Cpv: 45343200) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 24000000) |
| Lifts | Rammeavtale for bistand ved høyspentoppdrag (Doffin:2026-117307) | Bad | hidden | shown — ElectricalLighting (Cpv: 45315000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71300000) |
| Lifts | Rammeavtale håndverkertjenester: Kjøleservice (Doffin:2026-116257) | Bad | hidden | shown — Renovation (Cpv: 45330000) | hidden: WorkKindNotRented — Services (Title: Kjøleservice) |
| Lifts | STILLAS (Doffin:2026-116794) | Bad | hidden | shown — Building (Cpv: 45262120) | hidden: WorkKindNotRented — EquipmentHire (Description: leie av stillas) |
| Lifts | Transverse road markings Innlandet 2027-2030 (TED:730822-2026) | Bad | hidden | shown — Renovation (Ai: Transverse road markings) | hidden: WorkKindNotRented — Services (Title: road markings) |
| SiteHuts | Anskaffelse av setningsmålinger og terrengscanninger Lensmannsdalen, Skien kommune (Doffin:2026-116427) | Bad | hidden | shown — CivilWorks (Cpv: 45120000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71351000) |
| SiteHuts | Bredbånd og mobilutbygging i Trøndelag - Nkom 2026 (Doffin:2026-116960) | Bad | hidden | shown — Telecom (Title: Bredbånd) | hidden: WorkKindNotRented — SubsidyCompetition (Title: offentlig støtte) |
| SiteHuts | Bredbåndsprosjekt med offentlig tilskudd - Finnmark tildeling 2026 (Doffin:2026-117141) | Bad | hidden | shown — Telecom (Title: Bredbåndsprosjekt) | hidden: WorkKindNotRented — SubsidyCompetition (Title: tilskudd) |
| SiteHuts | Bredbåndsutbygging i Vestfold – tilskuddsordning 2026 (Doffin:2026-117201) | Bad | hidden | shown — Telecom (Title: Bredbåndsutbygging) | hidden: WorkKindNotRented — SubsidyCompetition (Title: tilskuddsordning) |
| SiteHuts | E2 - Automasjon (Doffin:2026-116200) | Bad | hidden | shown — ElectricalLighting (Cpv: 31200000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 48900000) |
| SiteHuts | Expansion of the operations centre (TED:769813-2026) | Bad | hidden | shown — ElectricalLighting (Cpv: 31700000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 30200000) |
| SiteHuts | IFK-26-01-GA Utbygging av bredbåndsinfrastruktur i Gausdal kommune (Doffin:2026-117197) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| SiteHuts | IFK-26-01-KO Utbygging av bredbåndsinfrastruktur i Kongsvinger kommune (Doffin:2026-117195) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| SiteHuts | IFK-26-01-LI Utbygging av bredbåndsinfrastruktur i Lillehammer kommune (Doffin:2026-117196) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| SiteHuts | IFK-26-01-NF Utbygging av bredbåndsinfrastruktur i Nord-Fron kommune (Doffin:2026-117192) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| SiteHuts | IFK-26-01-RING Utbygging av bredbåndsinfrastruktur i Ringebu kommune (Doffin:2026-117193) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| SiteHuts | IFK-26-01-ST Utbygging av bredbåndsinfrastruktur i Stor-Elvdal kommune (Doffin:2026-117199) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| SiteHuts | IFK-26-01-VT Utbygging av bredbåndsinfrastruktur i Vestre Toten kommune (Doffin:2026-117194) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| SiteHuts | IFK-26-01-ØY Utbygging av bredbåndsinfrastruktur i Øyer kommune (Doffin:2026-117198) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| SiteHuts | Inspections, service, maintenance and repairs of fire alarms and emergency lighting systems. (TED:695811-2026) | Bad | hidden | shown — ElectricalLighting (Title: lighting) | hidden: WorkKindNotRented — Services (Title: Inspections) |
| SiteHuts | Langsgående vegoppmerking Innlandet 2027-2029 (Doffin:2026-116623) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: vegoppmerking) |
| SiteHuts | Longitudinal road markings Innlandet 2027-2029 (TED:777238-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: road markings) |
| SiteHuts | Mobile vanntåkeanlegg til bruk i kommunale boliger (Doffin:2026-116650) | Bad | hidden | shown — Renovation (Cpv: 45343200) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 24000000) |
| SiteHuts | Operation and improvement of national road 13 Skare-Voss 2027-2032 (TED:720000-2026) | Usikker | shown | hidden: WorkKindNotRented — Services (Ai: Operation and improvement of national road 13) | shown (usikker) — RoadOperation (Title: Operation and improvement of national road) |
| SiteHuts | R01924 - Perimeter and area protection, district Vestland. (TED:761602-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45340000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71356100) |
| SiteHuts | Rammeavtale for bistand ved høyspentoppdrag (Doffin:2026-117307) | Bad | hidden | shown — ElectricalLighting (Cpv: 45315000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71300000) |
| SiteHuts | Rammeavtale håndverkertjenester: Kjøleservice (Doffin:2026-116257) | Bad | hidden | shown — Renovation (Cpv: 45330000) | hidden: WorkKindNotRented — Services (Title: Kjøleservice) |
| SiteHuts | Rammeavtale varsling og kommunikasjon på skoler og barnehagebygg i Stavanger kommune (Doffin:2026-117258) | Bad | hidden | shown — Telecom (Cpv: 32500000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 32500000) |
| SiteHuts | Skjermløsning for driftssentralen ved Akershus universitetssykehus HF (Doffin:2026-115864) | Bad | hidden | shown — Telecom (Cpv: 32410000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 32410000) |
| SiteHuts | STILLAS (Doffin:2026-116794) | Bad | hidden | shown — Building (Cpv: 45262120) | hidden: WorkKindNotRented — EquipmentHire (Description: leie av stillas) |
| SiteHuts | Transverse road markings Innlandet 2027-2029 (TED:778992-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: road markings) |
| SiteHuts | Transverse road markings Innlandet 2027-2030 (TED:730822-2026) | Bad | hidden | shown — Renovation (Ai: Transverse road markings) | hidden: WorkKindNotRented — Services (Title: road markings) |
| SiteHuts | Tverrgående vegoppmerking Innlandet 2027-2029 (Doffin:2026-116622) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: vegoppmerking) |
| Scaffolding | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116384) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Scaffolding | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116169) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Scaffolding | Konkurranse - leie av modullbygg, Bardufoss - 101445  - ny utlysning (Doffin:2026-116198) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — EquipmentHire (Title: leie av modullbygg) |
| Scaffolding | Leie av brakkemoduler - Tordenskjolds gate skole (Doffin:2026-116986) | Bad | hidden | shown — Unclear (None) | hidden: WorkKindNotRented — EquipmentHire (Title: Leie av brakkemoduler) |
| Scaffolding | Mobile vanntåkeanlegg til bruk i kommunale boliger (Doffin:2026-116650) | Bad | hidden | shown — Renovation (Cpv: 45343200) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 24000000) |
| Scaffolding | Rammeavtale håndverkertjenester: Kjøleservice (Doffin:2026-116257) | Bad | hidden | shown — Renovation (Cpv: 45330000) | hidden: WorkKindNotRented — Services (Title: Kjøleservice) |
| Scaffolding | Transverse road markings Innlandet 2027-2030 (TED:730822-2026) | Bad | hidden | shown — Renovation (Ai: Transverse road markings) | hidden: WorkKindNotRented — Services (Title: road markings) |
| Dehumidifiers | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116384) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Dehumidifiers | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116169) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Dehumidifiers | Konkurranse - leie av modullbygg, Bardufoss - 101445  - ny utlysning (Doffin:2026-116198) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — EquipmentHire (Title: leie av modullbygg) |
| Dehumidifiers | Leie av brakkemoduler - Tordenskjolds gate skole (Doffin:2026-116986) | Bad | hidden | shown — Unclear (None) | hidden: WorkKindNotRented — EquipmentHire (Title: Leie av brakkemoduler) |
| Dehumidifiers | Mobile vanntåkeanlegg til bruk i kommunale boliger (Doffin:2026-116650) | Bad | hidden | shown — Renovation (Cpv: 45343200) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 24000000) |
| Dehumidifiers | Rammeavtale håndverkertjenester: Kjøleservice (Doffin:2026-116257) | Bad | hidden | shown — Renovation (Cpv: 45330000) | hidden: WorkKindNotRented — Services (Title: Kjøleservice) |
| Dehumidifiers | STILLAS (Doffin:2026-116794) | Bad | hidden | shown — Building (Cpv: 45262120) | hidden: WorkKindNotRented — EquipmentHire (Description: leie av stillas) |
| Dehumidifiers | Transverse road markings Innlandet 2027-2030 (TED:730822-2026) | Bad | hidden | shown — Renovation (Ai: Transverse road markings) | hidden: WorkKindNotRented — Services (Title: road markings) |
| Toilets | Anskaffelse av setningsmålinger og terrengscanninger Lensmannsdalen, Skien kommune (Doffin:2026-116427) | Bad | hidden | shown — CivilWorks (Cpv: 45120000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71351000) |
| Toilets | Bredbånd og mobilutbygging i Trøndelag - Nkom 2026 (Doffin:2026-116960) | Bad | hidden | shown — Telecom (Title: Bredbånd) | hidden: WorkKindNotRented — SubsidyCompetition (Title: offentlig støtte) |
| Toilets | Bredbåndsprosjekt med offentlig tilskudd - Finnmark tildeling 2026 (Doffin:2026-117141) | Bad | hidden | shown — Telecom (Title: Bredbåndsprosjekt) | hidden: WorkKindNotRented — SubsidyCompetition (Title: tilskudd) |
| Toilets | Bredbåndsutbygging i Vestfold – tilskuddsordning 2026 (Doffin:2026-117201) | Bad | hidden | shown — Telecom (Title: Bredbåndsutbygging) | hidden: WorkKindNotRented — SubsidyCompetition (Title: tilskuddsordning) |
| Toilets | E2 - Automasjon (Doffin:2026-116200) | Bad | hidden | shown — ElectricalLighting (Cpv: 31200000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 48900000) |
| Toilets | Expansion of the operations centre (TED:769813-2026) | Bad | hidden | shown — ElectricalLighting (Cpv: 31700000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 30200000) |
| Toilets | IFK-26-01-GA Utbygging av bredbåndsinfrastruktur i Gausdal kommune (Doffin:2026-117197) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| Toilets | IFK-26-01-KO Utbygging av bredbåndsinfrastruktur i Kongsvinger kommune (Doffin:2026-117195) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| Toilets | IFK-26-01-LI Utbygging av bredbåndsinfrastruktur i Lillehammer kommune (Doffin:2026-117196) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| Toilets | IFK-26-01-NF Utbygging av bredbåndsinfrastruktur i Nord-Fron kommune (Doffin:2026-117192) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| Toilets | IFK-26-01-RING Utbygging av bredbåndsinfrastruktur i Ringebu kommune (Doffin:2026-117193) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| Toilets | IFK-26-01-ST Utbygging av bredbåndsinfrastruktur i Stor-Elvdal kommune (Doffin:2026-117199) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| Toilets | IFK-26-01-VT Utbygging av bredbåndsinfrastruktur i Vestre Toten kommune (Doffin:2026-117194) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| Toilets | IFK-26-01-ØY Utbygging av bredbåndsinfrastruktur i Øyer kommune (Doffin:2026-117198) | Bad | hidden | shown — Telecom (Title: bredbåndsinfrastruktur) | hidden: WorkKindNotRented — SubsidyCompetition (Title: støtte til utbyggere) |
| Toilets | Inspections, service, maintenance and repairs of fire alarms and emergency lighting systems. (TED:695811-2026) | Bad | hidden | shown — ElectricalLighting (Title: lighting) | hidden: WorkKindNotRented — Services (Title: Inspections) |
| Toilets | Langsgående vegoppmerking Innlandet 2027-2029 (Doffin:2026-116623) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: vegoppmerking) |
| Toilets | Longitudinal road markings Innlandet 2027-2029 (TED:777238-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: road markings) |
| Toilets | Mobile vanntåkeanlegg til bruk i kommunale boliger (Doffin:2026-116650) | Bad | hidden | shown — Renovation (Cpv: 45343200) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 24000000) |
| Toilets | Operation and improvement of national road 13 Skare-Voss 2027-2032 (TED:720000-2026) | Usikker | shown | hidden: WorkKindNotRented — Services (Ai: Operation and improvement of national road 13) | shown (usikker) — RoadOperation (Title: Operation and improvement of national road) |
| Toilets | R01924 - Perimeter and area protection, district Vestland. (TED:761602-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45340000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71356100) |
| Toilets | Rammeavtale for bistand ved høyspentoppdrag (Doffin:2026-117307) | Bad | hidden | shown — ElectricalLighting (Cpv: 45315000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71300000) |
| Toilets | Rammeavtale håndverkertjenester: Kjøleservice (Doffin:2026-116257) | Bad | hidden | shown — Renovation (Cpv: 45330000) | hidden: WorkKindNotRented — Services (Title: Kjøleservice) |
| Toilets | Rammeavtale varsling og kommunikasjon på skoler og barnehagebygg i Stavanger kommune (Doffin:2026-117258) | Bad | hidden | shown — Telecom (Cpv: 32500000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 32500000) |
| Toilets | Skjermløsning for driftssentralen ved Akershus universitetssykehus HF (Doffin:2026-115864) | Bad | hidden | shown — Telecom (Cpv: 32410000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 32410000) |
| Toilets | STILLAS (Doffin:2026-116794) | Bad | hidden | shown — Building (Cpv: 45262120) | hidden: WorkKindNotRented — EquipmentHire (Description: leie av stillas) |
| Toilets | Transverse road markings Innlandet 2027-2029 (TED:778992-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: road markings) |
| Toilets | Transverse road markings Innlandet 2027-2030 (TED:730822-2026) | Bad | hidden | shown — Renovation (Ai: Transverse road markings) | hidden: WorkKindNotRented — Services (Title: road markings) |
| Toilets | Tverrgående vegoppmerking Innlandet 2027-2029 (Doffin:2026-116622) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: vegoppmerking) |
| LightingTowers | 26/16920 - Tanum kirke - Istandsetting murverk østside (Doffin:2026-116530) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45262500) | shown — Building (Cpv: 45262500) |
| LightingTowers | 26208 Sundgotmarka barnehage, totalentreprise (Doffin:2026-117104) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | 26246 Barneavlastingsbustad, totalentreprise (Doffin:2026-116436) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | 26249 Fløgstad skule – nytt aktivitetsanlegg, totalentreprise (Doffin:2026-116125) | Usikker | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | 3-UDE-2026 Oppføring av samisk tun (Doffin:2026-117183) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | 540501 Rehabilitering av Persaunet leir - Trondheim (Doffin:2026-116030) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | 540501 Rehabilitering av Persaunet leir - Trondheim (Doffin:2026-115953) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | 69-BYM-2026 Anskaffelse av entreprenør - Bestumkilen kyststi (Doffin:2026-117082) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45213316) | shown — Building (Cpv: 45213316) |
| LightingTowers | Anskaffelse - Håndverkertjenester - Betongarbeid, 2026 (Doffin:2026-116165) | Usikker | shown | hidden: WorkKindNotRented — Building (Cpv: 45262370) | shown — Building (Cpv: 45262370) |
| LightingTowers | Anskaffelse av ombygging av eksisterende Friidrettsanlegg, Aremark kommune (Doffin:2026-116938) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Anskaffelse av setningsmålinger og terrengscanninger Lensmannsdalen, Skien kommune (Doffin:2026-116427) | Bad | hidden | shown — CivilWorks (Cpv: 45120000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71351000) |
| LightingTowers | BA-26-024-GK Prosjekt reservevann Gjøvik-Biri ENT1A1 Vannbehandlingsanlegg grunn og byggemessige arbeider (Doffin:2026-116693) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Bygg- og grunnentreprise Tjeldbergodden transformatorstasjon (Doffin:2026-117181) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Bygge- og anleggsarbeider til Oslo universitetssykehus HF (Doffin:2026-117102) | Usikker | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | C06912 - Lagerhall Biskaia 101414 (Doffin:2026-115686) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Construction work Hospital Innlandet HF (TED:770747-2026) | Usikker | shown | hidden: WorkKindNotRented — Building (Cpv: 45215140) | shown — Building (Cpv: 45215140) |
| LightingTowers | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116384) | Usikker | shown | hidden: WorkKindNotRented — Building (Cpv: 45223000) | shown (usikker) — RoadOperation (Title: Drift og utbedring av riksvei) |
| LightingTowers | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116169) | Usikker | shown | hidden: WorkKindNotRented — Building (Cpv: 45223000) | shown (usikker) — RoadOperation (Title: Drift og utbedring av riksvei) |
| LightingTowers | E0019EBE - Skur Dokkeskjærskaien - rivingsarbeider og ny trafostasjon (Doffin:2026-116760) | Good | shown | hidden: WorkKindNotRented — Demolition (Title: rivingsarbeider) | shown — Demolition (Title: rivingsarbeider) |
| LightingTowers | EL-26-08 Totalentreprise for nytt tilbygg ved Vestad skole (Doffin:2026-115642) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45262800) | shown — Building (Cpv: 45262800) |
| LightingTowers | Fløysbonn secondary school (TED:741413-2026) | Good | shown | hidden: WorkKindNotRented — Building (Ai: Fløysbonn secondary school) | shown — Building (Ai: Fløysbonn secondary school) |
| LightingTowers | Fløysbonn ungdomsskole (Doffin:2026-117091) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | H0730 EFU-10976 Nedre Totland bofellesskap, totalentreprise (Doffin:2026-116703) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Hajem bru - Nesbyen kommune (Doffin:2026-117175) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Kjøp av totalentreprise for etablering av tilbygg til grendehus i Bydel Bjerke (Doffin:2026-116941) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Kystverket RFS - Riving, områdesikring og fundamentering - totalentreprise (Doffin:2026-116840) | Good | shown | hidden: WorkKindNotRented — Demolition (Title: Riving) | shown — Demolition (Title: Riving) |
| LightingTowers | Kystverket RFS - Totalentreprise for prosjektering, levering og montering av sandwichhall til Kabelvåg. (Doffin:2026-116908) | Good | shown | hidden: WorkKindNotRented — Building (Ai: totalentreprise for prosjektering, levering og montering av sandwichhall) | shown — Building (Ai: totalentreprise for prosjektering, levering og montering av sandwichhall) |
| LightingTowers | Langsgående vegoppmerking Innlandet 2027-2029 (Doffin:2026-116623) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: vegoppmerking) |
| LightingTowers | Leie av brakkemoduler - Tordenskjolds gate skole (Doffin:2026-116986) | Bad | hidden | shown — Unclear (None) | hidden: WorkKindNotRented — EquipmentHire (Title: Leie av brakkemoduler) |
| LightingTowers | Longitudinal road markings Innlandet 2027-2029 (TED:777238-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: road markings) |
| LightingTowers | New Orkdal Health Centre (TED:767562-2026) | Good | shown | hidden: WorkKindNotRented — Building (Ai: construct the New Orkdal health centre) | shown — Building (Ai: construct the New Orkdal health centre) |
| LightingTowers | Nye Orkdal helsetun (Doffin:2026-117162) | Good | shown | hidden: WorkKindNotRented — Building (Title: helsetun) | shown — Building (Title: helsetun) |
| LightingTowers | Nøkkelferdig oppføring av modulbygg i 1 eller 2 etasjer på Stokmarknes Skole (Doffin:2026-115904) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Operation and improvement of national road 13 Skare-Voss 2027-2032 (TED:720000-2026) | Usikker | shown | hidden: WorkKindNotRented — Services (Ai: Operation and improvement of national road 13) | shown (usikker) — RoadOperation (Title: Operation and improvement of national road) |
| LightingTowers | R01924 - Perimeter and area protection, district Vestland. (TED:761602-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45340000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71356100) |
| LightingTowers | Rammeavtale - R02069 - Maskinentreprenørtjenester for CAOC (Doffin:2026-117064) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Rehabilitering av Christian Michelsens gate 57-61 (Doffin:2026-116901) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Rehabilitering av tak ved Nissedal omsorgssenter - Totalentreprise (Doffin:2026-116522) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Revheim skole - uværsskur (Doffin:2026-116912) | Usikker | shown | hidden: WorkKindNotRented — Building (Title: skole) | shown — Building (Title: skole) |
| LightingTowers | Rivearbeider Verkseier Furulunds vei 44 - Totalentreprise (Doffin:2026-116955) | Good | shown | hidden: WorkKindNotRented — Demolition (Title: Rivearbeider) | shown — Demolition (Title: Rivearbeider) |
| LightingTowers | Riving av Sandeide prosjektkontor. Marinevegen 2 (Doffin:2026-117286) | Good | shown | hidden: WorkKindNotRented — Demolition (Title: Riving) | shown — Demolition (Title: Riving) |
| LightingTowers | Saltvern skole F - fløy - Oppgradering av klimaskall, tak yttervegger og vinduer. (Doffin:2026-116523) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Samnanger Arena - Totalentreprise (Doffin:2026-113993) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45212225) | shown — Building (Cpv: 45212225) |
| LightingTowers | Svømmeanlegg Sistranda (Doffin:2026-116184) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45212212) | shown — Building (Cpv: 45212212) |
| LightingTowers | Sør-Aurdal ungdomsskole - Totalentreprise bygg (Doffin:2026-115498) | Good | shown | hidden: WorkKindNotRented — Building (Title: ungdomsskole) | shown — Building (Title: ungdomsskole) |
| LightingTowers | Totalentreprise dobbelthall Vennesla (Doffin:2026-117217) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Totalentreprise dobbelthall Vennesla (Doffin:2026-115208) | Good | shown | hidden: WorkKindNotRented — Building (Title: dobbelthall) | shown — Building (Title: dobbelthall) |
| LightingTowers | Totalentreprise for Brannstasjon Sør (Doffin:2026-115237) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Totalentreprise for ny tilsyns- og personalbolig på Fossan 30 (Doffin:2026-117186) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45211300) | shown — Building (Cpv: 45211300) |
| LightingTowers | Totalentreprise for rehabilitering og ombygging av enebolig i Kringveien 27B (Doffin:2026-116524) | Usikker | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Totalentreprise for riving og nybygg - kvalifikasjonsfase (Doffin:2026-117212) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | Totalentreprise Prosjektering og oppføring av Hybel- og leilegheitsbygg (Doffin:2026-115912) | Good | shown | hidden: WorkKindNotRented — Building (Title: oppføring) | shown — Building (Title: oppføring) |
| LightingTowers | Totalentreprise Øvergården bofellesskap (Doffin:2026-115349) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45211300) | shown — Building (Cpv: 45211300) |
| LightingTowers | Transverse road markings Innlandet 2027-2029 (TED:778992-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: road markings) |
| LightingTowers | Turnkey contract double hall Vennesla (TED:674344-2026) | Good | shown | hidden: WorkKindNotRented — Building (Title: hall) | shown — Building (Title: hall) |
| LightingTowers | Turnkey contract for demolition and new construction (TED:744456-2026) | Good | shown | hidden: WorkKindNotRented — Building (Title: new construction) | shown — Building (Title: new construction) |
| LightingTowers | Turnkey contract for demolition and new construction - qualification phase (TED:773869-2026) | Good | shown | hidden: WorkKindNotRented — Demolition (Cpv: 45110000) | shown — Demolition (Cpv: 45110000) |
| LightingTowers | Tverrgående vegoppmerking Innlandet 2027-2029 (Doffin:2026-116622) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: vegoppmerking) |
| LightingTowers | U2940 EFU-10988 Storetveit school - procurement of a turnkey contractor (TED:752121-2026) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | U2940 EFU-10988 Storetveit skole - anskaffelse av totalentreprenør (Doffin:2026-117218) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
| LightingTowers | U2940 EFU-10988 Storetveit skole - anskaffelse av totalentreprenør (Doffin:2026-116807) | Good | shown | hidden: WorkKindNotRented — Building (Title: skole) | shown — Building (Title: skole) |
| LightingTowers | Utvendig rehabilitering Beinahaugsvegen 29 (Doffin:2026-116149) | Good | shown | hidden: WorkKindNotRented — Building (Cpv: 45210000) | shown — Building (Cpv: 45210000) |
