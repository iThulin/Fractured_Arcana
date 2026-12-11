# Session log — 2026-07-21 — Enemy-mechanic rework: Step 1 (wire dormant mechanics into the main combat loop)

## Context / the gap
Investigation confirmed the enemy-mechanic rework was **built but never shipped**. The intent AI
(`CombatManager.EnemyIntents.cs`) fully implements six behaviors — `charge`, `bulwark`,
`immobile`/turret, `pack`, `scout`/flank, and `melee_hunt_wounded`/stalker — and the debug launcher
(registry-driven over `UnitRegistry.AllIds`) could field them. But the six `debug_*` fixtures were
referenced in **zero** region pools and zero archmage pools. Real encounters draw from
`EncounterPoolLoader` → region `encounterPools` (549 slots, 100% the five generics) + archmage
`FactionEncounters` (only `conductor_honored_dead` carried a tag: `pack`). Net: only `pack` ever
reached real play, via one archmage. Charge/bulwark/turret/scout/stalker were dead content behind a
dev menu. **It was a data gap, not a code gap** — `EncounterPoolLoader.TryResolveId` already resolves
any unit id; nobody authored the units into pools.

## What Step 1 did
Chosen approach (user ruling): **biome-themed variants, all 15 regions.**

Created **18 new shippable units** in `Data/Units/` as **pure reskins of the six tested `debug_*`
stat blocks** — identical stats / `behaviorKey` / `behaviorTags`, only name/color/intel/theme differ,
so zero tuning risk; region `enemyDifficultyMult` handles scaling. Roster:
- charge: `beast_direboar` (Dire Boar), `downs_lancer` (Baron's Lancer), `cinder_charger`, `frost_tusk`
- bulwark: `clockwork_bulwark`, `manor_shieldsworn` (Shieldsworn), `basalt_sentinel`
- pack: `dire_wolf`, `carrion_hound`
- scout/flank: `crag_ambusher`, `tidewrack_raider`, `dust_raider`
- stalker (`melee_hunt_wounded`): `mire_lurker`, `frost_stalker`, `mirage_hunter`
- immobile/turret: `bolt_sentry`, `archive_ward`, `basalt_spitter` (Ember Spitter)

Wired them into **all 15 region `encounterPools`** via surgical text insertion (added-lines-only diffs;
a full JSON re-dump would have rewritten `0.60`→`0.6`). Placement is thematic: flankers/stalkers into
**ambush** tiers, bulwarks/turrets into **siege** tiers, chargers/packs into **battle** tiers; each
region got ~3 new compositions mixing new units with generics. Necromancer-affinity `hollow_mire` and
the wildlife regions (`frontier_wilds`, `jade_coast`, `verdant_deep`) lean into stalker/pack.

## Result / verification
- 15 region files changed, **666 insertions, 0 deletions** (purely additive).
- 32 unit files total (14 original + 18 new); **696 pool slots**, 108 now field mechanic units; all 18 used.
- Static validation mirroring `UnitRegistry` rules PASSED: every pool token resolves (unit id or legacy
  alias), every `behaviorKey`/`behaviorTags`/`role` legal, abilities ≤2, archmage pools still resolve.
- NOT run in-engine (no headless Godot here). Smoke test TODO: open the Combat Debug Launcher (now lists
  all 32 units) and play a run per region tier.

## Deliberately NOT touched
- Fragment-guardian bosses (`ExpeditionManager.BuildGuardianEncounter`) + `EncounterPoolLoader`
  fallback still fight pure generics — that's **Step 3 (bosses)** territory.
- Debug `debug_*` fixtures left in place (harmless dev fixtures).
- Changes are uncommitted in the working tree (user to review/commit).

## Next (agreed plan, in order)
- **Step 2 — enemy wizard depth.** `generic_wizard`/`PlanWizard` is a single two-turn channel→release
  nuke (shallow but already spawned 116×). Give the enemy caster 2–3 distinct spells (tile-debuff,
  ally ward/heal, short teleport-blast). High ROI: reaches every fight, no spawn-table work.
- **Step 3 — build one boss end-to-end.** Zero `role:"boss"` units exist and there is no phase-
  transition logic; `Role="boss"` is only a nameplate marker. Substrate exists (triggered-ability
  stack w/ `onDeath`/`onAllyDeath`, reaction windows, half-specced boss HP frame). Add a phase-
  transition hook + one authored boss (start with a fragment guardian), reusing the conductor
  ability pattern (`deathburst`/`requiem`). Note: `shield_self` and `apply_bleed` handlers are coded
  but unused — free ability vocabulary for bosses.
