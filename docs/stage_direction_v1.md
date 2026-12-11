# Stage direction in the editor (design v1)

**Status, 2026-10-29:** ruled at the defaults (section 10), with J6 still open. **SD1 and SD2 are built** (section 11). **The first rehearsal crashed:** a Godot 4.6.2 bug in a call the direction's check made. It is fixed by not making that call (D25, at the end of section 11). **SD3 is built, to be played** (section 12): the rig shots, and Rehearse the Sundering (J7). Code facts come from your commit `fb7e96e`. It matches, file for file, what was written for S4, the debug unlock and S5. The engine is Godot 4.6 (.NET).

**Asked:**

> "I assume all of the scenes used in the prologue are built using code. Is there any way to build these out as viewable in the editor so i can make changes as i develop the final models. I'd really liek to be able to physically tweak the camera angles and animation patterns"

**The reading taken:**
- **"The scenes used in the prologue"** are its three 3D stagings:
  - the Sundering (the fight in the Ceremony Hall);
  - the hall seen again (HallStage);
  - the founding in the Grand Hall (FoundingStage).
- **Not covered here:**
  - the exams and the trial, which are fights in the same Grand Hall set (J8);
  - the prologue's panels (PrologueScreen), which are 2D;
  - the panels over the city view, which use the world map's camera.
- **"Viewable in the editor"** means opening a scene in Godot and seeing the hall, its figures and its cameras where the game puts them.
- **"Physically tweak"** means moving a camera in the 3D viewport and dragging keys on a timeline, instead of editing numbers in C#.

---

## 0. Summary

**Your premise, mostly right.** The halls, the figures, every camera position and every motion are code. The three prologue `.tscn` files are each a root node with a script. Two things are not code:
- **The battlefield scene** (`Scenes/Combat/Battlefield.tscn`) is an ordinary editor scene, with the combat camera rig, the light and the environment. The stages load it and remove the fight.
- **The hall already takes models** with no code change: a file at `res://Assets/Hall/<piece>` replaces a piece (eight pieces, plus the long table). But nothing shows you where a model lands until you play.

**The strongest case against building them out as editor scenes** (high confidence):

1. **The halls are generated placeholders, so editing them by hand means editing throwaway geometry.**
   - Each hall is built around the board from layout constants. It is batched into MultiMeshes, one for each group, primitive, paint and shadow setting.
   - You can look at a saved copy but not edit it piece by piece, because the editor cannot select or move a MultiMesh's instances.
   - Unbatching it into one node per box would let you edit boxes your final models will replace.
   - It would also fork the source of truth. The Grand Hall changes with the save: its tier, the guild's name, the Roll, the charters. The Ceremony Hall breaks, blows holes in its walls and stands its cast at runtime.
2. **Most of the Sundering's motion is not animation.**
   - The volleys are real cards resolved by the fight, the strays are seeded at random, and the breaks fire on the fight's phases.
   - A timeline cannot own them without taking the fight apart.
3. **The obvious tool is the fragile one in Godot .NET.** That tool is running the C# builders inside the editor with `[Tool]`.
   - Godot's tracking issue ".NET: Failed to unload assemblies" (#78513) is still open, with reports from 4.5 through 4.7. Its reports mostly involve tool scripts.
   - It names System.Text.Json, which every data file and save in this project goes through.
   - When it hits, the editor cannot reload your C# after a build until you close it. One report has it clearing exported values.

**The answer: split the direction from the set.** The code keeps deciding *when* things happen and what the hall *is*. Editor scenes decide *how* each moment is shot and *how* things move.

1. **Set previews.** A debug button, used while the game runs from the editor, builds each hall exactly as the game does. It saves a snapshot: the walls, the board, the cast, the light and the environment.
   - You see the hall in the editor, but you do not edit it.
   - Model files stay linked, so a re-exported model shows up without baking again.
2. **Direction scenes,** one for each staging, made of ordinary Godot nodes:
   - Camera3D shots you place in the viewport with Align Transform with View (`Ctrl+Alt+M`) and look through with Preview.
   - A lens and figure "puppets", keyed in an AnimationPlayer you scrub in the editor.
   - Cue keys for the set's own beats, such as the name cut over the doors and the Register set down.
   - The game loads and plays these scenes. Today's constants become the first version of each, so nothing changes on day one.
3. **Rig shots for the combat camera.** The Sundering's four framings and the hall's opening frame become cameras you place. The game converts each pose into the rig's center, turn, tilt and distance.
4. **Model slots for figures,** and later for the pieces that break, with a contract for animation clips. Final character models and their animations then drop in the way hall pieces already do.

**What you get:**
- Open `Scenes/Prologue/Direction/founding.tscn` and you see the Grand Hall.
- Select `Lens`, tick Preview and scrub `take_lectern`: the lens glides and the candidate walks round the lectern.
- Fly the editor camera to a better angle, press `Ctrl+Alt+M` and key it.
- Save, then press **Rehearse the Founding** in the debug panel.

**What you do not get:**
- **Editing the hall geometry in the editor,** until the final architecture exists (J5).
- **The set's own beats or the fight's spectacle while you scrub.** Godot never runs method keys while you scrub in the editor; that is by design.
- **Live C# changes.** C# needs a rebuild and a new run.

**Confidence:**
- **High** that the split is the right shape, and that AnimationPlayer and Camera3D give the editing you asked for.
- **Moderate to high** that the bake works as described: a game run from the editor writing scenes into the project folder. SD1 checks this first, and there is a fallback.
- **Moderate** on live sync, meaning scene edits reaching a game that is already running. It is likely for moving a shot, and unverified for animation keys.

**Cost:** three slices cover the full ask, in about 3 to 4 sessions. Four more wait on models or on rulings.

