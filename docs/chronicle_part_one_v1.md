# Part I: The Running World (chronicle v1)

**Status:** Drafted 2026-10-13; ruled 2026-10-14 (PI-1 to PI-12, as recommended). W3 for Part I: outline beats I-1 to I-11 (`docs/main_story_outline_v1.md` section 4) as engine data, plus the Ceremony Hall's resting state (C2), the base-game seams of `docs/canon_sheet_v1.md` section 13 and compendium hook 4.5. Checked against `main` at `ac7ad6d`.

**2026-10-14:** re-rendered for phone reading (choices as lists, tables moved to the appendix), and the scheduler spec moved to `docs/story_wiring_v1.md`. One data fix: the story file now carries `lineTokens`, the map from each line token to its lines key, which the engine had no other way to learn (three tokens use a different key). Package `chronicle_part_one_v1_0_1.zip`; the copy is unchanged.

**2026-10-14, v1.0.2:** one line of copy changed. The first angle said one chair on the dais was empty; the Witness leaves her chair before the naming (prologue), so two are, and Hess's arc sits her back down in hers. The doc also counts the road encounters correctly (four). Package `chronicle_part_one_v1_0_2.zip`.

**2026-10-15, v1.0.3 (with W4):** two hall beats yield to the angles. The first report and the resting panel are now fallbacks (a new C1 rule: a fallback shows only when nothing else on the click does), so bringing a fragment home always plays its angle first, and with nothing to place the report still comes before the rest. The Binding Thread's frame drops "that morning", so the same paragraph reads true for every angle. Package `chronicle_part_one_v1_0_3.zip`.

**2026-10-22, v1.0.4 (with the finale):** a few words in the Sending from the one nearest the sphere. It is ended "from the other side", and the choice is "Say the name into the silence." The traitor is whoever this save pinned, so a line that is not written for each of them no longer guesses a pronoun. Package `chronicle_part_one_v1_0_4.zip`.

**Reads with:** `docs/canon_sheet_v1.md` (it wins on facts), `docs/prologue_script_v1.md`, `docs/story_wiring_v1.md` (C1 and C2), `docs/the_register_v1.md` and `docs/quest_hooks_compendium_v1.md`.

## Summary

**The strongest case against this:** almost none of Part I fires until C1 exists, and C1 is a real system: a persisted queue, a dozen hooks, a token resolver and a lines table. The outline promised that about 85% of the story would land as data in schemas that already load. That is true of the data (every panel, bark and quest uses an existing schema) but not of the trigger: without C1, 21 panels sit unused. And first contact replays every reading for seven seats, which is the kind of scene players learn to click through.

**The answer:**

1. C1 is the outline's own next step (1.5 to 2 sessions), specified down to raise sites in `docs/story_wiring_v1.md`. Nothing in Part I needs a new UI.
2. The seams fire on drop-in. Seven encounters and the Saint rewrite go into pools that already load (the 4.5 ripple waits on one restored line).
3. Replays are the point, and they are short. First contact is one panel and one reply. On a repeat reading the Register says so in one line, which is the scene: they do not remember you, and you do. If playtests say it drags, stop the repeats once a seat's dossier reaches tier 2 (one condition).

**Confidence:** high on the copy and the data shapes; moderate on hook placement, which is read from code and not run.

**Cost:** about 7,604 words: 21 panels (3,463), 97 token lines (2,055), 2 barks (170), 7 seams, the 4.5 ripple and the Saint rewrite (1,825), one quest (91).

## Rulings

**Ruled 2026-10-14:** all twelve, as recommended. They stood as defaults from the morning's re-render, and the defaults were confirmed with Wenna's arc.

**PI-1. Borrowed language is literal**

Borrowed words are written in Kassian's hand, which is how the player first sees it (I-2) and later knows it (I-8).

*Recommended:* yes. *Confidence:* high.

**PI-2. First contact on crossing paths**

First contact fires the first time each reading the Wizard's Party crosses paths with a seat's forces, not when the disposition leaves Unknown.

*Recommended:* yes. *Confidence:* high.

**PI-3. First contact is a Sending**

Hess appears in person; a Corrupted seat speaks his words; a Corrupted Hess sends nothing.

*Recommended:* yes. *Confidence:* moderate to high.

**PI-4. First contact lives in panels**

First-contact copy lives in chronicle panels, and C3 drops `firstContactLine`.

*Recommended:* yes. *Confidence:* moderate.

**PI-5. A fragment brought home goes into its frozen self**

It returns to its place in the breaking sphere and is the only warm part of it.

*Recommended:* yes. *Confidence:* moderate.

**PI-6. Each declaration is a new line**

Each declaration writes a new line in the teacher's hand; the stopped line stops until the finale.

*Recommended:* yes. *Confidence:* high.

**PI-7. The clause's last words**

The clause ends "into the discipline of the {School}s", rather than a discipline noun per school (Elementalism, the Arcane, Chronomancy and so on).

*Recommended:* plural school names: no invented nouns, and it reads as joining a body. *Confidence:* moderate.

**PI-8. "As read." after a won fight**

It is found on the first won fight against a fallen seat's forces, and reveals no extra hint, since the flip already does.

*Recommended:* yes. *Confidence:* high.

**PI-9. Strangers may fire on the helmsman**

That makes it near certain at the first sortie of the second reading.

*Recommended:* yes. *Confidence:* moderate.

**PI-10. A new-reading minute every reading**

One paragraph from the Register at every new reading (its R2 role).

*Recommended:* yes. *Confidence:* moderate.

**PI-11. Seams ship now**

The seams, the 4.5 ripple and the Saint rewrite go into the random pools now, before C1.

*Recommended:* yes. *Confidence:* high.

**PI-12. The Examiner's arc is a quest**

The Eternal quest "Begin When the Bell Stills" (category Story) logs it.

*Recommended:* yes. *Confidence:* high.

## What changed from the outline

- **First contact (I-3) moves to crossing paths.** The outline keyed it to the disposition leaving Unknown, but `ShiftSentiment` also runs from corruption ticks, sieges and kingdom reports.
- **First contact is seven panels, not a `firstContactLine` field.** Each needs staging and a reply (Wenna corrects the tense of yours). Two variants cover a seat already Corrupted.
- **Borrowed language is literal (I-2).** The Register writes what is said in the hand of whoever says it, so borrowed words come out in Kassian's hand. The player sees the hand at I-2 without a name, and recognizes it on the card at I-8.
- **I-8 is found after a fight, not at the flip.** The flip already reveals an Astrologer hint, so I-8 adds no second hint.
- **The conferral copy is data (I-5)** and finishes the right sentence: the naming clause, which the prologue stopped.
- **I-7 writes angle 1 and all six fragment frames.** W4 keeps angles 2 to 6 and the Warden arc.
- **I-2 is titled "In Another Hand".** "Borrowed Words" is already Corvin Ashdown's arc.
- **New, small:** the Ceremony Hall's resting panel (C2); the quest "Begin When the Bell Stills" for I-9; a new-reading minute every reading; a first-Continue beat ("The World Hardens").
- **Seams ship now.** Seven running-world seams, the Saint rewrite and compendium 4.5 go into the random pools through one patch, with no code.

## The script

Each panel as it ships. Choices follow the panel; an italic line after a result lists what it does. `{tokens}` are filled before the panel shows (Appendix D).

### I-1: News of the Fall

#### News of the Fall

`chronicle_news_of_the_fall`

**When:** the first time the Wizard's Party enters an NPC city, or opens an archmage audience, after the prologue. Once per save, as a queued panel over the city. Grants lore `news_of_the_fall` (the beat) and `the_feast_and_the_bill` (first choice). This is the outline's sermon seam: the Fast is named here first.

> {settlement_name} has heard. Everyone has.
>
> On the steps of the almonry an almoner of the Fast is preaching to a square that has not decided whether to listen. She wears undyed cloth, and a wooden bowl on a cord at her throat, turned down. 'They held a feast,' she says. 'On the day they named their wizards they laid the tables and filled the hall with the smell of bread, and something old and hungry smelled it from very far away. That was the Sundering. It was the bill.'
>
> A woman beside you takes you for a mourner and tells you the rest without being asked. The seat of the university fell in an afternoon. The graduating class was in the hall, and she does not say how many of them came out; you understand from the way she does not say it. The archmagi who lived went home to their seats and shut their gates.
>
> 'There was one at the dais when it broke,' she says. 'Being named. First name of the afternoon. My cousin was up in the gallery and got out. He says the Provost never finished saying it.'
>
> Nobody here speaks of a survivor. Nobody would think to.

**1. Listen to the rest of the sermon.**

The almoner turns the bowl at her throat a little on its cord, the way the fasting do before the refusal. 'I want them back,' she says, to the whole square. 'I refuse it.' Here and there in the crowd, people say it with her.

*sets `chronicle_news_of_the_fall` (Eternal); lore `the_feast_and_the_bill`.*

