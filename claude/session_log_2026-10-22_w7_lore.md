# Session log, 2026-10-22: the Hall of Lore (W7, task 13)

**Asked:** "go ahead and continue" (2026-10-22). Read as: F-1 to F-17 ruled as recommended, with no overrules, and the go-ahead for W7.

**Delivered:** `w7_v1.zip`, with the Hall of Lore package, three point releases and nine docs. Everything was built and checked against `main` at `ac7ad6d` with the prologue and every story package.

## What shipped

- **`lore_codex_v1` (new).** 116 entries in ten subjects, 8,743 words. 63 are for the ids the story packages grant (5,176 words). 53 are for ids `main` already grants with no text behind them (3,567 words).
  - The codex is C7, new: `LoreCodex.cs`, a 158-line drop-in loader for `Data/Lore`, and one patch that turns the 30 lines of `QuestLogView.BuildLoreInto` into 84.
  - One Register bark, `lore.first_entry`.
  - Two fixes to `main`'s quest data: five campus objectives, and Leave a Mark's summary.
- **W4 v1.0.2, Aurel's arc v1.0.1 and Cael's arc v1.0.1.** Six sentences said the gatehouse wards were still breaking, which stops being true once Raise the Threshold Wards is done. Each now holds either way. Six strings changed in three files; everything else is byte for byte the same.
- **Docs:**
  - `docs/lore_codex_v1.md` (new): rulings W7-1 to W7-10, pending, and every entry with what grants it.
  - `docs/story_wiring_v1.md`: C7, new, and found item 9.
  - `docs/canon_sheet_v1.md` v1.9: F-1 to F-17 ruled; W7's canon added as defaults (sections 4.5, 6.4, 8.1, 10.1, 12 and 14).
  - `docs/chronicle_finale_v1.md` records F-1 to F-17 as ruled.
  - The W4, Aurel and Cael docs note their point releases. Parts II and III note the re-check.

## Decisions to rule (W7-1 to W7-10, all recommended yes)

- **Scope.** Every granted id gets an entry, `main`'s 53 included (W7-1). The codex is data plus one small loader, C7 (W7-2).
- **Shape and voice.** Ten subjects, entries in unlock order, and Unindexed for ids with no entry (W7-3). A plain second-person voice, not the Register's (W7-4).
- **The bodies.** Static, and true on every path. They never name or gender the traitor, and never confirm Kassian (W7-5).
- **The Register.** One explain bark, for the Hall's first entry (W7-6).
- **Fixes on `main`.** Five campus objectives (W7-7). Leave a Mark's summary moves into the fiction (W7-8): yes, unless the line is a deliberate in-joke.
- **Point releases.** The gatehouse sentences (W7-9).
- **Still owed.** The II-6 dossier lines wait for C5's dossier tiers. The Remembrancer's Hall anchoring waits for C2's last item (W7-10).

## Found while writing

- **Three loaders may load nothing in an exported build.** `QuestLoader`, `UnitRegistry` and `ItemDatabase` check `DirAccess.DirExistsAbsolute(ProjectSettings.GlobalizePath("res://..."))` before they open their folders. Godot documents that `globalize_path` with `res://` does not work in an exported project.
  - Fix: delete the check. Each loader already handles a null from `DirAccess.Open`.
  - Confidence: high on the documented behavior, moderate on the outcome (not run in an export).
- **Five campus objectives** were built from their quest titles ("Find the ring the half-rung bell"). W7's patch fixes them.
- **Leave a Mark's summary** was a design note about "the encounter layer". W7's patch fixes it.
- **The gatehouse:** see W7-9 above.
- **The build:**
  - It inventories every lore grant, on `main` (its JSON and the literals in `CampusLandmarkData.cs`) and in every package. It fails on any id without exactly one entry.
  - A C# lexer accepts every file on `main` and the new code.
  - Every body is checked for the R21 framing. The ten entries where the traitor is present are checked for pronoun guesses.

## Verified

- All 12 story packages rebuild byte for byte against `ac7ad6d`, with the point releases in place.
- All six story simulations pass. The finale's plays 533 finales.
- 166 injected faults in the story packages are rejected, and 27 in the lore build.
- The lore simulation plays:
  - a save with only `main`'s ids (53);
  - a full story save (112 ids);
  - edge and empty saves;
  - a save from before `Data/Lore` exists;
  - subjects the data does not list.
- `git apply --check` is clean on `ac7ad6d` for all three lore patches. The renderer patch reproduces the block swap exactly.
- The lore package rebuilds from its own `_build` with identical data.

## Open

- W7-1 to W7-10 to rule.
- C7 is not compiled (no .NET SDK here), so the first Godot build is its test.
- The export check in the three loaders (found item 9).
