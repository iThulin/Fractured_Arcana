# Part II: The Counter-Reading (chronicle v1)

**Status:** Ruled 2026-10-15 (PII-1 to PII-9, as recommended); drafted the same day. W3, task 11, for Part II: outline beats II-0 to II-7 (`docs/main_story_outline_v1.md` section 5) as engine data. II-3 is W4's angles and II-6 is deferred (PII-9). Checked against `main` at `ac7ad6d`, the prologue, Part I v1.0.4, Wenna's arc, the six seat arcs, W4 v1.0.1, Part III v1.0.1 and the finale, and simulated with them. Re-rendered 2026-10-22 for the rulings, and again with W7 (W4 is now v1.0.2); the data is unchanged.

**Package:** `chronicle_part_two_v1.zip`: three data files, no patches. This doc and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/chronicle_part_three_v1.md` (the rest of task 11), `docs/canon_sheet_v1.md` (3.3, 4.2, 6.2 to 6.4, 8.1), `docs/angles_and_warden_v1.md` (the angles the hall plays first), `docs/quest_hooks_compendium_v1.md` 1.7 and 2.8, and `docs/story_wiring_v1.md` (C1, C2, and the three context arguments this part adds).

## Summary

**You start reading him back.** The Register's first volume fills and it divides into two; the second is headed The Counter-Reading. When the observatory is restored, the counter-lens shows the sky he reads as script, bent around a blank no wider than a word, and as you watch he writes into the margin beside it: "To whoever stands in my margin: you are welcome to it. It is the only room in the world I did not furnish."

**The Offered Ending.** A Keeper envoy finds the Wizard's Party with a letter in Kassian's hand: stop bringing the pieces home, keep your door, live the same gentle year as many times as you like, and he will write around you. Refuse and the envoy says "As read." Accept and your answer comes back at the next new moon, unopened, with a card: "Not the answer I read. Interesting." Say "Not yet" and he comes back every new moon until you answer.

**The Erratum returns, once.** When the Moment Eternal goes home into the glass, the anchor strengthens and his prepared voice speaks a second and last time: the room will hold one more, and whoever stays will remember every reading you lose. The door at the end of the tutors' corridor opens on a tutor's office with one chair, and the Register names it the Remembrancer's Hall.

**The Examiner's second report,** on a quiet click in the hall once Part II is open and three pieces are home, or you have been named twice.

**The strongest case against this:** Part II is the part where the player is supposed to start acting on Kassian, and every beat in it is something he or the Erratum does to the player: a note in the sky, a letter, a voice, a door that opens by itself. The one real decision, the Deal, is mechanically empty: accept and refuse end the same way, and a player who notices that will feel the game cheated. And the Remembrancer's Hall, the most loaded choice the quest spec promises (who remembers you), ships here as a room with nobody in it.

**The answer:**

1. The verbs are the player's: restoring the observatory is what lets anyone read the sky slowly, bringing the Moment Eternal home is what makes room for one more, and the parts open on the player's own progress (fragments, an unmaking, five seats). What Part II adds is the cost of those verbs, which is what a part about being noticed should do.
2. The Deal's emptiness is the reveal. The outline and the compendium both specify it: the game refuses an acceptance, because he cannot use an answer he did not read. Accepting buys the best line in the part, and it is the only place mid-game where his blindness to you is shown rather than told. The finale can still tell the two answers apart.
3. The Hall's anchoring is the one new persistence mechanic in the quest spec, and the spec itself puts it last. This part ships the room, its name and its plainly stated cost, and sets the flag the anchoring scene will wait for, so that work starts from a room the player already knows.

**Confidence:** high on canon fit and on the hall ordering (the simulation plays every fragment order with the Erratum's message and both reports); moderate on the Deal's timing, which depends on how fast corruption spreads in play, and on whether players read the returned answer as a reveal or a refusal.

**Cost:** about 2,400 words: 8 panels (2,343) and 1 quest (57).

**Needs:** C1, with three new context arguments (`answered_seats`, `corrupted_seats`, `lunations_left`), and C2 for the hall beats. Install with Part I v1.0.4, W4 v1.0.2 and Part III v1.0.1. No patches.

## Rulings

**Ruled 2026-10-15:** all nine, as recommended (PII-9 defers II-6). They were accepted with the go-ahead for the finale, with no overrules.

**PII-1. Part II opens on the first of four**

The outline's two gates, the first unmaking and the second angle, plus two: the counter-lens, because it is the counter-reading the part is named for, and five answered seats, so Part II is always open when Part III's five-seat gate fires on the same moment. The Register's line: the minutes now run to two volumes, the second headed The Counter-Reading.

*Recommended:* yes. *Confidence:* high.

**PII-2. The counter-lens plays when the observatory is restored**

At the first quiet campus moment after `campus_observatory_complete` (the flag `q_the_counter_reading` completes on), whatever the part, and it opens Part II if Part II is not open. A state check on `on_scene_ready`, so no third observatory beat in C#. His line in the margin is the outline's draft, verbatim; the struck lines around the blank end in his note to himself, "Read around it."

*Recommended:* yes. *Confidence:* moderate to high.

**PII-3. The Deal's trigger, without Seizure**

Seizure is not built (verified: nothing on `main` seizes a fragment), so R10's other two triggers carry it: Part II open, and either two seats Corrupted in this reading or the sixth new moon of a reading or later. "Timeline II lunation 6" becomes any reading with Part II open, so a player who opens Part II through the angles meets him in the first reading. The envoy waits for the strategic view, where the party is.

*Recommended:* yes. *Confidence:* moderate.

**PII-4. A letter, an envoy, and "Not yet"**

A Keeper envoy gives the party a letter in Kassian's hand (R11: text he wrote). His eyes pass over you; he can see the party, not you. Three answers: refuse, accept, not yet. "Not yet" keeps the quest open and the envoy returns at each new moon until answered. The log shows The Offered Ending with one objective, "Answer."

*Recommended:* yes. *Confidence:* moderate to high.

**PII-5. Accepting is refused by the game**

Accept answers the quest and changes nothing else; the build checks the choice carries only flags. At the next new moon the answer comes back unopened with his card: "Not the answer I read. Interesting." Refusing gets "As read." from the envoy and a lore entry. Neither reveals a dossier hint: the Astrologer's dossier objectives are written for fallen archmagi ("Learn what the first fallen archmage reveals"), and a choice cannot reveal the next hint in order (the PI-8 call again). The finale can tell the answers apart (`deal_refused`, `deal_accepted`).

*Recommended:* yes. *Confidence:* moderate to high.

**PII-6. The Erratum's second message**

On the click that places the Moment Eternal, whatever the part: the Hall unlocks with the fragment in code, so his account of it cannot wait. Queued behind that click's angle. 138 words of speech (the outline allows 200): an apology, the room for one more, and the cost, which he says he knows better than anyone, being the only one who remembers the reading he came from. The Register names him on screen for the first time: "An Erratum", the printer's slip that corrects a book.

*Recommended:* yes. *Confidence:* moderate to high.

**PII-7. The Remembrancer's Hall: the room now, the anchoring later**

Not built (verified: no landmark, building, anchoring scene or carry-over on `main`; every companion arc has a `hallAnchorFlag` and nothing writes one). So II-5 ships what the story needs now: one panel at the next quiet campus moment after the message is heard, the door at the end of the tutors' corridor, one chair, a card in his hand ("For whoever stays."), and the chair's purpose named with its cost written plainly. It sets `remembrancers_hall_named` for the anchoring scene to wait on when quest spec section 8 item 6 lands. The compendium's three beats fold into one because the fragment cannot be carried to the office: it went home into the glass (PI-5).

*Recommended:* yes. *Confidence:* moderate.

**PII-8. The second report waits for a quiet click**

Part II open and the third fragment home, or the second declaration (outline II-7), on a hall click with nothing to place (`pending=false`). It never shadows an angle and always comes before the resting panel. Its once flag is not the flag its choices set, so the third report cannot follow on the same click. The choices name what there is to report (the pieces, your namings) and hide when there is none.

*Recommended:* yes. *Confidence:* high.

**PII-9. Dossier milestones are deferred**

II-6 was optional. There are no dossier tier flags (C5 does not need them), and every dossier already shows its hints in the log, so the observatory would repeat them. Revisit if dossiers get tiers.

*Recommended:* yes. *Confidence:* moderate.

## How it plays

1. **Part II opens** at the first quiet moment after the counter-lens, the first unmaking, the second angle, or a fifth seat answered: The Second Volume.
2. **The counter-lens,** at the first quiet campus moment after the observatory is restored.
3. **The Offered Ending,** once Part II is open, on the strategic view, when two seats are Corrupted in the reading or from its sixth new moon. Refuse; accept (the answer comes back unopened at the next new moon); or not yet (the envoy returns each new moon).
4. **The Moment Eternal placed:** the click plays its angle; the Erratum's message follows at the next quiet moment; the Remembrancer's Hall at the one after.
5. **The second report:** a click on the hall with nothing to place, once Part II is open and three pieces are home, or after a second declaration.
6. **The log:** The Offered Ending appears with the letter; The Unfinished Sentence ticks "Answer him"; Begin When the Bell Stills ticks its second report.

## What changed from the outline

- **II-0 opens on four gates,** adding the counter-lens and five answered seats (PII-1).
- **II-1 is a state check, not a third observatory beat in C#,** and plays whatever the part (PII-2).
- **II-2 runs without Seizure,** on the other two triggers (PII-3); the envoy is a Keeper with a letter; there is no dossier hint (PII-5).
- **II-4 plays whatever the part,** queued behind the angle (PII-6).
- **II-5 is one panel, not three beats,** and the anchoring stays with quest spec section 8 item 6 (PII-7). `q_remembrancers_hall` waits for that work, so the log never shows an objective (who stays) that nothing can complete yet.
- **II-6 is deferred** (PII-9).
- **II-7 waits for `pending=false`** rather than being a fallback, so it comes before the resting panel (PII-8).

## The script

Each panel as it ships. Choices follow the panel; the italic line after a result lists what it does. `{tokens}` are filled before the panel shows (Appendix B).

### II-0 The part opens

#### The Second Volume

`chronicle_part_two`

**When:** the first quiet moment, on either screen, after any of four: the counter-lens seen, the first unmaking (Part I's `chronicle_sky_rereads`), the second angle, or five seats answered in one reading. Once per save; sets `chronicle_part_2`.

> The Register has been getting heavier. You notice it properly one day in the stillness, if the Second has days: it will not close. The minutes have reached the back board, and there is nowhere left to write.
>
> It does not seem troubled. It turns back through itself to the first page, where your stated intention sits in the margin in your own hand, and forward again through everything since, and then it does something you have never seen a book do. It divides. Between one page and the next there are two of it: the old volume, full, and a new one, clean.
>
> 'The minutes,' it says, 'now run to two volumes.' It considers the clean one. 'The first was what happened to you. The Register suspects the second will be what you do about him.'
>
> On the first page of the new volume, in its own hand, it writes a heading, and underlines it once: The Counter-Reading.

**Choice:** Begin the second volume.

### II-1 The Counter-Lens

#### The Counter-Lens

`chronicle_counter_lens`

**When:** the first quiet campus moment after the observatory is restored (`campus_observatory_complete`), in any part. Once per save; sets `chronicle_counter_reading`, which opens Part II if it is not open. Grants `the_margin_note`.

> The counter-lens is ground and the night-ledgers are in their frames, and for the first time since Commencement somebody can read the sky slowly.
>
> You put your eye to it.
>
> Through the counter-lens you are not looking at the sky over the Anchorhold, which has not moved since the naming. You are looking at the one he reads. It is not stars. It is script, line under line from one horizon to the other, very small and very close, the way the Register writes when it is trying to fit a long speech onto the foot of a page. Most of it you cannot read. The night-ledgers help: wherever the sky of the week of the Sundering differs from the sky held still in the Second, the difference stands out like fresh ink, and you can follow it line by line toward the place where it all bends.
>
> It bends around a blank.
>
> The blank is small, no wider than a word, and the script on every side of it has been written and struck through and written again so many times that the lines are nearly black. Something is moving at its edge. It is the writing. Somewhere outside the Second, at this moment, someone is reading this exact line, and the sky is answering him the way a page answers a reader's finger.
>
> He has found the margin. He has been working in it for a long time.
>
> As you watch, a line comes up beside the blank, small and upright and patient, one word at a time:
>
> To whoever stands in my margin: you are welcome to it. It is the only room in the world I did not furnish.
>
> Under your arm the Register is copying it out in the same hand. It does not seem able to help it.

**1. Answer him.**

You answer aloud, into the lens. The Register writes your answer down in your own hand, word for word. In the sky nothing changes. He cannot read it, and he never will; the line in the margin stays exactly as he left it, courteous, addressed to someone he cannot see.

*lore `the_margin_note`.*

**2. Read the lines around the blank.**

You read until your eye aches. The struck lines are all one sentence, written a hundred ways: what happens next, in the place where you are standing. He has tried every version, and none of them holds, and each is struck through in the same patient hand. Under the last of them, very small, he has written a note to himself: Read around it.

*lore `the_margin_note`.*

**3. Step back from the lens.**

You step back. To your own eyes the sky over the Anchorhold is only sky again, holding still for you. But you know what the other one says now, and you know he is out there at the edge of your blank, reading.

*lore `the_margin_note`.*

### II-2 The Offered Ending

Three panels and a quest. The letter comes once; the envoy's return comes each new moon until you answer; an accepted answer comes back once.

#### The Offered Ending

`chronicle_offered_ending`

**When:** a quiet moment on the strategic view, once Part II is open, when two or more seats are Corrupted in this reading, or when seven or fewer new moons remain before its Conjunction (the sixth new moon on). Once per save; sets `deal_offered`, which shows the quest. Refusing grants `the_offered_ending`.

> The envoy finds the Wizard's Party where it has stopped, as if he had been told the place in advance, which he has. He wears the Keepers' sealed-sky blue, and he walks up to the party alone, with his hands open, and nobody stops him: it is very hard to stop someone who is that sure where he is going.
>
> He has a letter. He holds it out to the party, and his eyes go along the faces one at a time, and pass over you, and come back, and pass over you again. 'For the one who is not here,' he says.
>
> You take it. He watches it leave his hand and go nowhere he can see.
>
> The seal is the blue of a clear night. Inside, on heavy paper, in a small, upright, patient hand:
>
> To whoever stands in my margin.
>
> You are bringing home the pieces of a thing I opened. I would rather you did not. I am not going to make you stop; I do not make anyone do anything. I am offering you an ending instead.
>
> Keep your door. Keep your campus and its bell and its bread. Stop bringing the pieces home, and live the same gentle year inside it as many times as you like, and I will write around you. Nothing in that year will hurt you that you do not walk out to meet. You will be the one thing in the world I never finish reading, and I find I do not mind.
>
> It is a good ending. I have read worse for better people.
>
> Answer the bearer. He will carry it.
>
> Kassian Vor-Aleth

**1. Refuse.**

You tell the envoy no. He nods, as if he had expected nothing else, and he had: it is the answer he was told he would carry back. 'As read,' he says, in a voice not quite his own, and goes. Under your arm the Register writes your refusal in your hand, and the envoy's two words in another.

*sets `deal_answered` (Eternal), `deal_refused` (Eternal); lore `the_offered_ending`.*

**2. Accept.**

You tell the envoy yes. He looks at the letter, and at the place where you are standing, and for the first time he seems unsure of something. Then he writes your answer down, folds it, seals it, and goes, carrying it the way a man carries a parcel nobody told him about.

*sets `deal_answered` (Eternal), `deal_accepted` (Eternal).*

**3. Not yet.**

You fold the letter into the Register. The envoy waits a long time, looking at nothing in particular. Then he bows to the party in general. 'At the new moon,' he says as he goes. 'I am to wait for an answer.'

#### The Envoy Returns

`chronicle_envoy_returns`

**When:** every new moon while the letter is unanswered (`deal_offered` without `deal_answered`), in any reading.

> At the new moon the envoy is back, exactly where the party has stopped, with his hands open.
>
> 'I am to wait for an answer,' he says, to the party in general. His eyes go along the faces, and pass over you.
>
> He waits. He is very good at it. He was told how long it would take, and he was told wrong, and he does not seem to mind.

**1. Refuse.**

You tell him no. 'As read,' he says, in a voice not quite his own, and goes. The Register writes it down: your refusal in your hand, his two words in another.

*sets `deal_answered` (Eternal), `deal_refused` (Eternal); lore `the_offered_ending`.*

**2. Accept.**

You tell him yes. He hesitates, for the first time, and then he writes it down, and folds it, and goes, carrying it as if it might be heavier than it looks.

*sets `deal_answered` (Eternal), `deal_accepted` (Eternal).*

**3. Not yet.**

He bows to the party and goes. He will be back at the next new moon. He has not been told anything else.

#### Returned Unopened

`chronicle_returned_unopened`

**When:** the first new moon after an acceptance. Once per save. Grants `not_the_answer_i_read`.

> At the new moon the envoy comes back with your answer.
>
> He has not opened it. Nobody has. It is folded exactly as he folded it, the seal unbroken, and tucked under the seal, where it will be the first thing you see, is a card in a small, upright, patient hand:
>
> Not the answer I read. Interesting.
>
> The envoy gives it to you, bows to the place beside you, and goes, and does not look back. Under your arm the Register copies the card into the minutes in his hand, and then sits with it for a while. It is the first time the minutes have shown him surprised.

**1. Keep the card.**

There was never a deal. You keep the card anyway. Of everything he has written, it is the only line he did not read first.

*lore `not_the_answer_i_read`.*

**Quest: The Offered Ending** (`q_the_offered_ending`, Eternal, Story; shown from `deal_offered`)

*Kassian Vor-Aleth has written to whoever stands in his margin. Stop bringing the pieces home, keep your door, live the same gentle year as many times as you like, and he will write around you. His envoy will carry your answer.*

1. Answer. (`deal_answered`). Once done it reads: *Answered.*

### II-4 The Erratum's Second Message

#### The Second Message

`chronicle_erratum_second`

**When:** the click on the Ceremony Hall that places the Moment Eternal, whichever angle it plays and whatever the part. Queued, so the angle shows first and this follows at the next quiet moment. Once per save. Grants `the_second_message`.

> When the glass lets you go, something happens in the hall that you have never felt in the Second before. The stillness takes a breath. It is the anchor, you understand: the piece it was made from is back where it was taken from, and everything the Second stands on has grown a little stronger, the way a floor does when someone sets a beam under it.
>
> Then a voice speaks from nowhere in particular, as it did once before, as if it had been left here for whoever would be standing where you stand.
>
> 'If you are hearing this, the second I spent has come back to where I took it. I am sorry it came back in pieces. I am sorry for most of what I did that night, and for what it has cost you, which I could not count, because I did not know who you would be.'
>
> 'The second I made was only ever wide enough for one. With this piece home it will hold one more. There is a room for them. I made it ready, in case.'
>
> 'Think before you ask anyone to stay in it. Whoever stays will remember every reading you lose, and will remember losing them with you. That is the cost. I know it better than anyone. I am the only one who remembers the reading I came from.'
>
> The voice does not speak again. You are sure, without knowing how, that it never will.

**1. 'Who are you?'**

Nothing answers, as nothing answered the first time. Under your arm the Register writes a heading in its own hand, considers it, and lets it stand: An Erratum. It is the word for the slip a printer tips into a book to correct it, and the Register seems to feel it is the right word for him.

*sets `erratum_second_heard` (Eternal); lore `the_second_message`.*

**2. Say nothing.**

The bell holds its note. Somewhere down the hill, at the end of the tutors' corridor, a door you have walked past a hundred times is standing open.

*sets `erratum_second_heard` (Eternal); lore `the_second_message`.*

### II-5 The Room That Holds One Chair

#### The Room That Holds One Chair

`chronicle_room_one_chair`

**When:** the first quiet campus moment after the Erratum's message is answered. Once per save; sets `remembrancers_hall_named`. Grants `the_remembrancers_hall`.

> The door is at the end of the tutors' corridor, where you have walked a hundred times and never seen a door. It is open.
>
> Inside is a tutor's office, small, with one window and one chair. The window looks out on the campus at its stillest: the bell's held note, the steam over the refectory, the dust standing in the light. There is a desk with nothing on it and a shelf with nothing on it. The chair stands in the middle of the floor, facing the door, the way a chair is set for someone who is expected.
>
> When you look at the desk again there is a card on it. It has been there all along, the way everything in this room has been there all along. The hand leans, and hurries, and goes back once to write a word again more carefully:
>
> For whoever stays.
>
> You sit down, because there is nowhere else to sit, and the room settles around you the way a house settles when someone sits down in it. It is not your chair. You can feel that it is not. It is waiting for someone else, and it will wait as long as you like.
>
> 'Be it recorded,' says the Register, and then, for once, waits to be told what.

**1. 'It is for someone to remember.'**

'Then it is a hall for a remembrancer,' says the Register, which likes a proper title, 'however small.' It writes at the head of a clean page, in your hand: The Remembrancer's Hall. Under it, in its own hand, smaller, it adds what the voice said, so that nobody can ever say they were not told: Whoever sits here will remember every reading you spend together, and all the ones where their friends forget them.

*sets `remembrancers_hall_named` (Eternal); lore `the_remembrancers_hall`.*

**2. 'It is for no one yet.'**

'A room still needs a name in the minutes,' says the Register. It writes at the head of a clean page: The Remembrancer's Hall. Under it, in its own hand, smaller, it adds what the voice said, so that nobody can ever say they were not told: Whoever sits here will remember every reading you spend together, and all the ones where their friends forget them. Then it leaves the rest of the page empty, for whoever comes.

*sets `remembrancers_hall_named` (Eternal); lore `the_remembrancers_hall`.*

### II-7 The Examiner, second report

#### A Second Report

`chronicle_examiner_report_2`

**When:** a click on the Ceremony Hall with nothing to place, once Part II is open and the first report given, when three or more pieces are home or after a second declaration. Once per save; every choice sets `examiner_report_2`. "Report the pieces" needs `angle_3_seen`; "Report your namings" needs the second declaration.

> The Examiner is where she always is, at the foot of the dais, caught in the nod that is for you. It is further along than it was. You are almost sure.
>
> You stand in your place on the examination floor, at the distance she likes, and find you have more to tell her than you did the first time. That is what a report is for.

**1. Report the pieces.**

You tell her about the glass: how each piece goes home into itself, and what the hall shows you from where it sat. You keep it brief, because she would. The Register writes 'Reported' a second time and underlines it twice. Her chin is lower than it was. You would swear to it now, before anyone.

*shown only with `angle_3_seen`; sets `examiner_report_2` (Eternal).*

**2. Report your namings.**

You tell her that you have been named twice now, in two different hands, and that the line that stopped is still stopped. She examined you first; she should know what you have been made since. The nod moves. Not much. Enough.

*shown only with `chronicle_second_declaration`; sets `examiner_report_2` (Eternal).*

**3. Stand in your place a while.**

You say nothing. The bell's note hangs overhead, and her nod hangs in front of you, a little lower than it was, and still not finished.

*sets `examiner_report_2` (Eternal).*

## Canon added

1. **The Register's second volume.** When the first fills, the Register divides into two, the old volume full and a new one clean, headed in its own hand: The Counter-Reading.
2. **The counter-lens** shows the sky he reads as script, line under line. Where you stand it bends around a blank no wider than a word, the lines around it struck through and rewritten until they are nearly black. He writes in the margin: "To whoever stands in my margin: you are welcome to it. It is the only room in the world I did not furnish." Under the last struck line, a note to himself: "Read around it."
3. **The Offered Ending** is a letter in his hand, carried by a Keeper envoy whose eyes pass over you. "Keep your door... and I will write around you." "I have read worse for better people." A refusal gets "As read." An acceptance comes back unopened at the next new moon with "Not the answer I read. Interesting.", the first time the minutes show him surprised. There was never a deal.
4. **The Erratum's second and last message** is a prepared echo set off by the Moment Eternal's return. The Second was only ever wide enough for one; with the piece home it holds one more; whoever stays will remember every reading you lose. He is the only one who remembers the reading he came from. The Register calls him an erratum.
5. **The Remembrancer's Hall** is a tutor's office at the end of the tutors' corridor, where no door was: one window, a bare desk and shelf, one chair facing the door. A card on the desk in the Erratum's hand: "For whoever stays." The Register writes the cost under its name.
6. **The Examiner's second report:** her chin lower than it was; you would swear to it now.

Canon sheet v1.8 records these as ruled.

## Appendix A: Beats

In evaluation order. Lines and groups are file-local, so these beats read only `chronicle_part_two.json`'s lines. The two hall beats run after Part I's angle 1 and before W4's angles in load order; the Erratum's message is queued, so the angle on the same click still shows first, and the reports wait for a click with nothing to place.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `ii0_part_two_counter` | `on_scene_ready` | (any); requires `chronicle_part_1`, `chronicle_counter_reading` | `chronicle_part_two` | Eternal, `chronicle_part_2` | group part_two |
| `ii0_part_two_unmaking` | `on_scene_ready` | (any); requires `chronicle_part_1`, `chronicle_sky_rereads` | `chronicle_part_two` | Eternal, `chronicle_part_2` | group part_two |
| `ii0_part_two_angle` | `on_scene_ready` | (any); requires `chronicle_part_1`, `angle_2_seen` | `chronicle_part_two` | Eternal, `chronicle_part_2` | group part_two |
| `ii0_part_two_seats` | `on_scene_ready` | answered_seats=5 or 6 or 7; requires `chronicle_part_1` | `chronicle_part_two` | Eternal, `chronicle_part_2` | group part_two |
| `ii1_counter_lens` | `on_scene_ready` | screen=campus; requires `chronicle_part_1`, `campus_observatory_complete` | `chronicle_counter_lens` | Eternal, `chronicle_counter_reading` | immediate |
| `ii2_deal_two_fallen` | `on_scene_ready` | screen=strategic, corrupted_seats=2 or 3 or 4 or 5 or 6 or 7; requires `chronicle_part_2` | `chronicle_offered_ending` | Eternal, `deal_offered` | group deal |
| `ii2_deal_late` | `on_scene_ready` | screen=strategic, lunations_left=0 or 1 or 2 or 3 or 4 or 5 or 6 or 7; requires `chronicle_part_2` | `chronicle_offered_ending` | Eternal, `deal_offered` | group deal |
| `ii2_envoy_returns` | `on_lunation_turn` | (any); requires `deal_offered`; not with `deal_answered` | `chronicle_envoy_returns` | Timeline, every time |  |
| `ii2_returned_unopened` | `on_lunation_turn` | (any); requires `deal_accepted` | `chronicle_returned_unopened` | Eternal, `deal_returned` |  |
| `ii4_second_message` | `on_hall` | pending=true, pending_fragment=moment; requires `chronicle_part_1` | `chronicle_erratum_second` | Eternal, `erratum_second_shown` |  |
| `ii5_the_room` | `on_scene_ready` | screen=campus; requires `erratum_second_heard` | `chronicle_room_one_chair` | Eternal, `remembrancers_hall_found` | immediate |
| `ii7_report_2_pieces` | `on_hall` | pending=false, placed=3 or 4 or 5 or 6; requires `chronicle_part_2`, `examiner_report_1` | `chronicle_examiner_report_2` | Eternal, `examiner_report_2_given` | group report_2; immediate |
| `ii7_report_2_namings` | `on_hall` | pending=false; requires `chronicle_part_2`, `examiner_report_1`, `chronicle_second_declaration` | `chronicle_examiner_report_2` | Eternal, `examiner_report_2_given` | group report_2; immediate |
| `ii7_second_declaration` | `on_declaration` | first=false | (flags only) | Eternal, `chronicle_second_declaration` |  |

## Appendix B: Tokens

None. Nothing in this part changes with the save, so no panel carries a token.

## Appendix C: Flags

| Flag | Layer | Set by | Read by |
|---|---|---|---|
| `chronicle_part_2` | Eternal | II-0 | Part III's gates; the Deal; report 2 |
| `chronicle_counter_reading` | Eternal | II-1 | II-0's first gate |
| `deal_offered` | Eternal | II-2 | The Offered Ending (quest); the envoy's return |
| `deal_answered` | Eternal | every Refuse and Accept | the quest; The Unfinished Sentence, "Answer him" |
| `deal_refused, deal_accepted` | Eternal | Refuse; Accept | the returned answer; the finale (W6) |
| `deal_returned` | Eternal | the returned answer | once |
| `erratum_second_shown` | Eternal | II-4 | once |
| `erratum_second_heard` | Eternal | the message's choices | II-5 |
| `remembrancers_hall_found` | Eternal | II-5 | once |
| `remembrancers_hall_named` | Eternal | the room's choices | the anchoring scene (quest spec 8.6) |
| `examiner_report_2_given` | Eternal | II-7 | once |
| `examiner_report_2` | Eternal | report 2's choices | Begin When the Bell Stills; report 3 |
| `chronicle_second_declaration` | Eternal | the second declaration | report 2 |

**Verified:** Every key matches its C# class on `main` (one proposed field, task 9's `doneText`); no id, title or quest collides with `main`, the prologue or any story package; every flag a beat, choice or quest waits on is produced; the copy rules hold; the Erratum's speech is within its 200 words; every Accept carries nothing but its flags; both reports wait for `pending=false` and cannot chain. `_build/simulate_p23.py` runs the reference scheduler over the shipped JSON of every story package: each part gate alone, the counter-lens before and after Part II, the Deal on both triggers with all three answers and the monthly return, every order of the six fragments with the Erratum's message queued behind its angle and both reports on quiet clicks, the fallen seat's gate, approach, hall and study by every route, one and two seats left, each traitor's ending opening on Part III, and the log's objectives.

**Not verified:** nothing has run in Godot; C1, C2 and the raise sites this part adds do not exist yet.

