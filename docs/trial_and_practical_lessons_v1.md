# The trial and the common practical: what each one teaches (as built)

**Status, 2026-10-27:** written to the Mac (`/Users/ianthulin/Development/Fractured_Arcana`) on top of `ea27628`. Uncommitted, and not yet built. No compiler is reachable from this workspace, so every check below is static.

**Amended later the same day by rulings L1 to L8** (section 10; as built in `docs/apparatus_wards_and_exam_checklists_v1.md`):
- **L2:** wards replace the hold. The Caster Arm's health bar is split into four even sections, warded until the answers break them, one each. So these no longer hold:
  - section 2's "The hold", the brief's last paragraph and the arm's intel
  - section 3's `practical.held` (now `practical.warded`)
  - the `held` entries in section 6, and section 8's HELD chip and "Not yet" note
- **L5:** each school's practical has its own checklist and a warded apparatus, and all seven run 6 rounds.
- **L1, L3, L4, L6, L7 and L8** keep what is built.
- **Later still the same day,** neither the trial nor the practical has a round cap, and a yield from the pause menu ends either on the bell (`docs/apparatus_wards_and_exam_checklists_v1.md`, section 12). So the "6 rounds" in sections 1 and 2 no longer hold.

**Asked:**

> "First the "step off her marked square" portion of the tutorial doesnt seem to work particularly well, and the ability to cast a reflex spell is limited because the proctor's spells dont hit every turn end. Instead of channeling can we make her attacks automatically hit at the end of her turn. Then for the adept tutorial the quest is to just break the arm, but there is nothign being learned about the class mechanics or the game flow."

**The reading taken.** Nothing was asked back. Each choice below can be undone with a line of data or one call site.
- **"Automatically hit":** her spell lands on you at the end of each of her turns, wherever you stand. A Reflex teleport cast in her window still dodges it (L1).
- **"Class mechanics":** the four answers the fundamentals give to a telegraphed spell. The practical's brief already named them; now each one is a step on its checklist.
- **"Game flow":** two parts.
  - The practical's rhythm: the arm marks your square at the end of its turn, and you answer in yours or in its window.
  - The two pre-fight choices the prologue switched off (your playtest note 5, 2026-10-26): deployment and the opening hand. The practical now teaches both, and the Register explains them after the prologue (T2).

## 1. The trial: her spell always lands

**Why the dodge step failed** (moderate-high confidence, read from code):
- Her cycle was a brace, a channel, then a release, so her first strike came in round 3.
- A release lands on the tile the channel locked *when it was planned*. If you stepped off before the channel started, the release's first look found nobody on the tile, so its whiff was never credited.
- She kites. A shot wasted out of range or behind cover never reached `ResolveStrike`, so it never counted either.
- Few strikes meant few Reflex windows: a window opens only when a strike enters the stack and you can pay for a Reflex.

**The new behavior tag, `unerring`** (`CombatManager.EnemyIntents.cs`, declared in `UnitRegistry`):
- **At planning** (`ApplyPlanTags`): a ranged shot is marked `EnemyIntent.Unerring` and its threat tiles are cleared. No square is painted, and the "Marked ground" explanation is not raised for it.
- **When it fires** (`ExecuteRangedIntent`): the shooter still kites. Then it re-aims at its mark's current tile, and range, sight and cover never refuse it. It aims once before the kite and again after, in case anything moved the mark.
- **It still enters the stack**, so a Reflex can answer it. A Reflex teleport in that window leaves it empty ground (L1).
- **A Chronomancer redirect clears the flag**, so a redirected shot lands where it was drawn.
- **The aim arc follows the mark** (`CombatManager.AimLines.cs`).
- **The debug intent marker** reads `SURE`.

**The Examiner** (`Data/Units/examiner_trial.json`):
- Her `intentCycle` is gone (it was brace, then channel), and she is tagged `unerring`.
- Her 40 HP, 1 armor, 3 damage and range 4 are unchanged, and she still kites.
- So her spell lands every turn from round 1, and you get a Reflex window every round you keep the mana.

