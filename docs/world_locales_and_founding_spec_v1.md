# World Locales & Founding — Design Spec v1

Status: DRAFT for direction confirmation. No code written yet.
Author: Claude (Cowork), 2026-08-09. Verified against the live device tree
(`/Users/ianthulin/Development/Fractured_Arcana`), not RAG snapshots.
Scope decisions taken with the user (2026-08-09): **build Phase 1 only** this
effort (founding scenarios + difficulty); campus-siting and city-zones are
designed here as forward targets but deferred. City zones, when built, serve
**services + siege + exploration** (all three) — that is the most expensive
reading and it governs the forward architecture below.

---

## 1. Ground truth — what the live code actually does

The "single-world refactor" **shipped**. There is one continuous Civ-scale
`WorldData` tile array per cycle (158×96 live), not per-region maps. The legacy
region picker (`WorldMapDefinition` / `world_map.json` / `WorldMapScreen` /
`WorldMapLoader`) is **deleted from the tree**. "Region" now means *a kingdom
territory — a contiguous area of the one world*; `RegionDefinition` /
`RegionMatcher` survive only to give each territory a terrain palette, a tier,
and an archmage identity (`WorldGenerator.cs:119–141`).

Three **place-lifetimes** coexist, and confusing them is how this fails:

| Layer | Lifetime | Where it lives | What it is |
|---|---|---|---|
| **Eternal** | Whole guild, survives every cycle reset | `EternalLedger` (tier-3) | The **campus** (`CampusMapSaveData`, an 11×11 hex disc), buildings, meta-progression, loop history. |
| **Per-cycle world** | One timeline; reseeded each cycle | `CycleState.World` (`WorldData`) + `CycleState.WorldSeed` | The authoritative map: terrain, kingdoms/factions, corruption, POIs, settlements, staging. Regenerated from a seed every cycle (Kassian's timelines). |
| **Expedition window** | One sortie | Transient nodes | A ~radius-12 hex viewport onto the world array. |

**Difficulty is already a pure function of spawn position.** In
`WorldGenerator.Generate(int seed, string playerSchool, Params p)`:

- `capitals[0]` = the player's start — a **seeded random land tile in the
  interior third** (`WorldGenerator.cs:316–322`).
- The **Convergence** (Kassian's seat, endgame, corruption origin) is forced to
  the capital **farthest from `capitals[0]`** (`:94–102`).
- Territory **tiers ramp by hex distance from the start** —
  `DistanceToTier(distOf[id], maxDist)` (`:104–117`, `:847`).
- Corruption radiates from the Convergence and spreads tile-to-tile per lunation
  (`CorruptionSpread`).
- The guild's **Home Camp** staging point is placed on `capitals[0]`; the start
  kingdom is seeded `PlayerInfluence = 25` (`SeedStaging`, `:726–741`; kingdom
  init `:148,159–162`).

So **the guild home already is, implicitly, a world location — the start
capital** — and difficulty already re-derives around wherever that is. Two of
the three asks are half-built.

**The campus is the exception.** It is eternal data with **no world
coordinate**. There is even a dead `EntryDockType` field whose comment says
"resolve from the campus's starting-location terrain (near water → Dock, else
Skydock)" — latent intent, never wired (`CampusMapSaveData.cs:52–56`).

**Founding does not touch the world.** `NewGameScreen.OnConfirmPressed`
(`:705–760`) calls `SaveManager.NewGame(slot, guildName, school)` and
`SaveManager.Save()` — nothing more. The world is generated lazily later in
`CampusScreen.EnsureCycleWorld` (calls `WorldGenerator.Generate`, then
`EchoSeeder.Seed`, then `Save`). **That two-step is the seam the whole feature
hangs on.**

**Cities are just tile-areas.** `WorldSettlement` = a contiguous run of tiles
grown from an archmage seat (`Settlements.cs`); cities grant staging and get
POIs studded in. There is **no "enter the city" mode** today, and settlement
*combat* (`city_streets` / `seat_walls` recipes) was **deferred wholesale
(ruling R11)** in `combat_environments_v1_1`.

---

## 2. The counterargument (recorded, since it drives the phasing)

Bundling these as one "world-grid" change is wrong on cost and on architecture:

1. **Founding → difficulty is cheap and additive** — the generator is already
   deterministic-from-seed and already derives difficulty from spawn. But the
   generator **re-normalizes the ramp around wherever you start** (you are
   always locally tier-1; the Convergence is always farthest). Therefore
   *different spawn tiles alone will NOT reliably vary difficulty.* Curated
   scenarios must carry **explicit levers**, not just a spawn coordinate.
   (Moderate-high confidence.)

2. **Campus-as-world-location is a binding + zoom change, not worldgen** — but
   it collides with eternal-campus-vs-per-cycle-world. The only sane resolution:
   the campus stays eternal *data*; its **world binding is re-derived each
   cycle** (home city sites at the start capital). Making the *world* persistent
   would gut the roguelike reseed. (High confidence.)

3. **City-zones are the expensive, least-defined ask** and partially **reverse
   the single-world refactor's thesis** (stop bespoke per-place maps; use one
   world + windowed expeditions). Justified only because the user wants a real
   *mode* there (services + siege + exploration), not a prettier window. This is
   where scope becomes "six half-finished cities." It is sequenced **last** and
   must reuse the campus map system rather than invent a parallel one.

