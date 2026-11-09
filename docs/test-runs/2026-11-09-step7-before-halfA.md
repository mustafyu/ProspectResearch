# Relevance run: step7-before-halfA (2026-11-09)

- **Command:** `dotnet run --project src/ProspectResearch.Console -- evaluate-relevance --name step7-before-halfA --half A --verdicts tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-verdicts-sonnet.json`
- **Test set:** `tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-set.json` (161 notices; labels per `docs/RELEVANCE_GUIDE.md`, checked by the owner)
- **Compared with:** nothing (first run)
- **Half:** A only (the tuning half; RelevanceSet.HalfOf)
- **AI verdicts:** `tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-verdicts-sonnet.json`
- **Counting:** shown rows labelled good or usikker are right; precision = right / shown; recall = good shown / good. Rows hidden by distance or the big-contractor setting when the set was made don't count.

| Type | Shown | Wrongly shown | Precision | Good | Missed | Recall | Usikker hidden |
|---|---|---|---|---|---|---|---|
| Lifts | 84 | 16 | 81 % | 46 | 2 | 96 % | 2 |
| SiteHuts | 105 | 20 | 81 % | 63 | 0 | 100 % | 4 |
| Scaffolding | 64 | 13 | 80 % | 30 | 0 | 100 % | 5 |
| Dehumidifiers | 57 | 16 | 72 % | 29 | 0 | 100 % | 1 |
| Toilets | 111 | 25 | 77 % | 61 | 0 | 100 % | 3 |
| LightingTowers | 77 | 18 | 77 % | 49 | 0 | 100 % | 0 |

**Gate: NOT PASSED**

- Scaffolding: precision 80 % is under 80 %
- Dehumidifiers: precision 72 % is under 80 %
- Toilets: precision 77 % is under 80 %
- LightingTowers: precision 77 % is under 80 %
