# Post-Cast Player Choice — v1

*Fractured Arcana · the machinery behind "choose", "look at the top N", "in a direction
you choose". Written 2026-07-28 against `u3-enemy-identity` @ `fed4874`.*

---

## 1. The problem

Every card whose text asks the player to decide **after** the card is cast was stubbed.
`ScryEffect`'s own doc comment admitted it: *"Full card-selection UI is future work."*

A census of `rules_text` across 164 cards found ~10 blocked, and they do **not** want one
solution. The test is *when the information the player needs comes into existence*:

| bucket | example | where it belongs |
|---|---|---|
| **(a) exists at cast time** | "push it in a direction you choose", "move a construct up to 3 tiles" | **targeting** |
| **(b) exists only at resolution** | "look at the top 3, keep 1" | **a continuation** |
| **(c) recurs during the enemy turn** | "at the start of each enemy turn, you choose where each enemy moves" | unscheduled |

Building one mechanism for (a) and (b) would have been a mistake: (a) needs no rules
change at all, and (b) cannot be solved without one.

---

## 2. Bucket (a) — two-step targeting

`TargetSet.Items` is already `List<object>`, and `TryCastWithTargets` already accepts a
set that CombatManager builds from the drop. So this is an **input-layer feature wearing
a targeter's clothes**: no change to `IEffect`, `Resolver`, or the stack.

- `SelectTwoStepTarget` (abstract) → `SelectUnitThenTileTarget`, `SelectUnitThenDirectionTarget`.
  Filters: `enemies_only`, `friendlies_only`, `constructs_only`.
- JSON: `{"type": "unit_then_direction", "range": 6, "enemies_only": true}`
- **Convention: `Items[0]` = victim `Unit`, `Items[1]` = chosen `TileData`.** One reader
  (`TwoStep.Read`) so the ordering cannot drift between effects.
- Effects: `push_aimed` (walks the chosen axis, stops on the first blocker, applies
  `collision_damage`), `move_to_tile` (relocates, optional `ends_turn`).

**Why both picks at cast time is the correct model, not just the cheap one.** This engine's
stack is MTG-derived: targets are chosen when the spell is cast and are public from that
moment. Three things follow, all wanted — a Reaction can respond to *where* the push is
going; the R22 drag preview can model the outcome, which it structurally cannot do for a
choice made after resolution begins; and nothing in the rules layer changes.

**The drop is replayed, not split.** On the first pass the case validates the victim and
returns without casting. The second click sets `_twoStepChoice` and re-enters
`OnCardDroppedOnTile` with the original arguments, so the ~200-line
validate/preview/cost/stack/telemetry tail runs exactly once, on the complete TargetSet,
down the path every other card takes. Nothing about casting is duplicated — that is the
only reason it was safe to touch that method.

Cancel is free (Esc, right-click, or an illegal tile): nothing has been paid.

---

## 3. Bucket (b) — the choice continuation

`IEffect.Resolve` returns `void` and `Resolver.ResolveTop` is synchronous, so an effect
**cannot** await player input. Two ways out:

- **Make resolution async.** Correct in every case; blast radius is every effect class and
  every call site.
- **Publish a request and finish in a callback.** Chosen — and it is already this
  codebase's idiom for this exact shape. `GameState.OnSummonRequested` and
  `GameState.OnDrawCards` are both "the rules layer asks, CombatManager answers". This is
  the third.

### Flow

1. The effect does the irreversible part it *can* do (reveal cards off the pile, held out
   of the deck), builds a `CardChoiceRequest` with a continuation, leaves it in
   `GameState.PendingChoice`, and returns.
2. `SequenceEffect` sees the slot filled and **chains** — see below.
3. `Resolver.ResolveTop`, after the effect loop and after the caster/damage-source pins are
   restored, calls `GameState.DispatchCardChoice`.
4. CombatManager builds a modal picker. On confirm, `request.Complete(picked)` runs the
   continuation.

### The ordering trap, and why it is closed in code rather than in content

A continuation by definition runs after its effect returned — so in `[scry, draw]` the draw
would happen **before** the player chose. Not hypothetical: **five of the nine authored
scry sequences have steps after the scry.**

The tempting fix is a rule — *a choice effect must be the last step of its sequence* —
enforced in the loader. That is a constraint on the **content** to work around a limitation
of the **code**, and it would be violated by the first person who forgot.

Instead `SequenceEffect` folds its own remaining steps into the request's continuation and
stops. Ordering is preserved by construction.

### Invariants

- **A request is only ever a request.** If nothing services the seam — headless, AI cast, a
  test — `DispatchCardChoice` takes `DefaultPick()` and the game continues. A question
  nobody can answer must never wedge a fight.
- **Degenerate requests show no UI.** Picking N of N is not a decision; it auto-resolves.
  Same rule R3's auto-pass applies to priority windows.
- **`CombatSim.Active` short-circuits before anything moves.** The drag preview replays real
  effects; a preview that popped a modal would be unusable, and one that moved cards would
  corrupt the deck on hover.
- **Cards cannot be lost or duplicated.** Both destination lists are drawn from the same
  `revealed` list, whatever the UI hands back.
- **`Complete` is one-shot.** A continuation that ran twice would draw twice.
- A second request in one resolution **queues** rather than clobbering, and dispatches
  directly from the continuation — by then the Resolver has cleared the slot and stopped
  looking at it.

---

## 4. Bug found: `scry` had three param vocabularies and the loader read one

| authored | cards | was |
|---|---|---|
| `look` / `keep` / `discount` | Chronomancer | read correctly |
| `look` / `draw` | Arcanist | **`draw` never read** — `{"look":4,"draw":2}` silently became `keep:1` |
| `count` | Worldshaper | **neither key read** — `{"count":2}` silently became `look:3, keep:1` |

All three are honoured now. `draw` is an alias for `keep`. `count` selects the **reorder**
mode: look at N, put the picks back on **top**, bottom the rest, nothing to hand.

No card JSON needed editing for scry — the existing data simply started working.

---

## 5. Still not true to their text

- **`chronomancer_precognition`** — "Keep 1 (**costs 1 less**), discard the rest." The
  discount is unimplemented and now *says so in the log* rather than silently doing
  nothing: a per-card cost reduction needs a per-card modifier field, and
  `NextSpellCostReduction` is single-use and global, so it cannot express "this specific
  card costs 1 less". Also: the rest go to the **bottom**, not the discard pile.
- **`chronomancer_prophecy`** — "set 2 aside. **Next turn** they're in hand and cost 1
  less." Currently they go to hand **immediately**. This is a delayed-hand mechanic, closer
  to the Almanac than to scry.
- **`enchanter_charm_drift` tiers 3–4** — mass push still uses `push_to_glyph`, which
  *teleports* onto the nearest glyph rather than pushing N tiles. Fixing it needs an
  AoE-aware aimed push.

---

## 6. Not built

- **Bucket (c)** — "you choose where each enemy moves" is a persistent effect that hijacks
  enemy movement for player input during the enemy phase. Different problem again.
- **"Choose a card in your hand"** (`PerfectCardEffect`) — a *hand* choice, not a
  *revealed-pile* choice. The request type carries `Candidates`, so pointing it at a hand is
  small, but the continuation semantics differ.
- The picker renders name / cost / rules text, **not** real `CardUi` instances. Those are
  scene objects bound to the hand container's drag-drop and affordability plumbing;
  borrowing one into a modal drags all of that in.
