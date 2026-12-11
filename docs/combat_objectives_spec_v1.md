# Fractured Arcana — Combat Objectives Substrate Spec (O-track, v1)

**Status:** DRAFT for ruling — becomes CANONICAL on user sign-off.
**Date:** 2026-08-06. Grounded in a line-level audit of `CombatManager.cs` (6,226
lines + 4 partials) at HEAD `8bcb684`. Companion doc to
`docs/convergence_finale_spec_v1.md` (amended to v1.1 in the same session —
the finale's Fracture and Restoration Threshold are this substrate's first
customers).

**Scope ruling (hold this line):** exactly **three new objective kinds + one
wave system**. No hazards, no city tilesets, no escort pathing, no
timers-in-seconds, no multi-objective composition beyond what §2 defines.
Hazard/city/escort content rides this substrate later (Phase G/H); escort
specifically = a moving ward + a destination zone, both of which this spec's
primitives already imply.

---

## 0. Design rulings

1. **Objectives are encounter data, not code.** One optional `objective` block
   and one optional `waves` list on `EncounterDefinition`. Absent → today's
   behavior, bit-for-bit. Nothing existing re-routes.
2. **Round-boundary evaluation.** All objective state changes are evaluated at
   the single true round boundary (`roundNumber++`, `CombatManager.cs:2607`) —
   deterministic, save-safe, legible. This mirrors the `everyNRounds` ruling
   (`EnemyIntents.cs:1157-1160`): "every 3rd round is a fact the player can
   read off the phase banner."
3. **Objectives inherit the end-check discipline.** Win/loss is only ever
   *declared* inside `CheckCombatEnd`, between the `TriggersOutstanding`
   deferral and the all-dead scans — so objective outcomes respect
   trigger-settle ordering and the emit-once guard exactly like kill-victories.
4. **Annihilation still ends fights early.** On any objective, all enemies dead
   **with no pending waves** = Victory. Empty-board waiting is never gameplay.
5. **The ward is not a combatant.** A `ProtectUnit` ward is excluded from the
   "players alive" defeat scan — a board with only the ward standing is a
   Defeat, not a stalemate.

---

## 1. Data model

### `Scripts/Systems/Combat/Encounters/CombatObjectiveDef.cs` (new)

```csharp
public class CombatObjectiveDef
{
    /// "annihilate" (default) | "survive" | "protect" | "hold_zone"
    public string Kind = "annihilate";
    /// survive / hold_zone: victory at the END of this round (1-based).
    public int Rounds = 0;
    /// protect: UnitRegistry id spawned player-side as the ward.
    public string WardUnitId = "";
    /// hold_zone: enemy-occupied round-ends tolerated before defeat.
    public int BreachLimit = 2;
    /// hold_zone zone siting: "player_spawn" (default) | "ward" | "center".
    public string ZoneAnchor = "player_spawn";
    public int ZoneRadius = 2;
    /// Banner line. Empty → generated ("Survive 8 rounds", "Protect the Anchor").
    public string Description = "";
}

public class ReinforcementWave
{
    /// Wave spawns at the START of this round (1-based), i.e. at the boundary
    /// entering it. Round 1 waves are invalid (use the initial roster).
    public int Round = 3;
    public List<EnemySlot> Enemies = new();
    /// Log/banner line, e.g. "The Foretold arrive." Empty → generic.
    public string Announce = "";
}
```

### `EncounterDefinition` additions (`EncounterDefinition.cs:55-66`)

```csharp
public CombatObjectiveDef Objective = null;   // null → annihilate, zero new behavior
public List<ReinforcementWave> Waves = new();
```

Plain public fields on a parameterless class — every existing constructor site
(`ResolutionEncounterBuilder`, `BuildGuardianEncounter`, `EncounterPoolLoader`,
the new `ConvergenceEncounterBuilder`) compiles untouched. The payload rides
`EncounterContextCarrier.Current` into combat for free; `Clear()` in
`EncounterRouter.OnCombatFinished` (`EncounterRouter.cs:113`) already handles
cleanup.

### JSON (region pools + `convergence.json`)

`EncounterPoolLoader` gains two optional keys per pool entry:

```json
{
  "name": "hold_the_signal_fire",
  "enemies": [ { "archetype": "cinder_charger" }, { "archetype": "caster_ember_adept" } ],
  "objective": { "kind": "survive", "rounds": 8 },
  "waves": [
    { "round": 3, "enemies": [ { "archetype": "cinder_charger" } ] },
    { "round": 6, "enemies": [ { "archetype": "basalt_bruiser" } ], "announce": "The hillside answers." }
  ]
}
```

