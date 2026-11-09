# Relevance run: step7-before-halfB (2026-11-09)

- **Command:** `dotnet run --project src/ProspectResearch.Console -- evaluate-relevance --name step7-before-halfB --half B --verdicts tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-verdicts-sonnet.json`
- **Test set:** `tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-set.json` (102 notices; labels per `docs/RELEVANCE_GUIDE.md`, checked by the owner)
- **Compared with:** nothing (first run)
- **Half:** B only (the held-out half; RelevanceSet.HalfOf)
- **AI verdicts:** `tests/ProspectResearch.Tests/Relevance/Fixtures/relevance-verdicts-sonnet.json`
- **Counting:** shown rows labelled good or usikker are right; precision = right / shown; recall = good shown / good. Rows hidden by distance or the big-contractor setting when the set was made don't count.

| Type | Shown | Wrongly shown | Precision | Good | Missed | Recall | Usikker hidden |
|---|---|---|---|---|---|---|---|
| Lifts | 57 | 7 | 88 % | 28 | 0 | 100 % | 2 |
| SiteHuts | 73 | 2 | 97 % | 58 | 0 | 100 % | 1 |
| Scaffolding | 43 | 4 | 91 % | 27 | 0 | 100 % | 3 |
| Dehumidifiers | 39 | 5 | 87 % | 20 | 0 | 100 % | 1 |
| Toilets | 74 | 2 | 97 % | 57 | 0 | 100 % | 0 |
| LightingTowers | 57 | 4 | 93 % | 48 | 0 | 100 % | 1 |

**Gate: PASSED** (every type at precision 80 %+ and recall 90 %+, none worse than before).