**2. Ask about the one at the dais.**

'Young,' she says. 'Stood up when the name was called and went first, the way you would.' She looks at you properly for the first time. 'Did you know them?' You tell her that you did. Under your arm the Register writes something very small, and does not show you what.

*sets `chronicle_news_of_the_fall` (Eternal).*

**3. Walk on.**

Behind you the almoner begins the refusal, and the square says it with her: they want them back, and they refuse it. The Register, under your arm, starts a sentence and thinks better of it.

*sets `chronicle_news_of_the_fall` (Eternal).*

### I-2: In Another Hand (the outline's Borrowed Words)

#### In Another Hand

`chronicle_borrowed_words`

**When:** after the first fight, won or lost, against Keepers or a corrupted seat's forces, outside the prologue. Once per save. During that fight, and every qualifying fight after it, the bark `enemy.borrowed` gives the enemy one of Kassian's lines, minuted "In another hand" (Appendix C). The panel quotes the bark's first line, which is the one it speaks first. Grants `borrowed_language`.

> When the fighting is over, the Register will not stay shut. It falls open in your hands at the page it kept during the fight, and you read it the way you read anything that insists.
>
> It is the usual business: who stood where, who fell, a note that the candidate was once again standing in the fire. And in the middle of it, one line that is not in the Register's hand, or in yours, or in the hand of the one who said it across the field.
>
> "It was not broken. It was opened."
>
> The hand is small and upright and patient: the hand of someone who writes a great deal and has never once been hurried. You have never seen it before.
>
> 'The Register writes what is said in the hand of whoever says it,' says the Register. 'Always. That is the rule. That is the whole of the... rule.' Its pages stir. 'They spoke the words. Someone else said them.'

**1. 'Whose hand is it?'**

'The Register has not been introduced,' it says, stiffly. 'When it is, it intends to be... thorough.'

*sets `chronicle_borrowed_words` (Eternal).*

**2. Close the book.**

It lets you. Through the cover you can feel it turning back to that page, as if to make sure the hand is still there. It is.

*sets `chronicle_borrowed_words` (Eternal).*

### I-3: The Survivor

**When:** the first time in each reading that the Wizard's Party crosses paths with a seat's forces: seen, fought or parleyed with (the four `AnnounceDossierMet` sites in `ExpeditionManager`). Replays every reading. Not when the disposition leaves Unknown, as the outline had it: `ShiftSentiment` is also called by corruption ticks, sieges, supply caches and kingdom reports (ten call sites on `main`), so a seat would greet you for a fight you never saw.

A queued panel, so it lands after the fight. When this seat's first contact happened in an earlier reading, `{remembrance}` adds the Register's aside (Appendix B); otherwise it is empty. Sets `first_contact_<id>` (timeline) and `chronicle_first_contact_<id>` (Eternal).

Each seat's Sending has its own texture: Wenna's punctuation, Aurel's annotations, Joren's weather, Cael's layers, Ondria's glass, Bram's broken device. Hess does not send; she is where you are going to be. She walked out before the wards broke, so hers is the only first contact from someone who did not see you die.

#### Wenna Aldric

`chronicle_first_contact_wenna`

> A Sending reaches you, and it arrives the way she lectured: in complete sentences, with the punctuation audible.
>
> 'This is Wenna Aldric. My people report a wizard in the field with a book that will not stop talking. There is one such book in the world, and it was under my hand when the hall broke.'
>
> A pause, exactly as long as it needs to be.
>
> 'I was naming you when it happened. I did not reach the end of the sentence. I have finished every sentence since, very carefully.'
>
> {remembrance}

**1. 'Provost. I was your student.'**

'Are,' she says at once. 'You are my student. Mind your tenses.' The silence after that is not deliberate at all. 'I will thank you to remember it.' The Sending ends there, in the middle of a breath, and Wenna Aldric, who has finished every sentence since Commencement, leaves that one where it is.

*sets `first_contact_wenna`, `chronicle_first_contact_wenna` (Eternal).*

**2. 'Provost.'**

'Still,' she says, as if you had asked. 'Provost of a ruin with the Astrologer's people living in it. You were my student.' A pause. 'Are. You are my student.' The Sending ends there, in the middle of a breath, and Wenna Aldric, who has finished every sentence since Commencement, leaves that one where it is.

*sets `first_contact_wenna`, `chronicle_first_contact_wenna` (Eternal).*

#### Aurel Pendry

`chronicle_first_contact_aurel`

> A Sending reaches you, and there are two voices in it: Master Aurel Pendry's, and under it, half a breath behind, a quieter one that is also his, annotating.
>
> 'I watched you die. I was three chairs from the Provost and had an excellent view.' (Four chairs. Revise.) 'I have spent every day since revising what I saw, and you have just struck out the last line of it. I dislike being struck out. I dislike more not knowing by whom.'
>
> 'Come and see me. Bring whatever you came out of. I suspect it cannot be revised, and I would like very much to try.'
>
> {remembrance}

**1. 'You can't revise it.'**

'Everyone says that,' says the first voice. Under it, the second: (Nobody says that.) The Sending ends on a sound that, from anyone else, might have been a laugh.

*sets `first_contact_aurel`, `chronicle_first_contact_aurel` (Eternal).*

**2. 'I'll come.'**

'Of course you will.' (Underline.) The Sending ends.

*sets `first_contact_aurel`, `chronicle_first_contact_aurel` (Eternal).*

#### Hess

`chronicle_first_contact_hess`

> Hess is sitting on a stone at the side of the road with a crow on her shoulder, eating an apple, as if she has been there all morning. She may have been. She does not get up.
>
> 'I walked out before the wards broke,' she says. 'I knew something was about to happen. I usually do, and I usually let it.' She looks at you the way the land looks at weather. 'The crows came back and told me a candidate died on the dais. Now they tell me the candidate is on the road. They are not often wrong twice.'
>
> She finishes the apple, core and all.
>
> 'I decided about you before you came over the hill. I'll let you find out what I decided.'
>
> {remembrance}

**1. 'What did you know?'**

'Enough to leave,' she says. 'Not enough to stay.' The crow on her shoulder flies north. When you look back, the stone is empty.

*sets `first_contact_hess`, `chronicle_first_contact_hess` (Eternal).*

**2. Wait with her.**

You wait. She does not speak again. After a while the crow flies north and she follows it, and you understand that you have been measured, and do not know against what.

*sets `first_contact_hess`, `chronicle_first_contact_hess` (Eternal).*

#### Joren Kall

`chronicle_first_contact_joren`

> A Sending reaches you as weather: a pressure behind the eyes, then Joren Kall's voice, and under it something older, arguing.
>
> 'I saw you fall. On the dais. The storm was very sure you were dead.' A gust, and a voice that is not his, and then his again. 'It had a phrase for it. Not its own phrase. I have been hearing a great many phrases lately that are not their own.'
>
> 'The earth says you are standing on it. For once the two of them disagree about something I can check.'
>
> {remembrance}

**1. 'The earth is right.'**

Thunder, a long way off, sulking. 'Yes,' says Joren, and for a moment there is only one voice in the Sending, and it is his. 'I thought it might be.'

*sets `first_contact_joren`, `chronicle_first_contact_joren` (Eternal).*

**2. 'Whose phrase?'**

'I don't know,' he says. 'I know it isn't the storm's. The storm has never in its life said anything politely.' The Sending ends in rain.

*sets `first_contact_joren`, `chronicle_first_contact_joren` (Eternal).*

#### Cael Morn

`chronicle_first_contact_namer`

> The Sending from Cael Morn arrives in layers, each one holding the door for the next.
>
> The first is a courtesy. The second notes your presence in the field. The third notes the cards in your hand and the book under your arm. The fourth is a fact: Cael was on the dais. The fifth is another: Cael saw the spell arrive. The sixth is a confession, filed with the facts: Cael has not slept well since.
>
> The seventh takes a long time to open.
>
> 'You died,' says Cael. 'Sit. I'm not finished with that, and apparently neither are you.'
>
> {remembrance}

**1. Sit.**

You sit, wherever you are. 'Good,' says Cael. 'That was the eighth layer.' The Sending closes, one layer at a time.

*sets `first_contact_namer`, `chronicle_first_contact_namer` (Eternal).*

**2. 'I'm not dead.'**

'I know,' says Cael. 'That is the part I'm not finished with.' The Sending closes layer by layer, the last of them very gently.

*sets `first_contact_namer`, `chronicle_first_contact_namer` (Eternal).*

#### Ondria Vell

`chronicle_first_contact_conductor`

> A Sending reaches you with the clink of a glass in it, and a room behind it, warm and crowded with people who are not breathing.
>
> 'I've poured you a measure every night since Commencement,' says Ondria Vell. 'Nobody drinks it. That's how it goes with the dead, love. It's the pouring that matters.' A pause. 'Now my regulars tell me there's a candidate out on the road with the Academy's cards. Walking about. Talking.'
>
> The glass goes down, gently.
>
> 'I don't like being wrong about the dead. It's bad for business. Come and drink it yourself.'
>
> {remembrance}

