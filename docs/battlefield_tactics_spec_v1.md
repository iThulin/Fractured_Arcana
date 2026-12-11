# Battlefield Tactics Spec — E-track, v1

**Status:** DRAFT for ruling — becomes CANONICAL on user sign-off.
**Date:** 2026-08-06. Companion to `docs/combat_objectives_spec_v1.md` (O-track;
this spec's map events ride its round boundary) and
`docs/tile_interaction_spec_v1.md` (motion physics; this spec builds the arenas
that physics needs). Grounded in files staged from the live working copy this
session: `HexGridManager.Generation.cs` / `.Features.cs` / `.Recipes.cs`,
`TargetSelectors.cs`, `TileData.cs`, and the live recipes in `Data/Maps/`.
Every "exists" claim below was verified in those files; every NEW item is
labeled.

**Scope ruling:** this spec covers combat-map tactics only — LoS enforcement,
battlefield recipes, neutral map objects, and round-boundary map events. City
*interiors* (wall-edge occlusion, doors, roof peeling) are explicitly Phase G/H
per the O-track's out-of-scope list; §5's Courtyard/Bastion archetypes are the
deliberate 70%-of-urban-at-5%-cost stand-in. Overworld terrain is untouched.

---

## 0. Diagnosis (why fights feel like open fields)

1. **LoS is decorative.** `SelectUnitTarget` stores `los` and never checks it
   (TargetSelectors.cs:120 — "plumbed through but not yet enforced").
   Obstacles set `BlocksLineOfSight` at generation; nothing reads it.
2. **Recipes are biomes, not battlefields.** Live recipes place features
   `"at": "random"`; corridors and kill zones require anchor-relative
   composition. The anchor plumbing exists (`from`/`to`,
   `player_anchor`/`enemy_anchor` coord tokens) and is barely used.
3. **Nothing is interactive.** Obstacles have no HP and answer no card verb.
4. **Nothing changes mid-fight.** All terrain state is written once at gen.
5. **Maps and encounters are chosen independently**, so layouts never meet the
   enemy compositions that would exploit them.

Fixes are E1–E5 below, in leverage order. E1 upgrades every map already
shipped; E2 is pure data authorship; E3–E4 are small engine; E5 is pairing.

---

## 1. E1 — Line-of-Sight Enforcement

### 1.1 The check

`HexGridManager.HasLineOfSight(Vector2I a, Vector2I b)`:

- Standard cube-lerp hex line walk from `a` to `b` (sample at N = distance
  steps, cube-round each sample). On exact edge ties, sample both candidate
  tiles and take the *permissive* result — corner-peeking resolves in the
  shooter's favor, which keeps cover readable rather than pixel-perfect.
- An **intermediate** tile (endpoints excluded) blocks when:
  - `BlocksLineOfSight == true` (obstacles, walls), **or**
  - `Height >= max(heightA, heightB) + 2` (a ridge two steps above both ends
    blocks; one step does not — units see over single terraces).
- Units do NOT block LoS in v1 (soft cover is a later ruling; hex games that
  make bodies block LoS pay a large readability tax — see §9.4).

### 1.2 Enforcement points

| Site | Change |
|---|---|
| `SelectUnitTarget` | When `los == true`, filter candidates through `HasLineOfSight(caster, candidate)`. |
| `SelectLineTarget` | Truncate the projected line at the first `BlocksLineOfSight` tile — beams stop at walls. |
| `SelectConeTarget` | Per-tile LoS check from apex; tiles behind blockers drop out (shadow-casting by brute force — cones are ≤ ~12 tiles, cost is nil). |
| `aoe` / `ring` | Unchanged in v1 — blasts curve around cover (they're *area* magic; this is also the AoE niche vs aimed shots, and it gives cover-heavy maps a counterplay card class). |
| Aim preview | Untargetable units render dimmed with a struck-line glyph on the blocker tile, reusing the movement-zone highlight compositor. The player must SEE why a shot is illegal. |
| Enemy AI | `EnemyIntents` ranged planners must run the same check when choosing targets/positions, else cover only punishes the player. A ranged enemy with no LoS repositions along its move budget toward the nearest tile with LoS (greedy, not optimal — fine). |

### 1.3 Card data audit

Every card JSON currently carrying `"los": true` was authored while the flag
was inert. Before E1 ships, run a one-time audit pass: melee-range and
"psychic" style effects (Named, geas, foretell family) should flip to
`"los": false` deliberately, not by accident of the old default. One
spreadsheet hour, prevents a dozen "my card stopped working" reports.

---

## 2. E2 — Recipe Doctrine & New Vocabulary

### 2.1 Authoring doctrine (design law for all archetypes)

1. **Skeleton = thesis.** The skeleton phase states the map's tactical
   argument (the wall, the bridge, the ridge). Accent phase decorates; it
   never introduces load-bearing geometry. A reader should reconstruct the
   map's point from skeleton ops alone.
2. **Walls first, doors second.** Every impassable feature is followed by
   explicit crossings (`carve_lane` / gap params). Never rely on erosion or
   luck for connectivity; never let a generic post-pass lane erase the wall
   (the current chokepoint layout's crossing discipline, promoted to law).
3. **Anchor-relative or literal — never `"at": "random"` for skeleton ops.**
   Random placement is legal only in accent phase.
4. **Guarantee pass.** After generation, assert: player anchor → enemy anchor
   path exists; every spawn tile reachable; hazard tiles < 35% of walkable.
   On failure, regenerate with a new seed (log it); after 3 failures, fall
   back to the enum layout path. Cheap insurance against recipe typos.
5. **Density knobs stay live.** Archetypes must respect the difficulty-tier
   density system from run_structure_v2 (sparse/standard/dense) by scaling
   their accent counts, not their skeletons.

### 2.2 New dispatch entries — builders already exist (trivial)

| NEW op | Backing builder (verified live) | Params |
|---|---|---|
| `obstacle_band` | `PaintObstacleBand(start, dir, length, kind, chance)` | `at`, `dir` (0–5), `length`, `kind` ("rock"/"crystal"/"wall"), `chance` |
| `height_ridge` | `PaintHeightRidge(start, dir, length, height)` | `at`, `dir`, `length`, `height` |
| `ring` | `PaintRingFeature(center, radius, apply)` | `at`, `radius`, `terrain` or `element` or `obstacle_kind` |
| `filled_radius` | `PaintFilledRadius(center, radius, apply)` | same appliers as `ring` |

### 2.3 New coord tokens (small additions to `ResolveCoord`)

| NEW token | Meaning |
|---|---|
| `"midpoint"` | midpoint of player/enemy anchors (the contested ground — most skeletons want this) |
| `"axis:N"` | midpoint shifted N tiles along the player→enemy axis (negative = toward player) |
| `"flank:N"` / `"flank:-N"` | midpoint shifted N tiles perpendicular to the axis (left/right lanes) |

Three tokens make every archetype below expressible; resist adding more until
an authored recipe genuinely cannot say what it means.

### 2.4 New op: `map_object` (spawns §3 objects; E3)

```json
{ "feature": "map_object", "phase": "accent", "at": "flank:2", "kind": "ember_brazier", "count": 1 }
```

---

## 3. E3 — Neutral Map Objects

### 3.1 Contract

Map objects are **units**, not tiles — riding the `stone_pillar` /
`SpawnRegistryUnit` precedent (blocker-as-unit, already event-wired; the
`deathburst` path proves on-death effects work through it). New flag
`Unit.IsMapObject` (beside `IsSpirit`/`IsObjectiveWard`):

- TeamId: new constant `TeamId = 2` ("field"). Excluded from *both* win/loss
  scans (one-line amendments beside the O-track's ward exclusion), from the
  unit bar, from selection, and from enemy targeting *unless* an object is
  flagged `Provokes` (none in v1).
- 0 speed, 0 AP, no intents. Takes damage from both sides. Pushable when
  flagged `Pushable` (PushEffect already resolves any unit; a pushed object
  triggers tile entry like anything else — glyphs, fire, slides all apply,
  which is exactly the fun).
- Blocks movement (occupies its tile) and, when flagged, sets
  `BlocksLineOfSight` on its tile while alive (cleared on death — LoS cover
  you can *demolish* is the whole point of pairing E1 with E3).
- On-death effect: a registered effect key run via the deathburst mechanism.

### 3.2 v1 roster (six objects; stats assume the 20-HP wizard economy)

| Object | HP | Flags | On death / interaction | Tactical role |
|---|---|---|---|---|
| **Cracked Pillar** | 8 | blocks LoS | becomes rubble (difficult terrain) | Demolishable cover — the E1×E3 teach |
| **Resonant Crystal** | 6 | blocks LoS | 4 damage to all units within 1 | Cover that punishes hiding behind it; shoot-the-barrel |
| **Ember Brazier** | 5 | pushable | on death OR on being pushed: imbue its tile + adjacent tile in push direction with Fire | Displacement writes fire — feeds tile_interaction verbs |
| **Boulder** | 12 | pushable, blocks LoS | none (it's a rock) | Mobile wall; shove it into a lane to *make* a chokepoint mid-fight |
| **Ward Stone** | 10 | — | while alive: allies within 2 of it gain +1 armor at round start (either side's "allies" — it's neutral ground worth holding) | Positional objective without the O-track |
| **Powder Cask** (siege/Tinker regions) | 3 | pushable | 6 damage within 1, creates rubble | The loud one; rare, telegraphed by art |

Authoring rule: objects appear 0–3 per map, always in accent phase, never
inside spawn zones. Every object must answer at least one of the two universal
verbs (damage / push) — anything that only sits there is scenery and belongs
in the props system instead.

---

## 4. E4 — Map Events (the battlefield changes)

### 4.1 Schema and rail

`MapEventDef` list on `MapRecipe` **and** on `EncounterDefinition` (encounter
wins on conflict; both lists run if both present — recipe events are the
venue's, encounter events are the script's):

```json
"map_events": [
  { "round": 3, "kind": "advance_hazard_ring", "from_edge": true, "steps": 1,
    "element": "fire", "announce": "The lava rises.", "repeat_every": 2 },
  { "round": 4, "kind": "collapse_tiles", "at": "midpoint", "radius": 1,
    "into": "water", "telegraph": 1, "announce": "The span gives way." }
]
```

Execution: a new step **0** in the O-track's
`EvaluateObjectiveRoundBoundary()` — map events resolve *before* breach
checks and wave spawns, so waves arrive onto updated terrain and zones are
evaluated against reality. Announced through the same banner + log idiom as
waves. Events also emit to the enemy-intel deployment panel ("The lava will
rise — round 3, 5, 7…") exactly like the reinforcement rows.

**The telegraph law:** any event that makes tiles lethal or impassable MUST
mark the affected tiles one full round ahead (`telegraph: 1` default,
enforced — loader rejects 0 for destructive kinds). Marked tiles reuse the
objective-zone highlight channel with a distinct pulse. The plan-then-execute
enemy AI already taught players "telegraphs are promises"; map events join
that grammar. Enemy pathing treats telegraphed tiles as hazard-cost (§6).

### 4.2 Event kinds (v1)

| Kind | Params | Effect at boundary |
|---|---|---|
| `advance_hazard_ring` | `element`, `steps`, `from_edge` \| `at`, `repeat_every` | Outermost non-hazard ring (or ring around `at`) becomes imbued hazard. The closing-walls pressure that makes camping impossible. |
| `spread_element` | `element`, `per_patch` (default 1) | Each contiguous patch of that element grows by N adjacent tiles (deterministic: lowest-index candidate — no RNG at the boundary, savegames and replays stay honest). |
| `collapse_tiles` | `at`, `radius`, `into` ("water"/"rubble"/"chasm"→IsBlocked), `telegraph` | Tiles convert; occupants at resolution: forced-moved 1 to nearest legal tile (a §tile-spec Forced move — slides/fire/glyphs apply), then take 3. |
| `raise_tiles` / `lower_tiles` | `at`, `radius`, `delta`, `telegraph` | Height change; re-runs the height-blocking recompute. Bridges rise, ramps fall. |
| `imbue_patch` | `element`, `at`, `radius` | One-shot element write (the scripted version of a weather strike). |
| `weather_tick` | `weather` ("storm"/"rain"/"snow") | Implements run_structure_v2's combat-weather lines on this rail: storm = lightning strike (3 dmg) on a *telegraphed* random open tile — chosen and marked one round early; rain = each water patch +1 tile; snow = ice move-cost tick. Weather stops being a spec paragraph and becomes three event entries. |
| `spawn_object` | `kind`, `at` | Drops a §3 object mid-fight ("the ceiling drops a boulder"). |

All boundary RNG derives from the combat seed + round number — same seed,
same fight, every time.

---

## 5. Archetype Library

Ten battlefields. Each entry: thesis (the question the map asks), the
skeleton in ops, encounter pairing (E5), and region skins. Full JSON for the
first five; compact spec for the rest (same op vocabulary, no new tech).
Ops/params marked ✳ use §2.2–2.4 NEW vocabulary; everything else runs on the
live dispatch today. All shapes sized inside the current hexagon-r5 / blob
9×8 envelope.

### 5.1 The Causeway — full JSON

**Thesis:** one narrow span over water; every push is a threat, every tile of
the bridge is contested.
**Asks:** do you force the crossing, hold your side, or fight for the side
island? Pushes toward the edges are lethal tempo (water is impassable →
collisions; see §9.1 open ruling on drowning).
**Pairing:** 2 bruisers + 1 shover elite; or ranged enemies holding the far
bank. **Events:** `collapse_tiles` center span round 5 (the escalation clock).
**Skins:** Coastal Shallows (water), Volcanic Scar (lava instead of water —
same recipe, palette + element swap), Frost Steppe (ice span: slides!).

```json
{
  "id": "bf_causeway",
  "display_name": "The Causeway",
  "shape": { "type": "blob", "width": 10, "height": 8, "radius": 5, "erosion": 0.25 },
  "base_terrain": {
    "elevation_frequency": 0.12, "moisture_frequency": 0.1, "detail_weight": 0.18,
    "max_height_step": 2, "min_height_step": -1,
    "palette": [ { "terrain": "water", "max_elevation": 0.45 }, { "terrain": "grass" } ]
  },
  "features": [
    { "feature": "carve_lane", "phase": "skeleton", "from": "player_anchor", "to": "enemy_anchor", "width": 1 },
    { "feature": "clearing",   "phase": "skeleton", "at": "player_anchor", "radius": 2 },
    { "feature": "clearing",   "phase": "skeleton", "at": "enemy_anchor",  "radius": 2 },
    { "feature": "patch",      "phase": "skeleton", "at": "flank:3",  "terrain": "grass", "radius": 2 },
    { "feature": "carve_lane", "phase": "skeleton", "from": "flank:3", "to": "midpoint", "width": 0 },
    { "feature": "map_object", "phase": "accent", "at": "flank:3", "kind": "ward_stone", "count": 1 },
    { "feature": "scatter_copses", "phase": "accent", "count": [1, 2], "radius": 1 }
  ],
  "map_events": [
    { "round": 5, "kind": "collapse_tiles", "at": "midpoint", "radius": 1,
      "into": "water", "telegraph": 1, "announce": "The old span gives way." }
  ]
}
```
*(`flank:N`, `map_object`, `map_events` are ✳; everything else runs today.
The water palette + lane skeleton alone — three ops — is testable
immediately.)*

### 5.2 The Cauldron — full JSON

**Thesis:** safe center, burning rim, and the rim is where the flanks are.
**Asks:** fight compact in the bowl, or eat fire ticks to flank? Pull effects
drag enemies through the ring; the ring feeds every fire-payoff card.
**Pairing:** pack encounter (5–6 weak bodies) — the sweep-shapes showcase.
**Events:** `advance_hazard_ring` every 3 rounds — the bowl shrinks.
**Skins:** Volcanic Scar (fire), Frost (frost ring: slide-rim billiards),
Storm (the conduction pit).

```json
{
  "id": "bf_cauldron",
  "display_name": "The Cauldron",
  "shape": { "type": "hexagon", "radius": 5 },
  "base_terrain": {
    "elevation_frequency": 0.1, "moisture_frequency": 0.08, "detail_weight": 0.2,
    "max_height_step": 3, "min_height_step": -2,
    "palette": [ { "terrain": "stone", "min_elevation": 0.7 }, { "terrain": "grass" } ]
  },
  "features": [
    { "feature": "height_basin", "phase": "skeleton", "at": "midpoint", "radius": 3, "depth": 2 },
    { "feature": "ring",   "phase": "skeleton", "at": "midpoint", "radius": 4, "element": "fire" },
    { "feature": "carve_lane", "phase": "skeleton", "from": "player_anchor", "to": "midpoint", "width": 1 },
    { "feature": "carve_lane", "phase": "skeleton", "from": "enemy_anchor",  "to": "midpoint", "width": 1 },
    { "feature": "clearing", "phase": "accent", "at": "midpoint", "radius": 2 },
    { "feature": "map_object", "phase": "accent", "at": "axis:1", "kind": "ember_brazier", "count": 1 }
  ],
  "map_events": [
    { "round": 3, "kind": "advance_hazard_ring", "at": "midpoint", "element": "fire",
      "steps": 1, "repeat_every": 3, "telegraph": 1, "announce": "The burn creeps inward." }
  ]
}
```

### 5.3 The Terraces — full JSON

**Thesis:** the enemy holds high ground in steps; each terrace is a mini-siege.
**Asks:** ranged duel uphill (LoS over single steps works — §1.1), or spend
moves to climb and brawl? `raise_terrain`/fall-damage cards spike here.
**Pairing:** ranged enemies + one melee counter-charger on the middle terrace.
**Skins:** Highland Crags, Sunbaked Barrens.

```json
{
  "id": "bf_terraces",
  "display_name": "The Terraces",
  "shape": { "type": "rectangle", "width": 10, "height": 8 },
  "base_terrain": {
    "elevation_frequency": 0.1, "moisture_frequency": 0.06, "detail_weight": 0.15,
    "max_height_step": 4, "min_height_step": 0,
    "palette": [ { "terrain": "stone", "min_elevation": 0.55 }, { "terrain": "grass" } ]
  },
  "features": [
    { "feature": "height_ridge", "phase": "skeleton", "at": "axis:0",  "dir": 5, "length": 7, "height": 1 },
    { "feature": "height_ridge", "phase": "skeleton", "at": "axis:2",  "dir": 5, "length": 7, "height": 2 },
    { "feature": "height_ridge", "phase": "skeleton", "at": "axis:4",  "dir": 5, "length": 7, "height": 3 },
    { "feature": "carve_lane", "phase": "skeleton", "from": "player_anchor", "to": "enemy_anchor", "width": 0 },
    { "feature": "carve_lane", "phase": "skeleton", "from": "flank:-3", "to": "enemy_anchor", "width": 0 },
    { "feature": "obstacle_cluster", "phase": "accent", "at": "axis:3", "kind": "rock", "size": 2 },
    { "feature": "map_object", "phase": "accent", "at": "axis:2", "kind": "boulder", "count": 1 }
  ]
}
```
*(Boulder on the middle terrace: shove it downhill into the ramp lane and the
enemy's counter-charge route closes. `height_ridge` is ✳.)*

### 5.4 The Warren — full JSON

**Thesis:** a maze of rock; nobody gets a clean shot until someone commits.
**Asks:** which lane do you take, and can you re-form when packs pour through
both? The LoS-enforcement showcase; AoE-around-corners becomes premium.
**Pairing:** pack encounter, melee-heavy; one Resonant Crystal per lane mouth.
**Skins:** Overgrown Ruins, Heathland (crystal kind on Arcane maps).

```json
{
  "id": "bf_warren",
  "display_name": "The Warren",
  "shape": { "type": "blob", "width": 9, "height": 8, "radius": 5, "erosion": 0.2 },
  "base_terrain": {
    "elevation_frequency": 0.14, "moisture_frequency": 0.1, "detail_weight": 0.2,
    "max_height_step": 2, "min_height_step": -1,
    "palette": [ { "terrain": "stone", "min_elevation": 0.6 }, { "terrain": "grass" } ]
  },
  "features": [
    { "feature": "obstacle_band", "phase": "skeleton", "at": "axis:-1", "dir": 5, "length": 5, "kind": "rock", "chance": 0.85 },
    { "feature": "obstacle_band", "phase": "skeleton", "at": "axis:1",  "dir": 2, "length": 5, "kind": "rock", "chance": 0.85 },
    { "feature": "obstacle_band", "phase": "skeleton", "at": "flank:2", "dir": 0, "length": 4, "kind": "rock", "chance": 0.8 },
    { "feature": "carve_lane", "phase": "skeleton", "from": "player_anchor", "to": "enemy_anchor", "width": 0 },
    { "feature": "carve_lane", "phase": "skeleton", "from": "flank:-3", "to": "flank:3", "width": 0 },
    { "feature": "map_object", "phase": "accent", "at": "axis:-1", "kind": "resonant_crystal", "count": 1 },
    { "feature": "map_object", "phase": "accent", "at": "axis:1",  "kind": "resonant_crystal", "count": 1 },
    { "feature": "scatter_copses", "phase": "accent", "count": [1, 2], "radius": 1 }
  ]
}
```

### 5.5 The Courtyard — full JSON

**Thesis:** a ruined room at the midpoint with two doors — whoever owns the
room owns the fight. The urban stand-in until Phase G/H interiors.
**Asks:** breach which door? Hold the room or bait them in? Cracked Pillars
mean the walls themselves are a resource — demolish a third door.
**Pairing:** protect/hold_zone objectives (O-track) site their zone on the
room; the warfront defense mission wants exactly this map.
**Skins:** Overgrown Ruins, Sunbaked Barrens ("the fallen watchpost").

```json
{
  "id": "bf_courtyard",
  "display_name": "The Courtyard",
  "shape": { "type": "hexagon", "radius": 5 },
  "base_terrain": {
    "elevation_frequency": 0.1, "moisture_frequency": 0.08, "detail_weight": 0.18,
    "max_height_step": 2, "min_height_step": -1,
    "palette": [ { "terrain": "grass" } ]
  },
  "features": [
    { "feature": "ring", "phase": "skeleton", "at": "midpoint", "radius": 2, "obstacle_kind": "wall" },
    { "feature": "carve_lane", "phase": "skeleton", "from": "player_anchor", "to": "midpoint", "width": 0 },
    { "feature": "carve_lane", "phase": "skeleton", "from": "enemy_anchor",  "to": "midpoint", "width": 0 },
    { "feature": "clearing", "phase": "skeleton", "at": "midpoint", "radius": 1 },
    { "feature": "map_object", "phase": "accent", "at": "flank:2",  "kind": "cracked_pillar", "count": 1 },
    { "feature": "map_object", "phase": "accent", "at": "flank:-2", "kind": "cracked_pillar", "count": 1 },
    { "feature": "obstacle_cluster", "phase": "accent", "at": "random", "kind": "rock", "size": 2, "chance": 0.6 }
  ]
}
```
*(`ring` with `obstacle_kind` is the ✳ ring op writing obstacles instead of
terrain — the wall segments set `BlocksLineOfSight`, so the room is dark from
outside once E1 lands. The two `carve_lane` calls punch the doors through the
ring — walls first, doors second.)*

### 5.6–5.10 Compact specs

| # | Archetype | Thesis / skeleton | Pairing & notes |
|---|---|---|---|
| 5.6 | **The Spine** | One `height_ridge` (height 2, length 8) down the player→enemy axis, crevices on both flanks (existing op), one lane over the crest and one around each end. Whoever crests it sees everything (single-step sight rule); whoever's below sees nothing. | Ranged duels; shover elites love the crevice edges. Skins: Highland Crags, Frost Steppe. |
| 5.7 | **The Ford** | `river` crossing the axis perpendicular (existing op, `from: "flank:4"` ✳ token), two crossings: one `carve_lane` ford (width 1) + one narrow `carve_lane` at the far flank. Water channels all movement into two gates. | Battle-tier 3–5 enemies split across both fords; rain `weather_tick` widens the river — the map *closes* over time. Skins: River Valley, Wetlands, Marsh Flats. |
| 5.8 | **The Kiln** | Corridor brawl: two parallel `obstacle_band` walls (length 6) one tile off the axis on each side, fire `element_patch` r1 at `axis:-1` and `axis:2` inside the corridor, no flank lanes at all. The anti-Warren: one lane, hazard-timed. | 2 bruisers + support caster behind them; Chronomancer reactions and push-throughs shine. The tile-spec Flashover benchmark map. Skins: Volcanic Scar, Sunbaked Barrens. |
| 5.9 | **The Shattered Grove** | Pure scattered cover, zero height: `scatter_copses` count 4–5 (skeleton, for once — the copses ARE the thesis) + 2 `obstacle_cluster` crystal + 1 `clearing` at midpoint. LoS chess on flat ground; the clearing is the only place a long shot exists. | Ranged-vs-ranged; Resonant Crystals as the only hard cover — demolishing cover is the win condition. Skins: Verdant Woods, Arcane Meadow. |
| 5.10 | **The Amphitheater** | Inverse Cauldron: `filled_radius` r2 height +2 at midpoint (the stage), `height_basin` surrounding, enemies spawn on the rim — `ring` r4 with `height` +1 ✳ variant. Player fights uphill to a stage the enemy rains from, or forces them down with pulls. | Boss/siege tier; hold_zone objective on the stage is the natural composition. Skins: Arcane Meadow ("the ritual circle"), Highland Crags. |

### 5.11 Rotation rule

Archetypes enter the encounter tables replacing the bare biome recipes
gradually: each region keeps its biome recipe for skirmish tier (open-ish
fights stay in the mix on purpose — contrast is what makes the Warren feel
claustrophobic) and draws battle/siege/boss tiers from 2–3 archetypes skinned
to the region. Ten archetypes × region skins ≈ 25+ distinct battlefields from
one authoring pass.

---

## 6. E-track AI Requirements (minimum honest set)

1. **LoS parity** (ships inside E1 — §1.2, non-negotiable).
2. **Hazard-aware pathing:** hazard and telegraphed-event tiles cost +3 to
   enemy pathfinding. Enemies walk around fire unless the detour is worse
   than the burn. One constant in the path cost function.
3. **High-ground preference:** ranged planners add a small score bonus for
   tiles with height ≥ target's height +1 within move budget. (The Terraces
   and Spine need defenders that actually *hold* the high ground.)
4. **One shover per bestiary tier** (shared requirement with
   tile_interaction_spec §7): the map archetypes triple the value of enemy
   displacement — a gust elite on the Causeway is a boss-tier memory on a
   battle-tier budget.

Deliberately absent: enemies exploiting map objects (shooting Powder Casks,
shoving braziers). Author it per-elite later if playtests want it; generic
object-savvy AI is a rabbit hole.

---

## 7. E5 — Encounter Pairing

`EncounterPoolLoader` entries gain one optional key:

```json
{ "name": "warren_pack", "map_recipe": "bf_warren",
  "enemies": [ { "archetype": "feral_wolf" }, { "archetype": "feral_wolf" },
               { "archetype": "feral_wolf" }, { "archetype": "boar_charger" },
               { "archetype": "pack_caller" } ] }
```

Absent → region default (today's behavior). `ConfigureAndGenerateMap` already
receives the encounter context (O-track §3.1 touches the same seam) — setting
`MapRecipeId` from it is one line. Authoring rule: every archetype ships with
at least one paired encounter that *demonstrates its thesis*, or it doesn't
ship — a map nobody exploits is set dressing.

---

## 8. Implementation Order

Same discipline as the O-track: every step compiles and ends in a played
fight; nothing lands mid-refactor. E1/E2 have no O-track dependency; E4
depends on the O-track's boundary hook (O1) being merged.

| Step | Contents | Ends runnable as |
|---|---|---|
| **E1** | `HasLineOfSight`, four enforcement sites, aim-preview dimming, enemy ranged parity, card `los` audit | Cover works on every existing map |
| **E2** | 4 dispatch lines + 3 coord tokens; author 5.1–5.5 full archetypes + guarantee pass; wire `map_recipe` pairing (E5 is one line — fold it in) | Five battlefields with paired encounters in rotation |
| **E3** | `IsMapObject` contract + 6-object roster + `map_object` op | Demolishable cover, braziers, boulders live |
| **E4** | `MapEventDef` + step-0 boundary hook + 7 event kinds + telegraph rendering + intel rows; weather as events | Causeway collapse, Cauldron ring, storm strikes |
| **E6** | Author 5.6–5.10 + region skins + rotation tables | Full library |

E1 before E2: the Warren and Courtyard are pointless while shots ignore
walls. E2 before E3: objects want tactically-shaped maps to matter in.
Suggested milestone pairing with the O-track: O1–O3 (finale-blocking) →
E1–E2 → O4 + E3 → E4 → E6.

---

## 9. Open Rulings for Magos

1. **Water and pushes.** v1: water is impassable, so pushes toward it stop
   with collision damage (wall behavior). Alternative: forced entry into
   water = unit is swept to nearest shore tile + 4 damage + loses remaining
   AP ("dunked"). Dunking is more fun and more fluid (recommendation:
   **dunk**, as an H1-era rule once the tile-entry event exists — it's
   literally an element verb for Water, resolving that enum question).
2. **Height-LoS formula.** §1.1 uses "+2 over both endpoints blocks."
   Alternative: strict Wesnoth-style highest-intermediate-blocks. The +2 rule
   keeps single terraces shootable, which the Terraces archetype wants.
   Confirm or tighten after one playtest on 5.3.
3. **Does AoE really ignore LoS?** §1.2 says yes (v1). If playtests show
   cover feels bypassable, the middle ground is: `aoe` requires LoS to the
   *center* tile only.
4. **Units as soft cover** — parked entirely (v2 question, big readability
   cost).
5. **Guarantee-pass hazard ceiling** — 35% of walkable is a guess; tune.
6. **Object HP numbers** — set against the 20-HP wizard economy on paper;
   first playtest will move them.
