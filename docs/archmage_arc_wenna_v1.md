# Wenna Aldric: The Fifteenth Failure (archmage arc v1)

**Status:** Ruled 2026-10-14 (W5-1 to W5-9, as recommended). W5, task 8: Wenna Aldric's resolution arc, and the template for the other six seats. Checked against `main` at `ba8a0bb`, and since built and simulated with Part I v1.0.2 and the six other seats (`docs/archmage_arcs_v1.md`). The data is unchanged from the `arc_wenna_v1.zip` first sent.

**Package:** `arc_wenna_v1.zip`: three data files and one patch to `resolutions.json`. This doc and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/canon_sheet_v1.md` (6.1 Wenna, 4.5 number fifteen), `docs/quest_hooks_compendium_v1.md` 2.1, `docs/quest_system_narrative_spec_v1.md` 4b and 4c, `docs/chronicle_part_one_v1.md` (her first contact) and `docs/story_wiring_v1.md` (C1 and C5).

## Summary

Wenna will not ally with a student who never graduated. At the first new moon after first contact she posts you a curriculum: two examinations drawn from the deeds you have done least this reading (a fight won, a deal agreed, a question on the road answered), each graded by Sending, and a third she will set in person. The third is number fifteen, the line on her list she has not written down in eleven years. It is the narrowing, and the strongest evidence for Kassian's reading (canon 4.5). Then the audience, rewritten to match. If she unites, you walk her into the Academy for one hour. She corrects the frozen chalkboards, and in the ceremony hall she finishes the sentence she has never finished: "It was meant for me."

**The strongest case against this:** The exam mechanic is systems work dressed as story: C5 is new wiring (two choice fields, three hooks, a deed tally), on a vacation meant for story. Three graded answers with hidden scores invite looking up the right one. And the arc can stall: if her exam asks for a deal and the player never negotiates, nothing moves.

**The answer:**

1. C5 is small, and mostly raise calls at sites that already exist: about one session, no new UI. Without it the data still loads and nothing fires, the same as Part I without C1.
2. Looking answers up buys little. Every completed path reaches unite (45 against 40), and two precise answers only open it before number fifteen instead of after. She never says whether you passed, so nothing on screen rewards the right answer except her voice.
3. Stalling is the point: the exam is the thing you avoid. The audience stays open to sway from anywhere, and if unite opens without the curriculum, number fifteen still plays before the audience.

**Confidence:** high on voice and canon fit; moderate on the tuning (arithmetic on today's thresholds, not played) and on the deed sites (read from code, not run).

**Cost:** about 2,225 words: 6 panels (1,638), 11 lines (175), the revised audience (318) and one quest (94).

**Needs:** C1 and C5 (`docs/story_wiring_v1.md`). Until they land nothing here fires except the audience patch, which works today.

## Rulings

**Ruled 2026-10-14:** all nine, as recommended. The six seat arcs are built on this kit.

**W5-1. Coerce needs the accession list**

The audience's Coerce choice names the accession list from the Uncatalogued Wing, so it now shows only once that list has been read (`campus_library_complete`, which persists across readings). Without it the choice is hidden, not disabled, because that is how `requiredFlag` works. Today it shows to players who have never seen the list.

*Recommended:* yes. *Confidence:* moderate.

**W5-2. The exams follow your weakest deeds**

Three deed categories: field (a fight won), table (a deal agreed), road (a random-pool narrative answered). The two least done this reading become the exams, ties going to table, then road. They are fixed when the letter is written, so later play does not move them.

*Recommended:* yes. *Confidence:* moderate.

**W5-3. Sway tuning**

Each exam pays 20, 25 or 35 raw for its three answers, and number fifteen pays 35. Her sway resistance (0.4) makes those 12, 15 and 21, so the worst completed arc reaches 45 and unite needs 40. Two precise answers reach 42 before the audience.

*Recommended:* yes. *Confidence:* moderate.

**W5-4. Compression follows what you have seen, not dossier tiers**

In a later reading one choice answers the first exam before it is set (shown once you have sat any of her exams before), and one answers number fifteen for her (shown once you have heard it). The quest spec's tier ladder would show these to a player who once overthrew her and never heard either, so they would be guessing. Knowledge flags also need no engine work.

*Recommended:* yes; keep the tier ladder for the mechanical unlocks it describes. *Confidence:* moderate to high.

**W5-5. "Thank" escapes the strike**

Canon 6.1: she does not thank you. The curriculum letter shows that she tried, once, and corrected it almost completely.

*Recommended:* yes. *Confidence:* high.

**W5-6. "It was meant for me" is the brought-inside beat**

The debt she will not name (canon 6.1) is named once, inside her own school, in front of the spell, and then closed: "We will not discuss it again." The finale's conferral, where she finishes her own sentence, stays the payoff.

*Recommended:* yes. *Confidence:* high.

**W5-7. Her mark is "Promising"**

Unite writes one word on your student record, taken from her own postUniteDialogue ("promising", which from her means exceptional).

*Recommended:* yes. *Confidence:* moderate.

**W5-8. The arc can close the coerce window**

Coerce needs sentiment below 40. A player who sits the curriculum and then means to coerce may find her past it after number fifteen ("they would sooner be asked"). That is the arc's argument: earn her respect and the threat stops working.

*Recommended:* accept as written. *Confidence:* moderate.

**W5-9. The seat kit**

The other six arcs follow this one's seven steps and its tuning rule (the worst completed path reaches at least 45 after the seat's resistance), each with its own hooks for the trials. Hess, at resistance 0.7, needs raw amounts near 50 to 70, or a different shape: compendium 2.3 says you cannot court her.

*Recommended:* yes, as the template for task 9. *Confidence:* moderate.

## How it plays

1. **First contact** (Part I, I-3): her Sending, and the tense she corrects. Sets `first_contact_wenna`.
2. **The Curriculum,** at the next new moon: a letter naming two examinations from your weakest deeds. Opens the quest "The Fifteenth Failure".
3. **The examinations,** each the next time you do its deed: a Sending asks what you did and wants its proper name. Three answers, worth 20, 25 or 35.
4. **Number Fifteen,** when you next seek her audience after the second examination, or as soon as unite is open by any road: in person, at her desk in the road. She tells you, or you tell her. Worth 35. When it comes early it stands in for the examinations still owed, and the letter never comes if it has not yet.
5. **The audience,** revised: Unite asks for her mark; Coerce needs the accession list; Overthrow and Withdraw as before.
6. **One Hour,** the next campus scene after she unites: you walk her into the Academy.
7. **Stops:** once her seat is answered by any verb, or she is Corrupted, the curriculum and the exams stop. A Corrupted Wenna leaves the arc unfinished, and the quest goes to Unfinished Business at the unmaking.

## The script

Each panel as it ships. Choices follow the panel; the italic line after a result lists what it does. `{tokens}` are filled before the panel shows (Appendix B).

### The Curriculum

`arc_wenna_curriculum`

**When:** the first new moon after first contact, unless her seat is answered or Corrupted. Once per reading, queued. The two exam tasks are lines picked by this reading's two weakest deeds (below). On a repeat reading the Register adds an aside. The third choice shows only to a player who has sat one of her exams in an earlier reading, and passes the first exam outright.

> A letter finds you by the ordinary post, which is how Wenna Aldric sends anything she means to be kept. You know the hand before you have read a word of it: it is the careful script that stops in the middle of your line in the Register. It has been corrected in two places, both times to make it more exact.
>
> It reads:
>
> "You never technically graduated. This is a defect in the record, and I correct defects. You will sit three examinations, set by me and marked by me. I have chosen them from what you have done least of since you came back, because that is what examinations are for.
>
> "The first: {exam_task_1}
>
> "The second, when the first is done: {exam_task_2}
>
> "The third I will set in person.
>
> "W. Aldric, Provost"
>
> Below the signature a line has been begun and struck out. The strike is thorough, and almost complete. The first word escaped it: "Thank".
>
> {remembrance}

**1. Accept the curriculum.**

You fold the letter along its creases, which are exact. Under your arm the Register enters the receipt of a curriculum, and then, after some thought, the strike. 'Thorough,' it says. 'Almost.'

**2. Write back.**

You write back. Your letter comes home by the next post with two corrections in the margin and one word at the foot, where a mark would go: "Received."

**3. Write back: 'You are going to ask me for the proper name of what I did.'**

Her answer comes by the next post, on a card, in the careful script: "How". There is no mark after it at all. From Wenna Aldric, that is very nearly a shout. Under it, smaller, and in better order: "The first examination is entered as sat. Proceed to the second."

*sway +35 (Wenna); shown only with `chronicle_wenna_examined`; sets `wenna_exam_1_passed`.*

**The exam tasks** (`{exam_task_1}` and `{exam_task_2}`, by deed):

- *field:* win a fight in the field, and then tell me what you did. Use its proper name. Most people cannot.
- *table:* sit down with someone who wants something from you, and do not get up until there is an agreement. Then tell me what you did.
- *road:* the next time the road asks you something, answer it. Then tell me what you did, which will not be the same thing.

### The examinations

**When:** the next time you do the deed an examination asks for: a fight won (field), a deal agreed (table), or a question from the road answered (road). The first examination grades first; the second waits for it. Queued, so the Sending lands at the next quiet moment. The title and the last line change with the examination's number (below). Every answer sets `chronicle_wenna_examined` (Eternal), which unlocks the early answer in later readings. The precise answer sits in a different place on each panel.

#### Field: a fight won

`arc_wenna_exam_field`

> A Sending reaches you, in complete sentences, with the punctuation audible.
>
> 'I am told you won a fight. Winning is a result, and I did not ask for a result. I asked what you did. Give it its proper name.'

**1. 'I won.'**

'That is the result,' she says. 'I asked for the act.' A pause, exactly as long as it needs to be. 'Noted.' She does not say whether you passed. {exam_followup}

*sway +20 (Wenna); sets `chronicle_wenna_examined` (Eternal).*

**2. 'I ended it.'**

A silence on the line, the attentive kind. 'Yes,' she says. 'Winning is something that happens to you. Ending is something you do.' She does not say whether you passed. {exam_followup}

*sway +35 (Wenna); sets `chronicle_wenna_examined` (Eternal).*

**3. 'I survived it.'**

'You did,' she says. 'That is not nothing. It is a condition for having an answer, which is not the same as having one.' She does not say whether you passed. {exam_followup}

*sway +25 (Wenna); sets `chronicle_wenna_examined` (Eternal).*

#### Table: a deal agreed

`arc_wenna_exam_table`

> A Sending reaches you, in complete sentences, with the punctuation audible.
>
> 'I am told there is an agreement, and that your name is on it. What did you do to get it? Give it its proper name.'

**1. 'I got a good price.'**

'You got a price,' she says. 'Whether it was good is for their grandchildren to decide.' She does not say whether you passed. {exam_followup}

*sway +20 (Wenna); sets `chronicle_wenna_examined` (Eternal).*

**2. 'I gave them what they needed.'**

'Generous,' she says, in the voice she keeps for sentences that are grammatical and wrong. 'And how did you know what they needed?' The question is not for you. She has already moved on. She does not say whether you passed. {exam_followup}

*sway +25 (Wenna); sets `chronicle_wenna_examined` (Eternal).*

**3. 'I found out what they wanted, and named it before they could.'**

A pause. 'That is called naming,' she says. 'It is the only thing I teach.' She does not say whether you passed. {exam_followup}

*sway +35 (Wenna); sets `chronicle_wenna_examined` (Eternal).*

#### Road: a question from the road answered

`arc_wenna_exam_road`

> A Sending reaches you, in complete sentences, with the punctuation audible.
>
> 'I am told the road asked you something and you answered. I am not interested in the question. Tell me what you did. Give it its proper name.'

**1. 'I chose, and now I have to keep choosing it.'**

The line is quiet for longer than her pauses usually last. 'Yes,' she says. 'That is the only kind of choice there is. The other kind is called an accident.' She does not say whether you passed. {exam_followup}

*sway +35 (Wenna); sets `chronicle_wenna_examined` (Eternal).*

**2. 'I helped.'**

'Whom?' she says, and then, before you can answer: 'No. Helped is a kind word for a great many different acts. Find out which one it was.' She does not say whether you passed. {exam_followup}

*sway +20 (Wenna); sets `chronicle_wenna_examined` (Eternal).*

**3. 'I passed through.'**

'Nobody passes through,' she says. 'You were changed in transit, and so was the road. Look again.' She does not say whether you passed. {exam_followup}

*sway +25 (Wenna); sets `chronicle_wenna_examined` (Eternal).*

**Titles and follow-ups** (`{exam_title}`, `{exam_followup}`):

- *exam_title, examination 1:* The First Examination
- *exam_title, examination 2:* The Second Examination
- *exam_followup, examination 1:* Then, before the Sending closes: 'The second examination stands as set.'
- *exam_followup, examination 2:* Then, before the Sending closes: 'The third I will set in person, at the edge. Come out when you are ready to sit it.'

### Number Fifteen

`arc_wenna_fifteen`

**When:** you press Seek Audience with her, once the second examination is sat, or whenever unite is already open. Shown at once; the audience opens when you close it, so it reads the new sentiment. On a repeat reading the Register adds an aside. The third choice shows only to a player who heard number fifteen in an earlier reading. When it plays because unite is already open, it also enters both examinations as sat, so the quest can finish, and a curriculum not yet posted is never posted.

> Wenna Aldric has come to the edge on foot. She has set a folding desk in the road a careful hundred paces out, which is as near to her school as anyone can stand without you, and she is standing behind it.
>
> On the desk is a list in her careful script. Seventeen lines. Fourteen are struck through. Sixteen and seventeen are written out in full. Fifteen is a number and nothing else.
>
> 'The third examination is one question,' she says. 'I have been setting it for eleven years, and nobody has sat it.' She turns the list to face you and lays one finger beside the bare number. 'What is number fifteen?'
>
> {remembrance}

**1. 'I don't know.'**

'Correct,' she says. 'Nobody does. I have seen to that.' She looks at the number for a long moment. 'Every year the entrance examination is easier, and every year fewer pass it. I have been lowering the bar for eleven years to keep the rooms full.' Her pen comes down toward the page and stops a finger's width above it. 'I did not want to write down why.'

Under your arm the Register has already written it down, every word, in her careful script. She watches it do so, and does not object. 'The church kept these numbers for centuries and called them holiness,' she says. 'I have called them a curriculum problem for eleven years.' She caps the pen. 'Now. The audience.'

*sway +35 (Wenna); sets `chronicle_number_fifteen_heard` (Eternal).*

**2. 'Fewer of them can learn it, every year.'**

'Who told you?' she says, very sharply, and then, before you can answer: 'No. Nobody told you. You worked it out, which is worse.' She looks at the number for a long moment. 'Every year the entrance examination is easier, and every year fewer pass it. I have been lowering the bar for eleven years to keep the rooms full.' Her pen comes down toward the page and stops a finger's width above it. 'I did not want to write down why.'

Under your arm the Register has already written it down, every word, in her careful script. She watches it do so, and does not object. 'The church kept these numbers for centuries and called them holiness,' she says. 'I have called them a curriculum problem for eleven years.' She caps the pen. 'Now. The audience.'

*sway +35 (Wenna); sets `chronicle_number_fifteen_heard` (Eternal).*

**3. 'You lowered the bar. Eleven years. You never wrote down why.'**

Wenna Aldric sits down, which she does not do in front of students. 'I have told no one that,' she says. 'You told me,' you say. She does not ask when. For a while she looks at you the way she looked at the bare number. 'Fewer of them can learn it every year,' she says at last. 'I did not want to write down why.'

Under your arm the Register writes your words in your hand and hers in hers, on facing lines. 'The church kept these numbers for centuries and called them holiness,' she says. 'I have called them a curriculum problem for eleven years.' She caps the pen, and stands. 'Now. The audience.'

*sway +35 (Wenna); shown only with `chronicle_number_fifteen_heard`; sets `chronicle_number_fifteen_heard` (Eternal).*

### An Audience with The Scholar

`resolution_wenna`

**Replaces** `resolution_wenna` in `Data/Encounters/resolutions.json` (`patches/resolutions_wenna.patch`). What changed: the tent is her desk in the road; the desk holds her list of seventeen (it said fifteen examinations, fourteen marked, which contradicted her archmage file); Unite no longer sits an examination, because the arc has; Coerce needs the accession list (W5-1) and names the hand the player knows from I-2; Overthrow no longer has her rise, since she receives you standing. Withdraw is unchanged.

> Wenna Aldric receives you standing, at a folding desk set in the road a careful hundred paces from the edge, which is the closest the founder of the Academy has to a door home. Your greeting comes out in the right tense. She notices, and says nothing, which from her is a mark.
>
> On the desk lies her list, seventeen lines in her careful script, fourteen of them struck through.
>
> 'You never technically graduated,' she says. 'And yet the only working school in the world answers to you. I have opinions about that. Before you say anything, show me that you know the proper name of what you are about to do.'

**1. Unite: ask for her mark**

'Ask properly.' You do. She takes your student record from the desk, kept current to the day, and writes one word at its foot, where a mark would go: "Promising." She does not say whether you passed. Then she pledges the Aldric Academy to the guild's cause, and asks, precisely and only once, to be walked through the edge to stand in her school for one hour.

*resolves: unite.*

**2. Coerce: show her the accession list from the Uncatalogued Wing**

She reads the pulled titles until she reaches the one annotated in a small, upright, patient hand. The title is hers. She goes very still. 'So he was in my library.' The Academy complies. Fear has done what standards would not, and she will not thank you for teaching her that.

*resolves: coerce; shown only with `campus_library_complete`.*

**3. Overthrow: take the Academy by force**

She sets down the pen and dusts the chalk from her sleeves. 'Very well. The examination will be practical.' She fights like a syllabus, escalating by unit. And she grades.

*resolves: overthrow.*

**4. Withdraw: this is not the day**

She notes your withdrawal on the list. Everything is on the list. The list will outlast her, which she considers appropriate.

### One Hour

`arc_wenna_inside`

**When:** the first campus scene after she unites. Once per reading; on a repeat the Register adds an aside. It keeps the promise the Unite result makes.

> You walk Wenna Aldric through the edge, and for one hour the founder of the Academy stands in her school.
>
> She does not look at the sky, or the bell, or the feast. She goes first to the lecture rooms, where the chalkboards stopped in the middle of a morning's teaching, and she corrects them: a misplaced sign, a wrong declension, a name spelled the way students spell it. The chalk leaves no mark. She corrects them anyway, every one, in order, and does not hurry.
>
> Last, she comes to the ceremony hall and stands at the foot of the dais. At the lectern the Wenna Aldric of that afternoon stands with her mouth open on the next word, one hand flat on the place where the Register lay. The spell hangs where it has always hung, a line of white fire an arm's length from the place where you stood, pointing past it, at her.
>
> 'It was meant for me,' she says.
>
> She has never said it before. You can tell from the way she listens to it, all the way to the end. Under your arm the Register writes it down in her careful script, one line below the line that stops.
>
> {remembrance}

**1. 'I know.'**

'Of course you know,' she says. 'You were in the way.' It is as near as she will come, and you both know it. 'We will not discuss it again.' On the way out she stops at one more chalkboard, and corrects it.

**2. Say nothing.**

You say nothing, and she does not seem to need you to. When the hour is up she is waiting at the gate with her spectacles folded, and she walks out through the edge without looking back, which is how she leaves every room she means to come back to.

### The Register on a repeat reading

`{remembrance}` in the curriculum, number fifteen and the hour inside, when the same scene played in an earlier reading:

- *curriculum:* 'On file,' the Register murmurs. 'She set a curriculum last time as well. The strike is in the same place.'
- *fifteen:* 'On file,' the Register murmurs. 'The same seventeen lines. The same bare number. She has still not written it down.'
- *inside:* 'On file,' the Register murmurs. 'The same corrections, in the same order. The chalk still does not mark.'

### The quest: The Fifteenth Failure

`q_resolve_wenna`, Timeline, Story; shown from `wenna_curriculum_set`.

*Wenna Aldric will not ally with a student who never graduated, so she has set you a curriculum: two examinations in the field, drawn from what you do least, and a third in person. The third is the fifteenth item on her list, the one she has not written down in eleven years.*

1. Sit the first examination (`wenna_exam_1_passed`)
2. Sit the second examination (`wenna_exam_2_passed`)
3. Answer number fifteen (`wenna_fifteen_heard`)
4. Answer the Scholar's seat (`qe_archmage_answered_wenna`)

## Canon added

1. **Her letters come by the ordinary post,** in the careful script of your unfinished line. She sends a letter when she means it to be kept.
2. **She has kept your student record current to the day** since Commencement.
3. **Her list of seventeen:** fourteen struck through, sixteen and seventeen written out, fifteen a bare number. This reconciles the audience ("fifteen examinations, fourteen marked") with her archmage file.
4. **She meets you at a folding desk in the road,** a careful hundred paces from the edge (the audience had a field tent).
5. **Number fifteen** is told in canon 4.5's words, with canon 3.6's line about the church.
6. **Brought inside,** she corrects every chalkboard (the chalk leaves no mark) and says "It was meant for me" in the ceremony hall: the first time she has finished that sentence. The Register writes it one line below your unfinished one.
7. **Kassian's annotation** on her title in the accession list is in the hand the player knows from I-2.

Canon sheet v1.5 records these as ruled.

## The seat kit (the template for task 9)

Every seat's arc is seven steps:

1. **First contact** (Part I): already written for all seven.
2. **The ask:** a set-up panel at the next new moon after first contact (`on_lunation_turn`), stopped by `qe_archmage_answered_<id>` or `qe_archmage_corrupted_<id>`. It states the seat's terms in the seat's manner and opens `q_resolve_<id>` (Timeline, Story).
3. **Two trials,** each one panel with three answers worth low, middle and high sway, the precise answer in a different place each time. The hook fits the seat: Wenna grades deeds; Aurel's broken workings are narrative finds; Bram's experiments could key on shard zones.
4. **The revelation,** at the audience button (`on_audience_open`, shown at once): the seat's secret or its stance on Liberation (canon 4.5), worth the high amount, with a foreknowledge choice for players who heard it in an earlier reading.
5. **The audience,** patched in `resolutions.json`: consistent with the arc, the same four verbs, any coerce leverage gated on the thing it names.
6. **Brought inside** on Unite (`on_scene_ready` at the campus, after `qe_archmage_united_<id>`): the compendium's beat for that seat.
7. **Replays:** the Register's aside on the ask, the revelation and the inside beat when they repeat an earlier reading's.

- **Tuning:** each shift lands as raw times (1 minus the seat's resistance), rounded toward zero. The worst completed path (two low answers and the revelation) must reach at least 45, against unite's 40.
- **Compression** is gated on Eternal flags the arc's own choices set (you sat a trial; you heard the revelation), never on dossier tier counts.
- **Traitors:** when the seat is this save's co-conspirator, the arc is the shadow arc (task 9), and it ends at the ceremony-hall question (canon 6.5).
- **Corrupted:** the arc stops; the quest goes to Unfinished Business.

**What Wenna's amounts would do for each seat** (two low answers and the revelation, against the 45 target):

- Bram (resistance 0.1): 67, too easy; scale down.
- Joren (resistance 0.25): 56, fine.
- Aurel (resistance 0.35): 48, fine.
- Wenna (resistance 0.4): 45, fine.
- Ondria (resistance 0.45): 41, scale up.
- Cael (resistance 0.5): 37, scale up.
- Hess (resistance 0.7): 22, scale up.

## Appendix A: Beats

In evaluation order. Lines are file-local, so these beats read only `arc_wenna.json`'s lines.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `wenna_curriculum` | `on_lunation_turn` | (any); requires `first_contact_wenna`; not with `qe_archmage_answered_wenna`, `qe_archmage_corrupted_wenna`, `wenna_fifteen_heard` | `arc_wenna_curriculum` | Timeline, `wenna_curriculum_set` | also Eternal `chronicle_wenna_curriculum_seen`; also timeline `wenna_exam_1_{weakest_1}`, `wenna_exam_2_{weakest_2}`; remembers by `chronicle_wenna_curriculum_seen` |
| `wenna_exam_1` | `on_deed` | (any); requires `wenna_exam_1_{deed}`; not with `qe_archmage_answered_wenna`, `qe_archmage_corrupted_wenna` | `arc_wenna_exam_{deed}` | Timeline, `wenna_exam_1_passed` |  |
| `wenna_exam_2` | `on_deed` | (any); requires `wenna_exam_1_passed`, `wenna_exam_2_{deed}`; not with `qe_archmage_answered_wenna`, `qe_archmage_corrupted_wenna` | `arc_wenna_exam_{deed}` | Timeline, `wenna_exam_2_passed` |  |
| `wenna_fifteen_after_exams` | `on_audience_open` | archmage=wenna; requires `wenna_exam_2_passed` | `arc_wenna_fifteen` | Timeline, `wenna_fifteen_heard` | group wenna_fifteen; immediate; remembers by `chronicle_number_fifteen_heard`; lore `number_fifteen` |
| `wenna_fifteen_unite_open` | `on_audience_open` | archmage=wenna, unite_open=true | `arc_wenna_fifteen` | Timeline, `wenna_fifteen_heard` | group wenna_fifteen; immediate; also timeline `wenna_exam_1_passed`, `wenna_exam_2_passed`; remembers by `chronicle_number_fifteen_heard`; lore `number_fifteen` |
| `wenna_inside` | `on_scene_ready` | screen=campus; requires `qe_archmage_united_wenna` | `arc_wenna_inside` | Timeline, `wenna_inside` | also Eternal `chronicle_wenna_inside_seen`; remembers by `chronicle_wenna_inside_seen`; lore `the_provosts_hour` |

## Appendix B: Tokens

| Token | Kind | Source | Fallback |
|---|---|---|---|
| `{exam_task_1}` | line | lines key `exam_task`, matched on category (weakest_1) | the key's fallback line, if it has one |
| `{exam_task_2}` | line | lines key `exam_task`, matched on category (weakest_2) | the key's fallback line, if it has one |
| `{exam_title}` | line | lines key `exam_title`, matched on n | the key's fallback line, if it has one |
| `{exam_followup}` | line | lines key `exam_followup`, matched on n | the key's fallback line, if it has one |
| `{remembrance}` | line | lines key `remembrance`, matched on beat, remembered | the key's fallback line, if it has one |

## Appendix C: Tuning

Her resistance is 0.4; unite needs 40 and corruption at most 1; coerce needs sentiment from -20 to 39, corruption at most 2 and her second dossier hint.

| Raw | Lands as |
|---|---|
| 20 | 12 |
| 25 | 15 |
| 35 | 21 |

| Path | Total |
|---|---|
| Two low answers, then number fifteen | 45 |
| Two precise answers, before number fifteen | 42 |
| Two precise answers and number fifteen | 63 |
| Early answer (later readings), one low answer, number fifteen | 54 |

Each path starts from whatever sentiment the reading has already given her: a patrol of hers slain costs 6, and cleansing corruption in her region adds 2 or 4 (`ExpeditionManager`).

## Appendix D: Wiring this arc needs

Specified in `docs/story_wiring_v1.md`.

**C1 additions** (they cost the scheduler little and every arc uses them):

- `excludes`: a beat does not fire while any listed flag is set.
- `rememberFlag`: the beat's lines see `remembered=true` when that Eternal flag was set before this firing.
- `lineTokens` in each story file, and lines that are file-local.
- `{arg}` substitution in `requires` and `excludes`, from the hook's arguments and the context arguments.
- Every file in `Data/Story` loads: parts first, then arcs.

**C5, seat arcs:**

- `EncounterChoice.SwayArchmage` and `SwayAmount`, applied through `CampaignState.ShiftSentiment` by every narrative applier.
- A per-reading deed tally and the hook `on_deed` (field, table, road), raised at the three kinds of site; context arguments `weakest_1` and `weakest_2` read it.
- `on_lunation_turn`, `on_audience_open` (shown before the audience), and a `screen` argument on `on_scene_ready`.
- `QuestEvents`: restore the `ArchmageCorrupted` raise on a flip, and set `qe_archmage_answered_<id>` with every resolution.

## Appendix E: The package

| Path | What |
|---|---|
| `Data/Encounters/arc_wenna.json` | The 6 arc panels. Loaded by id only. |
| `Data/Story/arc_wenna.json` | The arc's scheduler table: 6 beats, 11 lines and the `lineTokens` map. |
| `Data/Quests/arc_wenna.json` | The Fifteenth Failure (`q_resolve_wenna`). |
| `patches/resolutions_wenna.patch` | `git apply` from the repo root: the revised audience. `git apply --check` is clean on `ba8a0bb`. |

**Lore ids granted** (bodies are W7): `number_fifteen`, `the_provosts_hour`.

**Proposed fields used:** `swayArchmage` (C5: the archmage whose sentiment the choice shifts), `swayAmount` (C5: the raw shift, before the archmage's swayResistance). The build accepts them on choices and nowhere else. Until C5 adds them, the game's JSON reader ignores them, so the panels load and simply do not sway.

**Verified by the build:** every key is a field of its C# class or a declared C5 proposal; no id, title, quest or bark collides with `main`, the prologue or Part I; every hook, `when` value, substitution, `show` target and token resolves, and every line a beat can reach is keyed on something it supplies; every flag a beat, choice or quest waits on is produced by this package, Part I or the engine; the three exam panels pay 20, 25 and 35 with the precise answer in a different place on each; the worst completed path reaches 45; the audience keeps its id, title, key order and verbs, and no unite or coerce choice carries flags the campus would drop; the copy rules (no dashes, no "tithe", American spelling, and the rest). Injected faults are each rejected (`_build/negtest.py`).

**Simulated:** `_build/simulate_wenna.py` runs the reference scheduler over the shipped JSON of Part I and this arc together: first contact, the curriculum for every pair of weakest deeds, both exams by every deed, the stops, number fifteen by both routes, the audience's buttons, the hour inside, and a second reading with every compression choice and aside. It checks the sway arithmetic against the engine's rounding.

**Not verified:** nothing has run in Godot; C1 and C5 do not exist yet; the deed and audience sites are read from code.

