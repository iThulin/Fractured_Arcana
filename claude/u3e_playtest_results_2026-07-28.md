# U3e Playtest Results — 2026-07-28

Branch `u3-enemy-identity`. Against `claude/u3e_playtest_guide.md`.
**All runs pass.** Two passes: the first found one deadlock and drove three design
changes; the second is green end to end.

## Run results

| Run | Scope | Result |
|---|---|---|
| 0 | Priority-window deadlock fix | **PASS** |
| 1 | `tithe_aura` | **PASS** — after the card-face UI fix |
| 2 | `redact` (now exiling) + `hand_cap` | **PASS**, including the two fielded together |
| 3 | `school_grudge` with `school: "player"` | **PASS** |
| 4 | `action_tax` | **PASS** |
| 5 | `binding_geas` | **PASS** |
| 6 | `overdraw_ward` | **PASS** |
| 7 | Ritardando / `EnemySpellCostIncrease` | **PASS** |
| 8 | Regression | **PASS** |

---

## Bug 1 — the enemy phase deadlocked on a keypress

**Symptom.** The fight hung on the enemy-phase banner after a companion was struck.

**Cause — three independent defects, all pre-existing R3 code, none from U3e.**

Godot's default action map puts **Space in BOTH `ui_select` and `ui_accept`**. So one
press of the obvious "get on with it" key fired two handlers:

1. `Pass()` — the *rules-engine* priority pass. It has nothing to do with the R3 trigger
   window, whose exit condition is `_priorityPassed`. The player's most natural input
   silently did nothing.
2. `ResolveTop()` — the *debug* resolver, which drained the stack out from under the
   open window. (The tell in the log is `Resolving top… (stack size before: 1)`, the
   debug line, where a healthy fight prints `[Stack] Resolving …` from the drain loop.
   There was also no `[Priority] passed` line — the window never closed.)
3. `OpenTriggerPriorityWindow` then had no exit. Its loop runs until `_priorityPassed`,
   and its only auto-close branch is gated behind `!stopSet` — with **Stop on enemy
   triggers ON**, which the playtest guide instructs, that branch is unreachable.
   `DrainTriggerStackAsync` awaited a window that could never close, `enemyPhaseRunning`
   stayed true, and the phase never ended.

**Fix — all three, because each is independently wrong.**
- The window hard-bails when `State.Stack.IsEmpty`. Priority is priority *over something*.
- The debug resolver refuses while `_priorityWindowOpen || _triggerDrainRunning`. A debug key must not be able to corrupt the rules loop.
- `Pass()` routes to `OnPriorityPassPressed()` while a window is open. Space now means pass.

**This was reachable from the day U3b landed.** Last session's Run 4 simply never pressed
the key.

---

## Bug 2 — the tithe was invisible in the hand

`CardUi.HalfBaseColor` compared `half.ManaCost` — the **printed** cost — against available
mana, and the pip printed the same number. Under a `tithe_aura` both were wrong: the card
showed a price the player would not pay, *and* a half they could no longer afford still
read as castable. An earlier claim in this session that the greying "worked correctly"
was wrong.

**Fix.** `DeckUiManager.SetEffectiveCostProvider`, wired by CombatManager to
`ManaCost.EffectiveAmount` — the same function the rules engine pays with, so the hand
and the engine cannot drift. Pips render the taxed number in `UITheme.Warning` (amber);
`DangerDim` red is left to mean "cannot afford", because *inflated* and *unaffordable*
are different facts and need different colours.

---

## Design changes driven by play

### `redact` was mechanically free — it now exiles
The hand refills to `MaxHandSize` at every turn start, so a discard cost the player a card
of *selection* and zero tempo, and the card returned in two shuffles. It now goes to a new
`UnitDeckData.ExilePile`, which `Reshuffle` never touches: one card is permanent attrition
against a 10-card deck.

### `hand_cap` added — the tempo half, as its own key
Reducing `MaxHandSize` needed almost no new machinery, because its two existing readers
already are the mechanic: `DiscardOverflowCards` (end of turn, oldest first — which *is*
the card the player has been saving) and `DrawToFull` (start of turn). Recomputed from a
new `BaseMaxHandSize` every aura pass, so restore-on-death is free. Floored at 1: unlike
`action_tax` there is no "stand somewhere else" answer to a global aura.

