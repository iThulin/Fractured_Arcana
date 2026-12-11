# Session log, 2026-10-27: no round cap on the checklist fights

**Asked** (after W1 to W7): "Your defaults are correct. the only thing i dont like is the hard 6 round limit. Should we make the fight last until the player is able to acheive the conditions, or die in the process?"

**Answered, then built:** yes, drop the cap, with an exit that reads right.
- **The case against "or die"** (high confidence, from the unit data): nothing in the practicals forces it.
  - Three apparatus deal no damage: the Frost Plate, the Proving Coil and the Dummy Rack.
  - Both arms hit only a marked square, the Target Frame reaches 4, and the Tiller walks one a round.
  - So a stuck candidate's only exit was Esc, then Forfeit Combat. That played the floor verdict in the prologue even at full health, and the cap had been what delivered the hint.

**Built** (as-built record: `docs/apparatus_wards_and_exam_checklists_v1.md`, section 12):
- **No cap:** the trial and the eight practicals have `rounds: 0`. Each ends on its pass unit or its checklist, on the floor, or on a yield.
- **The yield:** in a checklist fight the pause menu's Forfeit Combat reads "Yield". The director reads a yield as the bell: a practical's time verdict (the hand bell, or the exam's miss page with the remark) and the trial's plain verdict.
- **The copy:**
  - the wards' notes name the yield
  - the briefs' "Six rounds" became "Take as many rounds as you need"
  - the exam page and the default brief lose "within its rounds"
  - Seraphine's "The apparatus gets its rounds" became "its wards"
- **Assert Prologue** no longer requires a cap.

**Written to the Mac:**
- 10 files, none new. Before the write, each matched its starting version byte for byte. Each write had a modification-time guard.
- Afterwards, all 10 matched by hash. Neither em dash grep finds anything.

**Checks** (static; no `dotnet` here): the lexer, declarations, JSON round trips and ASCII, a scan of all copy for "rounds", the em dash greps, the house-copy words.

**Delegated decisions:** D31 to D36, in the as-built doc's section 12. Among them:
- The trial loses its cap too.
- A yield is the bell, never the floor.
- The yield is the pause menu's button, relabeled.
- `rounds: 0`, not a new objective kind.

**Open:**
- **`dotnet build` and play:** the as-built doc, sections 7 and 12.
- **Rulings C1 to C3** (the as-built doc, section 12):
  - the trial uncapped too
  - no stall nudge
  - the yield in the pause menu only
- **W5 and W6:** next, as their own pass. W5 is bigger than first called: Spell Weave's cost cut is small, but Eldritch Catalyst's extra target and Arcane Echo's echo need the resolver to add targets.
- **Housekeeping:**
  - commit from the Mac, with the two untracked `.uid` files (`CombatManager.Exam.cs.uid`, `HallSet.GrandHall.cs.uid`)
  - delete the empty `.claude_tmp` folder in the repo root
- **Carried over:**
  - T3, T4
  - H10, H1
  - the copy pass for `docs/prologue_script_v1.md`
  - slice 3 (C6), the Remembrancer's Hall anchoring, A1, RevealPois
  - the `TerrainNoiseAmplitude` cleanup
