# Session log — Battlefield variety v1 (cover identity, rotation, deployments, objectives)

Date: 2026-09-15
Spec: `docs/battlefield_variety_spec_v1.md` (ruled this session, all four points).
Base: `069ddef` (origin/main, 2026-09-14). Delivered as a two-commit patch series
(`patches/0001-*.patch`, `patches/0002-*.patch`), a combined diff, and a zip of the
53 changed files. Both apply cleanly to a fresh clone of main (`git apply --check`,
`git am` verified).

## Diagnosis (counted on the live tree)
- 259 compositions / 15 regions: 0 `map_recipe`, 1 `objective`, 2 `waves`.
- `terrain_map.json` is 1:1; Spine, Ford, Kiln, Grove, Amphitheater unreachable in play.
- Anchors fixed at 12%/88% of world X on every map (Spawns.cs:60–61).
- The 09-14 cover pass stamped the same `cover_line` pair at `axis:±2` on all 24 recipes.
- Two latent bugs: `ResolveDir` accepted `Variant.Type.Int` only, but Godot.Json
  delivers numbers as Float, so every literal `"dir": N` in a recipe was random; string
  dirs (`"flank"` in bf_courtyard, `"axis"` in frost_steppe) were random too.

## V1 — cover identity (data)
- All 24 recipes: the mirrored pair removed; one authored cover feature per map
  (table in spec §1.1). Courtyard, Kiln, Warren, Verdant Woods carry none.
- Literal int `dir` → axis-relative tokens (`axis`, `flank`, `axis±N`) in kiln,
  spine, terraces, warren, highland_crags.

## V2 — rotation (engine + data)
- NEW `Scripts/Systems/Combat/Encounters/BattlefieldRoster.cs`: weighted per-tier
  pools from NEW `Data/Encounters/battlefield_rotation.json` (tier → terrain →
  entries; `*` = any terrain) unioned with each region's NEW `battlefields` block;
  recent-history window (2); falls back to `TerrainRecipeMap`. E5 `map_recipe` still
  wins outright. Archmage fights rotate too (resolve is on the combat side).
- `CombatManager.ConfigureAndGenerateMap`: resolve via the roster; record the fight
  after `GenerateMap()`; debug launches bypass history.
- 15 region files gained a `battlefields` block (appended as text, tabs preserved).
  Verified: every tier × terrain in every region yields a non-empty pool.

## V3 — deployments (engine + data)
- `MapRecipe.cs`: `DeploymentSpec` (`id`, `weight`, `axis`, `layout`, `player_at`,
  `enemy_at`), `MapRecipe.Deployments`.
- `HexGridManager.Spawns.cs`: `ResolveDeployment` (roll/force, midpoint-clear filter,
  avoid-last filter, axis roll); `DetermineLayoutAnchorsOnAxis` (anchors on a TRUE hex
  direction through the centroid — note this is 30° off the legacy X line, by design);
  `BuildSpawnPlanFor` (one zone per target, slots split ceil); `FindSpawnAnchor` /
  `GetSideCandidates` take the target + opposing targets (closer-to-own-target rule
  replaces the X-half filter ONLY on the deployment path); guarantee fallback to the
  line plan on the same skeleton; connectivity for every extra zone.
- `HexGridManager.cs`: `ResolveDeployment()` before `DetermineLayoutAnchors()`.
- `HexGridManager.Recipes.cs`: `_layoutAxis` backs `AxisShift` / `FlankDirection`;
  `TryRelativeDir`; `ResolveDir` accepts Float and string tokens.
- `HexGridManager.Tactics.cs`: zones unioned per side.
- `CombatManager.SpawnAndPlaceEnemies`: interleaves enemy zones when >1.
- `CombatManager.Objectives.EnsureObjectiveZone`: any recipe coord token as
  `zoneAnchor`; `""`/`player_spawn` explicit.
- Debug: `PlayerSession.DebugDeploymentId`, launcher "Force deployment:" dropdown.
- Schema: `deployments` + string `dir`. All 24 recipes validate.
- Data: every recipe carries `deployments`. Archetypes: line + a thesis variant
  (room_held, both_doors, both_lanes, crest_held, top_held, far_bank,
  contested_crossing, trapped, from_the_trees, stage_held, on_stage, in_the_cauldron).
  Wilderness: line + close (0.22/0.78). Rectangles restrict axes (`[0,3]` archetypes,
  `[0,1,3,4]` wilderness).

## V4 — objectives (engine + data)
- `EncounterPoolLoader.BuildObjective` extracted (public) from `ApplyObjectiveAndWaves`;
  NEW load-time rejection of `protect` with no `wardUnitId` (was a runtime error).
