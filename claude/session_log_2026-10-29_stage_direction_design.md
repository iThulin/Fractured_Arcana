# Session log, 2026-10-29: stage direction in the editor (design)

**Asked:** "I assume all of the scenes used in the prologue are built using code. Is there any way to build these out as viewable in the editor so i can make changes as i develop the final models. I'd really liek to be able to physically tweak the camera angles and animation patterns"

**Read as:** the prologue's three 3D stagings: the Sundering, the hall seen again and the founding. The aim is to see them in the editor and to move their cameras and their motion by hand.

**Status:** designed; rulings needed. Nothing is built. The design is `docs/stage_direction_v1.md`.

## Found

**Your commit `fb7e96e`** matches, file for file, what was written for S4, the debug unlock and S5. Two of Godot's `.uid` files are still untracked; add them with your next commit:
- `Scripts/Systems/Tutorial/FirstLunation.cs.uid`
- `Scripts/Systems/Strategic/StrategicView.Tutorial.cs.uid`

**Your premise is mostly right.**
- The halls, the figures, every camera position and every motion are code.
- The three prologue `.tscn` files are each a root node with a script.
- `Battlefield.tscn` (the rig, the light, the environment) is a real editor scene.
- The hall already takes models at `res://Assets/Hall/<piece>`. That folder does not exist on your machine yet.

**Every hall recipe is the same 13 by 5 board,** so each hall is in practice one fixed layout, with state on top.

**The project has no `[Tool]` scripts and no AnimationPlayer in any scene.**

## The answer, in short

**Do not convert the generated halls into hand-edited scenes** (high confidence). Doing so would mean:
- editing placeholder geometry the final models will replace;
- MultiMeshes that cannot be edited piece by piece;
- a second source of truth for halls that change with the save and break at runtime.

**Do not run the builders in the editor with `[Tool]`.** Godot issue #78513 (".NET: Failed to unload assemblies") is still open, its reports mostly involve tool scripts, and it names System.Text.Json, which every data file and save here uses.

**Split the direction from the set instead:**
- **Set previews:** snapshots of each hall, baked by the game when it runs from the editor.
- **Direction scenes:** Camera3D shots, a keyed lens, figure puppets and cue keys in an AnimationPlayer, all scrubbable in the editor.
- **Rig shots** for the combat camera.
- **Model slots for figures,** with a contract for clips.

**Today's constants become the first version** of each direction, so nothing changes on day one.

## Slices

| Slice | What | Sessions |
|---|---|---|
| SD1 | Set previews and the bake | 1 |
| SD2 | Direction scenes, the founding on its direction, Rehearse the Founding | 1 to 2 |
| SD3 | Rig shots for the Sundering and the hall seen again | 1 |

- SD1 and SD2 are best built together.
- SD4 to SD7 wait on models or on rulings: figure slots, breaking pieces, the climax as a cutscene, and an authored set mode.

## Rulings needed (section 10)

| Ruling | Question | Default |
|---|---|---|
| J1 | The split, or another option? | go |
| J2 | Commit the previews to git? | yes |
| J3 | Do rig shots set the tilt? | yes |
| J4 | The climax as a cutscene? | after SD3 |
| J5 | The halls' final architecture: whole environments, or kit pieces? | decide when the first architecture model exists |
| J6 | Which models come first? | none |
| J7 | Rehearse the Sundering? | yes, if feasible |
| J8 | Other camera moves (the exams' opening frames, the world map's rise)? | not now |

## Open

- **Your rulings,** then SD1 and SD2.
- **Still owed from before:** your build and play of the debug unlock and S5, and the Godot output.
- **Carried over:**
  - Y1 to Y3;
  - S6 (inside C6), W5 and W6, Z14;
  - the copy pass;
  - T3, T4, H1; C6, A1, RevealPois;
  - the `TerrainNoiseAmplitude` cleanup;
  - the empty `.claude_tmp` folder on the Mac.
