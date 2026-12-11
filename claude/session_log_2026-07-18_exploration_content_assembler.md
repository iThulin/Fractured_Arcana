# Session log — 2026-07-18 — Exploration: systemic content assembler

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. Continues the reach-overlay batch (that batch still **UNCOMMITTED** at time of writing). This work is **UNCOMMITTED.**

## Scope
`discovery_loop_spec_v1` build-order step 6 + §content-strategy. Root problem (gap report): a 15-region world running on ~10 authored encounters, so exploration goes stale fast. A solo dev can't hand-author Stellaris-scale event density. The escape: **systemic recombination** — author *fragments* tagged by terrain/region and let the map's state assemble them into one skeleton, so a single authored encounter reads differently across the world.

## What was built (MVP — "prove the loop before scaling")
A token-substitution assembler: an encounter body may contain `{slot}` tokens; at show-time each is replaced by a terrain/region-tagged fragment drawn from a library. One skeleton × M tagged fragments → combinatorial apparent variety, zero per-instance authoring.

- **`Scripts/Data/FeatureBuilders/EncounterAssembler.cs`** (new) — `EncounterFragment` model (`Text` + `TerrainTags`/`RegionTags`); `EncounterAssembler` static: loads `fragments.json` (cached), `Assemble(body, terrain, regionId)` regex-replaces `{slot}` tokens, `ForDisplay(enc, terrain, regionId)` returns the original encounter if it has no tokens else a **non-destructive display clone** with an assembled body (Choices shared by reference; resolution runs against the caller's ORIGINAL encounter, so the cached pool entry is never mutated and Id/flags stay intact). `Pick` prefers specificity: both-tag > terrain-only > region-only > unconstrained; unmatched slot keeps its literal token so authoring gaps are visible.
- **`Data/Encounters/fragments.json`** (new) — sample library, 3 slots (`site`, `detail`, `complication`), ~18 fragments, mostly terrain-tagged (cold/fen/arcane/wood/ash/waste/pastoral) + universals. One arcane fragment reuses the Layer-D breadcrumb ("a resonance that matches no known ley-line").
- **`Data/Encounters/generic_encounters.json`** — one skeleton `assembled_wayside`: body `"The path bends around {site}. {detail} {complication}"`, two ungated choices. Pool now 11.
- **`Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs`** — assembled at BOTH show paths: real (`TriggerNarrativeEncounter` → `ForDisplay(encounter, hex.Terrain, StagingTemplateRegion())`) and debug summon (uses the party's current-tile terrain). Added `assembled_wayside` to the N-key `_debugChainIds`.

## How the recombination reads
The same `assembled_wayside` skeleton, drawn in a snowfield vs a mire vs ruins:
- Snow/Tundra → "The path bends around **a cairn of black stones, half-sunk**. **Frost rimes every surface though the season forbids it.** Something watches from just past the light."
- Swamp/Marsh → "The path bends around **a sinkhole rimmed with pale reeds**. **The mud holds footprints that lead only inward.** Fresh tracks say you are not the first here today."
- Ruins/ArcaneGround → "The path bends around **a toppled waystone, its runes scoured**. **A faint sigil-hum rises as you step closer.** A resonance that matches no known ley-line pulls at your teeth."

## Verify
Debug on → in an expedition press **N** until `assembled_wayside` ("A Wayside Find") appears. The body reads with terrain-fitting fragments (uses the party's current tile terrain). Move to a different terrain and summon again → different `{site}`/`{detail}` flavour. Re-summon on the SAME tile → picks still vary (random within the matched pool), proving recombination. Console logs `EncounterAssembler: loaded 3 fragment slot(s).` on first assemble. In normal play the skeleton just appears as another narrative POI, terrain-appropriate.

## NOT done / caveats
- **No compile run** (no .NET SDK on mac-lan). Static verification: **code-only** brace balance 13/13 on EncounterAssembler (raw 21/19 was literal braces in the token regex `@"\{…\}"` + `{slot}` doc mentions — confirmed by stripping strings/comments), ExpeditionManager 440/440, `fragments.json` + `generic_encounters.json` JSON round-trip valid, usings present (`System.Text.Json`, `System.Text.RegularExpressions`). Confidence: high (additive; deserialize + loader mirror the existing `NarrativeEncounterLoader` pattern; `Dictionary<string,List<…>>` keys map from JSON object property names as-is).
- The sample skeleton has an **Id**, so in real play it is **one-shot per cycle** (`PickRandom` filters completed Ids). The debug rig re-summons it (bypasses the filter) so variety is testable. **For production density, author skeletons with an empty `id`** so they repeat, each draw assembling fresh — that's the actual density lever. Left as one skeleton to *prove* the mechanism.
- Region-tagged fragments are **supported** (`Pick` handles `RegionTags`) but the sample library only uses terrain tags; terrain is the visible proof. Add region-tagged fragments to make a skeleton read differently in, say, the Hollow Mire vs a generic swamp.
- Assembler fills the **body** only. Choice `label`/`resultText` could also carry tokens (same `Assemble` call) — deferred; would need the display clone to also clone Choices.
- No authored *content volume* yet — this is the engine + a proof skeleton. Scaling = writing more skeletons (no-Id) + growing `fragments.json`, which is now cheap and the intended follow-up.

## Next (build order)
Living-map minimum (threat/blight creep from an edge + one roaming non-hostile agent) is the last discovery-loop layer. Then: scale content (more no-Id skeletons + fragments), token-ise choice text, region-tagged fragments. Parked polish: reach legend + FactionReputation tooltip; per-tile influence bloom; landmark beacon pulse; 30%-spell-drop guard; `Companion` PoiKind worldgen wiring.
