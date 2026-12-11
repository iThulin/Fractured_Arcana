# Prologue Script v1.1: Commencement

**Status:** Ruled 2026-10-13 (Magos): every recommendation in §9. **v1.1 (the same day):** every candidate now sits a practical in the discipline they stated, against a purpose-built construct, after the opening duel; and the skip is per school (P-2 as ruled). Outline beats P1 to P6 (`docs/main_story_outline_v1.md` §3), written against `docs/canon_sheet_v1.md` v1.3.

**Package:** `prologue_data_v1_1_1.zip` replaces `prologue_data_v1_1.zip` and `prologue_data_v1.zip`. **v1.1.1 (2026-10-13):** three words in the panels made American ("gray", "colors", "apologized"); nothing else changed. It holds the engine JSON, two map recipes and two patches. This document and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/narrative_frame_intro_finale_v1.md` §3 (the beats this implements), `docs/narrative_frame_addendum_r7_register.md` (the stated intention), `docs/field_party_addendum_a1_wizard_leads.md` (you leave with the bastion), and the eight `docs/class_identity_*_v1.md` (what each practical teaches).

---

## What changed in v1.1

- **The Trial has two parts (R28).** Part one is the v1 duel with the Examiner, now ending in a short part-one verdict. Part two is new: a practical in the stated discipline (the common practical, which teaches the fundamentals, for Adept or unstated), on a fitting of Bram Korro's examination apparatus (R30).
- **Each practical is offensive and tailored.** The apparatus is built so that the school's own verb is what breaks it: brittle ground against a plated target, one cascading turn against a coil that mends, scheduled spells against a clock, and so on (§3.2). The Examiner explains the verb in the brief before the fight, and the Register minutes her explanations as each mechanic first fires (§4).
- **The folio (R29).** The practical is sat from a folio of that school's cards with a fixed opening hand. The candidate carries it to the dais, fights the Sundering with it, and leaves it frozen in the Long Second.
- **Skips (P-2 as ruled, P-3 new).** The full skip is offered only for a practical already completed on this computer, and still asks the stated intention first. Once any prologue is complete, part one can be waived.
- **R7b is amended for the prologue only:** the stated intention selects the practical. After the prologue it still gates, grants and costs nothing.
- **Defect fixed: map events.** v1 used `courtyard` (caltrops at round 1, a portcullis at round 3) and `amphitheater` (spike traps at round 1). Every prologue fight now uses a bespoke `ceremony_hall` recipe with no map events.
- **Defect fixed: the Register's voice.** v1 let the generic Register barks fire during the Trial, in the voice the Register only has after the Sundering. Before the Sundering the Register now writes complete sentences: the Examiner's words, in her hand (§4).
- **Defect found, not fixed in data: the ward role.** `provost_wenna` (v1) and the existing `anchor_moment` use role `ward`, which `UnitRegistry.AssertParityAndRoundTrip` rejects. The fix is one word in the registry (C4, §7).
- **Size:** 27 panels (was 13), 10 fights per package of which a save plays 3, 9 new units, 2 recipes, 16 new Register keys and 38 trial minutes. About 5,900 words of copy.

---

## 0. Summary

**The strongest case against this:** the hook is the Sundering, and v1.1 puts two tutorial fights in front of it instead of one. Worse, the practical teaches a school the player cannot use yet: after the prologue they are an Adept with the Academy deck until they declare (A3.1), so a player who just learned brittle ground may feel the game took it away. And it is eight tuning surfaces for content each player sees once per save.

**The answer:**
1. **The practical pays off in the same scene.** The Sundering is fought with the folio, so what the player just learned is used against Keepers ten minutes later, not saved for a later chapter. The practical is also short: one target and three or four rounds.
2. **The take-away is the story.** The folio is canon (R29): carried to the dais, then frozen at knee height in the Long Second. The undeclared state is the premise (the sentence that never finished), and the practical shows what the sentence would have said. The first declaration's R7b callback can name the folio (W3).
3. **Repeat players skip.** Part one is waived after the first prologue (P-3); the full skip opens per school (P-2).
4. **The engine work is small and reusable:** a target that never acts (`inert`), a fight that ends when one named unit falls, and a scripted deck route that generalizes the debug deck. Each serves later content (training grounds, escort and assassination objectives, Trials).

Confidence: high on the structure; moderate on the tuning (nothing has run in Godot); low to moderate on whether losing the folio after the prologue feels right, until a playtest.

- **What runs it:** narrative panels, combat round-trips through `EncounterRouter`, and the O-track's `survive` and `protect` objectives, which already exist. New pieces: nine apparatus units, two recipes, the intro director (C4) and seven small engine hooks (§7, C4.6).
- **What fires today:** nothing. Prologue files load only by id, the quest stays locked until `prologue_complete`, and the new barks have no raise sites. Dropping the package in changes nothing until C3 and C4 land. The one visible effect is the "undiscovered thread" line under Story in the quest log, as in v1.
- **Cost:** about 5,900 words across 27 panels, 8 practical briefs, 16 remarks and the Register's trial minutes.
- **Canon it changes:** §8. The new items are the two-part examination, the folio and Bram Korro's apparatus.

---

## 1. Flow

| Step | Id | Host | Shows | Sets | Next |
|---|---|---|---|---|---|
| 1 | `prologue_trial_intention` | intro scene | The stated intention (9 choices) | `stated_intention_set`, `stated_intention_<school>` or `_unstated` | 1a |
| 1a | (director) | dialog | Skip offers (§2, Skips) |  | S, 2w or 2 |
| 2 | `prologue_trial_rules` | intro scene | The two parts |  | fight `prologue_trial` |
| 2w | `prologue_trial_rules_waived` | intro scene | Part one waived (P-3) | `prologue_trial_part_one_waived` | 5 |
| 3 | fight `prologue_trial` | combat | Part one: survive 3 rounds against the Examiner |  | 4a, 4b or 4c |
| 4a | `prologue_trial_part_one_clean` | intro scene | Won, never hit | `prologue_trial_clean` | 5 |
| 4b | `prologue_trial_part_one` | intro scene | Won, hit |  | 5 |
| 4c | `prologue_trial_part_one_floor` | intro scene | Lost | `prologue_trial_floor` | 5 |
| 5 | `prologue_practical_apparatus` | intro scene | Korro's apparatus; the folio |  | 6 |
| 6 | `prologue_practical_brief_<school>` | intro scene | The fitting and the school's verb | `prologue_practical_<school>` | fight `prologue_practical_<school>` |
| 7 | fight `prologue_practical_<school>` | combat | Part two: break the apparatus in 3 or 4 rounds |  | 8a, 8b or 8c |
| 8a | `prologue_practical_after_pass` | intro scene | Broke it | `prologue_trial_done`, `prologue_practical_passed` | 9 |
| 8b | `prologue_practical_after_time` | intro scene | Time ran out | `prologue_trial_done` | 9 |
| 8c | `prologue_practical_after_floor` | intro scene | Lost | `prologue_trial_done`, `prologue_practical_floor` | 9 |
| 9 | `prologue_commencement` | intro scene | The dais, the formula | `prologue_commencement_done` | 10 |
| 10 | `prologue_sundering_open` | intro scene | The wards break; the traitor's line |  | fight `prologue_sundering` |
| 11 | fight `prologue_sundering` | combat | Protect the Provost for 3 rounds, with the folio |  | 12, whatever the outcome |
| 12 | `prologue_sundering_cast` | intro scene | The last clause; the cast | `prologue_sundering_done` | 13 |
| 13 | `prologue_long_second` | intro scene | The freeze; the Erratum | `prologue_long_second_seen` | 14 |
| 14 | `prologue_the_margin` | intro scene | The Register wakes | `prologue_register_taken` | 15 |
| 15 | `prologue_anchorhold` | city view, first arrival | The frozen campus |  | 16 |
| 16 | `prologue_the_door` | city view | The gate, the bastion, the door | `prologue_complete` | strategic map |
| 17 | `prologue_legible` | first sortie | Crossing the edge | `chronicle_first_sortie` | play; bark `strategic.first_sortie` |
| S | `prologue_skip_recap` | intro scene | The full skip (P-2) | every prologue flag, `prologue_skipped` | strategic map |

Every prologue flag is an Eternal meta flag: the prologue happens once per save. The practical is chosen from the stated intention: `stated_intention_<school>` sits that school's practical, and `unstated` sits the common practical (`adept`).

---

## 2. The script

### P1 · The Trial

#### The Final Examination (`prologue_trial_intention`)

> The ceremony hall is dressed for Commencement and empty of everyone who matters. Chairs stand in rows for the families. Up in the gallery the examining board is still finding its seats, arguing quietly about a footnote. On a lectern beside the dais, the Commencement Register lies open to a clean page, waiting for this afternoon's names.
>
> The Examiner meets you on the floor. She has a voice built for long halls and has never once needed to raise it.
>
> 'Before the board sits, a formality they will ignore,' she says. 'What do you intend to be named? You will sit your practical in it, so the board has something to argue about.'

| Choice | Result | Sets |
|---|---|---|
| Adept. | 'The school nobody stays in.' One eyebrow, briefly. 'Most candidates cannot leave it fast enough. You will sit the common practical, then, and mean it. Noted.' | `stated_intention_set`, `stated_intention_adept` |
| Elementalist. | 'Fire, frost, storm and stone, and you in the middle of their quarrel.' She nods. 'Loud work. Keep your own voice in it. Noted.' | `stated_intention_set`, `stated_intention_elementalist` |
| Arcanist. | 'You want to know how it works.' Not quite a smile. 'Everyone does. Arcanists are the ones who will not stop at the answer. Noted.' | `stated_intention_set`, `stated_intention_arcanist` |
| Chronomancer. | 'The readers.' She looks at you a moment longer than she needs to. 'Patient work, and lonely. Do not read ahead. The board likes to see the whole of your reasoning. Noted.' | `stated_intention_set`, `stated_intention_chronomancer` |
| Enchanter. | 'Seven layers, the Namer says. Four will carry you through an examination.' A glance at the gallery. 'Do not tell them I said so. Noted.' | `stated_intention_set`, `stated_intention_enchanter` |
| Druid. | 'The land does what it was going to do anyway, and the Druid asks it politely.' She considers your boots. 'You will need better ones. Noted.' | `stated_intention_set`, `stated_intention_druid` |
| Necromancer. | 'A serious school, whatever the jokes say. The dead are patient teachers and poor company for the impatient.' She nods. 'Keep a list. Noted.' | `stated_intention_set`, `stated_intention_necromancer` |
| Tinker. | 'Half of everything you build will not work.' She says it like a blessing. 'The other half is why you build it. Noted.' | `stated_intention_set`, `stated_intention_tinker` |
| I would rather not say. | 'Good.' She sounds as if she means it. 'Nobody should have to say it aloud before they have earned it. The board will decide, and argue, and decide again. You will sit the common practical, which is the hardest one to show off in. Noted all the same.' | `stated_intention_set`, `stated_intention_unstated` |

#### Begin When the Bell Stills (`prologue_trial_rules`)

> Behind you, the Register writes your answer in its margin, in your own handwriting, where the board keeps the things it means to ignore.
>
> The Examiner walks to the far end of the examination floor and turns to face you.
>
> 'Two parts. First the fundamentals: you and me, three rounds, with the Academy's own cards. The trial is not to defeat me. The trial is to show me you know why each card leaves your hand. I will read one spell aloud before we are done. Do not be standing where I was looking when I began.'
>
> 'Then your practical. Part one first.'
>
> Somewhere above you, the bell for Commencement is being tested, one stroke at a time.
>
> 'Begin when the bell stills.'

**Choice:** Take your place.

**Fight: `prologue_trial`** (part one). See §3.1.

#### Part One Waived (`prologue_trial_rules_waived`)

> Behind you, the Register writes your answer in its margin, in your own handwriting, where the board keeps the things it means to ignore.
>
> The Examiner reads a note pinned to her copy of the schedule, then turns it over in case there is more. There is not.
>
> 'The board has waived part one,' she says. 'It does that now and then, and never says why. Your practical, then.'

**Choice:** Very well. Sets `prologue_trial_part_one_waived`.

Shown instead of the rules when part one is waived (P-3). Leads straight to the apparatus.

#### Part One (`prologue_trial_part_one_clean`)

> The bell stills for good. Up in the gallery, someone has stopped arguing about the footnote.
>
> The Examiner lowers her hands. Her spell came down on an empty floor, and nothing of hers ever touched you. She looks as if that was the point.
>
> 'Part one, adequate,' she says. Then, after a moment: 'More than adequate. I will deny saying so.'

**Choice:** Part two. Sets `prologue_trial_clean`.

#### Part One (`prologue_trial_part_one`)

> The bell stills for good. Up in the gallery, someone has stopped arguing about the footnote.
>
> The Examiner lowers her hands and looks at the place where her spell came down, then at you.
>
> 'Part one, adequate,' she says. 'Part two is yours.'

**Choice:** Part two.

#### The Floor (`prologue_trial_part_one_floor`)

> You are on the floor of the examination hall, which is cold, and closer than you expected.
>
> The Examiner offers you a hand, and does not pull until you take it.
>
> 'Get up. The board does not grade the floor.' She brushes the dust off your sleeve with two fingers. 'You knew why each card left your hand. That was the examination. The rest was me. Part two does not care how part one went.'

**Choice:** Part two. Sets `prologue_trial_floor`.

#### The Apparatus (`prologue_practical_apparatus`)

> Two students roll a machine out from under a dust sheet: Master Korro's examination apparatus, the fourth model. The first three, he tells everyone, were research. Up in the gallery, Master Korro himself has stopped pretending to read his notebook.
>
> The Examiner hands you a folio: the cards the board sets for your practical, written out in a careful hand and already soft at the corners from the candidates before you.
>
> 'The apparatus has a fitting for every discipline,' she says. 'Yours is going on now.'

**Choice:** Watch them fit it.

#### The eight briefs (`prologue_practical_brief_<school>`)

One per practical, shown after the apparatus panel. Each is the portion that explains the class mechanic: the Examiner names the verb, the cards that carry it, and what the fitting does to punish everything else. Each ends with **Begin.**, which sets `prologue_practical_<school>` and starts that fight (§3.2).

##### Elementalist: The Frost Plate (`prologue_practical_brief_elementalist`)

> The students bolt a plate of gray iron to the apparatus and pour a bucket of water around its feet. Master Korro opens a valve. The water whitens and stays that way: frost, a pace wide, with the plate standing in the middle of it.
>
> 'It is plated,' the Examiner says. 'Every blow against it loses three. Chip at it and you will be here all afternoon.'
>
> 'An Elementalist does not hit harder. An Elementalist hits the floor first. Two elements on one square make something new. Frost and storm make brittle ground, and whatever stands on brittle ground takes three more from every blow, which is exactly what the plate takes away. Frost and fire make steam, which helps nobody today. Your folio has Static Field. Put storm on that frost, then hit it while it is brittle.'
>
> 'Three rounds.'

##### Arcanist: The Proving Coil (`prologue_practical_brief_arcanist`)

> The students fit a coil of copper wire to the apparatus, wound so tight it hums. Master Korro scratches it with a pencil, and the scratch closes while you watch.
>
> 'It mends,' the Examiner says. 'At the end of every round it closes every wound it took, unless it took twenty or more in that round. Spread your work across the afternoon and it will outlast you.'
>
> 'An Arcanist does not cast a spell. An Arcanist casts a turn. Spell Weave makes your next spell cheaper and stronger; weave into a second Weave and the gift carries on to the spell after. Mana Conduit pays for the extra. The order is the examination: conduit, weave, weave, then the bolt.'
>
> 'Three rounds. You will want only one of them.'

##### Chronomancer: The Swing Arm (`prologue_practical_brief_chronomancer`)

> The students fit a weighted arm to the apparatus, on a ratchet that clicks as they draw it back. Master Korro lets it go once, to show you. It takes a full round to draw back, and then it swings at the square it chose when it started.
>
> 'It aims at where you stand when it begins,' the Examiner says, 'not where you stand when it lands.'
>
> 'A Chronomancer moves things in time. Slow Fuse writes a spell onto a square now, and it lands at the start of your next turn on whatever stands there. The arm cannot step aside. Hold That Thought pushes its blow to the end of the round, which gives you time to be elsewhere. Foresight builds as you read and as you leave mana unspent; Paradox Bolt hits twice as hard with two of it.'
>
> 'Yes, I told you not to read ahead. The board set the folio, not me. Three rounds, and a spell set in the last of them lands after the bell.'

##### Enchanter: The Walking Frame (`prologue_practical_brief_enchanter`)

> The students fit four jointed legs to the apparatus and step well back. It gets up. It walks at whoever is nearest, two steps a round, and kicks whatever it reaches.
>
> 'Nothing in your folio hits very hard,' the Examiner says. 'That is the point of it.'
>
> 'An Enchanter decides what things cost. A glyph makes a square cost whatever steps onto it; Runic Trap writes one. A Name sets a price on what the frame does: Geas Names it, and any round it moves, it pays six. It will move. It cannot help itself. Compel walks it two steps toward you, over your glyphs, whether it likes it or not.'
>
> 'Three rounds. Make the floor expensive.'

##### Necromancer: The Dummy Rack (`prologue_practical_brief_necromancer`)

> The students hang a rack of practice dummies from the apparatus: straw and canvas on posts, two of them standing in front of it and more hanging behind. Master Korro tests the crank, and somewhere inside the rack the next dummy shuffles forward a place.
>
> 'The dummies stand in front of the rack,' the Examiner says. 'Strike the rack while one stands beside it, and the dummy takes the blow. It puts out a fresh one every round.'
>
> 'A Necromancer works with what is left. Anything that dies on this floor leaves a memorial where it fell, and memorials are your materials. Grief Strike hits harder at a target beside one. Final Escort spends one to raise a spirit, and The Procession sends your spirits forward to strike. The dummies will fall. Let them fall where you can use them.'
>
> 'Four rounds.'

##### Druid: The Tiller (`prologue_practical_brief_druid`)

> The students fit a ploughshare and a pair of iron feet to the apparatus. It turns toward you and starts walking, one furrow a round, scoring a line across the flagstones as it comes.
>
> 'Stone floor,' the Examiner says. 'The land will have to try harder. So will you.'
>
> 'A Druid plants first. First Green seeds young growth on a square and the ring around it. Living ground slows whatever walks through it, and it grows a stage at the end of every second enemy turn. Creeping Thorn hits harder for every stage of growth under its target. Mire roots whatever stands on living ground. Wolves Come calls a wolf up out of it. Plant under the Tiller, and keep it standing in your garden.'
>
> 'Four rounds.'

##### Tinker: The Target Frame (`prologue_practical_brief_tinker`)

> The students bolt a target frame to the apparatus: painted rings, a sighting slit, and a small crossbow where the bullseye should be. It swivels toward the nearest thing in the hall and puts a bolt into the far wall to show that it can.
>
> 'It shoots whatever stands nearest,' the Examiner says. 'Give it something nearer than you.'
>
> 'A Tinker builds the help. Deploy Turret sets down a turret that fires on its own at the end of your turn. Conduit Bolt hits harder while you have a construct standing. Conduit Link ties you to one and splits the hurt between you. The frame cannot tell a candidate from a turret. Use that.'
>
> 'Three rounds.'

##### Adept and unstated (the common practical): The Caster Arm (`prologue_practical_brief_adept`)

> The students fit a long brass arm to the apparatus, its hand cupped like a lecturer's. Master Korro reads it a line from his notebook, and it begins to read the line back at you, slowly.
>
> 'It reads a spell at your square, and the spell lands a round later,' the Examiner says. 'Stepping aside is one answer. The fundamentals have others.'
>
> 'Counterspell cancels the arm's next action outright. Cancel something, and Spell Drain on your second Counterspell pays you two mana back. Riposte makes whatever hits you pay for it. Chalk Mark adds three to the next spell that lands. None of it is clever. All of it works.'
>
> 'Three rounds.'

#### Adequate (`prologue_practical_after_pass`)

> The apparatus gives up with a noise Master Korro will be describing for weeks. Up in the gallery he is already writing it down.
>
> '{practical_remark}'
>
> The Examiner closes her copy of the folio. 'Adequate,' she says. Then, after a moment: 'More than adequate. The board will argue about you for an hour and then name you something.'
>
> A beat.
>
> 'I have my own opinion. I will keep it until they've had theirs.'
>
> She hands the folio back to you. 'Carry it to the dais this afternoon. Candidates carry the folio they sat. The board will ignore it, as is traditional.'

**Choice:** Bow to the board. Sets `prologue_trial_done`, `prologue_practical_passed`.

#### Adequate (`prologue_practical_after_time`)

> The Examiner rings a small hand bell. The practical is over, and the apparatus is still standing, which Master Korro will count as a success for the apparatus.
>
> '{practical_remark}'
>
> The Examiner closes her copy of the folio. 'Adequate,' she says. 'The board will argue about you for an hour and then name you something.'
>
> A beat.
>
> 'I have my own opinion. I will keep it until they've had theirs.'
>
> She hands the folio back to you. 'Carry it to the dais this afternoon. Candidates carry the folio they sat. The board will ignore it, as is traditional.'

**Choice:** Bow to the board. Sets `prologue_trial_done`.

#### The Floor (`prologue_practical_after_floor`)

> You are on the floor of the examination hall, and the apparatus has stopped, politely, a pace away.
>
> The Examiner offers you a hand, and does not pull until you take it.
>
> 'Get up. The board does not grade the floor.' She looks at the apparatus, then up at the gallery, where Master Korro is writing very fast. 'He will call that a result. I will call it a practical.'
>
> A beat.
>
> 'I have my own opinion. I will keep it until they've had theirs.'
>
> She hands the folio back to you. 'Carry it to the dais this afternoon. Candidates carry the folio they sat. The board will ignore it, as is traditional.'

**Choice:** Bow to the board. Sets `prologue_trial_done`, `prologue_practical_floor`.

**`{practical_remark}`** is the fight's `remarkPass` or `remarkTime` (in `prologue_fights.json`):

| Practical | Broke it | Time ran out |
|---|---|---|
| Elementalist | Storm through frost. The plate will need replacing. Master Korro will be thrilled. | The plate is still plated. Frost first, then storm. The floor does the work, if you let it. |
| Arcanist | Five spells in one breath, and in the right order. The coil had no time to mend. | It mended. It always will, for anyone who spreads the work out. One turn, all of it, in order. |
| Chronomancer | You set the spell before you needed it. That is the whole discipline, and most of them never learn it. | You cast everything when you saw it. A Chronomancer casts it before. |
| Enchanter | It walked into every price you set. They always do. | You hit it. An Enchanter makes it hit itself. Next time, make the floor expensive first. |
| Necromancer | You let them fall where you could use them. The dead are patient teachers. | You fought the rack. A Necromancer fights with what the rack leaves behind. |
| Druid | On a stone floor, too. The land tried harder because you asked it to. | You struck it where it stood. A Druid plants where it will stand. |
| Tinker | It shot your turrets and you let it. That is most of the Tinker's art, and Master Korro will want it in writing. | You stood in front of your own machines. Let them stand in front of you. |
| Adept | Read, answer, strike. None of it clever, and all of it adequate. | It read its spell, and you read yours. Next time, answer it first. |

The floor verdict has no remark. None of the eight apparatus can drop a 20 HP wizard in its rounds on its own, so it is a fallback for self-inflicted damage (The Price of Knowing, an Overdrawn bank).

### P2 · Commencement

#### Commencement (`prologue_commencement`)

> By afternoon the hall is full. Families crowd the rows. The graduating class stands along the wall in borrowed robes, twenty-six of them and you, each with the folio they sat under one arm.
>
> The archmagi sit on the dais in their order: the Reviser with a pen behind his ear, the Witness with a crow on her shoulder, the Vessel with the weather in his face, the Namer, the Conductor, and the Engineer, Master Korro, with his hands folded so they will stay still. {traitor_full} has the honored chair this year, nearest the sphere. One chair stands empty, the Astrologer's. Nobody looks at it.
>
> Behind them, in a cradle of old stone, the magisphere turns slowly: six lights in one glass, the Seal the whole world rests on, kept in this hall since before the Academy was an Academy.
>
> The Witness rises, nods to no one, and leaves by the side door. Nobody remarks on it. Hess comes and goes.
>
> The Provost, Wenna Aldric, opens the Register to its clean page and calls the first name of the afternoon. It is yours. She speaks the old formula. The Academy kept the words when it took this rite from the church, and struck out only the part about permission.
>
> 'By the Six Schools and the sphere that binds them, we confer upon you the name you have earned. Step forward and be written.'

**Choice:** Step forward. Sets `prologue_commencement_done`.

*v1.1 edits:* "each with the folio they sat under one arm"; the Engineer is named as Master Korro, so the player recognizes the man from the gallery.

### P3 · The Sundering

#### The Wards (`prologue_sundering_open`)

> You step forward. On the lectern the Register begins to write what the Provost speaks, in her careful hand, the way it has for every name.
>
> At the far end of the hall, the wards break.
>
> Not from outside. The sound comes from within the walls, a long crack like a river letting go of its ice, and the east doors open on figures in sealed-sky blue who do not run, because they have never needed to.
>
> On the dais, {traitor_full} stands. Every face in the hall turns toward them, and they look back at all of it, tired and certain.
>
> '{traitor_line}'
>
> The Provost does not stop speaking. She is three words into the next clause, and she will finish it, because she has never left a sentence unfinished in her life.

**Choice:** Put yourself between them and the Provost.

**Fight: `prologue_sundering`**, fought with the folio. See §3.5.

#### The Last Clause (`prologue_sundering_cast`)

> The Keepers keep coming, and the Provost keeps speaking.
>
> '...and by the hand of this Register, the Aldric Academy names {wizard_name} into the discipline of...'
>
> At the sphere, {traitor_short} has one hand flat on the glass, and the glass is breaking: six lights pulling away from one another inside it. Their other hand comes up toward the lectern, toward the voice that has not stopped. The spell is fast and ugly, and it is aimed at the Provost.
>
> You are standing in front of her.

**Choice:** There is no time to move. Sets `prologue_sundering_done`.

### P4 · The Long Second

#### The Long Second (`prologue_long_second`)

> It does not arrive.
>
> The dust in the window light stops falling. The bell above the hall holds a single note and does not let it go. The spell hangs an arm's length from your chest, a line of white fire that runs back to {traitor_short}'s hand and points, past you, at the lectern, where the Provost stands with her mouth open on the next word.
>
> Beyond it the sphere is caught in the act of breaking, six shards lifted a finger's width apart. {traitor_short} is frozen mid-stride with one palm on the glass. At the foot of the dais the Examiner is caught in the middle of a nod, and the nod is for you. The Keepers have stopped mid-step, every one of them. The folio you carried to the dais has slipped from under your arm and hangs at knee height, pages fanned, going nowhere.
>
> You can move. Nothing else in the hall can.
>
> A voice speaks from nowhere in particular, as if someone left it here for whoever would be standing where you are.
>
> 'He read the sky and chose this. I read the same passage and could not. So I spent the one second I owned. I stretched it wide enough to live in, and I hid it where he cannot read: inside a choice he never made. You were being named when it closed. The writing never finished. You are the only sentence in his script that does not end. I am sorry. That is the whole of your armor, and it will have to be enough.'

| Choice | Result | Sets |
|---|---|---|
| Who are you? | Nothing answers. Whoever he was, he is not here. He left his voice where he knew someone would be standing, and the someone was you. | `prologue_long_second_seen` |
| Say nothing. | The voice does not speak again. The bell holds its note. | `prologue_long_second_seen` |

*v1.1 edit:* the folio hangs at knee height.

#### The Margin (`prologue_the_margin`)

> Only one other thing in the hall is moving.
>
> On the lectern, the Register lies open under the Provost's hand. The line reads, in her careful script: "Be it recorded that the Aldric Academy names {wizard_name} into the discipline of", and then nothing. The ink of the next letter stands in the air above the page, unfinished.
>
> In the margin, smaller, in your own handwriting from this morning: "{stated_intention_phrase}"
>
> The Register's pages stir. It tries to finish the line and cannot. It begins another.
>
> 'Be it recorded that the candidate... that the candidate...'
>
> It stops. It begins again.

| Choice | Result | Sets |
|---|---|---|
| Take the Register. | It is lighter than it looks, and it will not stop talking. 'Be it recorded that the candidate has... has taken up the minutes. Irregular. Noted.' | `prologue_register_taken` |

### P5 · The Anchorhold

#### The Anchorhold (`prologue_anchorhold`)

> Outside, the Academy has stopped in the middle of its afternoon.
>
> Steam stands over the refectory windows, where twenty-seven places are laid for a feast that is still warm. The bell's note hangs over everything, more felt than heard. In the infirmary a healer bends over a student with a mending spell half woven between her hands, and the spell is still working, the only magic here that did not stop. The observatory dome is shut. In the library wing, ten thousand books hang in the air between hands and shelves. Where the assault reached, the stone is broken. Where it had not reached yet, nothing has happened at all.
>
> The Register clears its throat, if a book can.
>
> 'The Commencement Register of the Aldric Academy. Minutes, names, conferrals and... interruptions. This is one. The Register has never kept minutes for an interruption before. It intends to be thorough.'

**Choice:** Walk to the gate.

#### The Door (`prologue_the_door`)

> At the gatehouse the broken wards are still breaking: the same half-second of shattering, over and over, a wound that cannot finish opening.
>
> Beyond the arch the world is moving. Wind. Weather. The trees along the far road have turned since this morning, which is not possible, and is true. Out there it is weeks after Commencement already, and the weeks are still passing.
>
> Something waits where the road begins: the Academy's walking hall, the house that took students out on field study every summer. The students called it the Bastion Errant. Its hearth has gone strange and still. A splinter of this second has lodged in it like a seed.
>
> 'Be it recorded,' says the Register, 'that the intruders wore the colors of the Astrologer's Keepers. That the Astrologer's chair was empty. That the sphere broke, and its pieces went out there.' A pause. 'Nothing out there can find this place. Nothing comes in unless the candidate brings it. The candidate is, procedurally, the door.'

**Choice:** Go out. Sets `prologue_complete`.

### P6 · Legible

#### Legible (`prologue_legible`)

> The edge passes over you like a held breath let go.
>
> Sound comes back first: wind in the grass, a dog somewhere, the bastion's timbers settling as it walks. Then weight. Then a feeling, faint and unmistakable, of standing in a world that can touch you.
>
> 'Be it recorded,' the Register says, very quietly, 'that the candidate has left the margin.'

**Choice:** Onward. Sets `chronicle_first_sortie`.

### Skips

Offered by the director right after the stated intention, which is always asked (R7b). The dialogs are system UI, outside the fiction.

| Offer | When | Title | Body | Buttons |
|---|---|---|---|---|
| Full skip (P-2) | This practical is listed in `user://prologue_completed.txt` | Skip Commencement? | You have played the {practical_name} prologue before on this computer. Skip to the gate? You will read one page that names who betrayed the hall in this save. | Skip to the gate / Play the prologue |
| Part one (P-3) | Any practical is listed, but not this one | Skip part one? | You have played the opening duel before on this computer. Go straight to your practical? | Skip the duel / Play it |

