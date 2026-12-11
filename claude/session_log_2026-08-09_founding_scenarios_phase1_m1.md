# Session log — 2026-08-09 — Founding scenarios + difficulty, Phase 1 milestone 1

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana` (cloud
session via device bridge). Files written directly to the working tree via the
bridge. **UNCOMMITTED** — run git from a normal terminal (bridge leaves
`.git/index.lock`).

## Context
Design approved (see `docs/world_locales_and_founding_spec_v1.md`,
`docs/start_scenarios_curation_v1.md`). Decisions locked: guild-level
difficulty; Claude generates scenarios / user curates; band + soft flavor pin;
Convergence-distance bias is a real lever. Scope this effort = **Phase 1 only**
(founding + difficulty); campus-siting + city-zones are designed-but-deferred.

This is **milestone 1 of Phase 1**: the generator levers + scenario data + a
headless validator. Deliberately additive — nothing in normal play calls the new
path yet, and every new `Params` default reproduces shipping behaviour, so the
live game is unchanged until the wiring milestone.

## Built / changed (5 files on device)
- **`Scripts/Data/FeatureBuilders/StartScenario.cs`** (NEW) — schema:
  `StartScenario` + `StartHint` + `StartScenarioFile`. All numeric defaults =
  shipping values (a blank field is a no-op).
- **`Scripts/Data/FeatureBuilders/StartScenarioLoader.cs`** (NEW) — lazy
  loader/cache mirroring `RegionLoader`; camelCase + case-insensitive JsonOptions,
  comments/trailing-commas tolerated. `LoadAll` / `Load(id)` / `Default()`; never
  throws, never null.
- **`Data/World/start_scenarios.json`** (NEW) — 5 candidate scenarios
  (verdant_frontier Gentle, ashfeld_reach Standard, ashen_marches Harsh,
  deathless_mire Brutal, shattered_isles Harsh/topology). camelCase keys.
  **Seeds + startHints are candidates pending the in-engine dump.**
- **`Scripts/Systems/Overworld/WorldGen/WorldGenerator.cs`** (5 edits, all
  backward-compatible):
  - `Params` += `StartHintX/Y` (-1 = legacy random), `ConvergenceDistanceBias`
    (1f), `StartingOutposts` (2), `StartInfluence` (25).
  - Convergence pick: farthest-capital → "capital nearest to `bias ×
    maxCapDist`". At bias 1.0 this is **identical** (abs-diff minimised at max,
    stable order preserved).
  - `DistanceToTier(dist,maxDist,bias=1f)`: `t /= bias` — bias>1 stretches the
    tier ramp, <1 compresses it; 1.0 unchanged. Call site passes the bias.
  - `SeedStaging`: outpost count honored — Distant(foreign) always seeded
    (anti-softlock), Frontier at >=2 (shipping), Waystation at >=3. At 2 the
    order/rings are identical to before.
  - `PlaceCapitals`: honors `StartHintX/Y` — the start capital snaps to the
    nearest land tile to the fractional hint; no hint = the legacy interior-third
    random (byte-identical, same RNG draw). (Caught and fixed mid-milestone: the
    Params existed before this branch did.)
  - `PlayerInfluence = isStart ? p.StartInfluence : 0` (was hardcoded 25).
- **`Scripts/Systems/Overworld/WorldGen/WorldDebug.cs`** (edit) —
  `DumpScenarios(school, path)` + `ParamsFor(StartScenario)` +
  `DumpOneScenario`. Generates every scenario and writes
  `user://scenario_dump.txt`: continent style + land %, start tile + region +
  tier, Convergence tile + hex distance (+ fraction of max seat dist), tier
  spread, nearest archmage seats, staging/POI counts, and the existing invariant
  check per scenario.

## Verify (static only — no .NET SDK reachable)
Brace/paren balance 0/0 on all four .cs files; scenario JSON parses (5 ids). All
`Params` additions defaulted to shipping values; convergence + tier + outpost
edits proven identical at bias 1.0 / outposts 2 / influence 25 / no hint. Not
compile-run.

## HOW TO RUN THE VALIDATOR (seed curation)
Call `WorldDebug.DumpScenarios();` once (e.g. temporarily from
`CampusScreen._Ready`, or your existing debug entry — same way `StrategicDebug`
levers are invoked). Read the printed `user://scenario_dump.txt`
(Mac: `~/Library/Application Support/Godot/app_userdata/<Project>/`). Curate per
`docs/start_scenarios_curation_v1.md`: keep seeds that land the intended
geometry, reroll the rest.

## Next (milestone 2 — wiring)
- `EternalLedger`: `StartScenarioId` + resolved `DifficultyProfile` snapshot +
  migration default (Standard) for pre-feature saves.
- `EnsureCycleWorld` (CampusScreen:661): build `Params` from
  `ledger.Difficulty`, derive per-cycle seed from the scenario base seed
  (`baseSeed ^ cycleNumber`) so timelines differ but difficulty holds.
- Plumb `EnemyDifficultyMult` / `CorruptionSpreadMult` into runtime.
- `NewGameScreen`: the scenario picker UI + `OnConfirmPressed` wiring + Found-
  button gating (compose with the Adept lock).

## Milestone 2 — wiring (DONE this session, committed)

Scenario selection now shapes the world and difficulty. Split into two
verifiable passes.

**2A — persistence + generation (7 files):**
- `StartScenario.ToWorldParams()` — the single source of the scenario→Params
  mapping. `WorldDebug.ParamsFor` now delegates to it.
