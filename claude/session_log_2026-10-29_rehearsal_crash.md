# Session log, 2026-10-29: the rehearsal crash, found and fixed

**Asked:**

> "I was able to do everyhting until the rehears the founding step. Here i got the transition screen but the game crashed back to the desktop"

Then, after the first round of changes:

> "it crahsed again"

You sent the crash's entry from Windows' event log and the editor's Output.

## The cause (high confidence)

**Where it crashed.** The event log's .NET stack ends in `Animation.MethodTrackGetParams`. `StageDirection.Advice` called it while `Load` checked the founding scene's cue keys. The fault is an access violation (`0xc0000005`).

**What crashed.** It is a Godot 4.6.2 bug, read in its source:
- `Animation::method_track_get_params` returns a `Vector<Variant>`.
- Godot writes that answer into its caller's Array by resizing the Array in place (`PtrToArgVectorFromArray::encode`, then `Array::resize`).
- A call from C# passes an Array struct that was never built. The bindings declare it `godot_array ret = default`, which has no storage behind it, so the resize reads through a null pointer.
- **So every call from C# crashes,** whatever the scene holds.

**What follows from that:**
- The bake never calls it, which is why the bake worked.
- Assert Prologue runs the same check, so it would have crashed too.
- `Geometry3D.BuildBoxPlanes`, `BuildCapsulePlanes` and `BuildCylinderPlanes` hand back their answers the same way. They should crash from C# as well (moderate confidence). The project calls none of them.

**Why the logs stopped at `Grid center`:**
- **First crash:** nothing printed between the grid and the check.
- **Second crash:** two trace lines printed (D24), but in the frame that crashed. The editor's Output drops that frame's lines; `godot.log` keeps them.

## How it was found

- **First round, from `godot.log` alone.** The cause could not be pinned down.
  - **Ruled out:**
    - the baked scene;
    - Godot's handling of its placeholders, node ids, animation library and script cache mode;
    - recursion, and threads.
  - **The obvious suspect, GodotGcRepro repro 1** (a scene freed during `Instantiate`), was judged unable to happen in an editor run, because Debug keeps the scene alive. It was fixed anyway, for release exports (D23).
  - **The first round asked for** the event log entry and added a trace of the load's steps (D24).
- **Second round.** The event log entry named the frame. The trace was not needed.

## Built

| File | Before | After |
|---|---|---|
| `Scripts/Systems/Prologue/StageDirection.cs` | `bc0ce15` | `8b18ea5` |
| `Scripts/Systems/Prologue/StageField.cs` | `fbedd91` | `9d19e6d` |

- **D23. Every scene a prologue stage reads is held until Instantiate returns.**
  - `StageDirection` holds it with `GC.KeepAlive`, in Load and in the assert.
  - `StageField` reads the battlefield once and keeps it for the session. That also avoids the repro's "Handle is not initialized" crash.
  - This hardening is for release exports; it was not the cause.
- **D24, withdrawn.** The trace prints were taken out again.
- **D25. A method key's arguments are read from the key's value, never with `MethodTrackGetParams`.**
  - `TrackGetKeyValue` gives a Dictionary of `method` and `args`, and `StageDirection.CueId` reads the cue's id from `args`.
  - The calls this relies on are already used elsewhere in the project, or were read in 4.6.2's C# sources:
    - `TrackGetKeyValue` hands back a Variant, which Godot assigns safely;
    - `AsGodotDictionary`, `TryGetValue`, `AsGodotArray` and `AsString`.

Both files are written to your checkout and hash-verified. Each was written only if its file was unchanged since it was read.

## Checks run here

- **The C# lexer:** clean.
- **Calls with no receiver:** all resolve.
- **Members:** all placed in the project, or Godot and .NET API checked by hand.
- **Both em dash greps:** empty.
- **Line endings:** LF, with no BOM.
- **`MethodTrackGetParams`:** now appears only in a doc comment.

## Your steps

1. **Build, run, and Rehearse the Founding.** Expect `[StageDirection] founding: from res://Scenes/Prologue/Direction/founding.tscn.` The founding should then play as it did.
2. **Then the rest of SD2:** look, change one thing, assert, and commit (section 11 of the design doc).
3. **If the game closes again,** the ".NET Runtime" Error in Event Viewer has the stack.

## Open

- **Your rehearsal on this fix,** then the rest of SD2, SD3, and J6.
- **Optional:** report the Godot bug upstream (`MethodTrackGetParams` from C#).
- **Carried over:**
  - Y1 to Y3;
  - S6 (inside C6), W5 and W6, Z14;
  - the copy pass;
  - T3, T4, H1; C6, A1, RevealPois;
  - the `TerrainNoiseAmplitude` cleanup;
  - the empty `.claude_tmp` folder on the Mac.