`{practical_name}` is the apparatus name ("The Frost Plate"). On the full skip the player reads one page, then goes to the strategic map. P6 still plays on the first sortie.

#### Commencement (`prologue_skip_recap`)

> You sat the Final Examination and were found adequate. The Examiner kept her opinion. That afternoon you stood along the wall with twenty-six others and the folio you sat, and the Provost, Wenna Aldric, called your name first.
>
> The wards broke from within. On the dais {traitor_full} stood and said what they had come to say, and the Keepers came through the east doors. The Provost did not stop speaking. You stood in front of her until the spell came.
>
> It did not arrive. The second stopped, and a voice that was not there apologized for it. You took up the Register, which has not stopped talking since, and walked out to the gate, where the Academy's walking hall was waiting.
>
> You are the door.

**Choice:** Go out. Sets `prologue_trial_done`, `prologue_commencement_done`, `prologue_sundering_done`, `prologue_long_second_seen`, `prologue_register_taken`, `prologue_complete`, `prologue_skipped`.

### The traitor's line (`introBetrayalLine`)

Unchanged from v1. Spoken in `prologue_sundering_open` by this save's co-conspirator. Wenna and Hess have no line (R19).

| Archmage | Line |
|---|---|
| Aurel Pendry | *"Twenty years I checked his figures. Three errors, and not one of them in the ending. Don't look at me like that. I am only revising where I stand when it arrives."* |
| Joren Kall | *"The storm asked me to open the door. It used his words. I could not think of a reason to refuse. Quiet, all of you. I am choosing where we stand when it comes."* |
| Cael Morn | *"He finally gave me a name for it. The narrowing. Sit. You were always going to be sitting there. This is not personal. It is architectural."* |
| Ondria Vell | *"In every passage he showed me, the dead stop answering. My table goes quiet one chair at a time. Don't look at me like that, love. I am only choosing where to stand before the last of them leaves."* |
| Bram Korro | *"Don't. I measured it. Forty years of readings, and every curve going the same way. The Seal is a governor, and it is choking the engine. This is doing exactly what it is supposed to do. Write that down."* |
| Fallback (canon) | *"Don't look at me like that. He showed me the ending. I am only choosing where to stand when it arrives."* |

