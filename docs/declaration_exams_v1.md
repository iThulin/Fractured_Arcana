# The combat layout, the common practical and the declaration exams (as built)

**Status, 2026-10-26:** written to the PC (`D:\Development\Fractured Arcana`), uncommitted, on top of the hall's pass 4 and the trial checklist (all on `f3788cf`). Build: pending. No compiler is reachable from this workspace, so every check below is static.

**Amended later the same day by rulings E1 to E6** (section 8; as built in `docs/declaration_exams_e2_e5_v1.md`):
- **E2:** the teacher, not the Register in the Examiner's voice, sets the practical and gives the brief. The pages moved to `Data/Encounters/declaration_exams.json`, with their lines in `Data/Story/declaration_exams.json`. So in section 4 these no longer hold:
  - step 4's framing
  - "The data" and the two panels' text
  - `PrologueDirector.ExamPanel` and `ChronicleScheduler.FacultyNameFor`
- **E3:** the exams are sat in a Grand Hall set, which closes section 8's "The exam's floor".
- **E4:** the apparatus is fitted to the wizard, which answers section 8's strongest case.
- **E5:** the first goal is also a quest log entry.
- **E1 and E6:** retries stay free, and old saves get no credit, both as built here.

**Amended 2026-10-27** (`docs/apparatus_wards_and_exam_checklists_v1.md`): each practical now has a checklist of its school's verbs, and its apparatus is warded until the steps are done. None has a round cap: each runs until the apparatus breaks, the wizard falls, or the candidate yields from the pause menu (section 12 there). So section 8's "3 or 4 rounds", the opening page's "within its rounds", and step 8's "the rounds ran out" no longer hold.

**Asked** (the playtest after R7d, with a screenshot of the trial):
- "The Round 1 box and all of its options are blocking a large amount of the screen." Move it to the right, under the enemies, in a more traditional layout, with the player and enemy boxes at the top.
- "I'm tempted to do an initiative type counter in the center for your selectable characters, but the combat does not follow a true initiative style so i'm not sure its needed."
- "in this trial i selected the elementalist as the intent but got the adept deck. Is that intended behavior, and if so what is the point of the intent system being allowed to select other classes."
- "under the current system there is nothing locking the classes that are not unlocked from being played. I want to have a sense of progression in the unlocking of content."

**Rulings (Magos, 2026-10-26):**

| # | Question | Ruling |
|---|---|---|
| L1 | Where the turn panel goes | Your direction: right-hand side, under the enemy roster. |
| L2 | An initiative counter for the party? | **"Build the party strip":** party chips at the top center, with portraits, AP pips and click to select. No turn order, since the player phase has none. |
| I1 | What the intention is for, and the class locks | **"Intention is the first goal"** (my recommendation): the prologue is all Adept, the seven schools show locked at founding but can still be marked as the intention, and each school's practical becomes the Grand Hall exam that declares it. Canon: `docs/narrative_frame_addendum_r7e_intention_first_goal.md`. |

**The answer to the question:** yes, the Adept deck in the trial was intended (R6). What was not right was the practical and the Sundering then dealing the intended school's folio. In the campaign the schools were already locked (`DeclarationService`). The prologue was the only way around the lock. Under R7e it is closed.

## 1. The combat layout (`CombatUI.cs`, `HudManager.cs`)

**The right column** (300 px, top right; built first this session):
- The enemy roster, then the turn panel under it: the phase, the objective or the trial's checklist, and the hint.
- It grows downward with its content.
- The turn panel's text is left-aligned. The checklist's text is sized for the column (`CombatManager.Tutorial.cs`).
- It replaced the top-center banner that covered the board.

