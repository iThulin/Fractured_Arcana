# Session log 2026-10-13: Chronicle Part I (W3)

## Done

- **Rulings from earlier today confirmed in the Project** after a workspace reset: R28 to R30, the R7b amendment, P-3 to P-5, E-1 and E-2 are marked ruled in `docs/canon_sheet_v1.md` (v1.3) and `docs/prologue_script_v1.md`.
- **Part I delivered:** `chronicle_part_one_v1.zip` and `docs/chronicle_part_one_v1.md`, built against `main` at `ba8a0bb`.
  - 21 panels (`Data/Encounters/chronicle_part_one.json`): I-1 News of the Fall; I-2 In Another Hand; seven first contacts plus two Corrupted variants; I-4 the traitor's Sending; the conferral; the Ceremony Hall at rest; angle 1; As Read; the first Examiner report; the Sky Re-reads Itself; the new-reading minute; the World Hardens; Strangers.
  - Scheduler table for C1 (`Data/Story/chronicle_part_one.json`): 20 beats, 97 lines, eleven hooks. The doc's §7 specifies C1 and C2 down to raise sites.
  - Quest `q_begin_when_the_bell_stills` (compendium 3.4); barks `enemy.borrowed` and `strategic.first_shard_zone`.
  - Seams that fire with no code, through `patches/encounter_pools_part_one.patch`: three city stories, three road encounters, the 4.5 ripple, and the Saint of Small Repairs rewrite.
  - Checks: C# field names from source, id and title collisions, every token and line resolves, a reference run of the C1 rules over every hook (`_build/simulate_p1.py`), twelve injected faults rejected.
- **Prologue v1.1.1:** three spellings in `prologue.json` made American (gray, colors, apologized); the doc's British spellings fixed too.

## Found (one-line fixes for the engine)

1. `WizardName` lives on `CycleState` and `BeginNewCycle` does not copy it: from the second reading the name reads "Wizard".
2. Corruption no longer raises `QuestEvents` (`corruption_advanced`, `archmage_corrupted`); the 4.5 ripple needs it back.
3. `DeclarationService.ConferralLine` finishes the formula instead of the naming clause and prints `FindFacultySource`'s debug suffix.
4. The prologue's full skip should set `prologue_practical_<school>`.

## Open

- Rulings PI-1 to PI-12 (doc §10). Canon sheet v1.4 follows them; it should also fix "Colour" in §4.4.
- Next task: #8, Wenna's arc as the archmage template (W5).
- The zip's `_build/` folder holds the generator and checks, reusable for Parts II and III.