| Slice | What | Sessions | Waits on |
|---|---|---|---|
| SD1 | Set previews and the bake (section 3) | 1 | J1, J2 |
| SD2 | Direction scenes; the founding on its direction; rehearsal (sections 4 and 5) | 1 to 2 | SD1 |
| SD3 | Rig shots: the Sundering and the hall seen again (section 6) | 1 | SD2, J3 |
| SD4 | Figure slots and the clip contract (section 7) | 0.5 to 1 | a first figure model |
| SD5 | Breaking pieces as animated model slots (section 7) | 1 | piece models |
| SD6 | The climax as a cutscene with its own lens | 1 to 2 | J4 |
| SD7 | Authored set mode: a hall as an editor scene with landmark markers | 2 or more | J5, architecture models |

SD1 and SD2 are best built together: the first build would end with the founding fully editable.

---

## 1. What is code today

| Staging | What builds it | Cameras | Motion |
|---|---|---|---|
| The Sundering | `Battlefield.tscn` (an editor scene) with the fight. The grid builds the board, `HallSet` builds the Ceremony Hall round it, and `HallSet.StageSundering` stands the cast. | The combat rig from `Battlefield.tscn`, swung by code:<br>- `FrameSunderingDais` (zoom 10)<br>- `FrameSunderingSide` (0.38 along the board, zoom 15)<br>- `FrameSunderingClimax` (the west edge, zoom 10)<br>- the walk-out (zoom 13, following the candidate) | Volleys (real cards), strays (seeded), breaks and breaches on the fight's phases, the kneel, the sphere caught, the folio, the spell drawn and released, the freeze, the steps out and the shakes. All are tweens and timers in `CombatManager.Sundering.cs` and `HallSet.Sundering.cs`. |
| The hall seen again | `HallStage.tscn` (a root only) builds the battlefield without its fight (`StageField`). | The rig, framed once by `FrameTheHall` (zoom 11), then yours. | None: everything is set down where it stopped. |
| The founding | `FoundingStage.tscn` (a root only) builds the battlefield without its fight, with the Grand Hall. | A lens made in code (55 degrees), with four shots (doors, west, reader, page) computed from points in the hall. | The name cut, the Register set down, the Roll's line, a fade, the walk round the lectern, the turn and two glides. All are tweens and awaits in `FoundingStage.cs` and `HallSet.GrandHall.cs`. |

**What each hall is made of:**
- Primitives (box, cylinder, hexagonal prism, sphere, dome, quad) on the painterly prism shader, batched as above.
- Real nodes for the lights, the letters, the Register, the Roll's lines, the breaking pieces and the figures.
- Top-level groups named `Hall`, `WallNorth`, `WallSouth`, `WallEast`, `WallWest` and `Ceiling`.
- **Every hall recipe is the same 13 by 5 board** (`bf_ceremony_hall*.json`, `bf_grand_hall*.json`). So each hall is in practice one fixed layout, with state on top.

**Figures:**
- `CompanionFigure` stand-ins by default.
- The shared rig at `res://Assets/Units/base_humanoid.glb` when that file exists. It does not exist yet. The rig is tinted through `M_Tint` and plays `idle` if it has that clip.
- The hall seen again uses the fight's unit scenes for the Keepers.

**Already a model slot:**
- `res://Assets/Hall/<piece>.tscn|.glb|.gltf` replaces `bench_segment`, `chair`, `chair_honored`, `chair_astrologer`, `lectern`, `magisphere`, `turned_bowl` and `lamp_stand`, plus `long_table` in the Grand Hall.
- The contracts are in `HallSet.PieceGuide` and `GrandHallPieceGuide`.
- The folder does not exist on your machine yet.

**The project has no `[Tool]` scripts and no AnimationPlayer in any scene.** The only AnimationPlayer code is `CompanionFigure` playing a rig's `idle`.

---

## 2. Options considered

| Option | What it is | Verdict |
|---|---|---|
| A. Bake the halls into editable scenes and drop the generator | A one-time conversion, then edits by hand | **No.** See below. |
| B. `[Tool]` the builders, so the halls build live in the editor | Always current | **No.** See below. |
| C. Export the constants as inspector fields | About an hour | **Not enough.** See below. |
| D. Tune in the running game | No code | **Useful, not sufficient.** See below. |
| E. Phantom Camera, an addon | Virtual cameras with priorities, blends and editor previews | **No, for now.** See below. |
| F. The split (recommended) | Previews, direction scenes, rig shots and slots | **Yes** (section 0). |

**A. Bake and drop the generator.**
- You would be editing placeholder geometry that the models will replace.
- MultiMeshes cannot be edited piece by piece, and unbatching costs nodes and draw calls.
- Each hall's runtime states would have to be rebuilt as variants kept by hand: the Grand Hall's tier, name, Roll and charters, and the Ceremony Hall's breaks, breaches and cast.
- Revisit it as SD7, once the architecture is modeled.

**B. `[Tool]` the builders.**
- This runs into issue #78513 and System.Text.Json (section 0).
- The builders also read the save, the recipes and the registries.
- Every C# build would risk an editor that cannot reload.

**C. Export the constants.**
- It makes the numbers editable, not the cameras: you still cannot see a shot.
- It is kept as the fallback if J1 rejects the split.

**D. Tune in the running game.**
- Godot's Game view (4.4 and later) lets you pick nodes in the running game and fly its camera with the editor's controls. The remote inspector edits nodes live.
- Nothing you change there is kept: you copy numbers back into C# and run again.
- It is part of the loop in section 8.

**E. Phantom Camera.**
- It is written in GDScript, with an official C# wrapper, for Godot 4.3 and later.
- It adds a second language and an outside dependency to keep across Godot upgrades.
- It takes the Camera3D away from `CameraController`, whose containment and lens rules the fight needs.
- Scripted stagings are what AnimationPlayer already does.
- Revisit it if the game grows many dynamic cinematic cameras.