Wave archetypes resolve through `UnitRegistry.TryResolveId` like everything
else. Schema addition goes into `Schemas/` alongside the existing encounter
schema; `UnitRegistry.AssertParityAndRoundTrip()` is not affected (units are
unchanged), but the loader must reject `waves[].round <= 1` and unknown
`objective.kind` loudly at load time, not at fight time.

---

## 2. Objective kinds — exact semantics

All evaluation at the round boundary (§3.2) unless stated.

| Kind | Victory | Defeat |
|---|---|---|
| `annihilate` | all enemies dead (existing) | all players dead (existing) |
| `survive` | end of round `Rounds` reached **or** all enemies dead + no pending waves | all players dead |
| `protect` | all enemies dead + no pending waves (annihilate-with-a-dependent); if `Rounds > 0`, surviving to end of round `Rounds` also wins | ward dies **or** all players dead |
| `hold_zone` | end of round `Rounds` reached (waves pending or not — you held) | breaches > `BreachLimit` **or** all players dead |

- **Breach** (hold_zone): at the round boundary, if ≥1 living enemy stands on a
  zone tile, `breaches++` — one per round regardless of enemy count (legible),
  with a banner flash + log line. The zone is a fixed `HashSet<Vector2I>` built
  once at map gen.
- **`protect` composes with waves and rounds** — `WardUnitId` + `Rounds: 0` is
  "kill them all before they kill it" (the Fracture); `WardUnitId` +
  `Rounds: N` + waves is "hold out N rounds around the ward" (Restoration
  Threshold).
- Ruling 4 applies to `survive` and `protect`; `hold_zone` victory is
  rounds-only by definition but still ends early on empty-board-no-waves
  (there is nothing left to breach with).

---

## 3. Implementation — the four insertion points

All new logic lives in a new partial, `CombatManager.Objectives.cs`, holding
runtime state:

```csharp
private CombatObjectiveDef _objective;          // null → pure legacy path
private List<ReinforcementWave> _pendingWaves;  // sorted by Round, drained as spawned
private Unit _wardUnit;
private HashSet<Vector2I> _objectiveZone;
private int _breaches;
private bool _objectiveDefeat, _objectiveVictory;   // latched, consumed by CheckCombatEnd
```

Initialized from `EncounterContextCarrier.Current` in `SpawnTestUnits` (beside
the existing `:3795-3798` fork). No mid-combat save concern: combat state is
not serialized today, and this spec keeps it that way.

### 3.1 Spawn sizing (`ConfigureAndGenerateMap`, `CombatManager.cs:3992-3995`)

The audited constraint: `grid.EnemySpawnCount` is sized from
`Current.Enemies.Count` *before* map gen, so the enemy `SpawnZone` is exactly
headcount-sized and wave arrivals would fall into ad-hoc fallback placement.
Fix at the source:

```csharp
int headcount = Current.Enemies.Count
              + (Current.Waves?.Max(w => w.Enemies.Count) ?? 0);   // largest single wave
if (headcount > grid.EnemySpawnCount) grid.EnemySpawnCount = headcount;
```

Largest-single-wave (not sum) is enough: the zone only needs to host one
wave's arrivals at a time, and oversizing the zone distorts map layout.

### 3.2 The round boundary (`StartEnemyTurn`, after `roundNumber++` at `:2607`)

Insert one call: `EvaluateObjectiveRoundBoundary()`. In order:

1. **Breach check** (hold_zone): scan living `enemyUnits` tiles ∩
   `_objectiveZone`; on breach, `_breaches++`, flash banner. If
   `_breaches > BreachLimit` → `_objectiveDefeat = true`.
2. **Rounds check**: if `Rounds > 0 && roundNumber > Rounds` →
   `_objectiveVictory = true`. (The player finished round `Rounds`; the
   increment has just happened.)
3. **Wave spawn**: for each wave with `Round == roundNumber`: spawn each slot
   via **`SpawnRegistryUnit(id, tile, teamId: 1)`** (`:4791` — the clean,
   fully-event-wired, cap-free path that `deathburst` already uses) onto free
   tiles of the enemy `SpawnZone`, reusing the ring-widening fallback
   (extract `SpawnAndPlaceEnemies`' block at `:4230-4255` into a shared
   `CollectEnemyArrivalTiles(int needed)` helper). Announce via banner +
   `AppendCombatLog`. Then **`PlanAllEnemyIntents()`** once so arrivals show
   real intent markers instead of relying on the improvise branch
   (`EnemyIntents.cs:1258-1270`) — they still act next enemy phase, since
   `RunEnemyTurn` snapshots at its head (`EnemyIntents.cs:1071`). That's
   correct and player-fair: one full player turn to react.
