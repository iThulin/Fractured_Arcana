# Joren Kall: The Argument's Verdict (archmage arc v1)

**Status:** Ruled 2026-10-15 (every ruling as recommended); drafted 2026-10-14. W5, task 9: Joren Kall's resolution arc, built on Wenna's seat kit, with the shadow arc for a save where he is the traitor. Checked against `main` at `ba8a0bb`, Part I v1.0.2, Wenna's arc and the other five seats.

**Package:** `arc_joren_v1.zip`: three data files and one patch to `resolutions.json`. This doc and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/archmage_arcs_v1.md` (the six seats together, the shared rulings and the shadow rule), `docs/canon_sheet_v1.md` (4.5, 6.5, 7), `docs/quest_hooks_compendium_v1.md` 2.4 and 2.9, `docs/archmage_arc_wenna_v1.md` (the seat kit) and `docs/story_wiring_v1.md` (C1, C3 and C5).

## Summary

The storm at Joren's table has started speaking in Kassian's words, and the other elements have walked out. He cannot fetch them; he is the table. So he asks you to win fights inside the weather and listen. Each front is one voice: the storm's (rain, gale, storm), the ice's (fog, blizzard), the fire's (ashfall). After each fight his Sending asks what the voice in it wanted, and the precise answer is the element's own want, not the borrowed line it shouts. Two voices back, and at the audience button he lets the table speak: the storm agrees with Kassian in Kassian's words, the earth does not, and Joren tells you what he told the storm thirty years ago: it could say anything through him, as long as it said it in its own words. United, he stands inside the Second, where no weather moves, and hears one voice in his head for the first time in thirty years.

**The strongest case against this:** Weather is not under the player's control, so the arc can stall in a reading whose map offers the wrong fronts, and the fire's ashfall is rare outside volcanic ground. And asking "what did it want?" three times invites the same guess every time.

**The answer:**

1. Weather is visible (the HUD marks every front) and fronts drift, so the trials are a thing the player can go and do. Two of the three voices are common in every biome: rain, gale and storm are everywhere, and fog and blizzard cover forest, swamp, mountain, tundra and every winter. The fire is a bonus voice, never required.
2. The question repeats; the answers do not. Each element wants something different (move, hold, spread), the panel's own text shows it doing so, and the storm's panel puts the borrowed line among the answers, so the player has to tell a voice from a quotation.

**Confidence:** high on voice and on the borrowed-words theme; moderate on the weather trigger in play (front coverage is tuned elsewhere) and on the tuning, which is the kit's at his low resistance.

**Cost:** about 3,547 words: 10 panels (2,955), 15 lines (236), the revised audience (271) and one quest (85).

**Needs:** C1 and C5 (`docs/story_wiring_v1.md`), plus three task 9 additions: `weather` on `on_combat_end`, `when` values that list alternatives, and the C3 pin's `coconspirator_joren` flag for the shadow arc. Until they land nothing here fires except the audience patch, which works today.

## Rulings

**Ruled 2026-10-15:** every ruling below, as recommended. They were accepted with the go-ahead for W4, with no overrules.

**JK-1. The trials are fights inside the weather**

A fight won under a front brings that front's voice back: rain, gale or storm is the storm; fog or blizzard is the ice; ashfall is the fire. Two different voices make the two trials. A clear-weather fight is nobody's voice. This needs the fight's weather on `on_combat_end`, which the router already holds.

*Recommended:* yes. *Confidence:* moderate.

**JK-2. The precise answer is the element's own want**

Storm wants to move, ice to hold, fire to spread (his archmage file). At the storm's trial the borrowed line, "There is no need to hurry", is the middle answer: you heard it, but it is not the storm's.

*Recommended:* yes. *Confidence:* high.

**JK-3. What he told the storm**

Canon from here: thirty years ago he told it it could say anything through him, as long as it said it in its own words. That was the only condition, and borrowed language breaks it. This is why borrowed words terrify him.

*Recommended:* yes. *Confidence:* high.

**JK-4. His stance, literally split**

At the audience the storm agrees with Kassian, in Kassian's words; the earth does not, because it does not starve, it waits. The fire agrees too, and walked out anyway because it does not like being told it agrees with someone.

*Recommended:* yes. *Confidence:* high.

**JK-5. The storm's answer is lore, not a map reveal**

The compendium's "one free strategic intel reveal" becomes three questions at the gate, each granting a lore entry: where he is (a hall with no roof, where the lines cross), whether he was right, and what it says about you (a blank it cannot read, always where you are). The campus applier cannot reveal map points today; a mechanical reveal can be added later.

*Recommended:* yes. *Confidence:* moderate.

**JK-6. The early answer is his own method**

In a later reading, once you have sat one of his trials, the ask offers "Ask it once, and then wait" (his dossier's hint). It counts as the first trial and brings the fire back.

*Recommended:* yes. *Confidence:* moderate to high.

**JK-7. Joren as the traitor**

When he is the save's co-conspirator, the storm asked him to open the door in Kassian's words, and he knew they were Kassian's, and opened it anyway. His ask, revelation and hour inside are replaced; the trials stay, with one line from the Register on each.

*Recommended:* yes. *Confidence:* moderate.

## How it plays

1. **First contact** (Part I, I-3): his Sending as weather; the storm sure you were dead, the earth sure you are standing on it. Sets `first_contact_joren`.
2. **The Table,** at the next new moon: the walkout, and his request. Opens the quest "The Argument's Verdict".
3. **The trials,** after fights won inside fronts, two different voices: the storm, the ice or the fire. Three answers, worth 20, 25 or 35.
4. **What He Told the Storm,** when you next seek his audience after the second voice, or as soon as unite is open by any road. Worth 35.
5. **The audience,** revised: Unite asks for the hour where the weather does not move, and promises the question.
6. **Where the Weather Stops,** the next campus scene after he unites: the quiet, then the storm's answer at the gate.
7. **Stops:** once his seat is answered, or he is Corrupted, the ask and the trials stop.
8. **If he is the traitor,** the shadow arc replaces the ask, the revelation and the hour inside.

## The script

Each panel as it ships. Choices follow the panel; the italic line after a result lists what it does. `{tokens}` are filled before the panel shows (Appendix B).

### The Table

`arc_joren_ask`

**When:** the first new moon after first contact, unless his seat is answered or Corrupted, or he is the traitor. Once per reading, queued. The third choice shows only to a player who has sat one of his trials before, counts as the first trial, and brings the fire back.

> A Sending reaches you as weather: a pressure behind the eyes, then Joren Kall's voice, and under it the others, arguing.
>
> 'I have a table,' he says. 'Not a real one. The place in me where they sit and argue. Fire, ice, storm, earth. Thirty years they have argued there, loudly, and nobody won, and that was the point.'
>
> A gust, and a voice that is not his: 'There is no need to hurry.' Then his again, sharper. 'That. The storm says that now. It says things it heard somewhere, in someone else's words, and it says them so loudly that the others have stopped coming to the table. The fire walked out a month ago. The ice has not said a word since the hall.'
>
> 'I cannot go and fetch them. I am the table. But you are out there, where the weather is. Win me a fight inside a front, any front, and listen while you do it. Something will be saying something. Tell me what it wanted.'
>
> {remembrance}

**1. 'I'll listen.'**

'That is all I ever did,' he says. 'Everyone thinks it was something harder.' The Sending ends in rain.

**2. 'What did you tell the storm, the first time?'**

The weather in the Sending goes very still. 'Nobody asks that,' he says. 'Ask me again when the table is full.' It is not a no. It is the most hopeful thing he has said.

**3. 'Ask it once, and then wait.'**

A long silence. Then a sound that might be thunder, or might be Joren Kall laughing for the first time in a month. 'Who taught you that?' he says. 'No. Don't tell me. Somebody I would have liked.' The weather in the Sending changes. 'The fire came back to the table last night. It says you told it something. I am counting that as one.'

*sway +35 (Joren); shown only with `chronicle_joren_listened`; sets `joren_trial_1_done`, `joren_voice_fire`.*

### The trials

Three panels, one per voice; two of them play each reading, as the first and the second trial.

#### The storm (rain, gale or storm)

`arc_joren_storm`

**When:** a fight won under rain, gale or storm, after the ask, unless the storm is already back. Queued. Every answer sets `chronicle_joren_listened` (Eternal).

> When the field is quiet, Joren's Sending finds you, and it smells of rain.
>
> 'You fought in the storm's weather,' he says. 'I felt it. It was loud the whole time, and half of what it said was his.' A gust, and the borrowed voice: 'This was read a long time ago.' Then his own, tired: 'That half. Never mind that half. Under it, between the gusts, it was saying something of its own. It used to. What did it want?'
>
> {shadow}

**1. 'To be quiet.'**

'No,' he says. 'That is what I want. Don't give it my wants. It has enough of other people's.' {trial_followup}

*sway +20 (Joren); sets `chronicle_joren_listened` (Eternal).*

**2. 'To move.'**

Thunder, a long way off, and something in it like relief. 'Yes,' says Joren. 'It wants to move. It always did. It never wanted to win. It wanted to go somewhere.' The rain on the line softens. 'It said so at the table just now. In its own words. The first time since the hall.' {trial_followup}

*sway +35 (Joren); sets `chronicle_joren_listened` (Eternal).*

**3. 'There is no need to hurry.'**

'That is his,' Joren says, very quietly. 'You heard it too. Good. Now you know what it sounds like when it is not its own. Listen under it, next time.' {trial_followup}

*sway +25 (Joren); sets `chronicle_joren_listened` (Eternal).*

#### The ice (fog or blizzard)

`arc_joren_ice`

**When:** a fight won under fog or blizzard, unless the ice is already back.

> Joren's Sending reaches you with frost in it.
>
> 'You fought in the ice's weather,' he says. 'The cold, the white, the air that will not move. The ice was there. It has not come to the table since the hall. The storm talks over it, and the ice does not argue with people who talk over it. It waits. But it was in that fight with you. What did it want?'
>
> {shadow}

**1. 'To hold.'**

'Yes,' says Joren, and his voice catches. 'To hold. That is all it ever wants: for things to stay where they are put.' A long pause. 'It sat down at the table this morning. It has not said a word. But it sat down.' {trial_followup}

*sway +35 (Joren); sets `chronicle_joren_listened` (Eternal).*

**2. 'To win.'**

'Nothing at my table wants to win,' he says. 'That is a man's want. They want older things.' {trial_followup}

*sway +20 (Joren); sets `chronicle_joren_listened` (Eternal).*

**3. 'To be left alone.'**

'Close,' he says. 'That is what it wants from the storm. Ask what it wants for itself.' {trial_followup}

*sway +25 (Joren); sets `chronicle_joren_listened` (Eternal).*

#### The fire (ashfall)

`arc_joren_fire`

**When:** a fight won under ashfall, unless the fire is already back.

> The Sending comes hot, and smells of ash.
>
> 'You fought under the ash,' Joren says. 'The fire was there. It walked out of my table a month ago, and it has been burning across three regions to make a point. You heard it. What did it want?'
>
> {shadow}

**1. 'To burn everything down.'**

'That is what it does,' he says. 'Not what it wants. Nobody wants ash.' {trial_followup}

*sway +20 (Joren); sets `chronicle_joren_listened` (Eternal).*

**2. 'To be heard over the storm.'**

'Yes, but that is about the storm,' he says. 'Ask what it wants about itself.' {trial_followup}

*sway +25 (Joren); sets `chronicle_joren_listened` (Eternal).*

**3. 'To spread.'**

'To spread,' says Joren, and something in the Sending crackles, pleased. 'Yes. It wants to go further than it has ever been allowed. It wants more room.' He laughs a little. 'Do you know, I think it agrees with him. It still walked out. It does not like being told it agrees with someone.' {trial_followup}

*sway +35 (Joren); sets `chronicle_joren_listened` (Eternal).*

**Titles (`{trial_title}`)**

- *trial 1:* The First Voice Returns
- *trial 2:* The Second Voice Returns

**Last lines (`{trial_followup}`)**

- *trial 1:* 'One voice back at the table,' he says. 'Bring me another.'
- *trial 2:* 'Two,' he says. 'Come and stand in the field with me. The earth wants a word, and so does the storm, and for once they want to talk about the same thing.'

### What He Told the Storm

`arc_joren_told`

**When:** you press Seek Audience with him once two voices are back, or whenever unite is already open. Shown at once; the audience opens when you close it. The third choice shows only to a player who heard this in an earlier reading.

> Joren Kall is standing in a field under a sky that cannot make up its mind, the way it was the day it started: rain on one side of him, sun on the other. He looks very tired, and glad to see you.
>
> 'They are all at the table now,' he says. 'Listen.' And he lets them speak.
>
> The storm goes first, in his voice and in someone else's words: the Seal was a ration, the elements have been starving behind it, and the opening was a door. 'There is no need to hurry,' it says. 'This was read a long time ago.'
>
> Then the earth, which speaks slowly, and only when it has to. It was here before the Seal. It will be here after. It does not starve. It waits. It does not know the man the storm is quoting, and it does not want to.
>
> 'For once they disagree about something I can check,' Joren says, 'and I can't. I am only where they argue.' He is quiet a moment. 'Thirty years ago a storm went on for three days over a field, and I stood in it and asked it what it wanted. It told me. And then I told it something. I have never told anyone what.'
>
> {remembrance}

**1. 'What did you tell it?'**

'I told the storm it could say anything through me,' he says. 'Anything at all, for as long as it liked. As long as it said it in its own words.' The rain on his side of the field comes down harder. 'That was the only condition. And now it doesn't. That is what frightens me. Not him. That my storm broke the one thing I asked of it, and I don't know if it even noticed.' He wipes his face. 'Now. The audience.'

*sway +35 (Joren); sets `chronicle_joren_told_heard` (Eternal).*

**2. Ask once, and wait.**

You ask him once, and then you wait. It takes a long time. 'I told the storm it could say anything through me,' he says at last, 'as long as it said it in its own words. That was all. And now it doesn't.' He looks at you. 'Nobody has ever waited long enough before.' 'Now. The audience.'

*sway +35 (Joren); sets `chronicle_joren_told_heard` (Eternal).*

**3. 'You told it to speak in its own words.'**

Joren Kall sits down in the wet grass all at once, the way a tired man sits when his legs decide for him. 'Nobody knows that,' he says. 'Nobody. I never even told the earth.' The storm says nothing, for the first time you have heard. 'You have been here before,' he says. It is not a question. 'Was it the same? Was I?' After a while he stands. 'Now. The audience.'

*sway +35 (Joren); shown only with `chronicle_joren_told_heard`; sets `chronicle_joren_told_heard` (Eternal).*

### An Audience with The Vessel

`resolution_joren`

**Replaces** `resolution_joren` (`patches/resolutions_joren.patch`). What changed: Unite no longer asks the storm your question on the spot; it asks for an hour where the weather does not move, and promises the question for it. The body, Coerce, Overthrow and Withdraw are unchanged.

> Joren Kall hosts the argument the elements have been having since before language, and it is loud today. When he greets you, a second voice finishes the sentence. It is not his. And lately, he will tell you, it has been quoting someone else's lines.
>
> He is not unkind. He is very tired. These things look similar from a distance; up close, the difference is terrible.
>
> 'The storm keeps saying things it heard somewhere,' he manages, in one language at a time. 'I know borrowed words when I translate them. Settle this, with me or over me, but settle it soon.'

**1. Unite: help him steady the argument**

The table quiets, one voice at a time, until the argument is merely ancient again instead of poisoned. The Elemental Covenant stands with the guild. Joren asks one thing in return, in his own voice only: to stand for one hour somewhere the weather does not move. For that hour he promises you one question of the storm.

*resolves: unite.*

**2. Coerce: back one element against the rest**

The argument does not resolve; it adjourns. Joren complies hollow-eyed, one voice now louder than all the others together. You did not win the debate. Remember that, later, when you count on his strength.

*resolves: coerce.*

**3. Overthrow: silence the host**

The host falls. The argument does not. What rises when he drops has no chair to sit in, and every voice at once.

*resolves: overthrow.*

**4. Withdraw: this is not the day**

The argument resumes before you reach the door. One of its voices says goodbye in a diction you recognize, and wish you did not.

### Where the Weather Stops

`arc_joren_inside`

**When:** the first campus scene after he unites (not when he is the traitor). Once per reading. Each question grants its own lore entry.

> You walk Joren Kall through the edge, and the argument in him stops.
>
> Inside the Second nothing moves: not the steam over the refectory, not the dust in the window light, not the weather. The fire has nothing to spread into. The ice has nothing left to hold that is not already held. The storm has nowhere to go. The earth, which only ever wanted to stay, is getting exactly what it wants, and has nothing to say about it.
>
> For the first time in thirty years Joren Kall hears one voice in his head, and it is his.
>
> He stands in the middle of the lawn for a long time with his eyes shut. When he opens them you realize you have never seen his face without weather in it.
>
> At the gate, on the way out, where the wind starts again, he stops. 'I promised you a question,' he says. 'One. I will ask the storm for you, in its own words. What do you want to know?'
>
> {remembrance}

**1. 'Where is he?'**

Joren asks. The storm answers, and he translates: 'High pressure over the place where the lines cross. It has not moved in a year. It is sitting on a hall with no roof.' He frowns. 'It says he is reading. It says it the way you would say a man is drowning.'

*lore `storm_answer_where`.*

**2. 'Was he right?'**

Joren asks. The storm says yes at once, in its own words this time, the first thing you have heard it say that was not borrowed. Then the earth says something under it, slowly. Joren listens to both, and does not translate the second. 'The earth says it is still here,' he says at last. 'That is all it ever says. I have never known if it is an answer.'

*lore `storm_answer_right`.*

**3. 'Ask it about me.'**

Joren asks, and listens, and looks at you strangely. 'It says there is one place in every reading it cannot read,' he says. 'A blank. It moves.' He glances up at the sky over the gate. 'It is always where you are.'

*lore `storm_answer_you`.*

### The Register on a repeat reading

`{remembrance}` when a scene repeats an earlier reading's:

**Asides**

- *ask:* 'On file,' the Register murmurs. 'The same table. The fire walked out last time too, on the same night.'
- *told:* 'On file,' the Register murmurs. 'The same field. The same condition. He has still told nobody else.'
- *inside:* 'On file,' the Register murmurs. 'The same quiet. He shut his eyes for exactly as long.'
- *shadow_ask:* 'On file,' the Register murmurs. 'The storm spoke first last time as well. He stopped it at the same word.'
- *shadow_told:* 'On file,' the Register murmurs. 'He knew they were his words last time, too.'
- *shadow_end:* 'On file,' the Register murmurs. 'The same hall. The same quiet, and what he heard in it.'

### The quest: The Argument's Verdict

`q_resolve_joren`, Timeline, Story; shown from `joren_ask_set`.

*The storm at Joren Kall's table has started speaking in someone else's words, and the other voices have walked out. Win fights inside the weather, listen for what each element wanted, and bring two of them back to the table.*

1. Bring back the first voice (`joren_trial_1_done`).
2. Bring back the second (`joren_trial_2_done`).
3. Hear what he told the storm (`joren_told_heard`).
4. Answer the Vessel's seat (`qe_archmage_answered_joren`).

## The shadow arc (when Joren is the traitor)

When Joren is this save's co-conspirator (`coconspirator_joren`), Part I's I-4 is his first contact. The trials and their panels stay, recolored by a line from the Register; his ask, his revelation and his hour inside are replaced. The arc ends in the ceremony hall, where the argument in him stops and he can hear what he did. United, he answers in penance; coerced, he answers in one flat voice and lets the storm speak for him afterwards. The ending needs angle 4 or Part III.

### Quiet, All of You

`arc_joren_shadow_ask`

**When:** as the ask, when he is the traitor. Same flags.

> A Sending reaches you as weather, and it is the storm that speaks first, in borrowed words, and Joren Kall who has to stop it. 'Quiet,' he says. 'Quiet. Let me.'
>
> 'I told you not to come looking for me. You came anyway. The earth told me where you were standing.'
>
> 'The others have left my table. The storm talks over them. I listened to it, and it asked me to open a door, in his words, and I could not think of a reason to refuse. So I opened it.' A long gust. 'If you want to know why, bring them back. Win a fight inside the weather and tell me what the voice in it wanted. Maybe one of them will tell me I was wrong.'
>
> {remembrance}

**1. 'I'll listen.'**

'Someone should,' he says. 'I stopped.' The Sending ends in rain that does not sound like rain.

**2. 'You opened the door.'**

'I opened the door,' he says. The storm starts to say something, and he does not let it. 'I know what I did. I would like to know who I did it for.' The Sending ends.

### The trials, recolored

`{shadow}` in the voice panels, when he is the traitor:

**Lines**

- *storm:* The Register notes, without comment, that the last time this storm asked Joren Kall for something, he opened the wards.
- *ice:* The Register notes that the ice was the only voice at his table that never asked him to open anything.
- *fire:* The Register notes that the fire agreed with the man the storm was quoting, and walked out anyway. It does not say who else might have.

### In Someone Else's Words

`arc_joren_shadow_told`

**When:** as the revelation, when he is the traitor. Worth the same 35.

> Joren Kall is standing in a field under a sky that cannot make up its mind, the way it was the day it started: rain on one side of him, sun on the other. When he sees you he does not look glad. He looks like someone who has been waiting to be found.
>
> 'They are all at the table now,' he says. 'Listen.'
>
> The storm goes first, in his voice and in someone else's words: the Seal was a ration, the elements have been starving behind it, and the opening was a door. 'There is no need to hurry,' it says. 'This was read a long time ago.'
>
> Then the earth, which speaks slowly, and only when it has to. It was here before the Seal. It will be here after. It does not starve. It waits. It does not know the man the storm is quoting, and it does not want to.
>
> 'Thirty years ago I told the storm it could say anything through me, as long as it said it in its own words,' Joren says. 'That was the only condition. The night before Commencement it asked me to open a door, and it asked in his words, and I knew. I knew they were his. I opened it anyway.'
>
> 'You want to know what he showed me. Ask me where I did it.'
>
> {remembrance}

**1. 'In the hall, then.'**

'In the hall,' he agrees. The storm says something. For once he lets it, and does not translate. 'Now. The audience.'

*sway +35 (Joren); sets `chronicle_joren_shadow_told_heard` (Eternal).*

**2. 'Why?'**

'I was tired,' he says. 'That is not an answer. It is the truth. They look similar from a distance.' 'Now. The audience.'

*sway +35 (Joren); sets `chronicle_joren_shadow_told_heard` (Eternal).*

**3. 'You knew they were his words. You opened it anyway.'**

Joren Kall looks at you for a long time while the rain and the sun argue over his head. 'You have heard me say it before,' he says. 'And you still came to the field.' 'Now. The audience.'

*sway +35 (Joren); shown only with `chronicle_joren_shadow_told_heard`; sets `chronicle_joren_shadow_told_heard` (Eternal).*

### What Did He Show You?

The two endings. Which plays is decided by the verb that answered his seat.

#### United: penance

`arc_joren_shadow_penance`

**When:** the first campus scene after he unites, once angle 4 has been seen or Part III is open. Sets `shadow_joren_penance`.

> You walk Joren Kall through the edge and into the ceremony hall, and the argument in him stops. For the first time in thirty years he can hear himself think, and the first thing he hears is what he did.
>
> The Joren Kall of that afternoon is caught mid-stride on the dais, one palm flat on the sphere as it breaks, weather standing in his face. The spell runs from his hand in a line of white fire, past the place where you stood, toward the Provost.
>
> 'You opened the wards,' you say. 'What did he show you?'
>
> 'That the elements are starving,' he says. 'He showed me the passage where the Seal holds. In it the fire goes out first, and then the storm, and the earth goes on waiting with nothing left to wait for. Then the storm said it to me at my table, the night before, in his words. Open the door. Silence the voice that names, so the schools stop renewing themselves and the old order ends with the Seal.' He looks at the spell. 'Her voice. I was too tired to keep arguing. I let the loudest voice win. I had never done that before, not once in thirty years.'
>
> 'In here it is quiet,' he says. 'I can hear what I think. I think I was wrong to let it win.' He looks at the weather frozen in his own face. 'I will stand on that dais at the end and let them all argue, out loud, every one of them. Even the storm. Even in his words. And this time I will not open anything.'
>
> {remembrance}

**1. 'Then stand there.'**

He nods. At the gate, where the wind starts again and the voices come back, he flinches, and then he stands up straight and lets them. Under your arm the Register writes his answer in his own hand, and under it, in its own: 'One voice.'

**2. Say nothing.**

You say nothing, and he does not need you to. In here, for once, nobody is talking over him.

#### Coerced: treachery

`arc_joren_shadow_treachery`

**When:** the same, after you coerce him. Sets `shadow_joren_treachery`.

> You walk Joren Kall through the edge and into the ceremony hall, and the argument in him stops. For the first time in thirty years he can hear himself think, and the first thing he hears is what he did.
>
> The Joren Kall of that afternoon is caught mid-stride on the dais, one palm flat on the sphere as it breaks, weather standing in his face. The spell runs from his hand in a line of white fire, past the place where you stood, toward the Provost.
>
> 'You opened the wards,' you say. 'What did he show you?'
>
> 'That the elements are starving,' he says. 'He showed me the passage where the Seal holds. In it the fire goes out first, and then the storm, and the earth goes on waiting with nothing left to wait for. Then the storm said it to me at my table, the night before, in his words. Open the door. Silence the voice that names, so the schools stop renewing themselves and the old order ends with the Seal.' He looks at the spell. 'Her voice. I was too tired to keep arguing. I let the loudest voice win. I had never done that before, not once in thirty years.'
>
> He tells you all of it in one voice, his own, flat as a field after rain. 'You made me pledge,' he says. 'You did not argue. You backed one voice against the rest, the way he did. I know what that sounds like now.'
>
> {remembrance}

**1. 'Joren.'**

He does not answer. At the gate the weather starts again, and the storm says something in borrowed words, and Joren Kall does not tell it to be quiet.

**2. Walk him out.**

You walk him out. At the gate he stops and listens to the weather for a long time, and you cannot tell which voice he is listening to.

## Canon added

1. **Joren's table:** the place in him where the elements sit and argue. Since the hall the storm talks over the others in borrowed words; the fire walked out, the ice stopped speaking.
2. **Each front is an element's voice:** the storm's (rain, gale, storm), the ice's (fog, blizzard), the fire's (ashfall). Clear weather is nobody's.
3. **What he told the storm** (JK-3).
4. **His stance:** the storm agrees with Kassian, in Kassian's words; the earth does not; the fire agrees and walked out anyway.
5. **Inside the Second the argument stops.** It is the only place he has ever heard one voice in his head.
6. **The storm's answers:** Kassian sits on a hall with no roof where the lines cross, reading the way a man drowns; and the player is a blank it cannot read, always where you are.
7. **If Joren is the traitor:** Kassian showed him the passage where the fire goes out first; the storm asked him to open the door in Kassian's words; he knew, and opened it, because he was too tired to keep arguing.

Canon sheet v1.6 records these as ruled.

## Appendix A: Beats

In evaluation order. Lines are file-local, so these beats read only `arc_joren.json`'s lines.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `joren_ask` | `on_lunation_turn` | (any); requires `first_contact_joren`; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren`, `coconspirator_joren`, `joren_told_heard` | `arc_joren_ask` | Timeline, `joren_ask_set` | also Eternal `chronicle_joren_ask_seen`; remembers by `chronicle_joren_ask_seen` |
| `joren_shadow_ask` | `on_lunation_turn` | (any); requires `first_contact_joren`, `coconspirator_joren`; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren`, `joren_told_heard` | `arc_joren_shadow_ask` | Timeline, `joren_ask_set` | also Eternal `chronicle_joren_shadow_ask_seen`; remembers by `chronicle_joren_shadow_ask_seen` |
| `joren_storm_1` | `on_combat_end` | won=true, prologue=false, weather=rain or gale or storm; requires `joren_ask_set`; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren` | `arc_joren_storm` | Timeline, `joren_trial_1_done` | also timeline `joren_voice_storm` |
| `joren_ice_1` | `on_combat_end` | won=true, prologue=false, weather=fog or blizzard; requires `joren_ask_set`; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren` | `arc_joren_ice` | Timeline, `joren_trial_1_done` | also timeline `joren_voice_ice` |
| `joren_fire_1` | `on_combat_end` | won=true, prologue=false, weather=ashfall; requires `joren_ask_set`; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren` | `arc_joren_fire` | Timeline, `joren_trial_1_done` | also timeline `joren_voice_fire` |
| `joren_storm_2` | `on_combat_end` | won=true, prologue=false, weather=rain or gale or storm; requires `joren_trial_1_done`; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren`, `joren_voice_storm` | `arc_joren_storm` | Timeline, `joren_trial_2_done` | also timeline `joren_voice_storm` |
| `joren_ice_2` | `on_combat_end` | won=true, prologue=false, weather=fog or blizzard; requires `joren_trial_1_done`; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren`, `joren_voice_ice` | `arc_joren_ice` | Timeline, `joren_trial_2_done` | also timeline `joren_voice_ice` |
| `joren_fire_2` | `on_combat_end` | won=true, prologue=false, weather=ashfall; requires `joren_trial_1_done`; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren`, `joren_voice_fire` | `arc_joren_fire` | Timeline, `joren_trial_2_done` | also timeline `joren_voice_fire` |
| `joren_told_after_trials` | `on_audience_open` | archmage=joren; requires `joren_trial_2_done`; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren`, `coconspirator_joren` | `arc_joren_told` | Timeline, `joren_told_heard` | group joren_told; immediate; remembers by `chronicle_joren_told_heard`; lore `what_he_told_the_storm` |
| `joren_told_unite_open` | `on_audience_open` | archmage=joren, unite_open=true; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren`, `coconspirator_joren` | `arc_joren_told` | Timeline, `joren_told_heard` | group joren_told; immediate; also timeline `joren_trial_1_done`, `joren_trial_2_done`; remembers by `chronicle_joren_told_heard`; lore `what_he_told_the_storm` |
| `joren_shadow_told_after_trials` | `on_audience_open` | archmage=joren; requires `joren_trial_2_done`, `coconspirator_joren`; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren` | `arc_joren_shadow_told` | Timeline, `joren_told_heard` | group joren_told; immediate; remembers by `chronicle_joren_shadow_told_heard`; lore `what_he_told_the_storm` |
| `joren_shadow_told_unite_open` | `on_audience_open` | archmage=joren, unite_open=true; requires `coconspirator_joren`; not with `qe_archmage_answered_joren`, `qe_archmage_corrupted_joren` | `arc_joren_shadow_told` | Timeline, `joren_told_heard` | group joren_told; immediate; also timeline `joren_trial_1_done`, `joren_trial_2_done`; remembers by `chronicle_joren_shadow_told_heard`; lore `what_he_told_the_storm` |
| `joren_inside` | `on_scene_ready` | screen=campus; requires `qe_archmage_united_joren`; not with `coconspirator_joren` | `arc_joren_inside` | Timeline, `joren_inside` | also Eternal `chronicle_joren_inside_seen`; remembers by `chronicle_joren_inside_seen`; lore `where_the_weather_stops` |
| `joren_shadow_end_united_angle` | `on_scene_ready` | screen=campus; requires `coconspirator_joren`, `qe_archmage_united_joren`, `angle_4_seen`; not with `qe_archmage_corrupted_joren` | `arc_joren_shadow_penance` | Timeline, `shadow_joren_answered` | group joren_shadow_end; also Eternal `chronicle_joren_shadow_end_seen`; also timeline `shadow_joren_penance`; remembers by `chronicle_joren_shadow_end_seen`; lore `what_he_showed_joren` |
| `joren_shadow_end_united_part` | `on_scene_ready` | screen=campus; requires `coconspirator_joren`, `qe_archmage_united_joren`, `chronicle_part_3`; not with `qe_archmage_corrupted_joren` | `arc_joren_shadow_penance` | Timeline, `shadow_joren_answered` | group joren_shadow_end; also Eternal `chronicle_joren_shadow_end_seen`; also timeline `shadow_joren_penance`; remembers by `chronicle_joren_shadow_end_seen`; lore `what_he_showed_joren` |
| `joren_shadow_end_coerced_angle` | `on_scene_ready` | screen=campus; requires `coconspirator_joren`, `qe_archmage_coerced_joren`, `angle_4_seen`; not with `qe_archmage_corrupted_joren` | `arc_joren_shadow_treachery` | Timeline, `shadow_joren_answered` | group joren_shadow_end; also Eternal `chronicle_joren_shadow_end_seen`; also timeline `shadow_joren_treachery`; remembers by `chronicle_joren_shadow_end_seen`; lore `what_he_showed_joren` |
| `joren_shadow_end_coerced_part` | `on_scene_ready` | screen=campus; requires `coconspirator_joren`, `qe_archmage_coerced_joren`, `chronicle_part_3`; not with `qe_archmage_corrupted_joren` | `arc_joren_shadow_treachery` | Timeline, `shadow_joren_answered` | group joren_shadow_end; also Eternal `chronicle_joren_shadow_end_seen`; also timeline `shadow_joren_treachery`; remembers by `chronicle_joren_shadow_end_seen`; lore `what_he_showed_joren` |

