# Session log, 2026-11-02: Standing Orders O1b, the quest and its Next line

**Asked:** "ok everything works. Lets continue with the build." That was after O1a and its fix played clean. Next in U19's order (as corrected by D140) is O1b.

**Delivered:**
- O1b, written to the Windows checkout at about 12:11 your time, over `62a17c0` ("Started overworld prologue section", your commit of L2, W1, O1a and fix 1). The session was linked to the Windows machine by then, not the Mac. Every base blob matched `62a17c0`, every anchor matched once, and the eleven results match the copies checked here by hash. The two new files went to their places directly and were checked by hash after.
- Decisions D157 to D165, in section 6 of `docs/standing_orders_o1_interval_rules_v1.md`.

## What it does

- **The quest Standing Orders** (Eternal) opens when the interval begins. Its five objectives are the five chapters:
  1. a fire (done at once, since the interval begins at the gate);
  2. provisions (the store);
  3. a quorum;
  4. a doorway;
  5. standing orders.
- **The top bar's Next line** names the first step not yet done while the interval walks. The first lunation's line steps aside meanwhile and comes back after, where it still has steps.
- **Clicking the line** picks the castle and says where the step's place lies. Example: "The Academy's field store: 6 tiles to the northeast of the castle." The orders step opens the Grand Hall once the door is set.
- **The quest log** lists Standing Orders first while it is walked, as a checklist. Done steps read as their results ("A fire: the castle is lit and out of the gate").
- **The top bar's date** reads "Before the first new moon" while the interval walks.
- **The skip's machinery** (U17): the finish is noted on this computer (`user://interval_completed.txt`), and `SkipOffered` and `Skip` are ready for the gate (O2).
- **The door can be set mid-walk** (`Interval.SetDoor`, for O5): the home and the dock open and the castle berths at home, while the moon stays held for the founding.
- **Debug** (Guild panel, Debug Mode, PROLOGUE):
  - **Walk the Interval** now starts the quest over too.
  - **Next Standing Order** does the current step as its chapter will: the store and the quorum are ticked, the door is set, the orders are adopted.
  - Both save and open the map.

No new save struct: the quest's state is flags on the ledger.

## How it was checked

- The C# lexer is clean on all twelve C# files, and the quest JSON parses.
- Every member the new code names was read in the tree: `WorldData` (`Settlements`, `SettlementAt`, `HexDistance`, `InBounds`), `PlayerSession`, `QuestTracker` (`SyncCompletions`, `CounterProgress`), the `FirstLunation` members, `FocusForce`, `OpenHomeRoom`, `SayInterval`, and `Charters.GrandHallId`.
- Both em dash greps are empty on the Windows checkout. Added lines are ASCII except section rules, arrows and the existing bullet and middle dot. There are no CRs and no git lock files.
- Not compiled: there is no .NET SDK in either shell.

## Your steps

1. Build. Thirteen paths in `git status`: eleven changed, two new.
2. Load the game, go to the title screen's Guild Hall, and tick Debug Mode. Then VERIFICATION, **Assert Round-Trips**. The interval's block should show "The quest: PASS" and end "RESULT: ALL PASSED. The interval round-trips clean, and its quest checks out."
3. PROLOGUE, **Walk the Interval**. On the map:
   - The top bar reads "Before the first new moon", and the Next line reads "Next: Refuel the castle at the Academy's field store".
   - The log has `[Standing Orders Assert] PASS`.
   - Click the Next line: the castle is picked, and a line says where the store lies.
   - The quest log lists Standing Orders first, with the fire done.
4. Return to Campus (Debug Mode opens the Guild panel), then **Next Standing Order**, and repeat. The line should walk:
   1. the quorum (a line naming the city and where it lies);
   2. the door (where the field house lies);
   3. setting the door (the castle berths at home, and the home opens while the moon stays held);
   4. the orders (clicking opens the Grand Hall).
   After the last one the line goes away, and the log has "[StandingOrders] The interval's quest is walked to the end, and noted on this computer."
5. **End the Interval**: the moon runs again. If this guild has first lunation steps left, its line comes back.
6. Commit the thirteen paths, plus the `.uid` Godot makes for `StandingOrders.cs`.

## Next

O2, chapter I: the Grand Hall's first visit, the hearth and the gate. `Interval.Begin` moves to the gate's "Go out.", and the skip is offered there. Then the ladder's L3 and the arc's share of L4 (the Rumored ring, the scripted leads, the resolution note) go in before O3 (D140).
