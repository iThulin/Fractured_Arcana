# Session log — 2026-07-21 (part 4) — Warfront expeditions: siege pool + stronghold objective

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8.
**UNCOMMITTED.** Follows `session_log_2026-07-21_warfronts_intervention.md`.

## Goal
Make a warfront intervention *feel* like relieving a siege: fight the region's `siege`
encounter pool and give it a real objective, tying intervention success to it.

## What was built
**Siege-tier combat.** A warfront-intervention expedition now forces `EncounterTier.Siege`
for both POI combat (`OpenScoutReport`) and patrol ambushes (`CheckPatrolCombat`), instead
of Battle/Skirmish. Heavier authored compositions (`warlord_retinue`, `war_machine`,
`overwhelming_force`…) and, via `EncounterRouter.DensityForTier`, Dense combat maps.
`EncounterPoolLoader.Pick` already falls back safely if a region lacks a siege pool.

**Break-the-siege objective.** The run's objective is to defeat the besieging stronghold —
realized as: win a combat during the warfront run. On the first won fight,
`CycleState.WarfrontStrongholdCleared` is set and a toast fires ("The siege breaks — extract
to secure the front."). The deploy banner states the objective.

**Success gate.** Intervention success (the ±swing in `KingdomTickSimulation.ApplyIntervention`)
now requires **stronghold cleared AND extracted alive** — fleeing without breaking the siege,
or dying at the front, is a failed intervention. Previously success was just "extracted".

## Key design choice
"This is a warfront run" is read from the already-serialized `cycle.PendingWarfrontId`
(not a transient PlayerSession flag), so it — and `WarfrontStrongholdCleared` — survive the
deploy → combat-scene → return round-trips and a quit. `_isWarfront` is derived once per
`_Ready`.

## Files (3)
- **`Scripts/Data/SaveState/CycleState.cs`** — `bool WarfrontStrongholdCleared`.
- **`Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs`** — `_isWarfront` (from
  `cycle.PendingWarfrontId`); siege tier on the POI + patrol picks; objective deploy banner;
  stronghold-break hook on the won-combat path.
- **`Scripts/Systems/Strategic/StrategicView.cs`** — reset the flag on intervention deploy;
  success = extracted && stronghold cleared; reset on consume.

## Verify (static only — no .NET SDK on cloud box)
Braces/parens/brackets balanced on all three. **In-engine confirm owed:** deploy into a ⚔
warfront → banner shows the siege objective; combat draws siege compositions on Dense maps;
first win fires the "siege breaks" toast + sets the flag; extract → `ApplyIntervention` with
success=true (Defend repels / Seize flips to guild / Aid speeds the fall); flee without a win
or die → success=false, bar swings against the side.

## Follow-ups (flagged)
- Objective is "win any fight" (robust: patrols always spawn). Tighten to a **spatial
  Stronghold POI** (a guaranteed set-piece at the front, per run_structure's "+1 Stronghold
  landmark") once a transient window-POI injection path exists — that's the remaining piece
  of the Warfront-region archetype.
- Aid/Defend still lack faction-standing consequences (council system); guild-held provinces
  still lack a Political-lens tint. Siege reward tuning (gold/splinters at Siege tier) unchecked.
