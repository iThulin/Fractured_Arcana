# Aurel Pendry: The Unrevisable (archmage arc v1)

**Status:** Ruled 2026-10-15 (every ruling as recommended); drafted 2026-10-14. W5, task 9: Aurel Pendry's resolution arc, built on Wenna's seat kit, with the shadow arc for a save where he is the traitor. Checked against `main` at `ac7ad6d`, Part I v1.0.4, Wenna's arc and the other five seats. **v1.0.1 (2026-10-22, with W7):** three sentences at the gatehouse no longer say its wards are still breaking, which stops being true once Raise the Threshold Wards is done; they hold either way. Package `arc_aurel_v1_0_1.zip`.

**Package:** `arc_aurel_v1_0_1.zip`: three data files and one patch to `resolutions.json`. This doc and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/archmage_arcs_v1.md` (the six seats together, the shared rulings and the shadow rule), `docs/canon_sheet_v1.md` (4.5, 6.5, 7), `docs/quest_hooks_compendium_v1.md` 2.2 and 2.9, `docs/archmage_arc_wenna_v1.md` (the seat kit) and `docs/story_wiring_v1.md` (C1, C3 and C5).

## Summary

Aurel will not let you near the one text he cannot revise until he has seen how you read the ones he can. At the first new moon after first contact he asks for broken workings: a ward failing at a town gate, and a wound where a piece of the sphere came down. Each time, his Sending asks one question: what is it failing to do? The third broken working is Kassian's reading, and at the audience button he shows you his sixty pages on it. Three errors; the second, that Kassian took his rate from the Fast's rolls in the years Wenna emptied them, is fatal to the timetable and maybe not to the conclusion. That keeps Liberation arguable from the other side of Wenna's number fifteen. United, he annotates the spell in the ceremony hall: rushed, never addressed to you, and if it ever finishes casting, it will miss.

**The strongest case against this:** Aurel asks the same question at both trials, so they risk reading as a quiz with one trick: pick the answer about purpose, not mechanism. And the sixty pages are a lecture. Four paragraphs of argument at the audience button is the most expository panel in the arcs.

**The answer:**

1. The question repeating is the method, and his answers teach it: the low answer gets "that is the symptom", the middle one "that is what it was for". By the second trial the player is reading the world the way he does, which is the arc's point. The precise answer sits in a different place on each panel.
2. The lecture is the payoff the canon promised (4.5: "three errors") and it is short: one sentence per error, in his voice, ending on the thing he lies awake on. It is also the only place in the game that argues against Kassian with numbers, which Liberation needs.

**Confidence:** high on voice and canon fit; moderate on the second error as canon (it decides how the Fast's rolls, Wenna's exams and Kassian's timetable relate, so W6 and Part III must agree with it) and on the tuning (arithmetic, not played).

**Cost:** about 3,374 words: 9 panels (2,766), 14 lines (217), the revised audience (275) and one quest (116).

**Needs:** C1 and C5 (`docs/story_wiring_v1.md`), plus two task 9 additions: the `audience` argument on `on_settlement_enter`, and the C3 pin's `coconspirator_aurel` flag for the shadow arc. Until they land nothing here fires except the audience patch, which works today.

## Rulings

**Ruled 2026-10-15:** every ruling below, as recommended. They were accepted with the go-ahead for W4, with no overrules.

**AU-1. A ward and a wound, one of each**

His two trials are a failing ward, on the next town you enter (not the guild home, not an audience), and a wound, on the next shard zone you survey or enter. Either can come first; the second must be the other kind. Both places are on the main loop, so the arc never waits on a rare event.

*Recommended:* yes. *Confidence:* moderate.

**AU-2. The three errors**

One: Kassian never allowed for a reader standing inside the text (the player, and the Erratum). Two: he took his rate from the Fast's dispensation rolls, which emptied for forty years because Wenna struck the clause; fatal to his timetable, undecided for his conclusion, because Wenna's own numbers fall too. Three: he priced the opening once, in lives, and never priced the seep. This is new canon, and Parts II and III and the finale should agree with it.

*Recommended:* yes. *Confidence:* moderate.

**AU-3. Coerce keeps no gate**

"Refuse him entry until he pledges" names the Anchorhold's door, which the player always holds, so unlike Wenna's accession list it needs no flag. The text is unchanged.

*Recommended:* yes. *Confidence:* high.

**AU-4. The annotation is for the finale**

The hour inside sets `aurel_annotation` (this reading). "If it ever finishes casting, it will miss" stays unexplained here; the finale (W6) decides what it means at the Fracture.

*Recommended:* yes. *Confidence:* moderate.

**AU-5. The early answer is the Academy's ward**

In a later reading, once you have sat one of his trials, the ask offers a third answer: you already have a broken working, the Academy's ward, broken from inside, and it is failing to keep out anyone who was already in. It counts as the first trial.

*Recommended:* yes. *Confidence:* moderate to high.

**AU-6. Aurel as the traitor**

When he is the save's co-conspirator, his ask, revelation and hour inside are replaced: the second voice repeats instead of annotating, the sixty pages become "a confession with footnotes", and the arc ends in the ceremony hall in front of his own frozen hand (the shadow arc, below). The trials stay, with one line from the Register on each.

*Recommended:* yes. *Confidence:* moderate.

## How it plays

1. **First contact** (Part I, I-3): two voices, and the chair he miscounts. Sets `first_contact_aurel`.
2. **Broken Workings,** at the next new moon: his Sending asks for two broken workings and names the third. Opens the quest "The Unrevisable".
3. **The trials,** one of each kind, either order: a ward, on the next town you enter; a wound, on the next shard zone you survey or enter. Three answers, worth 20, 25 or 35.
4. **The Sixty Pages,** when you next seek his audience after the second trial, or as soon as unite is open by any road: the three errors, worth 35.
5. **The audience,** revised: Unite now asks for the hour inside instead of describing it; the other verbs as before.
6. **The Annotation,** the next campus scene after he unites: he annotates the spell.
7. **Stops:** once his seat is answered by any verb, or he is Corrupted, the ask and the trials stop. A Corrupted Aurel leaves the arc unfinished, and the quest goes to Unfinished Business.
8. **If he is the traitor,** the shadow arc replaces the ask, the pages and the hour inside.

## The script

Each panel as it ships. Choices follow the panel; the italic line after a result lists what it does. `{tokens}` are filled before the panel shows (Appendix B).

### Broken Workings

`arc_aurel_ask`

**When:** the first new moon after first contact, unless his seat is answered or Corrupted, or he is the traitor. Once per reading, queued. The third choice shows only to a player who has sat one of his trials in an earlier reading, and counts as the first trial.

> A Sending reaches you with two voices in it: Master Aurel Pendry's, and under it, half a breath behind, the quieter one that is also his, annotating.
>
> 'I am told your sentence cannot be revised,' he says. (He is told this by himself, nightly.) 'Very well. I will not try. Not yet. First I want to see how you look at things that can be revised.'
>
> 'Bring me broken workings. The world has been full of them since the hall: wards failing at town gates, and the wounds where the pieces came down, which are workings too, if you have the patience to read them. Find me two. Look at each one until you can tell me what it is failing to do. Not what is wrong with it. What it is failing to do.' (Different question. Most people answer the first.)
>
> 'The third broken working I will supply myself. I have been studying it for twenty years.'
>
> {remembrance}

**1. Agree.**

'Good.' (He means it. Mark the date.) The Sending closes on the sound of a page turning.

**2. 'What is the difference?'**

'A thing that is wrong can be put right,' he says. 'A thing that is failing to do something can be revised. One of those is a repair. The other is a reading.' (He has said this before. He enjoys it every time.)

**3. 'I have one already. The Academy's ward, broken from the inside.'**

A long silence on the line. (Underline. Twice.) 'And what is it failing to do?' he says, and you tell him: it is failing to keep out anyone who was already in. 'Yes,' says Aurel Pendry, very quietly. 'That is precisely what it is failing to do. I will enter it as the first.'

*sway +35 (Aurel); shown only with `chronicle_aurel_revised`; sets `aurel_trial_1_done`.*

### The trials

Two panels; each plays once per reading, as the first or the second trial. The precise answer is the one about what the working was for.

#### A ward at a town gate

`arc_aurel_ward`

**When:** entering any town that is not the guild home and not an audience, after the ask, unless a ward was already one of the two. The title and the last line change with the trial's number (below). Every answer sets `chronicle_aurel_revised` (Eternal).

> As you pass under the gate, Aurel's Sending arrives, both voices at once. He is looking through your eyes at the ward cut into the arch: a ring of old figures, worn smooth, one of them dark.
>
> 'There,' he says. 'Third ring, fourth figure. The town has been patching it with chalk since the hall fell.' (Badly.) 'It has failed every night for a season, and every morning they draw it again, exactly as it was.'
>
> 'Tell me what it is failing to do.'
>
> {shadow}

**1. 'Hold.'**

'That is the symptom,' he says. 'I asked for the failure.' (Try again. Not now.) {trial_followup}

*sway +20 (Aurel); sets `chronicle_aurel_revised` (Eternal).*

**2. 'Keep out what it was drawn against.'**

'Closer,' he says. 'That is what it was for. I asked what it is failing to do.' (Different question.) {trial_followup}

*sway +25 (Aurel); sets `chronicle_aurel_revised` (Eternal).*

**3. 'Fit the town. The town grew past it.'**

A pause on the line. (Underline.) 'Yes,' he says. 'It was drawn around the town as the town was forty years ago. Half the houses stand outside it now. It is not broken. It is out of date, and they keep redrawing it exactly as it was.' {trial_followup}

*sway +35 (Aurel); sets `chronicle_aurel_revised` (Eternal).*

#### A wound

`arc_aurel_wound`

**When:** surveying or entering any shard zone, after the ask, unless a wound was already one of the two.

> At the edge of the wound Aurel's Sending arrives, and for once both of his voices are quiet for a moment.
>
> 'So that is a wound,' he says. 'A piece of the sphere, lying where it fell, doing its school's magic into the ground with nothing to stop it. Everyone calls it a leak. A leak is a failure of a container.' (It is not the container that interests me.)
>
> 'Tell me what it is failing to do.'
>
> {shadow}

**1. 'It isn't failing. It's doing exactly what it was made to do, and nothing is stopping it.'**

'Correct,' he says, and does not sound pleased. 'The Fast says each piece was a refusal: something its maker wanted and set aside. For once the church has the mechanism right. The sphere held the refusals. Take the sphere away and the refusing stops.' (That is the uncomfortable part. Underline it anyway.) {trial_followup}

*sway +35 (Aurel); sets `chronicle_aurel_revised` (Eternal).*

**2. 'Stay shut.'**

'Things that were never shut do not fail to stay shut,' he says. (Look again.) {trial_followup}

*sway +20 (Aurel); sets `chronicle_aurel_revised` (Eternal).*

**3. 'Hold the Seal together.'**

'That was the sphere's work, not the piece's,' he says. 'You are describing the container.' (Everyone does.) {trial_followup}

*sway +25 (Aurel); sets `chronicle_aurel_revised` (Eternal).*

**Titles (`{trial_title}`)**

- *trial 1:* The First Broken Working
- *trial 2:* The Second Broken Working

**Last lines (`{trial_followup}`)**

- *trial 1:* 'One,' he says, and the Sending closes. 'Bring me the other kind.'
- *trial 2:* 'Two,' he says. 'Come and see the third. I have written sixty pages on it, and I would like someone to argue with.'

### The Sixty Pages

`arc_aurel_pages`

**When:** you press Seek Audience with him once the second trial is done, or whenever unite is already open. Shown at once; the audience opens when you close it. When it plays because unite is open, it also enters both trials as done. The third choice shows only to a player who heard the pages in an earlier reading.

> Master Aurel Pendry receives you at his bench, among the disassembled spells of every school, and before you can speak he sets a document on top of them. Sixty pages, close-written, in a shorthand nobody else reads. The margins have margins.
>
> 'The third broken working,' he says. 'His. The reading he broke the Seal for. I have checked his figures for twenty years.' (Twenty-one.) 'There are three errors.'
>
> He turns the pages for you, one finger on each line.
>
> 'The first error: he reads the sky as a text and himself as its reader. He never allowed for a reader standing inside the text.' (I wrote that twenty years ago as a technicality. It has since acquired a face.)
>
> 'The second: his rate. He took it from the Fast's dispensation rolls, which count everyone who asked the church for leave to cast. For forty years most of the world has not asked, because Wenna Aldric struck the clause. He fitted his curve to the years she emptied the rolls, and called her success the world starving. That error is fatal to his timetable.'
>
> 'The third: he priced the opening in lives, once, as if it could be paid once. He never priced the seep, because he cannot read where it stops.'
>
> He closes the document. 'I have not yet decided whether the second is fatal to his conclusion,' he says. 'Wenna's own numbers fall too, and she never asked the church for anything.' (That is the part I lie awake on.) 'Which would you check first?'
>
> {remembrance}

**1. 'The second.'**

'So would I,' he says. 'So I did. Twice.' He slides the document across to you. 'Keep it. I have the original in my head.' (And a copy. And a copy of the copy.) 'Now. The audience.'

*sway +35 (Aurel); sets `chronicle_aurel_pages_heard` (Eternal).*

**2. 'The third.'**

'Nobody checks the third,' he says. 'Everyone wants to know when. Nobody asks where it stops.' (Underline.) He slides the document across. 'Keep it.' 'Now. The audience.'

*sway +35 (Aurel); sets `chronicle_aurel_pages_heard` (Eternal).*

**3. 'The second is fatal to his timetable. You haven't decided about his conclusion.'**

Aurel Pendry looks at you for a long moment, and the second voice says nothing at all, which you have never heard it do. 'I have told no one that,' he says. 'Not in so many words.' He does not ask how. He writes something small in the margin of the sixtieth page and turns it so you can read it: (Reader in the text. See error one.) 'Now. The audience.'

*sway +35 (Aurel); shown only with `chronicle_aurel_pages_heard`; sets `chronicle_aurel_pages_heard` (Eternal).*

### An Audience with The Reviser

`resolution_aurel`

**Replaces** `resolution_aurel` in `Data/Encounters/resolutions.json` (`patches/resolutions_aurel.patch`). What changed: he receives you at the bench, so the audience reads the same after the pages as before them; Unite asks for the hour inside, and the annotation it used to describe moves to the panel that plays it. Coerce, Overthrow and Withdraw are unchanged.

> Master Aurel Pendry receives you at his bench, among the disassembled spells of every school, with his pen set down. You will learn later how rare that is.
>
> 'They say your campus holds a sentence that does not end,' he says. 'A working stopped mid-word, that nobody can get at but you. I have revised every text in this world worth the ink.' (And several that were not.) 'I cannot get at that one.'
>
> He waits. There are no miracles, he has written, only observers who lacked the patience to understand what they were watching. He has been patient a very long time.

**1. Unite: offer him one hour inside the Second**

'One hour,' he says. 'I will need all of it.' (He will need more. He will not ask.) The Annotated Circle pledges to the guild's cause, and he asks to be walked through the edge and into the ceremony hall, to stand in front of the one working he cannot revise.

*resolves: unite.*

**2. Coerce: refuse him entry until he pledges**

His need does the rest. He signs, then revises the agreement's phrasing twice before returning it. Every correction is in your favor. You will spend a long time working out why that frightens you.

*resolves: coerce.*

**3. Overthrow: take his seat by force**

'A rushed draft,' he says of you, not unkindly, and opens the tome. Mid-fight, your own spells will start coming back annotated in his hand.

*resolves: overthrow.*

**4. Withdraw: this is not the day**

He returns to his argument with the page. You were, his posture says, a digression, though he files digressions, and revisits them.

### The Annotation

`arc_aurel_inside`

**When:** the first campus scene after he unites (not when he is the traitor). Once per reading; on a repeat the Register adds an aside. Sets `aurel_annotation` for the finale.

> You walk Aurel Pendry through the edge. He does not look at the bell, or the feast, or the Keepers stopped mid-step in the east doors. He asks for the ceremony hall, and when you bring him there he goes straight to the spell.
>
> It hangs where it has always hung: a line of white fire an arm's length from the place where you stood, running back to {traitor_short}'s hand and pointing past that place, at the lectern. He walks its whole length twice, slowly, the way he reads a page. Then he takes out his shorthand and begins to annotate it.
>
> It takes him most of the hour. When he is done he reads you the last line.
>
> 'Whoever drafted this was rushed,' he says. 'Look where the line ends. It was never addressed to you. And if it ever finishes casting, it will miss.'
>
> {remembrance}

**1. 'Show me your working.'**

He does. It takes another hour, which he does not have, and he takes it anyway. Under your arm the Register copies every annotation in his hand, very small, and at the end adds a line of its own: 'Received.'

**2. Thank him.**

'Do not thank me,' he says. 'Check me.' On the way out he stops under the gatehouse arch, where the wards were broken from inside, and looks at it for a long time without taking out his pen.

### The Register on a repeat reading

`{remembrance}` when a scene repeats an earlier reading's:

**Asides**

- *ask:* 'On file,' the Register murmurs. 'He asked for broken workings last time as well, and corrected the same word in the request.'
- *pages:* 'On file,' the Register murmurs. 'Sixty pages. The same three errors. He has still not decided about the second.'
- *inside:* 'On file,' the Register murmurs. 'The same annotation, in the same order. The last line has not changed.'
- *shadow_ask:* 'On file,' the Register murmurs. 'The second voice repeated him last time, too. Word for word.'
- *shadow_pages:* 'On file,' the Register murmurs. 'The same confession. The same footnotes.'
- *shadow_end:* 'On file,' the Register murmurs. 'He stood in the same place last time, in front of the same hand.'

### The quest: The Unrevisable

`q_resolve_aurel`, Timeline, Story; shown from `aurel_ask_set`.

*Aurel Pendry wants to see how you look at things that can be revised before he lets you near the one thing that cannot. Bring him two broken workings from the world, a ward at a town gate and a wound where a piece came down, and look at each until you can say what it is failing to do. The third broken working is the one he has studied for twenty years.*

1. Bring him the first broken working (`aurel_trial_1_done`).
2. Bring him the second (`aurel_trial_2_done`).
3. Read the sixty pages (`aurel_pages_heard`).
4. Answer the Reviser's seat (`qe_archmage_answered_aurel`).

## The shadow arc (when Aurel is the traitor)

When Aurel is this save's co-conspirator (the C3 pin writes `coconspirator_aurel`), Part I's I-4 is his first contact, and his arc reads as a confession. The trials and their panels stay; a line from the Register recolors each. His ask, his revelation and his hour inside are replaced by the panels below. The arc ends in the ceremony hall with the question every traitor's arc ends on: you opened the wards; what did he show you? United, he answers in penance; coerced, he answers and waits. The ending needs angle 4 (the reading) or Part III, so the player knows to ask.

### The Second Voice

`arc_aurel_shadow_ask`

**When:** as the ask, when he is the traitor. It sets the same flags, so the trials run unchanged.

> A Sending reaches you with two voices in it, as before. This time the second one does not annotate. It only repeats, a little behind, as if checking each word for errors and finding none.
>
> 'I aimed past you,' says Aurel Pendry. (Past you.) 'I have told you that. I find I want to keep telling you, which is not like me.' (Not like me.)
>
> 'You will come to my seat whether I ask or not. So I will ask, and we will both pretend the asking is the part that matters. Bring me broken workings. Two. Wards failing at town gates; the wounds where the pieces came down. Look at each until you can tell me what it is failing to do. I am, it turns out, very good at finding where things fail.' (From the inside.)
>
> 'The third I will supply. I have checked it for twenty years, and it does not fail where I need it to.'
>
> {remembrance}

**1. Agree.**

'Good,' he says, and then, after a moment, with nothing behind it at all: 'Thank you.' The second voice does not repeat it.

**2. 'You opened the wards.'**

'Yes,' he says. (Yes.) 'I have revised that sentence every way I know. It does not improve.' The Sending closes on the sound of a page turning, and then of the same page being turned back.

### The trials, recolored

`{shadow}` in the ward and wound panels, when he is the traitor:

**Lines**

- *ward:* Under your arm the Register notes, in its smallest hand, that the last ward this voice examined so closely was the Academy's, and that it examined it from the inside.
- *wound:* The Register writes the date of the wound beside his words. It is the date of Commencement. It does not remark on it.

### A Confession with Footnotes

`arc_aurel_shadow_pages`

**When:** as the sixty pages, when he is the traitor. Worth the same 35.

> Master Aurel Pendry receives you at his bench, and the sixty pages are already on it, squared to the edge, as if he has been waiting a long time to set them in front of someone.
>
> 'His reading,' he says. 'The third broken working. Three errors. I found every one of them.' (Every one.)
>
> He turns the pages for you, one finger on each line.
>
> 'The first error: he reads the sky as a text and himself as its reader. He never allowed for a reader standing inside the text.' (I wrote that twenty years ago as a technicality. It has since acquired a face.)
>
> 'The second: his rate. He took it from the Fast's dispensation rolls, which count everyone who asked the church for leave to cast. For forty years most of the world has not asked, because Wenna Aldric struck the clause. He fitted his curve to the years she emptied the rolls, and called her success the world starving. That error is fatal to his timetable.'
>
> 'The third: he priced the opening in lives, once, as if it could be paid once. He never priced the seep, because he cannot read where it stops.'
>
> 'Three errors,' he says, 'and not one of them in the ending. I checked. The world narrows more slowly than he says, and it narrows. Wenna's own numbers fall, and she never asked the church for anything.' He closes the document. 'So I opened the wards. These pages are not a refutation. They are a confession with footnotes.'
>
> 'You want to know what he showed me. Not here. Ask me where it happened.'
>
> {remembrance}

**1. 'In the hall, then.'**

'In the hall,' he agrees. (In the hall.) He slides the pages across to you. 'Keep them. I know them by heart. That has not helped.' 'Now. The audience.'

*sway +35 (Aurel); sets `chronicle_aurel_shadow_pages_heard` (Eternal).*

**2. 'You could have been wrong.'**

'I could have been wrong,' he says. 'That is the only sentence in sixty pages I would still sign.' He slides them across. 'Now. The audience.'

*sway +35 (Aurel); sets `chronicle_aurel_shadow_pages_heard` (Eternal).*

**3. 'Not one of them in the ending. You checked for twenty years.'**

He looks at you as if you had read his own handwriting back to him. 'You have heard this before,' he says. (Before.) 'And still you came.' 'Now. The audience.'

*sway +35 (Aurel); shown only with `chronicle_aurel_shadow_pages_heard`; sets `chronicle_aurel_shadow_pages_heard` (Eternal).*

### What Did He Show You?

The two endings. Which plays is decided by the verb that answered his seat.

#### United: penance

`arc_aurel_shadow_penance`

**When:** the first campus scene after he unites, once angle 4 has been seen or Part III is open. Sets `shadow_aurel_penance`: at the Fracture he stands on the dais.

> You walk Aurel Pendry through the edge and into the ceremony hall, and he stops at the foot of the dais, in front of himself.
>
> The Aurel Pendry of that afternoon is caught mid-stride, one palm flat on the sphere as it breaks, his face turned to the lectern. The spell runs from his hand in a line of white fire, past the place where you stood, toward the Provost. He looks at it for a long time. He does not take out his pen.
>
> 'You opened the wards,' you say. 'What did he show you?'
>
> 'The passage,' he says. 'The world where the Seal holds and the last wizard dies in a cold room with no student to hand the lamp to. He showed it to me the night before, in his reading room, and he did not ask me to believe it. He asked me to check it.' (He knew I would.) 'I found my three errors, and not one of them was in the ending. So I agreed to open the wards, and to silence the voice that names. Her voice. If no one is named, the schools stop renewing themselves, and the old order ends with the Seal.'
>
> 'I drafted that,' he says, looking at the spell. 'In a hurry. It is the only thing I have ever drafted in a hurry.' Then he turns his back on it, which you have never seen him do to a text. 'I said I was only revising where I stood when it arrived. I am revising it again. I will stand on that dais at the end, in that chair, and watch it refused. And then I will check whether I was wrong. I would like, very much, to have been wrong.'
>
> {remembrance}

**1. 'Then stand there.'**

He nods. On the way out he stops under the gatehouse arch, where he broke the wards, and stands there until you call him. Under your arm the Register writes his answer in his hand, and under it, in its own: 'Revised.'

**2. Say nothing.**

You say nothing. He seems to prefer it. When you reach the gate he says, without turning: 'Check me at the end.' (Check me.)

#### Coerced: treachery

`arc_aurel_shadow_treachery`

**When:** the same, after you coerce him. Sets `shadow_aurel_treachery`: at the Fracture he betrays the hall a second time.

> You walk Aurel Pendry through the edge and into the ceremony hall, and he stops at the foot of the dais, in front of himself.
>
> The Aurel Pendry of that afternoon is caught mid-stride, one palm flat on the sphere as it breaks, his face turned to the lectern. The spell runs from his hand in a line of white fire, past the place where you stood, toward the Provost. He looks at it for a long time. He does not take out his pen.
>
> 'You opened the wards,' you say. 'What did he show you?'
>
> 'The passage,' he says. 'The world where the Seal holds and the last wizard dies in a cold room with no student to hand the lamp to. He showed it to me the night before, in his reading room, and he did not ask me to believe it. He asked me to check it.' (He knew I would.) 'I found my three errors, and not one of them was in the ending. So I agreed to open the wards, and to silence the voice that names. Her voice. If no one is named, the schools stop renewing themselves, and the old order ends with the Seal.'
>
> He says all of it to you, not to the spell, the way he would read out a correction.
>
> 'You coerced me,' he says. 'You did not refute me. Those are different verbs, and I have not stopped knowing the difference.' (Note it.) 'I will stand where you put me. At the end you may want to remember that you never once asked whether I was wrong. You only asked what I was shown.'
>
> {remembrance}

**1. 'I'm asking now.'**

'Too late in the draft,' he says, and walks out ahead of you. Under your arm the Register writes his answer in his hand, and does not add anything of its own.

**2. Walk him out.**

You walk him out. Under the gatehouse arch, where he broke the wards, he does not look up. (He knows them by heart.)

## Canon added

1. **Aurel's trials** are a failing ward at a town gate (drawn for the town as it was forty years ago) and a wound where a piece came down (not failing: doing what it was made for, with nothing to stop it).
2. **The Fast has the mechanism right:** each piece of the sphere was a refusal, and the sphere held the refusals (Aurel, on the wound).
3. **The three errors** in Kassian's reading (AU-2). The second is fatal to his timetable and undecided for his conclusion.
4. **The sixty pages** are given to the player at the audience.
5. **The annotation** on the spell: rushed; look where the line ends; never addressed to you; if it ever finishes casting, it will miss.
6. **If Aurel is the traitor:** Kassian showed him the passage the night before and asked him to check it, not to believe it. He found his three errors and none in the ending, and agreed to open the wards and silence the voice that names. He drafted the spell in a hurry, the only thing he ever drafted in a hurry.

Canon sheet v1.6 records these as ruled.

## Appendix A: Beats

In evaluation order. Lines are file-local, so these beats read only `arc_aurel.json`'s lines.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `aurel_ask` | `on_lunation_turn` | (any); requires `first_contact_aurel`; not with `qe_archmage_answered_aurel`, `qe_archmage_corrupted_aurel`, `coconspirator_aurel`, `aurel_pages_heard` | `arc_aurel_ask` | Timeline, `aurel_ask_set` | also Eternal `chronicle_aurel_ask_seen`; remembers by `chronicle_aurel_ask_seen` |
| `aurel_shadow_ask` | `on_lunation_turn` | (any); requires `first_contact_aurel`, `coconspirator_aurel`; not with `qe_archmage_answered_aurel`, `qe_archmage_corrupted_aurel`, `aurel_pages_heard` | `arc_aurel_shadow_ask` | Timeline, `aurel_ask_set` | also Eternal `chronicle_aurel_shadow_ask_seen`; remembers by `chronicle_aurel_shadow_ask_seen` |
| `aurel_ward_1` | `on_settlement_enter` | home=false, audience=false; requires `aurel_ask_set`; not with `qe_archmage_answered_aurel`, `qe_archmage_corrupted_aurel` | `arc_aurel_ward` | Timeline, `aurel_trial_1_done` | also timeline `aurel_found_ward` |
| `aurel_wound_1` | `on_shard_zone` | (any); requires `aurel_ask_set`; not with `qe_archmage_answered_aurel`, `qe_archmage_corrupted_aurel` | `arc_aurel_wound` | Timeline, `aurel_trial_1_done` | also timeline `aurel_found_wound` |
| `aurel_ward_2` | `on_settlement_enter` | home=false, audience=false; requires `aurel_trial_1_done`; not with `qe_archmage_answered_aurel`, `qe_archmage_corrupted_aurel`, `aurel_found_ward` | `arc_aurel_ward` | Timeline, `aurel_trial_2_done` | also timeline `aurel_found_ward` |
| `aurel_wound_2` | `on_shard_zone` | (any); requires `aurel_trial_1_done`; not with `qe_archmage_answered_aurel`, `qe_archmage_corrupted_aurel`, `aurel_found_wound` | `arc_aurel_wound` | Timeline, `aurel_trial_2_done` | also timeline `aurel_found_wound` |
| `aurel_pages_after_trials` | `on_audience_open` | archmage=aurel; requires `aurel_trial_2_done`; not with `qe_archmage_answered_aurel`, `qe_archmage_corrupted_aurel`, `coconspirator_aurel` | `arc_aurel_pages` | Timeline, `aurel_pages_heard` | group aurel_pages; immediate; remembers by `chronicle_aurel_pages_heard`; lore `the_sixty_pages` |
| `aurel_pages_unite_open` | `on_audience_open` | archmage=aurel, unite_open=true; not with `qe_archmage_answered_aurel`, `qe_archmage_corrupted_aurel`, `coconspirator_aurel` | `arc_aurel_pages` | Timeline, `aurel_pages_heard` | group aurel_pages; immediate; also timeline `aurel_trial_1_done`, `aurel_trial_2_done`; remembers by `chronicle_aurel_pages_heard`; lore `the_sixty_pages` |
| `aurel_shadow_pages_after_trials` | `on_audience_open` | archmage=aurel; requires `aurel_trial_2_done`, `coconspirator_aurel`; not with `qe_archmage_answered_aurel`, `qe_archmage_corrupted_aurel` | `arc_aurel_shadow_pages` | Timeline, `aurel_pages_heard` | group aurel_pages; immediate; remembers by `chronicle_aurel_shadow_pages_heard`; lore `the_sixty_pages` |
| `aurel_shadow_pages_unite_open` | `on_audience_open` | archmage=aurel, unite_open=true; requires `coconspirator_aurel`; not with `qe_archmage_answered_aurel`, `qe_archmage_corrupted_aurel` | `arc_aurel_shadow_pages` | Timeline, `aurel_pages_heard` | group aurel_pages; immediate; also timeline `aurel_trial_1_done`, `aurel_trial_2_done`; remembers by `chronicle_aurel_shadow_pages_heard`; lore `the_sixty_pages` |
| `aurel_inside` | `on_scene_ready` | screen=campus; requires `qe_archmage_united_aurel`; not with `coconspirator_aurel` | `arc_aurel_inside` | Timeline, `aurel_inside` | also Eternal `chronicle_aurel_inside_seen`; also timeline `aurel_annotation`; remembers by `chronicle_aurel_inside_seen`; lore `the_annotation` |
| `aurel_shadow_end_united_angle` | `on_scene_ready` | screen=campus; requires `coconspirator_aurel`, `qe_archmage_united_aurel`, `angle_4_seen`; not with `qe_archmage_corrupted_aurel` | `arc_aurel_shadow_penance` | Timeline, `shadow_aurel_answered` | group aurel_shadow_end; also Eternal `chronicle_aurel_shadow_end_seen`; also timeline `shadow_aurel_penance`; remembers by `chronicle_aurel_shadow_end_seen`; lore `what_he_showed_aurel` |
| `aurel_shadow_end_united_part` | `on_scene_ready` | screen=campus; requires `coconspirator_aurel`, `qe_archmage_united_aurel`, `chronicle_part_3`; not with `qe_archmage_corrupted_aurel` | `arc_aurel_shadow_penance` | Timeline, `shadow_aurel_answered` | group aurel_shadow_end; also Eternal `chronicle_aurel_shadow_end_seen`; also timeline `shadow_aurel_penance`; remembers by `chronicle_aurel_shadow_end_seen`; lore `what_he_showed_aurel` |
| `aurel_shadow_end_coerced_angle` | `on_scene_ready` | screen=campus; requires `coconspirator_aurel`, `qe_archmage_coerced_aurel`, `angle_4_seen`; not with `qe_archmage_corrupted_aurel` | `arc_aurel_shadow_treachery` | Timeline, `shadow_aurel_answered` | group aurel_shadow_end; also Eternal `chronicle_aurel_shadow_end_seen`; also timeline `shadow_aurel_treachery`; remembers by `chronicle_aurel_shadow_end_seen`; lore `what_he_showed_aurel` |
| `aurel_shadow_end_coerced_part` | `on_scene_ready` | screen=campus; requires `coconspirator_aurel`, `qe_archmage_coerced_aurel`, `chronicle_part_3`; not with `qe_archmage_corrupted_aurel` | `arc_aurel_shadow_treachery` | Timeline, `shadow_aurel_answered` | group aurel_shadow_end; also Eternal `chronicle_aurel_shadow_end_seen`; also timeline `shadow_aurel_treachery`; remembers by `chronicle_aurel_shadow_end_seen`; lore `what_he_showed_aurel` |

## Appendix B: Tokens

| Token | Kind | Source | Fallback |
|---|---|---|---|
| `{trial_title}` | line | lines key `trial_title`, matched on n | the key's fallback line, if it has one |
| `{trial_followup}` | line | lines key `trial_followup`, matched on n | the key's fallback line, if it has one |
| `{shadow}` | line | lines key `shadow`, matched on beat, traitor | the key's fallback line, if it has one |
| `{remembrance}` | line | lines key `remembrance`, matched on beat, remembered | the key's fallback line, if it has one |
| `{traitor_short}` | global | callName of the pinned co-conspirator (C3) | the traitor |

## Appendix C: Tuning

Aurel's resistance is 0.35; unite needs 40 and corruption at most 1; coerce needs sentiment from -20 to 39, corruption at most 2 and the second dossier hint. A shift lands as raw times (1 minus resistance), in single precision, truncated toward zero (`CampaignState.ShiftSentiment`).

| Raw | Lands as |
|---|---|
| 20 | 13 |
| 25 | 16 |
| 35 | 22 |

| Path | Total |
|---|---|
| 2 low answers, then the revelation | 48 |
| 2 precise answers, before the revelation | 44 |
| 2 precise answers and the revelation | 66 |
| Foreknowledge at the ask (later readings), 1 low, the revelation | 57 |

Each path starts from whatever sentiment the reading has already given him: each fight won in his region adds 3, a fair deal there adds 3, cleansing corruption there adds 5 or 2, and a patrol of his slain costs 6 (`ExpeditionManager`).

## Appendix D: Wiring this arc needs

Specified in `docs/story_wiring_v1.md`.

- C1 as specified, with `excludes`, `rememberFlag`, `lineTokens` and file-local lines.
- C5: the sway fields, `on_lunation_turn`, `on_audience_open`, `screen` on `on_scene_ready`, and the `QuestEvents` answered flag.
- Task 9: `audience` on `on_settlement_enter` (true only from the audience raise), so the ward waits for a real town.
- Task 9: the C3 pin writes the Eternal flag `coconspirator_<id>`, and C1 exposes the context argument `traitor`; the shadow arc and the `{shadow}` lines key on them.
- The shadow endings also wait for `angle_4_seen` (W4) or `chronicle_part_3` (Part III).

## Appendix E: The package

| Path | What |
|---|---|
| `Data/Encounters/arc_aurel.json` | The 9 arc panels. Loaded by id only. |
| `Data/Story/arc_aurel.json` | The arc's scheduler table: 15 beats, 14 lines and the `lineTokens` map. |
| `Data/Quests/arc_aurel.json` | The Unrevisable (`q_resolve_aurel`). |
| `patches/resolutions_aurel.patch` | `git apply` from the repo root: the revised audience. `git apply --check` is clean on `ac7ad6d`. |

**Lore ids granted** (bodies are W7): `the_annotation`, `the_sixty_pages`, `what_he_showed_aurel`.

**Proposed fields used:** `swayArchmage` (C5: the archmage whose sentiment the choice shifts), `swayAmount` (C5: the raw shift, before the archmage's swayResistance). The build accepts them where they are declared and nowhere else. Until the engine adds them, the game's JSON reader ignores them, so the data loads and simply does without.

**Verified by the build:** every key is a field of its C# class or a declared proposal; no id, title, quest or bark collides with `main`, the prologue, Part I, Wenna's arc or the other seats; every hook, `when` value, substitution, `show` target and token resolves, and every line a beat can reach is keyed on something it supplies; every flag a beat, choice or quest waits on is produced by this package, the packages it reads, the engine, or a later task (listed as future flags); the trial panels pay the seat's three amounts with the precise answer in a different place on each; the worst completed path reaches 45; the audience keeps its id, title, key order and verbs, and no unite or coerce choice carries flags the campus would drop; the copy rules (no dashes, no "tithe", American spelling, and the rest). Injected faults are each rejected (`_build/negtest.py`).

**Simulated:** `_build/simulate_seats.py` runs the reference scheduler over the shipped JSON of Part I, Wenna's arc and all six seats together: the ask, both trial orders, the stops, the pages by both routes, the audience's buttons, the hour inside, a second reading with the early answer and every aside, and the shadow arc with both endings. It checks the sway arithmetic against the engine's single-precision rounding.

**Not verified:** nothing has run in Godot; C1, C3 and C5 do not exist yet; the raise sites are read from code.