**1. 'I'll come.'**

'Good,' she says. 'I'll pour it back in the bottle until you do. Never done that before. Don't tell anyone.'

*sets `first_contact_conductor`, `chronicle_first_contact_conductor` (Eternal).*

**2. 'Who told you?'**

'One of the regulars,' she says. 'He sat at the back of the hall that afternoon and never left. He says you stepped forward like you meant it.' She does not say his name. The Sending ends with the sound of a cork.

*sets `first_contact_conductor`, `chronicle_first_contact_conductor` (Eternal).*

#### Bram Korro

`chronicle_first_contact_engineer`

> A Sending reaches you in pieces, the way his devices work: a burst of noise, a click, a voice much too loud and then adjusted.
>
> 'Is this... there. Bram Korro. The Workshop. You sat my apparatus that morning. I fitted {practical_name} myself. I have your practical in my notebook, every round of it.' Pages, turning fast. 'And then I have the afternoon. I have it hitting you. I wrote that down too. I didn't want to.'
>
> A silence, long enough that you think it has failed.
>
> 'That wasn't supposed to do that. You, I mean. Keeping on. Write it down.' A pause. 'No. I'll write it down.'
>
> {remembrance}

**1. 'What did you write?'**

'Two words,' he says. 'Subject persists. Underlined twice.' A scratch of pen. 'Come to the Workshop and let me look at you. I won't touch anything. I'll want to.'

*sets `first_contact_engineer`, `chronicle_first_contact_engineer` (Eternal).*

**2. 'Bring your notebook.'**

'I always do,' he says, wounded. Then, more quietly: 'I'll bring a clean one.'

*sets `first_contact_engineer`, `chronicle_first_contact_engineer` (Eternal).*

#### {archmage_full}

`chronicle_first_contact_corrupted`

**When:** as above, when the seat is already Corrupted in this reading. The Sending speaks the borrowed line the Keepers use when the script has no line for you (Appendix C, line 5).

> A Sending reaches you in the voice of {archmage_full}. You know the voice; it was on the dais. The words are not theirs.
>
> 'Stand where you are written,' says the voice. Then a long pause, the pause of someone reading further down a page and finding nothing there. 'Stand where you are.'
>
> It does not end so much as stop being read.
>
> {remembrance}

**1. Answer it.**

There is nobody on the other end to answer. There has not been for some time.

**2. Say nothing.**

The silence goes on for a while, and then it is only silence.

#### Hess

`chronicle_first_contact_corrupted_hess`

**When:** as above, for Hess. Compendium 2.3: corrupted Hess never speaks in borrowed language, because she never speaks.

> No Sending comes. On a stone at the side of the road there is an apple core and a single black feather, and nobody.
>
> The crows that follow the Witness have not followed her this year. You see them everywhere now, sitting in rows along the fences, saying nothing, watching the road for someone who does not come.
>
> {remembrance}

**1. Walk on.**

Behind you one of the crows lifts off and flies north. It does not come back.

*sets `first_contact_hess`.*

### I-4: The One Nearest the Sphere

#### The One Nearest the Sphere

`chronicle_nearest_the_sphere`

**When:** as I-3, for this save's pinned co-conspirator (R3, C3), unless Corrupted. It replaces their ordinary first contact, and their shadow arc opens here. `{traitor_meeting_line}` calls back to each traitor's `introBetrayalLine` (Appendix B). Grants `the_one_nearest_the_sphere`, and also sets `chronicle_nearest_the_sphere` (Eternal), the outline's chronicle entry.

> A Sending reaches you, and you know the voice before it says anything. The last time you heard it, it was stopping a room from the dais.
>
> {traitor_full} does not greet you. For a while there is only breathing on the other end, as if checking that you are really there.
>
> {traitor_meeting_line}
>
> Then the Sending ends. It does not finish. It is ended, from the other side, like a door pulled shut against a draft.
>
> {remembrance}

**1. Say the name into the silence.**

Nothing answers. Under your arm, the Register writes the name, and then, very carefully, does not strike it through.

*sets `chronicle_nearest_the_sphere` (Eternal).*

**2. Let it go.**

You let it go. The Register does not. It has the whole Sending on file, including the breathing.

*sets `chronicle_nearest_the_sphere` (Eternal).*

### I-5: As Intended

#### The Conferral

`chronicle_conferral`

**When:** every declaration, shown by the Grand Hall in place of today's `DeclarationService.ConferralLine` dialog, which finishes the wrong sentence (found while writing, `docs/story_wiring_v1.md`). `{faculty_manner}` is how this teacher speaks the clause. `{intention_callback}` is the R7b callback, and speaks only on the first declaration, or when the intended school is declared later.

> The Register lies open on the lectern in the Grand Hall, at the line that stopped at Commencement. {faculty_manner}
>
> '...and by the hand of this Register, the Aldric Academy names {wizard_name} into the discipline of the {declared_plural}.'
>
> The Register writes it as it is spoken, in the hand of {faculty_name}, on a fresh line under the one that stopped: "Be it recorded that the Aldric Academy names {wizard_name} into the discipline of the {declared_plural}." The old line still stops where it stopped. This one finishes.
>
> {intention_callback}

**Choice:** Let it be written.

**The callback's shape** (`shape`, computed by the raise site):

- `match`: first declaration, and it is the stated intention (a line per school).
- `differs`: first declaration, another school.
- `differs_lost`: as differs, and the intended school has no faculty this reading because its seat is Coerced, Overthrown or Corrupted, or its companion is permanently dead.
- `adept`: first declaration; the stated intention was Adept.
- `unstated`: first declaration; no intention was stated.
- `later`: a later declaration of the intended school.
- `none`: any other later declaration (the callback is empty).

`answered` is true for `match` and `later`, and sets `chronicle_intention_answered`. `first` sets `chronicle_first_declaration`.

### I-6: Shrapnel

**When:** the first time any shard zone is surveyed or entered. Once per save. A Register explain bark rather than a panel: it introduces a mechanic, which is what the explain category is for, and the lore entry `the_shrapnel` is granted by the beat even if explanations are muted.

**Shrapnel** (`strategic.first_shard_zone`, explain, once):

> A piece of the sphere came down here, hot, and it has been... leaking ever since. The ground around it is the wound. The Register would prefer not to describe the rest.

*Note:* A shard zone is where one Seal fragment fell. A guardian holds its gate and the fragment waits in the sanctum beyond. Surveying a zone lays out its tiles and its guardian, and some zones open without a fight. Taking a fragment is recorded for good: what it grants the guild carries into every reading.

### I-7: The First Angle, and the hall at rest

#### The Ceremony Hall

`chronicle_ceremony_hall`

**When:** a click on the Ceremony Hall (C2) when nothing else on that click shows a panel: it is the hall's fallback beat (v1.0.3), so any angle, report or later hall beat comes first. The hall's resting state, and the first time the player sees it after the prologue. `{hall_state}` counts the warm pieces.

> The hall is exactly as it was.
>
> The Keepers stand mid-step in the east doors. The families sit in their rows with their faces turned to the dais. At the foot of the dais the Examiner is caught in her nod. On the dais {traitor_full} is caught mid-stride with one palm flat on the sphere, and the sphere is breaking: six lights a finger's width apart, going nowhere. The spell hangs where it hung, a line of white fire an arm's length from where you stood, pointing past that place at the Provost, whose mouth is open on the next word.
>
> Your folio hangs at knee height, pages fanned.
>
> {hall_state}

**Choice:** Leave the hall.

#### The First Angle

`chronicle_angle_1`

**When:** a click on the Ceremony Hall while a collected fragment is waiting to be placed and none has been placed yet. Whichever fragment it is, it plays angle 1 (R9); the fragment only changes the frame paragraph. Sets `angle_1_seen`, and the beat sets `fragment_<key>_placed`. Grants `the_first_angle`. Writing angle 1 and all six frames here leaves W4 with angles 2 to 6 and the Warden arc.

> You carry {fragment_name} into the ceremony hall, past the Keepers stopped mid-step and the Examiner caught in her nod, up onto the dais where the sphere is breaking.
>
> It is already there. Of course it is: this is the instant, and in the instant {fragment_name} is in the sphere, a finger's width from its neighbors, where it has always been. The one in your hands is the other one, the one that fell into the world and lay all this time in a wound. When you bring them together they do not touch. The one you carried goes into the one in the glass the way a reflection goes into a mirror, and the hall shows you the instant from where it sat.
>
> {fragment_frame}
>
> You are inside the glass, looking out.
>
> The hall is curved from in here, and full of light, and every color in it is bent six ways. Below you the archmagi sit with their backs to the sphere, in their order. Two chairs are empty. One was the Witness's until a minute ago, and people in the rows are still glancing at it. Nobody looks at the other. From here, behind the dais, it is the only chair in the hall you can see the whole of.
>
> The chair nearest the glass is the honored one. Its occupant sits very straight, with one hand resting behind them on the cradle, palm flat, as if steadying it. Everyone else in the hall is shifting, whispering, craning to see. The hand does not move. The hand is waiting.
>
> The Provost opens the Register to its clean page and calls the first name of the afternoon. A candidate steps out of the line along the wall and comes toward the dais with a folio under one arm. It is you, from the front, the way the glass saw you. You look more certain than you remember feeling.
>
> 'By the Six Schools and the sphere that binds them...'
>
> The sphere hums at being named. Then it lets go of you, and the hall is still again, and {fragment_name} is the only part of the sphere that is warm.