If Bram is the traitor, the player watched his apparatus examine them that morning. Nothing in the copy points at it; the player will make the connection or not.

---

## 3. The fights

### 3.1 Part one: the duel (`prologue_trial`)

| Field | Value |
|---|---|
| Tier / map | Skirmish / `ceremony_hall` (was `courtyard`) |
| Enemy | `examiner_trial` (v1, unchanged) |
| Objective | `survive`, 3 rounds: "Stand three rounds against the Examiner." |
| Party / deck | the wizard alone, with the save's deck (the Adept starter at new game) |
| Register | trial minutes (§4) |
| Routing | won at full HP: `prologue_trial_part_one_clean`; won: `prologue_trial_part_one`; lost: `prologue_trial_part_one_floor`. All three continue to the apparatus. |

**How it teaches** (unchanged): her cycle is `hold_ground` then `ranged_charge`. Round 1 she waits, so the player learns the hand, mana and both halves of a card. In round 2 she begins reading a spell onto the player's square, and in round 3 it lands there: the first tile-locked intent. With 40 HP and 1 armor she outlasts three rounds of the Adept deck, so surviving is the real objective. The basics, `combat.tile_intent` and `combat.reflex_window` fire as trial minutes.

### 3.2 Part two: the practicals

Every practical shares one shape:

- **Objective:** `survive` N rounds. That is the clock, not the goal.
- **Pass:** the apparatus falls. `endOnPassUnit` latches victory the moment it does (§7, hook d), even if other enemies stand, and the director reads `FallenEnemyUnitIds` to route to the pass verdict.
- **Time:** the rounds run out with the apparatus standing.
- **The lock and the verb:** each fitting is built so that ordinary damage falls short and the school's own verb is what gets it over the line. Where an existing unit ability does the locking, it is used as is; no new enemy ability was needed.
- **The folio:** 10 cards with a fixed opening hand of 5 (`innate`). The opening hand is exactly the lesson. After that the deck plays normally.
- **Numbers are starting values.** The arithmetic is below so the tuning can be checked quickly in play. A wizard plays the folio's school, with 3 mana (4 for the common practical, which keeps the Adept).

| Practical | Apparatus | Rounds | HP | Lock | The verb that breaks it |
|---|---|---|---|---|---|
| Elementalist | The Frost Plate (`korro_frost_plate`) | 3 | 16 | Chitin 3: every hit loses 3 | Brittle (Frost + Storm): +3 per hit, which cancels the chitin |
| Arcanist | The Proving Coil (`korro_proving_coil`) | 3 | 24 | Regrowth 20: heals to full at the end of its turn unless it lost 20 that round | One cascading turn: Mana Conduit, Spell Weave into Spell Weave, then Cascade Bolt |
| Chronomancer | The Swing Arm (`korro_swing_arm`) | 3 | 32 | None on the arm; the clock is the lock. A spell scheduled on the last turn lands after the fight ends | Scheduling (Slow Fuse lands next turn on its square), Foresight (Paradox Bolt 8 at 2+), and Defer for its blow |
| Enchanter | The Walking Frame (`korro_walking_frame`) | 3 | 26 | None; the folio has almost no direct damage | Glyphs on its path, Geas (6 any round it moves), Compel to walk it over them |
| Necromancer | The Dummy Rack (`korro_dummy_rack`) | 4 | 20 | Bodyguard: a dummy beside the rack takes every hit aimed at it; the rack puts out a fresh dummy every round | Memorials: each dummy that falls leaves one at the rack's feet; Grief Strike 6 beside one, Final Escort spends one to raise a spirit, The Procession |
| Druid | The Tiller (`korro_tiller`) | 4 | 34 | None; the floor is stone (Sparse: growth spreads slowly but grows normally) | Growth under the target: Creeping Thorn 3 + 2 per stage; Mire roots on living ground; Wolves Come |
| Tinker | The Target Frame (`korro_target_frame`) | 3 | 36 | It shoots whatever stands nearest (range 4) | Constructs: turrets fire on their own at the end of your turn and draw its fire; Conduit Bolt 6 with a construct; Conduit Link |
| Adept | The Caster Arm (`korro_caster_arm`) | 3 | 28 | None; the fundamentals have no engine to force | Answering: Counterspell cancels its next action, Spell Drain refunds 2 mana after a negate, Riposte punishes a hit, Chalk Mark adds 3 |

