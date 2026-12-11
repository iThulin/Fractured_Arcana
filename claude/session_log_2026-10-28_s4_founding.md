# Session log, 2026-10-28: S4, the founding, and S4a, the whole floor

**Asked:** "Alright the files are committed. I think this particular fight should keep all of the damage and ground textures in the save file so the fight starts from the same place. Lets go ahead and move onto the founding"

**Read as:** three pieces in one pass. Every choice was delegated; the design doc's section 16 records them (D95 to D110) with their reasons.
1. **S4a:** the Sundering's tableau keeps the whole floor and each unit's whole damage, so the hall seen again and the Fracture start from the same place.
2. **The ground-marks fix** for every fight, which can no longer lose the Sundering's marks, since they live in its save.
3. **S4, the founding** (section 6).

**Where:** your Windows checkout (`D:\Development\Fractured Arcana`), over your commit `d600370`, with a clean working tree.
- Every file matched its expected starting version before the write, and every write over an existing file had a modification-time guard.
- All fourteen files match by hash afterwards (the table below).
- Both em dash greps are empty.

**Status:** written, to be played.

## What was built

- **The whole floor (S4a):**
  - Each kept tile's row now carries its ground (height, terrain, rubble, scar, cost, hazard, obstacle and its health) and every detail of its marks (an element's strength, a reaction's rounds and side, growth's age and side, a memorial's state and strength, a glyph's card, side and trigger, carcasses, the summon discount).
  - A row is kept for every tile the fight marked or whose ground it changed since the opening. Old rows still read.
  - Each unit keeps its armor, shield, poise and withered maximum health as well as its health.
  - The hall seen again lays the ground first (so figures stand at their tile's height), then the figures, then the marks, glyphs in their own sigils.
- **Every fight** now clears the ground's element field as it starts, so no fight shows another's scorch or frost.
- **The founding (S4):**
  - The Anchorhold's choice is now "Walk to the Grand Hall."
  - In the Grand Hall, through a lens of its own, the guild's name cuts itself into the lintel over the doors. At the lectern you set the Register down, and the Roll of Cycles writes its first line.
  - The founding's panel and "Take the lectern." walk you round to the reader's place, facing the room.
  - Then the Door, as the Register's next entry. "Go out." brings the lens down onto the open page, and the world map rises from your city, where the bastion waits.
  - A quit after the founding's choice comes back to the hall for the Door.
- **Shared:** the battlefield without its fight is one helper (`StageField`), used by both the hall seen again and the founding.

## Written to Windows

| File | Before | After |
|---|---|---|
| `Data/Encounters/founding_stage.json` | new | `e4e7373` |
| `Data/Encounters/prologue.json` | `acdeac2` | `8daf18e` |
| `Scenes/Prologue/FoundingStage.tscn` | new | `65919d7` |
| `Scripts/Data/SaveState/LongSecondTableau.cs` | `b0b816e` | `82c9bf6` |
| `Scripts/Systems/Campus/CampusScreen.cs` | `2ffa81f` | `2916654` |
| `Scripts/Systems/Combat/Core/CombatManager.Sundering.cs` | `01bcd72` | `448fa98` |
| `Scripts/Systems/Combat/Core/CombatManager.cs` | `649bf81` | `8243a5f` |
| `Scripts/Systems/Combat/Terrain/HallSet.GrandHall.cs` | `621ef5b` | `e648e7e` |
| `Scripts/Systems/Combat/Terrain/HexTile.cs` | `0c1e6c0` | `a892d3c` |
| `Scripts/Systems/Prologue/FoundingStage.cs` | new | `ceaf03a` |
| `Scripts/Systems/Prologue/HallStage.cs` | `6bc59bf` | `f43f23d` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `262d794` | `7473ccb` |
| `Scripts/Systems/Prologue/StageField.cs` | new | `20b3941` |
| `Scripts/Systems/Strategic/StrategicView.cs` | `e6594a5` | `ec34e41` |

## Checks run here

- **A C# lexer and structure check** on every touched C# file: no lexical errors. The declarations it reports gone are deliberate: the old row functions (replaced), the field-building code (moved into `StageField`), and the floor method (split in three).
- **Every `.Member` the new code uses** traced to a declaration: 252 names, 65 placed by hand (Godot and .NET members, and fields declared several to a line).
- **Every call the new code makes into the rest of the game** read against its declaration, and every call with no receiver resolves.
- **A runtime review**, which changed these before the write:
  - Links left from the fight are cleared before the figures stand.
  - The floor goes down in three passes, so no tile reacts and every figure stands at its tile's height.
  - The founding's shots were reworked so you never stand between the lens and the Register, and the last shot sees the page from the side it faces.
  - The city's poll cannot ask for the curtain twice.
- **JSON:** `prologue.json` and the new `founding_stage.json` are canonical and ASCII. All new text passes the house words, and both em dash greps are empty.

## Your steps

1. **`dotnet build`.**
2. **Start the game** and look for `[Prologue Assert] PASS` when the hall screen loads.
3. **Play a new save** through the Sundering (leave some fire, a Glacier, rubble or a raised tile if your folio can), walk out, and take the Anchorhold's "Walk to the Grand Hall." Check the items in the design doc's 16.7, "Verify in play".
4. **Send** the Godot output: the Sundering's tableau line, and the `[FoundingStage]` and `[HallStage]` lines.
5. **Commit** the fourteen files above, and Godot's `.uid` files for `FoundingStage.cs` and `StageField.cs`.

## Open

- **Your build and one play,** then tuning (the founding's beats and shots).
- **S5** (the first lunation, the strategic tutorial) is next.
- **The copy pass** now also has S4's placeholders: the Anchorhold's choice, the founding's panel, and the two curtains.
- **Queued:** S6; W5 and W6; Z14's dead-end pass.
- **Carried over:** T3, T4, H1; C6, the Remembrancer's Hall anchoring, A1, RevealPois; the `TerrainNoiseAmplitude` cleanup; the empty `.claude_tmp` folder on the Mac.

## Played (your log, sent 2026-10-28)

- **Clean:** no errors and no warnings. `[Prologue Assert] PASS: 29 panels ...`.
- **The Sundering:** the tableau line read "13 tile(s) of floor (13 marked, 0 with the ground changed alone)", as the Adept folio leaves the ground as it was. Timing: 2:41 from the opening to the freeze, 77% of it watching, your turns 0:37.
- **The founding:** the `[FoundingStage]` lines in order: the hall built for the founding, "Over the hall: prologue_founding", "Over the hall: prologue_the_door", then out to the world under the guild's name.
- **You:** "Everything seems to work and the hall reloads the fight state upon reentering the hall."
- **Asked next:** a debug option to unlock all the classes for the prologue, then S5 (`claude/session_log_2026-10-28_s5_first_lunation.md`).