---

## 3. Set previews (SD1)

**The bake.**
- It is **Bake Stage Previews**, under Debug Mode, PROLOGUE. The button shows only when the game runs from the editor.
- It goes to a dev scene, `Scenes/Prologue/StageBake.tscn` (as built; D15 says why it is not under `Scenes/Dev/`).
- For each preview, the bake:
  1. builds the battlefield without its fight for the preview's recipe, with `StageField`, as the stages do, and waits for the hall;
  2. dresses the hall to the preview's state;
  3. turns the cutaway off, so every wall and the ceiling are kept;
  4. copies the hall, the board, the light and the environment with no scripts, and saves the copy in parts;
  5. frees the battlefield.
- Then it seeds any direction scene that is missing (5.4), prints what it wrote, and offers the way back to the city.

**The previews** (`Scenes/Prologue/Sets/<preview>/`, binary `.scn`):

| Preview | Recipe | State |
|---|---|---|
| `ceremony_hall` | `ceremony_hall_sundering` | The hall whole, with the doors open and the cast at their places. The traitor is the save's, or `aurel` when there is none. |
| `ceremony_hall_stopped` | the same | As the Long Second left it: every piece broken, the sphere caught, the folio in the air, the Register gone, the spell hung. |
| `grand_hall` | `grand_hall` | The founded hall as your save has it: its tier, the name over the doors, the Register on the lectern, the Roll. |

**Each preview has six parts:**
- `body.scn`: the board, the floor, the tiers or tables, the dais, the furniture, the figures, the hall's own lights, and the battlefield's sun and environment.
- `wall_north.scn`, `wall_south.scn`, `wall_east.scn` and `wall_west.scn`.
- `ceiling.scn`: the roof, in the Grand Hall.

The walls and the ceiling are separate parts because the game's cutaway hides whichever one stands between the camera and the board. The editor has no cutaway, so you click the eye on the part that is in the way.

**What a preview holds:**
- **Plain nodes only,** so nothing runs in the editor.
- **Model files under `res://Assets/` stay linked** as instances. A re-exported model shows the next time the scene opens, with no new bake. Tints and runtime overrides on those instances are not kept.
- **A `Landmarks` group** of named markers in the body, showing where the code's points are: the lectern, the reader's place, the mark, the dais, the sphere, the doors, the lintel, the page and the chairs.

**The set origin.**
- Each preview is saved relative to its hall's origin: the board's center on the hall floor. The game places direction scenes at the same point.
- If the grid's placement ever changes, the shots go with it.
- If a hall's layout constants change, bake again and check the shots. Nothing measures that drift for you.

**Never edit a preview.** Every bake rewrites it. Change the hall in code or through a model slot, then bake.

**If the game cannot write to the project folder.** This is expected to work: a game run from the editor reads the project folder as `res://`, and SD1 checks it first. If it fails, the bake writes to `user://stage_bake/` and prints the path, and you copy the files into the project.

---

## 4. Direction scenes

**There is one for each staging,** in `Scenes/Prologue/Direction/`. They are text `.tscn`, so the diffs are readable.

```
Founding (Node3D)              the root; the game puts it at the Grand Hall's set origin
  SetPreview (Node3D)          the hall, for the editor only; freed in the game
    Body, WallNorth, WallSouth, WallEast, WallWest, Ceiling
                               the preview's parts, each instanced with Load As Placeholder
  Lens (Camera3D)              the staging's camera; sequences key its position, turn and field of view
  Shots (Node3D)               named Camera3D poses (rig shots in section 6; the founding has none, D20)
  Cast (Node3D)
    Candidate (Node3D)         a puppet the real figure follows; +Z is the way it faces
      EditorOnly               a stand-in body with a nose; freed in the game
  Cues (DirectionCues)         the target of the method keys
  FadeLayer (CanvasLayer)
    Fade (ColorRect)           keyed by its alpha only; its color is UITheme's
  Direction (AnimationPlayer)  the sequences
```

**The vocabulary is small, and the code finds nodes only by these names:** `Lens`, `Shots/<name>`, `Cast/<name>`, `Cues`, `FadeLayer/Fade`, `Direction`, `SetPreview` and `EditorOnly`.

**Sequences** are the AnimationPlayer's animations. There is one for each stretch between two moments the player controls, such as a panel or a choice. A sequence keys:
- **the lens:** position, rotation and field of view, with easing on each key;
- **puppets:** position and rotation, with cubic interpolation for a walk;
- **the fade:** `modulate:a`;
- **cues:** method keys on `Cues`, either `Cue(id)` or `CueFor(id, seconds)`, which the stage performs.

**Godot never runs method keys while you scrub in the editor** ("for safety", in its docs). So cues show as marks on the timeline and happen only when you play.

**Cues are for what only the code can do:**
- the set's own beats, which depend on the save or are built at runtime: the guild's name, the Register, the Roll's line;
- figure clips, such as `candidate:walk`.

The cue ids are listed in section 5 and in `DirectionCues.cs`. An unknown cue is a warning in the log, once.

**Puppets and figures.**
- The code places the real figure, as it does now.
- While the direction runs, a `RemoteTransform3D` on the figure's puppet carries the puppet's position and turn onto the figure.
- It never carries scale, so a model keeps its own scale.
- The figure stays where the last key left it.

---

## 5. The founding on its direction (SD2)

**5.1 Sequences.** These are seeded from today's constants; times are in seconds.