#### Elementalist: The Frost Plate (`prologue_practical_elementalist`)

- **Map:** `ceremony_hall_frost`. **Enemies:** `korro_frost_plate`.
- **Folio:** The Elementalist starter with two swaps: one Frost Lance becomes Static Field, and Lava Flow becomes Glare Ice (a way to put frost back under the plate).
  - `elementalist_ember_bolt` ×2, `elementalist_frost_lance`, `elementalist_static_field`, `elementalist_chain_lightning` ×2, `elementalist_glare_ice`, `elementalist_frost_shard`, `elementalist_frost_step`, `elementalist_tremor_step`
- **Opening hand:** `elementalist_static_field`, `elementalist_chain_lightning`, `elementalist_ember_bolt`, `elementalist_frost_lance`, `elementalist_tremor_step`
- **Arithmetic:**
  - Against chitin 3, unaided hits are small: Ember Bolt 1, Frost Shard 1, Chain Lightning 3, Frost Lance 4.
  - Turn 1: Static Field on the plate (Brittle for 2 rounds), then Ember Bolt: 4. Turn 2, still Brittle: Chain Lightning 6 and Ember Bolt or Frost Shard 4: 10. Total 14 after two turns; turn 3 needs 2 more, and any Chain Lightning or Frost Lance does it.
  - Without a reaction: about 4 a turn, 12 to 13 in three. HP 16 sits between the two.
  - Wrong order: Ember Bolt into the frost first makes Steam and spends the frost, so Static Field then makes nothing. The trial minute for Steam says so.

#### Arcanist: The Proving Coil (`prologue_practical_arcanist`)

- **Map:** `ceremony_hall`. **Enemies:** `korro_proving_coil`.
- **Folio:** The Arcanist starter with Marginalia swapped for Warding Glyph (Arcane Bolt). Once slice 14a lands, Marginalia pens onto the Register's leaf, and the leaf is not lent until the Register is taken up.
  - `arcanist_spell_weave` ×2, `arcanist_arcane_missile` ×2, `arcanist_mana_conduit` ×2, `arcanist_cascade_bolt`, `arcanist_warding_glyph`, `arcanist_eldritch_catalyst`, `arcanist_arcane_echo`
- **Opening hand:** `arcanist_mana_conduit`, `arcanist_spell_weave` ×2, `arcanist_cascade_bolt`, `arcanist_arcane_missile`
- **Arithmetic:**
  - Opening hand, 3 mana: Mana Conduit (+2 mana), Spell Weave 5, Spell Weave 7 (costs 1), Cascade Bolt 9 (costs 1), Arcane Missile 3. That is 24 for exactly 5 mana, and 24 is the coil's HP: it breaks on turn 1.
  - Bolt first, then the weaves: 7 + 5 + 7 = 19 for the same mana. Weave, bolt, weave: 5 + 9 + 5 = 19. Both fall short of 20, so the coil mends to full. The threshold is set to separate those orders exactly.
  - Turns 2 and 3 draw from the rest of the folio and rarely reach 20 alone, so the lesson lands on turn 1 or after the reshuffle on turn 3.

#### Chronomancer: The Swing Arm (`prologue_practical_chronomancer`)

- **Map:** `ceremony_hall`. **Enemies:** `korro_swing_arm`.
- **Folio:** Built for this practical rather than taken from the starter: two Slow Fuse and two Read Ahead (whose bottom half is Hold That Thought), Patient Hand, and the starter's Temporal Anchor pair for Paradox Bolt.
  - `chronomancer_slow_fuse` ×2, `chronomancer_read_ahead` ×2, `chronomancer_temporal_anchor` ×2, `chronomancer_split_second`, `chronomancer_stolen_moment`, `chronomancer_patient_hand`, `chronomancer_glimpse`
- **Opening hand:** `chronomancer_slow_fuse` ×2, `chronomancer_stolen_moment`, `chronomancer_read_ahead`, `chronomancer_temporal_anchor`
- **Arithmetic:**
  - Turn 1: two Slow Fuse on the arm's square (12 at the start of turn 2), Stolen Moment 3 and +1 Foresight; banking adds 1 more, so Foresight is 2. Turn 2 opens with 12, then Paradox Bolt 8 and Split Second 4: 27. Turn 3: Paradox Bolt again, about 38 in all.
  - Casting everything as it comes: about 7, then 8 to 12, then 12: 27 to 31. HP 32.
  - The arm's blow (9 on release, round 2) cannot drop a 20 HP wizard alone; Defer and a step aside avoid it.

#### Enchanter: The Walking Frame (`prologue_practical_enchanter`)

- **Map:** `ceremony_hall`. **Enemies:** `korro_walking_frame`.
- **Folio:** The Enchanter starter, unchanged.
  - `enchanter_runic_trap` ×2, `enchanter_compel` ×2, `enchanter_charm_drift`, `enchanter_snare_glyph`, `enchanter_geas`, `enchanter_mana_tithe`, `enchanter_hex_mark`, `enchanter_dispel_walk`
- **Opening hand:** `enchanter_geas`, `enchanter_runic_trap` ×2, `enchanter_compel`, `enchanter_snare_glyph`
- **Arithmetic:**
  - Turn 1: two Runic Traps on its path and Compel across them: 10. After that Geas is worth 6 in each round the frame walks (once a round), Snare Glyph 4, Glyph Bolt 4 per prepared glyph.
  - Expected with the verb: 26 to 30 over three turns. The only direct damage in the folio is Sap 4 and Glyph Bolt, so ignoring glyphs and Names manages about 8 to 12.
  - HP 26. Keeping the frame walking matters: Geas pays only when it moves, so the player should step back rather than let it stand and kick.

#### Necromancer: The Dummy Rack (`prologue_practical_necromancer`)

- **Map:** `ceremony_hall`. **Enemies:** `korro_dummy_rack`, `korro_practice_dummy`, `korro_practice_dummy`.
- **Folio:** The Necromancer starter, unchanged.
  - `necromancer_grief_strike` ×2, `necromancer_the_price_of_knowing`, `necromancer_communion`, `necromancer_final_escort` ×2, `necromancer_elegy`, `necromancer_release_and_remember`, `necromancer_the_procession`, `necromancer_unfinished_business`
- **Opening hand:** `necromancer_grief_strike` ×2, `necromancer_final_escort`, `necromancer_the_procession`, `necromancer_communion`
- **Arithmetic:**
  - Each turn the first hit or two go into dummies (4 HP each), and each one leaves a memorial at the rack's feet. Turn 1 typically clears both starting dummies with the two Grief Strikes and leaves two memorials; the rack is untouched.
  - From turn 2: clear the new dummy, raise a spirit with Final Escort (it spends a memorial), and strike with Grief Strike 6, Communion 6 and spirits at 5 a blow. About 5 to 11 a turn on the rack from turn 2, so HP 20 breaks in round 3 or 4.
  - This is the least forcing practical after the Adept's: memorials appear whether or not the player means them to. The lesson is seeing them and spending them.

#### Druid: The Tiller (`prologue_practical_druid`)

- **Map:** `ceremony_hall`. **Enemies:** `korro_tiller`.
- **Folio:** The Druid starter with Quiet Grove swapped for Wolves Come.
  - `druid_creeping_thorn` ×2, `druid_first_green`, `druid_take_root`, `druid_bramblewall`, `druid_mire`, `druid_spores`, `druid_foragers_path`, `druid_wolves_come`, `druid_bramble_guard`
- **Opening hand:** `druid_first_green`, `druid_creeping_thorn` ×2, `druid_mire`, `druid_wolves_come`
- **Arithmetic:**
  - Turn 1: Mire on the Tiller (seeds within 2 and roots it), Creeping Thorn 5 on a Sapling. Saplings cost 2 to enter, so a speed 1 Tiller is held in the garden.
  - Two enemy turns later the growth under it is a Thicket: Creeping Thorn 7, Lash Out 9. A wolf adds 5 a round. About 40 over four turns.
  - Without growth Creeping Thorn is 3, and the folio manages about 30. HP 34.

#### Tinker: The Target Frame (`prologue_practical_tinker`)

- **Map:** `ceremony_hall`. **Enemies:** `korro_target_frame`.
- **Folio:** The Tinker starter, unchanged.
  - `tinker_deploy_turret` ×2, `tinker_conduit_bolt` ×2, `tinker_fabricate_armor`, `tinker_deploy_cannon`, `tinker_arc_bolt`, `tinker_conduit_link`, `tinker_shock_net`, `tinker_deploy_sentinel`
- **Opening hand:** `tinker_deploy_turret` ×2, `tinker_conduit_bolt` ×2, `tinker_conduit_link`
- **Arithmetic:**
  - Turn 1: step forward, Deploy Turret within 3 of the frame, Conduit Bolt 6; the turret fires 5 at the end of the turn: 11. Turn 2: a second turret and Conduit Bolt 6, two turrets firing: 16, so 27. Turn 3: about 16 more.
  - Without constructs: Conduit Bolt 4 twice and Arc Bolt 5, about 9 a turn, 27 in all. HP 36.
  - The frame's 4 damage a shot goes to the nearest unit, so a turret placed nearer than the wizard soaks it (moderate confidence: turrets are not structures, so the ranger's covering-fire rule picks them).

#### Adept and unstated: The Caster Arm (`prologue_practical_adept`)