## Appendix B: Tokens

| Token | Kind | Source | Fallback |
|---|---|---|---|
| `{trial_title}` | line | lines key `trial_title`, matched on n | the key's fallback line, if it has one |
| `{trial_followup}` | line | lines key `trial_followup`, matched on n | the key's fallback line, if it has one |
| `{shadow}` | line | lines key `shadow`, matched on beat, traitor | the key's fallback line, if it has one |
| `{remembrance}` | line | lines key `remembrance`, matched on beat, remembered | the key's fallback line, if it has one |

## Appendix C: Tuning

Joren's resistance is 0.25; unite needs 40 and corruption at most 1; coerce needs sentiment from -20 to 39, corruption at most 2 and the second dossier hint. A shift lands as raw times (1 minus resistance), in single precision, truncated toward zero (`CampaignState.ShiftSentiment`).

| Raw | Lands as |
|---|---|
| 20 | 15 |
| 25 | 18 |
| 35 | 26 |

| Path | Total |
|---|---|
| 2 low answers, then the revelation | 56 |
| 2 precise answers, before the revelation | 52 |
| 2 precise answers and the revelation | 78 |
| Foreknowledge at the ask (later readings), 1 low, the revelation | 67 |

Each path starts from whatever sentiment the reading has already given him: each fight won in his region adds 3, a fair deal there adds 3, cleansing corruption there adds 6 or 3, and a patrol of his slain costs 7 (`ExpeditionManager`). He is the easiest seat to sway, which suits a man who could not think of a reason to refuse.