### `school_grudge` resolves against the caster's own school
A fixed `school` param is either always-on or never-on depending on the run, since most
decks are one school with splashes — a coin flip made at authoring time. The literal
`"player"` now resolves **per cast, against the casting unit's own school**. A splashed
off-school half does not feed it, so playing your splashes is the counterplay. Explicit
schools remain authorable; the validator accepts both.

**Watch in tuning:** because it resolves per caster, a mixed party feeds one grudge from
several directions. The key is meaningfully stronger in a 3-unit party than solo.

---

## Also fixed
Camera and selection stayed parked on a companion that had just died — most visible when
`binding_geas` killed one mid-move, since the player was looking straight at it. Selection
now moves to the next living companion, **deferred** and gated to the player turn with no
window open: `HandleUnitDeath` runs inside `ApplyDamage`, so a synchronous reselect could
swap the active deck out from under a cast or fight the priority window for the selection.

---

## The real finding — there is no post-cast player-choice machinery

Run 8 surfaced it: every card whose text asks the player to decide **after** the card is
cast is currently stubbed.

- **Scry** — "look at the top N, keep M" draws the top M with no choice. `ScryEffect`'s own doc comment admits it: *"Full card-selection UI is future work."*
- **Displacement to a chosen space or direction** — `PushEffect`/`PullEffect` compute the destination geometrically (directly away from / toward the caster). Nothing lets the player aim it.

**These are two different problems and should not share a solution.** The distinguishing
question is *when the information the player needs comes into existence*:

**(a) Information exists at cast time — aimed displacement.** The destination is knowable
before the card reaches the stack, so under this engine's MTG-derived rules it belongs in
**targeting**, not resolution. `TargetSet.Items` is already `List<object>` and
`TryCastWithTargets` already accepts a TargetSet that CombatManager builds from the drop —
so this is an **input-layer change only**: drop on the victim, enter a pick-destination
mode, second click, build `TargetSet{victim, destTile}`, cast. No change to `IEffect`, the
Resolver, or the stack. It is also *more correct*: the destination becomes public
information a Reaction can respond to, and the R22 drag preview can model it (a preview
cannot model a choice made after resolution begins).

**(b) Information does not exist until resolution — scry.** The player cannot choose
before the effect runs, because the cards are not revealed yet. This genuinely needs a
pause mid-resolution, and `IEffect.Resolve` is `void` on a synchronous `Resolver.ResolveTop`.

Two ways out:
- **Make resolution async** (`Task ResolveAsync`). Correct long-term; blast radius is every effect class and every call site.
- **Pending-choice continuation** — and this is already the codebase's idiom. `GameState.OnSummonRequested` and `GameState.OnDrawCards` are exactly this shape: a callback seam on GameState that an effect invokes and CombatManager services. A `GameState.OnChoiceRequested` would let the effect publish a request (the candidates, how many to pick, a continuation) and return; CombatManager's **already-async** resolution loops open the modal and await it the same way `OpenTriggerPriorityWindow` already awaits `_priorityPassed`.

Two sharp edges for the continuation approach, worth stating before anyone builds it:
- A continuation runs *after* its stack item finishes, so later steps of a `sequence` would execute before the choice is made. Rule: a choice effect must be the last step of its sequence, enforced in the loader.
- Any choice-requesting effect must no-op under `CombatSim.Active`, or hovering a scry card pops a modal during the drag preview.

---

## State of the branch
`u3-enemy-identity`, **uncommitted**: 12 files, ~1,085 insertions, 7 new debug fixtures,
7 new ability keys, and three fixes to pre-existing code (the priority deadlock, the
`CardUi` cost read, dead-unit selection). Compiles clean; all runs pass.

**Commit before U3f.**

## Still open
- Rule the §7a / §8 contradiction — three line units carry Axis A keys and now fail validation.
- Tuning. `binding_geas` 2/move and `hand_cap` −2 are the two most likely to be wrong.
- `RegisterSummonHandler` wires neither `OnDied` nor `OnStruck` — Riposte is silent on spirits, constructs and bonded wildlife. Pre-existing; wants its own pass.
- Post-cast player choice, per above.
- Scaffolding removal checklist is now **23** `debug_*.json`.
