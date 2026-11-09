# Relevance run: step5-1-hard-rules (2026-11-09)

- **Command:** `dotnet run --project src/ProspectResearch.Console -- evaluate-relevance --name step5-1-hard-rules --compare docs/test-runs/2026-11-09-baseline.json`
- **Test set:** `tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-set.json` (263 notices; labels per `docs/RELEVANCE_GUIDE.md`, checked by the owner)
- **Compared with:** `baseline` (2026-11-09)
- **Counting:** shown rows labelled good or usikker are right; precision = right / shown; recall = good shown / good. Rows hidden by distance or the big-contractor setting when the set was made don't count.

| Type | Shown | Wrongly shown | Precision | Good | Missed | Recall | Usikker hidden |
|---|---|---|---|---|---|---|---|
| Lifts | 137 | 32 | 72 % → **77 %** | 74 | 4 | 95 % | 15 |
| SiteHuts | 205 | 44 | 70 % → **79 %** | 121 | 0 | 100 % | 0 |
| Scaffolding | 128 | 43 | 64 % → **66 %** | 57 | 8 | 86 % | 5 |
| Dehumidifiers | 123 | 51 | 56 % → **59 %** | 49 | 3 | 94 % | 2 |
| Toilets | 205 | 44 | 70 % → **79 %** | 118 | 0 | 100 % | 0 |
| LightingTowers | 69 | 17 | 68 % → **75 %** | 97 | 52 | 46 % | 9 |

**Gate: NOT PASSED**

- Lifts: precision 77 % is under 80 %
- SiteHuts: precision 79 % is under 80 %
- Scaffolding: precision 66 % is under 80 %
- Scaffolding: recall 86 % is under 90 %
- Dehumidifiers: precision 59 % is under 80 %
- Toilets: precision 79 % is under 80 %
- LightingTowers: precision 75 % is under 80 %
- LightingTowers: recall 46 % is under 90 %

## Rows that changed (82: 82 better, 0 worse)

| Type | Notice | Label | Now | Before | Now (why) |
|---|---|---|---|---|---|
| Lifts | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116384) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Lifts | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116169) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Lifts | E2 - Automasjon (Doffin:2026-116200) | Bad | hidden | shown — ElectricalLighting (Cpv: 31200000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 48900000) |
| Lifts | Expansion of the operations centre (TED:769813-2026) | Bad | hidden | shown — ElectricalLighting (Cpv: 31700000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 30200000) |
| Lifts | Inspections, service, maintenance and repairs of fire alarms and emergency lighting systems. (TED:695811-2026) | Bad | hidden | shown — ElectricalLighting (Title: lighting) | hidden: WorkKindNotRented — Services (Title: Inspections) |
| Lifts | Mobile vanntåkeanlegg til bruk i kommunale boliger (Doffin:2026-116650) | Bad | hidden | shown — Renovation (Cpv: 45343200) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 24000000) |
| Lifts | Rammeavtale for bistand ved høyspentoppdrag (Doffin:2026-117307) | Bad | hidden | shown — ElectricalLighting (Cpv: 45315000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71300000) |
| Lifts | Rammeavtale håndverkertjenester: Kjøleservice (Doffin:2026-116257) | Bad | hidden | shown — Renovation (Cpv: 45330000) | hidden: WorkKindNotRented — Services (Title: Kjøleservice) |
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
| SiteHuts | Transverse road markings Innlandet 2027-2029 (TED:778992-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: road markings) |
| SiteHuts | Transverse road markings Innlandet 2027-2030 (TED:730822-2026) | Bad | hidden | shown — Renovation (Ai: Transverse road markings) | hidden: WorkKindNotRented — Services (Title: road markings) |
| SiteHuts | Tverrgående vegoppmerking Innlandet 2027-2029 (Doffin:2026-116622) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: vegoppmerking) |
| Scaffolding | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116384) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Scaffolding | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116169) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Scaffolding | Mobile vanntåkeanlegg til bruk i kommunale boliger (Doffin:2026-116650) | Bad | hidden | shown — Renovation (Cpv: 45343200) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 24000000) |
| Scaffolding | Rammeavtale håndverkertjenester: Kjøleservice (Doffin:2026-116257) | Bad | hidden | shown — Renovation (Cpv: 45330000) | hidden: WorkKindNotRented — Services (Title: Kjøleservice) |
| Scaffolding | Transverse road markings Innlandet 2027-2030 (TED:730822-2026) | Bad | hidden | shown — Renovation (Ai: Transverse road markings) | hidden: WorkKindNotRented — Services (Title: road markings) |
| Dehumidifiers | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116384) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Dehumidifiers | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116169) | Bad | hidden | shown — Building (Cpv: 45223000) | hidden: WorkKindNotRented — RoadOperation (Title: Drift og utbedring av riksvei) |
| Dehumidifiers | Mobile vanntåkeanlegg til bruk i kommunale boliger (Doffin:2026-116650) | Bad | hidden | shown — Renovation (Cpv: 45343200) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 24000000) |
| Dehumidifiers | Rammeavtale håndverkertjenester: Kjøleservice (Doffin:2026-116257) | Bad | hidden | shown — Renovation (Cpv: 45330000) | hidden: WorkKindNotRented — Services (Title: Kjøleservice) |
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
| Toilets | Transverse road markings Innlandet 2027-2029 (TED:778992-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: road markings) |
| Toilets | Transverse road markings Innlandet 2027-2030 (TED:730822-2026) | Bad | hidden | shown — Renovation (Ai: Transverse road markings) | hidden: WorkKindNotRented — Services (Title: road markings) |
| Toilets | Tverrgående vegoppmerking Innlandet 2027-2029 (Doffin:2026-116622) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: vegoppmerking) |
| LightingTowers | Anskaffelse av setningsmålinger og terrengscanninger Lensmannsdalen, Skien kommune (Doffin:2026-116427) | Bad | hidden | shown — CivilWorks (Cpv: 45120000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71351000) |
| LightingTowers | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116384) | Usikker | shown | hidden: WorkKindNotRented — Building (Cpv: 45223000) | shown (usikker) — RoadOperation (Title: Drift og utbedring av riksvei) |
| LightingTowers | Drift og utbedring av riksvei 13 Skare-Voss 2027-2032 (Doffin:2026-116169) | Usikker | shown | hidden: WorkKindNotRented — Building (Cpv: 45223000) | shown (usikker) — RoadOperation (Title: Drift og utbedring av riksvei) |
| LightingTowers | Langsgående vegoppmerking Innlandet 2027-2029 (Doffin:2026-116623) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: vegoppmerking) |
| LightingTowers | Longitudinal road markings Innlandet 2027-2029 (TED:777238-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: road markings) |
| LightingTowers | Operation and improvement of national road 13 Skare-Voss 2027-2032 (TED:720000-2026) | Usikker | shown | hidden: WorkKindNotRented — Services (Ai: Operation and improvement of national road 13) | shown (usikker) — RoadOperation (Title: Operation and improvement of national road) |
| LightingTowers | R01924 - Perimeter and area protection, district Vestland. (TED:761602-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45340000) | hidden: WorkKindNotRented — SupplyOrConsultancy (Cpv: 71356100) |
| LightingTowers | Transverse road markings Innlandet 2027-2029 (TED:778992-2026) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: road markings) |
| LightingTowers | Tverrgående vegoppmerking Innlandet 2027-2029 (Doffin:2026-116622) | Bad | hidden | shown — CivilWorks (Cpv: 45233221) | hidden: WorkKindNotRented — Services (Title: vegoppmerking) |
