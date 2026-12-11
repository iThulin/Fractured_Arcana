# Session log — 2026-07-12 — Q2 + Q3 rebuild after the parallel-development disaster

## What happened
Recovering from the earlier catastrophe where `device_stage_files` served stale cached copies while the user committed in parallel, clobbering the `{Studied, Reflex}` speed refactor and dropping `ItemDefinition.GoldValue`. Tree had been surgically restored to `def730d`. This session rebuilt **Q2** (item passives on the U3 trigger bus) and **Q3** (overworld traversal-resistance passives) cleanly on top.

## Q2 — committed as `23459b0 [feat] Rebuilt Q2 commit`
Six files: `ItemDefinition.cs` (+`Trigger`, `ItemAbility` class, GoldValue preserved), `ItemDatabase.cs` (`ResolvedLoadout.Abilities`, BuildForRun trigger routing), `Unit.cs` (`ItemAbilities`), `CombatManager.Triggers.cs` (generalized `QueuedTrigger`, `BuildTriggeredEffect` shared dispatcher, `ItemShieldSelfEffect`/`ItemBleedOnAttackEffect`, spawn/attack/aura helpers), `CombatManager.cs` (5 wire-in edits + bleed tick), `CampusScreen.cs` (demo grant). User confirmed compiles + runs.

## Q3 — rebuilt this session, delivered + written to working tree (uncommitted at session end)
§4b traversal-resistance package. **Key discovery:** Q3 `.cs` code was NEVER committed anywhere (not in `a7e372a`); it survived only as stale cached copies in the device-bridge, which turned out to be my original pre-disaster implementation. Extracted the real code from those and grafted onto the current committed tree.

Files:
- `ItemDefinition.cs` — `public string PassiveParam = ""` (Pathfinder terrain arg).
- `ItemDatabase.cs` / EquipmentLoadout — `ResolvedLoadout.{CorruptionWard, HazardWard, Pathfinder}`; BuildForRun parses `corruption_ward`/`hazard_ward`/`pathfinder` keys BEFORE the Q2 trigger block and enum path (overworld items are combat-inert); party-sum accessors `PartyCorruptionWard()`/`PartyHazardWard()`/`PartyPathfinder(terrain)`.
- `OverworldMovementCost.cs` — `StepCost(...)` gains `int pathfinderReduction = 0`, floor-1 preserved.
- `OverworldPartyToken.cs` — preview passes `PartyPathfinder(...)` so highlighted cost == cost paid.
- `ExpeditionManager.cs` — HazardWard reduction (`Max(1, drain - PartyHazardWard())`); 5-arg StepCost with Pathfinder; CorruptionWard cap (`ward = Min(PartyCorruptionWard(), tier*2)`, `Max(1, drain-ward)`); new `CorruptionTierAt` (30/60/90 banding); `[PartyResist]` deploy readout.
- Item JSONs (already on disk, committed): `wardstone_amulet` (corruption_ward 3, Trinket), `cinderweave_cloak` (hazard_ward 2, Armor), `trailwardens_compass` (pathfinder Swamp 1, Trinket).

Verification: mount-independent diff (git-HEAD blob vs written file) confirmed ExpeditionManager delta is PURE Q3 — no non-Q3 code touched. All Q3 symbols cross-file consistent; no dead `PlaySpeed` literals; GoldValue preserved; Q2 intact.

## CRITICAL device-bridge lessons (for any future session editing this repo)
1. **`device_stage_files` can return STALE cached copies** — it even misreports byte counts. NEVER trust a staged copy as a baseline. Verify against `git show HEAD:<file>` (git object store is reliable) or bridge `device_list_dir` sizes.
2. **`device_bash` working-tree reads lag after a `device_commit_files` write** — `cat`/`wc`/`git diff HEAD` serve stale pre-write content for minutes. The BRIDGE (`device_list_dir`, `device_commit_files` result) is authoritative immediately; the git OBJECT STORE (`git show <ref>:<file>`) is always reliable. To diff a just-written file vs HEAD reliably: `git show HEAD:file > temp`, stage the temp (new file = not cached), diff in cloud.
3. **Protocol:** git is source of truth for high-churn files; read via `git show HEAD:` before editing; write back with `device_commit_files` + strict `expectedMtimeMs` guards; the USER commits (Claude hands over reviewed changes, does not `git commit`).

## Standing items / next
- User to build + run Q3 checks (see `docs/q3_verification.md` predictions), then commit the 6 Q3 `.cs` files. Do NOT commit `_to_delete/` (temp) — delete it.
- `a7e372a` (broken item-rework commit) is buried under `23459b0`; optional cleanup via interactive rebase later.
- Deferred §7b families (EssenceWell→S1 Essence pool, Chartwright/Provisioner→silhouette/rest knobs, court items→dispatch-takes-gear) remain gated on their host systems.
- Q4–Q5 (city markets, blighted items, relics, enchanting) not started.
