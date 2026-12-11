# The Angles and the Warden (W4 v1)

**Status:** Ruled 2026-10-15 (W4-1 to W4-16, as recommended); drafted the same day. W4, task 10: the Ceremony Hall's angles 2 to 6 and the Warden arc with the seventh angle, plus the fragments' recover lines. Checked against `main` at `ac7ad6d`, the prologue, Part I v1.0.4, Wenna's arc and all six seat arcs, and simulated with them; Parts II and III (task 11) and the finale are built and simulated on top of it. **v1.0.1 (2026-10-22, with the finale):** two panels stop guessing a pronoun for the traitor. In the fourth angle Kassian turns the page "toward {traitor_short}" and does not ask {traitor_short} to believe him; in the sixth you feel "a pulse" through the palm. **v1.0.2 (2026-10-22, with W7):** the second angle no longer says the gatehouse wards are still breaking, which stops being true once Raise the Threshold Wards is done; its closing line and its first choice now hold either way. Package `chronicle_angles_v1_0_2.zip`.

**Package:** `chronicle_angles_v1_0_2.zip`: three data files and one patch. It ships with Part I v1.0.3 or later (the hall yields to the angles; v1.0.4 now) and Bram v1.0.1 (one sentence). This doc and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/chronicle_part_one_v1.md` (angle 1 and the six frames), `docs/archmage_arcs_v1.md` (the shadow arcs angle 4 must match), `docs/canon_sheet_v1.md` (3.3, 3.6, 6.5, 8.1, 8.3), `docs/convergence_finale_spec_v1.md` 6.3 (the Warden's boon) and `docs/story_wiring_v1.md` (C1, C2, and the pool field).

## Summary

**Five angles.** Each fragment you bring home after the first plays the next angle in the Ceremony Hall, told through that fragment's frame. The glass reaches past the hall through something it touched: the wards cut to it, its east windows, the traitor's palm, the stone under its cradle, and finally the instant itself.

**2, The Hand:** that morning, alone at the ward-stone in the gatehouse, the traitor reverses the sigils in their own school's hand. **3, The Window:** Kassian on the ridge, reading; the glass sees his face once, and he closes his eyes when he says "Now." **4, The Reading:** the night before, in his reading room, the passage and the instruction, and what this save's traitor saw in it, word for word with their shadow ending. **5, The Margin:** weeks earlier, a man with his face and a different hand writes the Second into the foundation stone and leaves the name blank. **6, The Rushed Hand:** the instant, from behind the palm on the glass; Wenna sees the spell leave the hand, looks at you, and does not change her voice.

**The Warden arc.** Three encounters in The Convergence region's pool, so they fire as soon as the patch is in. The land shows the Witness walking down the road before the wards broke, and stopping for one breath when they did. At the bottom of the road is the ring of stones where the Druids stood when the six were forged, and stayed. At the end the land writes one line in the Register's margin: "At the end, the land will hold."

**The strongest case against this:** The angles are five more visions of the same minute, and every one opens the same way: carry a piece up the dais, the glass takes it, a frame paragraph. And the Warden arc ships in the oldest format in the game: static text, no tokens, a random pool, and stages that can come round again in a later reading.

**The answer:**

1. Only angle 6 is the minute. The others are a gray gatehouse at dawn, a ridge in the afternoon, a high room the night before and an empty hall weeks earlier. Each intro is one sentence, the frame changes with the fragment, and each angle answers one question the player has carried since the prologue: who opened the wards, who said when, why, how the Second was made, and whether the Provost saw it coming.
2. The fragment-arc format is what the convergence spec asks for (6.3) and the only format that fires without C1. The text stands without tokens, a replay sets the same flags, and the proposed `excludedFlag` (one field, one check) ends replays when it lands.

**Confidence:** high on canon fit, and on angle 4 matching the shadow arcs (the build checks the shared phrases against each seat's shipped JSON); moderate on how five angles read back to back, and on the Warden arc's pacing in a random pool.

**Cost:** about 5,107 words: 5 angle panels (2,013), 30 lines (1,350, of which the six frames and names are Part I's), the Warden arc and the recover lines (1,565) and two quests (179).

**Needs:** C1 and C2 for the angles (the hall landmark and its `on_hall` raise), with Part I v1.0.3 in place. The Warden arc and the recover lines need nothing: they fire from the pools once the patch is applied. The proposed `excludedFlag` is optional.

## Rulings

**Ruled 2026-10-15:** all sixteen, as recommended. They were accepted with the go-ahead for task 11, with no overrules.

**W4-1. Angles 2 to 6 play on the click that places a fragment**

Whichever fragment you bring, the next angle plays (R9), told through that fragment's frame. One click places one fragment; if several wait, the next click places the next.

*Recommended:* yes. *Confidence:* high.

**W4-2. How the glass knows**

Each angle reaches past the hall through something the sphere touched: the wards cut to it (2), its east windows (3), the traitor's palm on the glass (4), the stone under its cradle (5) and the instant itself (6). The outline's "in a traitor's memory" for angle 4 becomes literal: the palm carried the night before.

*Recommended:* yes. *Confidence:* moderate to high.

**W4-3. The ward-stone, in the traitor's own school**

Angle 2 shows the morning's work in the traitor's school, so the gatehouse's reversed sigils (compendium 1.6) are that school's signature: Aurel revises them, Joren lets the weather in, Cael unnames them, Ondria closes the ward like a dead man's eyes, Bram strips it down and builds it to fail.

*Recommended:* yes. *Confidence:* moderate.

**W4-4. Kassian's face, once**

Angle 3 lets the glass see his face for one moment, at "Now.", and he closes his eyes as he says it: regret without apology. Angle 5 needs the face to be known. He never comes in; a vision is not a meeting (R11 holds).

*Recommended:* yes. *Confidence:* moderate.

**W4-5. Angle 4 is the shadow arcs' night**

The night before, in Kassian's reading room at the seat (Aurel's shadow ending names the room), by sky light. The passage, then what this save's traitor saw in it and answered, word for word with their shadow ending, then the instruction verbatim (T9-5). The Register has no minutes of it.

*Recommended:* yes. *Confidence:* high.

**W4-6. The Erratum leaves the name blank**

Angle 5: weeks earlier he writes the Second into the foundation stone, fastened to the naming, and leaves the name blank because he does not know whose it will be. He takes the power of one of the sphere's six lights (the Moment Eternal, unnamed) and writes "I am sorry" in the stone's margin. He does not speak (R8: twice only). His hand has the same letters as Kassian's, leaning and hurried.

*Recommended:* yes. *Confidence:* moderate.

**W4-7. Angle 6: the Provost's look**

Her eyes go from the hand to you to the Register, and her voice does not change (R27). The line is drafted in a hurry and aimed past you; you stand in it because you put yourself there (prologue P3). After the sixth the Register points at the side door, which is where the seventh angle starts.

*Recommended:* yes. *Confidence:* high.

**W4-8. The hall yields to the angles**

A new beat field, `fallback`: the beat shows only when nothing else on that raise does. Part I v1.0.3 makes its first report and its resting panel fallbacks, so a fragment always plays its angle first, and with nothing to place the report still comes before the rest. The Binding Thread's frame drops "that morning" so it reads true for the night before and the weeks before.

*Recommended:* yes. *Confidence:* high.

**W4-9. The Warden arc ships in the fragment-arc format**

Three encounters in The Convergence region's pool, chained by Eternal flags, so it fires today with no wiring. Open to every school; a Druid (the school played this reading, the fragment arcs' own gate) gets the aligned path, which costs nothing and teaches Wildsense. Anyone else gives something for nothing at the ring, gold or a night, which Hess's audit counts.

*Recommended:* yes. *Confidence:* moderate.

**W4-10. The seventh angle: one breath**

The land shows the Witness stop at the bend when the wards break, for one breath, deciding, and then walk on. Her ninth ending is the nearest she has come to deciding anything.

*Recommended:* yes. *Confidence:* moderate.

**W4-11. The ring of stones is a watch**

Where the Druids stood when the six were forged, and stayed: no names, one empty place. Not a door and not a relic. It answers the Fast's open question about the seventh school: it refused nothing; it gave itself.

*Recommended:* yes. *Confidence:* moderate.

**W4-12. Its own line, and the boon's name**

The third beat's line is the land's, written in the Register's margin: "At the end, the land will hold." The copy rules forbid "communion", so the boon's display name becomes the Warden's Watch; the flag stays `warden_communion_earned`. The beat ends on the waking wild (the canon sheet's expansion seam).

*Recommended:* yes. *Confidence:* moderate.

**W4-13. excludedFlag on pool encounters**

Proposed: one field on `NarrativeEncounterData` and one check in `PickRandom`, so a finished stage stops appearing. Until it lands a stage can come round again in a later reading; its choices set the same flags, so a replay is harmless.

*Recommended:* yes. *Confidence:* moderate.

**W4-14. The fragments come home**

The six recover beats lose their hard-coded counts ("Three remain", wrong in any other order) and gain a line about the hall. Effects unchanged; the build checks it.

*Recommended:* yes. *Confidence:* high.

**W4-15. Bram's raised hand**

Bram v1.0.1: in his shadow endings the frozen Bram's other hand is raised toward the lectern, as the prologue and angle 6 have it, not in a pocket.

*Recommended:* yes. *Confidence:* high.

**W4-16. Two quests**

"The Six Angles", the log counter the outline asks for (each objective renames itself to its angle once seen), and "The Land Counts Seven" for the Warden arc.

*Recommended:* yes. *Confidence:* moderate to high.

## How it plays

1. **Angle 1** (Part I): the first fragment brought home.
2. **Angles 2 to 6:** each later click on the hall with a fragment waiting plays the next one: The Hand, The Window, The Reading, The Margin, The Rushed Hand. One click, one fragment.
3. **Nothing waiting:** the first report once (Part I), otherwise the hall at rest.
4. **The Warden arc,** in The Convergence region, from the start: The Road Down, then The Ring of Stones, then The Land Will Hold, each once the last is done. Fires from the pool today.
5. **The log:** The Six Angles appears with angle 1; The Land Counts Seven with the road.

## The script

Each panel as it ships. `{tokens}` are filled before the panel shows (Appendix B); `{fragment_frame}` is the frame paragraph of whichever fragment was brought (Appendix C, Part I's text).

### The angles

#### The Second Angle: The Hand

`chronicle_angle_2`

**When:** a click on the hall with a fragment waiting and one placed. `{hand_work}` (below) is the traitor's hand at the ward-stone, keyed on `traitor`. Grants `the_hand`.

> You bring {fragment_name} up onto the dais. It is in the sphere already, as the first one was, a finger's width from its neighbors, and the one you carried goes into it the way a reflection goes into a mirror.
>
> {fragment_frame}
>
> This time the glass does not look out at the hall. It looks down its own wards.
>
> They were cut to the sphere, every one of them, the way a bell rope is tied to a bell, and when anything touched them the sphere felt it. That morning, early, before the families came, something touched the oldest of them: the ward-stone in the gatehouse arch, where every ward in the seat is knotted together.
>
> The gatehouse is gray and empty, and the dew is still on the steps. At the ward-stone, alone, with one hand flat on it the way that hand will rest on the cradle in the afternoon, stands {traitor_full}.
>
> {hand_work}
>
> It takes a long time. When it is done the wards look exactly as they did, and they will hold exactly as they did, until someone says a word. Then they will open inward, all at once, from the inside.
>
> The hand comes away from the stone. It is not shaking. It had all night to stop shaking.
>
> The glass lets you go. Out at the gatehouse the arch stands where it always has, and now you know whose hand turned its sigils.

**1. Go out to the gatehouse.**

You stand under the arch for a long time. Read in reverse, the breaking always made sense. Under your arm the Register writes down whose hand turned the sigils, and underlines it, once.

*lore `the_hand`.*

**2. Stay with the glass.**

You stay on the dais until the piece you brought is warm under your hand. It was planned. You knew that. It is a different thing to have watched it planned.

*lore `the_hand`.*

**The hand at the ward-stone (`{hand_work}`)**

- *Aurel:* Aurel Pendry does not break the sigils. He revises them. He takes them one at a time, in order, and reverses each with a single stroke, the way he would correct a student's proof, and after every stroke he stops and checks his work. A second voice, his own, half a breath behind, reads each correction back to him. It finds no errors.
- *Joren:* Joren Kall lays his palm on the stone and lets the weather in. Frost runs into the sigil cuts and splits them, then rain, then a hot dry wind that turns every line back on itself. All the while the storm talks through him in a low voice that is not his, and he does not tell it to be quiet.
- *Cael:* Cael Morn reads the ward first, all seven layers of it. Then they take it apart in the same order, naming each layer as they lift it and setting the name down somewhere else, so that the ward still looks whole and holds nothing. It is the most beautiful working you have ever seen. It is architectural.
- *Ondria:* Ondria Vell talks to the ward the way she talks to a regular at closing time. She tells it that it has done its work, that it can rest now, that nobody will blame it. She closes it the way you close the eyes of the dead, one sigil at a time, gently, and each one goes cold and turns over under her hand. Her face is wet. Her hand is perfectly steady.
- *Bram:* Bram Korro takes a roll of fine tools out of his coat and strips the ward down the way he would strip down a machine of his own: every sigil a part, every part laid out on a cloth in order. He reverses the last pin, puts the whole thing back together exactly as it was, and checks it twice. It is perfect. It is the first thing he has ever built to fail.
- *No traitor pinned yet (fallback):* The hand moves over the sigils one at a time, and each one turns over under it, quietly, and stays turned. Whoever it is knows exactly what they are doing.

#### The Third Angle: The Window

`chronicle_angle_3`

**When:** the same, with two placed. Grants `the_window`.

> The glass takes {fragment_name} home, and this time it turns your eyes toward the east windows.
>
> {fragment_frame}
>
> The windows stand open for the heat. Past them, beyond the roofs of the seat, a ridge runs along the sky, and on the ridge there are people standing in rows, in a blue so dark it is nearly the sky's own: the Keepers, a long way off, perfectly still, the way a sentence is still before its verb.
>
> In front of them a man stands a little apart, with his face turned up.
>
> He is reading. He has no book. He reads the sky the way other people read a page held close, his lips moving a little, and now and then he tilts his head as if a line has surprised him, and then, on reflection, has not.
>
> Below him, in the hall, the Provost is calling the first name of the afternoon. You can hear it from here, faintly. It is yours.
>
> The man on the ridge lowers his eyes from the sky to the hall, and for one moment the glass sees his face: an ordinary face, patient, a little tired, the face of someone who has read to the end of a thing and is sorry about the end and is going to let it happen anyway.
>
> He closes his eyes.
>
> 'Now,' says Kassian Vor-Aleth.
>
> He does not come down. The Keepers go past him, down the slope toward the gate, and he stays where he is, on the ridge, outside. Then he opens his eyes and goes back to reading.

**1. Look at his face until the glass lets go.**

It lets go, in the end, and you will know the face again. Under your arm the Register writes one word in a small, upright, patient hand: 'Now.' Then, in its own: 'Be it recorded that he did not come in.'

*lore `the_window`.*

**2. Look at the gate.**

The Keepers are already at it, and the wards open inward for them as if they were expected, which they were. Behind you, in the hall, the Provost does not stop speaking.

*lore `the_window`.*

#### The Fourth Angle: The Reading

`chronicle_angle_4`

**When:** the same, with three placed. `{reading_seen}` and `{reading_answer}` are keyed on `traitor`, and each repeats its shadow ending (below). Sets `angle_4_seen`, which the shadow endings wait for. Grants `the_reading`.

> You bring {fragment_name} home, and this time the glass does not look anywhere at all. It remembers a hand.
>
> {fragment_frame}
>
> In the afternoon a palm lay flat on the cradle, waiting, and then flat on the glass itself as it broke, and the glass took everything that hand was holding. Most of it was the hall. Some of it was the night before.
>
> It is late, and it is not the hall. It is a high room in the seat with the shutters open on the sky, and a lamp on the table that nobody has lit, because there is no need: the sky gives light enough to read by. Kassian Vor-Aleth sits at the table. Across it stands {traitor_full}.
>
> 'Here,' he says, and turns a page that is not a page around on the table, toward {traitor_short}. It is a passage, and you see it the way {traitor_short} saw it.
>
> The Seal holds. The world goes on as it is, lean and careful, and in every generation fewer people can learn to cast at all. The schools ration what is left. In a few lifetimes the last wizard dies in a cold room with no student to hand the lamp to, and nothing comes after.
>
> 'That is the world where nothing happens tomorrow,' he says. 'I have read it to the end. I have read every version of it, and every version ends in that room.'
>
> {reading_seen}
>
> 'Tomorrow, at the naming,' he says. 'The wards open from inside. You will open them; they will let you. And when the Provost begins the naming, you silence the voice that names. If no one is named, the schools stop renewing themselves, and the old order ends with the Seal. Many people will die. I have read how many. It is a price, and I have decided to pay it, and I am not asking you to like it.'
>
> He does not ask {traitor_short} to believe him. He waits.
>
> {reading_answer}
>
> 'Be it recorded,' the Register says, and stops. It has nothing to record. None of this is in the minutes. It was said in a room where nobody was writing.

**1. 'He could be right.'**

The Register does not answer. It never confirms him, and it never refutes him. It writes down, in your hand, exactly what you said.

*lore `the_reading`.*

**2. 'He could be wrong.'**

The Register does not answer. It never refutes him, and it never confirms him. It writes down, in your hand, exactly what you said.

*lore `the_reading`.*

**3. Say nothing.**

You say nothing. Neither does the Register, for a long time.

*lore `the_reading`.*

**What they saw (`{reading_seen}`)**

- *Aurel:* Aurel Pendry does not look at the ending first. He looks at the figures. 'You want me to believe this,' he says. 'No,' says Kassian. 'I want you to check it.' Aurel takes out his pen, and a second voice, his own, begins to read the passage back to him, half a breath behind, looking for the error.
- *Joren:* Joren Kall looks at the passage, and the weather in his face changes. In it the fire goes out first, and then the storm, and the earth goes on waiting with nothing left to wait for. Somewhere in him the storm begins to repeat what Kassian is saying, half a breath behind, in Kassian's words. 'It has no words of its own left,' Kassian says, not unkindly. 'It is borrowing mine.'
- *Cael:* Cael Morn reads the passage once, all seven layers of it, and goes very still. 'I have been trying to name this for years,' they say. 'Every working needs more layers than the last to hold the same weight.' Kassian nods. 'It is called the narrowing,' he says, and as soon as he says it, it is true, and you can see that they will never be able to unsay it.
- *Ondria:* Ondria Vell reads the passage where the magic thins and necromancy starves first, because it needs the most, and the dead stop answering. Her table goes quiet one chair at a time. Then the door shuts, and there is nobody on the other side of it to pour for. She puts her hand over the page as if to keep it warm. 'How long?' she says. 'Three lifetimes,' says Kassian. 'Perhaps four.'
- *Bram:* Bram Korro reads it the way he reads anything, one finger on the figures. They are his own figures, forty years of them, every one going the same way, and the Seal sitting on the engine of the world like a governor, turned down a little more every year. 'That's a projection,' he says. 'No,' says Kassian. 'It is a result. I have read the end of it.' Then he turns another page that is not a page, and it is a schematic where everything does exactly what it is supposed to do, and Bram looks at it for a long time.
- *No traitor pinned yet (fallback):* For a long time {traitor_full} reads the passage. From here you cannot see their face, only their hand, flat on the table beside the page, very still.

**What they answered (`{reading_answer}`)**

- *Aurel:* Aurel checks it all night. Near dawn he lays down his pen. 'Three errors,' he says. 'None of them in the ending.' 'No,' Kassian agrees. 'There never are.'
- *Joren:* 'Open the door,' says the storm in Joren, in Kassian's words, before Kassian has finished saying them. Joren closes his eyes. 'I know whose words those are,' he says. Then, after a long time: 'I'm tired.' He does not say no.
- *Cael:* 'The wards,' says Cael, 'and the voice.' They take out a pen and begin to draw, there and then, on the back of the passage: the gatehouse, the dais, the lectern, every line very clean. There is nobody standing in front of the lectern in the drawing. There was no reason there should be.
- *Ondria:* Ondria sits down at last, across from him, as if at her own bar after closing. 'I'll open your gate,' she says. 'For them. So the table doesn't go quiet.' She does not look at him when she says it. She looks at the lamp that nobody has lit.
- *Bram:* 'No misfires,' Bram says at last. 'None,' says Kassian. Bram puts his hands in his pockets, the way he does when he has decided not to touch something. 'I'd like to see one run,' he says.
- *No traitor pinned yet (fallback):* In the end they nod, once. The hand on the table does not move.

#### The Fifth Angle: The Margin

`chronicle_angle_5`

**When:** the same, with four placed. Grants `the_margin`.

> The glass takes {fragment_name} home and looks down, through its own cradle, into the stone it stands on.
>
> {fragment_frame}
>
> It is weeks earlier, and night, and the hall is empty. The chairs are stacked along the wall. Somebody has left a window open, and a moth is going around the sphere in slow circles, as if the light might be a door.
>
> A man comes in by the side door and stands for a while looking at the dais. Then he climbs it, kneels at the foot of the cradle, and lays his hand flat on the floor.
>
> The floor opens for him like a page. Under it is the foundation stone of the hall, laid when the hall was the Fast's house of the sphere, and he begins to write in it with one finger.
>
> You know the face. It is the face from the ridge. But the hand is not his. The letters are the same letters, and they lean, and they hurry, and once he stops and goes back and writes a line again more carefully, which the man on the ridge has never needed to do in his life.
>
> He is writing a second down, and fastening it to an instant: the naming at Commencement, the moment the first name of the afternoon is half spoken. When he comes to the place where the name should go, he stops. He does not know whose it will be. He leaves it blank.
>
> He looks at the blank for a long time.
>
> Then he reaches up and lays his palm on the sphere, over one of its six lights, and the light dims for a breath, as if something has been signed for. In the margin of the stone, beside the blank, very small, he writes: I am sorry.
>
> He closes the floor, and stands, and goes out the way he came. The moth goes on around the sphere. It has not found the door.
>
> 'That hand,' the Register says slowly, 'is not in the minutes. It is very like one that is.'

**1. Kneel where he knelt.**

The floor does not open for you. But you know what is under it now: a second, fastened to an instant, with a space in it the shape of a name. You have been standing in that space since the afternoon of Commencement.

*lore `the_margin`.*

**2. 'He wrote that he was sorry.'**

'He wrote it down,' says the Register. 'That is not the same thing as saying it.' It considers this. 'It is... nearer.'

*lore `the_margin`.*

#### The Sixth Angle: The Rushed Hand

`chronicle_angle_6`

**When:** the same, with five placed: the last of the six. Grants `the_rushed_hand`.

> You bring {fragment_name} home, the last of the six, and the glass takes it in and does not look anywhere else. It has been waiting to show you this. It has been showing it to itself since the afternoon of Commencement, over and over, like a wound that cannot finish opening.
>
> {fragment_frame}
>
> The hall, the afternoon, the naming. Close now, closer than any angle has come, because the glass is not looking at the instant. It is in it.
>
> A palm lies flat on the glass, right there, so near that you could count the lines in it. It is {traitor_short}'s. Through it you can feel a pulse, very fast.
>
> Beyond the palm the Provost is speaking. '...and by the hand of this Register, the Aldric Academy names...' In front of the lectern, between it and the dais, a candidate stands with a folio slipping from under one arm, looking straight up at the dais. It is you. You put yourself there.
>
> The traitor's other hand comes up.
>
> The spell is drafted in a hurry. You can watch it being drafted: a line of white fire, written all at once, without a second look, from the hand toward the lectern, toward the voice. It is aimed past you. It runs through the place where you are standing because that is where you are standing.
>
> Wenna Aldric sees it leave the hand. Her eyes go to it, and then to you, standing in front of her with your back to her, and then they come back to the Register, and her voice does not change at all.
>
> '...{wizard_name} into the discipline of...'
>
> The glass breaks. The six lights pull away from one another, a finger's width, and stop. The line of white fire stops an arm's length from your chest. Nothing in the hall moves except you.
>
> 'Six,' says the Register, after a while. 'From inside, that is all of it.' A pause. 'The Witness left by the side door. The minutes do not say where she went.'

**1. Stand where you stood.**

You go down off the dais and stand in the place in front of the lectern, with the spell an arm's length from your chest and the Provost behind you with her mouth open on your name. You have stood here many times. It is the first time you have known that she saw it coming, and did not stop.

*lore `the_rushed_hand`.*

**2. Look at the Provost.**

Her eyes are on the Register, where she put them back. She saw it, and she decided not to stop. You have never once known her to leave a sentence unfinished, and you were standing in this one.

*lore `the_rushed_hand`.*

### The Warden arc

Three encounters appended to The Convergence region's pool. Random-pool text is never token-filled, so none of it uses tokens.

#### The Road Down

`warden_road_down`

**Pool:** The Convergence region (`the_convergence_encounters.json`), any terrain, until `warden_road_walked` is set (the proposed `excludedFlag`). The second choice shows only when the school played this reading is Druid.

> Below the fallen seat an old road comes down off the hill the long way, the way carts go, through a cutting in the rock and out across the plain. Nobody uses it now. Grass has come up in the ruts.
>
> Halfway down, the crows are waiting. There are a great many of them, on the lip of the cutting and along the wall and in the dead tree at the bend, and they are all facing uphill, the way people face a door they expect to open.
>
> Then the land shows you what it saw.
>
> It is the afternoon of Commencement, and the seat stands whole on the hill above you with its windows open for the heat. The crows leave the roof first, all at once and without a sound, and come down the hill over your head. A minute after them the side door of the hall opens, and the Witness comes out with a crow on her shoulder and walks down the road you are standing on.
>
> She does not hurry. She walks the way she always walks, as if she knows where the road goes and has decided to let it. At the bend she stops.
>
> Behind her, up on the hill, something gives way. You feel it in your feet before you hear it: a long crack, like a river letting go of its ice. The crows on the wall go still.
>
> For the length of one breath the Witness stands in the road with her back to the hall, and the land holds its breath with her. She is deciding. She has never decided anything in her life.
>
> Then she goes on down the hill, and does not look back, and the land lets the breath go.
>
> 'Be it recorded,' the Register says quietly, 'that the minutes have no account of this.' A pause. 'It happened outside.'

**1. Follow the crows.**

You follow them down. Past the bend the land lets you go, and there is only the road, and the grass in the ruts, and far below, where the road meets the plain, a ring of standing stones you did not see from the hill. The crows go down to it one by one, and wait.

*sets `warden_road_walked` (Eternal); lore `the_seventh_angle`.*

**2. Lay your hand on the road.**

The land knows a Druid's hand. It shows you the breath again, slower, and this time you feel what she felt through the soles of her feet: the hall behind her ringing like a cracked bell, and the land under her wide awake, waiting to see what she would do. Then it shows you where she was going. Down the hill, across the plain, to a ring of standing stones.

*shown only to a Druid; sets `warden_road_walked` (Eternal); lore `the_seventh_angle`.*

**3. Leave the road.**

The crows watch you go. They have waited this long.

*steps +1.*

*stops appearing once `warden_road_walked` is set (proposed field); "Lay your hand on the road." shows only to a Druid.*

#### The Ring of Stones

`warden_ring_of_stones`

**Pool:** the same; requires `warden_road_walked`. The Druid path costs nothing and teaches Wildsense. The gold and the night are given for nothing, so under C5 each counts toward Hess's audit (`given=true`).

> Where the old road meets the plain there is a ring of standing stones in the long grass. None of them is taller than a person. Each one leans a little toward the middle, the way people lean in to listen. There are no names on them and no marks of any kind, only lichen, which has had them for a very long time. One place in the ring has no stone at all.
>
> There is a crow on every stone.
>
> In the almonries they count six pieces of the Seal, one for each school that refused something, and they have never decided what to make of the seventh school, which refused nothing. It gave itself instead. When the six were forged, the Druids came here, and stood in this ring, and stayed. The stones are where they stood.
>
> It is not a door, and it is not a relic. It is a watch, and it is still being kept. You can feel it as soon as you come near: the whole plain paying attention, the way a field pays attention to weather.

**1. Stand in the empty place.**

You step into the gap in the ring, and the watch closes around you the way a hand closes around a hand. Nothing asks you anything. The land does not test the people it already knows. When you step out again you can hear it, very faintly, in every direction at once: the wild, turning over in its sleep.

*shown only to a Druid; sets `warden_ring_kept` (Eternal); lore `the_ring_of_stones`.*

**2. Leave your gold on a stone.**

You leave it on the flattest stone, in the open, where anything could take it. Nothing takes it. Nothing thanks you. The crows look at it, and then at you, and something in the ring settles, the way a dog settles when it has decided you can stay.

*sets `warden_ring_kept` (Eternal); lore `the_ring_of_stones`; gold -25.*

**3. Keep watch with them through the night.**

You sit down inside the ring and keep watch until the sky goes gray, though you could not say for what. Nothing comes. Nothing was going to. In the morning every crow is facing you, and the ring is quieter, the way a house is quieter once the last guest has been let in.

*sets `warden_ring_kept` (Eternal); lore `the_ring_of_stones`; steps -2.*

**4. Go around the ring.**

You go around it. The crows do not follow, and the plain stops paying attention, which is worse than you expected.

*steps +1.*

*appears once `warden_road_walked` is set; stops appearing once `warden_ring_kept` is set (proposed field); "Stand in the empty place." shows only to a Druid; "Stand in the empty place." teaches `wildsense`; "Leave your gold on a stone." needs 25 gold.*

#### The Land Will Hold

`warden_the_land_will_hold`

**Pool:** the same; requires `warden_ring_kept`. Sets `warden_communion_earned`, the flag the convergence spec's boon reads (6.3).

> The crows find you again on the plain below the fallen seat, and this time they do not wait for you. They lead.
>
> They bring you back to the ring at dusk. There is a crow on every stone, and in the middle of the ring the grass has been pressed flat in a long hollow, as if someone slept there last night and left before you came. Someone who sleeps where she falls.
>
> The land is listening. You can feel it the way you feel weather turning: the whole plain gathered and waiting, as it waited in the road for the Witness to decide.
>
> You do not have to ask it for anything. The wardens never asked. They kept watch, and they let the land decide what was worth keeping watch over.
>
> The land has decided.
>
> 'Be it recorded,' the Register begins, and stops, because the hand writing in it is not its own. The line comes up through the page the way water comes up through sand, in letters like roots in a cut bank:
>
> At the end, the land will hold.
>
> 'That is not in the minutes,' the Register says at last, very quietly. 'It is in the margin. With you.'
>
> Far off, past the plain, something answers the crows: a long, low sound the Register has no word for, very old and not unfriendly. Something is waking that slept through the Seal.

**1. Keep watch with it.**

You stand in the pressed grass until the stars are out, keeping watch over nothing you could name. When you go, the crows stay. The Register has turned to a clean page and written nothing on it, as if the page were being kept for someone.

*sets `warden_communion_earned` (Eternal); lore `the_land_will_hold`.*

**2. Answer the land as a warden would.**

You kneel and put both hands flat in the pressed grass, and the land knows your answer before you give it. For a moment you can feel every stone in the ring as if it were your own hand, and past them the whole plain, and past the plain the wild, waking. When you stand, the crows bow, which you did not know crows could do.

*shown only to a Druid; sets `warden_communion_earned` (Eternal); lore `the_land_will_hold`.*

**3. Not yet.**

You leave the ring as you found it. The pressed grass will be there, and the crows. The land is in no hurry.

*steps +1.*

*appears once `warden_ring_kept` is set; stops appearing once `warden_communion_earned` is set (proposed field); "Answer the land as a warden would." shows only to a Druid.*

### The fragments come home

One sentence changes in each recover beat's taking choice. Same ids, titles and effects.

- **`primal_recover`** (`generic_encounters.json`): "One fragment of the failing Seal, recovered. Five remain." becomes "One fragment of the failing Seal, recovered. Its place in the sphere is waiting, back in the hall where it broke."
- **`axiom_recover`** (`fragment_arcs.json`): "One fragment of the Seal, recovered. Four remain." becomes "One fragment of the Seal, recovered. In the Anchorhold, in the hall where it broke, its place in the sphere is waiting."
- **`moment_recover`** (`fragment_arcs.json`): "One fragment of the Seal, recovered. Three remain." becomes "One fragment of the Seal, recovered. It is the piece the Long Second was made from, and it knows the way home."
- **`binding_recover`** (`fragment_arcs.json`): "One fragment of the Seal, recovered, and the others made easier." becomes "One fragment of the Seal, recovered, and the others made easier. Its place in the sphere is waiting, in the hall where it broke."
- **`schema_recover`** (`fragment_arcs.json`): "One fragment of the Seal, recovered. Two remain." becomes "One fragment of the Seal, recovered. Behind the edge, in the ceremony hall, the sphere is still breaking, and there is a place in it this one fits."
- **`deathless_recover`** (`fragment_arcs.json`): "One fragment of the Seal, recovered. One remains." becomes "One fragment of the Seal, recovered. The dead of the hall will want to see it home."

### The quests

**The Six Angles** (`q_the_six_angles`, Eternal, Story; shown from `angle_1_seen`)

*Every piece of the sphere you bring home goes into its frozen self and shows you the instant from somewhere it sat. The pieces come home in any order. What they show comes in its own.*

1. The first angle (`angle_1_seen`). Once done it reads: *The Sphere*
2. The second angle (`angle_2_seen`). Once done it reads: *The Hand*
3. The third angle (`angle_3_seen`). Once done it reads: *The Window*
4. The fourth angle (`angle_4_seen`). Once done it reads: *The Reading*
5. The fifth angle (`angle_5_seen`). Once done it reads: *The Margin*
6. The sixth angle (`angle_6_seen`). Once done it reads: *The Rushed Hand*

**The Land Counts Seven** (`q_the_land_counts_seven`, Eternal, Story; shown from `warden_road_walked`)

*The sphere held six pieces of the Seal. The Druid school gave no piece. It gave itself, and it is still out there below the fallen seat, keeping watch. The Witness walked down that road before the wards broke.*

1. Walk the road down (`warden_road_walked`).
2. Find where the seventh was kept (`warden_ring_kept`). Once done it reads: *The Ring of Stones*
3. Keep watch (`warden_communion_earned`). Once done it reads: *The land will hold*

## What changed elsewhere

- **Part I v1.0.3:** the hall's first report and resting panel are fallbacks (W4-8); the Binding Thread's frame drops two words.
- **Bram v1.0.1:** one sentence in both shadow endings (W4-15).
- **`docs/story_wiring_v1.md`:** the `fallback` beat field (C1), the angles' story file (an `arc` file with the id `angles`), and the proposed `excludedFlag` (C5 item 9).
- **Canon sheet v1.6:** T9-1 to T9-8 and every seat ruling recorded as ruled (accepted 2026-10-15, no overrules); this canon added as defaults.

## Canon added

1. **The wards were cut to the sphere** and knotted at the ward-stone in the gatehouse arch. The traitor reversed its sigils that morning, alone, in their own school's hand; the wards held until "Now." and then opened inward.
2. **Kassian's face** is ordinary, patient, a little tired. He closed his eyes when he said "Now.", and he never came down off the ridge.
3. **The night before** was in Kassian's reading room at the seat, by sky light, with a lamp nobody lit. "That is the world where nothing happens tomorrow." What each traitor saw and answered is angle 4's line for them (W4-5).
4. **The Erratum** wrote the Second into the foundation stone weeks before, at night, fastened it to the naming, left the name blank, took the power of one of the six lights, and wrote "I am sorry" in the margin. His hand has Kassian's letters, leaning and hurried.
5. **The Provost saw the spell leave the hand,** looked at you, and did not change her voice.
6. **The seventh angle:** the crows left the roof first; the Witness stopped at the bend for one breath when the wards broke, and walked on.
7. **The ring of stones:** where the Druids stood when the six were forged, and stayed. No names, one empty place. The seventh school refused nothing; it gave itself.
8. **"At the end, the land will hold."** The land's line, in the Register's margin. The Warden's boon is called the Warden's Watch on screen.

Canon sheet v1.7 records these as ruled.

## Appendix A: Beats

In evaluation order. Lines and groups are file-local, so these beats read only `chronicle_angles.json`'s lines. Part I's hall group runs first and yields: its first report and its resting panel are fallbacks.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `c2_angle_2` | `on_hall` | pending=true, placed=1; requires `angle_1_seen` | `chronicle_angle_2` | Eternal, `angle_2_seen` | group angles; immediate; also Eternal `fragment_{pending_fragment}_placed` |
| `c2_angle_3` | `on_hall` | pending=true, placed=2; requires `angle_2_seen` | `chronicle_angle_3` | Eternal, `angle_3_seen` | group angles; immediate; also Eternal `fragment_{pending_fragment}_placed` |
| `c2_angle_4` | `on_hall` | pending=true, placed=3; requires `angle_3_seen` | `chronicle_angle_4` | Eternal, `angle_4_seen` | group angles; immediate; also Eternal `fragment_{pending_fragment}_placed` |
| `c2_angle_5` | `on_hall` | pending=true, placed=4; requires `angle_4_seen` | `chronicle_angle_5` | Eternal, `angle_5_seen` | group angles; immediate; also Eternal `fragment_{pending_fragment}_placed` |
| `c2_angle_6` | `on_hall` | pending=true, placed=5; requires `angle_5_seen` | `chronicle_angle_6` | Eternal, `angle_6_seen` | group angles; immediate; also Eternal `fragment_{pending_fragment}_placed` |

## Appendix B: Tokens

| Token | Kind | Source | Fallback |
|---|---|---|---|
| `{wizard_name}` | global | GuildSaveData.WizardName | the candidate |
| `{traitor_full}` | global | fullName of the pinned co-conspirator (C3) | one of the archmagi |
| `{traitor_short}` | global | callName of the pinned co-conspirator (C3) | the traitor |
| `{fragment_name}` | line | lines key `fragment_name`, matched on fragment | the key's fallback line, if it has one |
| `{fragment_frame}` | line | lines key `fragment_frame`, matched on fragment | the key's fallback line, if it has one |
| `{hand_work}` | line | lines key `hand_work`, matched on traitor | the key's fallback line, if it has one |
| `{reading_seen}` | line | lines key `reading_seen`, matched on traitor | the key's fallback line, if it has one |
| `{reading_answer}` | line | lines key `reading_answer`, matched on traitor | the key's fallback line, if it has one |

## Appendix C: The fragment frames

Part I's text, repeated here because lines are file-local; the build checks they match the Part I package word for word.

| Fragment | Name | Frame |
|---|---|---|
| `primal` | the Primal Shard | The Primal Shard tells it as weather. Every person in the hall becomes a pressure, every glance a shift of wind, and what is about to happen is a front coming in low and fast that nobody has looked up to see. |
| `axiom` | the Axiom Stone | The Axiom Stone tells it as a proof. The hall lays itself out as a diagram, every figure lettered, every line between them a step in the argument, and the conclusion already written at the bottom before you reach it. One line of the proof has been struck out. You can still read it through the strike. |
| `moment` | the Moment Eternal | The Moment Eternal tells it as the instant itself. It does not render or explain. It slows the hall to the pace of the Second, so that you could walk between the people in it, and it lets you look for as long as you like. It is home. It is in no hurry. |
| `binding` | the Binding Thread | The Binding Thread tells it as the threads between everyone in the hall: who owed whom, who loved whom, who was afraid of whom. Every bond is a line of light, and the hall is a loom strung so tight it hums. Some of the threads have been cut already. Some have been tied that should not have been. |
| `schema` | the Schema Core | The Schema Core tells it as a blueprint. The hall comes back in pale lines on dark paper: walls, wards, the dais, the cradle, every figure drawn as a part with a purpose, and the moving parts marked. It is very clear what everything was for. It is less clear who drew it. |
| `deathless` | the Deathless Covenant | The Deathless Covenant does not show it to you. It lets the dead of the hall tell it: the class that died in the running world, speaking all at once and then one at a time, the way the dead do when someone finally asks. Some of them say your name. They are not unkind about it. |

## Appendix D: Patch and pools

| File | Change |
|---|---|
| `Data/Encounters/the_convergence_encounters.json` | appends `warden_road_down`, `warden_ring_of_stones`, `warden_the_land_will_hold` |
| `Data/Encounters/fragment_arcs.json` | one sentence in each of five recover beats |
| `Data/Encounters/generic_encounters.json` | one sentence in `primal_recover` |

**Verified:** every key matches its C# class on `main` (two proposed fields: `doneText` on quest objectives, task 9's, and `excludedFlag` on pool encounters); no id, title or quest collides with `main`, the prologue or any story package; every flag a beat, choice, pool gate or quest waits on is produced; the patch applies to `main`, and together with Part I's pool patch and the seven audience patches in either order; the copy rules hold. `_build/simulate_w4.py` runs the reference scheduler over the shipped JSON of Part I, Wenna's arc, all six seats and this package: every order of the six fragments for every traitor and none, clicks with and without a fragment waiting, the report and the resting panel around the angles, Part I alone (the fallback), the Warden arc for a Druid and for everyone else (gold, a night, a replay with and without `excludedFlag`), the log, the given-deed reading of each Warden choice, and every patch applied together in both orders.

**Not verified:** nothing has run in Godot; C1, C2 and the proposed fields do not exist yet.