**Ruling: Phase 1 = founding + difficulty, shipped alone.** It is independently
valuable and it forces the campus↔world binding decision before any money is
spent on Phases 2–3.

---

## 3. Phase 1 — Founding scenarios + difficulty (THIS EFFORT)

### 3.1 Data model — `StartScenario` (curated table)

New file `Data/World/start_scenarios.json`, loaded by a new
`StartScenarioLoader`. Each entry is a hand-authored, reproducible option shown
at founding:

```
StartScenario {
  Id            : string      // "verdant_frontier"
  DisplayName   : string      // "The Verdant Frontier"
  Blurb         : string      // one paragraph of flavor
  DifficultyTag : string      // "Gentle" | "Standard" | "Harsh" | "Brutal"
  DifficultyRank: int         // 0..3, for sort + star display

  // ── World identity ──
  Seed          : int         // deterministic world; same seed => same map
  ContinentStyle: string?     // null = roll from seed; else force one

  // ── Start override (the one point that re-anchors difficulty) ──
  StartHint     : { XFrac: float, YFrac: float }  // 0..1 of Width/Height;
                                                  // generator snaps to nearest
                                                  // valid land capital near here
  ConvergenceDistanceBias : float   // scales how far the Convergence is forced
                                    // from start (1.0 = current farthest-capital
                                    // behaviour; <1 compresses => harsher ramp)

  // ── Explicit difficulty levers (DifficultyProfile) ──
  EnemyDifficultyMult   : float   // runtime encounter scaling (default 1.0)
  CorruptionSpreadMult  : float   // lunation spread rate (default 1.0)
  StartingOutposts      : int     // bootstrap staging outposts near home (today: 2)
  PreDiscoveredPois     : int     // visible POIs near start at gen (today: 3)
  StartingGold          : int     // founding stipend delta (default 0)
  StartInfluence        : int     // seeded PlayerInfluence at home kingdom (today: 25)
}
```

Author **4–6 scenarios** at launch (one per `DifficultyTag`, plus a couple of
flavor variants). Each is a *fixed* seed so its map is reproducible and can be
balanced by playtest — "predetermined seeded options," exactly as asked.

Two facts constrain authoring:

- `ContinentStyle` is exactly `{ Pangaea (0.60 land), Continents (0.50),
  Archipelago (0.34) }` (`ContinentShaper.cs`). Gentle scenarios force
  `Pangaea` (most land, most room); a fragmented wildcard forces `Archipelago`.
- The flavor pin is **soft by construction.** `RegionMatcher.Match` is a
  *global-greedy* fit across ALL territories, so a `StartHint` only biases the
  start territory's climate profile (wet-lowland → tends toward the swamp region,
  cold-highland → tends toward the ice region). It cannot *guarantee* a
  neighbor; another territory can out-fit the same region. Scenarios therefore
  describe intended flavor as a tendency, verified in-engine — never a contract.

### 3.2 Which levers are real vs. need adding

| Lever | Status | Seam |
|---|---|---|
| Seed → whole map | **Exists** | `Generate(seed,…)`; today the seed is rolled at `EnsureCycleWorld`. Scenario supplies it instead. |
| Continent style | **Exists** | `Params.ContinentStyleOverride`. |
| Pre-discovered POIs | **Exists** | `Params.PreDiscoveredPois`. |
| **Start position override** | **ADD** | `PlaceCapitals` currently random interior-third for `capitals[0]`. Add `Params.StartHint`; snap to nearest valid land capital. Interior-third random becomes the *fallback* when no hint. |
| **Convergence-distance bias** (a real lever, ruled in) | **ADD** | Two coupled effects, one knob. (a) Convergence pick: replace `OrderByDescending(Dist).First()` (`:94–102`) with "the capital whose distance is closest to `bias × maxCapitalDistance`," clamped to available capitals — so `<1` lands the Convergence *nearer* the start. (b) Tier curve: scale `DistanceToTier` (`:847`) steepness by the same `bias` — `>1` stretches the ramp (more of the map stays tier-1, so `1.25` is meaningful even though the Convergence is already the farthest capital), `<1` compresses it (tier-3 reached sooner). `1.0` = today's behaviour exactly. |
| **Enemy difficulty mult** | **ADD (plumb)** | Exists as a runtime concept per `RegionDefinition`/`OverworldRunManager`; needs a cycle-level global multiplier the profile feeds. |
| **Corruption spread rate** | **ADD (plumb)** | `CorruptionSpread` tick — expose a multiplier the profile sets. |
| Bootstrap outposts | **ADD (param)** | `SeedStaging`/`SeedBootstrapOutpost` hardcodes 2; make it `Params.StartingOutposts`. |
| Starting gold / influence | **ADD (plumb)** | Founding stipend + `SeedStaging` influence seed. |

