# Session log — 2026-07-18 — Exploration: strategic reach overlay (Reach lens + influence ratchet)

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. Prior exploration work (Tranche 1/2, signal telegraph, landmarks+beacon) was **compiled & committed by the user** before this. This batch is **UNCOMMITTED.**

## Scope
`discovery_loop_spec_v1` Layer B — **Reach (the map as a scoreboard)**. The expansion craving lives on the persistent world map, not the 30-min expedition. Goal: make the guild's accumulated footprint *visible* run-over-run, and make it *change because you played*. "Legibility beats depth."

## What already existed (verified from source)
- `KingdomState.PlayerInfluence` (int 0–100) — documented *"Raised by outposts, resolved landmarks… Painted on the map"* but a **Phase-2 stub**: only seeded at worldgen (`WorldGenerator.cs:162` — start kingdom 25, rest 0), **never mutated after gen, never rendered.**
- `StrategicView` is lens-based (`StrategicLens` = Political/Terrain/Corruption) with a per-tile colour dispatch (`LensColor`/`LensBaseColor`) and lens buttons; `_kingdoms` = `cycle.Kingdoms` (persistent in `CycleState.Kingdoms`).
- `CouncilQueries.StanceFor(cycle, kingdomId)` → `KingdomStance` (Hostile/Unfriendly/Neutral/Friendly/Allied), court-derived, null-safe.
- Secured sites persist in `_world.StagingPoints` (rendered as gold ring beacons via `BuildStagingMarkers`); granted in `ExpeditionManager.GrantStagingPointAtWorld`.

## Built
**1. A new `Reach` lens** (`StrategicView`). Each territory's **standing colour** (Hostile red → Unfriendly orange → Neutral slate → Friendly teal → Allied green) **fills in from the void in proportion to `PlayerInfluence`** — `voidDim.Lerp(StanceColor(stance), influence/100)`. So reach you've built reads bright; reach you haven't stays dark. Secured staging points still render as gold beacons on top. Reach you can see is reach that compels.
- Added `StrategicLens.Reach` (enum), a "Reach" lens button in both the real HUD (`BuildLensButtons`) and the debug HUD, `ReachLensColor(WorldTile)` + `StanceColor(KingdomStance)`, and wired both into `LensColor` and `LensBaseColor` (so explored *and* charted-hint tiles honour it). `StanceFor` is guarded for standalone/no-cycle (defaults Neutral).

**2. The influence ratchet** (`ExpeditionManager.GrantStagingPointAtWorld`). Securing a site now grows the host kingdom's `PlayerInfluence` by `StagingInfluenceGain` (20, clamped 100). Because `_world`/`Kingdoms` persist in `CycleState`, the Reach lens **changes because you played** and accumulates run-over-run within a cycle.

## Files changed (2)
- **`Scripts/Systems/Strategic/StrategicView.cs`** — Reach enum value, 2 lens buttons, `ReachLensColor`, `StanceColor`, two switch cases.
- **`Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs`** — `StagingInfluenceGain` const + influence bump on securing a site.

## Verify
Open the strategic map → click the **Reach** lens. Immediately your start territory reads faintly (seed influence 25) over a mostly-dark map — honest: you haven't expanded yet. Run an expedition, secure an outpost/settlement (or debug-grant staging via the armed `G` key), return to the map → that whole territory is **brighter** under Reach, and a gold staging beacon marks the site. Standing shifts (court play) change the hue. Political/Terrain/Corruption lenses unchanged.

## NOT done / caveats
- **No compile run** (no .NET SDK on mac-lan). Static verification: braces (StrategicView 221/221, ExpeditionManager 440/440), `CycleState.Kingdoms` confirmed, both `switch (_lens)` have `default:` arms and `KingdomStance` switch has `_` (no exhaustiveness break), `StanceFor`/`PlayerInfluence`/`Color.Lerp`/`Darkened` all valid existing API. Confidence: high (additive lens + one bump).
- **Influence is per-KINGDOM**, painted across all its tiles — securing one site brightens the whole host territory (legible, matches "spreads as you secure"), not a per-tile radius bloom. A tile-radius falloff is a depth follow-up.
- Only **securing a staging site** raises influence this pass. The spec also lists resolved-landmarks / Allied-stance / archmage-resolution as influence sources — additional ratchets are follow-ups.
- **FactionReputation (Tranche 2) is still not surfaced** — the Reach lens shows court-derived `KingdomStance`, a *different* system from the numeric per-faction `FactionReputation` that reward verbs write. So the Tranche 2 "reputation toast-only" caveat is **not** fully retired; a kingdom tooltip / HUD readout of standing+reputation is the clean follow-up.
- No **legend** for the Reach colours yet, and no scoreboard summary ("N sites secured · M territories under influence"). The colour spread + gold beacons are the scoreboard for now; a one-line legend is cheap to add.
- Influence is **cycle-scoped** (rides `CycleState`), consistent with the rest of timeline state.

## Next (build order)
Systemic content assembler (tagged fragment recombination for apparent density) → living-map minimum (threat creep + one roamer). Parked: reach legend/scoreboard + kingdom tooltip surfacing FactionReputation; per-tile influence bloom; more influence ratchets; landmark beacon pulse; 30%-spell-drop guard; `Companion` PoiKind worldgen wiring.
