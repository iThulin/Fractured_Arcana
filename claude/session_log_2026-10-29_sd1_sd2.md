# Session log, 2026-10-29: stage direction, SD1 and SD2

**Asked:** "ok lets go ahead with this plan and use the defualts you proposed"

**Read as:**
- **Rulings:** J1 to J5, J7 and J8 at their defaults. J6 (which models come first) had no default and stays open; nothing in SD1 to SD3 depends on it.
- **Built:** SD1 and SD2 together, as the design recommends: set previews and the bake, direction scenes, the founding on its direction, and Rehearse the Founding. SD3, the rig shots, follows your play.

**Where:** your Windows checkout, over your commit `fb7e96e`.
- Every changed file matched its expected starting version before the write, and each write had a modification-time guard.
- All eleven files match by hash afterwards.
- Both em dash greps are empty.

**Status:** written, to be played. The design doc's section 11 has the full account (`docs/stage_direction_v1.md`).

## What was built

**Bake Stage Previews** (Debug Mode, PROLOGUE; only while the game runs from the editor):
- Builds the Ceremony Hall twice (whole with its cast, and as the Long Second left it) and the Grand Hall as your save has it.
- Builds each one exactly as the game does, through the battlefield without its fight.
- Saves each as a preview in six parts under `Scenes/Prologue/Sets/`: the body, four walls and the ceiling, so you can hide whichever is in the way.
- Then writes `Scenes/Prologue/Direction/founding.tscn` from the built-in direction, if it is missing. It never overwrites one.

**The founding's direction:**
- A lens, your puppet and the fade, keyed in five sequences: `open`, `west`, `take_lectern`, `door_wait` and `go_out`.
- Cue keys for the name, the Register, the Roll's line and your model's clips.
- `FoundingStage` now plays the direction and performs the cues. S4's shots and timings are the built-in direction, which runs whenever the scene is missing.

**Rehearse the Founding** (Debug Mode, PROLOGUE): the founding on your current guild, with its panels shown and nothing kept, then back to the city.

**The prologue's assert** now checks the direction scene.

## Written to Windows

| File | Before | After |
|---|---|---|
| `Scripts/Systems/Prologue/StageDirection.cs` | new | `bc0ce15` |
| `Scripts/Systems/Prologue/DirectionCues.cs` | new | `4ae4ddf` |
| `Scripts/Systems/Prologue/DefaultDirections.cs` | new | `bbbbe68` |
| `Scripts/Dev/SetSnapshot.cs` | new | `6d638a1` |
| `Scripts/Dev/StageBake.cs` | new | `232aa0e` |
| `Scenes/Prologue/StageBake.tscn` | new | `a10c065` |
| `Scripts/Systems/Prologue/FoundingStage.cs` | `44a16a9` | `9834c48` |
| `Scripts/Systems/Combat/Terrain/HallSet.cs` | `117a89d` | `37c6a00` |
| `Scripts/Systems/Prologue/StageField.cs` | `20b3941` | `fbedd91` |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `f05797a` | `cd6b19e` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `1d0e0d5` | `7ed8fe9` |

## Decisions made while building (D15 to D22, in section 11)

- **The bake's scene sits under `Scenes/Prologue/`,** so the top bar keeps out of it.
- **The direction's AnimationPlayer runs non-deterministic.** Godot's deterministic blending would set every track the playing sequence lacks back to its RESET key, or to zero (read in the 4.6 source).
- **A direction is read from its file every time,** so a saved change is what the next rehearsal plays.
- **A scene missing its lens, its puppet or a sequence is not played,** and the built-in one runs. Unknown cues and stray keys are warnings.
- **Pose fires no cues.**
- **The founding has no `Shots` node.**
- **A rehearsal draws a second line on the Roll,** for display only.
- **Previews leave out collision shapes and the camera.**

## Checks run here

- **The lexer and structure check** on the ten C# files. The only members lost are the moved constants and helpers.
- **Members:** 104 Godot and .NET members checked by hand.
- **Receiverless calls:** all resolve, except constructors of Godot types.
- **Godot behavior relied on:** read in its docs or source.
- **Both em dash greps:** empty.

## Your steps

Section 11 of the design doc has these in full.
1. Build.
2. Bake: expect "Done: 19 file(s)".
3. Rehearse the Founding.
4. Open `founding.tscn`, preview `Lens` and scrub `take_lectern`.
5. Change one thing, save, and rehearse again.
6. Run Assert Prologue.
7. Send the output, and commit:
   - the eleven files;
   - the baked previews and `founding.tscn`;
   - the `.uid` files, including the two still untracked from S5.

## Open

- **Your play of SD1 and SD2,** then SD3 (the rig shots, and J7's Sundering rehearsal).
- **J6.**
- **Carried over:**
  - Y1 to Y3;
  - S6 (inside C6), W5 and W6, Z14;
  - the copy pass;
  - T3, T4, H1; C6, A1, RevealPois;
  - the `TerrainNoiseAmplitude` cleanup;
  - the empty `.claude_tmp` folder on the Mac.
