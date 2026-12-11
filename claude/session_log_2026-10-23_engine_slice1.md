# Session log, 2026-10-23: engine slice 1 (C1, C2, C3 and C5)

**Asked:** "Lets go ahead and build out the C1 to C6 implementations."

**Plan:** C1 to C6 is roughly 15 sessions of engine work, so it is built in dependency slices with a build between each. Slice 1 is C1, C2, C3 and C5: everything the story data needs to fire, apart from the prologue director (C4) and the finale (C6).

**Done:** slice 1 is written to the PC's working tree (`D:\Development\Fractured Arcana`, on top of `05114b0`). It is uncommitted and not yet compiled. The as-built record, with every deviation and ruling, is `docs/story_wiring_addendum_slice1.md`.

## Written

- **2 new files:** `Scripts/Systems/Chronicle/ChronicleData.cs` and `ChronicleScheduler.cs`.
- **30 changed files:** 59 exact-match edits. Each edit had to match exactly once on `05114b0`.
- **Save:** one new save struct (`ChronicleQueued`, on `CycleState.ChronicleQueue`) and two plain fields (`CycleState.ReadingDeeds`, `EternalLedger.CoConspiratorId`), with a one-shot round-trip assertion.

## Checks run

- **No compiler was reachable.** The .NET SDK host is blocked from the container, and the PC's Linux VM has no SDK. So the checks were static.
- **Lexer and declarations:** a lexer pass over all 32 files, with declarations compared against `HEAD`. Nothing was lost or duplicated.
- **Local names:** checked for clashes in every edited method.
- **Member existence:** every `.Member` the new code calls resolves to a declaration in the repo, or to .NET or Godot.
- **Signatures:** spot-checked by hand, including `ResolutionOptions`, `SetFlag`, `QuestEvents.Raise`, `TryLocalToWorld` and `SavedWeather`.
- **JSON shapes:** every field in the twelve story files has the type the C# shapes expect, so System.Text.Json will not throw on load.
- **Tokens:**
  - No line token collides with an argument name.
  - Every token in every panel a beat shows has a source.
- **Simulations:** all six package simulations were run under the shipped reference and under a copy carrying the C# deviations. Both pass, and their traces are identical over 336,567 raise and drain events.
- **The PC:**
  - Before writing, the 30 files were byte-identical to `05114b0`.
  - Every write had a modification-time guard.
  - Afterwards, all 32 files matched by hash.
- **Em dashes:** both greps are empty on the PC.

## Open

- **Build:** `dotnet build *> build.log` from the repo root, then fix whatever it reports.
- **Godot `.uid` files:** the editor generates them for the two new scripts on next open. Commit them with the slice.
- **Rulings needed:** three, listed at the end of the addendum: campus Overthrow fights and on_combat_end, field runs and on_shard_zone, and the recap on old saves.
- **Next:**
  - slice 2, C4 (the prologue director, which replaces the B-1 bridge);
  - slice 3, C6 (the Convergence director).