| Sequence | Length | Lens | Candidate | Fade | Cues |
|---|---|---|---|---|---|
| `open` | 5.1 | the doors shot, held | inside the doors, facing down the hall (+X) | clear, then dark from 4.7 to 5.1 | `CueFor("cut_name", 2.6)` at 1.0 |
| `west` | 4.2 | the west shot, held | in front of the lectern, facing it | dark to clear, 0 to 0.4 | `CueFor("register_down", 0.5)` at 1.0; `CueFor("roll_line", 1.4)` at 1.9 |
| `take_lectern` | 1.7 | the west shot to the reader shot, eased in and out | round the lectern to the reader's place in 1.4 (five keys on today's curve, facing along it), then a 0.3 turn to face the room | clear | `Cue("candidate:walk")` at 0; `Cue("candidate:idle")` at 1.4 |
| `door_wait` | 1.0 | not keyed | not keyed | not keyed | none |
| `go_out` | 1.8 | the reader shot down onto the open page, eased | not keyed | clear | none |

**5.2 The flow,** in code:
1. `open`, then `west`, then the founding's panel.
2. "Take the lectern." plays `take_lectern` and `door_wait`, then the Door's panel.
3. "Go out." plays `go_out`, then the first lunation's skip, or straight out.

**Back after a quit** (founded, but the Door not yet taken): the direction is posed at the end of `take_lectern`, then plays `door_wait`.

**5.3 Cues for the founding:**
- `cut_name`: the letters, over its seconds.
- `register_down`.
- `roll_line`: the Roll's next line, drawn and not saved.
- `candidate:<clip>`: plays the clip if the candidate's model has it, and does nothing otherwise.

**5.4 Seeding, once.**
- `DefaultDirections.Founding(hall)` builds this scene from today's constants and the live hall.
- The bake saves it when `founding.tscn` is missing, and never overwrites it.
- If the file is missing when the founding runs, the same builder makes it in memory, and the log says so. The defaults are written in one place only.
- The constants leave `FoundingStage.cs`.

**5.5 Rehearse the Founding** (Debug Mode, PROLOGUE):
- It plays the founding from its first beat on your current save.
- The panels show, but nothing is applied: no flags, no save.
- It goes back to the city at the end.
- This is how you watch a change without founding a new guild.

**5.6 The check.**
- The prologue's assert gains the directions.
- Each scene that is present must load, have the nodes and sequences its stage needs, and carry only cues its stage performs.
- A missing scene is a note, not a failure.

**5.7 What changes on screen on day one:** almost nothing.
- Today each glide eases two points and turns the lens to look at a moving point.
- Keyed, the lens turns along the shorter arc between its two poses. Mid-glide, the two differ by a degree or two.

---

## 6. Rig shots (SD3)

**The combat camera is a rig, not a free camera.** It has:
- a center it turns about;
- a turn, and a tilt between 30 and 75 degrees down;
- a distance in its own units: zoom times the lens scale, about 2.11 for the 40-degree lens;
- the player's controls, the board's bounds and the world's containment on top.

Its shots are Camera3D poses in `Shots/` with the rig's 40-degree lens, so Preview shows what the rig will show.

**The conversion.**
- The shot looks down a ray. The center is where the ray meets the top of the board.
- The turn and the tilt are the ray's.
- The zoom is the distance to the center divided by the lens scale.
- `CameraController` gains `SwingToPose`, which eases the turn, the tilt and the zoom, as `SwingToward` eases the turn and the zoom now.

**Where the rig cannot match the shot, the log says what it did instead,** once per shot. That happens when:
- the tilt is outside the rig's limits;
- the center is outside its pan bounds;
- the zoom is past its ceiling;
- the zoom tilt or the horizon guard steepens a shallow tilt.

**The shots:**

| Direction | Shot | Today | Notes |
|---|---|---|---|
| `sundering.tscn` | `Dais` | over the candidate, looking west, zoom 10 | the opening |
| `sundering.tscn` | `Side` | 0.38 along the board, looking south, zoom 15 | at each volley phase and boundary |
| `sundering.tscn` | `Climax` | the west edge, looking south, zoom 10 | |
| `sundering.tscn` | `WalkOut` | looking east, zoom 13 | its turn, tilt and zoom; the center follows the candidate |
| `hall_stage.tscn` | `Frame` | the west edge, looking south, zoom 11 | then the camera is yours |

**The previews they use:** `ceremony_hall` for the Sundering, and `ceremony_hall_stopped` for the hall seen again.

**Tilt (J3).**
- Today the framings keep whatever tilt the player last set.
- A shot you place has a tilt, so by default the swing sets it too.
- The player still turns and tilts the camera between swings.

---

## 7. Model slots for figures and pieces (SD4, SD5)

**Figures** go in `res://Assets/Figures/<slot>.tscn|.glb|.gltf`. A slot is looked up first, then the shared rig, then the stand-in.

| Slot | Who |
|---|---|
| `candidate` | you |
| `wenna`, `aurel`, `joren`, `namer`, `conductor`, `engineer`, `hess` | the archmagi, by id. The Provost is `wenna`; the traitor is whichever of the five it is. |
| `examiner` | the Examiner |
| `class` | each of the twenty-six in the class |

**The contract for a figure:**
- Its origin is at the feet, it faces +Z, and it is real size: 1.75 meters for a standing adult, the pipeline's ruling.
- If it has an `M_Tint` material, that takes the robe's color.
- If it has an AnimationPlayer, it may carry any of these clips:
  - `idle`, looping;
  - `walk`, looping;
  - `kneel`, played once, holding its last frame: an archmage spent;
  - `duck`, played once, holding its last frame: the class down behind the benches.
- A missing clip falls back to today's tween.

**Breaking pieces (SD5).**
- `res://Assets/Hall/<piece id>.tscn` for the five pieces that break: `bench_south`, `window_south_a`, `window_south_b`, `lamp_south` and `west_window`.
- Each has a `break` clip whose last frame is the piece broken. The hall seen again shows that last frame.
- The dust and the light stay code.
- The breaches stay code, because they cut holes in the walls.

