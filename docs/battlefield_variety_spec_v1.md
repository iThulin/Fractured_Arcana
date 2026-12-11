# Battlefield Variety Spec — v1

**Status:** CANONICAL (ruled 2026-09-15: all four points approved).
**Date:** 2026-09-15. Companion to `docs/battlefield_tactics_spec_v1.md` (E-track; this
spec makes its library reachable), `docs/cover_and_zoc_v1.md` (whose §7/§9 cover stamp
this spec reverses), and `docs/combat_objectives_spec_v1.md` (O-track; this spec
distributes its kinds). Grounded in the live repo at `069ddef` (2026-09-14). Every
"exists" claim was verified in that tree; every NEW item is labeled.

---

## 0. Diagnosis (why every map plays the same)

Counted on `069ddef`:

1. **Nothing reaches the player.** 259 compositions across 15 regions: 0 carry
   `map_recipe`, 1 carries `objective`, 2 carry `waves`. Every fight but one is
   annihilate on the terrain default.
2. **Routing is 1:1.** `terrain_map.json` maps each overworld terrain to exactly one
   recipe. Grassland is always Heathland; Ruins is always Courtyard. Five archetypes
   (Spine, Ford, Kiln, Grove, Amphitheater) are unreachable outside the debug launcher.
3. **Deployment is fixed.** `DetermineLayoutAnchors` (Spawns.cs:60–61) puts the player
   at 12% of the world-X span and the enemy at 88%, on the mean-Z line, every map.
   Every fight is west-vs-east with two symmetric blob zones.
4. **The cover pass stamped every map.** 2026-09-14 added the same paired
   `cover_line` at `axis:-2`/`axis:2` (low role, length 4, fill 0.75; length 5–7 on the
   archetypes) to all 24 recipes. Whatever the map, the player reads: my side, a low
   wall two tiles short of midpoint, its mirror two tiles past, their side.

Secondary findings, fixed in passing:

- `ResolveDir` tested `Variant.Type.Int` only, and Godot.Json delivers every JSON
  number as Float, so every literal `"dir": 5` in a recipe was ALSO random. The
  Terraces' three ridges, the Warren's bands and the Crags' crevice have never been
  oriented as authored.
- `ResolveDir` only parses integer `dir`. `bf_courtyard` and `frost_steppe` already
  author `"dir": "flank"` / `"axis"`, which today silently resolve to a RANDOM
  direction. (Recipes.cs:479–492.)
- Objective `zoneAnchor` accepts only `gate`, `center`, else player spawn
  (Objectives.cs:291). The recipe coord vocabulary is not reachable from objectives.
- `EncounterRouter.HasSavedSeed` is never set true; the `SavedRunSeed` branch in
  `ConfigureAndGenerateMap` is dead. Seeds are per-fight random (correct). Not a cause.

Fixes are V1–V4 below, in the ruled order. V1 and V2 are data plus a small loader;
V3 is the one engine change; V4 rides V2's loader.

---

## 1. V1 — Cover identity per recipe (ruling 1)

**Rule:** no recipe may carry the mirrored `axis:±N` cover pair. Cover expresses the
map's thesis or it is not authored. The tactics report and each recipe's `tactics`
thresholds stay exactly as they are; a visibility warning is answered with a feature
the map is *about*, never a generic line.

**Grammar for wilderness cover (one of):**
- one *asymmetric* line off the axis (`flank:±N`, along the axis), so one lane is
  covered and the other is open;
- one *diagonal* line (`dir: "axis+1"` or `"axis-1"`) crossing the midpoint;
- a *cluster* (`obstacle_cluster`, low role or a low catalog kind) at a lane mouth;
- nothing, where the skeleton is already the cover (Kiln, Warren, Courtyard, Grove).

### 1.1 Re-authoring table