4. `if (_objectiveVictory || _objectiveDefeat) CheckCombatEnd();`

Note the existing `CheckCombatEnd()` at `:2604` runs *before* the increment —
that call stays; it handles mid-enemy-phase annihilation as today.

### 3.3 End-check branch (`CheckCombatEnd`, between `:3202` and `:3204`)

First, extract the Victory tail (`:3215-3267`) and Defeat tail (`:3269-3285`)
into `DeclareVictory()` / `DeclareDefeat()` — the audit is explicit that these
side-effect tails (expedition-HP writeback, Marginalia handoff, telemetry,
signal) must not be duplicated. Then:

```csharp
// after the TriggersOutstanding deferral (:3190-3202)
if (_objective != null)
{
    if (_objectiveDefeat)  return DeclareDefeat();
    if (_objectiveVictory) return DeclareVictory();
}
// existing scans — with two amendments:
//   players-alive scan skips _wardUnit                     (ruling 5)
//   enemies-dead → Victory only if _pendingWaves is empty  (ruling 4)
```

The `_pendingWaves`-empty condition is the one behavioral change to the legacy
scan, and it is inert when `Waves` is empty — which is every existing
encounter.

### 3.4 Ward spawn + death (`SpawnTestUnits` + `HandleUnitDeath:2990`)

- Ward spawns in `SpawnTestUnits` after companions, via
  **`SpawnUnitFromSide(SpawnSide.Player, ...)`** (`:4350`) — the helper that
  wires all three events, claims a real spawn slot, and is already the generic
  "make a unit on a side" primitive. Stats from `UnitRegistry.Get(WardUnitId)`.
  Ward config: `IsPlayerControlled = true` (so it tints/renders friendly),
  `BaseSpeed = 0`, `MaxActionPoints = 0`, new flag `Unit.IsObjectiveWard`
  (beside `IsSpirit` at `Unit.cs:423`) — excluded from the unit bar
  (`RefreshPlayerUnitBar` filter), from selection (`SelectUnit` gate at
  `:1301` adds `!unit.IsObjectiveWard`), and from the defeat scan (§3.3).
  It takes damage, benefits from shields/heals/auras normally — protecting it
  with the existing toolkit IS the mission.
- In `HandleUnitDeath`, immediately after `QueueDeathTriggers(unit)` at
  `:2990`: `if (unit == _wardUnit) _objectiveDefeat = true;` — declaration
  still flows through `CheckCombatEnd` (per the audit's placement note: corpse
  tile valid, trigger order intact, before prune/`QueueFree`).
- **Prerequisite hygiene fix (do it in O1):** the legacy summon-switch path
  (`CombatManager.cs:4675-4705`) wires neither `OnDied` nor `OnStruck` — an
  acknowledged in-code gap. The ward never takes that path, but close the gap
  anyway: spirits/pillars/constructs dying without `HandleUnitDeath` also
  means no memorials, no honored dead, no construct-loss registration for
  those units. Two lines, removes a whole class of future objective bugs
  (and a present class of silent ones).

### 3.5 Enemy AI vs the ward — v1 ruling

No new behavior key. Enemies already target lowest-effort kills via their
planners; a 0-speed ward is naturally attractive to `melee_hunt_wounded` and
`melee_target_highest_hp` variants. For encounters that need harder pressure,
author them with a `waves` line and note the intent: **ward-seeking AI is a
single new `BehaviorKey` (`hunt_ward`) deferred until a playtest shows the
default planners ignore the ward.** Do not build it speculatively.

---

## 4. Presentation

1. **Banner objective line** — third `Label` in `CombatUI.BuildTopBanner`'s
   VBox (`CombatUI.cs:347-362`), `SetObjectiveText(string)` modelled on
   `SetPhaseText` (`:626`) **including the `_pending*` + `IsBuilt` replay
   pattern** (`:97-132`) — the audit warns anything pushed before the deferred
   build silently no-ops. Content examples: `"Protect the Anchor"`,
   `"Survive — round 5 / 8"`, `"Hold the circle — breaches 1 / 2"`. The
   in-code comment already reserves this slot for V4's context strip; the
   objective line *is* that strip's first tenant.