---

## 8. The loop, day to day

1. **Bake.** Do this once, and again after a hall changes: run the game from the editor and press Debug Mode, PROLOGUE, **Bake Stage Previews**.
2. **Open a direction,** for example `Scenes/Prologue/Direction/founding.tscn`. Select `Lens` and tick **Preview** at the top left of the viewport to look through it.
3. **Scrub a sequence** in the Animation panel. The lens and the puppets move, and cue keys show as marks.
4. **Change a shot.**
   - Untick Preview and fly the editor camera to the framing you want (`Shift+F` toggles freelook).
   - Select the camera and use **Align Transform with View** (`Ctrl+Alt+M`, or `Opt+Cmd+M` on a Mac).
   - Key it: move the timeline to the moment you want, then click the key icon beside Position and Rotation.
5. **Change timing and feel.** Drag keys, and select a key to set its easing. For a walk, add keys and set the track to cubic.
6. **Hide what is in the way.** Click the eye on `SetPreview/WallNorth`, or on any part. That is saved in the direction scene and does nothing in the game.
7. **Save, then Rehearse the Founding.**
   - The rehearsal reads the direction from its file every time (D17), so what you saved is what plays.
   - Debug, Synchronize Scene Changes may also carry an edit into a game that is already running. That is not needed for this loop.
8. **For a framing you find while playing,** the Game view's camera override (Godot 4.4 and later) lets you fly the running game's camera with the editor's controls. It keeps nothing, so set the shot in the direction scene afterwards.

---

## 9. Decisions (taken with the rulings, 2026-10-29; D15 to D25 are in section 11, D26 to D35 in section 12)

- **D1. No `[Tool]` scripts.** Everything that shows in the editor is native Godot. The C# that builds and saves runs in the game.
- **D2. The halls stay generated until SD7.** Previews are snapshots, rewritten by every bake.
- **D3. File formats.** Previews are binary `.scn` in `Scenes/Prologue/Sets/`. Directions are text `.tscn` in `Scenes/Prologue/Direction/`.
- **D4. Preview parts are instanced with Load As Placeholder,** so the game never loads them. If a saved direction ever loses the flag, the game frees the parts anyway after loading; it can also be ticked again by hand in the editor.
- **D5. Directions sit at the set origin:** the board's center on the hall floor.
- **D6. The node names in section 4 are the contract.** The code finds nodes no other way.
- **D7. Puppets carry position and turn, never scale** (RemoteTransform3D).
- **D8. Cues are method keys,** `Cue(id)` and `CueFor(id, seconds)`. An unknown one warns once.
- **D9. Seed once, never overwrite.** A missing scene runs the same built-in direction, with a log line.
- **D10. The bake runs only from the editor.** Otherwise the button is absent.
- **D11. Model files stay linked in previews.** Everything else is copied in.
- **D12. The fade's color comes from UITheme.** Sequences key only its alpha.
- **D13. No additions to the save graph.**
  - Rehearsal is a session flag.
  - The bake reads the save and writes nothing to it.
- **D14. Glides are two keys with easing,** not a sampled path, so they stay easy to edit (5.7).

---

## 10. Rulings

**Ruled 2026-10-29:** J1 to J5, J7 and J8 at their defaults. J6 is still open; nothing in SD1 to SD3 depends on it.

- **J1. The split** (sections 0 and 2): go, or another option?
  - *Default: go.*
- **J2. Previews in git.** They are binary, a few megabytes in all, and each bake rewrites them. Commit them, or bake them on each computer?
  - The direction scenes instance the previews, so a computer without them opens the directions with a missing dependency.
  - *Default: commit them.*
- **J3. Rig shots set the tilt** (section 6), or keep the player's?
  - *Default: set it.*
- **J4. The climax as a cutscene** with its own lens (SD6): now, after SD3, or never?
  - The rig's tilt of 30 to 75 degrees cannot look up at the traitor or close in on the spell.
  - *Default: after SD3 plays.*
- **J5. The halls' final architecture.** Two paths:
  - Modeled as whole environments (SD7): each hall becomes an editor scene with landmark markers, and the generator is retired for it.
  - Kit pieces the generator places: more model slots.
  - *Default: decide when the first architecture model exists. Nothing before SD7 depends on it.*
- **J6. Which models come first:** figures, hall props or architecture? This sets the order of SD4, SD5 and SD7.
  - *No default.*
- **J7. Rehearse the Sundering:** a debug launch of the prologue's fight that records nothing, in SD3?
  - *Default: yes, if the fight runs without the prologue's flags; otherwise noted and left.*
- **J8. Other camera moves:** the exams' and the trial's opening frames in the Grand Hall (a `Shots/Opening` per recipe), and the world map's rise from the home city after the founding.
  - *Default: not now.*

---

## 11. SD1 and SD2 as built (2026-10-29)

**Status:** written to your checkout, to be played. Nothing was compiled here; the checks below are static.

**Files** (over your commit `fb7e96e`):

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

**What each one does:**
- **`StageDirection`** loads a direction: its file, or else the built-in one. It frees the editor's nodes, places the direction at the set's origin, plays and poses its sequences, binds puppets to figures, passes cues on, plays a model's clips, and holds the checks and the assert.
- **`DirectionCues`** is the cue sheet the method keys call.
- **`DefaultDirections`** holds the founding's built-in direction: S4's shots and timings, moved here from `FoundingStage`.
- **`SetSnapshot`** copies a built hall into preview parts and saves scenes.
- **`StageBake`** and its scene are the bake.
- **`FoundingStage`** plays its direction, performs its cues, and has **Rehearse the Founding**.
- **`HallSet`** gains `SetOrigin`, `ShowWholeSet` and `Landmarks`; the cutaway stays off after `ShowWholeSet`.
- **`StageField`** gains `Root`, so the bake can free each battlefield.
- **`CampusGuildPanel`** gains the two buttons under PROLOGUE. **`PrologueDirector`**'s assert runs the direction check.

