# Gap report — 2026-07-27 — Do expedition encounters actually field the new enemies?

Read from the working tree at `~/Development/Fractured_Arcana` (HEAD `861b5e9`, clean).
Note: the project's GitHub-synced copy of `EncounterPoolLoader.cs` in the RAG index is **stale**
(it still shows the pre-`UnitRegistry` `Enum.TryParse<EnemyArchetype>` version). Trust the repo.

## Verdict
The **plumbing is fully migrated** — nothing is hardcoded to the five original archetypes at the
engine level. The problem is **data coverage and draw priority**: the paths that fire most often
resolve to generics, so in play the new roster is close to invisible.

## Engine path (all clean)
- `EncounterPoolLoader.BuildDefinition` / `PickFromArchmage` → `UnitRegistry.TryResolveId(token)` →
  `EnemySlot(unitId, mult)`. Any unit id or legacy alias resolves.
- `CombatManager.QueueEncounterFromContext` → `UnitRegistry.Get(slot.UnitId)` → `PendingEnemySpawn.Def`
  carries the full `UnitDefinition` (behaviorKey, behaviorTags, abilities, casterSpell, tint, label).
- `EnemyArchetype` survives only in `UnitRegistry` (alias table), `UnitDefinition`, and
  `CombatManager.EnemyIntents` — no spawn site constructs one.

## Content census
40 unit JSONs = 5 generic + 6 `debug_*` + 18 mechanic variants + 8 `caster_*` + 3 `conductor_*`.

Region `encounterPools`, 15 regions, **741 slots**:

| token class | slots | share |
|---|---|---|
| legacy generic aliases (`Soldier`/`Ranger`/`Wizard`/`Defender`/`Brute`) | 590 | 79.6% |
| 18 mechanic variants | 136 | 18.4% |
| 8 per-school casters | 15 | 2.0% |

`Pick()` draws uniformly over **compositions**, so the number that matters is P(composition contains
≥1 new unit):

| tier | comps with a new unit | P |
|---|---|---|
| skirmish | 3 / 48 | **6.2%** |
| battle | 30 / 90 | 33.3% |
| siege | 15 / 60 | 25.0% |
| ambush | 12 / 42 | 28.6% (**dead — see below**) |

11 of 15 regions have **zero** new units in `skirmish`; 3 have zero in `ambush`.

## The four leaks, in order of impact

1. **Archmage faction pools are 100% generic except Necromancer.** All 8 `Data/Archmagi/*.json`
   `factionEncounters` blocks are authored; only `Necromancer` uses the `conductor_*` units. The
   other seven field pure `Soldier/Ranger/Wizard/Defender/Brute`. And the archmage pool has
   **priority** (`archDef ?? regionPick`).
2. **Patrol interception always draws the archmage pool, with no chance roll.**
   `ExpeditionManager:1429` — if the tile's kingdom has an archmage, `PickFromArchmage` is called
   unconditionally and its skirmish groups always resolve, so the region pool never backstops.
   Patrols in claimed territory are therefore ~100% generic outside Necromancer land.
   POI combat (`:1247`) does roll `ArchmageFactionChance` (0.35–0.45; Chronomancer 0.0), so e.g. a
   Druid kingdom POI fight is `0.40 × 0 + 0.60 × 0.333` ≈ **20%** chance of any new unit.
3. **All boss encounters are hardcoded generics.** `ExpeditionManager.BuildGuardianEncounter`,
   its twin `CampusScreen` copy, and `ResolutionEncounterBuilder.BuildOverthrowCombat` all use
   string arrays of `"Brute"/"Wizard"/"Defender"/…`. Consistent with "Step 3 (bosses) not started."
4. **`EncounterTier.Ambush` is never requested.** No caller anywhere sets it; the only tiers used are
   Skirmish (patrols), Battle (POIs/Identify), Siege (warfronts), Boss (hardcoded). 42 authored ambush
   compositions — 12 of them the flanker/stalker showcase — are unreachable data.

Corollary: the 8 per-school casters occupy 15 of 741 slots (2%) against 131 `Wizard` slots, all in
battle tier only. Step 2's work is effectively unshipped.

## Cheapest fixes, ranked
1. Author the 18 mechanic variants + 8 casters into the seven non-Necromancer archmage
   `factionEncounters` blocks (school-matched: Tinker→`bolt_sentry`/`clockwork_bulwark`,
   Druid→`dire_wolf`/`beast_direboar`, Elementalist→`cinder_charger`/`basalt_spitter`, …). Pure data.
2. Backfill region `skirmish` pools — currently the single biggest generic reservoir the player sees.
3. Either route ambush encounters (patrol interception is literally called "patrol ambush" and uses
   Skirmish) or fold the ambush compositions into the tiers that do fire.
4. Swap `"Wizard"` → school-matched `caster_*` in region pools where the region has a school affinity.
5. Bosses: replace the hardcoded arrays with authored ids once Step 3 lands.

Confidence: **high** on the code paths and the counts (measured); **moderate** on relative
in-play frequency of patrol vs POI combat (not instrumented — `CombatTelemetry.BeginFight` already
logs `def.Id` + the threat labels, so a single playtest run would settle it).