- **Map:** `ceremony_hall`. **Enemies:** `korro_caster_arm`.
- **Folio:** Fundamentals built for this practical: the Adept starter loses Force Push, Blink and Field Step, and gains two Counterspell and Rote Glyph (Chalk Mark).
  - `adept_counterspell` ×2, `adept_rote_glyph`, `adept_magic_missile` ×2, `adept_focused_strike`, `adept_riposte`, `adept_jolt`, `adept_arcane_sight`, `adept_ward`
- **Opening hand:** `adept_counterspell`, `adept_magic_missile`, `adept_rote_glyph`, `adept_focused_strike`, `adept_riposte`
- **Arithmetic:**
  - The wizard keeps the Adept's 4 mana. Turn 1 at full damage: Chalk Mark, Focused Strike 9, Magic Missile 4, Counter 3: 16. About 35 over three turns at full damage.
  - Each Counterspell costs about 6 damage of tempo, refunded in part by Spell Drain. HP 28 passes with one counter and times out with two or more.
  - Deliberately the least forcing of the eight. If playtests show nobody counters, raise the HP or give the arm a stun rider (casterSpell mind), so that answering it matters.

### 3.3 The Korro Apparatus

Bram Korro's examination machine, the fourth model, with one fitting per discipline. Every fitting is a separate unit so that it can be tuned alone. Shared: `factionId` empty, `preferredDistance` as listed, no rewards (`suppressRewards`).

| Id | Label | Role | HP | Spd | Rng | Dmg | Behavior | Tags | Ability |
|---|---|---|---|---|---|---|---|---|---|
| `korro_frost_plate` | Frost Plate | line | 16 | 0 | 0 | 0 | `inert` | immobile | `chitin` (aura: amount 3) |
| `korro_proving_coil` | Proving Coil | line | 24 | 0 | 0 | 0 | `inert` | immobile | `regrowth` (onTurnEnd: threshold 20) |
| `korro_swing_arm` | Swing Arm | line | 32 | 0 | 8 | 6 | `ranged_charge` | immobile |  |
| `korro_walking_frame` | Walking Frame | line | 26 | 2 | 1 | 3 | `melee_advance` |  |  |
| `korro_dummy_rack` | Dummy Rack | line | 20 | 0 | 0 | 0 | `inert` | immobile | `summon_cadence` (everyNRounds: n 1, count 1, unit korro_practice_dummy) |
| `korro_practice_dummy` | Practice Dummy | summon | 4 | 0 | 0 | 0 | `inert` | immobile | `bodyguard` (aura: radius 1) |
| `korro_tiller` | Tiller | line | 34 | 1 | 1 | 3 | `melee_advance` |  |  |
| `korro_target_frame` | Target Frame | line | 36 | 0 | 4 | 4 | `ranged_kite` | immobile |  |
| `korro_caster_arm` | Caster Arm | line | 28 | 0 | 8 | 6 | `ranged_charge` | immobile |  |

- **`inert`** is a new behavior key (§7, hook c): the planner returns no intent, so the unit never acts, and its abilities still fire. A target that guards every round would gain 2 armor a round for the whole fight (`hold_ground` is a permanent `Stats.Armor += 2`, and it is cycle-only in any case), which would quietly eat the Arcanist's regrowth threshold and the Necromancer's dummies.
- **The two ranged_charge fittings** release for `attackDamage + 3` (the channel bonus): 9.
- **The Practice Dummy** carries `bodyguard` (radius 1). Dummies never guard each other (one hop), so each guards only the rack. `summon_cadence` with `n` 1 puts out a fresh one beside the rack every enemy phase.
- **The intel lines** are the hover text, written as the Examiner would describe the fitting.

### 3.4 Why these locks

- **Chitin on the Frost Plate** makes Brittle exactly cancel the loss: Brittle adds 3 to every hit and chitin takes 3 away, which is the cleanest possible demonstration that the reaction did something. Brittle is applied before mitigation in `Unit.ApplyDamage`, and chitin inside `MitigateCore`, so the two stack as written.
- **Regrowth on the Proving Coil** checks `DamageTakenThisRound`, which counts only HP actually lost. The coil has no armor and no shield for that reason.
- **Bodyguard dummies on the Rack** make the dead appear where the lesson needs them: every dummy that takes a hit for the rack dies at its feet and leaves a memorial there. Grief Strike's bonus checks memorials adjacent to its target, so these are exactly the memorials that count.
- **The Chronomancer's lock is the clock.** A spell scheduled on the last turn resolves after the fight ends. The brief says so, and the time verdict says it again.
- **The Enchanter, Druid and Tinker folios** have so little direct damage that HP alone forces the verb.
- **The common practical is the exception.** The fundamentals own negation and thorns (class identity, Adept §1) but have no engine to force, and Breadth is not built. It teaches answering as a choice.

### 3.5 The Sundering (`prologue_sundering`)

| Field | Value |
|---|---|
| Tier / map | Siege / `ceremony_hall` (was `amphitheater`) |
| Start | 2 Read-Ahead, 1 Keeper of the Unmaking, 1 Keeper of the Seal (all at 0.85) |
| Wave, round 2 | 2 Read-Ahead, 1 Keeper of the Unmaking: "The east doors give. The faculty are falling back." |
| Wave, round 3 | 2 Keeper of the Seal, 1 Foregone Conclusion: "They do not hurry. They were always going to arrive now." |
| Objective | `protect` ward `provost_wenna`, 3 rounds: "Protect the Provost. She has not stopped speaking." |
| Party / deck | the wizard alone, with **the folio they sat** (`deck: folio_sat`), shuffled, no fixed hand |
| Register | silent (P-5): it writes only the conferral |
| Routing | `prologue_sundering_cast`, whatever happens |

Unchanged from v1 apart from the map and the deck. The folio makes the Sundering the first real fight in the player's stated discipline: a Necromancer's Keepers leave memorials, a Druid's hall starts to grow, a Tinker fights behind turrets.

### 3.6 The ceremony hall (`bf_ceremony_hall.json`, `bf_ceremony_hall_frost.json`)

- **Shape:** a 10 by 8 rectangle, the same size as `kiln`, `spine` and `terraces`.
- **Floor:** flat stone (no elevation noise, height steps 0). Stone is `Sparse` for growth: it spreads at 0.4 but grows to stage 3 as normal, which the Druid brief turns into a line ("The land will have to try harder").
- **Features:** two colonnades of `stone_pillar` (indestructible, blocks sight) along the long walls at `flank:±3`, half filled. No map objects, so no stray targets for chained spells.
- **No `map_events`.** This is the v1 fix.
- **Deployment:** one, `hall`, axis fixed at 0, so the player always starts at the west end and the Keepers come through the east doors.
- **Frost fitting:** the same hall plus an `element_patch` of frost, radius 1, at `enemy_anchor`. It runs in the **skeleton** phase on purpose: accent features run after the spawn zones are reserved, and `PaintElementPatch` skips reserved tiles, so an accent patch would frost everything except the plate's own square.
- **One hall for the finale too.** The Fracture (convergence spec) is the same hall; it can reuse this recipe with a skin.

---

## 4. The Register before the Sundering

### 4.1 PrologueMode

The Register is whole until the Long Second. It writes complete sentences, in the hand of whoever is speaking, and what is spoken in the hall that morning is the Examiner explaining the rules. So the onboarding barks that fire during the Trial are **trial minutes**: her words, minuted in her hand. Mechanically:

- `RegisterManager.PrologueMode` is `"trial"` from new game until the Sundering, `"sundering"` for that fight, and empty from the Long Second on.
- **Trial:** `Fire(key)` fires `trial.<key>` if that bark exists, and otherwise drops the key without a warning. When a trial minute is shown, the generic key is marked seen as well, so a rule is explained once, not twice (P-4).
- **Sundering:** every key drops. The Register is writing the conferral and nothing else (P-5). Rules first seen in the Sundering are explained later, in the Register's own voice, the first time they fire again.
- **Trial minutes never trail off.** The ellipses belong to the Register after the sentence stops. The build fails on an ellipsis in any `trial.` line.

### 4.2 Trial minutes for existing keys

Each copies its generic bark's title and note, so the rule text is identical; only the line changes.

| Key | Line |
|---|---|
| `trial.combat.basics.hand` | The Examiner: 'Five cards in the hand, and mana to pay for them. Both come back at the start of every turn, so spend them.' |
| `trial.combat.basics.halves` | The Examiner: 'Every card is two spells, and you get one of them. Studied work waits for your own turn. Reflex work can answer mine.' |
| `trial.combat.basics.move` | The Examiner: 'Walking is free. It costs no mana, and it is the first answer to most things.' |
| `trial.combat.reflex_window` | The Examiner: 'Something is about to land, and you are holding a Reflex. Answer now, or let it come.' |
| `trial.combat.tile_intent` | The Examiner: 'It has chosen your square, not you. Be somewhere else when it lands.' |
| `trial.reaction.steam` | The Examiner: 'Fire into frost. Steam, and nobody can see through it. You have spent your frost.' |
| `trial.reaction.fulgurite` | The Examiner: 'Storm into stone. Glass, and a burn for whoever stood there. That square stays rubble.' |
| `trial.reaction.magma` | The Examiner: 'Fire on stone. Nothing walks onto that, and anything shoved onto it will be sorry.' |
| `trial.reaction.wildfire` | The Examiner: 'Fire and storm. It spreads, and it goes looking for whatever you are fighting.' |
| `trial.reaction.brittle` | The Examiner: 'Frost, then storm. Brittle. Every blow on that square lands three harder, and a frozen thing there breaks.' |
| `trial.reaction.glacier` | The Examiner: 'Frost and stone make a wall. Useful, if you meant it.' |
| `trial.elementalist.burst` | The Examiner: 'Four of one element, and it spills over. That one was free.' |
| `trial.druid.growth_preview` | The Examiner: 'The faint marks are where your growth goes next. It grows on its own. Your work is where.' |
| `trial.chrono.defer` | The Examiner: 'Deferred. It still lands, at the end of the round, on the square it chose. Do not be there.' |
| `trial.chrono.advance` | The Examiner: 'Brought forward. It lands now, on its square, and its owner has spent it.' |
| `trial.chrono.overdrawn` | The Examiner: 'You have borrowed from your own next turn. It will want paying.' |
| `trial.chrono.matured` | The Examiner: 'It waited, so it grew. Two more for every turn past the first.' |
| `trial.chrono.lookahead` | The Examiner: 'Now you can see what it does next, and what it does after. Not where. Only what.' |
| `trial.ench.first_name` | The Examiner: 'Named. It may still move. It will simply pay.' |
| `trial.ench.compel` | The Examiner: 'Compelled. It walks your way, over every square you prepared.' |
| `trial.combat.victory` (comment) | The Examiner: 'That will do.' / The Examiner: 'Stop there. The board has seen enough.' / The Examiner: 'Time. Lower your hands.' |
| `trial.ench.name_broken` (comment) | The Examiner: 'Paid.' / The Examiner: 'It moved, and it paid. As written.' |