- `EternalLedger.FoundingScenario` (StartScenario snapshot; guild-level, survives
  resets). `CycleState.EnemyDifficultyMult` + `CorruptionSpreadMult` (stamped per
  cycle, default 1f).
- `SaveManager` load: lazy backfill `FoundingScenario ??= StartScenarioLoader.Default()`.
  **No SaveVersion bump** — this codebase REJECTS version-mismatched saves, so a
  bump would invalidate every existing save. Additive-field + lazy-backfill is the
  established pattern (mirrors the CampusMap migration). Overrides spec §3.6's
  "bump the version" note, which was wrong for this save system.
- `WorldGenerator.DeriveCycleSeed(baseSeed, cycleNumber)` — cycle 1 = curated seed
  verbatim; later cycles mix in the cycle number (constant difficulty, varying map).
- `CampusScreen.EnsureCycleWorld` — reads `ledger.FoundingScenario ?? Default()`,
  builds Params via `ToWorldParams()`, derives the per-cycle seed, generates, and
  stamps the two runtime mults onto the cycle. Log line now names the scenario.

**2B — runtime consumption (2 files):**
- `CombatManager.QueueEncounterFromContext` — folds `ScenarioEnemyMult()`
  (= cycle.EnemyDifficultyMult, 1f legacy) into each slot's mult at the INITIAL
  spawn, through the existing sqrt-HP / linear-damage curve. Reinforcement waves
  deliberately NOT scaled — `SpawnRegistryUnit` is shared with PLAYER summons, so
  blanket-scaling would buff risen units. (Follow-up if reinforcement scaling is
  wanted: gate on teamId != 0.)
- `CorruptionSpread.Tick` — reads `cycle.CorruptionSpreadMult` and passes a
  `rateMult` to `SpreadTerritoryPressure` (scales per-lunation pressure gain) and
  `FloodTiles` (scales tile flood step, min 1). Ceil/target geometry unchanged —
  only tempo scales, so WHICH kingdoms fall is unchanged, only HOW FAST.

Verify (static): brace/paren 0 on all 9 files; presence-greps pass; every default
(mults 1f, Standard scenario, bias 1.0, no hint) reproduces shipping behaviour.

## How to test the wiring before the founding UI exists
A new guild has `FoundingScenario == null` → EnsureCycleWorld uses the Standard
default (= shipping). To exercise a non-Standard scenario in real play now, set it
via a debug call before entering the strategic map:
`SaveManager.ActiveSave.Ledger.FoundingScenario = StartScenarioLoader.Load("deathless_mire");`
then walk to the map. Watch the `[Campus] Generated cycle … (scenario '…', seed …)`
log line, the world geometry (start position, Convergence distance), and — after a
few lunations — the corruption tempo. Combat HP scales by the enemy mult.

## Milestone 3 — founding UI (DONE this session, committed)

`NewGameScreen` now has the scenario picker; Phase 1 is functionally complete.

- New fields: `_selectedScenarioId`, `_scenarioCards`, `_scenarioDesc`.
- `BuildScenarioPicker(root)` inserted between the two-column body and the bottom
  bar: a "FOUNDING — CHOOSE YOUR REALM" header, a row of scenario cards (one per
  `StartScenarioLoader.LoadAll()`, already rank-sorted), and a blurb label. Cards
  mirror the school-card pattern (Panel + StyleBoxFlat + flat click overlay).
  Difficulty band drives the accent (`DifficultyColor`: Gentle green → Standard
  blue → Harsh amber → Brutal red) and a `◆◇` glyph.
- **Preselected to Standard** (Default()), so the Found button gate stays purely
  the existing Adept rule — no new soft-lock surface. Player changes it freely.
  `UpdateScenarioCards()` folded into `UpdateAll()`.
- `OnConfirmPressed` (direct path): `save.Ledger.FoundingScenario = scen;` and
  `save.Cycle.Gold = Max(0, Gold + scen.StartingGold)`. Gold FLOORS at 0 — base
  starting gold is 0, so negative deltas mean "no cushion", not debt (Brutal's
  −200 is currently inert; a positive base gold would be needed to make gold
  penalties bite — noted for curation).
- OnComplete host path: `PlayerSession.PendingStartScenarioId` (new field) carries
  the choice; `EnsureCycleWorld` now resolves `ledger.FoundingScenario ?? Load(
  PlayerSession.PendingStartScenarioId) ?? Default()` and persists it onto the
  ledger, so the hosted path can't silently drop the choice.

Verify (static): brace/paren 0 on NewGameScreen, PlayerSession, CampusScreen;
presence-greps pass. Not compile-run.

## Phase 1 status: COMPLETE (pending in-engine compile/playtest)
Founding scenario → guild-level difficulty → per-cycle world geometry + stamped
runtime mults → consumed by combat + corruption, with a real founding picker.
No debug call needed anymore: found a guild, pick a realm, play.

## Follow-ups (optional, not blocking)
- Eyeball the founding-screen layout at small window heights — the picker adds a
  fixed row under an ExpandFill body; wrap in a ScrollContainer if it's tight.
- Reinforcement-wave enemy scaling (gate `SpawnRegistryUnit` on teamId != 0).
- Positive base starting gold if negative gold penalties should bite.
- After seed curation, re-check the Convergence-distance geometry per scenario.

## Caveats
- New `.cs` files generate `.cs.uid` siblings on Godot project open — commit
  alongside (`StartScenario.cs.uid`, `StartScenarioLoader.cs.uid`).
- Bias is clamped [0.1, 4.0]; the Convergence can never be nearer than the
  actual nearest non-start capital nor farther than the actual farthest, so
  extreme bias saturates rather than breaking geometry.