Everything above is additive to existing seams. No worldgen pass is rewritten.

### 3.3 Persistence — where the choice lives

The founding scenario is a **guild-level** choice (chosen once, at founding) and
must **re-apply to every cycle's worldgen**, not just cycle 1. So the
`DifficultyProfile` (the resolved knobs) and the chosen `ScenarioId` live on the
**eternal side** (`EternalLedger` / `GuildSaveData`), and `CycleState.WorldSeed`
is set from the scenario at each `BeginNewCycle` (with per-cycle seed derivation
so later timelines differ but stay in-band — e.g. `seed ^ cycleNumber`, still
deterministic).

- `EternalLedger.StartScenarioId : string`
- `EternalLedger.Difficulty : DifficultyProfile` (the resolved knob set)
- `CycleState.WorldSeed` ← derived from scenario at cycle start (already exists;
  currently rolled — becomes scenario-derived).

**Open decision D1 (below):** is difficulty guild-scoped (recommended) or only
cycle-1? This spec assumes guild-scoped.

### 3.4 Generation changes (`WorldGenerator`)

- Extend `Params` with `StartHint`, `ConvergenceDistanceBias`,
  `StartingOutposts`, `EnemyDifficultyMult`, `CorruptionSpreadMult`,
  `StartInfluence` (the last three are carried on the profile and stamped onto
  `CycleState`/kingdoms, not consumed inside terrain gen).
- `PlaceCapitals`: if `StartHint` set, choose `capitals[0]` as the best land
  tile near `(XFrac*Width, YFrac*Height)` instead of interior-third random.
  Everything downstream (Convergence = farthest, tiers by distance, Home Camp,
  influence seed) already keys off `capitals[0]` — **no other gen code changes
  for the spawn move.** This is the leverage point.
- `EnsureCycleWorld` reads `WorldSeed` + `EternalLedger.Difficulty` and passes a
  populated `Params`, instead of rolling a bare seed.

### 3.5 Founding UI (`NewGameScreen`)

Add a **scenario picker** to the existing founding screen (which today is the
guild-name field + the Adept-only school browser, `NewGameScreen.cs:705–760`):

- A card list, one per `StartScenario`, sorted by `DifficultyRank`. Each card:
  DisplayName, difficulty stars/tag, one-line blurb, and a small deterministic
  world-thumbnail (optional stretch — a MultiMesh mini-render of the seed).
- Selecting a scenario is required to enable **Found the Guild** (compose with
  the existing Adept-lock rule: both the school *and* the scenario must be
  valid). Store `ScenarioId` + resolved `DifficultyProfile` into the save inside
  `OnConfirmPressed`, before `SaveManager.NewGame`/`Save`.
- Do **not** generate the world here — keep the lazy `EnsureCycleWorld` trigger;
  founding only *records the choice*. (Avoids a multi-second gen hitch on the
  founding button and preserves the existing lifecycle.)

### 3.6 Save migration (mandatory — silent-degrade risk)

Precedent: the campus merge already ate a silent save-degrade
(`campus_integration_plan §4`). Existing saves have no `StartScenarioId` /
`Difficulty`. On load, a save below the new version stamp gets a **default
`Standard` profile** synthesized (all mults 1.0, `StartHint = null` → current
random spawn), so old guilds behave exactly as today. Bump the save version;
back up `%APPDATA%/Godot/app_userdata/FracturedArcana/saves/` before first test.

### 3.7 Phase 1 build order (each step ends verifiable)

1. `StartScenario` + `StartScenarioLoader` + `Data/World/start_scenarios.json`
   (4–6 authored entries). Round-trip load test in a headless dump.
2. `DifficultyProfile` on `EternalLedger`; migration + default synthesis; save
   round-trip.
3. `WorldGenerator.Params` extensions + `PlaceCapitals` StartHint + Convergence
   bias + `StartingOutposts`. Headless: same scenario → same map every run;
   different scenarios → measurably different spawn/tier/Convergence geometry
   (dump distances).
