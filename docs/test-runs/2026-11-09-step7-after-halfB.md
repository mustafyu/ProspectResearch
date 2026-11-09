# Relevance run: step7-after-halfB (2026-11-09)

- **Command:** `dotnet run --project src/ProspectResearch.Console -- evaluate-relevance --name step7-after-halfB --half B --verdicts tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-verdicts-sonnet-v4.json --compare docs/test-runs/2026-11-09-step7-before-halfB.json`
- **Test set:** `tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-set.json` (102 notices; labels per `docs/RELEVANCE_GUIDE.md`, checked by the owner)
- **Compared with:** `step7-before-halfB` (2026-11-09)
- **Half:** B only (the held-out half; RelevanceSet.HalfOf)
- **AI verdicts:** `tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-verdicts-sonnet-v4.json`
- **Counting:** shown rows labelled good or usikker are right; precision = right / shown; recall = good shown / good. Rows hidden by distance or the big-contractor setting when the set was made don't count.

| Type | Shown | Wrongly shown | Precision | Good | Missed | Recall | Usikker hidden |
|---|---|---|---|---|---|---|---|
| Lifts | 57 | 8 | 88 % → **86 %** | 28 | 0 | 100 % | 3 |
| SiteHuts | 70 | 2 | 97 % → **97 %** | 58 | 0 | 100 % | 4 |
| Scaffolding | 45 | 5 | 91 % → **89 %** | 27 | 0 | 100 % | 2 |
| Dehumidifiers | 32 | 1 | 87 % → **97 %** | 20 | 0 | 100 % | 4 |
| Toilets | 71 | 2 | 97 % → **97 %** | 57 | 0 | 100 % | 3 |
| LightingTowers | 58 | 4 | 93 % → **93 %** | 48 | 0 | 100 % | 0 |

**Gate: NOT PASSED**

- Lifts: precision fell from 88 % to 86 %
- SiteHuts: precision fell from 97 % to 97 %
- Scaffolding: precision fell from 91 % to 89 %
- Toilets: precision fell from 97 % to 97 %

## Rows that changed (20: 7 better, 13 worse)