2. **Zone rendering** — `objectiveHighlighted` flag beside
   `deploymentHighlighted` (`HexTile.cs:106`) + one lerp branch in the
   `RefreshVisualState` compositor (`:734`), asserted once at combat start and
   correctly restored by every `RefreshVisualState` call thereafter. Copy the
   memorial pattern's separate `Label3D` pip (`HexTile.cs:769-789` precedent)
   for the zone's anchor tile so the objective survives highlight suppression.
   A second `MovementZoneRenderer` for an animated border is a polish item —
   note that `CombatManager` clears the existing one at `:2176`, `:2565`,
   `:389`, so a shared instance is not an option.
3. **Deployment intel** — `BuildEnemyIntel` (`:4077`) reads only
   `pendingEnemySpawns`; append one synthetic row when waves exist:
   `"Reinforcements expected — round 3, round 6"` . Objective text also shows
   during Deployment.
4. **Wave arrival** — `AppendActionLog` line + banner flash (reuse the
   `── Round {n} ──` log idiom at `:2169`).
5. **Telemetry** — `CombatTelemetry.BeginFight` gains an optional
   `objectiveKind` arg; `EndFight` unchanged (win-bool + rounds already
   suffice).

---

## 5. Rewards and routing (unchanged, verified)

`EncounterRouter.OnCombatFinished(bool)` is objective-blind — victory is
victory. Gold/splinters by tier as today. `CardRewardScreen` flow untouched.
The finale director reads outcomes exactly as specced in
`convergence_finale_spec_v1` §3 — no changes needed there for objectives.

---

## 6. First content (the "player has learned it" requirement)

The finale must showcase mechanics the player already knows. Before the
Convergence uses any of this, ship each kind once in ordinary play:

| Mission | Kind | Where |
|---|---|---|
| Warfront intervention, defend side | `hold_zone` + 1 wave | The pending-warfront deploy (`StrategicView.ResolveReturnedWarfrontIntervention`) — currently a reskinned kill-fight; becomes "hold the breach line." |
| Shard-zone sanctum defense | `survive` + waves | One authored variant per shard zone gate fight — "the vault wakes." |
| A campus eclipse defense | `protect` (the beacon) | `CalendarState.ScheduleEclipseInLunations` + `EclipseOmen` — the audited never-implemented "eclipse resolves as campus defense battle" seam (`CalendarState.cs:23`), which this substrate finally makes buildable. |

Three authored encounters, one per kind. This is deliberately thin — it is
onboarding, not a content pass. The mission-type *variety* pass (escort,
city maps, hazards, per-region objective flavors) stays Phase G/H.

---

## 7. Implementation order

| Step | Contents | Ends runnable as |
|---|---|---|
| **O1** | Data model + loader + carrier ride-along; wave tick + `SpawnRegistryUnit` placement + intent replan; spawn sizing; `DeclareVictory/Defeat` extraction; ruling-4 scan amendment; legacy summon `OnDied` hygiene fix; banner objective label + wave announce. | Wave-fight missions (annihilate + waves) playable end to end. |
| **O2** | `survive` kind: rounds check at the boundary, countdown banner. | Survive missions. |
| **O3** | `protect` kind: ward spawn/flags/exclusions, death hook. | Protect missions. **O1–O3 unblocks the finale's Fracture + Restoration Threshold (convergence spec v1.1).** |
| **O4** | `hold_zone` kind: zone build/render, breach counting, intel row. | Hold missions (warfront defense). **Not finale-blocking** — can land after I2 if pressed. |

Each step is small enough to compile and play the same day it's written —
which, per build_order_v4 principle 6 and the standing Phase E precondition,
is exactly how this must land: **no O-step starts until Phase E's compile of
the 07-29/07-30 backlog is done**, and every O-step ends in a played fight,
because this track touches the one file where an unverified change poisons
everything downstream.

---

## 8. Explicitly out of scope (decisions, not omissions)

- Escort (moving ward + destination) — substrate-complete, content later.
- World hazards in combat (`ApplyHazardDamage` exists at `:2846` and already
  runs; *new* hazard kinds are Phase E1–E3 environment work).
- City battle-maps — terrain recipes (E-track), orthogonal to objectives.
- Multi-objective stacking, optional bonus objectives, timed-in-seconds
  anything, mid-combat objective *changes* (the finale director sequences
  whole combats instead — see convergence spec §1).
- Ward-seeking AI (`hunt_ward`) — deferred pending playtest evidence.
- Enemy-side objectives (enemies protecting something) — nothing needs it.