### 4.3 New keys

Each new key ships twice: a generic bark in the Register's own voice (used after the prologue) and its trial minute. All are explain barks shown once, except `enemy.regrowth_denied`, a comment. The `arc.` prefix matches the Arcanist leaf barks from slice 14a (`arc.first_pen`, `arc.babble`).

| Key | Register line | Trial minute | Raise site (C4) |
|---|---|---|---|
| `ench.first_glyph` | A glyph, written into the floor. The floor will... remember it, when something steps there. | The Examiner: 'A glyph. That square now costs whatever walks onto it.' | GlyphManager.Prepare (Scripts/Systems/Combat/Glyphs/GlyphManager.cs:83), player-owned glyphs only |
| `necro.first_memorial` | A memorial. The minutes record a name here, struck through. Struck through is not... erased. | The Examiner: 'It fell, and it left a memorial. That is your material now.' | MemorialManager.CreateMemorial, both overloads, where OnMemorialCreated is invoked (Scripts/Systems/Legacy/MemorialManager.cs:44, :61) |
| `necro.first_spirit` | It answered. The Register notes the attendance of the... departed. | The Examiner: 'A spirit, out of your memorial. It fights for you, and The Procession tells it when.' | Each spirit summon in NecromancerEffects.cs where IsSpirit is set (lines 97, 168, 1843) |
| `druid.first_root` | Rooted. It may object. The objection is... noted, and overruled. | The Examiner: 'Rooted. It stands in your garden until you let it go.' | The root handler CombatManager passes to GrowthManager (called at GrowthManager.cs:647), and the Rooted status from Druid cards |
| `druid.first_wildlife` | Something has come out of the grove. It was not invited. It was... expected. | The Examiner: 'Something answered your growth. It fights for you.' | GrowthManager wildlife spawner (GrowthManager.cs:621) and the Wolves Come / Call the Boar summons |
| `tinker.first_construct` | A construct. The Register cannot minute what it is thinking. Presumably... nothing. | The Examiner: 'A construct. It holds a square, and it does its own work.' | CombatManager.Constructs.cs:97, where IsConstruct is set |
| `tinker.construct_fires` | It acted without being told. The Register disapproves of that in principle and... approves of it here. | The Examiner: 'It fired on its own, at the end of your turn. Plan around that.' | RunConstructPhase (CombatManager.Constructs.cs:208), on the first construct that acts |
| `tinker.first_link` | Linked. One injury, two signatures. The minutes will... split the difference. | The Examiner: 'Linked. Whatever hurts one of you now hurts both, half each.' | ConduitLinkSystem.CreatePair (ConduitLinkSystem.cs:76), player team only |
| `arc.first_charge` | Charge. Kept in reserve, like a footnote that will... matter later. | The Examiner: 'Charge. It keeps from spell to spell. Arcanist cards spend it.' | ArcaneAttunement.Add (ArcaneAttunement.cs:123) when the amount added is positive |
| `arc.next_spell` | The next spell has been... amended. Before it is even cast. Irregular. | The Examiner: 'The next spell will be cheaper and stronger. Make it a good one.' | The queue_next_spell_modifier effect (registered at CardScriptRegistry.Arcanist.cs:127) |
| `chrono.first_schedule` | Entered for later. The minutes will record it when it... arrives. | The Examiner: 'Written onto the square. It lands at the start of your next turn, on whatever stands there.' | ScheduleLeafEffect.Resolve (ChronomancerEffects.cs:562), the "schedule" effect |
| `enemy.regrowth` | It has closed. All of it. The Register strikes the entry through and... writes it again. | The Examiner: 'It closed the wound. Twenty in one round, or it closes them all.' | RegrowthEffect.Resolve, heal branch (CombatManager.Triggers.cs, class at ~1451) |
| `enemy.regrowth_denied` | Too deep to close. Entered in ink, this time. | The Examiner: 'Too deep to close. It keeps that wound.' | RegrowthEffect.Resolve, the "cut too deep" branch |
| `enemy.chitin` | The blow arrived. Less of it than was sent. The Register notes the... discrepancy. | The Examiner: 'Three lost on every blow. Small spells will not do it.' | Unit.ApplyDamage when ChitinAmount > 0 and the hit was reduced (Unit.cs, after ComputeMitigation) |
| `enemy.bodyguard` | Not the intended recipient. Someone stepped in front. The Register has... some sympathy. | The Examiner: 'The dummy took it. They stand in front of the rack.' | Unit.ApplyDamage, the BodyguardedBy branch (Unit.cs ~1225) |
| `adept.first_negate` | Objection sustained. The action is struck from the minutes before it... occurs. | The Examiner: 'Cancelled. Its next action simply does not happen.' | NegateActionEffect.Resolve (Scripts/Cards/Effects/Effect.cs:1951) |

The notes (rule text) are in `patches/barks_append_v1_1.json`. Raise every key outside `CombatSim`, so the damage preview never trips them.

---

## 5. Tokens

The director fills these before showing a panel. An unfilled token stays literal on screen, so a gap is visible.

| Token | Source | Fallback |
|---|---|---|
| `{wizard_name}` | GuildSaveData.WizardName | the candidate |
| `{traitor_full}` | fullName of the pinned co-conspirator | one of the archmagi |
| `{traitor_short}` | callName of the pinned co-conspirator | the traitor |
| `{traitor_line}` | introBetrayalLine of the pinned co-conspirator | Don't look at me like that. He showed me the ending. I am only choosing where to stand when it arrives. |
| `{stated_intention_phrase}` | from the stated_intention_* flag | Stated intention: none given. |
| `{practical_remark}` | the practical fight's `remarkPass` or `remarkTime` | Adequate. |
| `{practical_name}` (skip dialog only) | the practical's apparatus name | your practical |

