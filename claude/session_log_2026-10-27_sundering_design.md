# Session log, 2026-10-27: the Sundering, the Long Second and the founding (design)

**Asked** (after the no-cap pass): rebuild the invasion as an unwinnable fight of the whole faculty, with the timer ending it in the Long Second; the player only survives, held alive by the unfinished naming; the hall frozen around the player, and visible exactly as it froze on every visit until the finale's return to the fight; then the founding of the guild, the moving castle, a seat of command, and a tutorial for the strategic layer.

**Delivered:** a design for ruling, `docs/sundering_long_second_founding_v1.md`. No code.

**The reading taken** (each is a ruling):
- "The proctor" is the Provost: the conferral is the spell, and its five clauses are the timer (Z1, Z3).
- The faculty fight from the dais and the tiers as volleys, never on the floor, so every canon image of the instant holds and no seat can die (Z2).
- The forced return is the Fracture. Every Keeper standing at the freeze moves again there, which gives the unlosable fight its stake (Z7, Z12).

**The case against, given first:** a fight that can be neither won nor lost can play as a long cutscene with a turn structure, and "explosive" is the costliest, least proven part of this engine.

**The design, in six slices** (8 to 12 sessions):
- S1: the Sundering rebuilt
- S2: the freeze, the walk-out and the saved tableau
- S3: the hall stage, the frozen fight on every visit
- S4: the founding scene in the Grand Hall, at the lectern
- S5: "The First Lunation", a ten-step guided quest with a "Next" line in the top bar
- S6: the Fracture resumed from the tableau, inside C6

**Checked against the code while writing** (static reading; nothing was run):
- **The camera** looks from your zone to the enemy's, so in the Sundering (anchors 0.25 and 0.75) the dais sits behind it. Hence the three framings (Z15), which also answer H10 and keep your ruling 6's "invasion happening behind you".
- **The hall set batches** its pieces into one MultiMesh per group, primitive and paint. The five pieces that break (the set beats) need groups of their own.
- **The existing `immortal`** floors lethal damage at 1 in `Unit.ComputeMitigation`, which live damage and the drag preview share. The hold is a unit field read beside it, so nothing can strip it, and its chip is raised from the field as the wards' chip is.
- **The volleys' damage** (about 45 to 60 a round at full strength) could clear the opening five in round 1. Hence a floor minimum.
- **The counter-volleys** were first written as the Foregone Conclusion's, but it arrives only in round 3. They are now the Keepers' together.
- **The founding's draft line** said "door", which would spoil the Door's reveal that follows it. Rewritten.

**Found, not fixed:**
- **The next reading has no visible way to begin** (Z14; high confidence in the code path, not run).
  - "Let It Unmake", "Let It Rest" and "Return to the Campus" load the standalone campus on the Guild tab, with the tab bar hidden.
  - The next reading begins only from the Expedition tab. The one way there is an accident: the deck screen's Back, then the Gatehouse.
  - The flag is not saved, so quitting there reloads the ended reading as live.
- **A third empty chair** (Z16): the traitor is out of their chair at the sphere, so the frozen dais has three empty chairs, while Hess's hour inside says two.

**Rulings needed:** Z1 to Z16, in the design's section 11.

**Open:**
- **On "go ahead":** S1, the Sundering rebuild.
- **Queued:** W5 and W6, as their own pass, after your build.
- **Housekeeping, yours:**
  - `dotnet build`
  - commit from the Mac, with the two untracked `.uid` files (`CombatManager.Exam.cs.uid`, `HallSet.GrandHall.cs.uid`)
  - delete the empty `.claude_tmp` folder in the repo root
- **Carried over:**
  - T3, T4, H1
  - the copy pass for `docs/prologue_script_v1.md`, plus Hess's chair line in her arc (Z16)
  - slice 3 (C6), the Remembrancer's Hall anchoring, A1, RevealPois
  - the `TerrainNoiseAmplitude` cleanup
