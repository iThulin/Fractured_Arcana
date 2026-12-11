# Session log, 2026-11-02: Standing Orders O2, chapter I (the last fire)

**Asked:** "everything works, go ahead to th enext set". O1b played clean on the Windows machine. Next in U19's order is O2.

**Delivered:**
- `docs/standing_orders_o2_chapter_one_v1.md`, written and uploaded before the code: the counterargument, what the code reading found, decisions D166 to D174, the flow, the files and the assert.
- O2, written to the Windows checkout at about 12:55 your time, over `62a17c0` plus O1b (both uncommitted).
  - This time the files were not sent as a patch script. The eight live files were staged from the Windows checkout, the patch was applied to those copies here, and the results were written back. Each write carried a guard that refuses a file changed since it was staged.
  - Every base matched the expected version, every anchor matched once, and the results are byte for byte the copies checked here. They were confirmed on the machine by hash after the write.

## What it does

**For a guild founded with Walk the Arc on** (Debug Mode, PROLOGUE, then a new guild):
1. After the Anchorhold ("Walk to the Grand Hall."), the Grand Hall is **chapter I's first visit**, not the founding. The doors shot shows no name cut, and the west end has the Register set down but no Roll line.
2. **The Statutes**: "Members present: one." and the four needs. Choice: "Take a light from the hearth."
3. **The gate**. If you have walked the interval to the end on this computer before, the interval's skip is offered here.
4. **The Door**, amended: Brannoc stands from the bastion's step. Choice: "Light the hearth."
5. **The Helm**: "Brannoc Helm... Where to?" Choice: "Go out."
6. The interval begins. The lens comes down onto the page, **Legible** plays, and "The Summer Road" curtain leads to the map, which rises from the castle on the road. The Next line reads the store.

Each beat resumes after a quit. The full skip (the recap) takes a guild on the arc "To the gate.", with the lantern lit.

**For every other guild**: nothing changes. The founding in the Grand Hall, the Door, and the first lunation.

**Debug**: **Rehearse Chapter I** plays it on the current guild with nothing applied.

No new save struct: the arc and its beats are flags on the ledger.

## How it was checked

- The C# lexer is clean on all six C# files, and both JSON files parse.
- The amended Door keeps the old Door's four paragraphs word for word, with Brannoc's paragraph before the Register's. The three new panels sit before Legible, with no duplicate ids.
- Every member the new code names was read in the tree: `StageDirection.Pose`, `NarrativeOutcome.Apply`, `ChronicleScheduler.Token`, the recap's rendering, `LegiblePanel`, `NewGameScreen`'s founding, and `PrologueScreen`'s recap path.
- Both em dash greps are empty on the Windows checkout. Every added line is ASCII apart from section rules. There are no CRs and no git lock files.
- Not compiled: there is no .NET SDK in either shell.

## Your steps

1. Build. `git status` shows 21 paths:
   - O1b's 13, plus the `.uid` Godot made for `StandingOrders.cs`;
   - O2's 6 more (O2 also edits two of O1b's files, `Interval.cs` and `CampusGuildPanel.cs`);
   - `FracturedArcana.csproj`, whose change is the Godot SDK line, 4.6.1 to 4.6.2. That is Godot's doing on this machine; the Mac runs 4.6.1.
2. Guild panel, Debug Mode, VERIFICATION, **Assert Prologue**: no "chapter I:" failures.
3. PROLOGUE, **Rehearse Chapter I**:
   - the doors with no name cut;
   - the Register set down;
   - the Statutes, then the Door with Brannoc, then the Helm, then Legible;
   - back to the city, with nothing kept.
4. The real walk: tick **Walk the Arc**, then found a new guild. Use the full skip if it is offered: the recap's choice reads "To the gate.", and the Grand Hall opens at the Door.
   - After "Go out.": "The Summer Road", the map rising from the castle on a road, the date held, and the Next line on the store.
   - The log has `[Interval] Route: ...`.
   - The Roll draws no line yet.
5. To finish that guild's interval, use **Next Standing Order** (Return to Campus in Debug Mode opens the panels), then **End the Interval**.
6. Commit when it plays.

## Next

The ladder's L3 and the arc's share of L4 (the Rumored ring, the scripted leads, the resolution note) go in before O3 (D140). Then O3, chapter II: the store, the first march, the first fight.