**The checklist** (`prologue_trial.script.steps`):

| Id | Label | Count |
|---|---|---|
| `walk` | Walk to a new square | 1 |
| `damage` | Damage the Examiner | 10 |
| `block` (new, replaces `dodge`) | Block her spell (shield or armor) | 1 |
| `reflex` | Answer with a Reflex (keep 1 mana) | 1 |

- **`block` counts** an enemy strike that lands on a player unit whose shield or armor took some of it. It is measured around the blow in `ResolveStrike`.
- **Ward or Fortify cast in her window** ticks both `block` and `reflex`. That is intended: the Reflex answer and the shield are one lesson.

**Copy** (`Data/Encounters/prologue.json`, and the Examiner's intel line):
- **The rules speech:** "I will read one spell aloud before we are done. Do not be standing where I was looking when I began." became "At the end of each of my turns I will read a spell at you, and it will land wherever you stand. Catch it on a shield, or keep a little mana back and answer it as it comes."
- **The clean verdict:** "Her spell came down on an empty floor, and nothing of hers ever touched you." became "Nothing she read at you ever reached you." That is true whether you blocked or dodged.
- **The plain verdict:** "looks at the place where her spell came down, then at you" became "looks you over once, the way she checks a page for blots".
- **Her intel:** "She is not trying to win. At the end of each of her turns she reads a spell at you, and it lands wherever you stand. Catch it on a shield, or answer it as it comes."

**The expected run** (moderate confidence; not played):
1. **Round 1:**
   - Walk, then Magic Missile and Focused Strike: 10 damage, her armor included.
   - Keep 1 mana.
   - Her spell opens a window. Ward answers it, which ticks `block` and `reflex`.
2. **Round 2:** the trial is won at the start of your turn. It is clean if nothing got past your guard.

The cap stays at 6 rounds. Her 3 damage over 6 rounds is 18, under the wizard's 20, so ignoring her entirely does not floor you.

## 2. The common practical: four answers, then break it

**The arm** (`Data/Units/korro_caster_arm.json`):

| | Before | Now |
|---|---|---|
| Routine | `ranged_charge`: a channel, then a release, every other turn | `ranged_kite` with `immobile`: a marked shot every turn |
| Damage | 6, so a release did 9 | 4 |
| HP | 28 | 36 |
| Range | 8 | 12, which covers the 13-wide hall |

It still marks your square at the end of its turn, and the spell lands on that square on its next turn.

**The checklist** (`prologue_practical_adept.script.steps`, new):

| Id | Label | What counts |
|---|---|---|
| `dodge` | Step off its marked square | A shot locked onto your tile lands on it empty, or is wasted out of range or sight, after you left the tile. |
| `negate` | Cancel its spell (Counterspell) | An enemy's action is cancelled outright: the negate branch of `RunEnemyTurn`. |
| `riposte` | Make it pay (Riposte) | You strike back at an enemy that hit you: `ResolveRetaliation`. |
| `mark` | Mark it, then hit it (Chalk Mark) | An arcane mark on an enemy pays out: a new `GameState.MarksSpentOnEnemies`, counted at the one payoff in `DealDamageEffect`, never in a preview. |

**The hold** (`CombatManager.Tutorial.cs`):
- **A checklist in a fight whose pass unit ends it** (the router's `EndOnUnitFall`) does not win the fight. Instead it holds that unit at 1 HP until every step is done.
- **The hold is a new status, `held`.** It shows its own chip ("Held: It will not fall until every step under the objective is done. Damage that would break it leaves it at 1 HP.") and floors damage exactly as `immortal` does, in `Unit.ComputeMitigation` and in the drag preview.
- **It is applied every frame while steps remain,** so nothing can strip it.
- **The first time it saves the arm,** the log says "Caster Arm will not break until every step is done", and the Examiner adds a one-time note: "Not yet. It breaks when the board has seen every answer, and not before."
- **When the last step lands,** the hold lifts. The log reads "Every step is done. Break the Caster Arm.", and the Examiner says "That is every answer. Now break it."
- **Breaking it is the pass,** as before (`NoteScriptedUnitFall`).
- **The cap is 6 rounds** (was 3). Running out is the "time" verdict, unchanged.
- **The trial has no pass unit,** so its checklist still wins the fight.

**Game flow: deployment and the opening hand** (two new script flags, `playerDeploys` and `offerOpeningHand`, both set on this practical only):
- **You place the wizard,** with the Confirm Deployment button. The Examiner's note: "Stand where you like on your end of the floor. The apparatus is set down after you choose, as near to you as its end allows."
- **You are offered the opening-hand sculpt.** The Examiner's note: "Your opening hand. You may send up to two back and draw again. The board dealt this one with care, but the board is not sitting the practical."
- **Every other scripted fight is unchanged:** it confirms deployment itself and keeps its dealt hand.

**The brief** (`prologue_practical_brief_adept`), rewritten around the four answers:

> 'It is less certain than I am,' the Examiner says. 'At the end of its turn it reads a spell at your square, and on its next turn the spell lands on that square, whoever is standing there.'
>
> 'Show me four answers. Step off the square it has marked, and let its spell land on nobody. Counterspell takes its next action away, so the spell it marked never comes. Riposte makes whatever hits you pay for it, so cast it and let the arm hit you. Chalk Mark adds three to the next spell that lands on it, so mark it, then hit it. None of it is clever. All of it works.'
>
> 'It will not break until the board has seen all four. Then break it. Six rounds.'

- The opening paragraph, the pass, time and floor verdicts, and both remarks are unchanged.
- Spell Drain is no longer mentioned (L8).

**The arm's intel:** "A brass arm that reads a spell at your square at the end of its turn. On its next turn the spell lands on that square, whoever stands there. It will not break until the board has seen every answer."

**The expected run** (moderate confidence; not played). The folio and its opening hand are unchanged, and that hand holds Counterspell, Rote Glyph (Chalk Mark), Riposte and two spells.
1. **Deploy,** then keep the opening hand.
2. **Round 1:**
   - Step off the marked square.
   - Cast Chalk Mark, then Magic Missile: 7 damage, which ticks `mark`.
   - Its shot lands on empty ground, which ticks `dodge`.
3. **Round 2:** Counterspell the arm, so its next action is cancelled. That ticks `negate`.
4. **Round 3:**
   - Stay on the mark and keep 2 mana.
   - Cast Riposte in its window: 3 shield, and 4 back. That ticks `riposte`, and the hold lifts.
5. **Round 4:** break it, and the practical is passed.

That is 4 rounds against a cap of 6. Its damage, 4 a turn against 20 HP, floors you only if you answer almost nothing.

## 3. T2: the Register explains deployment and the opening hand

T2's default from `docs/prologue_founding_and_checklist_v1.md` was yes. This request asks for exactly this, so it is built.

**Two raise sites:**
- `StartDeploymentPhase`, whenever the player deploys. Auto-confirmed scripted fights stay silent.
- `OfferOpeningSculpt`.

**Four barks:**

| Key | Voice | Where it shows |
|---|---|---|
| `trial.combat.deployment` | The Examiner | The practical |
| `trial.combat.opening_hand` | The Examiner | The practical |
| `combat.deployment` | The Register | The first deployment after the prologue |
| `combat.opening_hand` | The Register | The first opening hand after the prologue |

- **Each has a plain rule note**, and all are once barks.
- **A trial minute marks its generic seen** (P-4). So a candidate who sat the practical is not taught twice, and one who skipped the prologue gets the Register's version.
- **The hold's barks have generics too,** in the Register's voice: `practical.held` and `practical.released`. The prologue's assert requires every trial minute to shadow one.

## 4. Riposte answers every hit (a rules fix)

**The bug** (high confidence):
- Riposte reads "Gain 3 shield. Until your next turn, any attacker that hits you takes 4 damage."
- Its retaliation hung off `Unit.OnStruck`, which fires only when health is lost.
- So a blow the shield or armor took whole never answered. Against the Examiner's 3 damage, Riposte's own 3 shield meant it never struck back at all.

**The fix:**
- `ResolveRetaliation` now runs from `HandleUnitAttacked` (`Unit.OnAttacked`), which every attributable hit raises before mitigation.
- It is still one call site, and the retaliation still deals sourceless damage, so it cannot answer itself.
- **One behavior change:** it no longer answers a friendly blow. `HandleUnitAttacked` skips same-team sources, and the old hook did not.

## 5. Also fixed

`UnitRegistry`'s known-tag list lacked `skirmisher` and `pinner`. Both are read by the planners, and 21 units carry one, so the campus "Assert Units" check reported each of those units as an unknown tag. Both are added, with `unerring`.

## 6. Files

All edits to live files are exact-once replacements. The JSON is a round-trip-checked rewrite: each file reserializes byte for byte before the change.

| File | Change | Blob on the Mac |
|---|---|---|
| `Scripts/Systems/Combat/Core/CombatManager.Tutorial.cs` | Claude-authored; rewritten. Eight step ids, the hold, the dodge carry, the notes | `3c25a4a612122ad4fe2e39a6659092417f84eb15` |
| `Scripts/Systems/Combat/Core/CombatManager.EnemyIntents.cs` | `unerring`; the negate, block and wasted-shot notes; the redirect clears `Unerring` | `9ffef15cfd7f8974ab775f619ff95e630dd036fd` |
| `Scripts/Systems/Combat/Core/CombatManager.cs` | Riposte on `HandleUnitAttacked`; deployment and the opening hand when the script asks; the T2 raises; the preview's floor | `427d4f6b163bbb079e357a6b2dad7d78ce8f13b5` |
| `Scripts/Systems/Combat/Core/CombatManager.Triggers.cs` | Riposte off `HandleUnitStruck` | `b3454f82331285e87ab3f2a0753421603c936b8a` |
| `Scripts/Systems/Combat/Core/CombatManager.Scripted.cs` | `ScriptedPlayerDeploys`, `ScriptedOffersOpeningHand` | `386c522d691f37d467f7f38d6d1d8378ffa0c323` |
| `Scripts/Systems/Combat/Core/CombatManager.AimLines.cs` | The arc follows an unerring shot's mark | `afb54ff1763ebfa430adc420bdec2a15cd9c2a50` |
| `Scripts/Systems/Combat/Core/Unit.cs` | `held` floors at 1 HP | `bc642a734d457b292fa0c9bcbae12e4ab6df74c3` |
| `Scripts/Systems/Combat/Encounters/UnitRegistry.cs` | Known tags: `skirmisher`, `pinner`, `unerring` | `3848005630d712a0cb661a4d6452b1f91610b97e` |
| `Scripts/Systems/GameStateManager.cs` | `MarksSpentOnEnemies` | `f1c9a98d506d3fba6f2fa7e241ad132f6017be8f` |
| `Scripts/Cards/Effects/Effect.cs` | Counts a mark's payoff on an enemy | `221592bd4eb60df699d819d24920d8d61dfe4472` |
| `Scripts/UI/StatusCatalog.cs` | The `held` chip | `58c058b575848fd54cfc1b4ac1de84e8460c88dd` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `PlayerDeploys`, `OfferOpeningHand`, `DeploysByHand`, `OffersOpeningHand`, doc comments | `b3fd4ff2bb8506f86558b1ee7cc2a89817e2bf1a` |
| `Data/Units/examiner_trial.json` | No cycle; `unerring`; intel | `13fa1f7eee3974aba0769ddb7950ea887fab140c` |
| `Data/Units/korro_caster_arm.json` | A shot every turn; 4 damage, 36 HP, range 12; intel | `793dca9cc84bb8172b860c7cbbe3dd99d060a28b` |
| `Data/Encounters/prologue_fights.json` | The trial's `block`; the practical's steps, flags and 6 rounds | `b4d4cbe695b06144fcf127681c30ef821e168246` |
| `Data/Encounters/prologue.json` | The rules speech, the two part-one verdicts, the Adept brief | `3293a550fa94d9a3c5f3d35074139406389ee88c` |
| `Data/Register/barks.json` | Eight barks: four trial minutes, four generics | `6e962fe8ef56d695c50afee10be1671487994548` |

**The write:**
- Before it, every file on the Mac matched `ea27628` byte for byte.
- Each write had a modification-time guard.
- Afterwards, all 17 matched by hash. Neither em dash grep finds anything on the Mac.
- No new files, so no new `.uid` files.

## 7. Checks (static)

- **The lexer:** all 12 changed C# files pass.
- **Declarations:** every member the new code uses is declared in the repo, or is .NET (`ConvertAll`).
- **No clashes:** the 19 new member names in `CombatManager`'s partials are each declared once. No new local shadows one in an enclosing scope.
- **JSON:**
  - All five files parse and are ASCII.
  - Bark keys are unique.
  - Every trial minute shadows a generic, and none trails off. This mirrors the prologue's assert.
- **The em dash:** none, either grep, in the scratch tree and on the Mac.
- **Copy:** ASCII, American spelling, second person. None of the banned words, and no discipline is "chosen". Uses of "choose" and "select" refer to tiles and units.

**Not verified:** nothing has run in Godot. The expected runs above rest on reading the code.

## 8. Test after `dotnet build`

1. **Assert Prologue** (campus debug panel): PASS, now with "2 checklist(s)" and 4 more trial minutes.
2. **Assert Units:** no "UNKNOWN BehaviorTag" lines.
3. **The trial:**
   - Her intent paints no square, and a dim arc runs from her to you and follows you.
   - Her spell lands every turn: "The Examiner shoots <you> for 3 damage."
   - A window opens whenever you hold a Reflex and its mana.
   - Ward in the window ticks both block and Reflex.
   - Blink in the window leaves her spell on empty ground.
   - It ends at the start of your turn after the last step, and is clean if you lost no health.
4. **Riposte against her:** "[Riposte] ... strikes back at The Examiner for 4!" appears, even when the shield took the whole hit.
5. **The practical:**
   - The deployment phase appears, with the Examiner's note.
   - Then the opening-hand dialog, with her note.
   - The arm's plate shows a HELD chip.
   - The "Marked ground" note appears.
   - Each step ticks.
   - At 1 HP the arm holds, with the "Not yet" note.
   - After the fourth step comes "Every step is done. Break the Caster Arm."
   - Breaking it shows the pass verdict with "Read, answer, strike."
6. **The practical, answering nothing:** time at round 6, or the floor.
7. **The first fight after the prologue,** on a save that skipped the prologue: the Register explains deployment, then the opening hand, once each.

## 9. Delegated decisions

| # | Decision | Why |
|---|---|---|
| D1 | `block` replaces `dodge` in the trial (not dropped, not "draw a card") | An auto-hit makes defense the natural lesson. It pairs with the Reflex step: Ward in her window teaches both at once. |
| D2 | A Reflex teleport in her window still dodges | It is a Reflex answer. A homing spell would make Blink and Fade dead cards in the first fight (L1). |
| D3 | `unerring` keeps the stack, the kite and redirects | The Reflex window is the point of the change. A redirect is a card the player paid for. |
| D4 | The arm fires every turn instead of channeling | One answer a round. The channel gave 3 strikes in 6 rounds with no slack, and a negated release only came back next round. |
| D5 | The arm: 4 damage, 36 HP, range 12, 6 rounds | The wizard has 20 HP, so three unanswered shots cost 12. 36 HP lasts about as long as the answers take, so the hold is a safety net more than the main event. Range 12 means stepping out of range is a dodge, not a place to hide. |
| D6 | A new `held` status, not `immortal` | Its own chip and tooltip say why the arm will not fall. `immortal`'s "IMM" chip would also have sat beside the debug marker "IMM" (immobile) on the same plate. |
| D7 | The hold is implied by the pass unit, not a new flag | "Break it" is the practical's verb. A checklist in a fight whose pass unit ends it opens the way to that pass. |
| D8 | Deployment and the opening hand are script flags on the practical only | The trial stays on the basics. Every other scripted fight is unchanged. |
| D9 | The trial minutes mark the generics seen (existing P-4) | A candidate is taught once. A skipped prologue still gets the Register's version. |
| D10 | Riposte moves to `OnAttacked` and stops answering friendly blows | The card's text. A thorn on your own ally's spell was never intended. |
| D11 | The dodge also counts a shot or release wasted after its mark left, and a release keeps the unit its channel first aimed at | Both were real dodges the old count missed: the cause of your report. |
| D12 | Marks are counted by a `GameState` counter at the one payoff site | It is exact, and previews are excluded. Watching statuses would confuse a mark that expired with one that paid out. |
| D13 | `skirmisher` and `pinner` are added to the known tags | They were false failures in Assert Units, found while adding `unerring`. |
| D14 | The brief contrasts her with the arm ("less certain than I am") and drops Spell Drain | It ties the two fights together, and keeps the brief to the four steps. |
| D15 | The clean verdict reads "Nothing she read at you ever reached you" | It is true whether you blocked or dodged. |

## 10. Rulings needed

**The strongest case against this pass** (moderate confidence): the practical's hold. A 1 HP arm that will not break can read as a bug, however clearly the chip, the note and the banner explain it. The alternative is no hold: then a player who races the arm passes without learning, which is the original complaint.

| # | Question | Default if "go ahead" |
|---|---|---|
| L1 | Her spell, against a Reflex teleport in her window: dodged (as built), or does it follow you? | Dodged. A Reflex answer should work. |
| L2 | The hold: keep it, or let the arm break early? | Keep. |
| L3 | The arm's tuning: 4 damage, 36 HP, a shot every turn, 6 rounds | Keep, and tune from a playtest. |
| L4 | Deployment and the opening hand: in the practical (as built), or move the opening hand to the trial, where the hand is random and the choice is real? | Keep in the practical. The trial stays on the basics. |
| L5 | T1 for the seven school exams: a checklist of each school's verbs? Needs new step ids, such as a reaction formed, a glyph sprung, a construct acting or a memorial spent. | Not yet; after the common practical plays well. |
| L6 | Riposte: confirm the rule (any hit, including one the guard took whole; never a friendly blow) | Keep. |
| L7 | Counterspell cast in a strike's window cancels the *next* action, not the strike already in flight (as the card reads). Should it cancel the strike? | No. Revisit if playtests show players expect it. |
| L8 | Spell Drain: left out of the brief and the steps | Keep out. |

**Ruled later the same day** ("L1, dodge. L2, Lets make a ward system that prevents damage until the ward has been removed. ... L3, keep. L4, Keep. L5, Yes give them each a different checklist of goals to unlock the wards on the machine. L6, keep. L7, Default. L8, Keep it out."):

| # | Ruled |
|---|---|
| L1 | **Dodged** (as built). |
| L2 | **Wards instead of the hold,** one even section of the health bar per step. Built: `docs/apparatus_wards_and_exam_checklists_v1.md`, section 1. |
| L3 | **Keep.** |
| L4 | **Keep.** |
| L5 | **Yes, a different checklist for each school.** Built: `docs/apparatus_wards_and_exam_checklists_v1.md`, sections 2 and 3. |
| L6 | **Keep.** |
| L7 | **Default:** the next action. |
| L8 | **Keep out.** |

**Still open from before:**
- T3 and T4 (`docs/prologue_founding_and_checklist_v1.md`).
- H10 and H1.
- The copy pass for `docs/prologue_script_v1.md`. It now also carries the practical's new shape, and the trial's rules line.
- Slice 3 (C6), the Remembrancer's Hall anchoring, A1 and RevealPois.
- The `TerrainNoiseAmplitude` cleanup.
