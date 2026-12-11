# Cael Morn: The Seventh Layer (archmage arc v1)

**Status:** Ruled 2026-10-15 (every ruling as recommended); drafted 2026-10-14. W5, task 9: Cael Morn's resolution arc, built on Wenna's seat kit with three trials instead of two, and the shadow arc for a save where they are the traitor. Checked against `main` at `ac7ad6d`, Part I v1.0.4, Wenna's arc and the other five seats. **v1.0.1 (2026-10-22, with W7):** one sentence in the hour inside no longer says the gatehouse wards are still breaking, which stops being true once Raise the Threshold Wards is done; it holds either way. Package `arc_namer_v1_0_1.zip`.

**Package:** `arc_namer_v1_0_1.zip`: three data files and one patch to `resolutions.json`. This doc and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/archmage_arcs_v1.md` (the six seats together, the shared rulings and the shadow rule), `docs/canon_sheet_v1.md` (4.5, 6.5, 7, 10.2), `docs/quest_hooks_compendium_v1.md` 2.5 and 2.9, `docs/archmage_arc_wenna_v1.md` (the seat kit) and `docs/story_wiring_v1.md` (C1, C3 and C5).

## Summary

Cael asks three dull favors in a single layer: carry a parcel to their people on the road, go and be received by another seat and say what you saw, and get one clause into your next bargain. Each is a layer of an interview, and each answer shows how far into it you can see: the precise one names the layer (you were the delivery; you were being watched too; the paper they slipped you is the point). The quest log renames each favor once it is done, "Carry the Namer's parcel" becoming "Layer Two: Provenance". Layer four hands you a withdrawn paper that proves four layers once failed them, which is the coerce option, put in your pocket on purpose. Layer five, at the audience button, is the disclosure and their stance: they named the narrowing, Kassian read the name, and one of them is wrong about what to do in a small room. United, they spend the hour putting a seventh layer on your gate, and say, for the first time, "I'm finished."

**The strongest case against this:** Three trials make Cael's arc the longest road to an audience, and the third waits on a negotiation, which some players avoid. The renaming log, the arc's signature, is the one piece that needs an engine change beyond C5. And handing the player the coerce leverage inside the arc could read as the game telling them to use it.

**The answer:**

1. Each favor sits on the main loop (crossing their patrols, opening any other audience, any deal) and the amounts are smaller (18, 25, 35) so three low answers still reach 49. If a player never bargains, the audience still opens by any other road, and layer five then enters all three favors as done.
2. The rename is one optional field (`doneText`) read by the quest log; without it the log keeps the dull names, which is also correct, just less fun. The panels already say the layers out loud, so nothing is lost but the flourish.
3. That reading is the point of layer four. Cael says so: what you do with the paper is the rest of the interview. Uniting a player who holds it is the answer Cael respects.

**Confidence:** high on voice; moderate on the three-favor length in play and on the witness trigger (it fires on opening any other seat's audience, even one you withdraw from).

**Cost:** about 3,180 words: 10 panels (2,651), 11 lines (173), the revised audience (261) and one quest (95).

**Needs:** C1 and C5 (`docs/story_wiring_v1.md`), plus three task 9 additions: `when` values that list alternatives (the witness layer), the C3 pin's `coconspirator_namer` flag for the shadow arc, and the quest log's `doneText`. Until they land nothing here fires except the audience patch, which works today.

## Rulings

**Ruled 2026-10-15:** every ruling below, as recommended. They were accepted with the go-ahead for W4, with no overrules.

**CM-1. Three favors, in order**

Layer two is the parcel, handed to the next patrol of theirs your party crosses. Layer three is watching any other seat's audience, reported after it closes. Layer four is a clause in your next accepted deal. Three trials instead of the kit's two, worth 18, 25 or 35 each, so three low answers and layer five reach 49.

*Recommended:* yes. *Confidence:* moderate.

**CM-2. The log renames itself**

Each objective carries `doneText`, a proposed `QuestObjective` field the quest log shows once the objective is done: "Layer Two: Provenance", "Layer Three: Witness", "Layer Four: Terms", "Layer Five: Disclosure", "Layer Six: Resolution". One line in `QuestLogView`; without it the plain text stays.

*Recommended:* yes. *Confidence:* moderate to high.

**CM-3. Cael hands you the leverage**

Every answer at layer four hands over the withdrawn paper (`namer_paper_held`, this reading), and the audience's Coerce now needs it, since its label names it. Before layer four there is no coerce option for Cael.

*Recommended:* yes. *Confidence:* moderate.

**CM-4. The narrowing is Cael's word**

Canon 10.2 calls the narrowing Cael's word. Here Cael found it, did not say it aloud, and Kassian read it and now uses it. Their stance: he is right about the room; one of them is wrong about what to do in a small room. If Cael is the traitor, Kassian gave them the name instead (their betrayal line).

*Recommended:* yes. *Confidence:* high.

**CM-5. The seventh layer**

The hour inside is spent on your gate. Six layers you can count; the seventh looks like the gate. It sets `namer_seventh_layer` for the finale, where it fires once (W6 decides how). Cael says "I'm finished" for the first time.

*Recommended:* yes. *Confidence:* high.

**CM-6. The early answer is "This is layer one"**

In a later reading, once you have done one of their favors, the ask offers it. It skips the parcel and counts as layer two.

*Recommended:* yes. *Confidence:* moderate to high.

**CM-7. Cael as the traitor**

When they are the save's co-conspirator, the ask and layer five are recolored ("Sit somewhere else, this time"; the name he gave), the favors stay, with one line from the Register on each, and the arc ends in the hall. United, they answer, then put the seventh layer on your gate anyway, "not for him". Coerced with their own paper, they keep the measurement and leave the gate alone.

*Recommended:* yes. *Confidence:* moderate.

## How it plays

1. **First contact** (Part I, I-3): seven layers, the seventh slow to open; "Sit." Sets `first_contact_namer`.
2. **A Small Favor** (layer one), at the next new moon: three favors in one layer. Opens the quest "The Seventh Layer".
3. **The Parcel** (layer two), the next time your party crosses their forces.
4. **What You Saw** (layer three), after you next open any other seat's audience.
5. **The Clause** (layer four), after your next accepted deal. The withdrawn paper comes with it.
6. **Layer Five,** at their audience button after layer four, or as soon as unite is open: the disclosure, and the narrowing. Worth 45.
7. **The audience** (layer six), revised: Coerce needs the paper; Unite asks for an hour with your gate.
8. **The Gate** (layer seven), the next campus scene after they unite.
9. **Stops:** once their seat is answered, or they are Corrupted, the favors stop.
10. **If Cael is the traitor,** the shadow arc replaces the ask, layer five and the gate.

## The script

Each panel as it ships. Choices follow the panel; the italic line after a result lists what it does. `{tokens}` are filled before the panel shows (Appendix B).

### A Small Favor

`arc_namer_ask`

**When:** the first new moon after first contact, unless their seat is answered or Corrupted, or they are the traitor. Once per reading, queued. The third choice shows only to a player who has done one of their favors before, and counts as layer two.

> The Sending from Cael Morn arrives in one layer, which is so unlike them that you check it twice.
>
> 'A small favor,' says Cael. 'Three, in fact. You will find them dull. Carry a parcel to the next of my people your party meets on the road. Then go and be received by one of the others, any of them, and tell me what you saw. Then, the next time you sit down to bargain with anyone, get me one clause: that they remember who sent you.'
>
> 'That is all. I am not finished with you, but I am finished asking.'
>
> When the Sending closes there is a parcel at the bastion's door, wrapped in plain paper and tied with a knot you cannot follow to its end.
>
> {remembrance}

**1. Agree.**

'Good,' says Cael, in the same single layer, and closes it. Under your arm the Register writes the date, and under it, very small, the number one. It does not say one of what.

**2. 'Why me?'**

'Because you will do them,' says Cael, 'and I would like to see how.' That is the second layer of the answer. The first was courtesy. You do not hear a third.

**3. 'This is layer one.'**

The line is quiet for so long that you think it has closed. 'Yes,' says Cael at last, and there is a second layer in it now, and a third. 'You have been inside one of mine before.' They do not ask when. 'Then we may skip the parcel. Layer two is entered as recognized.'

*sway +35 (Cael); shown only with `chronicle_namer_layered`; sets `namer_layer_2`.*

### Layers two to four

In order. The low answer is literal; the precise one names the layer.

#### The Parcel

`arc_namer_parcel`

**When:** your party next crosses Cael's forces (not Corrupted) after the ask. Queued. Every answer at the three favors sets `chronicle_namer_layered` (Eternal).

> Cael's people are where they said they would be: a patrol of the Seventh Layer, on the road, waiting, as if they had been waiting there before you set out. Their captain takes the parcel without opening it and hands you, in exchange, a sealed card.
>
> On the card, in a hand so even it looks ruled, is a description of the parcel's carrier: how far you carried it, which way you came, how you held it, whether you shook it. It is accurate. It was written before you arrived.
>
> Cael's Sending arrives while you are still reading. 'What did you deliver?'
>
> {shadow}

**1. 'A parcel.'**

'You delivered a parcel,' Cael agrees, in one layer. 'That is the first answer, and it is true.' The Sending closes. Under your arm the Register writes the number two, very small, and does not say two of what.

*sway +18 (Cael); sets `chronicle_namer_layered` (Eternal).*

**2. 'Whatever was in it.'**

'There was nothing in it,' says Cael. 'Paper and a knot. Try again; not now.' A second layer, under the first, almost kind: 'You are close.'

*sway +25 (Cael); sets `chronicle_namer_layered` (Eternal).*

**3. 'Myself.'**

Silence, and then, for the first time, two layers at once. 'Yes,' says Cael. 'The parcel was a reason for you to walk a road I chose and be seen doing it. The card was a receipt. You were the delivery.' A pause. 'That was layer two. Provenance. Most people take until five.'

*sway +35 (Cael); sets `chronicle_namer_layered` (Eternal).*

#### What You Saw

`arc_namer_witness`

**When:** you next open any other seat's audience after layer two. Queued, so it lands after that audience (and after that seat's own panel, if one plays).

> When the audience is over, Cael's Sending is waiting, as if it had been listening at the door. It may have been.
>
> 'You were received,' says Cael. 'I asked you to watch. What did you see?'
>
> {shadow}

**1. 'Myself, being watched.'**

'Yes,' says Cael. 'Everyone you sit across from is doing to you what I asked you to do to them. That was layer three. Witness. It goes both ways, or it is only spying.'

*sway +35 (Cael); sets `chronicle_namer_layered` (Eternal).*

**2. 'What they wanted.'**

'Everyone sees what people want,' says Cael. 'It is written on them. Look at what you were doing while you looked.'

*sway +25 (Cael); sets `chronicle_namer_layered` (Eternal).*

**3. 'Nothing unusual.'**

'Then you saw nothing,' says Cael, without unkindness. 'It was not nothing. It never is.' Under your arm the Register writes the number three, and does not say three of what.

*sway +18 (Cael); sets `chronicle_namer_layered` (Eternal).*

#### The Clause

`arc_namer_clause`

**When:** your next accepted deal after layer three. Every answer also sets `namer_paper_held`.

> The bargain is struck, and the other party is already rising when you ask for the clause: that they remember who sent you. They look at you strangely, and agree, and then, as if remembering something, take an envelope from their coat. 'A mutual friend asked me to give you this,' they say. 'If you asked.'
>
> Inside is a paper, old, its corners soft, its title page stamped WITHDRAWN. It is a conference paper on enchantment, and in eleven careful pages it proves that a working of four layers once failed Cael Morn, in public.
>
> Cael's Sending arrives before you have finished reading. 'Did you get my clause?'
>
> {shadow}

**1. 'Yes. They'll remember who sent me.'**

'Then they will remember me,' says Cael. 'That was the clause.' A pause. 'You have something of mine in your hand. Keep it. Everyone does.' Under your arm the Register writes the number four.

*sway +18 (Cael); sets `namer_paper_held`, `chronicle_namer_layered` (Eternal).*

**2. 'Yes. And you sent me a paper that could hurt you.'**

'Yes,' says Cael, in more layers than you can count. 'That was layer four. Terms. I put the paper where you would find it, so that we would both know you had it. What you do with it is the rest of the interview.'

*sway +35 (Cael); sets `namer_paper_held`, `chronicle_namer_layered` (Eternal).*

**3. 'Why did they have this?'**

'Because I gave it to them to give to you,' says Cael. 'You asked the right question about the wrong thing. Ask what it is for.'

*sway +25 (Cael); sets `namer_paper_held`, `chronicle_namer_layered` (Eternal).*

### Layer Five

`arc_namer_five`

**When:** you press Seek Audience with Cael after layer four, or whenever unite is already open (then it also enters all three favors as done). Shown at once. The third choice shows only to a player who heard layer five before.

> You are shown to a chair that was placed for you before you decided to come. This time the Namer is looking up.
>
> 'Sit,' says Cael. 'I'm not finished. But I am nearly.'
>
> They lay four cards on the desk between you, one for each thing you did for them: the courtesy, the parcel, the watching, the clause. 'Layers one to four,' they say. 'You have been inside a working since my first Sending. This is layer five, where I tell you so. What it measured is what you do under instruction. Now I know.'
>
> They gather the cards. 'You will want to know what I think of him. Everyone does, eventually. I think he is right about the room.'
>
> 'Every working I build has seven layers because every year there is less to build with, and it takes more layers to hold the same weight. I noticed before I could name it. Then one night I found the name, and I did not say it aloud, because once a thing is named it is true.'
>
> 'The narrowing,' says Cael Morn. 'I named it. He reads everything, so he read that too, and now he says it in his own sentences. He opened the Seal because the room was getting smaller. I add layers. One of us is wrong about what to do in a small room.'
>
> {remembrance}

**1. 'Which of you?'**

'That is layer six,' says Cael. 'You are about to find out, and so am I.' They fold their hands. 'Now. The audience.'

*sway +45 (Cael); sets `chronicle_namer_narrowing_heard` (Eternal).*

**2. 'You're afraid of it.'**

'I am precise about it,' says Cael. 'From the outside the two look the same.' A pause, and another layer under it, very quiet: 'Yes.' 'Now. The audience.'

*sway +45 (Cael); sets `chronicle_namer_narrowing_heard` (Eternal).*

**3. 'The narrowing. You named it before he did.'**

Cael Morn goes quite still, all seven layers at once. 'I have never said that word to anyone,' they say. 'I am going to have to add a layer to everything I own.' They look at you as if you were a working they had not built. 'You have been inside one of mine before,' they say. 'All the way through.' 'Now. The audience.'

*sway +45 (Cael); shown only with `chronicle_namer_narrowing_heard`; sets `chronicle_namer_narrowing_heard` (Eternal).*

### An Audience with The Namer

`resolution_namer`

**Replaces** `resolution_namer` (`patches/resolutions_namer.patch`). What changed: "That is layer one" becomes "You think that is layer one", which is true whether or not you did the favors; Unite asks for an hour with your gate, and the gate itself moves to the panel that plays it; Coerce needs `namer_paper_held`. Overthrow and Withdraw are unchanged.

> You are shown to a chair that was placed for you before you decided to come. The Namer does not look up from the working on their desk. 'I'm not finished. Sit.'
>
> You count the layers you can see in the working and reach four before the count stops behaving. They have been watching you since before you entered the region. They know what layer you are on. You do not.
>
> At last they set the working aside and fold their hands. 'You are here to resolve me,' they say. 'You think that is layer one. Shall we discuss what the others were?'

**1. Unite: accept the interview, all layers**

'You're not finished either,' they say at the end, which you take as approval. The Seventh Layer pledges to the guild. Cael asks one thing in return, in a single layer: to be walked through your edge, and left alone with your gate for an hour.

*resolves: unite.*

**2. Coerce: produce the withdrawn conference paper**

They read the proof that four layers once failed them without any expression at all. 'Provenance,' they say. 'Good.' They comply. From this day forward, everything they make for you carries an eighth layer.

*resolves: coerce; shown only with `namer_paper_held`.*

**3. Overthrow: strip the layers by force**

Each phase of the fight peels one visible layer. It will end at six. You will never see seven. This, too, is architectural.

*resolves: overthrow.*

**4. Withdraw: this is not the day**

'Layer one concludes,' they say, resuming the working. You are not entirely certain the interview stopped when you left.

### The Gate

`arc_namer_inside`

**When:** the first campus scene after they unite (not when they are the traitor). Sets `namer_seventh_layer` for the finale.

> You walk Cael Morn through the edge, and they do not go anywhere else. Not the hall, not the feast, not the library hanging in the air. They stop at the gatehouse, under the arch where the wards were broken from inside, and they study it the way they watched you at first: as if they already knew what it would do, and wanted to see it do it.
>
> Then they go to work on the gate.
>
> It takes the hour. You count six layers as they go down, each one fitted to the last, and then you lose count, because the seventh does not look like anything. It looks like the gate.
>
> 'What does it do?' you ask.
>
> 'It fires once,' says Cael. 'When it matters.' They wipe their hands. 'I'm finished.'
>
> It is the first time you have heard them say it. They seem to find it as strange as you do.
>
> {remembrance}

**1. 'When will it matter?'**

'You'll know,' says Cael. 'That is the whole of the clause. I have put a great deal of work into it being the whole.'

**2. Thank them.**

'Don't,' says Cael. 'You don't know what it does yet. Thank me after.' A pause, and a second layer: 'If there is an after. That is also in the clause.'

### The Register on a repeat reading

`{remembrance}` when a scene repeats an earlier reading's:

**Asides**

- *ask:* 'On file,' the Register murmurs. 'One layer last time as well. The Register checked it twice then, too.'
- *five:* 'On file,' the Register murmurs. 'The same four cards. The same word. They still have not said it to anyone else.'
- *inside:* 'On file,' the Register murmurs. 'The same six layers. The Register still cannot see the seventh.'
- *shadow_ask:* 'On file,' the Register murmurs. 'One layer, last time too. Somewhere else, they said.'
- *shadow_five:* 'On file,' the Register murmurs. 'The same name, given the same way.'
- *shadow_end:* 'On file,' the Register murmurs. 'The same drawings. You were not in them last time either.'

### The quest: The Seventh Layer

`q_resolve_namer`, Timeline, Story; shown from `namer_ask_set`.

*Cael Morn asked three small favors of you, in a single layer, which is not like them. You will find them dull. That is probably the point.*

1. Carry the Namer's parcel (`namer_layer_2`). Once done it reads: *Layer Two: Provenance*
2. Be received by another seat, and watch (`namer_layer_3`). Once done it reads: *Layer Three: Witness*
3. Get the Namer's clause into a bargain (`namer_layer_4`). Once done it reads: *Layer Four: Terms*
4. Return to the Namer (`namer_layer_5`). Once done it reads: *Layer Five: Disclosure*
5. Answer the Namer's seat (`qe_archmage_answered_namer`). Once done it reads: *Layer Six: Resolution*

## The shadow arc (when Cael is the traitor)

When Cael is this save's co-conspirator (`coconspirator_namer`), Part I's I-4 is their first contact. The favors stay, each recolored by a line from the Register; the ask, layer five and the gate are replaced. The arc ends in the hall, in front of the Cael of that afternoon. United, they answer and then lay the seventh layer anyway; coerced, they answer and leave your gate alone. The ending needs angle 4 or Part III.

### Somewhere Else, This Time

`arc_namer_shadow_ask`

**When:** as the ask, when they are the traitor. Same flags.

> The Sending from Cael Morn arrives in one layer, which is so unlike them that you check it twice.
>
> 'You were not supposed to be standing there,' says Cael. 'I have said that. I have not stopped saying it.'
>
> 'So. Three favors. You will find them dull. A parcel, to the next of my people on your road. An audience with one of the others, watched. A clause in your next bargain: that they remember who sent you. You will do them, because you want to know what I am, and I want to know what you are, and neither of us will ask.'
>
> When the Sending closes there is a parcel at the bastion's door, tied with a knot you cannot follow to its end.
>
> {remembrance}

**1. Agree.**

'Good,' says Cael, and then, in a layer so quiet you nearly miss it: 'Sit somewhere else, this time.'

**2. 'You meant to kill her.'**

'I meant to silence her,' says Cael. 'It was architectural. You were not in the drawings.' The Sending closes one layer at a time, the last of them very carefully.

### The favors, recolored

`{shadow}` in the three favor panels, when they are the traitor:

**Lines**

- *parcel:* The Register notes that the last delivery this hand arranged was a candidate to the dais, and that it did not go as drawn.
- *witness:* The Register notes that the Namer once watched a whole hall from the honored chair, and saw everything in it but you.
- *clause:* The Register notes that the Namer's papers were withdrawn once before. It does not say what else was.

### The Name He Gave

`arc_namer_shadow_five`

**When:** as layer five, when they are the traitor. Worth the same 45.

> You are shown to a chair that was placed for you before you decided to come. The Namer is looking up, and has been for some time.
>
> They lay four cards on the desk between you, one for each thing you did for them: the courtesy, the parcel, the watching, the clause. 'Layers one to four,' they say. 'You have been inside a working since my first Sending. This is layer five, where I tell you so.'
>
> 'You want the rest. Here is what I will give you here. For years I had a thing I could not name: every working needed more layers than the last to hold the same weight, every year, everywhere. He gave me the name for it. The narrowing. When he said it, it was true, and I could not unsay it.'
>
> 'He opened the Seal because the room was getting smaller. I opened the wards because he had named the room. The design was her: the voice that names. You were not in the design.' They fold their hands. 'The rest is layer six. Ask me in the hall.'
>
> {remembrance}

**1. 'In the hall, then.'**

'In the hall,' says Cael. 'Sit.' You are already sitting. 'Now. The audience.'

*sway +45 (Cael); sets `chronicle_namer_shadow_five_heard` (Eternal).*

**2. 'You could have unsaid it.'**

'Nothing named is unsaid,' says Cael. 'That is the whole of my school.' A pause, another layer: 'I have been trying anyway.' 'Now. The audience.'

*sway +45 (Cael); sets `chronicle_namer_shadow_five_heard` (Eternal).*

**3. 'He gave you the name, and you couldn't unsay it.'**

Cael Morn goes still, all seven layers at once. 'You have heard me say this before,' they say. 'You came back to hear it twice.' They seem to find that harder than anything else you could have done. 'Now. The audience.'

*sway +45 (Cael); shown only with `chronicle_namer_shadow_five_heard`; sets `chronicle_namer_shadow_five_heard` (Eternal).*

### What Did He Show You?

The two endings. Which plays is decided by the verb that answered their seat.

#### United: penance

`arc_namer_shadow_penance`

**When:** the first campus scene after they unite, once angle 4 has been seen or Part III is open. Sets `shadow_namer_penance` and `namer_seventh_layer`.

> You walk Cael Morn through the edge and into the ceremony hall, and they stop at the foot of the dais, in front of the Cael Morn of that afternoon.
>
> That one is caught mid-stride, one palm flat on the sphere as it breaks, every layer of them turned toward the lectern. The spell runs from their hand in a line of white fire, past the place where you stood, toward the Provost.
>
> 'You opened the wards,' you say. 'What did he show you?'
>
> 'A name,' says Cael. 'He showed me the passage where the Seal holds, and the world narrowing inside it, one generation at a time, until the last of us dies with no one to teach. Then he named it for me. The narrowing. I had been trying to name it for years.' They look at the spell. 'He asked for two things. The wards, from inside. And the voice that names new wizards: silence it, so the schools stop renewing themselves and the old order ends with the Seal. Her voice. It was architectural. I drew it myself.'
>
> 'You were not in the drawings,' they say. 'You stepped into them anyway. I have been trying for a year to name what that was.' They are quiet a long time. 'I'm not finished. But I know which layer I am on. I will stand on that dais at the end.'
>
> Then they go out to the gatehouse and work on your gate for the rest of the hour. You count six layers going down, and lose count at the seventh.
>
> {remembrance}

**1. 'Who is the seventh for?'**

'Not for him,' says Cael. 'That is all of it you get.' Under your arm the Register writes their answer in seven layers, very small, and under it, in its own hand: 'Named.'

**2. Say nothing.**

You say nothing. 'Sit,' says Cael, when they have finished, and it takes you a moment to understand that they mean it kindly.

#### Coerced: treachery

`arc_namer_shadow_treachery`

**When:** the same, after you coerce them. Sets `shadow_namer_treachery` and no gate layer.

> You walk Cael Morn through the edge and into the ceremony hall, and they stop at the foot of the dais, in front of the Cael Morn of that afternoon.
>
> That one is caught mid-stride, one palm flat on the sphere as it breaks, every layer of them turned toward the lectern. The spell runs from their hand in a line of white fire, past the place where you stood, toward the Provost.
>
> 'You opened the wards,' you say. 'What did he show you?'
>
> 'A name,' says Cael. 'He showed me the passage where the Seal holds, and the world narrowing inside it, one generation at a time, until the last of us dies with no one to teach. Then he named it for me. The narrowing. I had been trying to name it for years.' They look at the spell. 'He asked for two things. The wards, from inside. And the voice that names new wizards: silence it, so the schools stop renewing themselves and the old order ends with the Seal. Her voice. It was architectural. I drew it myself.'
>
> 'You coerced me with a paper I gave you,' says Cael. 'You did exactly what you were measured to do. I have the measurement now.' They do not go near your gate. 'I will stand where you put me.'
>
> {remembrance}

**1. 'Cael.'**

'I'm not finished,' they say, and for the first time it sounds like a promise to someone else.

**2. Walk them out.**

You walk them out. At the gatehouse they stop and look at your gate for a long time, as if counting layers that are not there yet.

## Canon added

1. **Cael's arc is an interview in seven layers:** courtesy, provenance, witness, terms, disclosure, resolution, and the seventh on the gate.
2. **The parcel held nothing.** The card described its carrier before the carrier arrived. You were the delivery.
3. **The withdrawn paper** (eleven pages proving four layers once failed Cael in public) is handed to the player at layer four, on Cael's instruction.
4. **The narrowing** is Cael's word, found by Cael; Kassian read it and uses it (CM-4).
5. **The seventh layer** on the Anchorhold's gate fires once, when it matters. Cael says "I'm finished" for the first time when it is done.
6. **If Cael is the traitor:** Kassian showed them the passage, named the narrowing for them, and asked for the wards and for the voice that names. They drew the design themselves. You were not in the drawings.

Canon sheet v1.6 records these as ruled.

## Appendix A: Beats

In evaluation order. Lines are file-local, so these beats read only `arc_namer.json`'s lines.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `namer_ask` | `on_lunation_turn` | (any); requires `first_contact_namer`; not with `qe_archmage_answered_namer`, `qe_archmage_corrupted_namer`, `coconspirator_namer`, `namer_layer_5` | `arc_namer_ask` | Timeline, `namer_ask_set` | also Eternal `chronicle_namer_ask_seen`; remembers by `chronicle_namer_ask_seen` |
| `namer_shadow_ask` | `on_lunation_turn` | (any); requires `first_contact_namer`, `coconspirator_namer`; not with `qe_archmage_answered_namer`, `qe_archmage_corrupted_namer`, `namer_layer_5` | `arc_namer_shadow_ask` | Timeline, `namer_ask_set` | also Eternal `chronicle_namer_shadow_ask_seen`; remembers by `chronicle_namer_shadow_ask_seen` |
| `namer_parcel` | `on_forces_met` | archmage=namer, corrupted=false; requires `namer_ask_set`; not with `qe_archmage_answered_namer`, `qe_archmage_corrupted_namer` | `arc_namer_parcel` | Timeline, `namer_layer_2` |  |
| `namer_witness` | `on_audience_open` | archmage=wenna or aurel or hess or joren or conductor or engineer; requires `namer_layer_2`; not with `qe_archmage_answered_namer`, `qe_archmage_corrupted_namer` | `arc_namer_witness` | Timeline, `namer_layer_3` |  |
| `namer_clause` | `on_deed` | deed=table; requires `namer_layer_3`; not with `qe_archmage_answered_namer`, `qe_archmage_corrupted_namer` | `arc_namer_clause` | Timeline, `namer_layer_4` |  |
| `namer_five_after_favors` | `on_audience_open` | archmage=namer; requires `namer_layer_4`; not with `qe_archmage_answered_namer`, `qe_archmage_corrupted_namer`, `coconspirator_namer` | `arc_namer_five` | Timeline, `namer_layer_5` | group namer_five; immediate; remembers by `chronicle_namer_narrowing_heard`; lore `the_narrowing` |
| `namer_five_unite_open` | `on_audience_open` | archmage=namer, unite_open=true; not with `qe_archmage_answered_namer`, `qe_archmage_corrupted_namer`, `coconspirator_namer` | `arc_namer_five` | Timeline, `namer_layer_5` | group namer_five; immediate; also timeline `namer_layer_2`, `namer_layer_3`, `namer_layer_4`; remembers by `chronicle_namer_narrowing_heard`; lore `the_narrowing` |
| `namer_shadow_five_after_favors` | `on_audience_open` | archmage=namer; requires `namer_layer_4`, `coconspirator_namer`; not with `qe_archmage_answered_namer`, `qe_archmage_corrupted_namer` | `arc_namer_shadow_five` | Timeline, `namer_layer_5` | group namer_five; immediate; remembers by `chronicle_namer_shadow_five_heard`; lore `the_narrowing` |
| `namer_shadow_five_unite_open` | `on_audience_open` | archmage=namer, unite_open=true; requires `coconspirator_namer`; not with `qe_archmage_answered_namer`, `qe_archmage_corrupted_namer` | `arc_namer_shadow_five` | Timeline, `namer_layer_5` | group namer_five; immediate; also timeline `namer_layer_2`, `namer_layer_3`, `namer_layer_4`; remembers by `chronicle_namer_shadow_five_heard`; lore `the_narrowing` |
| `namer_inside` | `on_scene_ready` | screen=campus; requires `qe_archmage_united_namer`; not with `coconspirator_namer` | `arc_namer_inside` | Timeline, `namer_inside` | also Eternal `chronicle_namer_inside_seen`; also timeline `namer_seventh_layer`; remembers by `chronicle_namer_inside_seen`; lore `the_seventh_layer` |
| `namer_shadow_end_united_angle` | `on_scene_ready` | screen=campus; requires `coconspirator_namer`, `qe_archmage_united_namer`, `angle_4_seen`; not with `qe_archmage_corrupted_namer` | `arc_namer_shadow_penance` | Timeline, `shadow_namer_answered` | group namer_shadow_end; also Eternal `chronicle_namer_shadow_end_seen`; also timeline `shadow_namer_penance`, `namer_seventh_layer`; remembers by `chronicle_namer_shadow_end_seen`; lore `what_he_showed_namer` |
| `namer_shadow_end_united_part` | `on_scene_ready` | screen=campus; requires `coconspirator_namer`, `qe_archmage_united_namer`, `chronicle_part_3`; not with `qe_archmage_corrupted_namer` | `arc_namer_shadow_penance` | Timeline, `shadow_namer_answered` | group namer_shadow_end; also Eternal `chronicle_namer_shadow_end_seen`; also timeline `shadow_namer_penance`, `namer_seventh_layer`; remembers by `chronicle_namer_shadow_end_seen`; lore `what_he_showed_namer` |
| `namer_shadow_end_coerced_angle` | `on_scene_ready` | screen=campus; requires `coconspirator_namer`, `qe_archmage_coerced_namer`, `angle_4_seen`; not with `qe_archmage_corrupted_namer` | `arc_namer_shadow_treachery` | Timeline, `shadow_namer_answered` | group namer_shadow_end; also Eternal `chronicle_namer_shadow_end_seen`; also timeline `shadow_namer_treachery`; remembers by `chronicle_namer_shadow_end_seen`; lore `what_he_showed_namer` |
| `namer_shadow_end_coerced_part` | `on_scene_ready` | screen=campus; requires `coconspirator_namer`, `qe_archmage_coerced_namer`, `chronicle_part_3`; not with `qe_archmage_corrupted_namer` | `arc_namer_shadow_treachery` | Timeline, `shadow_namer_answered` | group namer_shadow_end; also Eternal `chronicle_namer_shadow_end_seen`; also timeline `shadow_namer_treachery`; remembers by `chronicle_namer_shadow_end_seen`; lore `what_he_showed_namer` |

## Appendix B: Tokens

| Token | Kind | Source | Fallback |
|---|---|---|---|
| `{shadow}` | line | lines key `shadow`, matched on beat, traitor | the key's fallback line, if it has one |
| `{remembrance}` | line | lines key `remembrance`, matched on beat, remembered | the key's fallback line, if it has one |

## Appendix C: Tuning

Cael's resistance is 0.5; unite needs 40 and corruption at most 1; coerce needs sentiment from -20 to 39, corruption at most 2 and the second dossier hint. A shift lands as raw times (1 minus resistance), in single precision, truncated toward zero (`CampaignState.ShiftSentiment`).

| Raw | Lands as |
|---|---|
| 18 | 9 |
| 25 | 12 |
| 35 | 17 |
| 45 | 22 |

| Path | Total |
|---|---|
| 3 low answers, then the revelation | 49 |
| 3 precise answers, before the revelation | 51 |
| 3 precise answers and the revelation | 73 |
| Foreknowledge at the ask (later readings), 2 low, the revelation | 57 |

Each path starts from whatever sentiment the reading has already given them: each fight won in their region adds 2, a fair deal there adds 2, cleansing corruption there adds 4 or 2, and a patrol of theirs slain costs 5 (`ExpeditionManager`). Layer two is a crossing with their forces, not a fight, so it costs nothing unless you fight them.

## Appendix D: Wiring this arc needs

Specified in `docs/story_wiring_v1.md`.

- C1 as specified, with `excludes`, `rememberFlag`, groups and file-local lines.
- C5: the sway fields, `on_lunation_turn`, `on_deed`, `on_audience_open` and `screen` on `on_scene_ready`.
- Task 9: a `when` value may be a list (layer three waits for any of the other six seats).
- Task 9: the C3 pin's `coconspirator_<id>` flag and the context argument `traitor`.
- Task 9: `QuestObjective.DoneText`, shown in place of `Text` once the objective is done.

## Appendix E: The package

| Path | What |
|---|---|
| `Data/Encounters/arc_namer.json` | The 10 arc panels. Loaded by id only. |
| `Data/Story/arc_namer.json` | The arc's scheduler table: 14 beats, 11 lines and the `lineTokens` map. |
| `Data/Quests/arc_namer.json` | The Seventh Layer (`q_resolve_namer`). |
| `patches/resolutions_namer.patch` | `git apply` from the repo root: the revised audience. `git apply --check` is clean on `ac7ad6d`. |

**Lore ids granted** (bodies are W7): `the_narrowing`, `the_seventh_layer`, `what_he_showed_namer`.

**Proposed fields used:** `swayArchmage` (C5: the archmage whose sentiment the choice shifts), `swayAmount` (C5: the raw shift, before the archmage's swayResistance), `doneText` (task 9: the text an objective shows once it is done (the quest log renames Cael's favors layer by layer)). The build accepts them where they are declared and nowhere else. Until the engine adds them, the game's JSON reader ignores them, so the data loads and simply does without.

**Verified by the build:** every key is a field of its C# class or a declared proposal; no id, title, quest or bark collides with `main`, the prologue, Part I, Wenna's arc or the other seats; every hook, `when` value, substitution, `show` target and token resolves, and every line a beat can reach is keyed on something it supplies; every flag a beat, choice or quest waits on is produced by this package, the packages it reads, the engine, or a later task (listed as future flags); the trial panels pay the seat's three amounts with the precise answer in a different place on each; the worst completed path reaches 45; the audience keeps its id, title, key order and verbs, and no unite or coerce choice carries flags the campus would drop; the copy rules (no dashes, no "tithe", American spelling, and the rest). Injected faults are each rejected (`_build/negtest.py`).

**Simulated:** `_build/simulate_seats.py` runs the reference scheduler over the shipped JSON of Part I, Wenna's arc and all six seats together: the ask, the favors in order (and out of order, refused), the witness ignoring Cael's own audience, the paper and the coerce button, layer five by both routes, the gate, a second reading with the early answer, and the shadow arc with both endings.

**Not verified:** nothing has run in Godot; C1, C3 and C5 do not exist yet; the raise sites are read from code.