| Type | Notice | Label | Now | Before | Now (why) |
|---|---|---|---|---|---|
| Lifts | E02 Kløftatunnelen (Doffin:2026-116783) | Bad | shown ⚠ | hidden: WorkKindNotRented — AI no: «4 200 meter med T9,5 tunnel» | shown (usikker) — AI unsure: «4 200 meter med T9,5 tunnel» |
| Lifts | Parallelle rammeavtaler for modernisering, installering, service og vedlikehold av ventilasjons- og komfortkjøleanlegg (Doffin:2026-116458) | Usikker | hidden ⚠ | shown (usikker) — AI unsure: «modernisering, installering, service og vedlikehold av ventilasjons- og komfortkjøleanlegg» | hidden: WorkKindNotRented — AI no: «modernisering, installering, service og vedlikehold av ventilasjons- og komfortkjøleanlegg» |
| SiteHuts | E0018EBE -  Beboerparkering, ladeanlegg for elbil (Doffin:2026-116426) | Usikker | hidden ⚠ | shown (usikker) — AI unsure: «utvide og oppgradere ladeanleggene for elbil» | hidden: WorkKindNotRented — AI no: «utvide og oppgradere ladeanleggene for elbil» |
| SiteHuts | Enkeltanskaffelse - 540399 - C06642 - Slukkeanlegg H5 Bardufoss - P1129 (Doffin:2026-117313) | Usikker | hidden ⚠ | shown (usikker) — AI unsure: «prosjektering og etablering av nytt slukkeanlegg med lettskum» | hidden: WorkKindNotRented — AI no: «prosjektering og etablering av nytt slukkeanlegg med lettskum i H5» |
| SiteHuts | Enkeltanskaffelse - 540399 - C06642 - Slukkeanlegg H5 Bardufoss - P1129 (Doffin:2026-116832) | Usikker | hidden ⚠ | shown (usikker) — AI unsure: «prosjektering og etablering av nytt slukkeanlegg med lettskum» | hidden: WorkKindNotRented — AI no: «prosjektering og etablering av nytt slukkeanlegg med lettskum i H5» |
| Scaffolding | E02 Kløftatunnelen (Doffin:2026-116783) | Bad | shown ⚠ | hidden: WorkKindNotRented — AI no: «4 200 meter med T9,5 tunnel» | shown (usikker) — AI unsure: «4 200 meter med T9,5 tunnel» |
| Dehumidifiers | E0015EBE - Klostergarasjen - rehabilitering søyler (Doffin:2026-117295) | Usikker | hidden ⚠ | shown (usikker) — AI unsure: «Klostergarasjen - rehabilitering søyler» | hidden: WorkKindNotRented — AI no: «Klostergarasjen - rehabilitering søyler» |
| Dehumidifiers | E0015EBE - Klostergarasjen - rehabilitering søyler (Doffin:2026-116774) | Usikker | hidden ⚠ | shown (usikker) — AI unsure: «E0015EBE - Klostergarasjen - rehabilitering søyler» | hidden: WorkKindNotRented — AI no: «Klostergarasjen - rehabilitering søyler» |
| Dehumidifiers | Saltvern skole F - fløy - Oppgradering av klimaskall, tak yttervegger og vinduer. (Doffin:2026-116523) | Usikker | hidden ⚠ | shown — AI yes: «oppgradere klimaskall/tak, yttervegg og vinduer» | hidden: WorkKindNotRented — AI no: «oppgradere klimaskall/tak, yttervegg og vinduer til TEK 17» |
| Dehumidifiers | Utvendig rehabilitering Beinahaugsvegen 29 (Doffin:2026-116149) | Usikker | hidden ⚠ | shown — AI yes: «utbetring av tak, ytterveggar, vindauge og dører» | hidden: WorkKindNotRented — AI no: «rehabilitering av firemannsbustaden» |
| Toilets | E0018EBE -  Beboerparkering, ladeanlegg for elbil (Doffin:2026-116426) | Usikker | hidden ⚠ | shown (usikker) — AI unsure: «utvide og oppgradere ladeanleggene for elbil» | hidden: WorkKindNotRented — AI no: «utvide og oppgradere ladeanleggene for elbil» |
| Toilets | Enkeltanskaffelse - 540399 - C06642 - Slukkeanlegg H5 Bardufoss - P1129 (Doffin:2026-117313) | Usikker | hidden ⚠ | shown (usikker) — AI unsure: «prosjektering og etablering av nytt slukkeanlegg med lettskum» | hidden: WorkKindNotRented — AI no: «prosjektering og etablering av nytt slukkeanlegg med lettskum i H5» |
| Toilets | Enkeltanskaffelse - 540399 - C06642 - Slukkeanlegg H5 Bardufoss - P1129 (Doffin:2026-116832) | Usikker | hidden ⚠ | shown (usikker) — AI unsure: «prosjektering og etablering av nytt slukkeanlegg med lettskum» | hidden: WorkKindNotRented — AI no: «prosjektering og etablering av nytt slukkeanlegg med lettskum i H5» |
| Scaffolding | Vaskeri Frednes - ombygging (Doffin:2026-116619) | Usikker | shown | hidden: WorkKindNotRented — AI no: «bygge om vaskeriet på Frednes» | shown (usikker) — AI unsure: «bygge om vaskeriet på Frednes» |
| Dehumidifiers | Brufornyelse Region Stor-Oslo 2026-2027 (Doffin:2026-116251) | Bad | hidden | shown (usikker) — AI unsure | hidden: WorkKindNotRented — AI no: «bruer er et satsningsområde» |
| Dehumidifiers | Bygg- og grunnentreprise Tjeldbergodden transformatorstasjon (Doffin:2026-117181) | Usikker | shown | hidden: WorkKindNotRented — AI no: «Bygg- og grunnentreprise Tjeldbergodden transformatorstasjon» | shown — AI yes: «Ny transformatorstasjon» |
| Dehumidifiers | Framework agreement electrical services (TED:730172-2026) | Bad | hidden | shown (usikker) — AI unsure: «Framework agreement electrical services» | hidden: WorkKindNotRented — AI no: «Framework agreement electrical services» |
| Dehumidifiers | Lambertseter skole - utførelsesentreprise - lettriving og miljøsanering (Doffin:2026-116151) | Bad | hidden | shown (usikker) — AI unsure: «innvendig lettriving og miljøsanering av eksisterende paviljonger og hovedbygning» | hidden: WorkKindNotRented — AI no: «innvendig lettriving og miljøsanering av eksisterende paviljonger og hovedbygning» |
| Dehumidifiers | Rehabilitering av tak ved Nissedal omsorgssenter - Totalentreprise (Doffin:2026-116522) | Bad | hidden | shown — AI yes: «rehabilitering av tak ved Nissedal omsorgssenter» | hidden: WorkKindNotRented — AI no: «rehabilitering av tak ved Nissedal omsorgssenter» |
| LightingTowers | Narvik VGS, tekniske arbeider (Doffin:2026-117084) | Usikker | shown | hidden: WorkKindNotRented — AI no: «Skifte av utvendig solskjerming» | shown (usikker) — AI unsure: «Skifte av utvendig solskjerming» |