**1. Stay a while.**

You stay until the warmth is the only thing in the room you can feel. Then you go back out into the stillness.

*sets `angle_1_seen` (Eternal); lore `the_first_angle`.*

### I-8: As Read

#### As Read

`chronicle_as_read`

**When:** the first won fight against the forces of a seat that is Corrupted in this reading, in any reading. Once per save. Not at the flip itself: the flip happens in the world tick, wherever the party is, and `CorruptionSpread` already reveals the next Astrologer hint at that moment (`DossierService.RevealNextHint`). So this beat reveals no hint of its own; it shows the hand instead. Because borrowed language fires on any fight with a corrupted seat's forces, I-2 always comes first, in that fight or an earlier one.

> The seat of {archmage_full} has fallen to the Astrologer's reading, and its soldiers have a new name: {corrupted_faction}. When the field is quiet you search the officer's coat for orders and find instead an envelope of heavy paper, sealed in wax the blue of a clear night sky.
>
> It is addressed to no one. It has been carried a long time; the corners are soft. Inside, on a single card, two words in a small, upright, patient hand:
>
> "As read."
>
> You know the hand. It is the hand the Register used for words that were not the speaker's own.
>
> 'Be it recorded,' the Register says, very quietly, 'that the hand... matches.'

**1. Keep the card.**

It weighs nothing. You put it inside the Register, between two pages, and the Register lets you, and does not say a word for the rest of the day. It has never been silent for so long.

*sets `chronicle_as_read` (Eternal); lore `as_read`.*

**2. Burn it.**

The card will not catch. It was not written to burn; it was written to be found. You keep it, in the end, inside the Register, which says nothing at all.

*sets `chronicle_as_read` (Eternal); lore `as_read`.*

### I-9: The Examiner, first report

#### A Report to the Examiner

`chronicle_examiner_report_1`

**When:** a click on the hall that shows nothing else, once angle 1 has been seen: like the resting panel, it is a fallback (v1.0.3), so a click that places a fragment plays its angle first. Compendium 3.4, stage 1. Reports 2 and 3 belong to Parts II and III (outline II-7, III-5); the nod completes at the Gathering (W6). The quest "Begin When the Bell Stills" logs it.

> At the foot of the dais the Examiner is still caught in her nod, the one that is for you.
>
> You find the place on the examination floor where you stood that morning, at the distance she likes candidates to keep, and you stand in it. It seems like the right place to report from. She would want it done properly.

**1. Report the fragment.**

You tell her where it fell, what guarded it, and how it came home. You keep it brief, because she would. Under your arm the Register writes one word, "Reported", and underlines it. When you finish, you would swear her chin is a hair lower than it was. You could not swear to it before the board.

*sets `examiner_report_1` (Eternal).*

**2. Report the world.**

You tell her what the world believes: that the seat fell, that the class died, that no one came out of the hall. You tell her that you did. The nod does not change. But it is, you decide, a hair further along than it was.

*sets `examiner_report_1` (Eternal).*

**3. Stand there a while.**

You say nothing. The bell's note hangs overhead and her nod hangs in front of you. When you leave, you would swear it is a hair further along, and you could not say what you did to earn it.

*sets `examiner_report_1` (Eternal).*

**Quest: Begin When the Bell Stills** (`q_begin_when_the_bell_stills`, Eternal, Story; shown from `angle_1_seen`)

*The Examiner is frozen at the foot of the dais in the middle of a nod, and the nod is for you. She keeps her opinion until the board has had theirs. Report to her when there is something to report.*

1. Report to the Examiner (`examiner_report_1`)
2. Report again, when there is more to tell (`examiner_report_2`)
3. Report a third time (`examiner_report_3`)
4. The nod completes (`examiner_nod_complete`)

Reward lore `the_examiners_opinion`. The compendium makes this the one companion-style arc that is secretly Eternal: the nod reads from Eternal flags, never the cycle.

### I-10: The Sky Re-reads Itself

#### The Sky Re-reads Itself

`chronicle_sky_rereads`

**When:** the first campus scene of the first new reading, whatever ended the last one. Once per save. The existing explain bark `cycle.first_unmaking` still fires; it carries the rule text, so this panel does not repeat its line.

> {unmaking_opening}
>
> From the edge of the Anchorhold you watch the reading close. It does not burn or fall. It closes the way water closes over a dropped stone: the kingdoms first, then the roads between them, then the faces you knew, smoothing over until the surface shows nothing at all but the sky, which has already begun to write again.
>
> Behind you the campus is exactly as you left it. The bell's note. The steam over the refectory. Everything you built is still built.
>
> {new_reading_summary}

**Choice:** Turn the page. *sets `chronicle_sky_rereads` (Eternal); lore `the_new_reading`.*

#### A New Reading

`chronicle_new_reading`

**When:** every later new reading. This is the Register's R2 role ("a short new reading: what carried over, what changed"), one short minute per reading.

> {new_reading_summary}

**Choice:** Turn the page. *sets `new_reading_minuted`.*

#### The World Hardens

`chronicle_world_hardens`

**When:** the first time the player holds a reading open past its Conjunction (`ContinueCampaign`). Once per save. I-10 then waits for the first real unmaking.

> The Conjunction comes, and you do not let the reading go.
>
> Past its Conjunction a reading is out of script, and the script knows it. It comes looking. The roads harden underfoot. The weather sets in like a decision. Every kingdom that was going to fall makes up its mind a little more.
>
> 'The Register has never kept minutes past the end of a reading,' says the Register. 'It will... improvise.'

**Choice:** Hold it open. *sets `chronicle_world_hardens` (Eternal).*

### I-11: Strangers

#### Strangers

`chronicle_strangers`

**When:** in a later reading, the first time a companion known from an earlier reading joins: recruited, granted, or simply in the party when a sortie starts. Once per save. The helmsman, Brannoc Helm, is re-seeded every reading, so in practice this fires at the first sortie of the second reading, with him, unless he has been benched. The Remembrancer's Hall companion is excluded, because they remember. Grants `strangers`.

> {companion_name} looks at you the way people look at someone they have just met: politely, and with nothing behind it.
>
> {strangers_line}
>
> You knew {companion_name} for a whole reading. You know which stories are true, what fear sounds like in that voice, how much sugar goes in the tea. None of it goes the other way.
>
> 'Be it recorded,' the Register says, so quietly that only you can hear it, 'that they were in the timeline. You were in the margin.'

**1. Introduce yourself.**

You say your name. It is repeated back to you politely, the way people repeat a name they expect to forget.

*sets `chronicle_strangers` (Eternal); lore `strangers`.*

## The running world

The base-game seams of canon sheet section 13 that belong to the running world, plus compendium 4.5 and the Saint rewrite owed by canon section 14. They go into the random pools through `patches/encounter_pools_part_one.patch`, so they fire with no new code: three city stories, four road encounters (`generic_encounters.json`, which every region pool and city event district includes) and one ripple. The orthodox sermon is in I-1, and the waking wild belongs to the Warden arc (W4). They use no tokens, because the random-pool paths do not all run `EncounterAssembler`.

### The Refusal

`cs_the_refusal`

*city_stories.* **Seam:** The Fast named once, with the refusal and the turned bowl shown in one scene. **Feeds:** Expansion 1 schism; canon sheet 3.6 practice.

> The almonry keeps its shutters closed and its doors open. Inside there are no benches, only people standing, and an altar that is a wooden bowl as wide as a cartwheel, turned upside down.
>
> One at a time, anyone who wishes to says aloud a thing they want, and then refuses it. 'I want my brother home. I refuse it.' 'I want the rain to stop. I refuse it.' 'I want to be warm.' A long pause. 'I refuse it.' Nobody asks for anything. The Fast never asks.

**1. Say something you want, and refuse it.**

You say it. You will not write down what it was, and neither will the Register, which has turned to a blank page out of something like good manners. The almoner nods to you on your way out, as to one of her own.

*sets `cs_refusal_spoken`; lore `the_refusal`.*

**2. Stand at the back and listen.**

You listen to a town refuse what it wants for as long as it takes the light to cross the floor. It is the most honest thing you have heard since you left the margin.

