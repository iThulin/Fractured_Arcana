# Session log — Battlefield E3: Neutral Map Objects (Full)

Date: 2026-08-07
Spec: `docs/battlefield_tactics_spec_v1.md` §3 (and §2.4 map_object op)
Scope chosen: **Full E3** (contract + all 6 objects + all behaviors).

Applied directly to disk at `D:\Development\Fractured Arcana` via anchored
edits (uncompiled workflow — verified statically; user rebuilds in Godot).

## Design
Map objects are Units on a neutral **field team (TeamId 2)**, kept OUT of
`playerUnits`/`enemyUnits` and out of `State.UnitsInPlay`. They live only as
tile Occupants + in a new `CombatManager.fieldObjects` list. Consequences,
mostly for free:
- Victory/defeat scans count only player/enemy lists → objects excluded.
- Enemy AI targets `playerUnits` → objects ignored (spec's "not targeted
  unless Provokes"; no Provokes objects in v1).
- Unit bar / roster iterate `enemyUnits` → objects hidden.
- Damage reaches them because effects resolve victims via `tile.Occupant`.
- Movement blocked because they occupy the tile (`CanEnter` fails).
- LoS blocked by setting `tile.BlocksLineOfSight` on spawn; cleared on death
  (demolishable cover — the E1×E3 payoff).

## Files
- `Unit.cs`: `IsMapObject`, `Pushable`, `MapObjectKind` fields.
- `MapObjectCatalog.cs` (NEW): kind → {Hp, BlocksLoS, Pushable, BodyColor,
  Label}. Six objects: Cracked Pillar 8/LoS, Resonant Crystal 6/LoS,
  Ember Brazier 5/pushable, Boulder 12/LoS+pushable, Ward Stone 10, Powder
  Cask 3/pushable.
- `CombatManager.MapObjects.cs` (NEW partial): `fieldObjects`;
  `SpawnMapObjects` (reads `grid.PendingMapObjects`), `SpawnMapObject`
  (team-2 Unit, skips occupied/blocked/non-walkable so never on spawn zones);
  `HandleMapObjectDeath` (LoS clear + on-death effect, runs while CurrentTile
  still valid — OnDied fires before Die()); on-death effects: `MakeRubble`
  (MoveCost 2), `MapObjectBurst` (r1, excludes other objects → no chain
  detonation), `ImbueAround` (Fire); `ApplyWardStoneAuras` (round start, +1
  armor to any living combatant within 2, either side).
- `HexGridManager.Recipes.cs`: `PendingMapObjects` list, cleared on skeleton
  phase; `case "map_object"` records (coord, kind, count).
- `CombatManager.cs`: `HandleUnitDeath` IsMapObject branch → HandleMapObjectDeath;
  `SpawnMapObjects()` after `grid.GenerateMap()`; `ApplyWardStoneAuras()` at the
  round boundary (after EvaluateMapEvents).
- `Effect.cs` `PushEffect`: immovable guard (skip `IsMapObject && !Pushable`);
  Ember Brazier fire-on-push — imbues its landing tile + neighbours farther
  from the caster with Fire. (Pushed objects already trigger tile-entry via
  the existing `PlaceOnTile(Forced)` path — glyphs/fire/slides apply for free.)
- `Data/Maps/bf_*.json`: added the spec's map_object placements —
  causeway ward_stone (flank:3), cauldron ember_brazier (axis:1), terraces
  boulder (axis:2), warren 2× resonant_crystal (axis:-1, axis:1), courtyard
  2× cracked_pillar (flank:2, flank:-2).

## Verification
- Brace/paren balance clean on all six touched .cs files.
- All bf_*.json valid; kinds present: boulder, cracked_pillar×2,
  ember_brazier, resonant_crystal×2, ward_stone.
- Calls resolve to defs (SpawnMapObjects, ApplyWardStoneAuras,
  HandleMapObjectDeath); cross-class members verified (Stats.Armor,
  RefreshNameLabel, SetBodyColor, TileEntryReactions.ImbueTile,
  TileData.MoveCost/BaseMoveCost, DummyUnitScene).

## Known limitations / follow-ups
- Objects render as tinted DummyUnits (no bespoke art) — functional, not final.
- Dead objects are hidden (Die) but not QueueFree'd (not in a pruned list);
  freed with the scene. Minor.
- Burst excludes other map objects (no chain detonation) — deliberate.
- Powder Cask is authored in the catalog but not placed in the 5 shipped
  archetypes (siege/Tinker regions only, per spec) — reachable via the debug
  map-object path once one is added, or add to a siege recipe later.
- Debug launcher does not yet have a "spawn map object" control — could add.

## Battlefield spec status after this chunk
Done: E1 (LoS), E2 (5 archetypes + vocab), E3 (this), E4 map events (partial —
imbue kinds only). Remaining: E4 destructive kinds (collapse_tiles, weather,
spawn_object) + visual tile telegraph; E6 (archetypes 5.6–5.10 + rotation
tables); E5 map_recipe pairing wiring; enemy high-ground preference (§6.3).
