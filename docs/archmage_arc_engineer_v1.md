# Bram Korro: Not Yet, But Close (archmage arc v1)

**Status:** Ruled 2026-10-15 (every ruling as recommended); drafted 2026-10-14. W5, task 9: Bram Korro's resolution arc, built on Wenna's seat kit, with the shadow arc for a save where he is the traitor. Checked against `main` at `ba8a0bb`, Part I, Wenna's arc and the other five seats. **v1.0.1 (2026-10-15, with W4):** one sentence in both shadow endings. The frozen Bram of that afternoon had his other hand in a pocket, but the prologue and the sixth angle have the traitor's other hand raised toward the lectern; it is raised now. Package `arc_engineer_v1_0_1.zip`.

**Package:** `arc_engineer_v1_0_1.zip`: three data files and one patch to `resolutions.json`. This doc and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/archmage_arcs_v1.md` (the six seats together, the shared rulings and the shadow rule), `docs/canon_sheet_v1.md` (4.5, 6.5, 7, R30), `docs/quest_hooks_compendium_v1.md` 1.4, 2.7 and 2.9, `docs/archmage_arc_wenna_v1.md` (the seat kit) and `docs/story_wiring_v1.md` (C1, C3 and C5).

## Summary

A crate arrives from the Workshop: two prototypes and a page of instructions. Carry one into your next fight and the other into the fight after, won or lost, because either result is data. After each, Bram's Sending asks for a report, and the precise answer is what surprised you, not the result and not a verdict. The second device clicks before your mistakes, and the click he built it for is the one that is wrong: if it is never wrong, it is not an instrument, it is a reading. At the audience button he shows you the third trial, which he has been running for forty years: the narrowing is real, and the Seal reads like a governor on an engine. Kassian is not wrong about the curve; he is wrong that he knows what happens when you take the governor off. You build a small one first. United, he walks the campus with his hands in his pockets, touches nothing, and writes one line about the mending spell: it's tired; bring it something; see page forty-four.

**The strongest case against this:** Any fight runs a trial, so Bram's arc is the quickest of the seven and can finish its trials in two fights without the player noticing what the devices did. And his resistance of 0.1 makes him the easiest seat to sway outright, so his arc is the least needed.

**The answer:**

1. Quick is in character ("I will be very annoyed if you are careful with them") and the report is where the arc lives: each panel says what the device did before it asks, so the player can answer from the page, and the low answer ("Here's how the fight went") is the one Bram refuses.
2. Low resistance is why the amounts drop to 15, 20 and 25 (the kit's 20, 25 and 35 would land a worst path of 67). What the arc adds is not the sway; it is the only seat that argues against Kassian's certainty without arguing against his data.

**Confidence:** high on voice and on the governor argument; moderate on how the trials feel when they land after a lost fight, and on the tuning.

**Cost:** about 3,022 words: 9 panels (2,473), 12 lines (177), the revised audience (288) and one quest (84).

**Needs:** C1 and C5 (`docs/story_wiring_v1.md`), plus the C3 pin's `coconspirator_engineer` flag for the shadow arc. Until they land nothing here fires except the audience patch, which works today.

## Rulings

**Ruled 2026-10-15:** every ruling below, as recommended. They were accepted with the go-ahead for W4, with no overrules.

**BK-1. Two field trials, outcome-blind**

The next two fights after the crate, won or lost (not the prologue), run the two prototypes in order: the Steady Hand, then the Second Opinion. One line of each panel changes with the result. Worth 15, 20 or 25, which his resistance turns into 13, 18 or 22; two low answers and the third trial reach 48.

*Recommended:* yes. *Confidence:* moderate.

**BK-2. The precise answer is what surprised you**

Bram wants a report, not the fight and not a verdict. The low answer gives the fight, the middle one a verdict ("It works"), the precise one the thing the device did that it was not supposed to.

*Recommended:* yes. *Confidence:* high.

**BK-3. His stance: the curve is real; the result is not read**

Canon from here: he has measured the narrowing for forty years and the Seal reads like a governor on the engine of the world. Kassian is not wrong about the curve; he read the end of it and called it the result. Nobody knows what happens with the governor off, so you build a small one first, and you do not run the experiment on a hall full of people.

*Recommended:* yes. *Confidence:* high.

**BK-4. The Second Opinion**

The second device clicks before mistakes, and the click Bram built it for is the wrong one: "If it's never wrong, it isn't an instrument. It's a reading." It is the arc's quiet argument against a man who reads.

*Recommended:* yes. *Confidence:* moderate to high.

**BK-5. Page forty-four**

His note on the mending spell points at its weakest strand, which he warned about three years before the hall. It ties his hour inside to the infirmary's restoration quest (compendium 1.4), without changing that quest.

*Recommended:* yes. *Confidence:* moderate.

**BK-6. The early answer**

In a later reading, once you have reported on a prototype, the crate offers "Write the report before the fight". It counts as the first trial.

*Recommended:* yes. *Confidence:* moderate to high.

**BK-7. Bram as the traitor**

When he is the save's co-conspirator his ask, third trial and hour inside are replaced; the trials stay, with one line from the Register on each. Kassian read him the end of his own curve and showed him a schematic where everything works. No line in the shadow arc or the shared trials points at the Korro Apparatus (canon R30); the build checks it.

*Recommended:* yes. *Confidence:* moderate.

## How it plays

1. **First contact** (Part I, I-3): his notebook, your practical in it, "Subject persists." Sets `first_contact_engineer`.
2. **Field Trials,** at the next new moon: the crate. Opens the quest "Not Yet, But Close".
3. **The Steady Hand,** after your next fight, won or lost.
4. **The Second Opinion,** after the fight after that.
5. **The Third Trial,** when you next seek his audience after the second, or as soon as unite is open. Worth 25.
6. **The audience,** revised: Unite asks when he can come in, three ways.
7. **Page Forty-Four,** the next campus scene after he unites.
8. **Stops:** once his seat is answered, or he is Corrupted, the trials stop.
9. **If he is the traitor,** the shadow arc replaces the crate, the third trial and the hour inside.

## The script

Each panel as it ships. Choices follow the panel; the italic line after a result lists what it does. `{tokens}` are filled before the panel shows (Appendix B).

### Field Trials

`arc_engineer_ask`

**When:** the first new moon after first contact, unless his seat is answered or Corrupted, or he is the traitor. Once per reading, queued. The third choice shows only to a player who has reported on a prototype before, and counts as the first trial.

> A crate arrives at the bastion's door by Workshop courier, stenciled THIS WAY UP on every side, including the bottom. Inside, packed in straw, are two devices and a notebook page.
>
> The page says, in a hand that gets faster as it goes: 'Field trials. Two prototypes. Carry the first into your next fight. It will either work or not work. EITHER IS DATA. Report. Then the second. Do not try to make them work. Do not try to make them fail. Just fight, and watch, and tell me what happened. I will be very annoyed if you are careful with them.' Underlined twice.
>
> Under that, smaller: 'P.S. The third trial I will run myself. I have been running it for a while.'
>
> {remembrance}

**1. Pack them.**

You pack them. One of them hums. The page did not say anything about humming. You decide to report it.

**2. 'What do they do?'**

There is a second page under the first, which answers exactly this question, at length, with diagrams. The last line is 'not yet, but close.'

**3. Write the report before the fight.**

You send a report back by the same courier before you have fought at all: what the first device will do, what it will fail to do, and what will surprise him. His answer comes back the same day, one word, underlined three times: 'HOW.' Under it, smaller: 'Trial one entered as run. Carry the second.'

*sway +25 (Bram); shown only with `chronicle_engineer_trialed`; sets `engineer_trial_1_done`.*

### The field trials

In order, one per fight, won or lost.

#### The Steady Hand

`arc_engineer_steady_hand`

**When:** the first fight after the crate, won or lost. Queued. The second line changes with the result (below). Every answer sets `chronicle_engineer_trialed` (Eternal).

> The first device rode on your belt through the whole fight, humming, and did exactly one thing: at the worst moment of it, when everything was going badly, it went perfectly still, and so did your hand. Then it got very hot.
>
> {trial_outcome}
>
> Bram's Sending arrives before you have finished bandaging. 'Report. Everything. Start with what surprised you.'
>
> {shadow}

**1. 'Here's how the fight went.'**

'I don't want the fight,' says Bram. 'I can get the fight from anybody. I want the device. What did the device do?' 'Carry the second,' he says. 'Same rules.'

*sway +15 (Bram); sets `chronicle_engineer_trialed` (Eternal).*

**2. 'It went still at the worst moment, and so did I. Then it got hot. That wasn't supposed to happen, was it?'**

'NO,' says Bram, delighted. 'It wasn't. Write that down. No, I'll write it down.' Pages, turning fast. 'It isn't steadying your hand. It's steadying you. The heat is what that costs. I have been calling it the wrong thing for three years.' 'Carry the second,' he says. 'Same rules.'

*sway +25 (Bram); sets `chronicle_engineer_trialed` (Eternal).*

**3. 'It works.'**

'It works,' Bram repeats, and you can hear him not writing it down. 'Works is a verdict. I asked for a report.' 'Carry the second,' he says. 'Same rules.'

*sway +20 (Bram); sets `chronicle_engineer_trialed` (Eternal).*

#### The Second Opinion

`arc_engineer_second_opinion`

**When:** the next fight after the first trial. The two trials share a group, so one fight never runs both.

> The second device is a small brass box with a dial and no instructions. During the fight it clicked, once, each time you were about to make a mistake, half a breath before you made it. Twice you listened.
>
> {trial_outcome}
>
> Bram's Sending finds you after. 'Report. What did the box do?'
>
> {shadow}

**1. 'It clicked before every mistake I made. Twice I listened. And once it clicked before something that wasn't a mistake.'**

Silence. Then, very quietly, Bram Korro says: 'Which one?' You tell him. He does not say anything for a while. 'That's the one I built it for,' he says. 'The click that's wrong. If it's never wrong, it isn't an instrument. It's a reading.' A scratch of pen. 'Write it down. I'll write it down.' 'Good. Come and see the third. I want you there before I run it.'

*sway +25 (Bram); sets `chronicle_engineer_trialed` (Eternal).*

**2. 'It's a warning box.'**

'It's a box,' says Bram. 'What it is, is what it did. What did it do?' 'Good. Come and see the third. I want you there before I run it.'

*sway +20 (Bram); sets `chronicle_engineer_trialed` (Eternal).*

**3. 'I didn't notice.'**

'Then that's the data,' says Bram, and writes it down, and does not sound pleased. 'Subject did not notice. Underlined once.' 'Good. Come and see the third. I want you there before I run it.'

*sway +15 (Bram); sets `chronicle_engineer_trialed` (Eternal).*

**The result line (`{trial_outcome}`)**

- *won:* You won. The device is warm, and smells of hot tin.
- *lost:* You lost. The device is warm, and smells of hot tin, and does not seem to mind.

### The Third Trial

`arc_engineer_third_trial`

**When:** you press Seek Audience with him once both trials are done, or whenever unite is already open. Shown at once. The third choice shows only to a player who saw it before.

> Bram Korro's cart is parked at your threshold with three projects aboard and a fourth on the ground, covered with a sheet. He pulls the sheet off without ceremony. Under it is a board with a curve drawn on it in chalk: forty years of figures, every one going the same way.
>
> 'The third trial,' he says. 'I've been running it for forty years. Fewer people every year can learn to cast at all. I measured it every way I know. It's real.' He taps the board. 'And I measured the Seal, back when it was in one piece. It reads like a governor. A thing that keeps an engine from running too fast. Turned down a little more every year.'
>
> He is quiet for a moment, which for him is a long time.
>
> 'He's not wrong about the curve,' says Bram. 'He's wrong that he knows what happens when you take the governor off. Nobody knows. That's why you run the experiment.' He wipes the chalk from his hands. 'You don't run it on the whole world. You don't run it on a hall full of people. You build a small one first. That's all an engineer is: someone who builds a small one first.'
>
> {remembrance}

**1. 'What would a small one look like?'**

'I don't know yet,' he says, happily. 'That's the good part.' He covers the board again. 'Now. The audience.'

*sway +25 (Bram); sets `chronicle_engineer_experiment_heard` (Eternal).*

**2. 'You agree with him.'**

'About the curve,' says Bram. 'Not about the result. He read the end of the curve and called it the answer. A curve isn't an answer. It's a question you've measured very carefully.' 'Now. The audience.'

*sway +25 (Bram); sets `chronicle_engineer_experiment_heard` (Eternal).*

**3. 'He read the end of the curve and called it the result.'**

Bram stares at you. Then he takes out his notebook, finds a page, and turns it around: the same sentence, in his hand, dated a year ago. 'I never said that out loud,' he says. 'I wrote it down so I wouldn't.' He looks at you the way he looks at a device that has just done something it was not supposed to. 'Subject persists,' he murmurs. 'Underlined twice.' 'Now. The audience.'

*sway +25 (Bram); shown only with `chronicle_engineer_experiment_heard`; sets `chronicle_engineer_experiment_heard` (Eternal).*

### An Audience with The Engineer

`resolution_engineer`

**Replaces** `resolution_engineer` (`patches/resolutions_engineer.patch`). What changed: Unite no longer plays the hour inside on the spot (it moves to its own panel); it asks when he can come in. The body, Coerce, Overthrow and Withdraw are unchanged.

> Bram Korro's cart is parked at your threshold with three current projects aboard, one of which is on fire in what appears to be a controlled way. 'That wasn't supposed to do that,' he says, pleased. 'Write it down.'
>
> He has concluded from field reports that the Anchorhold is a device: the most interesting device in the world, running unattended, with no documentation. Half his machines work. The other half are research. He knows the difference matters less than everyone thinks.
>
> He has one question, and it is not about power, territory, or the war. 'Can I take notes?'

**1. Unite: let him take notes**

'Notes,' he says. 'Just notes. I won't touch anything.' He will want to. The Korro Workshop pledges to the guild, and so, for better or worse, does the cart. Then he asks when he can come in. He asks three times, in three different ways, in case one of them works.

*resolves: unite.*

**2. Coerce: confiscate the cart**

He hands it over without a word and begins rebuilding all three projects from memory that same night. You have his compliance and none of his attention. The data he keeps on you goes in a different notebook now.

*resolves: coerce.*

**3. Overthrow: dismantle the Workshop**

The fight is the research half of the notebook. Half his devices misfire on purpose, in ways that hurt you both. The randomness is authored, and it is taking measurements. He writes between phases.

*resolves: overthrow.*

**4. Withdraw: this is not the day**

'Provisional result,' he says, chalking something on the cart. 'Come back when you have more data. I will also have more data.' It is not a threat. It is worse: it is a hypothesis.

### Page Forty-Four

`arc_engineer_inside`

**When:** the first campus scene after he unites (not when he is the traitor).

> You walk Bram Korro through the edge, and he stops dead on the far side with both hands in his pockets, because he has decided in advance that this is the only way he will keep them there.
>
> He touches nothing. It costs him visibly. He walks the whole campus with his notebook open and his pencil going, and he diagrams everything: the spell in its line of white fire, the bell holding its note over the belfry, the steam standing over the refectory. He measures the spell with a string he does not let touch it. He stands under the bell for a long time with his eyes shut.
>
> In the infirmary he stops at the mending spell, the only thing in the campus that is still running, and watches it work for a long while. Then he writes one line, and underlines it, and shows you.
>
> "it's tired. bring it something. see p.44."
>
> {remembrance}

**1. 'What's on page forty-four?'**

He turns to it. It is a diagram of the mending spell, drawn from memory, dated three years before the hall, with an arrow at one strand of it and a note: "this one will fray first." 'I sat on the board that approved it,' he says. 'I said it would fray. Nobody listened. It's been fraying for a year in here.' He closes the notebook. 'Bring it something,' he says again, quietly. 'I don't know what. Find out.'

**2. 'Can you fix it?'**

'Not without touching it,' he says, 'and I'm not touching anything.' He looks at the spell the way other people look at a fire in winter. 'I'll write down how. That's nearly the same thing.'

### The Register on a repeat reading

`{remembrance}` when a scene repeats an earlier reading's:

**Asides**

- *ask:* 'On file,' the Register murmurs. 'The same crate. The same stencil, on the bottom as well.'
- *third_trial:* 'On file,' the Register murmurs. 'The same board, the same curve. The chalk is new.'
- *inside:* 'On file,' the Register murmurs. 'The same page. The same underline.'
- *shadow_ask:* 'On file,' the Register murmurs. 'The same careful hand. The same crossing out.'
- *shadow_third_trial:* 'On file,' the Register murmurs. 'The sheet stayed on the board last time as well.'
- *shadow_end:* 'On file,' the Register murmurs. 'Hands in his pockets last time too, the whole way up.'

### The quest: Not Yet, But Close

`q_resolve_engineer`, Timeline, Story; shown from `engineer_ask_set`.

*Bram Korro sent two prototypes and a page of instructions: carry each into a fight, win or lose, and report what it did. Either result is data. The third trial he is running himself, and has been for a while.*

1. Report on the first prototype (`engineer_trial_1_done`).
2. Report on the second (`engineer_trial_2_done`).
3. See the third trial (`engineer_experiment_heard`).
4. Answer the Engineer's seat (`qe_archmage_answered_engineer`).

## The shadow arc (when Bram is the traitor)

When Bram is this save's co-conspirator (`coconspirator_engineer`), Part I's I-4 is his first contact ("I'll have to measure it again"). The trials stay, recolored by a line from the Register; the crate, the third trial and the hour inside are replaced. Canon R30 holds: nothing here points at the Korro Apparatus, and the player makes that connection or does not. United, he promises to write all of it down, both halves; coerced, with the research half confiscated, he will be very precise. The ending needs angle 4 or Part III.

### Measurements

`arc_engineer_shadow_ask`

**When:** as the crate, when he is the traitor. Same flags.

> A crate arrives at the bastion's door by Workshop courier, stenciled THIS WAY UP on every side, including the bottom. Inside are two devices, and a notebook page in a hand that does not get faster as it goes. It is very careful.
>
> 'Field trials. Two prototypes. Carry them into your next two fights. Report what they do. I measured you once, and the measurement was wrong. I need to find out where.'
>
> Under that, crossed out and then written again, smaller: 'That wasn't supposed to happen. You, I mean. I wrote it down.'
>
> {remembrance}

**1. Pack them.**

You pack them. Neither of them hums. You get the impression they were built very carefully, by someone who did not want anything else to go wrong.

**2. Write on the back of the page: 'You measured the spell, too.'**

You send it back by the same courier. It comes back the next day with nothing added, and one corner of the page worn soft, as if someone had held it for a long time.

### The trials, recolored

`{shadow}` in the two trial panels, when he is the traitor:

**Lines**

- *steady_hand:* The Register notes that the hand that built this device was steady once before, on the dais, with its palm on the glass.
- *second_opinion:* The Register notes that the box clicked once at the very start of the fight, before anything had happened. It does not say what it was warning about.

### A Schematic That Works

`arc_engineer_shadow_third_trial`

**When:** as the third trial, when he is the traitor. Worth the same 25.

> Bram Korro's cart is parked at your threshold, and the fourth thing on it is a board under a sheet. He does not pull the sheet off. He stands with one hand on it.
>
> 'The third trial,' he says. 'Forty years of figures, every one going the same way. Fewer people every year can learn to cast at all. And the Seal reads like a governor on the engine of the world, turned down a little more every year.' He does not look at you. 'That part is true. I'd show you the curve. I've shown it to myself every night for a year.'
>
> 'He showed me a schematic where everything does exactly what it's supposed to do. I'd never seen one. Not once in my life. I wanted to see one run.' He takes his hand off the board. 'You want the rest. Ask me where I ran it.'
>
> {remembrance}

**1. 'In the hall, then.'**

'In the hall,' he says, and writes it down, which is the first thing you have seen him write all day. 'Now. The audience.'

*sway +25 (Bram); sets `chronicle_engineer_shadow_experiment_heard` (Eternal).*

**2. 'It didn't work.'**

'No,' says Bram. 'It didn't. That wasn't supposed to happen.' He laughs, once, and it is not a good sound. 'Write it down.' 'Now. The audience.'

*sway +25 (Bram); sets `chronicle_engineer_shadow_experiment_heard` (Eternal).*

**3. 'He showed you a schematic where everything works, and you wanted to see it run.'**

Bram looks at you for a long time. 'You've heard this before,' he says. 'You came back for the same data twice.' He seems to find that the most hopeful thing anyone has done in a year. 'Now. The audience.'

*sway +25 (Bram); shown only with `chronicle_engineer_shadow_experiment_heard`; sets `chronicle_engineer_shadow_experiment_heard` (Eternal).*

### What Did He Show You?

The two endings. Which plays is decided by the verb that answered his seat.

#### United: penance

`arc_engineer_shadow_penance`

**When:** the first campus scene after he unites, once angle 4 has been seen or Part III is open. Sets `shadow_engineer_penance`.

> You walk Bram Korro through the edge and into the ceremony hall. He does not take out his notebook. He walks up to the dais with his hands in his pockets and stops in front of the Bram Korro of that afternoon.
>
> That one is caught mid-stride, one palm flat on the sphere as it breaks, the other hand out of its pocket for once and raised toward the lectern. The spell runs from it in a line of white fire, past the place where you stood, toward the Provost.
>
> 'You opened the wards,' you say. 'What did he show you?'
>
> 'The measurements,' says Bram. 'Mine. He didn't have to show me anything I hadn't measured. The curve, and the Seal throttling the engine. He just read me the end of it, like a result.' He looks at the spell. 'Then he showed me a schematic where everything did exactly what it was supposed to. The wards open from inside. The voice that names goes quiet, so the schools stop renewing themselves and the old order ends with the Seal. Her voice. No misfires. No research half.' A long pause. 'And then you stepped forward. That wasn't supposed to do that. I wrote it down.'
>
> 'I'll stand on that dais at the end,' he says. 'And whatever happens I'll write it down, all of it, the half that works and the half that doesn't. Nobody knows the outcome. That's why you run the experiment.' He takes his hands out of his pockets for the first time since the edge. 'I ran it on the whole world. I'd like to be there when it comes back.'
>
> {remembrance}

**1. 'Then write it down.'**

'I always do,' he says. Under your arm the Register writes his answer in his hand, and under it, in its own: 'Recorded.'

**2. Say nothing.**

You say nothing. He stands in front of himself a while longer, and then, very carefully, does not touch anything.

#### Coerced: treachery

`arc_engineer_shadow_treachery`

**When:** the same, after you coerce him. Sets `shadow_engineer_treachery`.

> You walk Bram Korro through the edge and into the ceremony hall. He does not take out his notebook. He walks up to the dais with his hands in his pockets and stops in front of the Bram Korro of that afternoon.
>
> That one is caught mid-stride, one palm flat on the sphere as it breaks, the other hand out of its pocket for once and raised toward the lectern. The spell runs from it in a line of white fire, past the place where you stood, toward the Provost.
>
> 'You opened the wards,' you say. 'What did he show you?'
>
> 'The measurements,' says Bram. 'Mine. He didn't have to show me anything I hadn't measured. The curve, and the Seal throttling the engine. He just read me the end of it, like a result.' He looks at the spell. 'Then he showed me a schematic where everything did exactly what it was supposed to. The wards open from inside. The voice that names goes quiet, so the schools stop renewing themselves and the old order ends with the Seal. Her voice. No misfires. No research half.' A long pause. 'And then you stepped forward. That wasn't supposed to do that. I wrote it down.'
>
> 'You took the cart,' he says. 'The research half. All of it. You left me the half that works.' He looks at the frozen spell, and at his own frozen hand. 'He'd approve. I'll stand where you put me. I'll be very precise about it.'
>
> {remembrance}

**1. 'Bram.'**

'That wasn't a question,' he says. 'Don't write it down.'

**2. Walk him out.**

You walk him out. He does not stop at the infirmary. He does not look at the mending spell at all.

## Canon added

1. **Bram's field trials** are outcome-blind: the Steady Hand (it steadies you, and the heat is the cost) and the Second Opinion (it clicks before mistakes, and is built for the click that is wrong).
2. **His third trial:** forty years of figures; the narrowing is real; the Seal read like a governor on an engine (BK-3).
3. **"He read the end of the curve and called it the result."** Written in his notebook a year ago, never said aloud.
4. **Page forty-four** of his notebook: the mending spell's weakest strand, warned about three years before the hall.
5. **If Bram is the traitor:** Kassian read him the end of his own measurements and showed him a schematic where everything does what it is supposed to, with no research half. He wanted to see one run.

Canon sheet v1.6 records these as ruled.

## Appendix A: Beats

In evaluation order. Lines are file-local, so these beats read only `arc_engineer.json`'s lines.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `engineer_ask` | `on_lunation_turn` | (any); requires `first_contact_engineer`; not with `qe_archmage_answered_engineer`, `qe_archmage_corrupted_engineer`, `coconspirator_engineer`, `engineer_experiment_heard` | `arc_engineer_ask` | Timeline, `engineer_ask_set` | also Eternal `chronicle_engineer_ask_seen`; remembers by `chronicle_engineer_ask_seen` |
| `engineer_shadow_ask` | `on_lunation_turn` | (any); requires `first_contact_engineer`, `coconspirator_engineer`; not with `qe_archmage_answered_engineer`, `qe_archmage_corrupted_engineer`, `engineer_experiment_heard` | `arc_engineer_shadow_ask` | Timeline, `engineer_ask_set` | also Eternal `chronicle_engineer_shadow_ask_seen`; remembers by `chronicle_engineer_shadow_ask_seen` |
| `engineer_trial_2` | `on_combat_end` | prologue=false; requires `engineer_trial_1_done`; not with `qe_archmage_answered_engineer`, `qe_archmage_corrupted_engineer` | `arc_engineer_second_opinion` | Timeline, `engineer_trial_2_done` | group engineer_trials |
| `engineer_trial_1` | `on_combat_end` | prologue=false; requires `engineer_ask_set`; not with `qe_archmage_answered_engineer`, `qe_archmage_corrupted_engineer` | `arc_engineer_steady_hand` | Timeline, `engineer_trial_1_done` | group engineer_trials |
| `engineer_third_after_trials` | `on_audience_open` | archmage=engineer; requires `engineer_trial_2_done`; not with `qe_archmage_answered_engineer`, `qe_archmage_corrupted_engineer`, `coconspirator_engineer` | `arc_engineer_third_trial` | Timeline, `engineer_experiment_heard` | group engineer_third; immediate; remembers by `chronicle_engineer_experiment_heard`; lore `the_governor` |
| `engineer_third_unite_open` | `on_audience_open` | archmage=engineer, unite_open=true; not with `qe_archmage_answered_engineer`, `qe_archmage_corrupted_engineer`, `coconspirator_engineer` | `arc_engineer_third_trial` | Timeline, `engineer_experiment_heard` | group engineer_third; immediate; also timeline `engineer_trial_1_done`, `engineer_trial_2_done`; remembers by `chronicle_engineer_experiment_heard`; lore `the_governor` |
| `engineer_shadow_third_after_trials` | `on_audience_open` | archmage=engineer; requires `engineer_trial_2_done`, `coconspirator_engineer`; not with `qe_archmage_answered_engineer`, `qe_archmage_corrupted_engineer` | `arc_engineer_shadow_third_trial` | Timeline, `engineer_experiment_heard` | group engineer_third; immediate; remembers by `chronicle_engineer_shadow_experiment_heard`; lore `the_governor` |
| `engineer_shadow_third_unite_open` | `on_audience_open` | archmage=engineer, unite_open=true; requires `coconspirator_engineer`; not with `qe_archmage_answered_engineer`, `qe_archmage_corrupted_engineer` | `arc_engineer_shadow_third_trial` | Timeline, `engineer_experiment_heard` | group engineer_third; immediate; also timeline `engineer_trial_1_done`, `engineer_trial_2_done`; remembers by `chronicle_engineer_shadow_experiment_heard`; lore `the_governor` |
| `engineer_inside` | `on_scene_ready` | screen=campus; requires `qe_archmage_united_engineer`; not with `coconspirator_engineer` | `arc_engineer_inside` | Timeline, `engineer_inside` | also Eternal `chronicle_engineer_inside_seen`; remembers by `chronicle_engineer_inside_seen`; lore `page_forty_four` |
| `engineer_shadow_end_united_angle` | `on_scene_ready` | screen=campus; requires `coconspirator_engineer`, `qe_archmage_united_engineer`, `angle_4_seen`; not with `qe_archmage_corrupted_engineer` | `arc_engineer_shadow_penance` | Timeline, `shadow_engineer_answered` | group engineer_shadow_end; also Eternal `chronicle_engineer_shadow_end_seen`; also timeline `shadow_engineer_penance`; remembers by `chronicle_engineer_shadow_end_seen`; lore `what_he_showed_engineer` |
| `engineer_shadow_end_united_part` | `on_scene_ready` | screen=campus; requires `coconspirator_engineer`, `qe_archmage_united_engineer`, `chronicle_part_3`; not with `qe_archmage_corrupted_engineer` | `arc_engineer_shadow_penance` | Timeline, `shadow_engineer_answered` | group engineer_shadow_end; also Eternal `chronicle_engineer_shadow_end_seen`; also timeline `shadow_engineer_penance`; remembers by `chronicle_engineer_shadow_end_seen`; lore `what_he_showed_engineer` |
| `engineer_shadow_end_coerced_angle` | `on_scene_ready` | screen=campus; requires `coconspirator_engineer`, `qe_archmage_coerced_engineer`, `angle_4_seen`; not with `qe_archmage_corrupted_engineer` | `arc_engineer_shadow_treachery` | Timeline, `shadow_engineer_answered` | group engineer_shadow_end; also Eternal `chronicle_engineer_shadow_end_seen`; also timeline `shadow_engineer_treachery`; remembers by `chronicle_engineer_shadow_end_seen`; lore `what_he_showed_engineer` |
| `engineer_shadow_end_coerced_part` | `on_scene_ready` | screen=campus; requires `coconspirator_engineer`, `qe_archmage_coerced_engineer`, `chronicle_part_3`; not with `qe_archmage_corrupted_engineer` | `arc_engineer_shadow_treachery` | Timeline, `shadow_engineer_answered` | group engineer_shadow_end; also Eternal `chronicle_engineer_shadow_end_seen`; also timeline `shadow_engineer_treachery`; remembers by `chronicle_engineer_shadow_end_seen`; lore `what_he_showed_engineer` |

## Appendix B: Tokens

| Token | Kind | Source | Fallback |
|---|---|---|---|
| `{trial_outcome}` | line | lines key `trial_outcome`, matched on won | the key's fallback line, if it has one |
| `{shadow}` | line | lines key `shadow`, matched on beat, traitor | the key's fallback line, if it has one |
| `{remembrance}` | line | lines key `remembrance`, matched on beat, remembered | the key's fallback line, if it has one |

## Appendix C: Tuning

Bram's resistance is 0.1; unite needs 40 and corruption at most 1; coerce needs sentiment from -20 to 39, corruption at most 2 and the second dossier hint. A shift lands as raw times (1 minus resistance), in single precision, truncated toward zero (`CampaignState.ShiftSentiment`).

| Raw | Lands as |
|---|---|
| 15 | 13 |
| 20 | 18 |
| 25 | 22 |

| Path | Total |
|---|---|
| 2 low answers, then the revelation | 48 |
| 2 precise answers, before the revelation | 44 |
| 2 precise answers and the revelation | 66 |
| Foreknowledge at the ask (later readings), 1 low, the revelation | 57 |

Each path starts from whatever sentiment the reading has already given him: each fight won in his region adds 4, a fair deal there adds 4, cleansing corruption there adds 7 or 3, and a patrol of his slain costs 9 (`ExpeditionManager`). At his resistance the reading alone opens unite quickly; the arc is the way to hear him first.

## Appendix D: Wiring this arc needs

Specified in `docs/story_wiring_v1.md`.

- C1 as specified, with `excludes`, groups and file-local lines.
- C5: the sway fields, `on_lunation_turn`, `on_audience_open`, `screen` on `on_scene_ready`, and the `QuestEvents` answered flag. The trials use `on_combat_end`, which C1 already raises, won or lost.
- Task 9: the C3 pin's `coconspirator_<id>` flag and the context argument `traitor`.

## Appendix E: The package

| Path | What |
|---|---|
| `Data/Encounters/arc_engineer.json` | The 9 arc panels. Loaded by id only. |
| `Data/Story/arc_engineer.json` | The arc's scheduler table: 13 beats, 12 lines and the `lineTokens` map. |
| `Data/Quests/arc_engineer.json` | Not Yet, But Close (`q_resolve_engineer`). |
| `patches/resolutions_engineer.patch` | `git apply` from the repo root: the revised audience. `git apply --check` is clean on `ba8a0bb`. |

**Lore ids granted** (bodies are W7): `page_forty_four`, `the_governor`, `what_he_showed_engineer`.

**Proposed fields used:** `swayArchmage` (C5: the archmage whose sentiment the choice shifts), `swayAmount` (C5: the raw shift, before the archmage's swayResistance). The build accepts them where they are declared and nowhere else. Until the engine adds them, the game's JSON reader ignores them, so the data loads and simply does without.

**Verified by the build:** every key is a field of its C# class or a declared proposal; no id, title, quest or bark collides with `main`, the prologue, Part I, Wenna's arc or the other seats; every hook, `when` value, substitution, `show` target and token resolves, and every line a beat can reach is keyed on something it supplies; every flag a beat, choice or quest waits on is produced by this package, the packages it reads, the engine, or a later task (listed as future flags); the trial panels pay the seat's three amounts with the precise answer in a different place on each; the worst completed path reaches 45; the audience keeps its id, title, key order and verbs, and no unite or coerce choice carries flags the campus would drop; the copy rules (no dashes, no "tithe", American spelling, and the rest). Injected faults are each rejected (`_build/negtest.py`).

**Simulated:** `_build/simulate_seats.py` runs the reference scheduler over the shipped JSON of Part I, Wenna's arc and all six seats together: the crate, both trials after won and lost fights, one trial per fight, prologue fights ignored, the third trial by both routes, the audience's buttons, the hour inside, a second reading with the early answer, and the shadow arc with both endings.

**Not verified:** nothing has run in Godot; C1, C3 and C5 do not exist yet; the raise sites are read from code.