**Decisions made while building:**
- **D15. The bake's scene is `Scenes/Prologue/StageBake.tscn`.** The top bar hides itself in any scene under a prologue path. Under `Scenes/Dev/` it would sit over the bake's list and offer ways out in the middle of a bake.
- **D16. The direction's AnimationPlayer runs non-deterministic.** The seed sets it, and the game sets it again on load. Godot's deterministic blending sets every track the playing sequence lacks back to its RESET key, or to zero (read in the 4.6 source). That would throw the lens to the origin during `door_wait`, which keys nothing.
- **D17. A direction is read from its file every time,** bypassing the resource cache, so a change saved in the editor is what the next rehearsal plays.
- **D18. Missing versus advice.**
  - A scene without its `Lens`, its `Cast/Candidate` or any of the five sequences is not played. The built-in direction runs, and the log names what is missing.
  - An unknown cue, a key on a node that is not there, or a sequence set to loop is a warning (and an assert failure). The scene still plays; a looping sequence is played once.
- **D19. Pose shows a moment without playing it.** A cue key at that exact instant does not fire, so a cue moved to the start of `open` is not doubled by the opening pose.
- **D20. The founding has no `Shots` node:** its lens keys are its shots. `Shots/` comes with the rig shots (SD3).
- **D21. A rehearsal on a founded guild draws a second line on the Roll** for this cycle. It is drawn only; nothing is saved.
- **D22. Previews leave out collision shapes, branches with nothing to draw, and the battlefield's camera.** The direction brings its own camera.

**One small difference from S4:** `open` is always 5.1 seconds. S4 skipped the name's 2.6 seconds for a guild with no name; such a guild now waits them with nothing cut.

**Checks run here:**
- **The C# lexer and structure check** on all ten C# files: no lexical errors. The only members lost are `FoundingStage`'s constants and helpers, which moved to `DefaultDirections` and `StageDirection`.
- **Every `.Member` the new code uses** is placed in the project, or is one of 104 Godot and .NET members checked by hand.
- **Every call with no receiver resolves.** The three the tool flags are constructors of Godot types: `AnimationLibrary`, `PackedScene`, and `HallSet`'s existing `Gradient`.
- **Godot behavior relied on,** read in its docs or source:
  - method keys never run in the editor's preview;
  - Load As Placeholder;
  - deterministic blending;
  - `PackedScene` ownership.
- **Both em dash greps are empty,** and the new copy is ASCII.

**Your steps:**
1. **Build.** Open the project in Godot and build. Godot adds `.uid` files for the five new scripts.
2. **Bake.** Run the game from the editor and load your guild. In the Guild panel, turn on Debug Mode, then under PROLOGUE press **Bake Stage Previews**.
   - Expect three halls built in turn, then "Done: 19 file(s)": 18 preview parts and `Scenes/Prologue/Direction/founding.tscn`.
   - If any line says "outside the project", the game could not write into the project folder. Tell me, and I copy the files across.
3. **Rehearse.** Press **Back to the city**, then **Rehearse the Founding**.
   - Expect `[StageDirection] founding: from res://Scenes/Prologue/Direction/founding.tscn.`
   - The founding should play as it did. The panels show, and nothing is kept.
4. **Look.** In the editor, open `Scenes/Prologue/Direction/founding.tscn`. The Grand Hall should show, with `SetPreview`'s six parts marked as placeholders. Select `Lens`, tick Preview, pick `take_lectern` in the Animation panel, and scrub.
5. **Change one thing,** then save and rehearse again. For example:
   - drag the `cut_name` key on `open`;
   - or re-frame the doors shot: at time 0 of `open`, use `Ctrl+Alt+M` on `Lens`, then key Position and Rotation.
6. **Assert.** Press **Assert Prologue** (COMBAT DEBUG); it now checks the direction too.
7. **Report and commit.**
   - Send the Godot output.
   - Commit SD1 and SD2 (eleven files), the baked previews and `founding.tscn` (J2), and the `.uid` files. That includes the two still untracked from S5.

**Open:**
- **Your build, bake and rehearsal.** Then SD3, the rig shots, with J7's Sundering rehearsal.
- **J6:** which models come first.

### The first rehearsal crashed (2026-10-29)

**What happened.**
- The bake worked: 18 preview parts and `founding.tscn` were written.
- Rehearse the Founding then closed the game while the curtain was up, twice.
- Both logs end at the grid's last line, `Grid center: (13.923, 0, 6.0288363)`, with no report from Godot.

**The cause (high confidence).**
- **Where it crashed.** Windows' event log holds the crash's .NET stack.
  - It ends in `Animation.MethodTrackGetParams`, called by `StageDirection.Advice` while `Load` checked the scene's cue keys.
  - The fault is an access violation.
- **What crashed.** It is Godot 4.6.2's bug, read in its source:
  - `Animation::method_track_get_params` returns a `Vector<Variant>`.
  - Godot hands that to its caller by resizing the caller's Array in place (`PtrToArgVectorFromArray::encode`, then `Array::resize`).
  - A call from C# passes an Array struct that was never built: the bindings declare it `godot_array ret = default`, with no storage behind it.
  - The resize reads through that null storage.
- **What follows.**
  - Every call to `MethodTrackGetParams` from C# crashes, whatever the scene holds.
  - The bake never calls it, which is why the bake worked. Assert Prologue runs the same check, so it would have crashed too.
  - A quick search found no report of it.
