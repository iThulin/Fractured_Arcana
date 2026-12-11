# Session log — Battlefield E4: guarantee pass + scheduled map events

Date: 2026-08-06 (delivered to disk 2026-08-07)
Spec: `docs/battlefield_tactics_spec_v1.md` (chunk after E1+E2+archetypes)

## What shipped

Two things, both applied directly to disk at `D:\Development\Fractured Arcana`
via anchored text edits (uncompiled workflow — verified statically only; user
rebuilds in Godot).

### 1. Guarantee pass — hazard cap (E2.1 #4)
- `HexGridManager.Generation.cs`: new `EnforceHazardCap(maxFraction = 0.35f)`.
  Connectivity + spawn playability were already guaranteed
  (`EnsureConnectivityBetweenSpawns` / `EnsureReservedTilesArePlayable`); this
  only caps INITIAL hazardous tiles at 35% of walkable so a recipe or a dense
  element ring can't hand the player a mostly-lava map. Clears hazards
  FURTHEST from centre first, keeping the contested middle threatening.
  Recipe maps only (`_activeRecipe == null` → no-op).
- `HexGridManager.cs`: call added in `GenerateMap` right after
  `EnsureConnectivityBetweenSpawns()` (line ~454).

### 2. E4 — scheduled map events
Hazards that evolve mid-fight. Resolved at the round boundary BEFORE objectives
and wave spawns, so waves land on updated terrain.

- `MapRecipe.cs`: new `MapEventDef` class (Kind/Round/Telegraph/RepeatEvery/Raw
  + Has/GetInt/GetFloat/GetStr/GetVariant); `List<MapEventDef> MapEvents` field;
  `map_events` parsing in `FromDict`.
- `HexGridManager.Recipes.cs`: runtime grid ops — `ActiveMapEvents` accessor,
  `RecipeMidpoint`/`RecipeCenter`, `EventWritable` (skips blocked/water),
  `MapEventImbuePatch`, `MapEventImbueRing`, `MapEventSpreadElement`
  (deterministic, lowest-axial-first, targets collected before any write).
- `CombatManager.MapEvents.cs` (NEW partial): `EvaluateMapEvents`,
  `FiresOn` (start round then every `repeat_every`), `MapEventCenter`,
  `AdvanceRingRadius` (ring tightens by `steps`, floored at 1), `ExecuteMapEvent`
  (imbue_patch / spread_element / advance_hazard_ring), `AnnounceMapEvent`
  (one telegraph-window ahead).
- `CombatManager.cs`: `EvaluateMapEvents()` call added before
  `EvaluateObjectiveRoundBoundary()` (line ~2825).
- `Data/Maps/bf_cauldron.json`: `map_events` block — `advance_hazard_ring`,
  round 3, repeat_every 3, telegraph 1, element fire, radius 4 → closes inward.

## Verification
- Brace/paren balance = 0 on all six touched .cs files.
- `bf_cauldron.json` parses as valid JSON.
- Cross-class deps confirmed present: `MapRecipe.ParseElement(string)`,
  `CombatUI.AppendActionLog(string)`, `grid`/`combatUI`/`roundNumber` fields.
- Event kinds implemented this pass are non-destructive (imbue only). Destructive
  `collapse_tiles` and a visual tile-highlight telegraph are follow-ups.

## Note on prior "regression" scare
Pre-compaction diagnostics suggested the E1 `ut.los` gate and the IdlePlayerUnits
construct fix had reverted on disk. FALSE ALARM — both are present
(CombatManager.cs line 5730 for the gate, line 2416 for `if (unit.IsConstruct)
continue;`). The earlier greps were too literal (a newline split
`if (unit.IsConstruct)` from `continue;`). No regression; nothing to re-apply.

## Deferred (battlefield spec)
- E3 neutral map objects (next chunk).
- E4 remaining kinds: `collapse_tiles`, weather, `spawn_object`; visual tile telegraph.
- E5 tier-aware map rotation (per-encounter map_recipe); enemy ranged
  reposition-for-LoS; aim-preview visual dimming.
- 5 Phase-0 tile cards still `status:wip` (loader skips them) — awaiting go/no-go
  to flip to ready.
