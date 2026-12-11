# Session log, 2026-10-26: the declaration exams, rulings E1 to E6

**Asked:** "E1, lets do free. E2 the teacher. E3 Grand hall set. E4, Scaled to the wizard. E5, Yes. E6, No."

**Rulings recorded:**
- In `docs/declaration_exams_v1.md`, section 8, with the defaults that were offered.
- R7e's exam fiction is amended for E2 (`docs/narrative_frame_addendum_r7e_intention_first_goal.md`, last section).

**Built** (as-built record: `docs/declaration_exams_e2_e5_v1.md`):
- **E1 and E6:** already how R7e was built. Retries are free and immediate; old saves get no credit. Nothing changed.
- **E2, the teacher:**
  - The teacher sets the practical with a line of their own and gives the brief in their own voice. There are lines for the seven companions and six archmagi who can teach, plus a default.
  - The briefs keep the prologue's mechanics paragraphs word for word.
  - A miss: the Register writes the note in the teacher's hand, then the teacher's word on sitting it again.
  - The pages are chronicle story data, shown by a new `ChronicleScheduler.Page`.
- **E3, a Grand Hall set:**
  - `HallSet.GrandHall.cs`: a guildhall from the building's own canon. It has long tables (doubled at tier 2), the Roll of Cycles, the charters, a hearth that still burns, stilled motes in the south light, and the guild's name over the doors.
  - Tier 3 adds a dais, eight chairs, and eight banners dyed as schools are declared.
  - Two recipes. The practicals sit their exams there (`examMapRecipe`); the prologue's stay in the Ceremony Hall.
- **E4, scaled to the wizard:**
  - `ExamScaling` reads the equipment combat will apply. It fits the apparatus's health, plate, mend and blows at spawn (`CombatManager.Exam.cs`).
  - The pages print the fitted numbers.
- **E5, a quest:**
  - "As Intended: <School>", for the founding intention only, under a new first Eternal category, First Goal.
  - Its steps are the gate's own, read live (a `declare:` counter family). Its six locked siblings are not counted as undiscovered.

**Written to the PC** (uncommitted, on top of the R7e pass): 21 files, 7 of them new.
- Every changed file matched its base byte for byte first, and the new ones were absent.
- Every write had a modification-time guard.
- All 21 matched by hash afterwards.
- No em dash on the PC, either grep.

**Checks** (static; no `dotnet` here):
- the lexer
- the declaration probe
- partial-class member clashes
- JSON round trips and id uniqueness
- 84 rendered pages
- the Grand Hall layout script (no overlaps; no light over the board)

**Delegated decisions** (with reasons, in the as-built doc, section 9). Among them:
- The apparatus is "of Master Korro's pattern", with no history: canon puts the fourth model in the Long Second.
- The Register writes the miss note in the teacher's hand, which reads right for every teacher and the fallback name.
- The hall is one room size at every tier.
- The fitting is capped at threefold health.

**Open:**
- **`dotnet build` and play:** the as-built doc, section 8.
- **Commit from the PC,** with the `.uid` files for `CombatManager.Exam.cs` and `HallSet.GrandHall.cs`.
- **Rulings G1 to G5** (the as-built doc, section 10):
  - G1: build the wizard's loadout at exam launch (default yes, outside an expedition)
  - G2: the teachers' copy
  - G3: the hall's look, from screenshots
  - G4: the banners' dyeing
  - G5: the fitting's tuning
- **Carried over:**
  - T1 to T4 (T2 defaults to yes, unbuilt)
  - H10, H1
  - the copy pass for `docs/prologue_script_v1.md`
  - slice 3 (C6), the Remembrancer's Hall anchoring, A1, RevealPois
  - the `TerrainNoiseAmplitude` cleanup

## Later the same day: rulings G1 to G5

**Asked:** "G1, default. G2, default. G3, Keep for now. G4, default. G5, Default."

**Recorded** in `docs/declaration_exams_e2_e5_v1.md`, section 10.

**Built: G1.** `DisciplineExam.Fitting` builds the loadouts as a deploy does (`EquipmentLoadout.BuildForRun`, with the run roster):
- It runs when the exam's page opens and again at launch.
- It never runs during an expedition.
- So the exam fields, and is fitted to, what the Armory shows, and the page's numbers match the fight's.

**G2 to G5** keep what is built:
- the teachers' copy until your text pass
- the guildhall look, for now
- banners dyed when declared
- the fitting formula, to be tuned from playtests

**Written to the PC:** `DisciplineExam.cs`. It matched the E2 to E5 version first, the write had a modification-time guard, and afterwards it matched by hash (`a210a5262cc78f4786410c449a4004d5c882cf57`). No em dash on the PC.

**Delegated decision:** the page builds the loadout too (D17), or it would print the old loadout's numbers while the fight used the new one.

**Open:** `dotnet build` and play (the as-built doc, section 8), then commit from the PC with the two new `.uid` files. The carried-over items are unchanged.
