# Session Log — 2026-07-29 · Card Audit v1, Implemented

*Implements `claude/card_audit_v1_2026-07-29.md` in full — alterations #1–18, full
Tinker upgrade trees, all six §6.2 additions, and the wip-batch promotion. 62 files,
**all written to the working tree** (uncommitted — review with `git diff`; the
desktop bridge dropped mid-session and delivery completed after it reconnected;
`audit_changes_2026-07-29.zip` in the chat is a pre-Tinker-tree snapshot and is
superseded by the committed files). NOT compiled — build in Godot first, same
caveat as the previous pass.*

## Rate changes (audit §6.1 #1–9)
Chain Lightning 6+2+2 (T1 7+3+3) · Vein Tap +2 · Flash Freeze AoE damage 2 (T1 3),
freeze radius kept · Necrotic Surge 4 (T1 6) · Sap 4 (T1 6) · Eruption 6 (T1 7) ·
Conduit Feedback 3×constructs max 12 · Memorial Wave spares Strong memorials
(base + T2/T3, new `spare_strong` param) · Adept Cataclysm 5 (T1/T2 6).

## Renames (#10–13) + text fixes (#14, #16, #17)
Grave Road (ex-Hollow Step, Price of Knowing) · Blink Between (ex-Sidestep,
Misdirection) · Gravity Well (ex-Convergence, Tectonic) · Unmaking (ex-Cataclysm,
Primordial) — T1 "+" names updated to match. Chainflex says WHOSE units it links.
Spell Fracture is an honest flat "+2 charge" (T3 → ×3). **Arcane Drift's movement
now exists**: `move_per_spell_cast` grants `Stats.BonusMoveRange` (+ new
`charge_per` honoring the T4 patch that was silently dead).

## Postpone cap (#18)
`PostponeEffect.TryPostpone` — a unit already Delayed cannot be postponed again
until it pays the turn. Shared by PostponeEffect and SkipEnemyTurnEffect, in code
not content, so future postpone cards inherit the cap.

## Tinker upgrade trees — FULL, all 21 cards (expanded from T1-only on request)
Every Tinker card now has the complete 7-node tree (T1 both, T2/T3/T4 top+bottom
branches), matching the 7.0-node average of the other schools. Channeling and the
campus upgrade loop now work for the school at every tier. Branch design follows
the school's four archetypes: siege tiers push summon stats/count, conduit tiers
deepen links and singularity payoffs, sacrifice tiers grow scuttle/salvage +
Schematics, support tiers stack repair/etch/doctrine. Enablers: `summon` gained
`hp_bonus`/`damage_bonus` (unit stats live in the registry, unreachable by field
patches — this is the knob tiers patch; bases pre-seeded with 0s so patches
overwrite rather than depend on the applier adding keys). Wire Trap replaced by
**Bolt-Hole** (swap with a construct within 3; `swap_units` gained `with_caster`).
A cumulative field-path validator (applies tiers in order, asserts every dotted
patch path exists in the tier-N-patched structure) caught 10 stale paths where a
wholesale replacement at T2/T3 changed the shape a T3/T4 numeric patch pointed at
— all fixed; validator left in the session record as the pattern for future trees.

## New cards (§6.2, all ready, each with a T1)
`druid_root_step` (teleport to living tile — the pool's only zero-mobility cell,
closed) · `arcanist_counterweave` (the school's one Reflex defense) ·
`elementalist_cinder_read` (cantrip; gas-out valve) · `chronomancer_borrowed_mana`
(+2 now, repay next turn — new `mana_debt` leaf + persistent, forgiving floor-0
repayment) · `druid_deadfall` (harvest→mana, capped; Vein Tap's ramp rehomed where
it costs board — `harvest_growth` gained `mana_per`/`mana_cap`).

## Promotions
All 8 selection cards (Appraise, Blueprint Requisition, Pivotal Moment, Grimoire
Dive, The Wood Provides, Remembrance, Contingency Glyph, Elemental Convergence)
→ **ready**, each with a T1 (Blueprint Requisition now full 7-node). **Undertow
stays wip** — its top half's cast-trigger redirect predates this work and is
untested. Pool now 176 ready / 1 wip.

## Found and fixed along the way
`memorial_or_spirit_nearby` (Unfinished Business) had **no case** in
CheckCastRequirements — unknown requires keys fall through the switch and silently
pass, so the card's gate never existed. Implemented target-relative (memorial or
friendly spirit within 2 of the target) + `FirstTargetTile` helper. Schema
`requires` enum extended with the four authored-but-undocumented keys.

## Verification
All 177 card JSONs parse; schema errors on touched files: 0 (pool total 49, all
pre-existing drift, down from 80 at session start). Tinker tree field paths
validated cumulatively across tiers: 0 errors. C# delimiter balance + symbol
cross-reference pass. Nerf numbers re-computed from the JSON post-edit.

## Note for the playtest guide
The audit's §7 measurement plan assumed the wip batch stays benched; with the
promotions shipped, add: selection-modal turn-time (item 11) now applies to the
base pool, and Deadfall/Borrowed Mana join the economy-outlier watch list. Tinker
progression questions are back IN scope — the school now has a full tree to
measure. Two Tinker tiers worth an early balance glance: Deploy Cannon T3 "Rapid
Emplacement" (1-mana cannon) and Blueprint Requisition T3 "Priority Requisition"
(0-mana tutor) — both are aggressive by design to give the school reasons to
climb, and both are one-field reverts if they overperform.
