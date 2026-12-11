# Combat C5: withdraw unit by unit, by the exit (spec v3, 2026-11-25)

Status: BUILT in the Windows checkout (`D:\Development\Fractured Arcana`, branch `combat/c3-posts`, on top of `96c631d`), uncommitted. Not compiled, not played. The file keeps its v1 name. v1 specced "the leader reaches any edge and the whole party leaves", which was overruled before it was built. v2 had two presses and a free exit. v3 is one press and a cost of 1 action point.

Follows `docs/combat_c1_break_withdraw_outcome_v1.md` (section 2.2, which this replaces) and `docs/wide_surround_v1.md` (section 6).

## 0. Rulings (Magos)

2026-11-24:
- **Each unit has to reach the exit itself.** Nobody is carried out by another unit's position.
- **The exit is a specific place**, related to the deployment zone. A mission may name its own exit instead (deploy in one place, fight to an extraction point).
- **Staged exit.** Each unit leaves at will and for good, as in XCOM or Age of Wonders. The fight goes on for the rest.

2026-11-25:
- **One press.** No confirm step.
- **Leaving costs movement.**

Defaults taken by Claude, open to overrule:

| # | Question | Built |
|---|---|---|
| EW1 | What is the exit? | The player's deployment tiles, all of them, outlined in green for the whole fight. |
| EW2 | When can a unit leave? | Your turn, round 2 or later, nothing resolving, the unit selected, standing on an exit tile, no enemy next to it, and 1 action point left. |
| EW3 | What does "costs movement" mean? | 1 action point, the price of one move (`WithdrawActionPointCost`). A unit that spent its last action point walking to the exit leaves next turn. |
| EW4 | Health | A unit that leaves keeps its current health. The half-health penalty of C1 is gone. |
| EW5 | When does the fight end as a withdrawal? | When the last party unit on the board leaves. Also when every unit still on the board falls after the wizard has left. |
| EW6 | What if the wizard is still on the board and everyone left on it falls? | Defeat, as today, even if a companion left earlier. Otherwise sending one companion out would cancel every defeat. |
| EW7 | Summons, constructs, structures, the ward | Cannot leave. They do not keep the fight going once the party is gone. |
| EW8 | Enemies | Do not use the exit in this stage. |

## 1. Rules as built

**Party unit.** A living unit with a companion id (the wizard or a companion) that is not a structure or the ward.

**Exit tiles.** `ExitTiles()`: a mission's own set when `SetExitTiles` was called, otherwise the player spawn zones' tiles. Nothing calls `SetExitTiles` yet. It is the seam for the extraction mission.

**Withdrawing one unit** (`WithdrawUnit`):
1. 1 action point is spent.
2. Its health is written out at once (the wizard's to `PlayerSession.WizardExpeditionHP`, a companion's to `ExpeditionHP`), because the victory and withdrawal tails only carry out units still on the board.
3. Its armed reaction and its conduit links are dropped.
4. It is lifted off the board (`Unit.LiftFromBoard`, the call the castle defence already uses) and removed from `playerUnits` and `State.UnitsInPlay`. It is not killed: no death triggers, no memorial, no downed state, no "ally down" event.
5. If no party unit is left on the board, the fight ends: `DeclareWithdrawn`. Otherwise the next living unit is selected.

**Ending.** Result `Withdrawn`, end kind `Withdrew`, no Anchor, no rewards, the expedition continues. Unchanged from C1. Companions who fell on the board are downed as in any fight.

**Winning after some left.** Units still on the board can still win. Victory pays out as normal. The units that left keep the health they left with.

## 2. Player-facing text (instruction)

The button always reads "Withdraw". Because there is no confirm step, the line above the enabled button states the cost and the consequence before the press.