- `BattlefieldRoster.RollObjective` for compositions with no authored objective,
  applied FIRST in `ConfigureAndGenerateMap` (before headcount) and skipped on debug
  launches. Global weights per spec §4 (`anchor_moment` is the only ward-role unit).
- `hold_zone` on `midpoint` sets `grid.KeepMidpointClearOfEnemies` so
  `room_held`/`stage_held`/`crest_held` cannot roll under it (they would start breached).

## Verification done here
- JSON: all recipes valid against the updated schema; rotation table and 15 region
  blocks parse; every recipe id referenced exists; every objective entry has the
  fields its kind needs.
- Anchor geometry simulated in Python for rect 10×8, rect 11×9, hex r5 on all six axes
  (anchor distance, midpoint, flank:3/4 and axis:4 on-map).
- Brace/paren balance clean on all 12 touched .cs files; symbol audit: every new
  symbol defined, no stale call sites of the old `FindSpawnAnchor(side)` /
  `GetSideCandidates(side)` signatures.
- `dotnet build` could not run in this sandbox (no SDK, nuget blocked); Magos ran the
  Godot build on his machine afterwards: clean.

## Outcome (2026-09-15, later the same day)
Applied directly to the working copy at `~/Development/Fractured_Arcana` via the
device bridge (`git apply`, 53 files checksum-verified against the build here; tree was
clean at `069ddef` beforehand). Magos rebuilt in Godot: **build clean, all six playtest
checks below pass.** Not committed by Claude; the changes sit as pending modifications.

## Playtest checks (after rebuild) — all PASSED
1. Launch bf_courtyard, force `room_held`: enemies inside the ring; `[Tactics]`
   visibility below the line value. Force `both_doors`: you start in the room.
2. Force bf_warren + `both_lanes`: two enemy pockets on the flanks, roster split
   between them (`[SpawnPlan] Enemy anchor:` printed twice).
3. Force bf_spine, roll several seeds: the ridge is along the anchor line on axis 0
   AND axis 3 (previously the ridge direction was random).
4. Ten Grassland battle fights from a region: recipe never repeats back to back
   (`[Roster]` log lines); at least one non-annihilate objective appears.
5. A rolled `hold_zone` never coincides with enemies starting in the zone.
6. Delete `deployments` from one wilderness recipe and confirm `[SpawnPlan]` anchors
   match a pre-patch build on the same seed (legacy path untouched).

## V5 — rolled pressure add-ons (same day, after the V1–V4 playtest passed)
Spec: `docs/battlefield_variety_addendum_v1_1_pressure.md` (rulings taken by
delegation, marked ⚑). Finding: arrivals (`reinforce_from`) and player-verb levers /
breakable cover already existed in the engine and on four archetypes; the gap was
reach and generic units. Built: `BattlefieldRoster.RollPressure` (global
`pressure_pools` + region `battlefields.pressure`, units drawn from the region's own
`encounterPools`), `HexGridManager.InjectedMapEvents` merged into `ActiveMapEvents`,
`CombatManager` injects one add-on per real fight unless the composition has waves or
the recipe already arrives. Data: four tiers of global pools; supplements for Hollow
Mire, The Crags, Ashfeld, Cogwork Reach, Verdant Deep. 9 files, applied to the working
copy and checksum-verified; build + acceptance (§7.3) pending on Magos's side.

## V6 — the field turns + region skins (addendum v1.2 §8–§10)
- `objective_change` map-event kind (`CombatManager.MapEvents` → new
  `Objectives.ChangeObjectiveMidFight`): to survive / hold_zone / annihilate, relative
  rounds, zone + breach reset, banner re-set; protect refused. Roster pressure kind
  `turn` with a `from` guard; `the_sky_closes` and `hold_what_you_took` on battle and
  siege at weight 1.
- Region skins: `MapRecipe.Skins` / `SkinSpec` / `WithSkin`; `HexGridManager.SkinKey`
  set from the source terrain; eight families stamped on all ten archetypes (built
  ones keep masonry). Schema gained `skins`.
- Ruled deferred (⚑): enemy AI seeking levers.
- 18 files applied to the working copy, checksum-verified; build + §11 acceptance
  pending on Magos's side.

## Deferred
- Enemy AI seeking levers (ruled out for v1; per-elite if ever).
- Persisting the history window / pressure roll (deliberately not in the save graph).
- Region skins per archetype (still open from E6).
- Persisting the history window (deliberately not in the save graph).
- Reinforcement-edge arrivals, player-verb interactables, mid-fight objective change
  (spec §6) — after the pool has been played.
