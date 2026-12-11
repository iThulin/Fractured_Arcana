# Session log, 2026-10-28: S2, the freeze and the walk out

**Asked:** "OK go ahead and build out the next slice". That means S2 from `docs/sundering_long_second_founding_v1.md` (sections 3 and 4), with every ruling at its default. It also carries the two additions promised after S1 played: a timing line at the fight's end, and one line at the freeze counting the Keepers still standing.

**Where:** your Windows checkout (`D:\Development\Fractured Arcana`), at your commit `0914e48`, with a clean working tree.
- Every file I changed matched its expected starting version byte for byte before the write.
- Every write over an existing file had a modification-time guard.
- All twelve files match by hash afterwards.
- Both em dash greps are empty.

**Status:** built, and played clean on the first build (your log of 2026-10-27, 23:38). See "Played" below.

## What was built

The design doc has the as-built record (section 13). It covers how the end runs, the fifteen delegated decisions (D52 to D66) with their reasons, what changed from the design text, the new placeholder copy, what to verify in play and the known limits. In short:
- **The climax** saves the board to the Eternal ledger as the tableau and writes the fight's result, then draws you onto the mark. The cast panel shows over the hall, and your answer releases the spell.
- **The freeze** is a phase of its own. Everything but you stops where it is: the Keepers mid-step, the presenter, any burst still open, the sphere in six shards a finger's width apart, the folio at knee height with its pages fanned, and the dust in the broken south window. Their plates still follow the camera. The log counts the Keepers still standing.
- **The Long Second and the Margin** show over the frozen hall. The Register leaves the lectern when you take it.
- **The way out:** you step down from the mark and walk, free, around the frozen Keepers, and the mouse reads one line off whatever it rests on. The doors' tiles are outlined in gold. Reaching them takes you to the city, where the Anchorhold waits as before.
- **The tableau** (`EternalLedger.Tableau`) holds every unit but you, with its health, statuses, Names and facing. It also holds the floor (elements, reactions, growth, memorials, glyphs), the traitor, and who the Keepers spent, in order. A save that leaves the hall without one (the full skip) gets the authored floor. The prologue's assert now checks the tableau's round trip and the default floor.
- **The timing line** goes to the Godot output at the freeze. It sets your turns against the faculty, the Keepers and the boundaries, and gives what a round takes to watch.
- **One fix on the way:** a forfeit from the pause menu after the cast panel now resumes by the flags, so the cast panel cannot show twice.

## Written to Windows

| File | Before | After |
|---|---|---|
| `Data/Encounters/sundering_default_tableau.json` | new | `57a0127` |
| `Data/Encounters/sundering_volleys.json` | `43896b2` | `691e822` |
| `Scripts/Data/SaveState/EternalLedger.cs` | `2f75833` | `6bf047b` |
| `Scripts/Data/SaveState/LongSecondTableau.cs` | new | `b0b816e` |
| `Scripts/Systems/Combat/Core/CombatManager.Sundering.cs` | `41ab39b` | `e6d8790` |
| `Scripts/Systems/Combat/Core/CombatManager.cs` | `cd8000e` | `649bf81` |
| `Scripts/Systems/Combat/Terrain/HallSet.Sundering.cs` | `5dd7f1b` | `86fe8f3` |
| `Scripts/Systems/Combat/Terrain/HallSet.cs` | `6872bfb` | `de54f68` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `358eb87` | `c83b7ae` |
| `Scripts/Systems/Prologue/PrologueScreen.cs` | `1a80a25` | `e616ba9` |
| `Scripts/Systems/Prologue/SunderingScript.cs` | `270c848` | `1d64b51` |
| `Scripts/UI/CombatUI.cs` | `09021c7` | `8c0fc94` |

## Checks run here

- **A C# lexer and structure check** on all ten touched C# files: no lexical errors, and no declaration was lost from any existing file.
- **Every `.Member` the new and changed code uses**, traced to a declaration. Of 290 names, 91 could not be placed automatically. Each was checked by hand: Godot and .NET members, single-line enum members (`CombatPhase.Frozen`, `Paint.Wood`), and generic fields and methods the checker cannot parse (`Figures`, `StatusEffects`, `GetNeighbors`, `OnCompleted`).
- **Every call with no receiver** in the three new or rewritten files resolves to a declaration in its class or to a Godot member.
- **No new name clashes** with an existing member of `CombatManager` or `HallSet`.
- **Both JSON files** parse and re-dump byte for byte, and both are ASCII. All new text is ASCII, and the house words were scanned.
- **The freeze mechanism** was checked against the Godot 4.6.2 source before building: a disabled node's tweens, animation players and particles stop where they are.

## Your steps

1. **`dotnet build`.**
2. **Start the game** and look for `[Prologue Assert] PASS` in the Godot output when the hall screen loads.
3. **Play the Sundering to its end** (a new save, as for S1).
4. **Watch for these:**
   - the cast panel over the hall, and the spell leaving the hand when you answer
   - the sphere's shards and the folio, then everything stopping
   - the Keepers' plates following the camera once you can turn it again
   - the count line in the log
   - the Long Second and the Margin over the frozen hall, and the Register gone from the lectern
   - the walk out: the gold doors, the hover lines, and out to the city
5. **Send me the `[Sundering] Timing:` line** from the Godot output, and say how the end felt.
6. **Commit** these files.

## Open

- **Your build and one play,** then tuning. Then S3 (the hall, revisited).
- **The copy pass** now also has S2's placeholders: the count line, the walk's hint, the hover lines, "The Long Second" and "The Way Out".
- **Queued:** W5 and W6; Z14's dead-end pass.
- **Carried over:**
  - T3, T4, H1
  - C6, the Remembrancer's Hall anchoring, A1, RevealPois
  - the `TerrainNoiseAmplitude` cleanup
  - the empty `.claude_tmp` folder on the Mac

## Played (your log, 2026-10-27, 23:38)

- **Clean:** no errors and no warnings, from the hall screen's assert through the Sundering, the freeze, both panels, the walk out and the city, with P5 after it.
- **The assert** passes with the tableau's round trip and the default floor.
- **The tableau** saved at the climax: 9 Keepers and your turret, 14 marked tiles, clause 5, spent `[class, engineer, joren, conductor]`.
- **The count line:** "Nine of them still stand, every one stopped mid-step."
- **The timing:** 6:38 from the opening to the freeze; your turns 5:36 (84%); watching 1:02, about 10 s a round. The pace risk the design led with did not happen. The open question is the reverse: whether the 2x volleys (about 4 s a round) and the boundaries (about 1 s each) are too quick to read.
- **Still to commit:** the twelve files, and Godot's new `Scripts/Data/SaveState/LongSecondTableau.cs.uid`.