*lore `the_refusal`.*

**3. Leave quietly.**

Nobody turns. Leaving quietly is also a kind of refusal.

### A Refusal Repaid

`cs_refusal_repaid`

*city_stories.* **Seam:** A refusal repaid; the Six Houses send someone to look. **Feeds:** Expansion 1 schism and the Theurge.

> The almoner of this town has refused warmth at the winter refusal for thirty-one years, as the rite asks, and kept her almonry's hearth cold through every winter to prove it. At the last refusal, the morning after she spoke it, the snow melted off her roof and nowhere else in town. Nothing has settled there since: not snow, not frost, not even the dew.
>
> Two strangers in undyed cloth arrived from one of the Six Houses yesterday to look at it. Nobody here is sure whether they came to bless the almonry or to close it.

**1. Ask the almoner what she thinks it means.**

'That I was heard,' she says. 'Which is the one thing the Fast has always said does not happen. We do not ask. We refuse.' She looks up at her roof. 'Something is answering anyway. I would like to know who.'

*lore `a_refusal_repaid`.*

**2. Ask the strangers.**

They are polite, and tell you nothing, and write your name down. One of them asks, very casually, whether you have refused anything lately.

*lore `a_refusal_repaid`.*

**3. Leave them to it.**

Behind you, a little steam rises off the almonry roof into the cold, like breath.

### The Righted Bowls

`cs_righted_bowls`

*city_stories.* **Seam:** Villagers leaving offerings to the one who opened the sky, in righted bowls. **Feeds:** Expansion 1 revolts and schism; evidence for Kassian's reading (canon 4.5).

> Behind the tannery, where the almoner does not walk, someone has put up a shelf of bowls. Every one of them is the right way up, which in this country is a thing you do only for the dead. Every one has something in it: a heel of bread, a spoon of honey, a copper.
>
> 'For the one who opened the sky,' says the boy minding them, when you ask. 'The almoner says it was a feast and we're paying for it. My nan says it was a door, and somebody held it open for us, and you leave a little something for whoever holds a door.' He shrugs. 'The almoner says that's setting the table for the dead. My nan says the dead get hungry too.'

**1. Leave a coin in a bowl.**

The boy thanks you on behalf of whoever it was. The Register, under your arm, says nothing at all, which is how you know it disapproves.

*lore `the_righted_bowl`; gold -1.*

**2. Ask who opened the sky.**

'Nobody knows,' says the boy. 'That's why you leave something. In case.'

*lore `the_righted_bowl`.*

**3. Walk on.**

Behind you, the boy straightens a bowl that did not need straightening.

### The Lean Barn

`lean_barn`

*generic_encounters.* **Seam:** A locked lean barn beside a hungry village. **Feeds:** Expansion 1 revolts.

> At the edge of the village stands the biggest building in it: a stone barn with an iron door and a turned bowl carved over the lintel. A lean barn of the Fast, full to the rafters with a refused tenth. Two of the Order of the Tenth sit outside it in undyed cloth, staves across their knees.
>
> The village is thin. Not starving. Thin, the way people get in a lean year that has not yet decided to be a famine.

**1. Ask the guards when the barn opens.**

'In famine,' says the older one. 'Not before. That is the whole of the rule, and it is why there is anything in there at all.' He is not wrong. He is not entirely right, either, and from the look of him he knows it.

*lore `the_lean_barns`.*

**2. Leave the village some coin (10 gold).**

The reeve takes it without a word and walks it straight past the barn to the miller.

*lore `the_lean_barns`; gold -10.*

**3. Move on.**

The guards do not watch you go. They are watching the village.

### A Wild Talent

`wild_talent`

*generic_encounters.* **Seam:** A farm child with unschooled magic near a leak, and nowhere to send her. **Feeds:** Expansion 1 revolts and the Battle Mage; evidence for Kassian's reading (canon 4.5).

> A farm wagon has stopped in the road, and a crowd with it. In the back sits a girl of nine or ten, very still, holding a cup of water that is boiling in her hands. It does not burn her. It has not stopped boiling since breakfast.
>
> 'Since the sky broke,' says her father, to anyone. 'Since the thing in the hills. Before that she was ordinary.' He is taking her to the reeve. The reeve will want to send her to a school, and the father wants to know which one, because the only school anyone has heard of fell at Commencement.

**1. Show her how to let it cool.**

You kneel in the wagon bed and show her the first exercise in the Academy's first book: breathe out, and let it go with the breath. The cup goes still. She looks at you as if you had done a miracle, and you think of the Examiner, who would have called it adequate.

*lore `wild_talents`.*

**2. Tell the father there is no school to send her to.**

He knew. He wanted to hear it from someone who would know. He turns the wagon toward home, and behind him the girl's cup goes on boiling.

*lore `wild_talents`.*

**3. Move on.**

The crowd closes around the wagon. Nobody in it knows what to do either.

### Something from the Old Books

`old_bestiary_sighting`

*generic_encounters.* **Seam:** A creature the stories say died out at the Collapse, seen near a leak. No fight. **Feeds:** Expansion 1 hunts; keeps both readings alive (the hungry arriving, the wild waking).

> At dusk, near the wound in the hills, something crosses the road ahead of you: tall as a horse, pale as frost, with too many joints in its legs and a heron's head carried very high. It does not hurry. It looks at you once, without fear, and steps off the road into the dark.
>
> In the next village they know what it was before you have finished describing it. Their grandmothers' stories had a name for it, and the stories said the last of them died when the Seal was forged.

**1. Ask what the stories said.**

Two old men answer at once, and disagree. One says the stories called it hungry: one of the things that came through at the Collapse, back for more now that the door is open. The other says the stories called it shy: one of the things that hid when the world went lean, coming out now there is something to eat. They have not agreed about it since they were boys.

*lore `the_old_bestiary`.*

**2. Follow its tracks.**

The tracks go a hundred paces into the trees and stop, as if it had stepped up onto something that was not there. You stand in the spot a while. Nothing happens.

*lore `the_old_bestiary`; steps -1.*

**3. Keep moving.**

You keep moving. Something in the trees keeps pace for a while, and then does not.

### A Face You Cannot Keep

`concord_glamour`

*generic_encounters.* **Seam:** A Concord broker whose glamour-work nobody can name. **Feeds:** Expansion 2, the Illusionist.

> A broker of the Veiled Concord sits across a table from you in a back room that smells of candle wax and wet wool, and names a price for something you have not yet told anyone you were carrying.
>
> The broker is easy to talk to. You will remember the conversation for the rest of your life. You will not remember the face. Even now, looking straight at it, you cannot keep it: it slides off your attention like rain off oilcloth. It is not an enchantment. You know enchantments. It is not anything any school you know would put a name to.

**1. Ask what the working is called.**

'Manners,' says the broker, and smiles, probably.

*lore `the_unnamed_glamour`.*

**2. Look harder.**

You hold your attention on the broker's face until your eyes water and your head aches. For a moment you have it. Then it is gone, and the broker is politely waiting for you to finish.

*lore `the_unnamed_glamour`; hull -2.*

**3. Decline, and leave.**

Out in the street you try to describe the broker to the Register, and find you can describe the room, and the table, and the broker's hands, and nothing else.

### Overheard

`ripple_borrowed_overheard`

*ripples.* **Seam:** Compendium 4.5: an ordinary conversation where one speaker borrows Kassian's diction. **Feeds:** Systemic borrowed language (I-2) in the overworld. **Gate:** `qe_corruption_advanced_lv2`.

> Two farmers at the next table in the taproom are arguing about a fence, the way farmers do, until one of them says: 'There is no need to hurry. This was read a long time ago.'
>
> His friend stops with the cup halfway to his mouth. The farmer who said it looks surprised too, as if someone else had used his mouth to say it, which in a way is what happened. They go back to the fence. Neither of them mentions it again.

**1. Open the Register.**

It is ahead of you. The line is already there on a fresh page, in a small, upright, patient hand. Not the farmer's.

*lore `borrowed_language`.*

**2. Buy the farmer a drink.**

He accepts, and talks about the fence, and says nothing strange again. When you leave he is still turning the cup in his hands, as if trying to remember what it was he said.

**3. Leave.**

Behind you, the argument about the fence goes on, in the farmers' own words.

### The Saint of Small Repairs

`cs_saint_of_small_repairs`

*city_stories, rewrite.* Replaces the DRAFT entry in `city_stories.json`. Same id, title and choice effects, so saves and flags are unaffected. The bowl is upright, as folk shrines keep them; the Fast's altars keep theirs turned down.

> There is a shrine here to a saint the Fast does not count: the Saint of Small Repairs, patron of mended handles, patched roofs, and apologies delivered late but delivered. The almoner will tell you, kindly, that there is no such saint. The street keeps her anyway.
>
> Her offering bowl sits the right way up, as folk shrines do, and it holds broken things: a cracked cup, a hinge, a doll with one arm. The shrine-keeper takes them home each night and mends them, and by dawn they are back on the steps they came from. She looks as if she has not slept since the Sundering.