## Appendix D: Wiring this arc needs

Specified in `docs/story_wiring_v1.md`.

- C1 as specified, with `excludes`, `rememberFlag`, groups and file-local lines.
- C5: the sway fields, `on_lunation_turn`, `on_audience_open`, `screen` on `on_scene_ready`, and the `QuestEvents` answered flag.
- Task 9: `weather` on `on_combat_end`: `EncounterRouter.SavedWeather`, lower case, read before the router clears it.
- Task 9: a `when` value may be a list, matched when the argument equals any of them, so one beat covers a voice's several weathers.
- Task 9: the C3 pin's `coconspirator_<id>` flag and the context argument `traitor`, for the shadow arc and its lines.

## Appendix E: The package

| Path | What |
|---|---|
| `Data/Encounters/arc_joren.json` | The 10 arc panels. Loaded by id only. |
| `Data/Story/arc_joren.json` | The arc's scheduler table: 17 beats, 15 lines and the `lineTokens` map. |
| `Data/Quests/arc_joren.json` | The Argument's Verdict (`q_resolve_joren`). |
| `patches/resolutions_joren.patch` | `git apply` from the repo root: the revised audience. `git apply --check` is clean on `ba8a0bb`. |

**Lore ids granted** (bodies are W7): `storm_answer_right`, `storm_answer_where`, `storm_answer_you`, `what_he_showed_joren`, `what_he_told_the_storm`, `where_the_weather_stops`.

