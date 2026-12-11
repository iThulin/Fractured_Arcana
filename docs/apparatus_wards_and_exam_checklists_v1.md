# Apparatus wards and the school checklists (as built)

**Status, 2026-10-27:** written to the Mac (`/Users/ianthulin/Development/Fractured_Arcana`) on top of the trial-and-practical pass (`docs/trial_and_practical_lessons_v1.md`), all uncommitted on `ea27628`. Not yet built. No compiler is reachable from this workspace, so every check below is static.

**Amended later the same day** ("Your defaults are correct. the only thing i dont like is the hard 6 round limit. Should we make the fight last until the player is able to acheive the conditions, or die in the process?"): W1 to W3 and W5 to W7 are ruled at their defaults. W4 is replaced: the checklist fights have no round cap, and a yield ends them on the bell (section 12). So these no longer hold:
- section 3's "All seven now run 6 rounds"
- section 4's closing lines ("Six rounds" and its variants)
- D26
- section 7's test 6

**Rulings (Magos, 2026-10-27):**

> "L1, dodge. L2, Lets make a ward system that prevents damage until the ward has been removed. This way each goal unlocks more of the machine that can be damaged and it doenst read a s a bug. I would say to divide the healthbar in even secitons based on the number of tasked needed. L3, keep. L4, Keep. L5, Yes give them each a different checklist of goals to unlock the wards on the machine. L6, keep. L7, Default. L8, Keep it out."

| # | Ruling | Built |
|---|---|---|
| L1 | A Reflex teleport in her window dodges her spell | Already so. Nothing changed. |
| L2 | Wards instead of the hold, one even section of the health bar per step | Section 1 |
| L3 | The Caster Arm's tuning stands | Nothing changed. |
| L4 | Deployment and the opening hand stay in the common practical | Nothing changed. |
| L5 | A different checklist for each school's practical | Sections 2 and 3 |
| L6 | Riposte answers any hit, never a friendly blow | Nothing changed. |
| L7 | Counterspell in a window cancels the next action | Nothing changed. |
| L8 | Spell Drain stays out | Nothing changed. |

**The reading taken.** Nothing was asked back. Each choice is a ruling in section 11.
- **"Prevents damage until the ward has been removed":** the apparatus starts with every ward standing, so nothing harms its health until the first step is done (W7).
- **"Each goal unlocks more of the machine":** a finished step breaks the top ward still standing, whichever step it is. The bar opens from the right in the order the steps are done (W1).
- **"A different checklist of goals":** each school gets three or four of its own verbs, the ones its brief already teaches, so the exam asks for what the page describes.

## 1. The wards (L2)

**Which unit:** the pass unit of a fight with a checklist, when that unit's fall ends the fight (the router's `EndOnUnitFall`). That is all eight practicals. The trial has no pass unit, so its checklist still wins the fight.