| Recipe | Remove | Cover identity (NEW) |
|---|---|---|
| bf_causeway | both lines | one `barricade` line on the far bank only (`axis:2`, along axis, length 3) — the crossing is exposed, the landing is not |
| bf_cauldron | both lines | none: the basin rim ring is the cover; add one low `obstacle_cluster` (size 2) at `flank:3` (the one dry rock) |
| bf_terraces | both lines | one line on the *top* terrace (`axis:3`, dir flank, len 4) so the defender's ledge has a lip and the climb does not |
| bf_warren | both lines | none: bands are the cover |
| bf_courtyard | both lines | none: the ring is the cover; keep the two cracked pillars |
| bf_spine | both lines | one crest line along the ridge (`at: midpoint`, `dir: axis`, len 5, gaps 1) — cover only for whoever holds the crest |
| bf_ford | both lines | one `barricade` line across the far-bank ford mouth (`axis:1`, dir flank, len 3, fill 0.9) |
| bf_kiln | both lines | none: the corridor walls are the cover |
| bf_grove | both lines | `stump` scatter stays (skeleton copses); add one low cluster at `flank:-3` |
| bf_amphitheater | both lines | one line on the stage rim toward the player (`axis:-1`, dir flank, len 4): the stage is defensible from one side only |
| arcane_meadow | both lines | one diagonal `rune_stone` line at midpoint, `dir: "axis+1"`, len 5 |
| coastal_shallows | both lines | one `driftwood` line along the shore (`flank:2`, dir axis, len 5, gaps 2) |
| frost_steppe | both lines | one `ice_ridge` line at `flank:-2`, dir axis, len 5 (wind-scoured: cover only on the lee side) |
| frozen_basin | both lines | one low `obstacle_cluster` (size 3) at `axis:-3` only — the player's bank has rock, the enemy's has ice |
| heathland | both lines | one `drystone_wall` diagonal at midpoint, `dir: "axis-1"`, len 6, gaps 2 (a field boundary, not a battle line) |
| highland_crags | both lines | one `rock_ledge` line at `flank:3`, dir axis, len 4 — cover hugs one cliff |
| lakeshore | both lines | `driftwood` cluster at `flank:-2` |
| marsh_flats | both lines | none: reeds/water are the tactic; add `obstacle_cluster` low at `axis:1` (one hummock) |
| overgrown_ruins | both lines | one `low_wall` diagonal at `axis:-1`, `dir: "axis+1"`, len 5 (a fallen wall line) |
| rolling_hills | both lines | none: hills are the cover; add one `drystone_wall` at `flank:2`, dir axis, len 4 |
| sunbaked_barrens | both lines | one `sandstone_ledge` at `axis:2`, dir flank, len 3 — cover on the enemy side only |
| verdant_woods | both lines | none: copses are the cover |
| volcanic_scar | both lines | one `cooled_crust` line at `flank:-3`, dir axis, len 5 |
| wetlands | both lines | `driftwood` cluster at `axis:-2` |

Kind strings are roles (`low`) resolved through each recipe's `obstacles` palette,
except where the row names a concrete catalog kind the map is about.

---

## 2. V2 — Rotation: weighted battlefield pools (ruling 2)

### 2.1 Selection order (NEW static `BattlefieldRoster.Resolve`)

At `ConfigureAndGenerateMap`, before headcount sizing:

1. `def.MapRecipe` non-empty → use it (E5 per-composition override; unchanged).
2. Region block `battlefields.<tier>` entries whose `terrains` (if given) include the
   source terrain, unioned with the global `terrain_pools.<tier>.<terrain>` entries.
3. Drop entries in the run's recent-history window (last 2 recipe ids), unless that
   empties the pool.
