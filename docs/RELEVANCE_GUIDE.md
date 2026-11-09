# Relevance guide: when is a tender or contract a good lead?

This is the definition the quality review labels against (agreed with the owner 2026-11-09). The test set, the rules and the AI check are all measured against it. Change it only on purpose, and relabel what the change affects.

**Scope:** open tenders and contracts won. Job ads, new companies and new leaders are hidden by default (switch "Vis også stillingsannonser og nye firma") and left out of the review for now.

## The question per row

For each of the six rental types: *would this work probably use this equipment, so the rental firm wants to know about it?*

Each row gets one label per type:

- **good**: should be shown to a firm that rents this.
- **bad**: should be hidden.
- **usikker**: can't tell from the title, the CPV codes and the description. It's shown, tagged "usikker".

Each row also gets a one-line reason (in Norwegian or English) saying what the labels are based on.

## Rules for all six types

- **Always bad:** service (inspection, servicing equipment, operation, deliveries), supply only (goods without building work), consultancy and design, and IT. This holds even when the notice has a construction CPV code.
- **Physical repair and rehabilitation is building work** (bridges, pipes, roofs, concrete), even when the notice calls it "vedlikehold": judge it like any other building or civil work. (Corrected 2026-11-09.)
- **Framework agreements:** good when they're for building or craft work (carpentry, painting, plumbing, electrical installation, roofing); bad when they're for service only.
- **Tenders to hire equipment** ("STILLAS – leie av stillas", modular buildings, barracks, site huts): good for the matching type, and tagged **"Leie av utstyr"** so they stand out. They're a direct chance to bid, not a hint about a contractor. (Hired site huts or modules: toilets usikker, since a hut rig often has toilet units.)

## Per type

| Type | Good when the work is… | Bad when it's… |
|---|---|---|
| **Lifts** | at height: new buildings, renovation, facades, roofs; electrical, lighting and ventilation only as **installation work at height** | ground work, pipes, roads; electrical, lighting or ventilation **service**; **plumbing** framework agreements (electrician framework agreements: usikker) |
| **Scaffolding** | facades, roofs, masonry, outside painting, new buildings, building demolition, **bridges** (new and rehabilitation; lifts: usikker) | interiors only, ground work |
| **Site huts** | any site with a crew for weeks: building, civil works, roads, pipes, demolition; broadband **only with a crew on site for weeks** | services, supplies, short jobs; broadband **subsidy competitions** ("støtteberettigede områder", "tilskuddsordning") |
| **Toilets** | like site huts, plus short outdoor jobs | services, supplies |
| **Dehumidifiers** | new buildings (drying), renovation, water damage | civil works, outdoor work |
| **Lighting towers** | outdoor civil works (roads, rail, groundworks, pipes, bridges, harbours), and **outdoor building sites in winter** | indoor work |

**Usikker until the rental firms are asked:** road operation contracts ("driftskontrakt", "drift og utbedring av riksvei") for site huts, toilets and lighting towers (bad for the other types).

## How quality is measured

- "Good" and "usikker" rows should be shown; "bad" rows should be hidden.
- **Precision** = of the rows shown, how many are good or usikker. Target **80 %+** for each type.
- **Recall** = of the good rows, how many are shown. Target **90 %+** for each type.
- Rows hidden because of the customer's own settings (big contractors switched off) are listed, but don't count.
- The test set: every tender and contract won near seven depots (Oslo 30 km, Drammen 50 km, Bergen, Stavanger, Tromsø, Ålesund and Kristiansand 30 km), the rows just outside the radius (within 10 km more), and a random national sample from the other counties. Exported with `dotnet run --project src/ProspectResearch.Console -- export-review`.