- **Why the logs stopped short.**
  - **First crash:** the direction printed nothing before the check, so `godot.log` ends at the grid.
  - **Second crash:** the build then running printed two trace lines before the check (D24), in the frame that crashed. The editor's Output panel, the copy you sent, drops every line of the frame a game crashes in; `godot.log` keeps them.

**What was ruled out on the way:**
- **The baked scene.** It is well-formed and has everything the founding needs.
- **Godot's handling of its contents:** placeholders, node ids, the animation library, and the script's cache mode.
- **Recursion** in the new code, and **threads**: the project starts none.
- **The scene being freed during `Instantiate`** (GodotGcRepro, repro 1). That crash needs a release export. In an editor run, Debug keeps the scene alive until the method returns.

**Decisions:**
- **D23. Every scene a prologue stage reads is held until Instantiate returns.** This is for release exports; it was not this crash.
  - `StageDirection` keeps the scene it reads past the cache alive with `GC.KeepAlive`, in Load and in the assert.
  - `StageField` reads the battlefield once and holds it for the session. That also avoids the repro's second crash: a path read again while its last wrapper is being collected.
- **D24, withdrawn.** For one build, the direction's load printed each step to the log. The event log's stack found the frame instead, so the prints are gone.
- **D25. A method key's arguments are read from the key's value, never with `MethodTrackGetParams`.**
  - `TrackGetKeyValue` gives a method key as a Dictionary of `method` and `args`; `StageDirection.CueId` reads the cue's id from `args`.
  - Three other Godot methods hand back their answer the same way, so they should crash from C# too (moderate confidence): `Geometry3D.BuildBoxPlanes`, `BuildCapsulePlanes` and `BuildCylinderPlanes`.
  - The project calls none of them. Do not call any of the four from C# on this Godot version.

**Files** (over SD1 and SD2):

| File | Before | After |
|---|---|---|
| `Scripts/Systems/Prologue/StageDirection.cs` | `bc0ce15` | `8b18ea5` |
| `Scripts/Systems/Prologue/StageField.cs` | `fbedd91` | `9d19e6d` |

**Your steps:**
1. **Build, run, and Rehearse the Founding.**
   - Expect `[StageDirection] founding: from res://Scenes/Prologue/Direction/founding.tscn.`
   - The founding should play as it did. The panels show, and nothing is kept.
2. **Then carry on from step 4 above:** look, change one thing, assert, and commit.
3. **If the game closes again,** Event Viewer has the stack: open Windows Logs, then Application, then the ".NET Runtime" Error at that time.

---

## 12. SD3 as built (2026-10-29)

**Status:** written to your checkout, to be played. Nothing was compiled here. The checks are static, and the pose conversion was checked in a mirror of its math.

**What it does:**
- **The Sundering's four framings, and the hall seen again's opening frame, come from rig shots** in two new direction scenes:
  - `Scenes/Prologue/Direction/sundering.tscn`: `Shots/Dais`, `Shots/Side`, `Shots/Climax` and `Shots/WalkOut`, over the `ceremony_hall` preview;
  - `Scenes/Prologue/Direction/hall_stage.tscn`: `Shots/Frame`, over the `ceremony_hall_stopped` preview.
- **Each shot is a Camera3D with the rig's own lens** (40 degrees, with its near, far and keep-aspect), so Preview shows what the combat camera will show.
- **Rehearse the Sundering** (Debug Mode, PROLOGUE; J7) plays the fight on your guild and keeps nothing.

**The conversion,** as section 6 designed it:
- **The center** is where the shot's view meets the top of the board.
- **The turn and the tilt** are the view's.
- **The zoom** is the distance to the center over the lens scale: 2.11 for the 40-degree lens.
- **`CameraController.PoseFor`** is the inverse, for the built-in shots.

**Decisions:**
- **D26. A rig-shot direction is read for its shots and freed** (`StageDirection.LoadShots`). Its cameras never enter the tree, so none can become the current camera. The founding's direction loads as before.
- **D27. The rig keeps its own lens.** A shot with another lens is noted in the log, and so is a shot's roll, which is dropped.
- **D28. Where the rig cannot match a shot, it holds each part to its limits:**
  - the tilt to 30 to 75 degrees down;
  - the zoom to its floor and ceiling;
  - the center to its pan bounds (2.5 m inside the board) and the world disc.
  - The log says what it did instead, once a shot.
  - A shot that does not look down at the board from above is not taken. That framing runs as it did before SD3, and the assert names the shot.
- **D29. A swing eases the tilt with the turn,** at the same rate (J3). Turning or tilting the camera yourself stops both, as before. `SwingToward` keeps your tilt.
- **D30. Which shots are taken at once, and which swing:**
  - The opening frames are taken at once (`TakePose`): Dais as the fight deploys, and Frame in the hall seen again, as before.
  - Side, Climax and WalkOut swing (`SwingToPose`).
  - WalkOut gives its turn, tilt and zoom; the center follows you as you walk.
- **D31. The built-in shots are read off the live rig.** They use today's centers, facings and zooms, at the tilt the rig opens at (35 degrees down).
  - So day one looks the same, except for J3: each swing now sets the tilt back to 35 degrees, where before it kept yours.
- **D32. Dais is a fixed shot in the hall,** over the candidate's start: the player's spawn anchor, which the bake reads from the grid.
  - Before, it followed wherever the candidate stood at deployment. On this authored map that is the same tile.
