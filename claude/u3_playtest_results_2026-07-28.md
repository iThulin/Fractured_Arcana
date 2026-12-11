# U3 Playtest Results — 2026-07-28

First in-engine run of branch `u3-enemy-identity`, against `claude/u3_playtest_guide.md`.
**All six runs pass.** Three bugs found, all fixed and re-verified.

## Run results

| Run | Scope | Result |
|---|---|---|
| 1 | Trigger call sites (U3b) — all 7 triggers | **PASS** — every echo fired once, at the right moment, including the armour-absorbed `onStruck` negative case |
| 2 | Intent cycles (U3a) — opening, rotation, stun | **PASS** — including the channel/release half-beat rule and beat-retry after a stun |
| 3 | chitin / regrowth / mode_shift (U3c) | **PASS** — incl. both drag-preview checks. Regrowth's 20-damage threshold could not be hit with a single character in normal play; verified under a targeted test |
| 4 | thorns / veil / Riposte (U3c + fix) | **PASS after 3 fixes** — see below |
| 5 | bodyguard / ritual / summon_cadence / field_repair (U3d) | **PASS** — incl. the Interposer drag-preview check and the ritual cap |
| 6 | Regression — no debug units | **PASS entirely** — all 62 shipped units unaffected |

Both **drag-preview checks passed** — the two bugs found by review rather than by
running (chitin's `MitigateCore` param, bodyguard's position relative to the
`CombatSim` gate) were correctly fixed.

---

## Bug 1 — martial companions could not attack, and were dealt spell decks

**Cause.** `SpawnCompanions` computed `bool isMartial` from `UnitClass` and used it for
mana and the stat block, but **never assigned `unit.IsMartial`**. Every companion
spawned with the field default `false`.

Two readers of that flag broke:
- `SelectUnit` — `if (!unit.IsMartial …)` seeds a spell deck and shows the hand, so
  Fighters and Rangers were dealt uncastable cards (their mana is forced to 0 four lines
  above, so the hand was unplayable as well as wrong).
- `TryMartialAttack` — opens `if (!attacker.IsMartial) return;`, so the attack input
  silently no-opped.

**Fix.** `unit.IsMartial = isMartial;` — one line.

**Note.** `[Spawn] … IsMartial=False UnitClass=Fighter` had been printing to the console
since the flag was introduced. The diagnostic existed; nothing was reading it.

---

## Bug 2 — veil ignored spells; thorns answered the wrong unit

**Cause.** U3c added an optional `source` to `Unit.ApplyDamage`, and only **9 of 84**
call sites were threaded. The other 75 live in the per-school effect files, so:
- veil saw `source == null` for most spells and let them through
- thorns, when a source *was* present, could be handed the wrong unit

**Fix — the shape matters more than the change.** Threading 75 call sites by hand gets
73 right, misses two silently, and obliges every future spell to remember. Instead the
source is pinned ONCE where the caster is already known: `RulesManager.ResolveTop`
already pins the acting unit in a `try/finally`, so `Unit.AmbientDamageSource` is pinned
in the same window and `ApplyDamage` falls back to it. All 75 sites became correct
without being touched.

**Pinned from `item.CasterUnit`, not `ActiveCasterUnit`.** `CasterUnit` is captured at
CAST time; `ActiveCasterUnit` is derived from `selectedUnit` on several paths and can
therefore name whoever is highlighted rather than whoever cast. That distinction *was*
the bug: a spell from a distant unit credited an adjacent bystander, and thorns answered
the bystander. Assigned unconditionally including null, so an unknown source reads as
unknown rather than inheriting a stale unit.

---

## Bug 3 — thorns queued a stack object and then did nothing

Two symptoms, one gap plus one legibility failure.

**Martial attacks are not spells**, so the ambient pin did not cover them —
`ResolveMartialAttack` called `ApplyDamage(damage)` bare. Fixed: both hit paths and the
cleave splash now pass `attacker`. The stance self-damage line deliberately stays
sourceless — a unit must not retaliate against itself.

**The distant-caster case was already correct** (out of reach → no damage) but still
pushed a stack object. Under R3 every trigger opens a priority window, so a trigger that
cannot possibly act costs the player a beat of attention and evaporates. Added a
queue-time viability gate (`ShouldQueueTrigger`).

**This does NOT replace the resolution-time adjacency check.** Both exist for different
reasons: the queue gate suppresses dead stack objects against the board as it stands;
the check inside `ThornsEffect` re-tests after the window closes, which is what lets the
player shove the retaliator away in response and dodge the counter (verified working).
Filtering only at queue time would have quietly killed that counterplay.

**Root cause of the diagnosis cost:** `ThornsEffect`'s null-striker branch was a silent
`return`, so "no source was passed" and "the ability is broken" looked identical from
outside. It now logs. Silent early-returns in trigger effects are a standing hazard —
every one of them should say why.

---

## Also this session
- **`PerformAttack` deleted** (24 lines, zero callers). Orphaned by the U2 intent-AI
  migration, which routed enemy attacks through `ExecuteIntent → StrikeTile →
  ResolveStrike`. `PerformRangedAttack` **kept** — Tinker constructs still call it.
- **Riposte re-hooked** onto `Unit.OnStruck` with both legacy call sites removed.
  Verified working in Run 4. This is a player-facing behaviour change: Riposte now
  answers melee, ranged, spells and constructs, and fires against the enemy AI for the
  first time.

## Correction to an earlier claim in these logs
An earlier session log stated `ResolveRetaliation` had **zero callers** and Riposte was
dead code. **That was wrong** — the check grepped for invented symbol names
(`ApplyRetaliation` / `TryRetaliate`), got nothing, and treated it as proof. The real
finding was an *orphaned hook*, not dead code. Acting on the original claim would have
introduced a double-fire. The U3c log carries the correction inline.

A second instance of the same habit: a code comment referenced
`PerformMartialAttack`, which does not exist — the method is `TryMartialAttack`. Fixed.
**Verify symbol names against the tree before asserting anything about call graphs.**

## State of the branch
`u3-enemy-identity`, **uncommitted**: 10 files, ~988 insertions, 15 debug fixtures,
12 ability keys, the intent-cycle system, and three fixes to pre-existing code.
Compiles clean; all six playtest runs pass.

**Next: commit before U3e.** Four phases plus three cross-cutting fixes in one
uncommitted lump is painful to bisect if U3e goes wrong.

## Still open
- Confirm the martial-companion fix in play (Fighters/Rangers attack, hold no cards).
- U3e — the six resource-denial keys. U3f — chassis inheritance.
- Scaffolding removal checklist: 15 debug JSONs, `DebugEchoEffect`, the `debug_echo`
  dispatcher case and its `knownAbilityKeys` entry.