`{stated_intention_phrase}` reads "Stated intention: Elementalist." (the school's name) or "Stated intention: none given."

---

## 6. What's in the package

**New files (drop in):**

| Path | What |
|---|---|
| `Data/Encounters/prologue.json` | The 27 panels. Not in any random pool: `NarrativeEncounterLoader` only loads named files. |
| `Data/Encounters/prologue_fights.json` | The 10 fights (`prologue_trial`, eight `prologue_practical_<school>`, `prologue_sundering`). Each entry is `{ id, encounter, script }`; `encounter` deserialises straight into `EncounterDefinition`, and `script` is for the director. |
| `Data/Units/korro_*.json` | The nine apparatus units (§3.3) |
| `Data/Units/examiner_trial.json`, `provost_wenna.json` | v1, unchanged |
| `Data/Maps/bf_ceremony_hall.json`, `bf_ceremony_hall_frost.json` | Recipe ids `ceremony_hall` and `ceremony_hall_frost` (§3.6) |
| `Data/Quests/chronicle.json` | **The Unfinished Sentence**, v1, unchanged |

**Patches (the developer's files):**

| File | How |
|---|---|
| `patches/archmagi_story_fields.patch` | v1, unchanged. `git apply`; `callName`, `fullName`, and `introBetrayalLine` for the pool of five. |
| `patches/barks_append_v1_1.json` | Append every object in this array to `barks` in `Data/Register/barks.json`: `strategic.first_sortie` (v1), the 16 new keys, and the trial minutes. Replaces v1's single-object snippet. |

Unrelated typo noticed while patching (from v1, still open): the `Arcanist.json` description says "He'll finds the constraint".


**Verified by the build** (against `main` at `ba8a0bb`): every JSON key is a field of its C# class (read from source); every card id exists and is `ready`, every folio card belongs to its school, every opening hand fits inside its folio; every unit, ward and summoned unit resolves; behavior keys, tags, roles, ability keys, triggers and aura pairing pass `UnitRegistry`'s own lists (plus `inert` and `ward`, §7); recipe features, obstacle kinds, elements and coordinate tokens resolve, and neither recipe has map events; bark fields match the schema, no key collides with `barks.json`, every new key has a raise site, and no trial minute trails off; no em or en dash, escaped or literal, in any file.

**Not verified:** nothing has run in Godot. Tuning is arithmetic, not play. Two behaviors are read from code rather than observed: that a lone enemy spawns on its layout anchor (so it stands on the frost), and that a ranged unit's covering-fire rule treats turrets as soldiers (§3.2, Tinker).

---

## 7. Wiring owed

### C3 (archmage fields and the traitor pin)

Unchanged from v1:
1. `ArchmageDefinition`: add `CallName`, `FullName`, `IntroBetrayalLine`.
2. Pin the co-conspirator once per save from the pool of five (R3, R19), store it on `EternalLedger`, and place that archmage in a tier-3 region every reading.

### C4 (the intro director), v1.1

1. **Trigger:** on founding a new save, run P1 to P4 (through the Margin) before the first strategic scene; P5 on the first city arrival; P6 on the first sortie. A save closed mid-prologue resumes after the last step whose meta flag is set (§1).
2. **Panels:** look up by id in `prologue.json`, fill the tokens (§5), and close a panel at once when the chosen `resultText` is empty.
3. **The practical:** `stated_intention_<school>` picks `prologue_practical_<school>`; `unstated` picks `prologue_practical_adept`. Show `prologue_practical_brief_<school>` after the apparatus panel. Remember the practical for the Sundering's `folio_sat`.
4. **Skips (P-2, P-3):** after the intention panel, read `user://prologue_completed.txt` (one practical id per line, profile-wide like `register_seen.txt`, never in the save). If it lists this practical, offer the full skip; on confirm show `prologue_skip_recap`, whose choice sets every prologue flag. Otherwise, if it lists any practical, offer the part-one skip; on confirm show `prologue_trial_rules_waived` and go to the apparatus. When `prologue_complete` is set (at the Door, or by the recap), append the practical id.
5. **Fights:** build each `EncounterDefinition` from `prologue_fights.json` (with `JsonStringEnumConverter` for `tier`) and launch through the campus round-trip pattern. Honor `script`:
   - `party: wizard_only`; `noDefeat`, `suppressRewards`, `suppressDeeds` as in v1 (no spoils, no `combat_won` deeds, a loss returns to the director).
   - `deck`: `persistent` (the save's deck), `folio` (this fight's `folio`), or `folio_sat` (the folio of the practical this save sat, without `innate`).
   - `innate`: flag Innate on one matching instance per entry, so the opening hand is exactly those five.
   - `school`: the wizard plays as this `CardSchool` for the fight (hook b).
   - `passUnit` and `endOnPassUnit`: set `EncounterRouter.EndOnUnitFall` before launch (hook d).
   - `registerMode`: set `RegisterManager.PrologueMode` (hook e). The panels between fights stay in `"trial"` until the Sundering; clear it at the Long Second.
   - **Routing.** Duel: `onWinClean` when won at full HP, else `onWin`, or `onLoss`. Practical: `onPass` when `passUnit` is in `FallenEnemyUnitIds`, else `onTime` when won, or `onLoss`; fill `{practical_remark}` from `remarkPass` or `remarkTime`. Sundering: `onAnyOutcome`.
6. **Engine hooks.** Each is small; together they are most of C4's new size.
   - **(a) Scripted deck.** `PlayerSession.ScriptedDeck` (card ids), `ScriptedInnate` (card ids) and `ScriptedSchool` (CardSchool?). In `InitializeUnitDecks`, for the wizard: when `ScriptedDeck` is set, instantiate one card per id with `CardDatabase.Instantiate`, flag the innate instances, skip companion cards and the staff's bound card, then `Initialize`. The director clears all three after the fight. This generalizes the `UseDebugDeck` path rather than adding a parallel one.
   - **(b) `MatchDebugAttunement` becomes `MatchDeckAttunement`,** used by the debug deck and by scripted decks (forced to `ScriptedSchool` when set). **Mana:** the Adept's +1 max mana is applied at spawn from `PlayerSession.SelectedSchool`, before decks exist, so a new-save wizard (an Adept) would sit every practical with 4 mana. When the switch moves the wizard off Adept, remove the +1; when it moves onto Adept, add it. The same bug exists today for debug decks.
   - **(c) `inert` behavior key:** `{ "inert", _ => null }` in `_behaviorPlanners`; `inert` in `UnitRegistry` `knownKeys` (legal as a BehaviorKey); `"inert" => (IntentKind.Unknown, "does nothing")` in `TimeSight`. A null plan already means no action (`ExecuteIntent` returns), and `RunEnemyTurn` still queues `everyNRounds` and `onTurnEnd` for the unit.
   - **(d) `EncounterRouter.FallenEnemyUnitIds`** (List<string>, cleared at combat start, appended in `HandleUnitDeath` with the `DefinitionId` of each non-map-object enemy that dies) and **`EncounterRouter.EndOnUnitFall`** (string). In `NoteObjectiveUnitDeath`: when the dying unit's `DefinitionId` matches, set `_objectiveVictory = true`; `CheckCombatEnd` declares it after the trigger stack settles, so a death trigger still resolves first. Without it the Necromancer practical could never end early: kill-victory needs every enemy dead and the rack makes a new dummy each round.
   - **(e) `RegisterManager.PrologueMode`** ("", "trial", "sundering") in `FireInternal`, as §4.1. On showing a trial minute, also mark the generic key's `SeenId` seen.
   - **(f) `UnitRegistry` role vocabulary:** add `ward`. `anchor_moment` (existing) and `provost_wenna` (v1) both fail the Assert Units check today.
   - **(g) Raise sites** for the 16 new keys (§4.3).
7. **Raise** `strategic.first_sortie` at the P6 site (v1).
8. **Lore:** the prologue grants none (v1, P-1).
9. **Asserts (round-trip):** for each practical, build the folio deck and check 10 cards and an opening hand equal to `innate`; write, read and match `user://prologue_completed.txt`; with PrologueMode `trial`, firing `combat.basics.hand` shows `trial.combat.basics.hand` and marks both seen; with `sundering`, nothing shows.

### C1 (chronicle scheduler)

- Exclude the prologue from beat I-2 (Borrowed Words, "first combat against a Keepers unit"), as in v1.

**Size:** C4 grows from 2 to 3 sessions to about 3 to 4.

---

## 8. Canon changes made while writing

Applied to `docs/canon_sheet_v1.md` (v1.3) the same day.

**From v1 (now ruled except where noted):**
1. The Sundering is a protect fight, so the player knows the spell was the Provost's (R25, ruled).
2. The conferral runs through the Sundering and stops on the discipline: "Be it recorded that the Aldric Academy names [WizardName] into the discipline of".
3. The sphere is frozen mid-break, its six shards a finger's width apart, with the traitor's palm on the glass.
4. The Examiner is frozen mid-nod at the foot of the dais, and the nod is for you.
5. The bastion began as the Academy's walking hall, the Bastion Errant (R26, ruled).
6. The graduating class is twenty-seven: twenty-six and you.
7. You were the first name of the afternoon.
8. At the start of a reading the world is weeks past Commencement, and a year past it by the Conjunction.
9. The Register is an enchanted minute book that writes what is said in its presence, in the speaker's hand.
10. Angle 6: Wenna saw the spell leave the traitor's hand and did not stop speaking (R27, ruled).

**New in v1.1 (ruled 2026-10-13, §9):**
11. **The Final Examination has two parts** (R28): the fundamentals, a duel with the Examiner using the Academy's cards; then a practical in the stated discipline.
12. **The practical folio** (R29): the board's set cards for each discipline's practical. Candidates carry the folio they sat to the dais; yours hangs at knee height in the Long Second, pages fanned.
13. **The Korro Apparatus** (R30): Bram Korro's examination machine, the fourth model ("the first three were research"), with a fitting for every discipline. He watches the practicals from the gallery, and sits on the dais that afternoon as the Engineer.
14. **The stated intention selects the practical** (R7b amendment): prologue only.
15. **The whole Register writes complete sentences.** It trails off only after the Sundering stops the sentence it was writing. Its minutes of the examination are the Examiner's words in her hand, and during the Sundering it writes only the conferral.
16. **The common practical** is the in-world name of the fundamentals practical, sat by candidates who intend Adept or decline to say.

---

## 9. Rulings

### 9.1 Ruled 2026-10-13 (Magos)

| # | Ruling |
|---|---|
| R24 | The seat began as the Fast's house of the sphere; the conferral began as its dispensation |
| R25 | The Sundering is a protect fight; the player knows the spell was the Provost's from the start |
| R26 | The bastion began as the Academy's walking hall, the Bastion Errant |
| R27 | Angle 6: Wenna saw the spell coming and did not stop speaking |
| P-1 | Prologue fights grant no rewards or deeds, and the prologue grants no lore |
| P-2 | **Amended:** the full skip is available only for a practical that has already been played on this profile. It still asks the stated intention first. |
| (request) | Each prologue explains the class mechanics and includes an offensive portion against a purpose-built mechanical construct |
| R28 | The Final Examination has two parts: the fundamentals duel, then a practical in the stated discipline |
| R29 | The practical folio: sat, carried to the dais, used in the Sundering, frozen in the Long Second; after the prologue the player is an Adept again (A3.1 unchanged) |
| R30 | The apparatus is Bram Korro's (the fourth model), and he watches from the gallery |
| R7b (amend) | In the prologue only, the stated intention selects the practical; unstated sits the common practical |
| P-3 | Part one can be waived once any prologue is complete on the profile |
| P-4 | A trial minute marks its generic bark seen, so each rule is explained once |
| P-5 | The Register is silent during the Sundering |
| E-1 | New behavior key `inert` for targets that never act |
| E-2 | `ward` joins the unit role vocabulary (fixes `anchor_moment` and `provost_wenna` in Assert Units) |

### 9.2 Needed

None. The tuning values in §3.2 are starting points for playtest, not rulings.
