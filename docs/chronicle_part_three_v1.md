# Part III: The Fallen Seat (chronicle v1)

**Status:** Ruled 2026-10-15 (PIII-1 to PIII-8, as recommended); drafted the same day. W3, task 11, for Part III: outline beats III-0 to III-5 (`docs/main_story_outline_v1.md` section 6) as engine data. III-3 is the seat packages' shadow endings, which wait for this part's flag. Checked against `main` at `ac7ad6d`, the prologue, Part I v1.0.4, Wenna's arc, the six seat arcs, W4 v1.0.1, Part II and the finale, and simulated with them. **v1.0.1 (2026-10-22, with the finale):** one choice in the study, "Stand where someone stood", no longer guesses a pronoun for the traitor: it is where they stood "to be shown the passage". Package `chronicle_part_three_v1_0_1.zip`. Re-checked 2026-10-22 with W7's point releases (W4 v1.0.2, Aurel's arc v1.0.1 and Cael's arc v1.0.1); the data is unchanged.

**Package:** `chronicle_part_three_v1_0_1.zip`: two data files, no patches. This doc and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/chronicle_part_two_v1.md` (the rest of task 11), `docs/canon_sheet_v1.md` (4.1 to 4.5, 6.2, 8.2), `docs/archmage_arcs_v1.md` (the shadow endings this part opens), `docs/archmage_arc_aurel_v1.md` (the three errors the study answers) and `docs/story_wiring_v1.md` (C1, C2 and the new hook `on_fallen_seat`).

## Summary

**The Last Pages.** The second volume is nearly full, and the one page the Register does not have is in his hand, at the other seat: the running world's university, where the ley lines cross, where you died.

**The Seat That Fell.** Until Part III the gate is shut. From Part III it stands open, and a hundred paces short of it is a stone the nearest town cut for the graduating class who died that afternoon, your name first, with a righted bowl under each name and rain in yours. Inside, the ceremony hall has no roof, the cradle holds nothing but rain, and you stand in the place where, in this hall, you died.

**The Study.** Up the stair behind the dais is his reading room, the room of the fourth angle. He is on the roof above it, reading, and he talks to the hole in the room where you stand: the only long speech he gives before the finale (548 words). The Seal was opened, not broken; it was starving the world's magic; he read every passage where it holds and they all end in a cold room with a lamp and no student; he chose the deaths and would again; the spell was for the sentence, not for her. "Come to the Convergence. You will have to open your door to fight me, and I will finally see what it looks like."

**One Seat Left,** when six seats are answered in a reading, and the Examiner's third report.

**The strongest case against this:** This is the motive reveal, and it is a speech: nine paragraphs of a man explaining himself to someone he cannot hear, at the end of a three-panel walk with no fight in it, in a game about fighting. The outline asked for a fight roster at the seat, and the Keepers stand aside instead. And Kassian is good at this: a player who has carried Wenna's number fifteen and the wild-talent farm child into this room may leave convinced, which is the Liberation risk the canon sheet exists to contain.

**The answer:**

1. The speech is the scene the outline names as the only long Kassian encounter, and its length is the point: he has never had anyone to explain it to, and he still does not, because nothing the player says reaches him. The walk is three short panels and every one of them is the player's own death seen from outside, which is what earns the speech.
2. The fight is missing because `main` cannot start one from a panel, and because the Keepers standing aside is what the fiction needs: he read the party coming and left the gate open for a guest who is late. The seat becomes ordinary hostile ground once the assault the generator's comment anticipates is wired.
3. The argument stays open by construction: he concedes the first of Aurel's three errors to your face, admits he has not read where the seep stops, says the deaths are a price he chose, and says he cannot read one of the dead. The Register writes his words in his hand and adds nothing (R21).

**Confidence:** high on canon fit and on the gates (the simulation opens Part III by each gate and walks the seat by every route); moderate on the study's length in play, and on the Keepers standing aside reading as intent rather than as a missing fight.

**Cost:** about 2,427 words: 7 panels (2,284), 6 lines (143).

**Needs:** C1, with one new hook (`on_fallen_seat`, raised where the Wizard's Party lands on the Convergence's tile) and the context argument `answered_seats`, and C2 for the third report. Install with Part II. No patches.

## Rulings

**Ruled 2026-10-15:** all eight, as recommended. They were accepted with the go-ahead for the finale, with no overrules.

**PIII-1. Part III opens on the first of three**

The fourth angle (`angle_4_seen`, W4), five seats answered in one reading, or the start of the third reading (`on_new_reading` with `previous=2`), as the outline has it. It sets `chronicle_part_3`, which every traitor's ending also waits for (T9-4). Part II's five-seat gate runs first on the same moment, so the parts open in order.

*Recommended:* yes. *Confidence:* high.

**PIII-2. The fallen seat is the Convergence's existing POI**

The generator already places Kassian's seat at the convergence kingdom's capital (`PoiKind.Convergence`, fog-gated, no staging), with a comment that the assault "will hook here". One new hook, `on_fallen_seat`, raised when the Wizard's Party lands on that tile (R4: inside The Convergence region). No new POI and no new region.

*Recommended:* yes. *Confidence:* moderate to high.

**PIII-3. No fight on the first visit**

The outline asked for a fight roster. A panel cannot start an ordinary fight on `main` (only a fragment guardian), and the Keepers standing aside is the scene: he has read the party coming and left the gate open for a guest who is late. Before Part III the gate is shut (a short panel, once per reading). Afterwards the seat is ordinary hostile ground, waiting for the assault wiring.

*Recommended:* yes. *Confidence:* moderate.

**PIII-4. The stone by the road**

Cut by the town at the foot of the hill, a hundred paces short of the gate: the names of the class who died that afternoon, yours first and a little deeper, and a righted wooden bowl under each name, the Fast's sign for the dead. There is rain in yours, and someone has been back to pull the weeds.

*Recommended:* yes. *Confidence:* moderate to high.

**PIII-5. The study: his voice from the roof**

His reading room, the room of the fourth angle, up the stair behind the dais that the students were never allowed to climb. He never comes down: his voice comes through the open shutters from the roof, reading the room, and he talks to the place where the passage bends (R11 holds). The one assumption he corrects is the spell's target: it was for the sentence, not for her. The Register closes on it: "The minutes are complete. Except for the ending."

*Recommended:* yes. *Confidence:* moderate to high.

**PIII-6. The argument stays open**

He concedes the first of Aurel's three errors (no reader inside the text, AU-2) and admits he has not read where the seep stops (the third); he does not mention the second, his rate. He read the dead by name and could not read one of them. He regrets the deaths, does not apologize, and would do it again. The Register writes his words in his hand and adds nothing (R21); nothing the player answers reaches him.

*Recommended:* yes. *Confidence:* high.

**PIII-7. Every seat answered**

The Register's warning comes at six answered seats, as the outline asks, or at seven if both land at once; it titles itself One Seat Left or Every Seat Answered. The seventh sets `chronicle_all_seats_once` for The Unfinished Sentence. "Answered" counts the way the Convergence gate does: allied, coerced, overthrown or corrupted (`CampaignState.AllArchmagiResolved`).

*Recommended:* yes. *Confidence:* high.

**PIII-8. The third report**

Part III open, the second report given, and the fallen seat walked or the fifth piece home, on a hall click with nothing to place. The nod is nearly finished; it completes at the Gathering (W6).

*Recommended:* yes. *Confidence:* high.

## How it plays

1. **Part III opens** at the first quiet moment after the fourth angle or a fifth seat answered, or at the start of the third reading: The Last Pages.
2. **Before Part III,** arriving at the fallen seat shows A Shut Gate, once per reading.
3. **From Part III,** every arrival shows The Seat That Fell until you go in. Going in plays The Hall Without a Roof at the next quiet moment. From the hall, the stair plays The Study at the moment after; leaving the hall instead puts The Study on your next arrival.
4. **The traitor's ending** (III-3, the seat packages) opens on Part III for a traitor already united or coerced, even before the fourth angle.
5. **Six seats answered** in one reading: One Seat Left. The seventh ticks the log.
6. **The third report:** a click on the hall with nothing to place, once the seat is walked or five pieces are home.

## What changed from the outline

- **III-0's third gate** is the first campus moment of the third reading (`previous=2`).
- **III-1 uses the Convergence's existing POI** and one new hook, with no fight (PIII-2, PIII-3); the shut gate before Part III is new.
- **III-1's two encounters** are the approach (with the stone) and the hall, as the outline has them, chained by quiet moments so each lands on its own.
- **III-2 can wait:** leave the hall without climbing and the study plays on your next arrival.
- **III-3 is the seat packages' own** (task 9); this part supplies the flag they wait for.
- **III-4 titles itself by the count,** and the seventh seat is recorded for the log.
- **III-5's trigger** (the outline gave none): the fallen seat walked, or the fifth piece home.

## The script

Each panel as it ships. Choices follow the panel; the italic line after a result lists what it does. `{tokens}` are filled before the panel shows (Appendix B).

### III-0 The part opens

#### The Last Pages

`chronicle_part_three`

**When:** the first quiet moment after the fourth angle or a fifth seat answered in one reading, or the first campus scene of the third reading. Once per save; sets `chronicle_part_3`.

> The second volume is filling faster than the first did, and the Register has noticed. It has begun, very slightly, to economize: a smaller hand, narrower margins, abbreviations it would once have considered beneath it.
>
> 'The minutes are nearly complete,' it says. It turns to the back of the volume and riffles the clean pages that are left, as if counting them, which it does not need to do. 'Nearly. There is one page the Register does not have. It knows where it is. It is in his hand.'
>
> It means the small, upright, patient hand.
>
> 'He keeps it at the seat,' says the Register. 'The other seat: the one in the running world, where the ley lines cross.' A pause. 'Where you died.'
>
> On a clean page, in its own hand, it writes a heading, and underlines it once: The Fallen Seat.

**Choice:** Turn to the last pages.

### III-1 The Seat That Fell

#### A Shut Gate

`chronicle_fallen_seat_shut`

**When:** the Wizard's Party arrives at the fallen seat before Part III opens. Once per reading.

> The road climbs to the seat of the university the way it always did, and the seat is at the top of it, the way it always was, except that it is not.
>
> This is the running world's. The weather has been at it since Commencement. The great roof of the ceremony hall is gone, and its walls stand open to the sky. Keepers walk the walls in sealed-sky blue, unhurried, the way people walk in a house that is theirs.
>
> The gate is shut. Not barred: shut, the way a book is shut. Nobody on the walls so much as looks down at the party.
>
> 'Be it recorded,' says the Register, 'that the gate was shut.' For the Register, it sounds almost relieved.

**1. Go back down the road.**

The Keepers on the walls watch the party all the way down, and never once look at you.

#### The Seat That Fell

`chronicle_seat_that_fell`

**When:** every arrival at the fallen seat from Part III on, until the hall is walked. "Go in" and "Kneel" set `fallen_seat_gone_in`; "Kneel" grants `the_class_stone`.

> The road climbs to the fallen seat, and a hundred paces short of the gate, beside the road where the families used to wait for the students to come down, someone has set up a stone.
>
> It is not the Academy's work, or the Keepers'. It is rougher than that, cut by people who were not masons and did it anyway. Their own names are cut small along the base, the way people sign a letter: the town at the foot of the hill. Above them are the names of the graduating class who died in the hall that afternoon.
>
> Yours is the first, because the Provost called you first, and it is cut a little deeper than the rest: {wizard_name}.
>
> Along the foot of the stone stands a row of small wooden bowls, one under each name, every one of them turned right way up, the way the Fast turns a bowl for the dead. There is rain in yours.
>
> Beyond the stone the gate stands open. Nobody opened it while you watched. It is simply open, both leaves back against the walls, the way a door is left open for a guest who is late. Keepers stand along the walls and down both sides of the road in, in sealed-sky blue, in rows. They are not on guard. They are waiting, the way a sentence waits before its verb. Their eyes go over the party one face at a time and slide off the place where you are standing, as if it were the space between two words.

**1. Go in.**

You go in under the arch, and the Keepers let you, every one of them, the way a page lets a reader in.

*sets `fallen_seat_gone_in`.*

**2. Kneel by your bowl.**

You kneel by the stone and look at the rain in your bowl for a while. Somebody in the town at the foot of the hill turned it up for you, and has been back since to pull the weeds. You leave it as it is. Then you get up and go in under the arch.

*sets `fallen_seat_gone_in`; lore `the_class_stone`.*

**3. Not today.**

You go back down the road. Behind you the gate stays open. It will be open when you come back; you are sure of that, and you do not like being sure of it.

#### The Hall Without a Roof

`chronicle_hall_without_a_roof`

**When:** the next quiet moment on the strategic view after going in. Once per save. Either choice sets `fallen_seat_walked` (The Unfinished Sentence, "Walk the fallen seat") and grants `the_fallen_seat`; the stair also sets `fallen_seat_study_next`.

> The ceremony hall has no roof. The rain has had the rows for a long time now, and grass has come up between the stones of the examination floor, and at the far end the dais stands under the open sky like a table nobody has cleared.
>
> Nothing in here is still. That is the first thing, and the worst. You have lived a long time in a hall where nothing moves, and this one is all movement: wind in the grass, a bird going over, water running in a thin line down the steps of the dais. In this hall the afternoon finished.
>
> The cradle on the dais is empty. The six lights went out of it in the running world and came down in six kingdoms, and the cradle holds nothing now but rain.
>
> There is the lectern, where the Provost stood. There is the place in front of it, between the lectern and the dais.
>
> You stand in it.
>
> This is where you stood at Commencement, and in this hall it is where you died. Nobody in the running world knows you came back from here. Nobody in it knows you were ever anywhere else. The Keepers in the doorway watch the party, and the rain comes down through the roof that is not there, and falls on you the way it falls on everything.
>
> Under your arm the Register opens to a clean page and does not write on it.

**1. Climb the stair behind the dais.**

There is a stair behind the dais that the students were never allowed to climb. The Keepers do not stop you. At the top of it is a door, and the door is open, like the gate.

*sets `fallen_seat_study_next`, `fallen_seat_walked` (Eternal); lore `the_fallen_seat`.*

**2. Leave the hall.**

You go back out between the rows, and the Keepers watch the party go. The stair behind the dais will be there.

*sets `fallen_seat_walked` (Eternal); lore `the_fallen_seat`.*

### III-2 The Study

#### The Study

`chronicle_the_study`

**When:** the next quiet moment after taking the stair, or the next arrival at the seat after leaving the hall. Once per save. Every choice sets `kassian_study_heard`, which the Reckoning's variant lines read (W6), and grants `the_study`.

> {study_way_in}
>
> Beyond it is a high room with the shutters open on the sky. There is a table, and a chair at it, and a lamp on the table that nobody has lit, because there is no need: the sky gives light enough to read by. There are no books. Across the table from the chair, the dust on the floorboards keeps the shape of two feet, where someone once stood for a long time and nobody has stood since.
>
> The chair is empty. But somebody is reading. You can hear it, the way you hear someone turning pages in the next room, and then a voice comes down through the open shutters from the roof above, unhurried, a little tired, as if reading aloud.
>
> 'Good evening, whoever stands in my margin,' says Kassian Vor-Aleth. 'You are in my reading room. I know because the room has a hole in it. I have read this room every evening since the opening, and tonight there is a place by the table where the passage goes around something, the way water goes around a stone.'
>
> 'I have never had anyone to explain this to. The people who work for me do not need it explained; they have read it. The people who oppose me do not want it explained; they want me to be wrong. You are neither, as far as I can tell, because I cannot tell anything about you at all. So I am going to tell you, and you may do with it whatever you like.'
>
> 'I did not break the Seal. I opened it. The Seal does not only keep the Void out. It keeps magic in, and the world behind it has been going hungry since the Collapse. Every generation, fewer people can learn to cast at all. The schools are how a hungry world rations what is left. The Fast calls it holiness. Wenna Aldric calls it a curriculum problem. I call it a tourniquet. A tourniquet saves the limb for an hour. Leave it on for three hundred years and you have saved nothing but the knot.'
>
> 'I have read every passage where the Seal holds. They all end in the same room: a cold room, a few lifetimes from now, with an old wizard in it and a lamp, and no student to hand the lamp to. I have read that room so often I could draw it for you.'
>
> 'In the passage where it opens, many people die. I have read how many. I have read their names. One of them I have never been able to read. Things come through the seep, and nobody has read where the seep stops; I have not read that far. And magic lives. Children in farm villages light candles they were never taught to light. The schools fill. The lamp is handed on.'
>
> 'I chose the deaths. I want you to have that exactly. I did not stumble into them, and I am not going to tell you I am sorry. I regret every one of them. I would do it again.'
>
> 'You think the spell was for her. It was not. I have nothing against Wenna Aldric; I have read her, and I like her. It was for the sentence. If nobody is named, the schools stop renewing themselves, and the old order ends with the Seal, instead of going on rationing a world that no longer needs it. I needed one sentence not to finish. It did not finish. I had not read that it would stop on someone.'
>
> 'I did not allow for a reader inside the text. Aurel Pendry has found that error, among others; I have read his pages. He is right about that one. I am allowing for you now.'
>
> A pause, the length of a page being turned.
>
> 'Come to the Convergence. You will have to open your door to fight me, and I will finally see what it looks like.'
>
> Under your arm the Register has been writing all this time, in his hand, every word. When the voice stops, it closes on the page. 'The minutes are complete,' it says, very quietly. 'Except for the ending.'

**1. Answer him.**

You answer him. You take your time; there is no hurry in this room. When you finish, nothing comes down through the shutters. He did not hear you. He could not have: there was nothing in the room for him to hear. The Register has every word of it, in your hand.

*sets `kassian_study_heard` (Eternal); lore `the_study`.*

**2. Stand where someone stood.**

It is where {traitor_short} stood, the night before Commencement, to be shown the passage. You stand in it, and the voice above the shutters does not notice, because there is nothing there for it to notice.

*sets `kassian_study_heard` (Eternal); lore `the_study`.*

**3. Leave him to his reading.**

You go back down the stair, and through the hall without a roof, and out under the open gate, and the Keepers watch the party go. Above the seat a man is reading the evening, and somewhere in it, wherever you are, there is still a hole he cannot fill.

*sets `kassian_study_heard` (Eternal); lore `the_study`.*

**The way in (`{study_way_in}`), by the beat that shows it**

- *route=hall:* The stair goes up inside the wall, and turns, and turns again. It is evening by the time it comes out at a door, standing open.
- *route=gate:* The gate is open again, and the Keepers let the party through. You cross the hall without a roof to the stair behind the dais and climb it, and it is evening by the time you reach the door at the top, standing open.

### III-4 Every Seat Answered

#### {seats_title}

`chronicle_one_seat_left`

**When:** the first quiet moment with six or seven seats answered in one reading, once Part III is open. Once per save. A separate beat sets `chronicle_all_seats_once` at seven.

> {seats_answered}
>
> It turns back through the volume to its list of the seats and runs its ribbon down the names, one at a time: allied, bought, emptied, lost.
>
> 'When every seat in one reading is answered,' it says, 'that reading's Conjunction is not a Conjunction. It is the Convergence. The Anchorhold opens its door once, and he comes through it. Whatever you want standing beside you on the dais when he does, you will have to win in this reading. Not the last one. Not the next. This one.'
>
> A pause.
>
> 'The Register would like it minuted that it has never kept the minutes of an ending. It will... do its best.'

**1. 'Then this one.'**

The Register writes it down in your hand, and underlines it, and is quiet for a long time.

**2. Say nothing.**

You say nothing. The Register turns to a clean page and writes a heading on it, very small, as if it might still be taken back: The Convergence.

**The title (`{seats_title}`)**

- *answered_seats=6:* One Seat Left
- *answered_seats=7:* Every Seat Answered

**The first paragraph (`{seats_answered}`)**

- *answered_seats=6:* 'Be it recorded,' says the Register, very formally, as if it has been waiting a long time to say it, 'that six of the seven seats are answered in this reading. One is left.'
- *answered_seats=7:* 'Be it recorded,' says the Register, very formally, as if it has been waiting a long time to say it, 'that all seven seats are answered in this reading.'

### III-5 The Examiner, third report

#### A Third Report

`chronicle_examiner_report_3`

**When:** a click on the Ceremony Hall with nothing to place, once Part III is open and the second report given, when the fallen seat is walked or five or more pieces are home. Once per save; every choice sets `examiner_report_3`.

> The nod is nearly finished. You can see it from the doors now: her chin a hair from the end of its travel, the approval so nearly given that the hall seems to lean toward it.
>
> You take your place on the examination floor for the third time, at the distance she likes, and you report.

**1. Report the fallen seat.**

You tell her that you stood in the hall where you died, in the running world, under no roof, in the rain, and that someone had cut your name in a stone by the road. She does not move. But the nod is so nearly finished now that you could not fit a sheet of paper under her chin.

*shown only with `fallen_seat_walked`; sets `examiner_report_3` (Eternal).*

**2. Report the pieces.**

You tell her what the glass has shown you: the hand at the ward-stone, the face on the ridge, the night before, the man who wrote the Second into the stone under the dais. You keep it brief. You know by now how she likes it. The Register writes 'Reported' a third time and does not underline it at all, as if it had stopped needing to.

*shown only with `angle_5_seen`; sets `examiner_report_3` (Eternal).*

**3. Stand in your place a while.**

You say nothing at all. Her nod hangs in front of you, nearly done. One more thing, you think, and she will have to finish it, and then she will have to say what she thinks.

*sets `examiner_report_3` (Eternal).*

## Canon added

1. **The Last Pages.** The second volume nearly full; the one page the Register lacks is in his hand, at the other seat, where the ley lines cross, where you died. Its heading: The Fallen Seat.
2. **The fallen seat** is the convergence kingdom's capital, Kassian's seat: the ceremony hall's roof gone, Keepers on the walls in sealed-sky blue. The gate is shut, the way a book is shut, until Part III; then it stands open, both leaves back, for a guest who is late.
3. **The stone by the road,** a hundred paces short of the gate, cut by the town at the foot of the hill: the class who died that afternoon, your name first and a little deeper; a righted wooden bowl under each name, rain in yours; someone comes back to pull the weeds.
4. **The hall without a roof:** grass between the stones of the examination floor, the cradle empty but for rain, nothing still. In this hall the afternoon finished.
5. **The study** is up the stair behind the dais that the students were never allowed to climb: the high room of the fourth angle, shutters open on the sky, the lamp unlit, no books, and the dust across the table keeping the shape of the traitor's feet. He reads on the roof above it every evening since the opening.
6. **What he says, in his own words:** he opened the Seal; it holds magic in, and the world has been hungry since the Collapse; the schools are rationing; a tourniquet left on three hundred years; every passage where it holds ends in a cold room with a lamp and no student; he read the dead by name and cannot read one of them; nobody has read where the seep stops; he chose the deaths, regrets each, and would do it again; the spell was for the sentence, not for her; Aurel Pendry is right about the reader inside the text. "Come to the Convergence."
7. **The Register's warning at six seats:** the Conjunction becomes the Convergence; whatever you want standing beside you on the dais must be won in this reading.
8. **The third report:** the nod nearly finished. It completes at the Gathering.

Canon sheet v1.8 records these as ruled.

## Appendix A: Beats

In evaluation order. Lines and groups are file-local, so these beats read only `chronicle_part_three.json`'s lines. The third report runs after Part II's hall beats and before W4's angles, and waits, like the second, for a click with nothing to place.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `iii0_part_three_angle` | `on_scene_ready` | (any); requires `chronicle_part_2`, `angle_4_seen` | `chronicle_part_three` | Eternal, `chronicle_part_3` | group part_three |
| `iii0_part_three_seats` | `on_scene_ready` | answered_seats=5 or 6 or 7; requires `chronicle_part_2` | `chronicle_part_three` | Eternal, `chronicle_part_3` | group part_three |
| `iii0_part_three_reading` | `on_new_reading` | previous=2; requires `chronicle_part_2` | `chronicle_part_three` | Eternal, `chronicle_part_3` |  |
| `iii1_gate_shut` | `on_fallen_seat` | (any); requires `chronicle_part_1`; not with `chronicle_part_3` | `chronicle_fallen_seat_shut` | Timeline, `fallen_seat_gate_seen` | immediate |
| `iii1_seat_that_fell` | `on_fallen_seat` | (any); requires `chronicle_part_3`; not with `fallen_seat_walked` | `chronicle_seat_that_fell` | Timeline, every time | immediate |
| `iii1_hall_without_a_roof` | `on_scene_ready` | screen=strategic; requires `fallen_seat_gone_in` | `chronicle_hall_without_a_roof` | Eternal, `fallen_seat_hall_shown` | immediate |
| `iii2_the_study` | `on_scene_ready` | screen=strategic; requires `fallen_seat_study_next` | `chronicle_the_study` | Eternal, `kassian_study_shown` | immediate |
| `iii2_the_study_again` | `on_fallen_seat` | (any); requires `fallen_seat_walked` | `chronicle_the_study` | Eternal, `kassian_study_shown` | immediate |
| `iii4_one_seat_left` | `on_scene_ready` | answered_seats=6 or 7; requires `chronicle_part_3` | `chronicle_one_seat_left` | Eternal, `chronicle_one_seat_left` |  |
| `iii4_every_seat` | `on_scene_ready` | answered_seats=7; requires `chronicle_part_3` | (flags only) | Eternal, `chronicle_all_seats_once` |  |
| `iii5_report_3_seat` | `on_hall` | pending=false; requires `chronicle_part_3`, `examiner_report_2`, `fallen_seat_walked` | `chronicle_examiner_report_3` | Eternal, `examiner_report_3_given` | group report_3; immediate |
| `iii5_report_3_pieces` | `on_hall` | pending=false, placed=5 or 6; requires `chronicle_part_3`, `examiner_report_2` | `chronicle_examiner_report_3` | Eternal, `examiner_report_3_given` | group report_3; immediate |

## Appendix B: Tokens

| Token | Kind | Source | Fallback |
|---|---|---|---|
| `{wizard_name}` | global | GuildSaveData.WizardName | the candidate |
| `{traitor_short}` | global | callName of the pinned co-conspirator (C3) | the traitor |
| `{study_way_in}` | line | lines key `study_way_in`, matched on route (the beat's own) | the key's fallback line, if it has one |
| `{seats_title}` | line | lines key `seats_title`, matched on answered_seats | the key's fallback line, if it has one |
| `{seats_answered}` | line | lines key `seats_answered`, matched on answered_seats | the key's fallback line, if it has one |

## Appendix C: Flags

| Flag | Layer | Set by | Read by |
|---|---|---|---|
| `chronicle_part_3` | Eternal | III-0 | the shadow endings (T9-4); every Part III beat |
| `fallen_seat_gate_seen` | Timeline | the shut gate | once per reading |
| `fallen_seat_gone_in` | Timeline | the approach's way in | the hall |
| `fallen_seat_hall_shown` | Eternal | the hall | once |
| `fallen_seat_walked` | Eternal | the hall's choices | The Unfinished Sentence; report 3; the study on a later visit |
| `fallen_seat_study_next` | Timeline | the hall's stair | the study |
| `kassian_study_shown` | Eternal | the study | once |
| `kassian_study_heard` | Eternal | the study's choices | the Reckoning (W6) |
| `chronicle_one_seat_left` | Eternal | III-4 | once |
| `chronicle_all_seats_once` | Eternal | the seventh seat | The Unfinished Sentence |
| `examiner_report_3_given` | Eternal | III-5 | once |
| `examiner_report_3` | Eternal | report 3's choices | Begin When the Bell Stills; the Gathering (W6) |

**Verified:** Every key matches its C# class on `main`; no id, title or quest collides with `main`, the prologue or any story package; every flag a beat, choice or quest waits on is produced; the copy rules hold; the study keeps its closing line, "opened" for "broken" and the instruction's words, and never says "Sundering"; every traitor's ending has a Part III gate; The Unfinished Sentence's objectives for Parts II and III are produced. `_build/simulate_p23.py` (Part II's doc lists what it plays) passes.

**Not verified:** nothing has run in Godot; C1, C2 and the raise sites this part adds do not exist yet.