**Proposed fields used:** `swayArchmage` (C5: the archmage whose sentiment the choice shifts), `swayAmount` (C5: the raw shift, before the archmage's swayResistance). The build accepts them where they are declared and nowhere else. Until the engine adds them, the game's JSON reader ignores them, so the data loads and simply does without.

**Verified by the build:** every key is a field of its C# class or a declared proposal; no id, title, quest or bark collides with `main`, the prologue, Part I, Wenna's arc or the other seats; every hook, `when` value, substitution, `show` target and token resolves, and every line a beat can reach is keyed on something it supplies; every flag a beat, choice or quest waits on is produced by this package, the packages it reads, the engine, or a later task (listed as future flags); the trial panels pay the seat's three amounts with the precise answer in a different place on each; the worst completed path reaches 45; the audience keeps its id, title, key order and verbs, and no unite or coerce choice carries flags the campus would drop; the copy rules (no dashes, no "tithe", American spelling, and the rest). Injected faults are each rejected (`_build/negtest.py`).

**Simulated:** `_build/simulate_seats.py` runs the reference scheduler over the shipped JSON of Part I, Wenna's arc and all six seats together: the ask, every weather, clear and lost fights ignored, a repeated voice refused, both trial orders, the stops, the revelation by both routes, the audience's buttons, the hour inside with all three questions, a second reading with the early answer, and the shadow arc with both endings.

**Not verified:** nothing has run in Godot; C1, C3 and C5 do not exist yet; the raise sites are read from code.

