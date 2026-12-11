# Session log — 2026-07-18 — Exploration: POI signal telegraph

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. Continues the Tranche 1 + Tranche 2 working tree (both confirmed building/working by the user via the N-key rig). **UNCOMMITTED.**

## Scope
`discovery_loop_spec_v1` Layer A — the **Signal**: a revealed-but-unentered Narrative POI should read as an *anomaly worth the steps*, a hint of flavour rather than a labelled "Narrative" marker. This is the curiosity-gap hook that makes the player *want* to spend steps on the unknown.

## Design (against the live render path)
- POIs render on the expedition map as colored markers; a revealed, unconsumed POI shows its kind in the hover tooltip (`ExpeditionManager` builds the tooltip in **two** identical sites: `OnHexHovered` and the per-frame `PositionTooltip`).
- The telegraph transforms **only Narrative POIs** — the "anomaly" kind — into an evocative signal. Functional POIs (Combat/Rest/Negotiation/Outpost/…) keep their kind name, because a fight should read as a fight; obscuring those would be a UX regression, not a telegraph.
- The signal is **deterministic from the axial coordinate** (stable hash → index into a terrain-flavoured pool). No per-POI save state, no worldgen change: each site keeps ONE consistent signal across hovers, and two narrative sites in the same terrain read differently. This is the spec's systemic-recombination idea (one kind × terrain × coordinate → apparent authored variety) at zero content cost.

## Files changed (2)
1. **`Scripts/Systems/Overworld/Expedition/PoiSignal.cs`** (new) — `PoiSignal.Label(poi, terrain, axial)` returns the signal for `Narrative`, else `poi.ToString()`. `Signal(terrain, axial)` picks from a terrain pool by a stable coordinate hash. Pools per terrain family: cold (snow/tundra), fen (swamp/marsh/lake), arcane (ruins/arcaneground), wood (forest), ash (volcanic), waste (desert), highland (mountain/hills), generic (everything else). Switch has a `_ =>` default. One arcane line is the fragment breadcrumb from `discovery_loop_spec` Layer D — "a resonance that matches no known ley-line" — so the endgame spine casts an early shadow.
2. **`Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs`** — both tooltip sites now call `PoiSignal.Label(hex.POI, hex.Terrain, axial)` instead of interpolating `{hex.POI}` directly. Everything else on the line (`_spells?.TooltipPoiExtra`, `NegotiationPreread`, corruption suffix) is unchanged, so Scrying-Lens/True-Names extras still append after the signal.

## Verify
Enable Debug → **No Fog in Expedition** (Campus debug panel) so all POIs reveal, launch an expedition, and hover the Narrative markers (POINarrative color): each shows an evocative, terrain-appropriate hint (e.g. in the Hollow Mire "carrion birds circling", on a glacial tile "a cold that shouldn't be here") instead of the word "Narrative". Hover a Combat/Negotiation POI → still labelled by kind. Hover the same narrative site twice → identical signal (stable). Different narrative sites in one region → varied signals.

## NOT done / caveats
- **No compile run** (no .NET SDK on mac-lan; Godot toolchain needed). Static verification: brace balance (PoiSignal 11/11; ExpeditionManager 439/439), both tooltip sites confirmed patched, all referenced `TerrainType` values exist in the enum, switch has a default. Confidence: high (small additive change; only the tooltip string source changed). Godot will generate `PoiSignal.cs.uid` on next editor import.
- The signal lives in the **hover tooltip**, not as a persistent floating label on the silhouette (the spec's "silhouette/adjacent tile"). Hover is the existing, uncluttered surface; a persistent per-POI label is a larger render change and risks map clutter — deferred unless you want it.
- Only Narrative POIs are telegraphed. If you later want Combat/Negotiation to carry menace/temptation hints too, `PoiSignal.Label` is the one switch to extend.

## Next (build order)
Secondary-landmark fog reveal (2–3 enticing landmarks force-revealed through fog per run — restores the horizon pull) → strategic reach overlay → systemic content assembler → living-map minimum. Still parked from Tranche 2: the optional guard to suppress the 30% bonus spell-drop on encounters that already grant a designed reward.
