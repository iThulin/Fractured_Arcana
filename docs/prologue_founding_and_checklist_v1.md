# Prologue: the founding intention and the trial checklist (as built)

**Status, 2026-10-26:** written to the PC (`D:\Development\Fractured Arcana`) on top of pass 4 of the hall, all uncommitted on `f3788cf`. Build: pending. No compiler is reachable from this workspace, so every check below is static.

**Amended later the same day by R7e** (`docs/narrative_frame_addendum_r7e_intention_first_goal.md`; as built in `docs/declaration_exams_v1.md`):
- The intention no longer sets the practical. Every candidate sits the common one, and the Sundering deals its folio.
- The founding screen shows the seven schools locked again. The one marked is the first goal.
- Each school's practical is now the Grand Hall exam that declares it.
- So section 1's lines "You will sit its practical", the founding header quoted there, and the read-back's "The board sets your practical by it" no longer hold.
- The checklist (section 2) is unchanged.

**Amended 2026-10-27** (`docs/trial_and_practical_lessons_v1.md`):
- **The Examiner no longer channels.** Her spell lands on you at the end of each of her turns, wherever you stand (the new `unerring` tag). So:
  - the trial's `dodge` step is now `block` ("Block her spell (shield or armor)")
  - section 2's expected run no longer holds
  - the rules line quoted in section 2 was reworded again
- **T1 is done for every practical** (later the same day, `docs/apparatus_wards_and_exam_checklists_v1.md`): four answers in the common practical, and a checklist of its own verbs in each school's. The apparatus is warded, a ward per step, rather than held at 1 HP.
- **T2 is built.**
- **No round cap** (later the same day, `docs/apparatus_wards_and_exam_checklists_v1.md`, section 12): the trial runs until its steps are done, she falls, or you do, and a yield from the pause menu ends it on her plain verdict. So section 2's "The cap", Q2's "with a round cap so the fight cannot stall" and the assert "a fight with a checklist has a round cap" no longer hold.

**Rulings (Magos, 2026-10-26)**, after the playtest note "The choice of a school after you already have selected your school in the first screen feels weird":

| # | Question | Ruling |
|---|---|---|
| Q1 | How should the founding list and the Examiner's question fit? | **The founding pick is the intention.** All eight schools unlock at founding as your stated intention, and the Examiner reads it back instead of asking. This changes canon: R7b is amended by `docs/narrative_frame_addendum_r7d_founding_intention.md`. |
| Q2 | How should the Examiner fight show its goal? | **A checklist that ends the trial.** Counters in the objective banner tick as you do each step. The bell stills when all are done, with a round cap so the fight cannot stall. |
| Q3 | Which steps go on the checklist? | **All four:** walk to a new square, damage the Examiner, step off her marked square, answer with a Reflex. |

## 1. The founding intention

**The founding screen** (`NewGameScreen`):
- The eight-school browser now marks your stated intention. Seven of the schools were locked; now none are. The default mark is Adept.
- A **"Leave my intention unstated"** box sits under the list. It is canon's "declines to say" (R7b), and it sits the common practical.
- **"Found the Guild"** is always enabled. Its tooltip says what the mark does.
- The detail panel reads "YOUR STATED INTENTION. You will sit its practical." or "INTENTION UNSTATED. You will sit the common practical."
- **The guild still founds as an Adept** (A1). The mark is never the guild's school.
- The header text no longer says "You sat the examination" (the examination comes after founding) or "The other seven are locked." It now reads: *Every candidate sits the final examination as an Adept: the fundamentals and no discipline. Before it, you state the discipline you intend to be named into, and you sit your practical in it. The intention binds nothing. Disciplines are declared later, in the Grand Hall, once someone is left who can teach them.*
- Vocabulary follows R7b: "state" and "intend", never "choose", "pick" or "select".

**Storage.** On confirm, `PrologueDirector.RecordFoundingIntention` writes the same meta flags the Examiner's question writes:
- `stated_intention_set`
- `stated_intention_<school>` or `stated_intention_unstated`
- plus a new marker, `stated_intention_founding`

Everything downstream reads those flags as before: the practical, the Margin's "Stated intention: X.", the chronicle and the R7b callbacks.

**The read-back** (new panel `prologue_trial_intention_read`). It opens with the same hall paragraph as the question. Then:

> The Examiner meets you on the floor. She has a voice built for long halls and has never once needed to raise it. She reads from her copy of the schedule.
>
> 'Before the board sits, a formality they will ignore,' she says. 'The discipline you intend to be named, as you filed it: {intention_on_file}. The board sets your practical by it, so it has something to argue about.'

