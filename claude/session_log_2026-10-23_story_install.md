# Session log, 2026-10-23: the story packages installed on the PC

**Asked:** "Can you integrate the files from this conversation into my game files... Please only install the files needed for the game." Every package zip was attached.

**Done:** the newest version of each package is installed in the local checkout at `D:\Development\Fractured Arcana` (desktop-2e3anmt). Only game files went in: no docs, READMEs or `_build` folders. The change is uncommitted.

## Installed

- **Versions:** prologue v1.1.1, Part I v1.0.4, Wenna's arc v1, Aurel's arc v1.0.1, Hess's arc v1, Joren's arc v1, Cael's arc v1.0.1, Ondria's arc v1, Bram's arc v1.0.1, W4 v1.0.2, Part II v1, Part III v1.0.1, the finale v1 and the Hall of Lore v1. Older versions in the zips were skipped.
- **53 new files:**
  - `Data/Encounters` (14), `Data/Quests` (11) and `Data/Story` (12, a new folder).
  - `Data/Units` (11), `Data/Maps` (2) and `Data/Lore` (2, a new folder).
  - `Scripts/Data/FeatureBuilders/LoreCodex.cs`.
- **18 changed files:**
  - The eight `Data/Archmagi` files.
  - `resolutions.json`, with the seven audiences.
  - `city_stories.json`, `generic_encounters.json`, `ripples.json`, `fragment_arcs.json` and `the_convergence_encounters.json`.
  - `campus_restoration.json` and `incidental.json`.
  - `barks.json`, with 58 new barks.
  - `QuestLogView.cs`.

## Notes

- **The PC is at `ba8a0bb`.** GitHub `main` is one commit ahead, at `ac7ad6d` (the Arcanist cards). Before installing, every package was rebuilt against `ba8a0bb`: the twelve story builds and the lore build pass with identical data.
- **The new barks go at the top of the `barks` array.** That way a later pull of `ac7ad6d`, which appends two Arcanist barks at the end, merges cleanly. This was checked two ways: a three-way merge of `barks.json`, and the whole commit applied on top of the installed tree.
- **Nothing local was overwritten.** Before writing, all 18 changed files were byte-identical to `ba8a0bb`, and every write had a modification-time guard. Afterwards, all 71 files on the PC match the verified tree.
- **Assert Units, the debug button, will report two things.** It lists the prologue's `korro_*` units for their `inert` behavior, and `provost_wenna` and `anchor_moment` for the `ward` role, until the prologue's hooks (c) and (f) land.

## What works now, and what waits

- **Works now:**
  - The seven rewritten audiences.
  - Part I's road and city seams, and the Saint of Small Repairs rewrite.
  - The Warden arc and the fragment recover lines.
  - The fixed campus objectives and Leave a Mark's new summary.
  - The Hall of Lore, once the project builds.
- **Waits for wiring:** everything in `Data/Story` (C1, C2, C5 and C6), and the prologue (C3 and C4).

## Open

- Build the project: `LoreCodex.cs` and the `QuestLogView` patch have not been compiled yet.
- Commit once the build passes, then pull `ac7ad6d`.
