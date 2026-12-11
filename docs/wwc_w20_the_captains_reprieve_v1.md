# W20: The Captain's Reprieve (rewrite v1)

*2026-12-08. Replaces beat W20 "The offered reprieve" in "What We Carry". Narrative draft only; nothing is built. Written to the rulings in `docs/story_growth_rulings_2026-12-08.md`.*

## What changed from the original

- The original was a letter signed by Kassian. He no longer appears, writes or sends anyone. The Offered Ending, the envoy and "Returned Unopened" are untouched.
- The offer comes from a Keeper field captain, in person, under their own delegated authority, for their own reasons.
- The captain offers only what their own command can deliver, and says what it cannot.
- "Accept with intent to breach" is gone as a choice. Signing is signing. A breach is the act of digging, and its consequence comes from the signed terms.

## Trigger and delivery

- **When:** the Offered Ending is answered (`deal_answered`); and if it was accepted, "Returned Unopened" has played. This reading has an open shard vault in a province where one Keeper column is active, and the guild has been fighting that column there. Once per reading at most. Skip if no column or no vault qualifies.
- **Where:** on the road, strategic view, at a quiet moment. Never during a fight.
- **Priority:** a crisis scene, below Chronicle beats, deadlines and result reports.
- **Cast:** the captain; Torrin, Maren and Petra only if recruited, alive and with the party.
- **Works without Millford.** If a settlement the guild has a live commitment to lies on the named roads, the captain names it. If not, that sentence is dropped.

## The captain (a generated role, not a named character)

One captain per Keeper column, generated with the column and fixed for the reading: `{captain_name}`. No carry-over between readings. Authored profile, the same for every generated captain:

- Was a supply officer before the Sundering. Counts everything. Dislikes waste more than defeat.
- Believes the narrowing was real, because they watched it. Is not a deserter and is not asking to be rescued.
- Has stopped expecting orders to account for what it costs to carry them out.
- Speaks plainly and in their own words. Once, by habit, starts one of Kassian's sentences and stops.
- Never refers to the wizard's face or position; like every Keeper, the captain's eyes do not settle on the wizard. They address the party.

**The practical problem Kassian overlooks:** his orders are written from what he has read. Near the guild he cannot read, will not say so, and writes the orders anyway. The column pays the difference.

## Tokens

`{captain_name}`, `{province_name}`, `{vault_name}`, `{road_list}` (the provinces or roads this column pickets), `{settlement_name}` (optional), `{moons}` (2). Fallbacks: if a token has no value, drop its sentence.

## The scene

The pickets on the road have been pulled back to the tree line. One rider waits in the open with the column's pennon rolled and tied. The captain dismounts, hangs the sword on the saddle and walks the rest of the way with a muster roll under one arm.

**Captain:** {captain_name}. I command the Keepers' column in {province_name}. I'm told he wrote to you once. I haven't got a letter. He doesn't write to captains about roads.

*If `deal_refused`:* **Captain:** I heard you told him no. This isn't that offer.

*If `deal_accepted`:* **Captain:** I heard your answer came back unopened. That was when I started thinking about this.

The captain sets the roll on a milestone and keeps a hand on it.

**Captain:** My orders are to hold the ground around {vault_name} and keep people on the roads behind it. They were good orders. His always have been, everywhere I've served. Then your guild came into the province, and I have lost more people than the orders said I would, carrying out orders that were right.

**Captain:** He reads what happens. He doesn't read what it costs to stand there while it does. And near you, as far as I can tell, he doesn't read anything. He won't say so. I'm the one who has to feed the people it happens to.

**Captain:** There is no need to hurry. This was...

The captain stops, and starts again in a different voice. Their own.

**Captain:** No. There is some need. Winter's coming, and I have wounded I can't move while I'm picketing every road in the province.

**Captain:** So. {moons} moons. Your people don't dig at {vault_name}. Mine come off these roads, {road_list}, and stay off every house on them. *{settlement_name} included.* That is what I command, so that is what I can give.

**Captain:** I can't answer for the other columns, or the realms, or the sickness in the ground. If someone else wants what's under {vault_name}, that's between you and them. And I can't answer for him. If he countermands me, you'll have a rider from me before you have a patrol. That's all of it.

### Questions the wizard may ask first (each once; none has an effect)

- **"Does he know you're here?"** "He will. I'm told he already does and always did. I've stopped asking which."
- **"Why would I trust a Keeper?"** "Don't. Count my pickets tomorrow morning. If they're still on the road you have your answer and you've lost nothing."
- **"Do you believe what he believes?"** "I believe the world was getting smaller. I watched it happen. I don't believe he has counted what the cure costs. I'm not asking you to agree with either of us. I'm asking for {moons} moons."

### Companions (only those present; one line each before the choice)

**Torrin:** Say the roads again. Slowly. I want to hear where they stop.