- **The choice is "As filed."** Her answer is `{intention_remark}`, the asking panel's own reply for that school, so all nine replies are reused unchanged.
- **`{intention_on_file}`** is the school's name, or "left blank".
- **The panel marks itself read** (`prologue_intention_read`), so a save closed on it resumes there.
- **The skip offers** follow it, exactly as they followed the question.

**Fallback.** A save with no founding marker is still asked: an older save mid-prologue, a debug save, or a host on `NewGameScreen.OnComplete`, which records no intention. No save gets stuck without an intention.

## 2. The trial checklist

**The data** (`prologue_fights.json`, `prologue_trial.script.steps`):

| Id | Label | Count | What counts (`CombatManager.Tutorial.cs`) |
|---|---|---|---|
| `walk` | Walk to a new square | 1 | A successful move of a player unit (`TryMoveSelectedUnit`). Card movement such as Blink does not count. |
| `damage` | Damage the Examiner | 10 | Damage that lands on enemies: shield, armor and health. The counter is a new `Unit.DamageLandedThisCombat`, so a blow her armor eats still marks up. |
| `dodge` | Step off her marked square | 1 | An enemy strike lands on the tile it locked onto a player unit, after that unit has left it. This covers her charged spell and every later shot. |
| `reflex` | Answer with a Reflex (keep 1 mana) | 1 | A Reflex half cast in a priority window during the enemy turn. |

**The ending:**
- **All four done:** the trial is won at the first settled moment of your turn (no window open, nothing on the stack). The log reads "── Every step is done. The bell stills. ──".
- **A step finished in her turn** wins at the start of your next turn.
- **The cap:** the survive objective now runs 6 rounds (was 3), so an unfinished checklist still ends at round 6.
- **The verdicts are unchanged.** A clean win is still "the wizard ends the fight at full health".

**The banner** replaces the objective line while the checklist is armed. This is its format since the turn panel moved to the right column (later the same day, `docs/declaration_exams_v1.md`, section 1; `CombatManager.Tutorial.cs` is now blob `eb699291bc69568fc2edf84fbcac0cba7f81d2cf`):

```
Stand against the Examiner: round 2 / 6
  Walk to a new square   done
  Damage the Examiner   4 / 10
  Step off her marked square   0 / 1
  Answer with a Reflex (keep 1 mana)   0 / 1
```

Each finished step also logs "── Done: <label>. ──".

**The expected run** (moderate confidence: read from code, not played):
1. Round 1: she braces, and you walk and land damage.
2. Round 2: she starts reading her spell onto your square.
3. Round 3: you step off it. If you kept 1 mana, a Reflex can answer the spell as it lands, because a window opens whenever you hold a castable Reflex.
4. Round 4: you have won at the start of your turn.

So the trial runs about 3 to 4 rounds, close to the old 3.

**Why "(keep 1 mana)":** the Adept starter has a Reflex half on 7 of its 10 cards, so every five-card hand holds one. What gates the step is mana: a window opens only when you can pay, usually 1. The trial minute "spend them" pushes the other way, so the label carries the hint.

**One copy line changed.** In the rules panel, "you and me, three rounds, with the Academy's own cards" became "you and me, with the Academy's own cards, until the board has seen enough". This echoes her existing victory minute.

**Asserts** (`PrologueDirector.AssertRoundTrip`) now check:
- the read-back panel exists
- the read-back has a reply for all nine intentions
- every step id is one the engine counts
- a fight with a checklist has a round cap

## 3. Files

| File | Change | Blob on the PC |
|---|---|---|
| `Scripts/Systems/Combat/Core/CombatManager.Tutorial.cs` | new (Claude-authored) | `2b6d58156fbf14ed66df0dd84676c6ab958309bd` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `PrologueStep`, `Steps`, `StepsFor`, `RecordFoundingIntention`, the read-back step and tokens, asserts | `7a3b551dd5165151b11c0bc0e63c2d2c98ef7c91` |
| `Scripts/UI/NewGameScreen.cs` | the intention browser | `f24e6d15c72ff607589e0e3523b7fc777b12b6bc` |
| `Scripts/Systems/Combat/Core/CombatManager.cs` | 3 one-line hooks: `_Process`, the move, the cast tail | `3b77789ebf1dcb5faccd39aa7504f08b829df952` |
| `Scripts/Systems/Combat/Core/CombatManager.EnemyIntents.cs` | 1 hook in `ResolveStrike`'s whiff branch | `03faf0dbcb95872516e90022809031099f0b835b` |
| `Scripts/Systems/Combat/Core/CombatManager.Objectives.cs` | arm in `InitObjectiveState`; the banner | `5d87dddd3e1d4ac37d2b4e612b34d66c99940d1f` |
| `Scripts/Systems/Combat/Core/Unit.cs` | `DamageLandedThisCombat` | `702b1deda693b53d3c15734f3e5f71f41cb011e1` |
| `Data/Encounters/prologue.json` | the read-back panel; the rules line | `f090309090e12cfaf3edecf54ba77015291dc9ef` |
| `Data/Encounters/prologue_fights.json` | the trial's steps; rounds 6 | `0faf44a8560eeead496d29dc534b4b209c14fc37` |