**1. Leave gold in the bowl (15 gold)**

She buys solder and thread with it, which is to say she buys the street another week.

*sets `cs_shrine_tended`; gold -15.*

**2. Spend the evening mending beside her**

Your hands learn six small skills and one large one: how to fix a thing without asking whose fault the breaking was.

*sets `cs_shrine_tended`.*

**3. Leave a broken thing of your own**

By dawn it is on the step of the inn where you slept, whole. You did not tell anyone where you were staying.

## Canon changes made while writing

1. **Borrowed language is literal.** The Register writes what is said in the hand of whoever says it; when a Keeper or a corrupted mouth speaks Kassian's words, they come out in his hand: small, upright, patient.
2. **First contact arrives by Sending,** each in its seat's manner. Hess sends nothing; she is on the road. A Corrupted seat's Sending speaks his words. A Corrupted Hess sends nothing at all, and her crows wait on the fences.
3. **Hess did not see you die.** She walked out before the wards broke; the crows told her.
4. **Wenna** has finished every sentence since Commencement, very carefully, and corrects the tense of your greeting: "Are."
5. **Ondria** has poured you a measure every night since Commencement.
6. **Bram** fitted your practical's apparatus himself and has the round-by-round in his notebook.
7. **A fragment brought home goes into its frozen self** in the breaking sphere. Returned pieces are the only warm parts of the sphere.
8. **Angle 1:** from inside the sphere, the honored chair's occupant rests one hand on the cradle behind them, palm flat, waiting.
9. **Each declaration is a new line** in the teacher's hand, under the line that stopped. The stopped line still stops; the finale finishes it.
10. **The clause ends "into the discipline of the {School}s"** (PI-7).
11. **"As read."** is carried, sealed in wax of sealed-sky blue, by the officers of a fallen seat.
12. **Brannoc Helm** greets you word for word at the start of every reading.
13. **The Fast in the running world:** the refusal service; the Order of the Tenth guarding lean barns; a refusal repaid and the Six Houses sending someone to look; folk shrines righting bowls for "the one who opened the sky". A creature from the old books carries both readings, hungry and shy. A Concord broker wears a glamour no school can name.

Canon sheet v1.5 records these as ruled.

## Appendix A: Beats

Every beat, in the order the scheduler evaluates them. A group is a set of alternatives: at most one fires per raise. Immediate means the caller shows the panel at once; everything else is queued for the next quiet moment. Part I opens when `prologue_complete` is first seen; every later beat requires `chronicle_part_1`, so none can fire during the prologue.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `i0_part_one` | `on_scene_ready` | (any); requires `prologue_complete` | (flags only) | Eternal, `chronicle_part_1` |  |
| `i1_news_of_the_fall` | `on_settlement_enter` | home=false; requires `chronicle_part_1` | `chronicle_news_of_the_fall` | Eternal, `chronicle_news_of_the_fall` | lore `news_of_the_fall` |
| `i2_borrowed_language` | `on_combat_start` | borrowed=true, prologue=false | bark `enemy.borrowed` | Timeline, every time |  |
| `i2_borrowed_words` | `on_combat_end` | borrowed=true, prologue=false; requires `chronicle_part_1` | `chronicle_borrowed_words` | Eternal, `chronicle_borrowed_words` | lore `borrowed_language` |
| `i3c_first_contact_corrupted_hess` | `on_forces_met` | archmage=hess, corrupted=true | `chronicle_first_contact_corrupted_hess` | Timeline, `first_contact_{archmage}` | group first_contact; also Eternal `chronicle_first_contact_{archmage}` |
| `i3c_first_contact_corrupted` | `on_forces_met` | corrupted=true | `chronicle_first_contact_corrupted` | Timeline, `first_contact_{archmage}` | group first_contact; also Eternal `chronicle_first_contact_{archmage}` |
| `i4_nearest_the_sphere` | `on_forces_met` | coconspirator=true, corrupted=false | `chronicle_nearest_the_sphere` | Timeline, `first_contact_{archmage}` | group first_contact; also Eternal `chronicle_nearest_the_sphere`, `chronicle_first_contact_{archmage}`; lore `the_one_nearest_the_sphere` |
| `i3_first_contact` | `on_forces_met` | coconspirator=false, corrupted=false | `chronicle_first_contact_{archmage}` | Timeline, `first_contact_{archmage}` | group first_contact; also Eternal `chronicle_first_contact_{archmage}` |
| `i5_conferral` | `on_declaration` | (any) | `chronicle_conferral` | Timeline, every time | immediate |
| `i5_first_declaration` | `on_declaration` | first=true | (flags only) | Eternal, `chronicle_first_declaration` |  |
| `i5_intention_answered` | `on_declaration` | answered=true | (flags only) | Eternal, `chronicle_intention_answered` |  |
| `i6_shrapnel` | `on_shard_zone` | (any); requires `chronicle_part_1` | bark `strategic.first_shard_zone` | Eternal, `chronicle_shrapnel` | lore `the_shrapnel` |
| `c2_angle_1` | `on_hall` | pending=true, placed=0 | `chronicle_angle_1` | Eternal, `angle_1_seen` | group hall; immediate; also Eternal `fragment_{pending_fragment}_placed` |
| `c2_examiner_report_1` | `on_hall` | (any); requires `angle_1_seen` | `chronicle_examiner_report_1` | Eternal, `examiner_report_1` | group hall; immediate; fallback |
| `c2_rest` | `on_hall` | (any) | `chronicle_ceremony_hall` | Timeline, every time | group hall; immediate; fallback |
| `i8_as_read` | `on_combat_end` | won=true, corrupted_seat=true, prologue=false | `chronicle_as_read` | Eternal, `chronicle_as_read` | lore `as_read` |
| `i10_sky_rereads` | `on_new_reading` | (any) | `chronicle_sky_rereads` | Eternal, `chronicle_sky_rereads` | group new_reading; also timeline `new_reading_minuted`; lore `the_new_reading` |
| `i10b_new_reading` | `on_new_reading` | (any) | `chronicle_new_reading` | Timeline, `new_reading_minuted` | group new_reading |
| `i10c_world_hardens` | `on_continue` | (any) | `chronicle_world_hardens` | Eternal, `chronicle_world_hardens` |  |
| `i11_strangers` | `on_companion_join` | known=true, anchored=false | `chronicle_strangers` | Eternal, `chronicle_strangers` | lore `strangers` |

## Appendix B: Lines

Token values the scheduler picks by argument: the first line whose conditions all match wins, and the fallback comes last. A line may hold tokens of its own.

**remembrance (I-3, I-4): the Register's aside on a repeat reading**

- *beat=first_contact, archmage=wenna, remembered=true:* Under your arm, the Register murmurs: 'This Sending is on file. Word for word, every comma. She does not remember sending it. The Register... does.'
- *beat=first_contact, archmage=aurel, remembered=true:* 'On file,' the Register murmurs. 'He corrected the same number last time. He does not know there was a last time. The Register has decided not to... annotate.'
- *beat=first_contact, archmage=hess, remembered=true:* 'On file,' the Register murmurs. 'The same stone. The same apple. The Register suspects she would not be... surprised.'
- *beat=first_contact, archmage=joren, remembered=true:* 'On file,' the Register murmurs. 'The storm said the same thing last time, in the same borrowed words. The Register has both... copies.'
- *beat=first_contact, archmage=namer, remembered=true:* 'On file,' the Register murmurs. 'Seven layers last time. Seven again. The Namer does not know there was a last time. The Register finds that... architectural.'
- *beat=first_contact, archmage=conductor, remembered=true:* 'On file,' the Register murmurs. 'She poured for you last time, too. She does not remember. The dead might.'
- *beat=first_contact, archmage=engineer, remembered=true:* 'On file,' the Register murmurs. 'He wrote it down last time. The notebook is new. The note is the same.'
- *beat=nearest, remembered=true:* 'On file,' the Register murmurs. 'Ended by the sender last time too, at the same word. The Register has... underlined it.'
- *beat=corrupted, remembered=true:* 'On file,' the Register murmurs. 'The words were borrowed last time as well. From the same... lender.'
- *fallback:* (empty)

**traitor_meeting_line (I-4): each possible traitor**