| Situation | Line above the button |
|---|---|
| Not your turn | "You can withdraw on your turn." |
| Round 1 | "You can withdraw from round 2." |
| Something resolving | "Finish the current action first." |
| Nothing selected | "Select a unit to withdraw it from the fight." |
| A summon or structure selected | "[name] cannot withdraw. Select one of your party." |
| Not on an exit tile | "Move [name] to the exit (green outline) to withdraw." |
| Enemy adjacent | "An enemy is next to [name]." |
| No action point | "[name] has no action points left. Withdrawing costs 1, like a move." |
| Enabled, others remain | "Withdrawing costs 1 action point. [name] leaves with its current health and cannot come back. The fight goes on." |
| Enabled, last unit | "[name] is your last unit on the board. Withdrawing costs 1 action point and ends the fight: no rewards, no Anchor spent." |

One name: withdraw (the action), exit (the place). "Action point" must match the word the unit bar uses for that pool. Check in play.

## 3. Files

| File | Change |
|---|---|
| `Scripts/Systems/Combat/Core/MovementZoneRenderer.ExitZone.cs` | new: `ShowExitZone`, `ClearExitZone`, exports `ExitColor`, `ExitWallHeight` |
| `Scripts/Systems/Combat/Core/CombatManager.Outcome.cs` | withdraw section rewritten: `IsPartyUnit`, `PartyOnBoardCount`, `WithdrawingUnit`, `ExitTiles`, `OnExitTile`, `SetExitTiles`, `WithdrawalStandsOnWipe`, `WithdrawActionPointCost`, `WithdrawCostLine(unit)`, `WithdrawUnit`. `InPlayerDeployZone`, the half-health loop and the armed state removed. `WithdrawLeader` kept for the reach objective. |
| `Scripts/Systems/Combat/Core/CombatManager.cs` | `CheckCombatEnd`: a wipe after the wizard left declares a withdrawal |

No change to `CombatUI`, the outcome record, the router, the expedition code or the save graph.

## 4. Known gaps and risks

- **A misclick ends the fight.** One press on the last unit leaves with no rewards and no undo. The line above the button is the only warning.
- **Stale references to a unit that left.** It is alive and off the board. It is out of the two unit lists, but an enemy intent planned against it before it left, a status with a source, or an aura list could still hold it. Watch the first enemy turn after a unit leaves.
- **Reach objective.** It needs half the living party on the marked ground. Withdrawing units lowers that count. Not addressed.
- **Objective defeat** (the ward dies) after units left is still a defeat, and the defeat rules apply to the whole party, including units that left.
- **Troop lines** have no companion id, so they cannot withdraw.
- **The outline** sits at tile height with depth testing off. On blended ground it may float or sink a little.
- The wizard's end health for the router is corrected only in the withdrawal tail, not in the victory tail (its one reader is the duel, where Withdraw is not offered).

## 5. Verification owed (Magos)

1. Field fight: the deployment tiles keep a green outline after deployment. Exams, the castle defence and guardian fights show none.
2. Round 2, a companion selected on an exit tile with an action point, no enemy adjacent: the cost line shows. One press. The companion is gone from the board and the unit bar, the log says it withdrew, the next unit is selected, the fight continues.
3. A unit that used its last action point to reach the exit: disabled, "has no action points left". Enabled on the next turn.
4. The enemy turn after a unit leaves runs with no error and nothing targets it.
5. Win the fight with the rest: rewards as normal. On the field the companion that left has the health it left with.
6. Withdraw every unit: the fight ends "Withdrawn", no Anchor spent, nobody wiped.
7. Withdraw the wizard, then lose the companions still on the board: "Withdrawn", those companions downed.
8. Withdraw one companion, then lose the wizard and the rest: defeat, as before.
9. A summon selected: "cannot withdraw".
10. A reach fight: the banner still names a leader after the wizard leaves.

## 6. Next

- Extraction mission: an objective that calls `SetExitTiles` with a zone away from the deployment tiles. Decide whether leaving by it counts as a win.
- Enemy runner goal, using the same exit idea on the enemy's side.
- Whether Withdraw should cost a day (carried from C1).
