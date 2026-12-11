# Ondria Vell: Last Orders (archmage arc v1)

**Status:** Ruled 2026-10-15 (every ruling as recommended); drafted 2026-10-14. W5, task 9: Ondria Vell's resolution arc, built on Wenna's seat kit, with the shadow arc for a save where she is the traitor. Checked against `main` at `ba8a0bb`, Part I v1.0.2, Wenna's arc and the other five seats.

**Package:** `arc_conductor_v1.zip`: three data files and one patch to `resolutions.json`. This doc and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/archmage_arcs_v1.md` (the six seats together, the shared rulings and the shadow rule), `docs/canon_sheet_v1.md` (3.6, 4.5, 6.5, 7), `docs/quest_hooks_compendium_v1.md` 2.6 and 2.9, `docs/archmage_arc_wenna_v1.md` (the seat kit) and `docs/story_wiring_v1.md` (C1, C3 and C5).

## Summary

Ondria asks you to tend her bar for one night. By closing three dead regulars are left at the bar with one thing each left undone: Dace, a soldier, wants to see a fight won properly; Sister Ivo, an almoner of the Fast, a bargain where nobody goes hungry; Old Pell, a drover, the road answered for him. The first two different deeds you do fill two of their orders, and afterwards the regular comes back to the bar and Ondria asks you how it went. The precise answer is the honest count. At the audience button she tells you the third order is hers: every time the sky re-reads itself her regulars die again, and she wants to know whose fault it is. You may say "Mine", which is true. United, she walks the line of the graduating class in the ceremony hall saying their names, and stops in front of the man who has sat at the back of her bar for a year, half-risen from his seat, and does not pour.

**The strongest case against this:** Ondria's orders run on the same three deeds as Wenna's exams, so a player with both arcs open can have a won fight answered twice, by two seats, in one evening. And "whose fault" invites the player to take the blame for the game's own loop, which can read as the game scolding them for playing it.

**The answer:**

1. The deeds are the main loop, which is why both arcs use them, and the two read nothing alike: Wenna grades what you did, Ondria's dead tell you what it meant to them. The scheduler queues panels and shows one at a time, so they never stack on screen. Ondria's rule is also different: whichever two deeds come first, not the weakest.
2. "Mine" is one answer of three, all worth the same. The canon already says the unmakings re-deal her regulars' deaths (compendium 2.6); hearing the player own it is what makes her say "Then finish it", which is the best reason any seat gives you to reach the Convergence.

**Confidence:** high on voice and on the inside beat; moderate on doubling Wenna's deed hooks in play, and on the tuning (her resistance of 0.45 needs the kit's amounts raised).

**Cost:** about 3,320 words: 10 panels (2,767), 15 lines (224), the revised audience (243) and one quest (86).

**Needs:** C1 and C5 (`docs/story_wiring_v1.md`), plus the C3 pin's `coconspirator_conductor` flag for the shadow arc. Until they land nothing here fires except the audience patch, which works today.

## Rulings

**Ruled 2026-10-15:** every ruling below, as recommended. They were accepted with the go-ahead for W4, with no overrules.

**OV-1. The last orders are the first two different deeds**

After the bar night, the first deed you do fills that deed's regular's order (field: Dace; table: Ivo; road: Pell), and the next deed of another kind fills a second. Worth 22, 30 or 40, which her resistance turns into 12, 16 or 22, so two low answers and her own order reach 46.

*Recommended:* yes. *Confidence:* moderate.

**OV-2. Her own order is whose fault**

The third order is hers: the unmakings re-deal her regulars' deaths, and she wants to know whose fault it is. "Mine", "His" and, in a later reading, "Mine, and his" are worth the same. Her stance on Kassian is the canon draft: he counts them as a price; they count themselves as Dace and Ivo and Pell.

*Recommended:* yes. *Confidence:* moderate to high.

**OV-3. Three regulars and a man at the back**

New named dead: Dace, a soldier killed in a rout; Sister Ivo, an almoner of the Fast who righted her bowl in a famine year; Old Pell, a drover who died a day short of home. The regular from her first contact, who sat at the back of the hall, stays unnamed; his niece was in the graduating class.

*Recommended:* yes. *Confidence:* moderate.

**OV-4. Her hour inside is the class, not the ledger**

The audience's Unite keeps the compendium's beat (she reads your ledger of the honored dead and pours all night). Brought inside, she walks the line of twenty-six candidates saying the names of those who died in the running world, and stands in front of her regular, alive and mid-breath, and does not pour.

*Recommended:* yes. *Confidence:* high.

**OV-5. The early answer**

In a later reading, once you have filled one order, the bar night offers "Pour for Dace first. He hates waiting." It fills Dace's order.

*Recommended:* yes. *Confidence:* moderate to high.

**OV-6. Ondria as the traitor**

When she is the save's co-conspirator, half her regulars died in the hall she opened, and they know it. Her bar night, her own order and her hour inside are replaced; the orders stay, with one line from the Register on each. Kassian showed her the passage where necromancy starves first and the dead stop answering; she opened the gate, and filled her own bar.

*Recommended:* yes. *Confidence:* moderate.

## How it plays

1. **First contact** (Part I, I-3): a glass poured every night since Commencement. Sets `first_contact_conductor`.
2. **One Night at the Long Table,** at the next new moon: the bar night and the three regulars. Opens the quest "Last Orders".
3. **The orders,** on the first two different deeds: Dace (a fight won), Ivo (a deal agreed), Pell (a question from the road answered).
4. **Whose Fault,** when you next seek her audience after the second order, or as soon as unite is open. Worth 40.
5. **The audience,** revised: the body no longer asks whose fault it is (the panel before it does); Unite asks to be walked into the hall.
6. **Twenty-Six,** the next campus scene after she unites.
7. **Stops:** once her seat is answered, or she is Corrupted, the orders stop.
8. **If she is the traitor,** the shadow arc replaces the bar night, her order and the hour inside.

## The script

Each panel as it ships. Choices follow the panel; the italic line after a result lists what it does. `{tokens}` are filled before the panel shows (Appendix B).

### One Night at the Long Table

`arc_conductor_ask`

**When:** the first new moon after first contact, unless her seat is answered or Corrupted, or she is the traitor. Once per reading, queued. The third choice shows only to a player who has filled an order before, and fills Dace's.

> A Sending reaches you with the clink of a glass in it. 'You said you'd come and drink it yourself,' says Ondria Vell. 'Come and pour instead. I'm short a pair of hands tonight.'
>
> You go. The bar is warm and crowded and nobody in it is breathing. You tend it for one night, the way she shows you: listen first, pour second, never ask how they died. They tell you anyway.
>
> By closing three of the regulars are still at the bar, and each of them has one thing left undone.
>
> Dace, a soldier killed in a rout, wants to see a fight won properly, with nobody left on the field. Sister Ivo, an almoner of the Fast who righted her bowl in a famine year, wants to see a bargain struck where nobody goes hungry. Old Pell, a drover who died a day short of home, wants someone to answer the road for him, the way he never got to.
>
> 'Last orders,' says Ondria, wiping the bar. 'Fill any two of them and come back. The third is mine, and I'll tell you what it is when you've earned it.'
>
> {remembrance}

**1. 'I'll fill them.'**

'Good,' she says. 'They'll ride along. You won't see them. You'll know.' She pours a measure for each of the three and sets it on the bar, and nobody drinks it, and that is how it goes with the dead.

**2. 'Why do they need me?'**

'Because every time the sky re-reads itself, they die again,' she says. 'It un-happens and re-happens, and they notice. It's put them off finishing things. They want to see someone finish something.' She does not say who she thinks is doing it. She looks at you a moment too long.

**3. 'Pour for Dace first. He hates waiting.'**

Ondria Vell sets down the bottle. 'How do you know that?' she says, and then, before you can answer: 'No. Don't tell me, love. I can guess.' Dace, at the end of the bar, raises his empty glass to you, which he has never done for anyone. 'That's his order filled, then,' she says, quietly. 'Somehow.'

*sway +40 (Ondria); shown only with `chronicle_conductor_ordered`; sets `conductor_order_1_done`, `conductor_order_field`.*

### The last orders

Three panels, one per deed; two of them play each reading.

#### Dace (a fight won)

`arc_conductor_order_field`

**When:** a fight won, as the first or second order. Queued. Every answer sets `chronicle_conductor_ordered` (Eternal).

> When the fighting is over you feel it before you understand it: someone standing at your shoulder who was not there, looking out over the field, counting. Dace. He counts twice. Then he is gone.
>
> That night a Sending comes with the clink of a glass in it. 'He's back at the bar,' says Ondria. 'He won't tell me how it went. He says to ask you. So. How did it go?'
>
> {shadow}

**1. 'Everyone came home who could.'**

'Who could,' says Ondria. 'That's an honest count. He'll drink to an honest count.' Something in the room behind her goes quiet. 'He's having it now. First one in a year.' {trial_followup}

*sway +40 (Ondria); sets `chronicle_conductor_ordered` (Eternal).*

**2. 'We won.'**

'He knew you won,' says Ondria. 'He was there. He wanted to know who you brought home.' The glass goes down, gently. {trial_followup}

*sway +22 (Ondria); sets `chronicle_conductor_ordered` (Eternal).*

**3. 'He'd have been proud.'**

'Don't tell the dead what they'd have been,' says Ondria, not unkindly. 'Tell them what happened. They've had enough guessing.' {trial_followup}

*sway +30 (Ondria); sets `chronicle_conductor_ordered` (Eternal).*

#### Sister Ivo (a deal agreed)

`arc_conductor_order_table`

**When:** a deal agreed, as the first or second order.

> The bargain is struck, and as the other party rises you smell, for a moment, bread and cold stone: an almonry in a famine year. Sister Ivo is at your elbow, reading the terms over your shoulder, her bowl the right way up at her throat, the way the Fast leaves its dead. Then she is gone.
>
> Ondria's Sending finds you that night. 'Ivo's back,' she says. 'I've filled her bowl. She wants to know what you think you did.'
>
> {shadow}

**1. 'I got a good price.'**

'She heard,' says Ondria. 'She was there. She wants to know who ate.' {trial_followup}

*sway +22 (Ondria); sets `chronicle_conductor_ordered` (Eternal).*

**2. 'I was fair.'**

'Fair is the other side's word,' says Ondria. 'Ivo wants yours.' {trial_followup}

*sway +30 (Ondria); sets `chronicle_conductor_ordered` (Eternal).*

**3. 'Nobody walked away hungrier than they came.'**

A long quiet on the line. 'She's crying,' says Ondria. 'The dead can, you know. Not often.' The glass goes down. 'She says the Fast has fed every famine for centuries and never once let anyone see the barns open. She says that's the first bargain she's seen where nobody had to refuse anything.' {trial_followup}

*sway +40 (Ondria); sets `chronicle_conductor_ordered` (Eternal).*

#### Old Pell (the road answered)

`arc_conductor_order_road`

**When:** a question from the road answered, as the first or second order.

> The road asks its question and you answer it, and as you walk on you hear, very close, the creak of a drover's boots and a man humming the same four notes over and over, the way men hum when they are a day from home. Old Pell. He walks with you to the next rise. Then he is gone.
>
> 'He's back,' says Ondria's Sending, that night. 'He's stopped humming. He says you answered it. He wants to know what you'd have said if it had been him asking.'
>
> {shadow}

**1. 'The same thing.'**

'He says that's a drover's answer,' says Ondria. 'He means it kindly. He means it's no answer.' {trial_followup}

*sway +22 (Ondria); sets `chronicle_conductor_ordered` (Eternal).*

**2. 'Go home, Pell.'**

Silence on the line, and then the sound of a man setting down a glass he has finished. 'He's gone,' says Ondria, softly. 'Not from the bar. They never leave the bar. But he's stopped looking at the door.' A pause. 'That's the best thing anybody's said in here all year.' {trial_followup}

*sway +40 (Ondria); sets `chronicle_conductor_ordered` (Eternal).*

**3. 'Keep walking.'**

'He did,' says Ondria. 'For a day. That was the trouble.' {trial_followup}

*sway +30 (Ondria); sets `chronicle_conductor_ordered` (Eternal).*

**Titles (`{trial_title}`)**

- *order 1:* The First Order
- *order 2:* The Second Order

**Last lines (`{trial_followup}`)**

- *order 1:* 'That's one,' she says. 'Fill me another.'
- *order 2:* 'Two filled,' she says. 'Come back to the table. I'll pour, and you'll tell me the third.'

### Whose Fault

`arc_conductor_fault`

**When:** you press Seek Audience with her once two orders are filled, or whenever unite is already open. Shown at once. The third choice shows only to a player who heard this before.

> The bar is quiet when you come in, and the regulars are all at their tables, facing the door, the way people sit when they have been waiting for someone. Ondria pours without being asked and slides the glass across, and then she pours one for herself, which you have never seen her do.
>
> 'The third order's mine,' she says. 'Every time the sky re-reads itself, my regulars die again. Dace dies in his rout. Ivo rights her bowl in the famine. Pell dies a day short of home. Then it un-happens, and then it happens again. They've noticed. They want to know whose fault it is.'
>
> She drinks. 'So do I.'
>
> {remembrance}

**1. 'Mine.'**

Ondria looks at you for a long time, and the whole room looks with her. 'Yours,' she says. 'Every reading you let go, they die again.' She sets down her glass. 'Thank you. Nobody's ever said it to their faces.' Behind you someone laughs, short and surprised: Dace. 'Then finish it,' Ondria says. 'Whatever you're doing out there. Finish it, and they can stop.' She marks the tab. 'Now. The audience.'

*sway +40 (Ondria); sets `chronicle_conductor_fault_heard` (Eternal).*

**2. 'His.'**

'His,' Ondria agrees. 'He opened the Seal and counted them as the price, paid once.' She looks around the room. 'They don't count themselves as paid. They count themselves as Dace and Ivo and Pell. The church rights a dead man's bowl and forgets to fill it. He does the same with a whole hall, and calls it a price. I fill the bowl.' She marks the tab. 'Now. The audience.'

*sway +40 (Ondria); sets `chronicle_conductor_fault_heard` (Eternal).*

**3. 'Mine, and his. And you knew before you asked.'**

Ondria Vell laughs, the real one, the one you have only heard through Sendings. 'I knew,' she says. 'I wanted to see if you'd say it. You've been here before.' It isn't a question. She marks the tab. 'Now. The audience.'

*sway +40 (Ondria); shown only with `chronicle_conductor_fault_heard`; sets `chronicle_conductor_fault_heard` (Eternal).*

### An Audience with The Conductor

`resolution_conductor`

**Replaces** `resolution_conductor` (`patches/resolutions_conductor.patch`). What changed: the body drops "whose fault" (her own order asks it now) and ends on an invitation; Unite keeps the night of pouring and adds her request to be walked into the hall. Coerce, Overthrow and Withdraw are unchanged.

> The bar is also a funeral home, depending on what you need tonight. The regulars do not breathe, which keeps the room restful. The Conductor pours without being asked and slides the glass across. Accept it. This matters more than it should.
>
> She sets the Long Table's ledger on the bar, beside the shape of yours. Hers is longer. She keeps a good list too.
>
> 'Go on, then,' she says. 'Tell me what you came for.'

**1. Unite: open your ledger of the honored dead**

She reads every name (all of it, every timeline) and pours one measure for each. It takes all night. At dawn she says only: 'You keep a good list.' The Long Table stands with the guild. On your way out she asks one thing: to be walked through your edge, into the hall where the class she pours for is still standing.

*resolves: unite.*

**2. Coerce: threaten the bar's quiet**

It is the one lever she has, and you pulled it. She agrees to everything. She will never forgive it, and her regulars have long memories: memory being, in fact, all they have.

*resolves: coerce.*

**3. Overthrow: clear the Long Table**

The Long Table stands up. Every one of them is someone's regular. She will make certain you learn their names.

*resolves: overthrow.*

**4. Withdraw: this is not the day**

She takes the untouched glass back without comment and marks something small in the ledger. The tab, apparently, stays open.

### Twenty-Six

`arc_conductor_inside`

**When:** the first campus scene after she unites (not when she is the traitor).

> You walk Ondria Vell through the edge, and she goes straight to the ceremony hall, as if she has been there before. In a way she has: every night for a year.
>
> The graduating class stands along the wall in borrowed robes, twenty-six of them, mid-step, each with a folio under one arm. In the running world most of them died that afternoon. She knows which. She says their names as she walks the line, one at a time, the way she says the names of her regulars at closing.
>
> At the back of the hall, in the last row, a man sits half-risen from his seat with his mouth open, as if about to call out to someone in the line. He has sat at the back of her bar for a year and never left.
>
> Ondria stands in front of him for a long time. She does not pour anything. There is nothing in here to pour into, and nothing in here is dead.
>
> 'He told me you stepped forward like you meant it,' she says, without turning around. 'He was right.'
>
> {remembrance}

**1. 'Who was he calling to?'**

'His niece,' says Ondria. 'Third from the end. He came to see her named.' She looks at the girl in the line, mid-step, folio under her arm. 'In here she's still about to be.' She wipes her eyes with the back of her wrist, briskly, the way she wipes the bar. 'Come on. I've a business to run.'

**2. Leave her with him.**

You leave her with him. When the hour is up she finds you at the gate. 'I'll pour for him tonight,' she says, 'same as ever. But I'll know where he is.'

### The Register on a repeat reading

`{remembrance}` when a scene repeats an earlier reading's:

**Asides**

- *ask:* 'On file,' the Register murmurs. 'The same three at the bar. The same orders. Dace asked first last time too.'
- *fault:* 'On file,' the Register murmurs. 'She asked the same question. She poured herself the same drink.'
- *inside:* 'On file,' the Register murmurs. 'The same names, in the same order. She did not pour last time either.'
- *shadow_ask:* 'On file,' the Register murmurs. 'A fourth glass last time too. Nobody drank it.'
- *shadow_fault:* 'On file,' the Register murmurs. 'She has always known. She said so last time, in the same words.'
- *shadow_end:* 'On file,' the Register murmurs. 'The same rows. She knew every face last time, too.'

### The quest: Last Orders

`q_resolve_conductor`, Timeline, Story; shown from `conductor_ask_set`.

*Three of Ondria Vell's regulars each have one thing left undone: Dace wants to see a fight won properly, Sister Ivo a bargain where nobody goes hungry, and Old Pell the road answered for him. Fill any two of their last orders. The third is hers.*

1. Fill the first order (`conductor_order_1_done`).
2. Fill the second (`conductor_order_2_done`).
3. Hear her own order (`conductor_fault_heard`).
4. Answer the Conductor's seat (`qe_archmage_answered_conductor`).

## The shadow arc (when Ondria is the traitor)

When Ondria is this save's co-conspirator (`coconspirator_conductor`), Part I's I-4 is her first contact ("Don't you make me pour it back"). The compendium asks that her bar night become unbearable, and it does: half the room died in the hall she opened, and they know it. The orders stay, recolored by a line from the Register; the bar night, her own order and the hour inside are replaced. United, she says the class's names and promises to pour for them on the dais; coerced, with her regulars listening, she will not look at the line. The ending needs angle 4 or Part III.

### A Quiet Table

`arc_conductor_shadow_ask`

**When:** as the bar night, when she is the traitor. Same flags.

> A Sending reaches you with the clink of a glass in it, and then nothing, for a long time.
>
> 'Come and pour,' says Ondria Vell at last. 'I can't tonight.'
>
> You go. The bar is warm and crowded and nobody in it is breathing, and half of them were in the hall that afternoon. They know you. They know her. They drink what you pour and say nothing about either of you, which is worse than anything they could say.
>
> By closing three of the regulars are still at the bar, and each of them has one thing left undone.
>
> Dace, a soldier killed in a rout, wants to see a fight won properly, with nobody left on the field. Sister Ivo, an almoner of the Fast who righted her bowl in a famine year, wants to see a bargain struck where nobody goes hungry. Old Pell, a drover who died a day short of home, wants someone to answer the road for him, the way he never got to.
>
> 'Last orders,' says Ondria, not looking at you. 'Fill any two. I'll tell you the third when I can.'
>
> {remembrance}

**1. 'I'll fill them.'**

'Good,' she says. She pours three measures and sets them on the bar, and then a fourth, and stands looking at the fourth for a long time. Nobody drinks any of them.

**2. 'Half of them died in the hall.'**

'I know who's in my bar,' she says. 'I pour for every one of them. Every night. It was mine to pour.' She does not say what else was hers.

### The orders, recolored

`{shadow}` in the order panels, when she is the traitor:

**Lines**

- *field:* The Register notes that Dace has never asked Ondria how the hall fell, and that she has never offered to tell him.
- *table:* The Register notes that Ivo's bowl was full tonight, and that Ondria did not fill it. She could not lift the jug.
- *road:* The Register notes the day Pell died: a week after the hall, a day short of home, of something that came in through the opened Seal. It does not remark on it.

### Her Own Order

`arc_conductor_shadow_fault`

**When:** as her own order, when she is the traitor. Worth the same 40.

> The bar is quiet when you come in, and the regulars are all at their tables, facing the door. Ondria pours one glass, for herself, and drinks it, and does not pour you one.
>
> 'The third order's mine,' she says. 'They want to know whose fault it is. I know. I've always known.'
>
> 'In every passage he showed me, the dead stop answering. The Seal holds, and the magic thins, and necromancy starves first, because we need the most of it. My table goes quiet one chair at a time, and then the door shuts and there's nobody on the other side of it. I could not stand to watch that. So I opened the gate.'
>
> She sets down the empty glass. 'You want the rest. Not here. Ask me where I did it.'
>
> {remembrance}

**1. 'In the hall, then.'**

'In the hall,' she says. 'Where they were.' She pours you a glass at last, and slides it across. 'Now. The audience.'

*sway +40 (Ondria); sets `chronicle_conductor_shadow_fault_heard` (Eternal).*

**2. 'They're here because of you.'**

'They're here because I pour,' she says. 'They died because I opened the gate. Both are true. I've had a year to make them fit, and they don't.' 'Now. The audience.'

*sway +40 (Ondria); sets `chronicle_conductor_shadow_fault_heard` (Eternal).*

**3. 'You opened the gate so they wouldn't go quiet. And they died.'**

Ondria looks at you for a long time, and the whole room looks with her. 'You've heard me say it before,' she says. 'And you came back to the bar.' She pours you a glass. 'Now. The audience.'

*sway +40 (Ondria); shown only with `chronicle_conductor_shadow_fault_heard`; sets `chronicle_conductor_shadow_fault_heard` (Eternal).*

### What Did He Show You?

The two endings. Which plays is decided by the verb that answered her seat.

#### United: penance

`arc_conductor_shadow_penance`

**When:** the first campus scene after she unites, once angle 4 has been seen or Part III is open. Sets `shadow_conductor_penance`.

> You walk Ondria Vell through the edge and into the ceremony hall. She does not look at the dais first. She looks at the rows, and the line of candidates along the wall, and the families, and she knows them, because they have sat at her bar for a year.
>
> Then she looks at the dais, where the Ondria Vell of that afternoon is caught mid-stride, one palm flat on the sphere as it breaks. The spell runs from her hand in a line of white fire, past the place where you stood, toward the Provost.
>
> 'You opened the wards,' you say. 'What did he show you?'
>
> 'The passage where the Seal holds,' she says. 'The magic thins, and necromancy starves first, and the dead stop answering. My table goes quiet one chair at a time, and then there's nobody left to pour for. He showed me that the night before. Then he asked me to open the gate, and to silence the voice that names, so the schools stop and the old order ends with the Seal.' She looks at the spell. 'Her voice. I thought I was choosing where to stand before the last of them left. I filled my own bar instead.'
>
> She goes along the line of candidates and says their names, all twenty-six, and stops in front of the man at the back of the hall, half-risen from his seat. 'I've poured for him every night,' she says. 'I'll stand on that dais at the end and pour for all of them, out loud, in front of everyone. It's the only penance I know how to do.'
>
> {remembrance}

**1. 'Then pour.'**

'Every night,' she says. 'And at the end.' Under your arm the Register writes her answer in her hand, and under it, in its own: 'Settled.'

**2. Say nothing.**

You say nothing. She says the names again, quietly, all the way to the end of the line.

#### Coerced: treachery

`arc_conductor_shadow_treachery`

**When:** the same, after you coerce her. Sets `shadow_conductor_treachery`.

> You walk Ondria Vell through the edge and into the ceremony hall. She does not look at the dais first. She looks at the rows, and the line of candidates along the wall, and the families, and she knows them, because they have sat at her bar for a year.
>
> Then she looks at the dais, where the Ondria Vell of that afternoon is caught mid-stride, one palm flat on the sphere as it breaks. The spell runs from her hand in a line of white fire, past the place where you stood, toward the Provost.
>
> 'You opened the wards,' you say. 'What did he show you?'
>
> 'The passage where the Seal holds,' she says. 'The magic thins, and necromancy starves first, and the dead stop answering. My table goes quiet one chair at a time, and then there's nobody left to pour for. He showed me that the night before. Then he asked me to open the gate, and to silence the voice that names, so the schools stop and the old order ends with the Seal.' She looks at the spell. 'Her voice. I thought I was choosing where to stand before the last of them left. I filled my own bar instead.'
>
> 'You threatened my bar,' she says. 'The only thing I had left that was quiet. You made me sign with my regulars listening.' She does not look at the line of candidates. 'I'll stand where you put me. They've long memories, love. So do I.'
>
> {remembrance}

**1. 'Ondria.'**

'Don't,' she says. 'Don't say it gently. That's my trick, love, and you've no right to it.'

**2. Walk her out.**

You walk her out. At the gate she stops, and for a moment you think she will say the names. She does not.

## Canon added

1. **Ondria's regulars** include Dace, Sister Ivo and Old Pell (OV-3), and the man from the back of the hall.
2. **The Fast's dead keep their bowls righted** in her bar, and she fills them (canon 3.6: "I fill it").
3. **Every unmaking re-deals her regulars' deaths,** and they have noticed. The player can own it.
4. **Her stance:** he counts the dead as a price paid once; they count themselves as people.
5. **Brought inside,** she says the names of the class who died in the running world, and does not pour: nothing in the Second is dead.
6. **If Ondria is the traitor:** Kassian showed her the passage where necromancy starves first and the dead stop answering. She opened the gate so her table would not go quiet, and filled her own bar.

Canon sheet v1.6 records these as ruled.

## Appendix A: Beats

In evaluation order. Lines are file-local, so these beats read only `arc_conductor.json`'s lines.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `conductor_ask` | `on_lunation_turn` | (any); requires `first_contact_conductor`; not with `qe_archmage_answered_conductor`, `qe_archmage_corrupted_conductor`, `coconspirator_conductor`, `conductor_fault_heard` | `arc_conductor_ask` | Timeline, `conductor_ask_set` | also Eternal `chronicle_conductor_ask_seen`; remembers by `chronicle_conductor_ask_seen` |
| `conductor_shadow_ask` | `on_lunation_turn` | (any); requires `first_contact_conductor`, `coconspirator_conductor`; not with `qe_archmage_answered_conductor`, `qe_archmage_corrupted_conductor`, `conductor_fault_heard` | `arc_conductor_shadow_ask` | Timeline, `conductor_ask_set` | also Eternal `chronicle_conductor_shadow_ask_seen`; remembers by `chronicle_conductor_shadow_ask_seen` |
| `conductor_order_1` | `on_deed` | (any); requires `conductor_ask_set`; not with `qe_archmage_answered_conductor`, `qe_archmage_corrupted_conductor` | `arc_conductor_order_{deed}` | Timeline, `conductor_order_1_done` | also timeline `conductor_order_{deed}` |
| `conductor_order_2` | `on_deed` | (any); requires `conductor_order_1_done`; not with `qe_archmage_answered_conductor`, `qe_archmage_corrupted_conductor`, `conductor_order_{deed}` | `arc_conductor_order_{deed}` | Timeline, `conductor_order_2_done` | also timeline `conductor_order_{deed}` |
| `conductor_fault_after_orders` | `on_audience_open` | archmage=conductor; requires `conductor_order_2_done`; not with `qe_archmage_answered_conductor`, `qe_archmage_corrupted_conductor`, `coconspirator_conductor` | `arc_conductor_fault` | Timeline, `conductor_fault_heard` | group conductor_fault; immediate; remembers by `chronicle_conductor_fault_heard`; lore `whose_fault` |
| `conductor_fault_unite_open` | `on_audience_open` | archmage=conductor, unite_open=true; not with `qe_archmage_answered_conductor`, `qe_archmage_corrupted_conductor`, `coconspirator_conductor` | `arc_conductor_fault` | Timeline, `conductor_fault_heard` | group conductor_fault; immediate; also timeline `conductor_order_1_done`, `conductor_order_2_done`; remembers by `chronicle_conductor_fault_heard`; lore `whose_fault` |
| `conductor_shadow_fault_after_orders` | `on_audience_open` | archmage=conductor; requires `conductor_order_2_done`, `coconspirator_conductor`; not with `qe_archmage_answered_conductor`, `qe_archmage_corrupted_conductor` | `arc_conductor_shadow_fault` | Timeline, `conductor_fault_heard` | group conductor_fault; immediate; remembers by `chronicle_conductor_shadow_fault_heard`; lore `whose_fault` |
| `conductor_shadow_fault_unite_open` | `on_audience_open` | archmage=conductor, unite_open=true; requires `coconspirator_conductor`; not with `qe_archmage_answered_conductor`, `qe_archmage_corrupted_conductor` | `arc_conductor_shadow_fault` | Timeline, `conductor_fault_heard` | group conductor_fault; immediate; also timeline `conductor_order_1_done`, `conductor_order_2_done`; remembers by `chronicle_conductor_shadow_fault_heard`; lore `whose_fault` |
| `conductor_inside` | `on_scene_ready` | screen=campus; requires `qe_archmage_united_conductor`; not with `coconspirator_conductor` | `arc_conductor_inside` | Timeline, `conductor_inside` | also Eternal `chronicle_conductor_inside_seen`; remembers by `chronicle_conductor_inside_seen`; lore `the_class_named` |
| `conductor_shadow_end_united_angle` | `on_scene_ready` | screen=campus; requires `coconspirator_conductor`, `qe_archmage_united_conductor`, `angle_4_seen`; not with `qe_archmage_corrupted_conductor` | `arc_conductor_shadow_penance` | Timeline, `shadow_conductor_answered` | group conductor_shadow_end; also Eternal `chronicle_conductor_shadow_end_seen`; also timeline `shadow_conductor_penance`; remembers by `chronicle_conductor_shadow_end_seen`; lore `what_he_showed_conductor` |
| `conductor_shadow_end_united_part` | `on_scene_ready` | screen=campus; requires `coconspirator_conductor`, `qe_archmage_united_conductor`, `chronicle_part_3`; not with `qe_archmage_corrupted_conductor` | `arc_conductor_shadow_penance` | Timeline, `shadow_conductor_answered` | group conductor_shadow_end; also Eternal `chronicle_conductor_shadow_end_seen`; also timeline `shadow_conductor_penance`; remembers by `chronicle_conductor_shadow_end_seen`; lore `what_he_showed_conductor` |
| `conductor_shadow_end_coerced_angle` | `on_scene_ready` | screen=campus; requires `coconspirator_conductor`, `qe_archmage_coerced_conductor`, `angle_4_seen`; not with `qe_archmage_corrupted_conductor` | `arc_conductor_shadow_treachery` | Timeline, `shadow_conductor_answered` | group conductor_shadow_end; also Eternal `chronicle_conductor_shadow_end_seen`; also timeline `shadow_conductor_treachery`; remembers by `chronicle_conductor_shadow_end_seen`; lore `what_he_showed_conductor` |
| `conductor_shadow_end_coerced_part` | `on_scene_ready` | screen=campus; requires `coconspirator_conductor`, `qe_archmage_coerced_conductor`, `chronicle_part_3`; not with `qe_archmage_corrupted_conductor` | `arc_conductor_shadow_treachery` | Timeline, `shadow_conductor_answered` | group conductor_shadow_end; also Eternal `chronicle_conductor_shadow_end_seen`; also timeline `shadow_conductor_treachery`; remembers by `chronicle_conductor_shadow_end_seen`; lore `what_he_showed_conductor` |

## Appendix B: Tokens

| Token | Kind | Source | Fallback |
|---|---|---|---|
| `{trial_title}` | line | lines key `trial_title`, matched on n | the key's fallback line, if it has one |
| `{trial_followup}` | line | lines key `trial_followup`, matched on n | the key's fallback line, if it has one |
| `{shadow}` | line | lines key `shadow`, matched on beat (the deed), traitor | the key's fallback line, if it has one |
| `{remembrance}` | line | lines key `remembrance`, matched on beat, remembered | the key's fallback line, if it has one |

## Appendix C: Tuning

Ondria's resistance is 0.45; unite needs 40 and corruption at most 1; coerce needs sentiment from -20 to 39, corruption at most 2 and the second dossier hint. A shift lands as raw times (1 minus resistance), in single precision, truncated toward zero (`CampaignState.ShiftSentiment`).

| Raw | Lands as |
|---|---|
| 22 | 12 |
| 30 | 16 |
| 40 | 22 |

| Path | Total |
|---|---|
| 2 low answers, then the revelation | 46 |
| 2 precise answers, before the revelation | 44 |
| 2 precise answers and the revelation | 66 |
| Foreknowledge at the ask (later readings), 1 low, the revelation | 56 |

Each path starts from whatever sentiment the reading has already given her: each fight won in her region adds 2, a fair deal there adds 2, cleansing corruption there adds 4 or 2, and a patrol of hers slain costs 5 (`ExpeditionManager`).

## Appendix D: Wiring this arc needs

Specified in `docs/story_wiring_v1.md`.

- C1 as specified, with `excludes` and `{arg}` substitution in `excludes`, `show` and `lineArgs`.
- C5: the sway fields, the deed tally and `on_deed`, `on_lunation_turn`, `on_audience_open` and `screen` on `on_scene_ready`.
- Task 9: the C3 pin's `coconspirator_<id>` flag and the context argument `traitor`.

## Appendix E: The package

| Path | What |
|---|---|
| `Data/Encounters/arc_conductor.json` | The 10 arc panels. Loaded by id only. |
| `Data/Story/arc_conductor.json` | The arc's scheduler table: 13 beats, 15 lines and the `lineTokens` map. |
| `Data/Quests/arc_conductor.json` | Last Orders (`q_resolve_conductor`). |
| `patches/resolutions_conductor.patch` | `git apply` from the repo root: the revised audience. `git apply --check` is clean on `ba8a0bb`. |

**Lore ids granted** (bodies are W7): `the_class_named`, `what_he_showed_conductor`, `whose_fault`.

**Proposed fields used:** `swayArchmage` (C5: the archmage whose sentiment the choice shifts), `swayAmount` (C5: the raw shift, before the archmage's swayResistance). The build accepts them where they are declared and nowhere else. Until the engine adds them, the game's JSON reader ignores them, so the data loads and simply does without.

**Verified by the build:** every key is a field of its C# class or a declared proposal; no id, title, quest or bark collides with `main`, the prologue, Part I, Wenna's arc or the other seats; every hook, `when` value, substitution, `show` target and token resolves, and every line a beat can reach is keyed on something it supplies; every flag a beat, choice or quest waits on is produced by this package, the packages it reads, the engine, or a later task (listed as future flags); the trial panels pay the seat's three amounts with the precise answer in a different place on each; the worst completed path reaches 45; the audience keeps its id, title, key order and verbs, and no unite or coerce choice carries flags the campus would drop; the copy rules (no dashes, no "tithe", American spelling, and the rest). Injected faults are each rejected (`_build/negtest.py`).

**Simulated:** `_build/simulate_seats.py` runs the reference scheduler over the shipped JSON of Part I, Wenna's arc and all six seats together: the bar night, every pair of different deeds, a repeated deed refused, her order by both routes, the audience's buttons, the hour inside, a second reading with the early answer, and the shadow arc with both endings.

**Not verified:** nothing has run in Godot; C1, C3 and C5 do not exist yet; the raise sites are read from code.

