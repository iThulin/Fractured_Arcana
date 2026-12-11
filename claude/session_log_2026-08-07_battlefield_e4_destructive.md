# Session log — Battlefield E4 (destructive events): collapse_tiles + spawn_object + telegraph

Date: 2026-08-07
Spec: `docs/battlefield_tactics_spec_v1.md` §4 (E4 map events)
Follows the E4 non-destructive pass (imbue kinds) and E3 (map objects).

## What shipped
Two new map-event kinds on the existing round-boundary rail, plus the spec's
telegraph law (text + AI form; visual pulse deferred).

### collapse_tiles
Converts every tile within `radius` of `at` to `into` (`water` → impassable,
`chasm` → IsBlocked, `rubble`/default → MoveCost 2). Occupants are evicted
first — a forced 1-tile shove to the nearest legal tile (so slides/fire/glyphs
fire via the existing `PlaceOnTile(Forced)` path), then take 3. Authored on
`bf_causeway` (round 5, midpoint, r1, into water — the spec's escalation clock).

### spawn_object
Drops an E3 map object (`kind`, default boulder) at `at` mid-fight via the E3
`SpawnMapObject` path — "the ceiling drops a boulder."

### Telegraph
- `MapEventDef.IsDestructiveKind` (currently collapse_tiles); loader clamps a
  destructive event's `telegraph` to >= 1 with a warning (the telegraph law).
- One round ahead, `MarkTelegraph` fills `grid.TelegraphedTiles` with the doomed
  tiles; `EvaluateMapEvents` clears + rebuilds this set each round boundary.
- `HexGridManager.IsPathHazard` is now instance and treats telegraphed tiles as
  hazard-cost, so cautious enemies path around imminent collapses (reckless ones
  still walk in — Enchanter design intact).
- Player warning is the existing banner/log announce (AnnounceMapEvent).

## Files
- `HexGridManager.cs`: `TelegraphedTiles` HashSet.
- `HexGridManager.Pathfinding.cs`: `IsPathHazard` static→instance, OR-in
  TelegraphedTiles.
- `MapRecipe.cs`: `MapEventDef.IsDestructiveKind` + telegraph clamp in
  map_events parsing.
- `CombatManager.MapEvents.cs`: `spawn_object`/`collapse_tiles` cases;
  `CollapseTiles`/`ConvertTile`/`EvictFromCollapse`/`MarkTelegraph`/
  `MapEventAffectedTiles`; telegraph clear+mark in `EvaluateMapEvents`.
- `Data/Maps/bf_causeway.json`: authored collapse_tiles event.
- `CombatDebugLauncher.cs`: map-event injector dropdown gains collapse_tiles +
  spawn_object.
- `HexGridManager.Recipes.cs` (BuildDebugMapEvent): debug collapse uses radius 1
  + into rubble (whole-map collapse would be absurd); default 4 for the ring.

## Verification
- Brace/paren balance clean on all six touched .cs files; bf_causeway valid JSON.
- IsPathHazard's only caller (HazardPenalty) is instance — no broken static ref.
- Cross-refs verified: TileTerrainType.Water, MovementKind.Forced,
  new MoveContext(grid), TileData.CanEnter, SpawnMapObject (E3),
  grid.TelegraphedTiles/Tiles/Distance/GetNeighbors/GetTile.

## Deliberately deferred (noted for follow-up)
- **Visual tile-pulse telegraph.** No dedicated highlight channel exists
  (threat/move/range channels are owned by other systems and get recomputed);
  a clean visual needs a new HexTile highlight channel + material. Text + AI
  avoidance is the v1.
- **Collapsed-tile re-render.** Conversion is logical (movement/LoS correct) but
  the tile mesh doesn't visually change mid-fight yet.
- **weather_tick** (storm/rain/snow) and **raise_tiles/lower_tiles** — the other
  E4 kinds; storm's telegraphed lightning strike reuses this telegraph infra.

## Battlefield spec status
Done: E1 (LoS), E2 (5 archetypes + vocab), E3 (map objects, full),
E4 (map-event rail + imbue kinds + collapse_tiles + spawn_object + telegraph
law). Remaining: E4 weather/raise-lower + visual pulse; E5 map_recipe
encounter pairing; E6 (archetypes 5.6–5.10 + rotation tables); §6.3 enemy
high-ground preference.
