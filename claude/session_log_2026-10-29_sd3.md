# Session log, 2026-10-29: SD3, the rig shots and Rehearse the Sundering

**Asked:**

> "ok it worked we can continue"

That was after the rehearsal fix (D25). The reading taken: build SD3, the next slice of the design.

## Built

**SD3** (`docs/stage_direction_v1.md`, sections 6 and 12):
- **The Sundering's four framings (Dais, Side, Climax, WalkOut)** come from rig shots in `Scenes/Prologue/Direction/sundering.tscn`.
- **The hall seen again's opening frame** comes from `hall_stage.tscn` (`Frame`).
- **Each shot is a Camera3D** with the combat rig's lens.
- **The conversion:**
  - the center is where the shot's view meets the board;
  - the turn and the tilt are the view's;
  - the zoom is the distance over the lens scale.
- **Held to the rig's limits,** with a note in the log when it cannot match.
- **Rehearse the Sundering (J7)** plays the fight on your guild and keeps nothing. The save is not written while it runs, and is read back from its slot at its end.

**Decisions D26 to D35,** in brief (section 12 has them in full):

| # | Decision |
|---|---|
| D26 | Shot directions are read and freed; their cameras never enter the tree. |
| D27 | The rig keeps its lens; a shot's roll is dropped. |
| D28 | Limits held, and what was done instead logged once a shot; a shot that does not look down is not taken. |
| D29 | The swing eases the tilt too (J3); your input stops it. |
| D30 | Opening frames are taken at once; the rest swing; WalkOut's center is you. |
| D31 | Built-in shots are read off the live rig at 35 degrees down: day one looks the same except J3's tilt. |
| D32 | Dais is fixed over the candidate's start. |
| D33 | The framing numbers are public and in one place. |
| D34 | A rehearsal blocks writes to its save, then reads it back; loading any save ends it. |
| D35 | A rehearsal still writes the combat telemetry file, and nothing else found. |

| File | Before | After |
|---|---|---|
| `Scripts/UI/CameraController.cs` | `e0e3be2` | `a6189f3` |
| `Scripts/Systems/Prologue/StageDirection.cs` | `8b18ea5` | `db4b165` |
| `Scripts/Systems/Prologue/DefaultDirections.cs` | `bbbbe68` | `5024a3d` |
| `Scripts/Dev/StageBake.cs` | `232aa0e` | `622dc61` |
| `Scripts/Systems/Combat/Core/CombatManager.Sundering.cs` | `448fa98` | `6e2977f` |
| `Scripts/Systems/Prologue/HallStage.cs` | `f43f23d` | `e6b7b70` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `7ed8fe9` | `166b900` |
| `Scripts/Data/SaveState/SaveManager.cs` | `60866e6` | `4b2e5e9` |
| `Scripts/Systems/Overworld/Expedition/EncounterRouter.cs` | `2e02e42` | `e137378` |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `cd6b19e` | `2cd48c3` |

All ten are written to your checkout and hash-verified. Each was written only if its file was unchanged since it was read.

## J7's audit

**The ruling was "yes, if the fight runs without the prologue's flags".** It does:
- It launches on any save.
- Its panels need no flags.
- It reads only the save's traitor and the practical you sat.

**What it writes, and how each write is stopped:**
- **Its own writes:**
  - the climax's result flag;
  - the tableau;
  - each panel's choice;
  - the full skip;
  - the way out to the world.
- **The combat's writes:**
  - cast counts;
  - items;
  - the chronicle's beats.
- **How they are stopped:**
  - The rehearsal never takes the way out to the world. That way out is also the only place the profile file is written.
  - Every other change happens in memory on a save that is not written, and is dropped when the save is read back.

## Checks run here

- **The C# lexer:** clean on all ten files.
- **Members and calls with no receiver:** all placed, against the project and Godot 4.6.2's C# sources.
- **A mirror of the pose math in Python,** with Godot's Euler order and Basis layout:
  - 20,000 random stances survive the round trip;
  - each framing faces the way its code did;
  - the facing matches FaceToward's.
- **Both em dash greps:** empty.
- **Line endings:** LF, with no BOM.

## Your steps

1. **Build.**
2. **Bake again.** Expect "Done: 20 file(s)": the previews, plus `sundering.tscn` and `hall_stage.tscn`. `founding.tscn` is left alone.
3. **Look and change:** open both new scenes, preview the shots, move one, and save.
4. **Rehearse the Sundering,** and visit the hall seen again.
5. **Run Assert Prologue,** then send the output and commit SD1 to SD3, with the scenes and the `.uid` files.

## Open

- **Your play of SD3.**
- **J4:** the climax as a cutscene, after SD3 plays.
- **J6.** SD4 and SD5 wait on models.
- **Carried over:**
  - Y1 to Y3;
  - S6 (inside C6), W5 and W6, Z14;
  - the copy pass;
  - T3, T4, H1; C6, A1, RevealPois;
  - the `TerrainNoiseAmplitude` cleanup;
  - the empty `.claude_tmp` folder on the Mac.
