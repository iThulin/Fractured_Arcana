# Session log — 2026-07-21 — Step 2: per-school enemy casters

## Goal
The enemy "wizard" (`generic_wizard`/`PlanWizard`) was a single two-turn channel→release nuke with a
fixed `slowed` rider — shallow, though already spawned ~116×. User ruling: **per-school enemy casters**
(not a shared 3-spell kit). Turn the one nuke into 8 school-flavored signature blasts, keeping the fair
2-turn channel→release telegraph (locked tile, visible glyph).

## Design — 8 signature releases (all reuse PROVEN, symmetric statuses)
Status system verified symmetric: `ProcessStatusEffects` runs on BOTH player and enemy units, so
enemy-applied DoT/control ticks on the player. burn=3/turn, bleed=2/turn (fixed in code, no magnitude
stat); slowed/rooted halve/zero reach read-side; stunned skips the action; poisoned drains max HP
permanently. `StrikeTile` has no armor-pierce param → Arcanist is a pure high-damage nuke instead.

| casterSpell | School | Unit | atk (pre +3) | Release rider |
|---|---|---|---|---|
| ember    | Elementalist | Ember Adept      | 8  | victim `burn` 2 |
| chrono   | Chronomancer | Hourglass Magus | 7  | victim `slowed` 2 |
| grave    | Necromancer  | Grave-Caller    | 8  | victim `poisoned` 1 (permanent drain) |
| thorn    | Druid        | Thornspeaker    | 8  | victim `rooted` 1 |
| mind     | Adept        | Mind-Render     | 6  | victim `stunned` 1 |
| arclance | Arcanist     | Arclance Savant | 11 | none (raw damage) |
| geas     | Enchanter    | Veil-Witch      | 8  | victim `bleed` 2 |
| forge    | Tinker       | Forge-Warden    | 7  | ward most-wounded ally +3 armor |

All share the `generic_wizard` chassis (HP12, spd1, arm0, rng5, pref4, `behaviorKey ranged_charge`).

## Code changes (4 edits, all localized)
- `UnitDefinition.cs`: added `CasterSpell` string field (JSON `casterSpell`, default "").
- `Unit.cs`: added `CasterSpell` property.
- `CombatManager.cs` (spawn ~L4147): `unit.CasterSpell = def.CasterSpell;`.
- `CombatManager.EnemyIntents.cs`: `ExecuteChannelRelease`'s hardcoded `slowed` rider replaced by
  `ApplyCasterRider(enemy, victim)` + new `ApplyCasterRider` (per-school switch; `default` = legacy
  `slowed` 1 so `generic_wizard` does NOT regress) + `MostWoundedAlly` helper (Tinker ward target).

## Content
- 8 caster unit JSONs in `Data/Units/` (`caster_*`).
- One battle composition each, placed in the caster's `schoolAffinity` region(s): Elementalist→Obsidian
  Waste, Chronomancer→Boreal March, Necromancer→Hollow Mire, Druid→Wilds/Jade/Verdant,
  Adept→Ashfeld/Convergence, Arcanist→Glacial/Sunken Archive, Enchanter→Amber Downs/Tidewrack,
  Tinker→Cogwork/Dustreach/Crags. Casters mixed with Step-1 themed melee + a generic.

## Verification
- JSON: 40 units total; all 8 casters placed + used; every region token resolves; `casterSpell`
  values legal; casters all `behaviorKey ranged_charge`. PASSED.
- C#: exact-match edits, brace/paren balance = 0 across all 4 files, methods structurally placed
  between ExecuteChannelRelease and ExecuteGuardIntent, all referenced symbols exist.
- NOT done: full compile (no .NET SDK on device, no network there). **Needs an editor compile + a
  debug-launcher smoke test** — field each `caster_*` and confirm its rider lands.

## Telegraph note
Spell identity is conveyed by the named unit + its `intelDescription` (scout/inspect) + the threat
tile + a per-rider action-log line on release. The channel-start log was left generic (kept edit
surface tight); could name the spell later if playtest shows players can't read the threat.

## Next — Step 3 (bosses)
Zero `role:"boss"` units exist; no phase-transition logic (Role=boss is only a nameplate). Substrate
exists: triggered-ability stack (`onDeath`/`onAllyDeath`), reaction windows, half-specced boss HP
frame, and unused `shield_self`/`apply_bleed` ability handlers. Plan: add a phase-transition hook +
one authored boss (start with a fragment guardian), reusing the conductor ability pattern.