**The rule** (`Unit.cs`, `CombatManager.Tutorial.cs`):
- The unit carries `WardSections`, one per step the engine counts, and `WardsStanding`, one per step not yet done. Both are 0 on every other unit.
- **`WardFloor`** is the top of the highest warded section: max health x standing / sections, rounded up. A blow cannot take health below it. Shield and armor still spend first, as on any hit.
- **The floor is read from live max health,** so an apparatus fitted to the wizard (E4) has its sections fitted with it.
- **The drag preview uses the same floor** (`Unit.MitigateCore`'s new `floor` argument), so a blow into a warded section predicts no loss.
- **The checklist sets both fields every frame** while steps remain, so a unit that stands late is warded the moment it stands.
- **Each break opens one section to harm.** Damage past the floor is stopped, not banked.
- **When the last step is done,** the last ward breaks, and breaking the unit is the pass (`NoteScriptedUnitFall`), as before.

**The sections, unfitted:**

| Practical | Apparatus | Health | Steps | The floor as the wards break |
|---|---|---|---|---|
| Common (Adept) | Caster Arm | 36 | 4 | 36, 27, 18, 9, then 0 |
| Elementalist | Frost Plate | 16 | 3 | 16, 11, 6, then 0 |
| Arcanist | Proving Coil | 24 | 3 | 24, 16, 8, then 0 |
| Chronomancer | Swing Arm | 32 | 3 | 32, 22, 11, then 0 |
| Enchanter | Walking Frame | 26 | 4 | 26, 20, 13, 7, then 0 |
| Necromancer | Dummy Rack | 20 | 3 | 20, 14, 7, then 0 |
| Druid | Tiller | 34 | 3 | 34, 23, 12, then 0 |
| Tinker | Target Frame | 36 | 4 | 36, 27, 18, 9, then 0 |

**What you see:**
- **The health bar** (`UnitNameplate`): even sections, a pale blue veil over the warded ones, and a bright line where the next blow stops. The section lines replace the 5 HP ticks. The colors are two new `UITheme` entries, `PlateWard` and `PlateWardLine`.
- **A WARD chip** with the count standing, "Warded 3". Its tooltip: "Wards standing: 3. Each keeps one section of its health bar from taking damage, and each step under the objective breaks one."
- **The health tooltip** adds "Warded: 3 of its 4 sections take no damage. Each step under the objective breaks one ward."
- **The action log:**
  - when the wards first stand: "── Caster Arm is warded 4 times. Each step breaks one ward. ──"
  - each step: "── Done: <label>. ──", then "── A ward on Caster Arm breaks: 3 left. ──"
  - the last step: "── Every step is done, and the last ward breaks. Break the Caster Arm. ──"
- **The output log,** for a blow the wards stopped: "Caster Arm's wards hold: 4 damage stopped (4 of 4 standing)."

**The Register** (each once; the trial minute in the prologue, the generic in the Grand Hall):

| Key | Line |
|---|---|
| `trial.practical.warded` (replaces `trial.practical.held`) | The Examiner: 'It is warded. Every answer you show me breaks one ward and opens a little more of it to harm.' |
| `practical.warded` (replaces `practical.held`) | The apparatus is warded. It may not be harmed past a ward until the step that breaks it is... minuted. |

- **The note on both:** "This apparatus is warded. Its health bar is split into one section per step under the objective, and a warded section takes no damage. Each step you finish breaks one ward and opens the next section. Break every ward, then break the apparatus."
- **`trial.practical.released`'s second line** is now "The Examiner: 'The last ward is down. Break it.'" Its first line and `practical.released` are unchanged.

**Gone:** the `held` status, its chip and its 1 HP floor.

## 2. Moments: how a step counts a school's verb

- **`CombatManager.NoteMoment(key)`** (static) advances any step whose id is the key.
- **`RegisterManager.Fire` calls it first, for every key.** The C4 pass already fires a key at each school's verb (a reaction formed, Charge banked, a Name written, a construct placed). So 16 of the 22 moments needed no new hook, and each counts whether or not the Register then speaks.
- **Six direct sites** raise the moments that have no bark:

| Moment | Site | When |
|---|---|---|
| `elementalist.brittle_hit` | `ElementReactions.ApplyBrittle` | A hit on an enemy standing on Brittle. |
| `chrono.lands` | `AlmanacEntry.Fire` (`Effect.cs`) | A scheduled spell lands on an enemy. The occupant is read before the spell resolves, since a lethal hit clears the tile. |
| `ench.glyph_sprung` | `GlyphManager.OnGlyphFired` | An enemy sets off one of your glyphs. |
| `necro.spirit_strikes` | `AdvanceAllSpiritsEffect` | One of your spirits strikes an enemy. |
| `druid.thorn_grown` | `ThornlashEffect` | A thornlash hit on an enemy with growth under it. |
| `tinker.construct_struck` | `ResolveStrike`'s hit branch | An enemy strike lands on one of your constructs. |

- **One listener at a time:** the fight that armed a checklist. The next fight to arm one, or this fight leaving the tree, clears it.
- **Never in a preview:** `NoteMoment` ignores every key while `CombatSim` runs.
- **The engine's list** (`TutorialStepIds`) is its own ids, then the 22 moment keys (`TutorialMomentKeys`). Assert Prologue fails any other step id.
- **A new native step, `turn_spells`:** the most spells cast in one of your turns, as its progress. It is counted in the cast tail (`NoteTutorialCast`), not read from `GameState.SpellsCastThisTurn`, which looks counted twice per cast (W6).

## 3. The seven checklists (L5)

Each is the practical's `script.steps` in `prologue_fights.json`. All seven now run 6 rounds (W4); they were 3 or 4.

**Elementalist: the Frost Plate.** 16 health. Its plate takes 3 off every blow, and it stands on frost.

| Step | Label | Counts when | Raised in |
|---|---|---|---|
| `reaction.brittle` | Put storm on the frost (Static Field) | Frost and storm meet on a tile, which makes Brittle. | `ElementReactions`, the reaction's key |
| `elementalist.brittle_hit` | Hit it while it is brittle | A hit on an enemy standing on Brittle. | `ApplyBrittle` (direct) |
| `elementalist.burst` | Charge one element to a burst | One element's charge reaches 4. | `ElementalAttunement` |

**Arcanist: the Proving Coil.** 24 health. It mends at the end of its turn unless it lost 20 or more that round.

| Step | Label | Counts when | Raised in |
|---|---|---|---|
| `arc.first_charge` | Bank Charge (Mana Conduit) | Charge is banked. Most of the folio banks it. | `ArcaneAttunement.Add` |
| `arc.next_spell` | Weave a spell (Spell Weave) | A next-spell modifier is queued: Spell Weave, Eldritch Catalyst or Arcane Echo. | the `QueueNextSpell` effect |
| `turn_spells`, count 4 | Cast four spells in one turn | Four casts in one of your turns. | the cast tail (native) |

**Chronomancer: the Swing Arm.** 32 health. It spends a round drawing back, then swings at the square it chose.

| Step | Label | Counts when | Raised in |
|---|---|---|---|
| `chrono.lands` | Land a scheduled spell (Slow Fuse) | A scheduled spell lands on an enemy. | `AlmanacEntry.Fire` (direct) |
| `chrono.lookahead` | Read its next move (Read Ahead) | An enemy's next intent is revealed: Read Ahead or Glimpse. | `RevealForEffect` |
| `chrono.defer` | Defer its blow (Hold That Thought) | An enemy's attack is deferred. Hold That Thought is Read Ahead's other half. | the defer in `CombatManager.IntentTime.cs` |

**Enchanter: the Walking Frame.** 26 health. It walks at whoever is nearest, two steps a round, and kicks.

| Step | Label | Counts when | Raised in |
|---|---|---|---|
| `ench.glyph_sprung` | Spring a glyph on it (Runic Trap) | An enemy sets off one of your glyphs. | `GlyphManager` (direct) |
| `ench.first_name` | Name it (Geas) | A Name is written. | `EnchanterEngine.Write` |
| `ench.name_broken` | Make it pay its Name | A Named unit pays. | `EnchanterEngine` |
| `ench.compel` | Walk it toward you (Compel) | A compelled walk: Compel or Charm Drift. | `EnchanterEngine` |

**Necromancer: the Dummy Rack.** 20 health. A dummy beside it takes the blow, and it puts out a fresh dummy every round.

| Step | Label | Counts when | Raised in |
|---|---|---|---|
| `necro.first_memorial` | Leave a memorial (break a dummy) | A memorial is made: a death, or The Price of Knowing. | `MemorialManager` |
| `necro.first_spirit` | Raise a spirit (Final Escort) | One of your spirits is summoned. | `NecromancerEffects` |
| `necro.spirit_strikes` | Send a spirit in (The Procession) | One of your spirits strikes an enemy. | `AdvanceAllSpiritsEffect` (direct) |

**Druid: the Tiller.** 34 health. It walks one furrow a round toward whoever is nearest, and kicks.

| Step | Label | Counts when | Raised in |
|---|---|---|---|
| `druid.first_root` | Root it on living ground (Mire) | A unit is rooted: Mire, Snare, Bramblewall or Bramble Guard. | `GrowthManager.ApplyRoot` |
| `druid.thorn_grown` | Thorn it on growth (Creeping Thorn) | A thornlash hit with growth under the enemy. | `ThornlashEffect` (direct) |
| `druid.first_wildlife` | Call a wolf (Wolves Come) | Wildlife is called: Wolves Come, Eyes in the Trees, or the growth itself. | `GrowthManager` |

**Tinker: the Target Frame.** 36 health. It shoots the nearest thing within 4.

| Step | Label | Counts when | Raised in |
|---|---|---|---|
| `tinker.first_construct` | Build a turret (Deploy Turret) | One of your constructs is placed. | `CombatManager.Constructs.cs` |
| `tinker.construct_fires` | Let a construct fire on its own | A construct attacks unbidden. | `CombatManager.Constructs.cs` |
| `tinker.construct_struck` | Let it shoot a construct, not you | An enemy strike lands on one of your constructs. | `ResolveStrike` (direct) |
| `tinker.first_link` | Link to a construct (Conduit Link) | A Conduit Link is made. | `ConduitLinkSystem` |

**The common practical** keeps its four answers (dodge, negate, riposte, mark). They now break four wards on the Caster Arm instead of lifting the hold.

**The expected runs** (moderate confidence: read from the folios and the code, not played; the wizard's 3 mana a round):

| School | Roughly |
|---|---|
| Elementalist | Round 1: Static Field over the plate, which makes Brittle, then a hit on it. The burst takes four casts of one element, so round 2 at the earliest. |
| Arcanist | All three can come in round 1: Mana Conduit (Charge and 2 mana), Spell Weave, Spell Weave, Arcane Missile. The coil still mends unless it loses 20 in a round, so once the wards are down the break is a one-turn job. |
| Chronomancer | Slow Fuse in round 1 lands at the start of round 2. Read Ahead whenever. The defer works only in a round the arm swings: every other round, from round 2. |
| Enchanter | Round 1: Geas, and a Runic Trap in its path. Its own walk springs the trap and pays the Name. Round 2: Compel. |
| Necromancer | Round 1: break a dummy, then Final Escort on its memorial. Round 2: The Procession. |
| Druid | Round 1: Mire under it, which seeds growth and roots it, then Creeping Thorn on the growth. Round 2: Wolves Come. |
| Tinker | Round 1: a turret nearer the frame than you. It fires at the end of your turn, and the frame shoots it. Then Conduit Link, in round 1 if the mana holds, else round 2. |

## 4. Copy

**The briefs.** Each school's brief, on the exam page (`Data/Story/declaration_exams.json`) and in the prologue's legacy practical (`prologue.json`), now ends with a wards paragraph that names its steps, then the rounds. The Elementalist's:

> 'It is warded three times over, and each ward keeps a part of it whole until the ward breaks. Put storm on the frost. Hit it while it is brittle. Charge one element until it bursts. Each of those breaks a ward. Then break the plate.'
>
> 'Six rounds.'

| School | The wards paragraph names | The closing line (was) |
|---|---|---|
| Elementalist | storm on the frost; a brittle hit; a burst | 'Six rounds.' ('Three rounds.') |
| Arcanist | Bank Charge; weave a spell; four spells in one turn; "Then break the coil, all in one turn if you can." | 'Six rounds. You will want only one of them.' (three) |
| Chronomancer | land a scheduled spell; read what it will do next; push its blow to the end of the round | 'Six rounds, and a spell set in the last of them lands after the bell.' (three) |
| Enchanter (four times over) | spring a glyph; Name it; make it pay the Name; Compel it toward you | 'Six rounds. Make the floor expensive.' (three) |
| Necromancer ("The rack is warded") | leave a memorial; raise a spirit on it; send a spirit to strike | 'Six rounds.' ('Four rounds.') |
| Druid | root it on living ground; thorn it on your growth; call a wolf | 'Six rounds.' ('Four rounds.') |
| Tinker (four times over) | build a turret; let a construct fire on its own; let the frame shoot a construct instead of you; link yourself to one | 'Six rounds.' ('Three rounds.') |

- **The Chronomancer's prologue brief** keeps the Examiner's "Yes, I told you not to read ahead. The board set the folio, not me." The wards paragraph follows it. The exam page still leaves that line out (E2).
- **The Adept brief's last paragraph** is now: "'It is warded four times over, and each ward keeps a part of it whole until the ward breaks. Each answer breaks one. When the last ward breaks, break it. Six rounds.'"

**The intel lines:**
- The seven school apparatus end with " In an examination it is warded: each step under the objective breaks one ward."
- The Caster Arm's "It will not break until the board has seen every answer." is now "It is warded: each answer you show breaks one ward."

## 5. Files

All edits to live files are exact-once replacements. The JSON is a round-trip-checked rewrite: each file reserializes byte for byte before the change.

| File | Change | Blob on the Mac |
|---|---|---|
| `Scripts/Systems/Combat/Core/CombatManager.Tutorial.cs` | Claude-authored, rewritten: the wards, the moments, `turn_spells`; the hold removed | `dda3d2e9c25def8652a1b23e74e2ce11e4115db4` |
| `Scripts/Systems/Combat/Core/Unit.cs` | `WardSections`, `WardsStanding`, `WardFloor`; `MitigateCore`'s floor; the wards' log line; the `held` floor removed | `b7dc755b9ec7c7af8e4b9892ba3ceeb399c78fab` |
| `Scripts/Systems/Combat/Core/CombatManager.cs` | The preview floors at the wards; `StopTutorialMoments` in `_ExitTree` | `99c94deed39827cb16b7489740be4910bc31dd48` |
| `Scripts/Systems/Combat/Core/CombatManager.EnemyIntents.cs` | `tinker.construct_struck` | `07bd2b97f823247dd7eb894a0096abe76f3e39af` |
| `Scripts/Systems/Combat/Core/ElementReactions.cs` | `elementalist.brittle_hit` | `0660f93490846fd78bba15dff89f113b49ffeedf` |
| `Scripts/Systems/Combat/Glyphs/GlyphManager.cs` | `ench.glyph_sprung` | `72c3bddceeb15b3f89aca8519f56b3df98b1cf09` |
| `Scripts/Cards/Effects/Effect.cs` | `chrono.lands` (`AlmanacEntry.LandingOccupant`) | `1bb6a7e977e40e23ebf74584a38cf079aab8dad6` |
| `Scripts/Cards/Effects/NecromancerEffects.cs` | `necro.spirit_strikes` | `ae2f2e997e642e089806973bd4ed9b49dbd9ad37` |
| `Scripts/Cards/Effects/DruidEffects.cs` | `druid.thorn_grown` | `52320f8d3a25b157425e3aba239569692e2c6886` |
| `Scripts/Systems/Register/RegisterManager.cs` | `Fire` raises every key as a moment first | `3216561b84a85a1038f989554aba4b750a6565a7` |
| `Scripts/UI/StatusCatalog.cs` | The WARD chip (`apparatus_ward`); `held` removed | `6e73ecdd721184a5318eb98a69be982d73216fed` |
| `Scripts/UI/UITheme.cs` | `PlateWard`, `PlateWardLine` | `2feacc461785e28e69b7c5cbb2f52013b64e497e` |
| `Scripts/UI/UnitNameplate.cs` | The sections, the veil, the line, the tooltip | `7b9575c7b70db49c4066c8b3b2a2631a21287788` |
| `Scripts/UI/HealthBarRoot.cs` | Passes the ward counts to the plate | `3c9c2ca7b801d18ade2e856cfdefbbb0c42cafa9` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | Three comments: a checklist wards its pass unit | `34511d9973b051b829289e1ebae286b407046681` |
| `Data/Encounters/prologue_fights.json` | Seven checklists; 6 rounds | `e602e72d92baf453af90ece25238616efcabd2b4` |
| `Data/Encounters/prologue.json` | The wards paragraph in the seven legacy school briefs and the Adept brief | `d8c9b6f5ac9bf6538fdb56c902cc8c0836796d45` |
| `Data/Story/declaration_exams.json` | The wards paragraph in the seven exam briefs; 6 rounds | `c269f7283c91c4e740c21b9f631fa4690e48c16b` |
| `Data/Register/barks.json` | `warded` replaces `held` (two barks); `released`'s second line | `3c3670ed244e7c8c6476616dec1990e3902515c2` |
| `Data/Units/korro_caster_arm.json` | Intel | `6b8ac618b4710218957eb4f737565317d7a88619` |
| `Data/Units/korro_frost_plate.json` | Intel | `1443229a0102cc3a632edf18d343a245acc30e39` |
| `Data/Units/korro_proving_coil.json` | Intel | `0b7d2716d3b70f974152e67fc9340f7b16981acc` |
| `Data/Units/korro_swing_arm.json` | Intel | `78cabc069c5e6d693ba95cc53bfb9bf44f1c2b85` |
| `Data/Units/korro_walking_frame.json` | Intel | `18d770ba3cc4d506630462773017c618b68dedbb` |
| `Data/Units/korro_dummy_rack.json` | Intel | `66e660b88a886974a3d73fdc856dd498fdb08412` |
| `Data/Units/korro_tiller.json` | Intel | `75b34ab94dfb91ec8a9636b16d5ae35aca644ac0` |
| `Data/Units/korro_target_frame.json` | Intel | `c6074ca5d1a9332adcd51623ecc7cb30fd74f166` |

**The write:**
- Before it, each of the 27 files on the Mac matched the version these edits started from, byte for byte: 11 from the last pass (its blobs in `docs/trial_and_practical_lessons_v1.md`, section 6), and 16 untouched since `ea27628`.
- Each write had a modification-time guard. Afterwards, all 27 matched by hash.
- Neither em dash grep finds anything on the Mac.
- No new files, so no new `.uid` files.

## 6. Checks (static)

- **The lexer:** all 15 changed C# files pass. The only declarations lost are the seven meant to go (`TutorialHoldStatus`, `TutorialHoldTurns`, `TutorialHolds`, `_tutorialHoldId`, `_tutorialHoldAnnounced`, `KeepTutorialHold`, `ReleaseTutorialHold`), and nothing references them or the `held` key.
- **Declarations:** every member the new code uses is declared in the repo with the access it needs.
- **The static order:** `TutorialMomentKeys` is declared above `TutorialStepIds` in the same file, so it is filled first.
- **JSON:**
  - All 12 data files parse, round-trip and are ASCII.
  - Bark keys are unique, and every trial minute shadows a generic.
  - Every step id is on the engine's list, and every moment key is raised somewhere in the code.
- **Every label names a real card:** Static Field, Mana Conduit, Spell Weave, Slow Fuse, Read Ahead and Hold That Thought, Runic Trap, Geas, Compel, Final Escort, The Procession, Mire, Creeping Thorn, Wolves Come, Deploy Turret, Conduit Link. Each is in that practical's folio.
- **Colors:** the nameplate's ward colors come from `UITheme`.
- **The em dash:** none, either grep, in the scratch tree and on the Mac.
- **Copy:** ASCII, American spelling, second person, none of the banned words.

**Not verified:** nothing has run in Godot. The expected runs rest on reading the code.

## 7. Test after `dotnet build`

1. **Assert Prologue** (campus debug panel): PASS, now with "9 checklist(s)".
2. **The common practical** (the prologue):
   - The Caster Arm's bar is veiled in four sections, with a WARD 4 chip.
   - The log reads "── Caster Arm is warded 4 times. Each step breaks one ward. ──", and the Examiner's "It is warded" note shows.
   - A hit on it takes no health. The output log reads "Caster Arm's wards hold: ...". The drag preview shows no loss.
   - Each answer logs "── Done: <label>. ──" and "── A ward on Caster Arm breaks: N left. ──", and the veil gives back a quarter of the bar.
   - After the fourth: "── Every step is done, and the last ward breaks. Break the Caster Arm. ──", then "The last ward is down. Break it."
   - Breaking it passes, as before.
3. **Each school exam** (Grand Hall, gate met): the turn panel lists its steps, the bar has one section per step, and each step ticks as section 3 lists. The Register's "The apparatus is warded" note shows once.
4. **A preview ticks nothing:** drag Static Field over the frost and cancel. No "Done" line.
5. **A fitted exam:** the sections follow the fitted health (the `[Exam] korro_<apparatus>: health A to B` line).
6. **Six rounds with a step undone:** the miss page, as before.

## 8. Known edges

- **Poison** (the Druid's Spores) drains max health. The floor shrinks with the max, and the drain's clamp on current health is a loss the wards do not stop. Spores lasts 2 turns, so a few points at most.
- **A kill that skips damage** (`KillFromEffect`) skips the wards. No practical folio does that to an enemy: Salvage scraps your own construct.
- **Most moments carry no team check** (a Name, a defer, a read, a root, a memorial, a reaction), so they count whoever caused them. In the practicals only you can cause them.
- **The Price of Knowing** makes a memorial too, so it also does the Necromancer's first step.
- **A ward breaks on the frame after its step.** A blow resolving in that same frame still meets the old floor.
- **A Chronomancer Defer on an unerring shot** lands on the tile the shot was planned at. Unreachable now: only the trial's Examiner is unerring, and the trial deals the Adept folio.

## 9. Delegated decisions

Numbered on from `docs/trial_and_practical_lessons_v1.md`'s D1 to D15.

| # | Decision | Why |
|---|---|---|
| D16 | The wards go on the pass unit that `EndOnUnitFall` names, the hold's own rule (D7), not a new flag. | "Break it" is still the practical's verb. One rule covers all eight practicals and leaves the trial alone. |
| D17 | One section per step the engine counts. A step with an unknown id neither wards nor blocks the finish. | A typo in the data should not lock the apparatus for good. Assert Prologue fails it anyway. |
| D18 | The wards start full: no health damage before the first step. | Your words, "prevents damage until the ward has been removed" (W7). |
| D19 | Completion order: any finished step breaks the top ward standing. | The checklist can be done in any order, and the bar shows progress, not which step was which (W1). |
| D20 | The floor rounds up. | No section rounds to zero, and the nameplate draws the same boundaries the rule uses. |
| D21 | Shield and armor still spend first on a warded unit; only health is floored. | The Frost Plate's plate and the preview's arithmetic stay as they were. |
| D22 | The wards are unit fields shown as a chip, not a status. | Nothing can strip them. The Enchanter's own folio holds Dispel Walk (removes a buff) and Sap (steals one). |
| D23 | Moments ride on the Register's fire sites, with six direct sites for the rest. | The C4 pass already marks each school's verb. One hook covers 16 of the 22. |
| D24 | Each school's steps are verbs its brief already teaches, and each label names the card that does it. A step counts the event, so another card that does the same thing counts too. | The page and the checklist say the same thing. Counting the event, not the card, keeps upgrades and other halves honest. |
| D25 | `turn_spells` counts in the cast tail, not from `SpellsCastThisTurn`. | That counter looks counted twice (W6). |
| D26 | All seven exams run 6 rounds. | The steps take one or two rounds, and the break needs at least one more. The Swing Arm's defer has a window only every other round. |
| D27 | The Tinker's "let it shoot a construct" counts any enemy strike that lands on one of your constructs. | The frame shoots the nearest thing. The lesson is putting a construct nearer than you. |
| D28 | The briefs keep their mechanics paragraphs and gain one wards paragraph, naming the steps in checklist order. | The teacher says what the banner lists. |
| D29 | The `held` status is removed, not left unused. | Nothing else applies it, and an unused chip is a trap for later. |
| D30 | The director's three comments that described the hold now describe the wards (comments only). | They were the only stale descriptions of it in the code. |

## 10. Found, not fixed

- **`queue_next_spell_modifier` ignores three of its fields** (high confidence; `CardScriptRegistry.Arcanist.cs`, around line 152): `cost_reduction`, the extra-target fields and the echo fields. So:
  - Spell Weave's "Your next spell this turn costs 1 less" never lowers a cost.
  - Eldritch Catalyst's extra target and Arcane Echo's echo never happen. Each just adds 3 damage, the default `bonus_damage`.
  - It sits in the Arcanist exam's path: four spells in one turn (W5).
- **`GameState.SpellsCastThisTurn` looks incremented twice per cast** (moderate confidence): once at the stack push (`RulesManager.cs`, around line 343) and once in the cast tail (`CombatManager.cs`, around line 7070). Surge Bolt ("3 damage per spell you have cast this turn") and Arcane Bolt read it (W6).

## 11. Rulings needed

**The strongest case against this pass** (moderate confidence): a step that waits on the apparatus can leave every ward standing until the cap.
- The Swing Arm's blow can be deferred only in a round it swings.
- The frame shoots a construct only if the construct stands nearer than you.
- A glyph springs only where the frame walks.
- Miss those windows and the fight runs to round 6 with damage locked out. That reads as "the game would not let me hit it", which is the bug-feel L2 set out to remove.
- **What stands against it:** the banner names each step, the briefs describe each one, the log announces each ward, and 6 rounds give each alternating window at least two chances. The alternative, a ward that also breaks on its own after a round or two, would let a player pass without the verbs, which was the original complaint.

| # | Question | Default if "go ahead" |
|---|---|---|
| W1 | Wards break in completion order (as built), or each section belongs to one named step? | Completion order. The banner already shows which steps are done. |
| W2 | The wards show on the nameplate, its chip and tooltip, and the log. Also on the enemy roster in the right column? | The nameplate only. |
| W3 | The seven checklists in section 3: keep, or change any step? | Keep, and tune from a playtest. The labels and ids are data in `prologue_fights.json`. |
| W4 | All seven exams at 6 rounds (were 3 or 4)? | Keep. **Ruled instead: no round cap** (section 12). |
| W5 | Fix `queue_next_spell_modifier` so Spell Weave, Eldritch Catalyst and Arcane Echo do what their cards say? | Yes, as its own small pass. It is a rules fix like Riposte's, and it touches every Arcanist fight, not only the exam. |
| W6 | Confirm and fix the double count in `SpellsCastThisTurn`? | Yes, with W5: confirm in a debug fight, then fix. |
| W7 | Fully warded at the start (N sections for N steps, as built), or one section open from the start (N + 1)? | Fully warded, as you described it. |

**Ruled later the same day:** W1 to W3 and W5 to W7 at their defaults; W4 replaced by no cap (section 12). W5 and W6 come next, as their own pass.

**Still open from before:**
- T3 and T4 (`docs/prologue_founding_and_checklist_v1.md`).
- H10 and H1.
- The copy pass for `docs/prologue_script_v1.md`. It now also carries the wards and the seven checklists.
- Slice 3 (C6), the Remembrancer's Hall anchoring, A1 and RevealPois.
- The `TerrainNoiseAmplitude` cleanup.

## 12. No round cap (W4 replaced, later the same day)

**Asked:** "Your defaults are correct. the only thing i dont like is the hard 6 round limit. Should we make the fight last until the player is able to acheive the conditions, or die in the process?"

**The strongest case against "until achieved or dead"** (high confidence, from the unit data), and what answers it:
- **Nothing in the practicals forces the "or die" half.**
  - The Frost Plate, the Proving Coil and the Dummy Rack deal no damage at all.
  - The Caster Arm and the Swing Arm hit only the square they marked. The Target Frame reaches 4, and the Tiller walks one square a round.
  - Only the Walking Frame keeps your pace (moderate confidence that it can be outwalked for good).
- **So a stuck candidate's only way out would be Esc, then Forfeit Combat.** Nothing pointed there, and in the prologue a forfeit played the floor verdict ("You are on the floor of the examination hall") at full health.
- **The cap also delivered the hint:** the bell verdict and the exam's miss page carry the practical's remark ("Frost first, then storm").
- **The answer:** an exit that reads right (a yield, which ends on the bell) and a note that names it.

**Built:**
- **No cap:** the trial and the eight practicals have `rounds: 0` in `prologue_fights.json`.
  - The director builds their objective itself, so the general loader's "survive needs rounds" rule does not apply.
  - The engine's round check needs `Rounds > 0`, so it never fires. The banner drops its "round N / 6".
- **How each fight ends now:**
  - **A practical:** its pass unit breaks (pass), the wizard falls (floor), or the candidate yields (the bell).
  - **The trial:** every step is done, or she falls (her verdicts as before); the wizard falls (floor); or a yield (her plain verdict).
- **The trial still ends on its own.** Her spell lands every turn and can only be blocked, or dodged with a Reflex, so a candidate who answers nothing falls in about seven rounds. Before, the cap handed that candidate her plain verdict at round 6.
- **The yield** (`PauseMenu`, `EncounterRouter.ScriptedFightYielded`, `PrologueDirector`, `DisciplineExam`):
  - In a checklist fight the pause menu's Forfeit Combat button reads "Yield". Every other fight is unchanged.
  - A yield sets the router's flag, then ends the fight as a forfeit does.
  - The director reads it as the bell: a practical's "time" verdict (the prologue's hand bell, or the exam's miss page with the teacher's remark), and the trial's plain verdict. Never the floor.
  - The flag is cleared at every scripted launch and with the scripted session.
- **The copy:**
  - The wards' note, in both barks, adds "There is no round limit. If you would rather stop, yield from the menu (Esc)." The Grand Hall's adds "and sit it again".
  - The briefs' closings, in `prologue.json` and `Data/Story/declaration_exams.json`:

| School | Was | Now |
|---|---|---|
| Elementalist, Necromancer, Druid, Tinker | 'Six rounds.' | 'Take as many rounds as you need.' |
| Arcanist | 'Six rounds. You will want only one of them.' | 'Take as many rounds as you need. You will want only one of them.' |
| Chronomancer | 'Six rounds, and a spell set in the last of them lands after the bell.' | 'Take as many rounds as you need, but a spell still set when the arm breaks lands after the bell.' |
| Enchanter | 'Six rounds. Make the floor expensive.' | 'Take as many rounds as you need. Make the floor expensive.' |
| Adept | "... When the last ward breaks, break it. Six rounds." | "... When the last ward breaks, break it. Take as many rounds as you need." |

  - **The exam's opening page:** "Break the apparatus within its rounds, and {faculty_name} finishes the line that stopped. If it is still standing at the end, you may sit the practical again." became "Break the apparatus, and {faculty_name} finishes the line that stopped. If you yield, or it puts you on the floor first, you may sit the practical again."
  - **The default exam brief:** "break the apparatus within its rounds, by your discipline's own means." became "break the apparatus by your discipline's own means, in as many rounds as you need."
  - **Seraphine Duskwell's terms:** "The apparatus gets its rounds." became "The apparatus gets its wards."
- **Assert Prologue** no longer fails a checklist fight for having no cap.

**Files:**

| File | Change | Blob on the Mac |
|---|---|---|
| `Scripts/UI/PauseMenu.cs` | "Yield" in a checklist fight; a yield sets the router's flag | `9fc48e53f2450930b27bd1eecb6f95980bbd8c0b` |
| `Scripts/Systems/Overworld/Expedition/EncounterRouter.cs` | `ScriptedFightYielded` | `2e02e423f951dd39f69b6fedde46a35e6ab76f23` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | A yield is the bell (the trial's plain verdict, a practical's time verdict); the flag cleared at launch and with the session; the assert's cap rule removed; comments | `a97216ce184b9ead876f6f59bf59a2dda7016b8b` |
| `Scripts/Systems/Campus/DisciplineExam.cs` | Passes the yield to `ExamOutcome` | `fdb52ea0be56bc6c5a391250935b88fc836284e6` |
| `Scripts/Systems/Combat/Core/CombatManager.Tutorial.cs` | Comments only | `f1400e7cee4154c63554cf31fbece75406741c06` |
| `Data/Encounters/prologue_fights.json` | `rounds: 0` on the nine checklist fights | `64d81cbfe930c539ffd63f3875d806b6a7b3d74c` |
| `Data/Encounters/prologue.json` | The eight briefs' closings | `acdeac239f00e7019abd9454a1373996b51c693d` |
| `Data/Story/declaration_exams.json` | The seven briefs' closings; the default brief; Seraphine's terms | `d17e2356278f2c4157228fecf3e2185839c07be0` |
| `Data/Encounters/declaration_exams.json` | The opening page's last paragraph | `33b294d3162cdc3e6aa913dcab72bc08bf43bddb` |
| `Data/Register/barks.json` | The wards' notes name the yield | `e2fb9dabe896e455c266c229d29e814aa412f986` |

**The write:**
- Before it, each of the 10 files on the Mac matched the version these edits started from, byte for byte: 6 from section 5, and 4 untouched since `ea27628` (`PauseMenu.cs`, `EncounterRouter.cs`, `DisciplineExam.cs` and `Data/Encounters/declaration_exams.json`).
- Each write had a modification-time guard. Afterwards, all 10 matched by hash.
- Neither em dash grep finds anything on the Mac.

**Checks** (static):
- the lexer on the five C# files
- declarations: `ScriptedFightYielded`, `InChecklistFight`, `StepsFor` (public), and the outcome methods' new optional `yielded`
- JSON round trips and ASCII
- a scan of every brief, page and teacher line for "rounds": none still promises a limit
- the em dash greps, and no banned word in the added lines

**Test after `dotnet build`:**
1. **Assert Prologue:** PASS.
2. **A practical:** the banner has no "/ 6", and the fight goes on past round 6.
3. **Esc in a practical:** the button reads "Yield". Yielding logs "[PauseMenu] The candidate yields the fight." and then "came back (won False, yielded)".
   - In the prologue the hand bell plays ("The Examiner rings a small hand bell."), with the practical's remark.
   - In an exam the miss page shows, with the teacher's remark.
4. **Esc in any other fight:** "Forfeit Combat", as before.
5. **The trial, answering nothing:** you fall in about round 7, and the floor verdict plays.

**Delegated decisions:**

| # | Decision | Why |
|---|---|---|
| D31 | The trial loses its cap too. | Her spell cannot be stepped off, so the trial still ends. The cap only handed a candidate who did nothing her plain verdict. |
| D32 | A yield is the bell: a practical's "time" verdict, the trial's plain one. | The bell's text ("The practical is over, and the apparatus is still standing") reads right for a yield, and the time verdict carries the hint. The floor's ("You are on the floor") does not. The meta flags keep their names, so saves are unaffected. |
| D33 | The yield is the pause menu's existing button, relabeled. | A new control in the turn panel, sized for its column, against a button that already exists. The wards' note names it. |
| D34 | `rounds: 0` rather than a new objective kind. | The director builds the objective, and the engine already skips the round check at 0. A new kind would touch the loader and the objective code for nothing. |
| D35 | No nudge after rounds without progress. | The banner lists what is left, and the note names the yield (C2). |
| D36 | Seraphine's terms become "The apparatus gets its wards." | Her line promised a limit. The wards are the apparatus's terms now. |

**Rulings needed:**

| # | Question | Default if "go ahead" |
|---|---|---|
| C1 | The trial without a cap too (as built)? | Yes. |
| C2 | A nudge after a few rounds with no step done, in which the Examiner or the Register names the next open step and the yield? | No. Revisit if a playtest shows candidates stuck. |
| C3 | The yield only in the pause menu (as built), or also a button in the turn panel? | The pause menu only. |