**Maren:** You said you'd lost people. Do you have their names?
**Captain:** I have a roll.
**Maren:** That isn't what I asked.
The captain looks at the roll for a moment, and does not answer.

**Petra:** That sentence you didn't finish. I have it in four reports, word for word. The one you said instead isn't in any of them.

### Choices

**1. Refuse.**
**Captain:** Then I'll see you on the road. I would rather not have.
The captain takes the roll and goes. The pickets are back by evening. Nothing else changes, and nothing is taken in reprisal.
- *Torrin:* Then we need our own road.
- *Maren:* Tell the houses on it that the offer was made, and that we said no.
- *Petra:* File it. An offer refused is still a fact about who made it.

**2. Accept the terms as offered.**
The captain writes the roads and the term twice, by hand, signs both and gives the wizard one.
**Captain:** I'll read my people the order tonight. In my own words. It'll take longer.
- *Torrin:* {moons} moons is a harvest brought in. Tell them today, so they use it.
- *Maren:* Write down whose relief this buys. And that nobody on those roads was asked.
- *Petra:* Both copies say the same thing. Keep ours where I can find it.

**3. Sit down to terms.** *(opens the negotiation table against the captain)*
On the table: a shorter or longer term; fewer or more of the roads; an escort through the pickets for one named settlement's carts; and one clause the captain can only half give: **no cutting at {vault_name} by this column during the term**. ("Not by my hand. I can't speak for a hand I don't command.") The guild's side can offer the vault, supplies for the column's wounded, or both. The captain may walk away; if so, it resolves as a refusal with no reprisal.

## What signing does

**The guild promises:** no excavation and no descent at {vault_name} until the term ends. One promise, held by the captain.

**The captain grants:** a safe conduct with a stated scope ({road_list}) and a stated end. Inside it, this column's patrols do not hunt, raid or guard against the guild, and do not raid settlements.

**What it does not cover, and the receipt says so:** other Keeper columns, rival realms and their fronts, corruption, and anyone else's claim on the vault. A rival's garrison can still take the shard for the reading while the guild waits. One shard a reading is the limit, so the wait is a real cost.

**How it ends:**

| Outcome | Cause | Result |
|---|---|---|
| Kept | The term runs out with no dig | A rider: "The captain's compliments. The term is kept and it is over. The pickets go back at dawn." No reward beyond the time bought. |
| Broken by the guild | The guild digs or descends before the term ends | The safe conduct ends at once. A rider: "You dug. The captain says that answers a question about you as well." This captain makes no second offer this reading. Any court or settlement that witnessed the terms hears of it. |
| Withdrawn with notice | Kassian countermands, or the column is ordered elsewhere | A rider arrives first, as promised. The guild's promise is released, with no penalty to either side. |
| Released | The captain is killed, or the column is destroyed by anyone | Both sides are released. If the guild destroyed the column inside the scope during the term, that is a breach, not a release. |

## What it does not do

- **It is not Kassian's deal** and does not touch the Offered Ending's flags or text.
- **Accepting does not endorse him.** No line treats it that way, including the finale. The captain says as much.
- **No Council vote changes**, whatever is chosen. The choice is recorded (`refused`, `kept`, `broken`, `withdrawn`, `released`) only so later dialogue can refer to it: the table scene after the Fourth Angle (W21), the testimony before the Council (W27), and the epilogues.
- **No morality score.** Torrin, Maren and Petra respond to what was actually signed and actually done.

## Later callbacks (one line each, only if the speaker was present at the scene)

- *Kept, Torrin:* They came off the road when they said. First thing a Keeper's told me that I could check.
- *Kept, Maren:* I asked for their names again when the rider came. He had three. It is a start.
- *Broken, Torrin:* We told them two moons. Don't put my name under the part where we didn't mean it.
- *Broken, Maren:* The entry reads: terms signed, terms broken by us. I have not softened it.
- *Broken, Petra:* The two copies still match. We are the ones who don't.
- *Refused, Petra:* I keep the captain's unfinished sentence on a card. It's the only one in the file that stops.

## Needs from other workstreams

1. **A promise held by a commander, not a court.** Promises today come off any table with no court behind it. This one's holder is the captain.
2. **Temporary safe conduct** with a territorial scope and an end (already recorded as a requirement).
3. **A column with one fixed captain per reading**, and a way to tell this column's patrols from other Keepers'.
4. **"No cutting" is only offered if Keeper seizure of fragments exists** in the build. If it does not, drop that clause.

## Rulings needed

- **W20-1.** The captain appears in person. Default: yes; the rule that keeps Kassian off stage before the finale applies to him alone.
- **W20-2.** A kept term pays nothing but the time. Default: yes. A reward would make accepting the correct answer.
- **W20-3.** Destroying the column inside the scope during the term counts as a breach. Default: yes.