- **Live files** were changed by exact-once edits.
- **The data** is a round-trip-checked JSON rewrite: both files reserialize byte for byte before the change.
- **Before the write,** every changed file on the PC matched the version this work started from (pass 4), byte for byte. Each write had a modification-time guard, and afterwards all nine matched by hash.
- **Godot will generate** `CombatManager.Tutorial.cs.uid` when the project opens. Commit it with the script.

## 4. Checks

- **Lexer:** all seven changed C# files pass.
- **Declarations:** every repo name the new code uses is declared where expected.
- **Scope:** no new local clashes with one in an enclosing scope.
- **Data:** both JSON files parse.
- **Em dash:** none in the repo, either grep.
- **Flow, by hand:** a new save with a founding intention goes question-free:
  1. the read-back, then the skips, then the rules, then the trial
  2. a save without one is asked as before
  3. resuming on the read-back shows it again
- **Not verified:** nothing has run in Godot. These rest on reading the code:
  - That a Release lands through `ResolveStrike` (it does, via `StrikeTile`).
  - That plans are locked before the player can move ("Lock next round's plans NOW so they're visible all player turn", end of `RunEnemyTurn`).

## 5. Test after `dotnet build`

1. **New game:** mark a school other than Adept and found. Then check:
   - The log shows `[Prologue] Stated intention at founding: <school>.`
   - The first panel is the read-back, not the question.
   - Her reply is the one the question had.
2. **New game, "Leave my intention unstated" ticked:** the read-back says "left blank", and the practical is the common one.
3. **The trial:**
   - The banner shows the four steps.
   - Each ticks, with a "Done" line in the log.
   - The fight ends at the start of your turn after the last one, with `[Tutorial] Every step is done. The fight is won.`
4. **The trial, doing nothing useful:** it still ends after round 6.
5. **The campus debug panel's Assert Prologue:** PASS, now listing "1 checklist(s)".

## 6. Risks and rulings needed

**The strongest case against the checklist** (moderate confidence): it is a tutorial grafted onto a fight whose enemy was tuned for "survive three rounds".
- The Examiner's 40 HP and her +2 armor from bracing were set so surviving was the real objective. Now nothing tells the player whether to finish her or follow the list, and a player who kills her ends the trial early without the dodge or the Reflex.
- That is acceptable for a tutorial, since the lessons repeat in the practical and the Sundering. If playtests show players racing her down, raise her HP or make her immune to dying in the trial (she yields at 1 HP).

| # | Question | Default if "go ahead" |
|---|---|---|
| T1 | Give the practicals checklists too (each school's verb as a step: "Put storm on the frost", "Hit the plate while it is brittle")? Each needs new step ids in the engine (a reaction on a tile, a status landed). | Not yet; after the trial plays well. |
| T2 | The mulligan and deployment are off in all ten prologue fights, and nothing teaches them afterwards. Add two one-time Register explanations for their first appearance after the prologue? | Yes. Small: two barks and two raise sites. |
| T3 | Step feedback is the banner counter and a log line. An Examiner line per finished step would give it a voice. | Leave for your text pass. The step labels are data in `prologue_fights.json`. |
| T4 | Should the Examiner yield at 1 HP in the trial, so the checklist, not her HP, ends it? | No, until a playtest shows players racing her. |

**T1 and T2, 2026-10-27** (`docs/trial_and_practical_lessons_v1.md`):
- **T1** is done for the common practical, and later the same day for the seven school exams too (L5 there; `docs/apparatus_wards_and_exam_checklists_v1.md`).
- **T2** is built: the practical teaches both choices, and the Register explains them once after the prologue.

**Docs that still carry the old wording** (for the copy pass):
- `docs/prologue_script_v1.md`:
  - section 1 step 1 ("The stated intention (9 choices)")
  - section 2, P1: the question and "Behind you"
  - section 3.1: 3 rounds
- `docs/progression_card_acquisition_v1_1.md` A8: the browser now hosts the intention, as A8 foresaw.