- *archmage=aurel:* 'I aimed past you,' says Aurel Pendry. 'I have been over the line every night since, and the line is correct. It should have reached her. It reached you. And now you are on the road, which means somewhere in my arithmetic there is a fourth error.' A breath. 'Do not make me find it.'
- *archmage=joren:* 'The storm said you were dead,' says Joren Kall. 'It said it in his words, like everything it says now. I believed it. I am so tired of believing it.' Something in the Sending rumbles, and he stops it. 'Don't come looking for me.'
- *archmage=namer:* 'You were not supposed to be standing there,' says Cael Morn. 'It was supposed to be her. That was the whole of the design.' A pause, very precise. 'Sit down. Somewhere else, this time.'
- *archmage=conductor:* 'I poured for you, love,' says Ondria Vell. 'Every night. It was mine to pour, and I knew it was.' The glass goes down, hard. 'Don't you make me pour it back.'
- *archmage=engineer:* 'No. No, I measured it,' says Bram Korro. 'It hit you. I watched it hit you, I wrote it down, it's on page...' Pages, fast. 'That wasn't supposed to... Don't. I'll have to measure it again.'
- *fallback:* 'Don't,' says the voice. 'Don't look at me like that.'

**practical_name (Bram's first contact)**

- *practical=elementalist:* the Frost Plate
- *practical=arcanist:* the Proving Coil
- *practical=chronomancer:* the Swing Arm
- *practical=enchanter:* the Walking Frame
- *practical=necromancer:* the Dummy Rack
- *practical=druid:* the Tiller
- *practical=tinker:* the Target Frame
- *practical=adept:* the Caster Arm
- *fallback:* the apparatus

**faculty_manner (I-5): how each teacher speaks the clause**

- *faculty=aurel:* Master Aurel Pendry reads the clause from his own copy of the rite. He has annotated it, naturally, and corrected two of its words. For you, he reads the originals.
- *faculty=hess:* Hess will not stand at the lectern. She stands in the doorway, where she can see out, and says the clause the way she says everything: as if the land had already said it and she is only agreeing.
- *faculty=joren:* Joren Kall speaks the clause, and the storm in him says it too, half a breath behind. For once they say the same thing.
- *faculty=namer:* Cael Morn speaks the clause in seven layers. You hear the first. The Register, which hears everything said in its presence, writes all seven, very small.
- *faculty=conductor:* Ondria Vell pours a measure before she begins and sets it on the lectern beside the book, for whoever was supposed to be speaking instead.
- *faculty=engineer:* Bram Korro reads the clause off a card he wrote it on, checks the card twice, gets it right the first time, and is visibly surprised.
- *fallback:* {faculty_name} has never spoken the rite before, and speaks it carefully, as if carrying something full to the brim.

**school_plural (I-5)**

- *school=adept:* Adepts
- *school=elementalist:* Elementalists
- *school=arcanist:* Arcanists
- *school=chronomancer:* Chronomancers
- *school=enchanter:* Enchanters
- *school=necromancer:* Necromancers
- *school=druid:* Druids
- *school=tinker:* Tinkers

**intention_callback (I-5): the R7b callback**

- *shape=match, school=elementalist:* In the margin, in your own hand from the morning of Commencement: "Stated intention: {intended}." The Register inks the note into the line, slowly, as if it might smudge. 'As intended,' it says. 'Let it be written...' 'The Frost Plate,' it adds, 'is to be informed. The Register will see to it.'
- *shape=match, school=arcanist:* In the margin, in your own hand from the morning of Commencement: "Stated intention: {intended}." The Register inks the note into the line, slowly, as if it might smudge. 'As intended,' it says. 'Let it be written...' 'The Proving Coil mends everything,' it adds. 'Not this. This is in ink.'
- *shape=match, school=chronomancer:* In the margin, in your own hand from the morning of Commencement: "Stated intention: {intended}." The Register inks the note into the line, slowly, as if it might smudge. 'As intended,' it says. 'Let it be written...' 'Set down before it was needed,' it adds. 'The Examiner would approve. The Examiner is, technically, still approving.'
- *shape=match, school=enchanter:* In the margin, in your own hand from the morning of Commencement: "Stated intention: {intended}." The Register inks the note into the line, slowly, as if it might smudge. 'As intended,' it says. 'Let it be written...' 'The Register notes that the floor has, at last, been made... expensive.'
- *shape=match, school=necromancer:* In the margin, in your own hand from the morning of Commencement: "Stated intention: {intended}." The Register inks the note into the line, slowly, as if it might smudge. 'As intended,' it says. 'Let it be written...' 'The Register records the attendance of the candidate, the faculty, and an unknown number of... others.'
- *shape=match, school=druid:* In the margin, in your own hand from the morning of Commencement: "Stated intention: {intended}." The Register inks the note into the line, slowly, as if it might smudge. 'As intended,' it says. 'Let it be written...' 'On a stone floor, too,' it adds. 'Noted.'
- *shape=match, school=tinker:* In the margin, in your own hand from the morning of Commencement: "Stated intention: {intended}." The Register inks the note into the line, slowly, as if it might smudge. 'As intended,' it says. 'Let it be written...' 'Master Korro will want this in writing,' it adds. 'He has it.'
- *shape=match:* In the margin, in your own hand from the morning of Commencement: "Stated intention: {intended}." The Register inks the note into the line, slowly, as if it might smudge. 'As intended,' it says. 'Let it be written...'
- *shape=differs_lost:* In the margin, in your own hand from the morning of Commencement: "Stated intention: {intended}." 'There is no one left in this reading to teach the {intended_plural},' the Register says. 'The minutes will show that it was not for want of... intending.'
- *shape=adept:* In the margin, in your own hand from the morning of Commencement: "Stated intention: Adept." 'The school nobody stays in,' the Register says, in a fair copy of the Examiner's voice. 'Procedurally, this was foreseen.'
- *shape=differs:* In the margin, in your own hand from the morning of Commencement: "Stated intention: {intended}." The Register reads it twice and leaves it where it is. 'Entered among the {declared_plural},' it says. 'The margin will stand. Margins are where the board keeps the things it means to ignore.' In the ceremony hall, the folio you sat still hangs at knee height. It does not seem to mind.
- *shape=unstated:* Beside the line the margin holds only your own hand from that morning: "Stated intention: none given." 'No intention was entered,' says the Register. 'The board would have argued for an hour. Let it be written...'
- *shape=later:* Beside the line, your note from the morning of Commencement has waited a long time: "Stated intention: {intended}." The Register strikes it through and writes it again beside the line, in ink. 'As intended,' it says. 'Eventually.'
- *fallback:* (empty)

**fragment_name (I-7)**

- *fragment=primal:* the Primal Shard
- *fragment=axiom:* the Axiom Stone
- *fragment=moment:* the Moment Eternal
- *fragment=binding:* the Binding Thread
- *fragment=schema:* the Schema Core
- *fragment=deathless:* the Deathless Covenant

**fragment_frame (I-7, and W4's angles): how each fragment tells it**

- *fragment=primal:* The Primal Shard tells it as weather. Every person in the hall becomes a pressure, every glance a shift of wind, and what is about to happen is a front coming in low and fast that nobody has looked up to see.
- *fragment=axiom:* The Axiom Stone tells it as a proof. The hall lays itself out as a diagram, every figure lettered, every line between them a step in the argument, and the conclusion already written at the bottom before you reach it. One line of the proof has been struck out. You can still read it through the strike.
- *fragment=moment:* The Moment Eternal tells it as the instant itself. It does not render or explain. It slows the hall to the pace of the Second, so that you could walk between the people in it, and it lets you look for as long as you like. It is home. It is in no hurry.
- *fragment=binding:* The Binding Thread tells it as the threads between everyone in the hall: who owed whom, who loved whom, who was afraid of whom. Every bond is a line of light, and the hall is a loom strung so tight it hums. Some of the threads have been cut already. Some have been tied that should not have been.
- *fragment=schema:* The Schema Core tells it as a blueprint. The hall comes back in pale lines on dark paper: walls, wards, the dais, the cradle, every figure drawn as a part with a purpose, and the moving parts marked. It is very clear what everything was for. It is less clear who drew it.
- *fragment=deathless:* The Deathless Covenant does not show it to you. It lets the dead of the hall tell it: the class that died in the running world, speaking all at once and then one at a time, the way the dead do when someone finally asks. Some of them say your name. They are not unkind about it.

**hall_state (C2): the warm pieces**

- *home=0:* Nothing in the sphere is warm.
- *home=1:* One of its six pieces is warm.
- *home=2:* Two of its six pieces are warm.
- *home=3:* Three of its six pieces are warm.
- *home=4:* Four of its six pieces are warm.
- *home=5:* Five of its six pieces are warm.
- *home=6:* All six of its pieces are warm, and the sphere is still breaking. Nobody has told it that it can stop.

**unmaking_opening (I-10): how the last reading ended**

- *outcome=Abandoned:* The Conjunction comes, and you let the reading go. Or it lets go of you; at the end it is hard to say which.
- *outcome=ConvergenceDefeat:* The blow does not land. The anchor takes you back before it can, the way it always will, and the reading goes on without you for one more breath, and closes.
- *outcome=Victory:* You let it rest. It has earned that.
- *outcome=CorruptionLoss:* The reading closes over the map faster than you can cross it. Before it can close over you, the anchor takes you back through the door.
- *fallback:* The reading ends.

**new_reading_summary (I-10): the new-reading minute**

- *fallback:* 'A new reading,' says the Register. 'The sky has rewritten the...' It stops, and starts again, the way it always does. 'The minutes of the {previous_ordinal} reading are closed. Carried into this one: the campus, the guild's essence and its mastery, the Regalia, and every name the Register holds. Struck through: the kingdoms, the roads, and everyone on them. The door opens onto {door_region} this time.' {echo_note}

**ordinal (I-10)**

- *n=1:* first
- *n=2:* second
- *n=3:* third
- *n=4:* fourth
- *n=5:* fifth
- *n=6:* sixth
- *n=7:* seventh
- *n=8:* eighth
- *n=9:* ninth
- *n=10:* tenth
- *n=11:* eleventh
- *n=12:* twelfth
- *fallback:* last

**echo_note (I-10)**

- *echoes=true:* A pause. 'Something of the last reading has been left in this one. The Register cannot say where. Only that it is... there.'
- *fallback:* (empty)

**strangers_line (I-11)**

- *companion=brannoc_helm, remembered=true:* 'Brannoc Helm,' he says, and puts out a hand like a plank. 'I walk the castle. Never asked where to, and I'm not about to start. Where to?' It is, word for word, what he said on the first morning of the first reading. The Register has it on file. Behind him, on the Helm rail, there is a scratch, north by a hair, that he does not seem to know is there.
- *companion=brannoc_helm:* 'Brannoc Helm,' he says, and puts out a hand like a plank. 'I walk the castle. Never asked where to, and I'm not about to start. Where to?' It is, word for word, what he said on the first morning of the first reading. The Register has it on file.
- *fallback:* 'Have we met?' {companion_name} asks, and means it kindly.

## Appendix C: Register barks

Two new keys, appended to `Data/Register/barks.json`. Neither collides with `barks.json` or the prologue's keys.

**`enemy.borrowed`** (comment, cooldown 240), titled "In another hand". Raised by `on_combat_start` with borrowed=true (beat `i2_borrowed_language`).

1. 'It was not broken. It was opened.'
2. 'I am not changing what happens. I am changing where you are standing when it does.'
3. 'There is no need to hurry. This was read a long time ago.'
4. 'A tourniquet saves the limb for an hour. Leave it on for three hundred years and you have saved nothing but the knot.'
5. 'Stand where you are written.' A pause, as if reading further down the page. 'Stand where you are.'

**`strategic.first_shard_zone`** (explain, once), titled "Shrapnel". Raised by `on_shard_zone` (beat `i6_shrapnel`).

1. A piece of the sphere came down here, hot, and it has been... leaking ever since. The ground around it is the wound. The Register would prefer not to describe the rest.

The five borrowed lines are Kassian's sentences, word for word, including his "I". The last is what his script says to a square it cannot read: it looks further down the page, finds nothing, and settles for where you are. The same line is the corrupted first contact. In the prologue `PrologueMode` drops both keys.

## Appendix D: Tokens

Filled before a panel shows. An unfilled token stays literal on screen, so a gap is visible. Global tokens work in every panel; the rest only where the beat declares them. Line tokens map to keys through the story file's `lineTokens`.

| Token | Kind | Source | Fallback |
|---|---|---|---|
| `{wizard_name}` | global | GuildSaveData.WizardName | the candidate |
| `{guild_name}` | global | EternalLedger.GuildName | the guild |
| `{traitor_full}` | global | fullName of the pinned co-conspirator (C3) | one of the archmagi |
| `{traitor_short}` | global | callName of the pinned co-conspirator (C3) | the traitor |
| `{settlement_name}` | arg | WorldSettlement.Name | The town |
| `{companion_name}` | arg | the joining companion's Name | Your old companion |
| `{archmage_full}` | derived | fullName of the archmage argument (C3) | one of the archmagi |
| `{corrupted_faction}` | derived | corruptedFactionName of the archmage argument | the Astrologer's |
| `{faculty_name}` | derived | the faculty's clean display name: an archmage's fullName or a companion's Name, never the "(arc 2)" / "(allied)" debug suffix that FindFacultySource adds today | someone who stayed |
| `{intended}` | derived | the school named by EternalLedger stated intention (stated_intention_<school>), display name | none given |
| `{door_region}` | derived | the region or kingdom display name of this reading's guild home settlement | somewhere new |
| `{remembrance}` | line | lines key `remembrance`, matched on beat, archmage, remembered | the key's fallback line, if it has one |
| `{traitor_meeting_line}` | line | lines key `traitor_meeting_line`, matched on archmage | the key's fallback line, if it has one |
| `{practical_name}` | line | lines key `practical_name`, matched on practical (the school of this save's prologue_practical_<school> flag) | the key's fallback line, if it has one |
| `{faculty_manner}` | line | lines key `faculty_manner`, matched on faculty | the key's fallback line, if it has one |
| `{declared_plural}` | line | lines key `school_plural`, matched on school (the declared school) | the key's fallback line, if it has one |
| `{intended_plural}` | line | lines key `school_plural`, matched on school (the intended school) | the key's fallback line, if it has one |
| `{intention_callback}` | line | lines key `intention_callback`, matched on shape, school | the key's fallback line, if it has one |
| `{fragment_name}` | line | lines key `fragment_name`, matched on fragment | the key's fallback line, if it has one |
| `{fragment_frame}` | line | lines key `fragment_frame`, matched on fragment | the key's fallback line, if it has one |
| `{hall_state}` | line | lines key `hall_state`, matched on home | the key's fallback line, if it has one |
| `{unmaking_opening}` | line | lines key `unmaking_opening`, matched on outcome | the key's fallback line, if it has one |
| `{new_reading_summary}` | line | lines key `new_reading_summary` | the key's fallback line, if it has one |
| `{previous_ordinal}` | line | lines key `ordinal`, matched on n (reading minus one) | the key's fallback line, if it has one |
| `{echo_note}` | line | lines key `echo_note`, matched on echoes | the key's fallback line, if it has one |
| `{strangers_line}` | line | lines key `strangers_line`, matched on companion | the key's fallback line, if it has one |

## Appendix E: Wiring

C1 (the chronicle scheduler) and C2 (the Ceremony Hall) are specified in `docs/story_wiring_v1.md`, with every hook, raise site and rule, and the one-line engine fixes found while writing. Part I uses the C1 hooks and C2; it needs nothing from C5.

**C3 changes from Part I:** drop `firstContactLine` from the planned archmage fields (first contact is chronicle panels); C3 keeps `callName`, `fullName` and `introBetrayalLine` and the pin. C1 reads the pin for `on_forces_met` (`coconspirator`) and the traitor tokens.

## Appendix F: The package

| Path | What |
|---|---|
| `Data/Encounters/chronicle_part_one.json` | The 21 panels. Loaded by id only. |
| `Data/Story/chronicle_part_one.json` | The scheduler table: 20 beats, 97 lines and the `lineTokens` map. |
| `Data/Quests/chronicle_part_one.json` | Begin When the Bell Stills. |
| `patches/barks_append_part_one.json` | Append both objects to the `barks` array in `Data/Register/barks.json`. |
| `patches/encounter_pools_part_one.patch` | `git apply` from the repo root: the seams, the 4.5 ripple and the Saint rewrite. `git apply --check` is clean on `ac7ad6d`. |

**Lore ids granted** (bodies are W7; until then the Hall of Lore shows the prettified id): `a_refusal_repaid`, `as_read`, `borrowed_language`, `news_of_the_fall`, `strangers`, `the_feast_and_the_bill`, `the_first_angle`, `the_lean_barns`, `the_new_reading`, `the_old_bestiary`, `the_one_nearest_the_sphere`, `the_refusal`, `the_righted_bowl`, `the_shrapnel`, `the_unnamed_glamour`, `wild_talents`.

**Verified by the build:** every panel, choice and quest key is a field of its C# class (read from source, with .NET's camelCase rule); no id, title, quest or bark key collides with `main`, the prologue or the other packages; every hook, `when` key, substitution, `show` target, bark and token resolves, including tokens inside lines, and every line a beat can reach is keyed on something it supplies; every flag a beat or quest waits on is produced somewhere; every lines key has a fallback or full coverage; seat ids, schools, fragment keys and the practical names match `main` and the prologue; the Saint keeps its id, title and choice effects; ASCII only, no em or en dash (literal or escaped), no spaced hyphen, no "tithe", no liturgical loanwords, no clock imagery, no "reset", no discipline "chosen", American spelling. Injected faults are each rejected (`_build/negtest.py`).

**Simulated:** `_build/simulate_p1.py` runs the reference scheduler (`c1_reference.py`, the C1 rules in `docs/story_wiring_v1.md`) over the shipped JSON: one save through every hook, with no token left over.

**Not verified:** nothing has run in Godot, and C1 and C2 do not exist yet. The hook sites are read from code. The pool patch assumes the three pool files are unchanged since `ac7ad6d`.