4. Weighted pick with the fight's own RNG (`GD.Randi` — the same source `Pick` uses).
5. Empty pool → `TerrainRecipeMap.Resolve(terrain)` (today's behaviour, byte for byte).

Archmage-pool fights (`PickFromArchmage`) never carried `map_recipe`; because the
resolve sits on the combat side, they rotate too.

### 2.2 Global pools — `Data/Encounters/battlefield_rotation.json` (NEW)

```json
{
  "history_window": 2,
  "terrain_pools": {
    "skirmish": { "Grassland": [ { "recipe": "heathland", "weight": 3 }, { "recipe": "rolling_hills", "weight": 2 } ] },
    "battle":   { "Ruins": [ { "recipe": "bf_courtyard", "weight": 3 }, { "recipe": "bf_warren", "weight": 2 }, { "recipe": "overgrown_ruins", "weight": 1 } ] },
    "siege":    { "...": [] },
    "ambush":   { "...": [] }
  },
  "objective_pools": { "...": "see §4" }
}
```

Tier bias per `battlefield_tactics_spec_v1` §5.11: skirmish weights favour wilderness
recipes, battle favours archetypes, siege is archetypes only, ambush favours the
close-quarters archetypes (Warren, Kiln, Grove) and the pincer/surround deployments.

### 2.3 Region block — `Data/Regions/<id>.json` (NEW key `battlefields`)

```json
"battlefields": {
  "battle": [ { "recipe": "bf_courtyard", "weight": 3, "terrains": ["Ruins", "Grassland"] } ],
  "siege":  [ { "recipe": "bf_kiln", "weight": 2 } ],
  "objectives": { "battle": [ { "kind": "hold_zone", "weight": 2, "rounds": 5, "zoneAnchor": "midpoint" } ] }
}
```

Region entries *supplement* the global pool (they are added with their weights), so a
region needs only the lines that make it different. `terrains` absent = any terrain.

### 2.4 History

A process-lifetime ring buffer (recipe id + deployment id) of length `history_window`.
Not persisted: a reload can repeat a map, which is acceptable; persisting it would
touch the save graph for no player-visible gain.

---

## 3. V3 — Deployment variants (ruling 3)

### 3.1 Two frames, not one

- **Layout frame** (`PlayerLayoutAnchor` / `EnemyLayoutAnchor`): what every coord token
  resolves against (`midpoint`, `axis:N`, `flank:N`, `player_anchor`, `enemy_anchor`)
  and what `carve_lane` defaults to. Defined by an **axis** (hex direction index 0–5,
  player→enemy) and two **fractions** along it (default 0.12 / 0.88).
- **Spawn targets** (NEW `PlayerSpawnTargets` / `EnemySpawnTargets`): where zones are
  seeded. Default = the layout anchors (today's behaviour). A deployment may move them
  with coord tokens resolved *against the layout frame*, so "enemy holds the room" is
  `enemy_at: "midpoint"` and the Courtyard's ring is unchanged.

Rotating the axis rotates the whole skeleton for free: `AxisShift` and `FlankDirection`
already derive from the anchors (Recipes.cs:369–375, 473–477). The deployment path puts
the anchor line on a *true hex direction* (in the flat-top layout, axis 0 is 30° off
world X), so the tokens walk exactly along and across it and one axis step is exactly a
60° rotation of the skeleton. This is deliberately NOT the legacy X-extent line: the
legacy derivation (12%/88% of world X, mean Z) is kept byte-for-byte for recipes
without a `deployments` block, siege recipes, and the enum path, and only there.
Rectangles list axes: the 10×8 archetypes `[0, 3]` (anchor distance 8), the wilderness
rectangles `[0, 1, 3, 4]` (the ±90° axes leave only 6 tiles between anchors on 11×9).

### 3.2 Recipe schema (NEW key `deployments`)

```json
"deployments": [
  { "id": "line",     "weight": 3, "axis": "any" },
  { "id": "hold",     "weight": 2, "axis": "any", "enemy_at": "midpoint", "layout": [0.12, 0.88] },
  { "id": "pincer",   "weight": 1, "axis": [0, 3], "enemy_at": ["flank:4", "flank:-4"] },
  { "id": "surround", "weight": 1, "axis": "any", "player_at": "midpoint", "enemy_at": ["axis:-4", "axis:4"] }
]
```

- `axis`: `"any"` (0–5), an int, or a list of allowed ints. Rectangles list the axes
  their long features survive (`[0, 3]` for a length-8 ridge on a 10×8); blobs and
  hexagons say `"any"`. **Absent `deployments` = the legacy plan, byte for byte.**
  Siege recipes ignore the block entirely.
- A `hold_zone` objective sited on `midpoint` excludes deployments whose `enemy_at`
  names `midpoint`/`center` (enemies starting inside the zone would breach it every
  round). `HexGridManager.KeepMidpointClearOfEnemies`, set by CombatManager.
- `layout`: `[player_fraction, enemy_fraction]`, default `[0.12, 0.88]`.
- `player_at` / `enemy_at`: a coord token or a list of tokens (one zone per token;
  slots split evenly, ceil). Absent = the side's layout anchor.
- Relative `dir` tokens (NEW, fixes the silent-random bug): `"axis"`, `"flank"`,
  `"axis+N"`, `"axis-N"`. Every archetype's literal int `dir` is converted.

### 3.3 Engine changes (all in `HexGridManager.Spawns.cs` unless noted)

| Site | Change |
|---|---|
| `DetermineLayoutAnchors` | project tiles onto the axis direction (world XZ of `HexDirs[axis]`); anchors at min+f·span along it through the centroid. Siege override unchanged. |
| `GenerateSpawnPlan` | one zone per spawn target; `requiredSlots` split ceil across a side's targets; zone `Anchor` = the found spawn anchor. |
| `FindSpawnAnchor` | takes the target coord and the other side's targets; candidates within 3 of the target that are *closer to it than to any opposing target* (replaces the X-half filter; identical result for the default line). |
| `EnsureConnectivityBetweenSpawns` | every player zone anchor ↔ every enemy zone anchor. |
| `ClaimNextSpawnSlot` | unchanged (player side has one zone in every authored deployment). |
| `CombatManager.SpawnAndPlaceEnemies` | with >1 enemy zone, interleave zones (each sorted by distance to the player centroid) instead of one global sort, so a pincer actually splits. |
| `HexGridManager.Tactics.ComputeTacticalMetrics` | union tiles across zones per side. |
| `Objectives.EnsureObjectiveZone` | `zoneAnchor` falls through to `grid.ResolveRecipeCoord(token)` for any token that is not `gate`/`center`/`player_spawn`. |
| `Recipes.ResolveDir` | string tokens above. |
| `MapRecipe.cs` | `DeploymentSpec` (+ list on `MapRecipe`); `HexGridManager.ForcedDeploymentId` for the debug launcher. |

### 3.4 Guarantee

Existing: `EnsureReservedTilesArePlayable`, `EnsureConnectivityBetweenSpawns` (carves),
`EnforceHazardCap`, zone-shortfall widening at spawn. NEW: after the spawn plan, if any
zone holds fewer than its required slots, or two targets resolved to the same anchor,
log `[Deploy] guarantee failed` and regenerate once with a new seed and the recipe's
first deployment (the plain line). One retry, not three: the line deployment is the
already-shipped path and cannot fail worse than today.

---

## 4. V4 — Objective distribution (ruling 4)

`objective_pools.<tier>` in `battlefield_rotation.json` (global) and
`battlefields.objectives.<tier>` in a region (supplement). Entry = an `ObjectiveData`
plus `weight`. Applied at `ConfigureAndGenerateMap` only when `def.Objective` is null
(authored objectives always win) and validated through the same loud path as
`ApplyObjectiveAndWaves` (unknown/unimplemented kinds are logged and skipped). Picked
before headcount sizing so a rolled `protect` still claims its ward slot.

Global defaults (v1): skirmish annihilate 8 / survive 2 (4 rounds); battle annihilate
5 / hold_zone 2 (5 rounds, `midpoint`, r2) / survive 2 (6) / protect 1
(`anchor_moment`, the debug ward, until a field ward is authored); siege annihilate
4 / hold_zone 3 (6, `midpoint`) / protect 2; ambush survive 3 (5) / annihilate 3.

Zone objectives site on `midpoint` by default so they land on the archetype's feature
(the stage, the room, the ford), whichever axis was rolled.

---

## 5. Acceptance

1. Same seed + a recipe with no `deployments` block (or the enum path / a siege
   recipe) ⇒ identical anchors and zones to `069ddef`. Every shipped recipe now
   carries the block, so this is exercised by temporarily deleting it from one.
2. `bf_courtyard` with `hold` ⇒ enemies start inside the ring; `[Tactics]` visibility
   drops below the line value.
3. `bf_warren` with axis 3 ⇒ bands mirror (player enters from the east); lanes open.
4. Ten Grassland battle fights in a row never show the same recipe twice running.
5. Every recipe validates against `Schemas/map.schema.json` (updated for
   `deployments` and string `dir`).
6. No recipe contains a `cover_line` at both `axis:-N` and `axis:N`.

## 6. Out of scope

Reinforcement-edge arrivals, player-verb interactables, mid-fight objective change
(the §5 "then new content" list). City sieges keep their compiler-authored anchors.
