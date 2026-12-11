# Session log — 2026-08-05 — Turn-order ruling + three combat patches

## The question

"Other games have an initiative score for play order. Should Fractured Arcana? There's no
safeguard that each player unit actually moves in a turn."

## Ruling: NO initiative system. The second half is a UX gate, not a turn-order problem.

**Reasons, in order of weight:**

1. **The player already has perfect initiative control over their own side.** Free ordering
   of your own units inside the player phase is the substrate cross-unit card combos need.
   An initiative system deletes that affordance and hands it to a sort function.
2. **The informational job initiative does is already done by the intent-cycle telegraph**
   (`IntentCycle`, `IntentCycleIndex`, `CurrentIntent`). We chose "telegraph *what* they'll
   do" over "reorder *when* they do it" (`combat_ui_v2.1` P2). These are substitutes.
3. **`build_order_v4` principle 7** — no new system until the campaign has an ending. A turn
   engine rewrite is the largest possible violation of that gate.
4. **Cost.** Per-unit resources (AP, mana, hands) would port fine. The cost is every
   phase-scoped global: shield zeroing, `ProcessStatusEffects`, `ApplyEnemyActionTax`
   (deliberately ordered last), `PhaseTileTurnsRemaining`, `RedirectAllTurnsRemaining`,
   `EnemySpellCostIncrease`, Almanac/Foretold ticks, Bulwark's `!HasAttackedThisTurn`, and
   every Chronomancer time effect (`ExtraActivationPending`, `PostponedTurns`,
   `NegateNextAction`, `ExtraTurnPersistentEffect`, `ChannelDelayRemaining`) — all of which
   are cheap *because* a turn is a side.

**Recorded for later:** the one additive version is card-borne initiative (the Gloomhaven
model — an initiative number printed on the committed card, so the player *bids* order).
Our cards already carry the top/bottom-half structure. It needs a commitment phase, so it is
a v2.0 conversation.

**Also ruled:** the idle-unit safeguard must be a WARNING, never a hard block. Bulwark's
brace (`CombatManager.cs`, EndPlayerTurn) rewards a unit that did not attack — a hard
requirement would make one of our own tags unplayable.

---

## Patches shipped

### 1. Glyph / memorial tick cadence — REAL BUG, party-size scaled

`StartPlayerTurn` had `State.Memorials.Tick()` and `State.Glyphs?.Tick(State)` **inside the
per-player-unit foreach**. `GlyphManager.Tick` decrements `DurationTurns` and fires
`StartOfTurn` glyphs on any enemy standing on one — so with a three-unit party every timed
glyph expired at 3× rate and every StartOfTurn glyph dealt its damage three times. Invisible
in solo testing; silently rebalanced the whole Enchanter/Weave school against headcount.

Moved to after the loop, before `PruneDeadUnits` (so a glyph kill still prunes on the same
frame). Every other global in that method was already outside the loop.

### 2. Enemy activation order is now explicitly SPD-descending

`RunEnemyTurn` took `enemyUnits.ToList()` in list order. That was *already* speed-ordered,
but only by accident: the spawn placer sorts `pendingEnemySpawns` by `BaseSpeed` to assign
tiles nearest the player centroid, and `enemyUnits` inherited it. Mid-fight reinforcements
append at the tail regardless of speed, so a spawned-in scout activated after a siege
bulwark. Now sorted at the head of `RunEnemyTurn`. `OrderByDescending` is stable, so a fight
with no reinforcements produces the identical sequence to before.

### 3. End Turn confirm gate

First press warns and names untouched units; second press commits. Disarmed at turn start
and on any unit selection.

"Untouched" = full AP **and** `Mana >= MaxMana` **and** `TilesMovedThisTurn == 0`. Mana is in
the test because **card casts cost no AP** — only `TryMoveTo`, martial attacks and stance
switches bill to AP (verified: `TrySpendAP` has exactly three call sites). `>=` not `==`
because `GainMana` is explicitly uncapped and the Mana Crystal passive can overfill at turn
start. Accepted gaps: a genuinely free cast reads as idle; an `action_tax`ed or
frozen/stunned/bound unit reads as having acted.

### 4. Auto-advance + Tab prefers ready units

`MaybeAdvanceToReadyUnit()` hands selection to the next unit that can still act, called from
the two player action seams (completed move, resolved martial attack). Guarded against
stealing focus during a priority window, a pending two-step aim, outside the player turn, or
while the current unit is still ready.

**`IsReadyToAct` is deliberately not "has AP":** an arcane unit at 0 AP with mana and a hand
can still cast. Advancing off one would be worse than never advancing. Martials have no
second economy, so AP alone answers for them.

`CycleSelectedUnit` (Tab / Shift-Tab, already bound) now cycles the ready set, falling back
to all living units once the party is spent.

---

## Verification

**No compile.** No .NET SDK in the session container and the egress proxy blocked both the
Ubuntu archive and the Microsoft build feed; npm and PyPI parser packages were blocked too.
This is static verification only — `build_order_v4` principle 6 is NOT satisfied. **Build in
Godot before trusting these.**

What was actually checked:

- A C#-aware brace/paren/bracket scanner (handles line + block comments, char literals,
  verbatim `@""`, interpolated `$""` with `{{`/`}}` and holes) reports all three touched
  files balanced. Validated against untouched `Unit.cs` as a control.
- Brace-depth at each new member: `_endTurnConfirmPending`, `IdlePlayerUnits`,
  `OnEndTurnPressed`, `IsReadyToAct`, `MaybeAdvanceToReadyUnit`, `CycleSelectedUnit` all at
  depth 1 (class scope). `State.Memorials.Tick()` now at depth 2 — method body, outside the
  foreach (which would be depth 3). This is the direct confirmation that patch 1 landed.
- Every referenced symbol resolved against source: `Stats.BaseSpeed` (set from
  `StartBaseSpeed`, Unit.cs:498), `TilesMovedThisTurn` (reset in `StartTurn`, accumulated in
  `TryMoveTo`), `UnitDeckData.Hand`, `IsMartial`, `DisplayName`, `SetHintText`,
  `using System.Linq` present in both files.

**Smoke test.** Three-unit party, one Enchanter glyph with a 3-turn duration: it must survive
three ROUNDS, not one. Press End Turn with an untouched companion: `⚠ <name> hasn't acted —
End Turn again to confirm` in the log, second press commits. Spend a martial's last AP:
selection should jump. Field a reinforcement wave and confirm the fastest new arrival
activates in speed order, not last.

---

## Found, NOT fixed — need a ruling

1. **`Stats.HasMoved` is never assigned `true` anywhere in the codebase.** Declared
   (Unit.cs:37), read twice in `CombatManager` (the Aimed stance gate, "Aimed requires no
   movement this turn"), never written. **The Aimed restriction is dead code** — Aimed never
   blocks regardless of movement, and is strictly better than designed. Fix is either to set
   it in `TryMoveTo` (and reset it in `StartTurn`, which it currently is not) or to retarget
   the gate at `TilesMovedThisTurn > 0`, which is already maintained correctly. The second is
   cheaper and has no new state.
2. **`Stats.HasActed`** is reset in `StartTurn` but set true in exactly one place
   (`Effect.cs:851-852`, alongside zeroing AP). It is not a general "this unit acted" flag
   despite the name. Either rename it to what it is or make it general — as-is it is a trap
   for the next person who needs an acted flag.