4. Plumb `EnemyDifficultyMult` / `CorruptionSpreadMult` / `StartInfluence` from
   the profile into runtime (encounter scaling, corruption tick, influence seed).
5. `EnsureCycleWorld` + `BeginNewCycle` read scenario/profile; per-cycle seed
   derivation.
6. `NewGameScreen` scenario picker UI + `OnConfirmPressed` wiring + Found-button
   gating.
7. **Verification gate:** new game on each scenario; confirm reproducible maps,
   distinct difficulty geometry, difficulty knobs observable in a run; load an
   old save and confirm it defaults to Standard with no behavior change; a full
   cycle reset re-applies the guild's chosen difficulty.

---

## 4. Forward targets (designed, NOT built this effort)

Recorded so Phase 1 does not box them out.

### 4.1 Phase 2 — Campus as the guild's home city (siting + zoom)

- Give the guild a **home world coordinate** re-derived each cycle = the start
  capital's settlement footprint (the seat City grown at `capitals[0]`).
- "Enter campus" becomes a **camera zoom into that footprint** on the 3D world
  (`WorldAtlas3D` already renders the world; the campus becomes the highest LOD
  of the home tile-cluster), instead of a context-free tab.
- Reconcile the campus 11×11 disc with the world settlement footprint: the
  campus grid becomes the **interior layout** of the home City locale; the world
  tiles are its exterior footprint. Wire the dead `EntryDockType` from the home
  tile's terrain at last.
- **Phase-1 hook:** nothing to build now, but keep `capitals[0]` retrievable as
  "home site" and do not assume the campus is placeless anywhere new.

### 4.2 Phase 3 — Large cities as enterable Locales (services + siege + explore)

The user's answer makes a city a **mode**, not a skin. The only sane way to
afford it is to **generalize the campus map into a `Locale` / `SiteMap`
abstraction**:

- A `Locale` = a hex interior layout bound to a `WorldSettlement` footprint. The
  campus is `Locale` #0 (player-buildable). Cities are generated Locales
  (procedural street/building layout from the settlement seed).
- Entering a city zooms into its Locale and offers mode verbs:
  **services** (reuse campus panels — shops/recruit/quests), **siege** (the
  deferred R11 settlement-combat recipes: `city_streets`, `seat_walls`), and
  **exploration** (a mini fog layer over districts).
- This is a **large** effort (interior gen + population + three interaction
  modes × N cities). It must be scoped hard when it starts (recommend: **seats
  only** first, one template, services-then-siege-then-explore in sub-phases).
- **Phase-1 hook:** treat `CampusMapSaveData`/`CampusGridManager` as the
  *prototype* of the Locale renderer; do not fork a second campus renderer
  (the merge already warned against two coexisting renderers).

---

## 5. Resolved decisions (2026-08-09)

- **D1 — Difficulty scope: GUILD-LEVEL.** Chosen once at founding, re-applied to
  every cycle of that guild (roguelike convention). Lives on `EternalLedger`.
- **D2 — Authorship: Claude generates candidates, user curates.** Candidate
  table shipped as `Data/World/start_scenarios.json` (5 entries) +
  `docs/start_scenarios_curation_v1.md`. Values are tuning starting points, not
  final.
- **D3 — Flavor pin: BAND + SOFT FLAVOR.** `StartHint` biases the start
  territory's climate (hence its likely matched region) but never hard-pins a
  neighbor archmage. Confirmed soft by `RegionMatcher`'s global-greedy fit (§3.1).
- **D4 — Convergence-distance bias: REAL LEVER, ruled in.** Defined in §3.2 as a
  single knob with two coupled effects (Convergence pick + tier-curve steepness).

## 6. Seed validation (the one thing Claude cannot do headless)

The difficulty *profile* (all knobs + bias) is authorable with confidence and is
seed-independent. The **seed → actual map** and the **StartHint → actual spawn /
neighbor region** are only knowable by running `WorldGenerator` (Godot PCG RNG,
not reproducible in this environment). So each scenario's `Seed` and `StartHint`
are **candidates pending one in-engine pass.**

Phase 1 step 3 therefore ships a headless validator (extend the existing
`WorldDebug` / `StrategicDebug`): given a scenario, dump `ContinentStyle`,
`LandFraction`, start tile, Convergence tile + hex distance, the resolved
`RegionMatch` for the start kingdom and its neighbors, and staging-point count.
Curation = run the dump per scenario, keep seeds that produce the intended
geometry, reroll the rest. Cheap, deterministic, and it makes the seeds real
instead of hopeful.
```