- **D33. The framing numbers stay in one place** (as D9). `CombatManager.SunderingSideAlong`, its four zooms and `HallStage.FrameZoom` are public, and the built-in shots read them.
- **D34. Rehearse the Sundering keeps nothing by reading the save back.**
  - It launches the fight as the prologue does, which writes the save as it stands.
  - From then on that save is never written: `SaveManager.BeginRehearsal`, after which `Save` and `SaveToSlot` pass it over.
  - At the end the save is read back from its slot. That drops whatever the fight changed in memory: flags, the tableau, the chronicle's beats, cast counts. Then you go back to the city.
  - The end comes by the walk out, or by any finish through the router, such as Forfeit Combat.
  - The block holds only for the save the rehearsal began on, so loading any save ends it. A rehearsal left by Main Menu cannot stop later saves.
- **D35. What a rehearsal still writes:** the combat telemetry file (the card statistics kept for development). The profile file is written only on the way out to the world, which a rehearsal never takes.

**Files** (over SD1, SD2 and the crash fixes):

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

**What each one does:**
- **`CameraController`** gains `PoseFor`, `SwingToPose` and `TakePose`. Its swing now eases the tilt too.
- **`StageDirection`** gains `LoadShots`, the `Shot` and `ShotSet` types, and the shots in the checks and the assert.
- **`DefaultDirections`** gains the built-in shots: `SunderingShots` and `HallStageShots`.
- **`StageBake`** seeds the two new directions.
- **`CombatManager.Sundering`** frames on its shots and ends a rehearsal at the walk out.
- **`HallStage`** opens on `Frame`.
- **`PrologueDirector`** has `RehearseSundering` and `EndSunderingRehearsal`.
- **`SaveManager`** has the rehearsal's write block.
- **`EncounterRouter`** ends a rehearsal at any finish.
- **`CampusGuildPanel`** gains the button.

**Checks run here:**
- **The C# lexer** on all ten files: no problems.
- **Members:** every new `.Member` is in the project, or in Godot 4.6.2's C# sources, read.
- **Calls with no receiver:** all resolve, apart from the constructors the tool always flags.
- **The pose conversion,** mirrored in Python with Godot's Euler order and Basis layout:
  - stance to pose to stance holds for 20,000 random stances, within 1e-12;
  - each framing faces the way its code faced: Dais west, Side and Climax south, WalkOut east;
  - the facing matches `FaceToward`'s.
- **Both em dash greps** are empty, and the new copy is ASCII.

**Your steps:**
1. **Build.**
2. **Bake again** (Bake Stage Previews).
   - It rewrites the 18 preview parts, leaves `founding.tscn` alone, and writes `sundering.tscn` and `hall_stage.tscn`.
   - Expect "Done: 20 file(s)".
3. **Look.** Open `sundering.tscn`, select each camera under `Shots` and tick Preview. Open `hall_stage.tscn` and preview `Frame`.
4. **Change one shot,** say `Side`: fly the editor camera to a better angle, use `Ctrl+Alt+M` on `Shots/Side`, and save.
5. **Rehearse the Sundering** (Debug Mode, PROLOGUE).
   - Expect `[StageDirection] sundering: from res://Scenes/Prologue/Direction/sundering.tscn. 4 shot(s).`
   - Watch for the dais at the opening; the side at your first turn, each volley phase and each boundary; the climax; and the walk out.
   - A `[StageDirection] sundering: Shots/...` warning says what the rig did instead of that shot.
   - The whole fight plays. Forfeit Combat ends it early. Either way you go back to the city, and the log says `The rehearsal is over: the save is read back from its slot`.
6. **The hall seen again.** Go into the Ceremony Hall from the city: it opens on `Frame`. Its panel is the real one, applied as always.
7. **Assert Prologue:** it now checks all three directions.
8. **Report and commit:** SD1 to SD3, the previews, the three direction scenes, and the `.uid` files.

**Open:**
- **Your play of SD3.** SD4 waits on a first figure model, and SD5 on the piece models.
- **J4:** the climax as a cutscene with its own lens, after SD3 plays.
- **J6:** which models come first.

---

## 13. Sources

- Godot issue #78513, ".NET: Failed to unload assemblies": https://github.com/godotengine/godot/issues/78513
- Game embedding (the Game view, the camera override, which changes are kept): https://docs.godotengine.org/en/stable/tutorials/editor/game_embedding.html
- Animation track types (method keys are not run in the editor's preview): https://docs.godotengine.org/en/4.6/tutorials/animation/animation_track_types.html
- InstancePlaceholder (Load As Placeholder): https://docs.godotengine.org/en/4.6/classes/class_instanceplaceholder.html
- Default editor shortcuts (Align Transform with View, freelook): https://docs.godotengine.org/en/4.6/tutorials/editor/default_key_mapping.html
- Debugging tools (Synchronize Scene Changes): https://docs.godotengine.org/en/4.6/tutorials/scripting/debug/overview_of_debugging_tools.html
- PackedScene (packing, owners, saving): https://docs.godotengine.org/en/4.6/classes/class_packedscene.html
- Phantom Camera FAQ: https://phantom-camera.dev/support/faq
- GodotGcRepro (a PackedScene freed during Instantiate; "Handle is not initialized" with the cache): https://github.com/klootas/GodotGcRepro
- Godot 4.6.2 source, read for the crash: https://github.com/godotengine/godot/tree/4.6.2-stable
  - the cause: `scene/resources/animation.cpp` (`method_track_get_params`, `track_get_key_value`), `core/variant/method_ptrcall.h` (`PtrToArgVectorFromArray`), `core/variant/array.cpp` (`Array::resize`), `modules/mono/editor/bindings_generator.cpp` (how an Array answer is declared);
  - ruled out on the way: `scene/resources/packed_scene.cpp` (`SceneState::instantiate`), `scene/resources/resource_format_text.cpp` (the cache mode of external resources), `modules/mono/glue/runtime_interop.cpp` (`godotsharp_internal_refcounted_disposed`), `core/io/logger.cpp` (when the log file is flushed).