**The top inset:**
- Both top panels sit flush at the top when the global bar is hidden (the prologue's fights), and under it otherwise.
- The test is `HudManager.BarShownForCurrentScene()`, the bar's own visibility rule evaluated on demand. The bar is 60 px.

**The party strip** (top center):
- One chip per party unit (the ward stays out, as before), each 150 px wide:
  - a 40 px portrait
  - the name
  - AP pips
  - HP text and the HP strip, unchanged
- **Click a chip to select that unit** (the same `UnitButtonPressed` signal as before).
- **The portrait** is `res://Assets/Portraits/Units/<CompanionId>.png`, then `<DefinitionId>.png`, when the file exists. Otherwise it is a crest in the school's color with the unit's initial. Martials read neutral. Dropping a PNG in that folder replaces the crest.
- It replaced the chips above the log ticker. The 3-line ticker stays at the bottom left.
- **The fit:** at 1920 px, the span between the 280 px left panel and the 300 px right column fits 8 chips.

**Why not an initiative counter:** you are right that it would mislead. Combat is phase-based: every player unit acts, in any order, then the enemy phase runs. An initiative bar implies an order that does not exist. The strip shows who still has actions, which is the question you actually ask during your phase.

## 2. The prologue is all Adept (R7e)

**`PrologueDirector.PracticalSchool`** now returns the common practical, `adept`, for every save.
- **Exception:** a save that began a school's practical before R7e (its `prologue_practical_<school>` flag is set) keeps that school, so it resumes and reads as it was sat.
- **Everything downstream follows the common practical:**
  - the apparatus panel, the brief, the verdicts and their remarks
  - the `{practical_name}` line (the Engineer's Sending reads "the Caster Arm")
  - the recap, the profile line
  - the Sundering's `folio_sat`, so the Sundering is fought with the Adept folio

**Copy** (`prologue.json`):

| Panel | Was | Now |
|---|---|---|
| `prologue_trial_intention` | "What do you intend to be named? You will sit your practical in it, so the board has something to argue about." | "What do you intend to be named? Every candidate sits the common practical this morning, whatever the answer. The board argues about the rest this afternoon." |
| its unstated reply | "...and decide again. You will sit the common practical, which is the hardest one to show off in. Noted all the same." | "...and decide again. Noted all the same." |
| `prologue_trial_intention_read` | "...as you filed it: {intention_on_file}. The board sets your practical by it, so it has something to argue about." | "...as you filed it: {intention_on_file}. Every candidate sits the common practical this morning, whatever they filed. The board argues about the rest this afternoon." |
| `prologue_practical_apparatus` | "'Yours is going on now.'" | "'This morning it wears the common one.'" |

- **The Adept reply is kept:** "You will sit the common practical, then, and mean it." It reads better under R7e. Everyone sits the common practical, and the Adept candidate means it.
- **The skip offer** (`PrologueScreen`) read "You have played the {practical} prologue before", which printed "the The Caster Arm prologue". It now reads "You have played the prologue before on this computer."

## 3. The founding screen (`NewGameScreen.cs`)

**Locks restored:**
- The seven schools besides Adept read "🔒 <School>".
- Adept reads gold, with "you begin here" on its identity line.
- Any school can still be marked as the stated intention, and "Leave my intention unstated" stays.

**The detail line:**
- Adept: "YOU BEGIN HERE", plus ", and you intend to be named here." when it is the marked intention.
- A locked school, marked: "🔒 YOUR STATED INTENTION: your first goal. Declare it in the Grand Hall with a teacher, 8 mastery and its practical."
- A locked school, intention unstated: "🔒 LOCKED. Declare it in the Grand Hall with a teacher, 8 mastery and its practical."

**The header:** "Every guild begins as an Adept: the fundamentals and no discipline, and every candidate sits the final examination in it. The other seven are locked. State the one you intend to be named into, and it becomes your first goal. Disciplines are declared later, in the Grand Hall: each takes a teacher, that school's mastery, and its own practical."

**"Found the Guild"** stays enabled. Its tooltip names the first goal and says every candidate sits the common practical.

**Colors:** the row name colors now come from `UITheme` (Gold, TextPrimary, TextSecondary, TextDim). Two inline colors I added for R7d are gone.

## 4. The declaration exams (`DisciplineExam.cs`)

**The flow:**
1. The Disciplines section (the Grand Hall's panel, in the city or the campus) lists each school with its gate: "Teacher · Mastery x/8 · Grand Hall · Practical -".
2. **The first goal.** Under the tally, "Your first goal: <School>, the discipline you intend to be named into." It shows until that school is declared, and not at all for Adept or unstated.
3. **The gate.** When a school's gate is met (a teacher, 8 mastery, the Grand Hall), its row offers **Sit the practical** instead of Declare.
4. **The page.** Pressing it opens the practical's page under the row: the school's prologue brief, framed as the Register reading the Examiner's page. Then come **Begin the practical.** and **Not yet.**
5. **The fight.** Begin launches that school's practical, exactly as the prologue dealt it:
   - its 10-card folio with 5 innate cards, the wizard alone
   - the apparatus as the pass unit, which ends the fight when it breaks
   - the round cap
   - the hall board and set
   - no rewards, no mastery from casts, no honored dead, no Marginalia
   - no opening-hand sculpt, and deployment confirmed by itself
6. **The return.** The fight returns to the scene it was sat from, landing in the home city when that is the strategic hub. That scene consumes the return.
7. **A pass** declares the school (`DeclarationService.Declare`, which re-checks the gate) and shows the Part I conferral (I-5) with the toast "<School> declared."
8. **A miss** (the rounds ran out, or the wizard went down) shows the miss page, the toast "The <School> practical is not passed. You may sit it again." The row still offers the practical.

**How it differs from the prologue's practical:**
- **The Register speaks in its own voice.** `PrologueMode` is empty, so the generic barks explain the school's mechanics the first time they fire, instead of the Examiner's trial minutes.
- **The global bar shows,** as in any fight.
- **The chronicle counts it as a fight.** `on_combat_end` is raised with `prologue` false. One effect: the Engineer's two trial beats, which listen for any fight once his ask is set, can follow an exam.

**The data** (`prologue.json`, two new panels; tokens are filled by `PrologueDirector.ExamPanel`):

| Token | Value |
|---|---|
| `{exam_school}` | The school's name |
| `{exam_name}` | The practical's title, "The Frost Plate" |
| `{exam_brief}` | The practical's brief, verbatim |
| `{exam_remark}` | The practical's `remarkTime` |
| `{faculty_name}` | The teacher's clean name (`ChronicleScheduler.FacultyNameFor`), or "someone who stayed" |

- **`declaration_exam_open`**, title "{exam_name}". The body: "In the Grand Hall, {faculty_name} turns the Register back past the line that stopped at Commencement, to the morning of the examination, and finds the page the board set for the {exam_school} practical. It is written out in the Examiner's hand, and the Register reads it to you in her voice." Then `{exam_brief}`. Then: "Break the apparatus within its rounds, and the line that stopped can be finished. If it is still standing at the end, you may sit the practical again." Its choices are "Begin the practical." and "Not yet.", which the row's two buttons use.
- **`declaration_exam_failed`**, title "{exam_name}". The body: "The apparatus is still standing, and the Register writes nothing on the line that stopped." Then: "In the margin of the page, in the Examiner's hand: '{exam_remark}'" Then: "'Again, when you are ready,' says {faculty_name}." Its one choice is "When I am ready."

**The code:**
- **`DisciplineExam`** (new, static):
  - `HasExam(school)`: any school but Adept with a practical in the data
  - `HasPassed(save, school)`
  - `OpeningPanel(save, school)`
  - `Sit(host, save, school)`: re-checks the gate, picks the return scene, launches
  - `ConsumeReturn(scenePath)`: returns an `Outcome` with the panel and toast to show
  - **Why static:** the pending school has to survive the scene change and back, and both hubs call `ClearScriptedSession` on the way in, which clears the router's scripted fight id.
- **`PrologueDirector`:**
  - `HasPractical`, `ExamPanel`, `LaunchExam`, `ExamOutcome`
  - `Launch` now calls a shared `LaunchFight(tree, fightId, save, returnScene, registerMode)`
  - one rule for a practical's result, `PracticalOutcome`: pass if the pass unit fell, time if the fight was won on rounds, floor otherwise
  - `Render` takes extra tokens
  - asserts: the two panels exist, and the opening has two choices
- **The hosts:**
  - **`StrategicView.Exam.cs`** (new partial) consumes the return in `_Ready`, ahead of every other consumer, and shows the outcome at the first quiet moment (`PollChronicle`), before any chronicle panel.
  - **`CampusScreen.ConsumeCampusCombatReturn`** consumes it for the standalone campus (the slot picker, the end-of-reading ritual) and shows it at once.
- **`CampusGuildPanel`:** the Practical mark, "Sit the practical", the page under the row, the first goal line. A stale Declare press on a school whose practical is not passed opens the page instead.
- **`ChronicleScheduler.FacultyNameFor(save, school)`** (new, public) gives the teacher's name without the UI's "(arc 2)" or "(allied)".

**Storage:**
- A new meta flag, `declaration_exam_passed_<school>`. It lives in the existing `MetaNarrativeFlags` string list, so there is no schema change.
- Declaring still writes `declared_<school>`.
- **The pass flag's job:** if a pass ever came back while the gate had closed, the row would offer Declare without the practical once the gate reopens.
- The exam never sets `prologue_practical_<school>`. That flag is what the prologue's resume rule and the Engineer's `{practical_name}` read.

## 5. Files

| File | Change | Blob on the PC |
|---|---|---|
| `Scripts/UI/CombatUI.cs` | the right column, the top inset, the party strip | `ebbd5c1860c2b4b99d2f6a74c6fdfdc485163889` |
| `Scripts/Systems/HudManager.cs` | `BarShownForCurrentScene` | `7b3db93a3736401b8f029268974e2e4859e031b2` |
| `Scripts/Systems/Combat/Core/CombatManager.Tutorial.cs` | the checklist text for the column | `eb699291bc69568fc2edf84fbcac0cba7f81d2cf` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | the common practical; the exam API; asserts | `ac5997aff169de44b3d979323d07035979434d30` |
| `Scripts/Systems/Prologue/PrologueScreen.cs` | the skip offer's copy | `21d556c98b3fba462f15c59dbfdfb3c2e7ffc18d` |
| `Scripts/Systems/Campus/DisciplineExam.cs` | new | `bfed7f44f4157d230652bdcd477ce815d9b933f2` |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | the rows, the page, the first goal | `b94cfd68035d2a31b50b6c1d6c2b7500312334ef` |
| `Scripts/Systems/Campus/CampusScreen.cs` | the return hook (12 lines) | `a176e1c9f6432f3e093d27bf3ff6c3388df5146c` |
| `Scripts/Systems/Strategic/StrategicView.cs` | two hooks (8 lines) | `ab142e7d066b6a89ea1afd9a21e5d2751b4662b9` |
| `Scripts/Systems/Strategic/StrategicView.Exam.cs` | new partial | `890c861df0682465652edfa86bb0dc918bfa6a93` |
| `Scripts/Systems/Chronicle/ChronicleScheduler.cs` | `FacultyNameFor` | `82467b3b8be206908363d8266a366f28517c7d48` |
| `Scripts/UI/NewGameScreen.cs` | the locks and the first goal | `689872ddfd5965cda9ca2c9556ab7a9c69a242ab` |
| `Data/Encounters/prologue.json` | three Examiner lines; the exam's two pages | `df0bd4846d0ecca6e3f6fbddf6302602ed9f4b03` |

- **The live files** were changed by exact-once edits (the guild panel, the two hubs, the chronicle, the founding screen, the director and the hall screen). The data is a round-trip-checked JSON rewrite.
- **Before the write,** every changed file on the PC matched the version the edits started from, byte for byte. Each write had a modification-time guard. Afterwards all 11 matched by hash.
- **`CampusScreen.cs` keeps its byte-order mark.**
- **Godot will generate** `.uid` files for the two new scripts when the project opens. Commit them with the scripts.

## 6. Checks

- **Lexer:** all 9 changed or new C# files pass in this pass, and CombatUI passed for the strip.
- **Declarations:** every repo name the new code uses is declared where expected, with the access it needs:
  - the two private consts the hosts use
  - `EnsureCityExploreToasts` and `ShowFloatedPanelNarrative` through the partial class
  - the `UITheme` colors
- **Local scopes:** no new local clashes with one in an enclosing scope.
- **Data:** `prologue.json` parses and round-trips. All seven exam pages render with no token left literal (rendered in a script from the data).
- **Em dash:** none in the repo on the PC, either grep.
- **Not verified:** nothing has run in Godot. In particular these rest on reading the code:
  - that `tree.CurrentScene` is the strategic scene while the campus overlay is up (the overlay is a child layer of StrategicView)
  - that the fight's return reaches `StrategicView._Ready` with the router still pending (the scripted-fight return path is the prologue's, with another scene)

## 7. Test after `dotnet build`

1. **Any fight:**
   - The enemy roster and the turn panel are at the top right.
   - The party strip is at the top center: crests, or portraits if any PNGs exist.
   - Clicking a chip selects that unit.
   - In a prologue fight (no bar), the top panels sit flush at the top.
2. **New game:**
   - The seven schools read "🔒".
   - Marking Elementalist shows the first goal line in the detail panel.
   - Founding works.
3. **The prologue with that intention:**
   - The read-back ends "whatever they filed."
   - The apparatus wears "the common one".
   - The brief is the Caster Arm, and the log reads `[Prologue] Launching prologue_practical_adept (deck folio, mode trial, back to res://Scenes/Prologue/PrologueScene.tscn).`
   - The Sundering deals the Adept folio.
4. **The Grand Hall, Disciplines:**
   - "Your first goal: Elementalist, ..." shows under the tally.
   - Each locked row ends "· Practical -".
5. **A school whose gate is met** (a teacher at arc 2 or an Allied archmage, 8 mastery, the Grand Hall):
   - Its row offers "Sit the practical", and the page opens under it.
   - "Begin the practical." launches the fight, with `[Exam] Sitting the <School> practical (back to ...)`.
6. **Break the apparatus:**
   - You come back in the home city.
   - The toast reads "<School> declared."
   - The conferral panel shows, and the log reads `[Exam] The <School> practical came back: pass (won True), declared True.`
   - The row reads Declared.
7. **Sit another and let the rounds run out:** the miss page and its toast show, and the row still offers the practical.
8. **Campus debug panel, "Assert Prologue":** PASS.

## 8. Risks and rulings needed

**The strongest case against this design** (moderate confidence): the exam adds a fourth gate to a ladder whose pacing (A3: "first declaration within cycle one, 30 to 60 minutes in") was set without it.
- The exams are short (3 or 4 rounds) and retried for free, so the cost is minutes, not hours.
- The real risk is the other direction. The exam may be too easy for a wizard who has leveled and geared up for an hour: the folio is fixed, but the wizard's own stats are not.
- That is acceptable for a gate on access. Revisit if exams never fail in playtests.

**Smaller risks:**
- **The exam's floor** is the practical's board and the ceremony hall set: the house of the sphere, intact. In canon the exam is in the Grand Hall, a different room, after the Sundering.
- **The page under the row is long.** The Chronomancer page runs 6 paragraphs in a 680 px card. It scrolls, but a narrative panel would read better. That needs a choice-aware narrative verb on both hosts.
- **The exam is a fight the chronicle counts.** I judged that right, since it is a real fight in the campaign. The Engineer's trial beats are the visible effect.

**Ruled 2026-10-26** ("E1, lets do free. E2 the teacher. E3 Grand hall set. E4, Scaled to the wizard. E5, Yes. E6, No."):

| # | Question | Default offered | Ruled |
|---|---|---|---|
| E1 | Retries: free and immediate, once per lunation, or for a price (gold or splinters)? | Free and immediate. | **Free and immediate** (as built). |
| E2 | Who gives the brief: the Register in the Examiner's voice (as built), or the teacher in their own? The second needs a line per school, and per teacher if the voice changes. | As built, until your text pass. | **The teacher.** Built. |
| E3 | The exam's floor: the practical's hall board (as built), or a Grand Hall set? | As built. A Grand Hall set is a later art pass, and each exam's `mapRecipe` can point at it. | **A Grand Hall set.** Built. |
| E4 | The exam's strength: as the prologue tuned it, or scaled to the wizard? | As tuned. | **Scaled to the wizard.** Built. |
| E5 | The first goal elsewhere: only the Disciplines line (as built), or also a quest log entry? | Only the Disciplines line. | **Yes, a quest log entry too.** Built. |
| E6 | Saves that passed a school's practical in the prologue before R7e: no credit, or count it as that school's exam? | No credit. Test saves only. | **No credit** (as built). |

The build is `docs/declaration_exams_e2_e5_v1.md`.

**Still open from before:**
- T1 to T4 in `docs/prologue_founding_and_checklist_v1.md`. T2, the Register explaining the mulligan and deployment after the prologue, defaults to yes and is unbuilt.
- H10, the Sundering's facing, at its default.
- H1, the Commencement copy naming the traitor twice.
- The copy pass for `docs/prologue_script_v1.md`, now also carrying R7e's three lines.
