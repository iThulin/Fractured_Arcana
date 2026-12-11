# Combat C6: reach becomes an extraction (spec v1, 2026-11-25)

Status: BUILT in the Windows checkout (`D:\Development\Fractured Arcana`, branch `combat/c3-posts`), uncommitted, on top of the uncommitted C5 withdraw work. Not compiled, not played.

Follows `docs/combat_c2_reach_and_field_board_v1.md` (the reach objective) and `docs/combat_c5_edge_withdraw_v1.md` (unit-by-unit withdraw). The stage numbers here are build order. They no longer match the stage table in `docs/combat_overhaul_v1.md`.

## 0. Why

Owner (2026-11-24): "I could also see some mission in which you deploy to an area and have to make your way to a specific extraction point."

The reach objective (C2) was already that mission in everything but its ending: you deploy on one side, the enemy holds the middle, the marked ground is on the far side. It was won by standing on the marked ground at a round boundary. C5 then added a real way to leave the board. Two rules for "getting out" in one game is one too many, and C5 left a gap: withdrawing units lowered the count reach needed. C6 joins them. The overhaul doc's own table already read "Units that exit leave the fight."

The case against: reach was built and passed its play test two days ago, and this changes how it is won. A reach fight is now longer by at least one action point per unit, and a unit that arrives on the exit with no action points has to survive a round standing on it.

## 1. Defaults taken by Claude (open to overrule)

| # | Question | Built |
|---|---|---|
| EX1 | What is the far exit? | The reach objective's marked ground, unchanged in place and size. Gold outline as before, plus the green exit outline. |
| EX2 | How is the fight won? | Half the party, rounded up, has left by the far exit, and the wizard is one of them. Judged the moment a unit leaves, not at the round boundary. |
| EX3 | What is "the party" for that count? | Party units still standing on the board plus every unit that left by either exit. The fallen do not count. Sending units back the way they came does not lower the number. |
| EX4 | What if the wizard was never fielded, or fell? | The wizard condition is dropped. The count alone decides. |
| EX5 | What if the wizard leaves the way you came in? | The objective cannot be met. The banner says so. The fight can still be won by killing everything, or left. |
| EX6 | Units still on the board when the count is met | The fight is won at once. They are treated as following, as in C2. |
| EX7 | Can you still retreat by the deployment tiles in a reach fight? | Yes, wherever Withdraw was already offered (field fights, or the debug box). Those units do not count toward the objective. |
| EX8 | Reach fights where Withdraw was not offered | The button is shown anyway, with the far exit as the only exit, because it is how the objective is met. |
| EX9 | Cost and gates | The same as any withdrawal: 1 action point, your turn, round 2 or later, no enemy next to the unit, one press. |

## 2. Rules as built

- `WithdrawOffered` is now true in every reach fight. The old test is `RetreatOffered`.
- `ExitTiles()` in a reach fight is the objective zone, plus the deployment tiles when `RetreatOffered`.
- `WithdrawUnit` notes whether the unit stood on the far exit (`_leftThrough`), then calls `NoteReachExit`. When the count is met the objective victory is latched and `CheckCombatEnd` declares it, like every other objective win.
- An empty board is a withdrawal only when no objective win is latched.
- The round-boundary check `EvaluateReachBoundary` is removed.
- The warden posted on the marked ground (C3) now guards the exit. A unit cannot withdraw while an enemy is next to it, so the warden denies the tiles around itself until it is drawn off or killed.

## 3. Player-facing text (instruction)

Banner: "Leave by the far exit (gold outline): 1 / 2 of your party out. [leader] must be one of them. Move a unit onto it, select it and press Withdraw (1 action point)."

Leader variants: "Your leader is out." or "Your leader left the way you came in, so this cannot be met."

Line above the Withdraw button in a reach fight:

| Situation | Line |
|---|---|
| On the far exit | "Withdrawing costs 1 action point. [name] leaves by the far exit, counts toward the objective and cannot come back." |
| On the far exit, and this meets the objective | "Withdrawing costs 1 action point. [name] leaves by the far exit. That meets the objective and wins the fight." |
| On a deployment tile | "Withdrawing costs 1 action point. [name] leaves the way you came in, does not count toward the objective and cannot come back." |
| On a deployment tile, last unit | "[name] is your last unit on the board. Withdrawing costs 1 action point and ends the fight: the objective is not met, no rewards, no Anchor spent." |

Default objective label: "Leave by the far exit". The warden's log line now reads "guards the far exit". One name: far exit (the objective's exit), exit (any exit).

## 4. Files

| File | Change |
|---|---|
| `CombatManager.Reach.cs` | counting and banner rewritten: `OnFarExit`, `WizardOnBoard`, `CountReach`, `NoteReachExit`, `ReachMetIfLeaves`, `ReachBannerLabel`. `CountReachParty`, `ReachNeeded`, `EvaluateReachBoundary` removed. Board setup unchanged. |
| `CombatManager.Outcome.cs` | `RetreatOffered`, `WithdrawOffered`, `_leftThrough`, `_reachExitTiles`, `DeployTiles`, reach lines in `WithdrawCostLine`, the reach hook in `WithdrawUnit` |
| `CombatManager.Objectives.cs` | the round-boundary call removed, default label |
| `CombatManager.Posts.cs` | one log string |

No change to the board setup, the encounter router, the outcome record or the save graph. A reach win is still `Victory` with end kind `Objective`, so the guard approach "slip past" reads it as before.

## 5. Known gaps

- The developer comments in several files still say "marked ground". Player text does not.
- `docs/combat_c2_reach_and_field_board_v1.md` still describes the old ending.
- Outside the field, an emptied board with the objective unmet ends as a withdrawal, which the older readers treat as a fight not won.
- The warden's reach against a 19-tile exit has not been looked at. It may deny too little or too much.

## 6. Verification owed (Magos)

1. Debug launcher, reach box ticked, Allow Withdraw not ticked: the Withdraw button shows. The far exit has gold and green outlines. The deployment tiles have none.
2. Stand on the far exit at a round boundary: the fight does not end. The banner reads 0 of N out.
3. Withdraw a companion from the far exit: the banner count rises, the log says it left by the far exit, the fight goes on.
4. Withdraw the wizard when that meets the count: the line above the button says it wins the fight, and it does, with enemies still alive. Rewards as for a C2 reach win.
5. With Allow Withdraw ticked: the deployment tiles are outlined too. A unit that leaves there does not raise the count, and the number needed does not drop.
6. Wizard leaves by the deployment tiles: the banner says the objective cannot be met.
7. A unit next to the warden on the far exit: "An enemy is next to [name]."
8. Field: slip past a guard post. Result as in C2b, and the units that left keep the health they left with.

## 7. Next

- Seize: work K points, then carry out by the exit. Reuses this exit.
- Enemy runner: an enemy that leaves by its own exit to raise an alarm.
- Destroy: break K marked objects.
