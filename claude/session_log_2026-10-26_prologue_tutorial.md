# Session log, 2026-10-26: the founding intention and the trial checklist

**Asked:**
- **Six playtest notes** (2026-10-26, after the hall's pass 3). Notes 3 to 5 became the hall's pass 4: see `claude/session_log_2026-10-25_ceremony_hall.md`.
- **Note 1, answered by ruling:** "The choice of a school after you already have selected your school in the first screen feels weird."
- **Note 2:** the prologue text is "fine, but boring". This is the user's own task, so nothing was changed for it.
- **Note 6, answered by ruling:** the Examiner fight "feels kind of flat" and its objective is hard to read. "Most tutorials have you play through a series of actions and you see a counter mark up as you achieve that first goal."

**Rulings** (the user's picks; the first is not the option I recommended):
- **Q1, "Founding pick is the intention":** all eight unlock at founding as the stated intention, and the Examiner reads it back. I had recommended a read-only founding list. Recorded as canon in `docs/narrative_frame_addendum_r7d_founding_intention.md`.
- **Q2, "Checklist ends the trial"** (recommended): counters in the objective banner; the bell stills when all are done, with a round cap.
- **Q3, all four steps:** walk, damage the Examiner, step off her marked square, answer with a Reflex. I had suggested the first three. The Reflex step was kept, and the label carries "(keep 1 mana)" because mana is what gates it.

**Done:** the as-built record is `docs/prologue_founding_and_checklist_v1.md`.
- **The founding screen** marks the intention: any school, or unstated. The guild still founds as an Adept.
- **The Examiner reads it back** in a new panel. She answers with the question's own line for that school.
- **A save founded without an intention** is still asked.
- **The trial** has the four-step checklist. The engine counts the steps in a new `CombatManager.Tutorial.cs`, from data in `prologue_fights.json`.
- **The trial's round cap** is now 6 (it was 3). The rules line no longer promises three rounds.

**Written to the PC** (uncommitted, on top of the hall's pass 4):
- **New:** `Scripts/Systems/Combat/Core/CombatManager.Tutorial.cs`.
- **Changed:** `PrologueDirector.cs`, `NewGameScreen.cs`, `CombatManager.cs` (3 one-line hooks), `CombatManager.EnemyIntents.cs` (1), `CombatManager.Objectives.cs` (2), `Unit.cs` (`DamageLandedThisCombat`), `prologue.json`, `prologue_fights.json`.
- **Verification:**
  - Every file matched its pass-4 version before the write, byte for byte.
  - Every write had a modification-time guard.
  - All nine matched by hash afterwards.
  - No em dash.

**Checks:**
- **Static only.** The PC's Linux shell has no `dotnet`, and policy blocks the .NET download host here.
- **Lexer:** passes on all seven C# files.
- **Declarations:** probed.
- **Local scopes:** no clashes.
- **JSON:** both files are round-trip-checked and parse.
- **The flow:** traced by hand.

**Delegated decisions, with reasons:**
- **The damage counter counts shield and armor too**, through a new `Unit.DamageLandedThisCombat`. The Examiner braces for +2 armor in round 1, so a counter of health alone would sit at 0 after the first hits and read as broken.
- **The dodge counts any strike that lands on a tile locked onto you after you left it.** That is her charged spell and her later shots. Every enemy strike is tile-locked, so this is the honest reading of "step off her marked square".
- **The reflex counts only during her turn**, in a priority window. "Answer" means answering her.
- **The trial is won at the first settled moment of your turn**, never mid-stack. Objective wins go through the same `CheckCombatEnd` latch as every other win.
- **The round cap is 6.** The earliest finish is round 3's enemy turn, which wins at the start of round 4. Six leaves two more chances at the Reflex.
- **Unstated is a checkbox under the list,** not a ninth card. The detail panel is built around a school, so a ninth card would have had nothing to show.
- **The read-back reuses the question's replies** through a token, so there is one set of nine lines to maintain.

**Open:**
- **`dotnet build` and play:**
  - a new game with a non-Adept intention
  - one with it unstated
  - the trial
- **Commit from the PC,** with `CombatManager.Tutorial.cs.uid` and the hall's pass 4.
- **Rulings T1 to T4** are in the as-built doc, section 6:
  - checklists for the practicals
  - explanations for the mulligan and deployment after the prologue
  - a voice for each step
  - whether the Examiner yields at 1 HP
- **The copy pass:** `docs/prologue_script_v1.md` still has the question, "Behind you" and the 3 rounds.
- **Carried over:** slice 3 (C6), the hall's H1 copy fix, figures, the Remembrancer's Hall anchoring, A1 and RevealPois.
