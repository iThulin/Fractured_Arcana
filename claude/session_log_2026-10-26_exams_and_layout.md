# Session log, 2026-10-26: the combat layout, the common practical and the declaration exams

**Asked** (a playtest of the trial after R7d, with a screenshot):
- **The layout:** "The Round 1 box and all of its options are blocking a large amount of the screen." Move it to the right, under the enemies, in a more traditional layout, with the player and enemy boxes at the top of the screen.
- **An initiative counter:** "I'm tempted to do an initiative type counter in the center for your selectable characters, but the combat does not follow a true initiative style so i'm not sure its needed."
- **The deck:** "in this trial i selected the elementalist as the intent but got the adept deck. Is that intended behavior, and if so what is the point of the intent system being allowed to select other classes."
- **Progression:** "under the current system there is nothing locking the classes that are not unlocked from being played. I want to have a sense of progression in the unlocking of content."

**Rulings** (the user's picks):
- **"Intention is the first goal (Recommended)":**
  - The prologue is all Adept.
  - The seven schools show locked at founding, but you still mark your intention, as your first goal.
  - Each school's practical becomes the Grand Hall exam that declares it.
  - Recorded as canon in `docs/narrative_frame_addendum_r7e_intention_first_goal.md`. R7d is amended to point at it.
- **"Build the party strip":** the party at the top center, with portraits, AP pips and click to select.
- **The turn panel:** moved as asked. It needed no ruling.

**Done:** the as-built record is `docs/declaration_exams_v1.md`.
- **The combat layout:**
  - The turn panel sits under the enemy roster, in a 300 px right column.
  - Both top panels sit flush at the top when the global bar is hidden.
  - The party strip is at the top center: portraits or school crests, names, AP pips, HP, and click to select.
- **The prologue is all Adept:**
  - Every candidate sits the common practical (the Caster Arm), and the Sundering deals its folio.
  - Three Examiner lines and one reply were changed so the copy no longer promises a practical in your school.
  - The skip offer no longer prints "the The Caster Arm prologue".
- **The founding screen:**
  - The seven schools read "🔒" again.
  - Any can be marked: the detail line names it as your first goal and says how it is declared.
- **The declaration exams:**
  - With a school's gate met, its Disciplines row offers "Sit the practical", which opens that school's prologue page under the row.
  - Begin sits the practical as the prologue dealt it.
  - A pass declares the school and shows the conferral. A miss shows the Examiner's note, and you may sit it again.
  - The Grand Hall also shows "Your first goal" until that school is declared.

**Written to the PC** (uncommitted, on top of the hall's pass 4 and the trial checklist):
- **New:** `Scripts/Systems/Campus/DisciplineExam.cs`, `Scripts/Systems/Strategic/StrategicView.Exam.cs`.
- **Changed:**
  - `CombatUI.cs`, the party strip (the right column and the top inset went in earlier this session, with `HudManager.cs` and `CombatManager.Tutorial.cs`)
  - `PrologueDirector.cs`, `PrologueScreen.cs`, `ChronicleScheduler.cs`
  - `CampusGuildPanel.cs`, `CampusScreen.cs`, `StrategicView.cs`
  - `NewGameScreen.cs`, `prologue.json`
- **Verification:**
  - Every changed file matched its last verified version on the PC, byte for byte, before the write.
  - Every write had a modification-time guard.
  - All 11 matched by hash afterwards.
  - No em dash on the PC, either grep.

**Checks:**
- **Static only.** The PC's Linux shell has no `dotnet`, and policy blocks the .NET download host here (not retried).
- The lexer passes on the 9 C# files of this pass.
- The declaration probe is clean.
- There are no local-name clashes.
- `prologue.json` round-trips, and all seven exam pages render with no literal tokens.

**Delegated decisions, with reasons:**
- **The exam's page opens inline under its row,** not in a narrative panel. Neither host's narrative verb reports which choice was taken. "Not yet" needs that, and so would a choice-aware verb, which means four more files across both hosts. The inline page is self-contained and works in the city's floated panel, the campus overlay and the standalone campus alike.
- **The exam returns to the scene it was sat from.** At the end of a reading, the standalone campus is where the next reading's school is set, from the declared ones. Sending the exam back to the hub there would drop you out of that ritual.
- **Each host consumes its own return.** The strategic hub does it in a new partial, before every other consumer, and shows the outcome at the first quiet moment. The campus does it at the top of its existing consumer.
- **The pending exam is static.** Both hubs clear the router's scripted fight id on the way in, before they consume returns.
- **The Register keeps its own voice in an exam.** The candidate has carried it since the Long Second, and its generic barks then explain the school's mechanics the first time. The trial minutes were the Examiner's words before the Sundering.
- **A pass is recorded** (`declaration_exam_passed_<school>`), so a pass whose declaration was refused never has to be sat again. The exam never sets `prologue_practical_<school>`, which the prologue's resume rule and the Engineer's `{practical_name}` read.
- **Saves that began a school's practical before R7e keep it,** so a test save mid-prologue resumes as it stood.
- **The first goal line sits under the tally,** not on the school's row, so the rows stay aligned.
- **The founding screen's colors now come from `UITheme`.** Two inline colors I added for R7d are gone.

**Open:**
- **`dotnet build` and play:** a fight (the layout), a new game with a locked intention, the prologue to the Sundering, and one exam. The steps are in the as-built doc, section 7.
- **Commit from the PC,** with the `.uid` files Godot generates for `DisciplineExam.cs`, `StrategicView.Exam.cs` and `CombatManager.Tutorial.cs`.
- **Rulings E1 to E6,** in the as-built doc, section 8:
  - retries
  - who gives the brief
  - the exam's floor
  - the exam's strength
  - the first goal in the quest log
  - credit for old saves
- **Carried over:**
  - T1 to T4 (T2 defaults to yes, unbuilt)
  - H10, H1
  - the copy pass for `docs/prologue_script_v1.md`
  - slice 3 (C6), the Remembrancer's Hall anchoring, A1, RevealPois
