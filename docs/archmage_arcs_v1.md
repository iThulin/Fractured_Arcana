# The Seven Seats: Archmage Arcs v1

**Status:** Ruled 2026-10-15 (T9-1 to T9-8 and every seat ruling, as recommended, accepted with no overrules); drafted 2026-10-14. W5, task 9: the other six seats' resolution arcs, and the shadow arcs for the five seats in the traitor pool. Checked against `main` at `ba8a0bb`, the prologue, Part I v1.0.2 and Wenna's arc, and simulated with all of them.

**Package:** `seat_arcs_v1.zip`: one folder per seat (`arc_aurel_v1` and the rest), each with three data files and one patch to `resolutions.json`, plus `chronicle_part_one_v1_0_2`. The seven audience patches (Wenna's included) apply in any order.

**Reads with:** one doc per seat, `docs/archmage_arc_<seat>_v1.md`, with the full script; `docs/archmage_arc_wenna_v1.md` (the seat kit); `docs/story_wiring_v1.md` (C1, C3, C5); `docs/canon_sheet_v1.md` v1.5.

## Summary

Six arcs on Wenna's kit, each with a trigger of its own, and five shadow arcs for a save where that seat is the traitor:

- **Aurel Pendry, The Unrevisable.** Two broken workings found in the world, a town's failing ward and a wound where the sphere came down, each answered with what it is failing to do; then his sixty pages on Kassian's reading and its three errors. Inside, he annotates the spell.
- **Hess, The Ninth Ending.** No trials. A crow keeps pace, and a hidden audit counts the costs you pay for nothing; at the third such cost she is waiting on a stone by the road to tell you why she left the hall. Inside, she sits back down in her chair.
- **Joren Kall, The Argument's Verdict.** Fights won inside weather bring the elements back to his table, one voice at a time, each answered with what it wants in its own words; then what he told the storm thirty years ago. Inside, where no weather moves, the argument stops.
- **Cael Morn, The Seventh Layer.** Three dull favors that are layers of an interview, a quest log that renames itself, a withdrawn paper put in your pocket on purpose, and the narrowing at layer five. Inside, they lay a seventh layer on your gate.
- **Ondria Vell, Last Orders.** A night tending her bar, and three dead regulars' last orders, two of them filled by your next two different deeds; then her own order, whose fault it is. Inside, she says the graduating class's names and stops at the one she will not pour for.
- **Bram Korro, Not Yet, But Close.** Two prototypes carried into your next two fights, won or lost, with a report on each; then the curve he has measured for forty years, and the governor. Inside, page forty-four.

**The strongest case against this:** seven arcs on one skeleton could read as a formula, and the arcs crowd the same few hooks (fights, deeds, the audience button), so a busy reading can queue several Sendings behind one won fight. The shadow arcs are also thin: the trials a traitor sends you on are the innocent's panels with one line added.

**The answer:**

1. The skeleton is the kit, and the kit is what makes seven arcs buildable in data; the triggers are what the player feels, and no two match. Two seats break the shape on purpose: Hess cannot be courted (no trials, one judgment), and Cael's arc is an interview in seven layers with three favors.
2. Arcs start at each seat's first contact, which the map spreads across a reading, and the scheduler shows one panel per quiet moment. The simulation's worst case, every seat met and every ask accepted, queues three panels behind one won storm fight.
3. That is the compendium's rule (2.9: the verbs stay, the reading changes). The three beats a traitor cannot speak as an innocent are rewritten whole; a traitor's errand reads differently because the player knows whose hand sent it, and the Register's line names it.

**Confidence:** high on voice and canon fit; moderate on pacing in play (every trigger is read from code, not run) and on T9-3, which changes the finale spec.

**Cost:** about 17,683 words across six packages, plus Part I's one corrected line.

**Needs:** C1 and C5, the task 9 additions (T9-6) and C3's pin for the shadow arcs. The six audience patches work today; nothing else fires until those land.

## Rulings

**Ruled 2026-10-15:** all of them, as recommended. Shared rulings first, in full. Each seat's own rulings follow as one line each; the seat's doc has the full text.

**T9-1. Six arcs on Wenna's kit, each with its own trigger**

Every seat keeps the kit's skeleton (the ask, the trials, the revelation at the audience button, the revised audience, the hour inside, the Register's asides) and gets a trigger of its own, so no two arcs play alike: Aurel's trials are places (a town's failing ward, a wound); Joren's are fights won inside weather; Cael's are three favors in a fixed order; Ondria's are the first two different deeds; Bram's are the next two fights, won or lost; Hess has no trials at all. Amounts follow each seat's resistance so that the worst completed path lands between 45 and 56 (Appendix A).

*Recommended:* yes. *Confidence:* moderate.

**T9-2. The shadow arc**

For the five seats in the traitor pool, when the seat is the save's pinned co-conspirator, its ask, its revelation and its hour inside are replaced by shadow panels, because a traitor cannot speak those lines as an innocent. Its trials run unchanged, each recolored by one line from the Register. The arc ends in the ceremony hall, in front of the traitor's own frozen hand on the sphere, with the question every traitor's arc ends on: "You opened the wards; what did he show you?"

*Recommended:* yes. *Confidence:* moderate to high.

**T9-3. Penance or treachery follows the verb**

United, the traitor answers in penance (`shadow_<id>_penance`: at the Fracture they stand on the dais). Coerced, they answer and wait (`shadow_<id>_treachery`: at the Fracture they betray the hall a second time). This changes the convergence spec's mirror beat, which redeems any resolved traitor: a coerced traitor now plays the second betrayal. An overthrown traitor gets no hall scene; the boss fight is their end, and the finale's line for them is W6's.

*Recommended:* yes; record it against the convergence spec. *Confidence:* moderate.

**T9-4. The hall question waits for angle 4**

The ending plays at the first campus scene after the traitor is united or coerced, once angle 4 (the night before, W4) has been seen or Part III is open, so the player knows there is a night before to ask about. Without either, the finale falls back on the verb alone.

*Recommended:* yes. *Confidence:* moderate to high.

**T9-5. One passage, five ways, one instruction**

Every traitor's answer is canon 6.5's: the same passage seen through what they care about (Aurel's checked figures, Joren's starving elements, Cael's name, Ondria's silent dead, Bram's curve). Every answer names the same instruction: open the wards from inside, and silence the voice that names, so the schools stop renewing themselves and the old order ends with the Seal. Angle 4 (W4) must show that same night.

*Recommended:* yes. *Confidence:* high.

**T9-6. Small wiring, named in one place**

Task 9 needs `audience` on `on_settlement_enter`, `weather` on `on_combat_end`, `given` on `on_deed`, list-valued `when`, the context argument `traitor`, C3's flag `coconspirator_<id>`, and `QuestObjective.DoneText` (`docs/story_wiring_v1.md`). Each is a line or two at a site the wiring doc already names.

*Recommended:* yes. *Confidence:* moderate to high.

**T9-7. Two empty chairs**

The prologue has the Witness leave her chair before the naming, so in the frozen hall two chairs are empty, not one. Part I v1.0.2 corrects the first angle; Hess's hour inside sits her back down in hers.

*Recommended:* yes. *Confidence:* high.

**T9-8. Hess's sentence moves**

"I have watched eight endings happen. I am willing to watch one be refused." is said in her chair in the ceremony hall, not in the audience. The outline also gave it to the Warden arc's Communion; W4 writes that beat its own line.

*Recommended:* yes. *Confidence:* moderate to high.

**Aurel Pendry** (`docs/archmage_arc_aurel_v1.md`):

- **AU-1** A ward and a wound, one of each: yes. (moderate)
- **AU-2** The three errors: yes. (moderate)
- **AU-3** Coerce keeps no gate: yes. (high)
- **AU-4** The annotation is for the finale: yes. (moderate)
- **AU-5** The early answer is the Academy's ward: yes. (moderate to high)
- **AU-6** Aurel as the traitor: yes. (moderate)

**Hess** (`docs/archmage_arc_hess_v1.md`):

- **HS-1** One judgment, no trials: yes. (moderate to high)
- **HS-2** What counts as given: yes. (moderate)
- **HS-3** The audit stays hidden: yes. (moderate)
- **HS-4** Why she walked out: yes. (high)
- **HS-5** Her chair: yes. (high)
- **HS-6** Her sentence moves into the hall: yes. (moderate to high)
- **HS-7** No early answer: yes. (moderate)
- **HS-8** Still no coerce: yes. (high)

**Joren Kall** (`docs/archmage_arc_joren_v1.md`):

- **JK-1** The trials are fights inside the weather: yes. (moderate)
- **JK-2** The precise answer is the element's own want: yes. (high)
- **JK-3** What he told the storm: yes. (high)
- **JK-4** His stance, literally split: yes. (high)
- **JK-5** The storm's answer is lore, not a map reveal: yes. (moderate)
- **JK-6** The early answer is his own method: yes. (moderate to high)
- **JK-7** Joren as the traitor: yes. (moderate)

**Cael Morn** (`docs/archmage_arc_namer_v1.md`):

- **CM-1** Three favors, in order: yes. (moderate)
- **CM-2** The log renames itself: yes. (moderate to high)
- **CM-3** Cael hands you the leverage: yes. (moderate)
- **CM-4** The narrowing is Cael's word: yes. (high)
- **CM-5** The seventh layer: yes. (high)
- **CM-6** The early answer is "This is layer one": yes. (moderate to high)
- **CM-7** Cael as the traitor: yes. (moderate)

**Ondria Vell** (`docs/archmage_arc_conductor_v1.md`):

- **OV-1** The last orders are the first two different deeds: yes. (moderate)
- **OV-2** Her own order is whose fault: yes. (moderate to high)
- **OV-3** Three regulars and a man at the back: yes. (moderate)
- **OV-4** Her hour inside is the class, not the ledger: yes. (high)
- **OV-5** The early answer: yes. (moderate to high)
- **OV-6** Ondria as the traitor: yes. (moderate)

**Bram Korro** (`docs/archmage_arc_engineer_v1.md`):

- **BK-1** Two field trials, outcome-blind: yes. (moderate)
- **BK-2** The precise answer is what surprised you: yes. (high)
- **BK-3** His stance: the curve is real; the result is not read: yes. (high)
- **BK-4** The Second Opinion: yes. (moderate to high)
- **BK-5** Page forty-four: yes. (moderate)
- **BK-6** The early answer: yes. (moderate to high)
- **BK-7** Bram as the traitor: yes. (moderate)

## The seats

### Aurel Pendry: The Unrevisable

Aurel will not let you near the one text he cannot revise until he has seen how you read the ones he can. At the first new moon after first contact he asks for broken workings: a ward failing at a town gate, and a wound where a piece of the sphere came down. Each time, his Sending asks one question: what is it failing to do? The third broken working is Kassian's reading, and at the audience button he shows you his sixty pages on it. Three errors; the second, that Kassian took his rate from the Fast's rolls in the years Wenna emptied them, is fatal to the timetable and maybe not to the conclusion. That keeps Liberation arguable from the other side of Wenna's number fifteen. United, he annotates the spell in the ceremony hall: rushed, never addressed to you, and if it ever finishes casting, it will miss.

### Hess: The Ninth Ending

You cannot court Hess. After first contact a crow keeps pace with the party, and that is the only sign. Underneath, a hidden audit counts the times you pay a cost where nothing pays you back: gold left in a bowl, a night waited out so the flowers are not trampled, a debt settled that was not yours. At the third she is sitting on a stone at the side of the road, and she tells you what she has told nobody: why she walked out of the hall before the wards broke. She felt the ninth ending coming and left so she would not have to decide whether to let it. Then her stance: the land is louder this year, and she has not decided if that is good. Nothing you say changes what she decides. United, you walk her back into the ceremony hall, and she sits down in the chair she left.

### Joren Kall: The Argument's Verdict

The storm at Joren's table has started speaking in Kassian's words, and the other elements have walked out. He cannot fetch them; he is the table. So he asks you to win fights inside the weather and listen. Each front is one voice: the storm's (rain, gale, storm), the ice's (fog, blizzard), the fire's (ashfall). After each fight his Sending asks what the voice in it wanted, and the precise answer is the element's own want, not the borrowed line it shouts. Two voices back, and at the audience button he lets the table speak: the storm agrees with Kassian in Kassian's words, the earth does not, and Joren tells you what he told the storm thirty years ago: it could say anything through him, as long as it said it in its own words. United, he stands inside the Second, where no weather moves, and hears one voice in his head for the first time in thirty years.

### Cael Morn: The Seventh Layer

Cael asks three dull favors in a single layer: carry a parcel to their people on the road, go and be received by another seat and say what you saw, and get one clause into your next bargain. Each is a layer of an interview, and each answer shows how far into it you can see: the precise one names the layer (you were the delivery; you were being watched too; the paper they slipped you is the point). The quest log renames each favor once it is done, "Carry the Namer's parcel" becoming "Layer Two: Provenance". Layer four hands you a withdrawn paper that proves four layers once failed them, which is the coerce option, put in your pocket on purpose. Layer five, at the audience button, is the disclosure and their stance: they named the narrowing, Kassian read the name, and one of them is wrong about what to do in a small room. United, they spend the hour putting a seventh layer on your gate, and say, for the first time, "I'm finished."

### Ondria Vell: Last Orders

Ondria asks you to tend her bar for one night. By closing three dead regulars are left at the bar with one thing each left undone: Dace, a soldier, wants to see a fight won properly; Sister Ivo, an almoner of the Fast, a bargain where nobody goes hungry; Old Pell, a drover, the road answered for him. The first two different deeds you do fill two of their orders, and afterwards the regular comes back to the bar and Ondria asks you how it went. The precise answer is the honest count. At the audience button she tells you the third order is hers: every time the sky re-reads itself her regulars die again, and she wants to know whose fault it is. You may say "Mine", which is true. United, she walks the line of the graduating class in the ceremony hall saying their names, and stops in front of the man who has sat at the back of her bar for a year, half-risen from his seat, and does not pour.

### Bram Korro: Not Yet, But Close

A crate arrives from the Workshop: two prototypes and a page of instructions. Carry one into your next fight and the other into the fight after, won or lost, because either result is data. After each, Bram's Sending asks for a report, and the precise answer is what surprised you, not the result and not a verdict. The second device clicks before your mistakes, and the click he built it for is the one that is wrong: if it is never wrong, it is not an instrument, it is a reading. At the audience button he shows you the third trial, which he has been running for forty years: the narrowing is real, and the Seal reads like a governor on an engine. Kassian is not wrong about the curve; he is wrong that he knows what happens when you take the governor off. You build a small one first. United, he walks the campus with his hands in his pockets, touches nothing, and writes one line about the mending spell: it's tired; bring it something; see page forty-four.

## The shadow arc, in one place

- **Who:** the five seats in the traitor pool (R19): Aurel, Joren, Cael, Ondria, Bram. Wenna is the target and Hess left before the wards broke.
- **Gate:** C3's pin writes `coconspirator_<id>`. The seat's normal ask, revelation and hour inside exclude it; the shadow ask, shadow revelation and the endings require it.
- **First contact** is Part I's I-4, the traitor's Sending, already written.
- **The trials** are the normal panels with a `{shadow}` line from the Register, keyed on the context argument `traitor`.
- **The revelation** is a partial confession that defers the rest to the hall ("Ask me where it happened"), worth the same as the normal one, so a traitor can be united.
- **The ending** is "What Did He Show You?" in the ceremony hall, after angle 4 or Part III, in two versions: united (penance) and coerced (treachery).
- **For the finale (W6):** `shadow_<id>_penance` or `shadow_<id>_treachery`; Cael's penance also lays the seventh layer on the gate (`namer_seventh_layer`).

## What changed elsewhere

- **Part I v1.0.2:** the first angle has two empty chairs (T9-7); the doc counts four road encounters, not three.
- **`docs/story_wiring_v1.md`:** the task 9 additions (T9-6) and the two lines of C3.
- **The reference scheduler** now computes sway in single precision, as the engine does; every amount lands where it did before.
- **Canon sheet v1.5:** W5-1 to W5-9 and PI-1 to PI-12 recorded as ruled; this task's canon recorded as defaults. **v1.6** (2026-10-15) records this task's rulings as ruled.
- **2026-10-15, with W4:** Bram v1.0.1 (one sentence in his shadow endings: his other hand is raised toward the lectern, as in the prologue) and Part I v1.0.3 (the hall yields to the angles). Every other seat package is unchanged.

## Appendix A: Tuning

Raw amounts per answer (low, middle, precise), the revelation, and what lands after each seat's resistance. The worst completed path is every trial answered low, then the revelation; unite needs 40.

| Seat | Resistance | Trials | Raw (low / mid / high) | Revelation | Lands as | Worst path |
|---|---|---|---|---|---|---|
| Wenna | 0.4 | 2 | 20 / 25 / 35 | 35 | 12 / 15 / 21; 21 | 45 |
| Aurel | 0.35 | 2 | 20 / 25 / 35 | 35 | 13 / 16 / 22; 22 | 48 |
| Hess | 0.7 | none | (no trials) | 160 | 48 | 48 |
| Joren | 0.25 | 2 | 20 / 25 / 35 | 35 | 15 / 18 / 26; 26 | 56 |
| Cael | 0.5 | 3 | 18 / 25 / 35 | 45 | 9 / 12 / 17; 22 | 49 |
| Ondria | 0.45 | 2 | 22 / 30 / 40 | 40 | 12 / 16 / 22; 22 | 46 |
| Bram | 0.1 | 2 | 15 / 20 / 25 | 25 | 13 / 18 / 22; 22 | 48 |

## Appendix B: Triggers

| Seat | The ask | The trials | The revelation | The hour inside |
|---|---|---|---|---|
| Wenna | new moon | `on_deed`, her two weakest deeds | audience button | campus |
| Aurel | new moon | `on_settlement_enter` (a town) and `on_shard_zone`, one each | audience button | campus |
| Hess | new moon (the crow) | none; `on_deed` road with `given`, counted in secret | the third given deed, or the audience button when unite is open | campus |
| Joren | new moon | `on_combat_end` won, by `weather`: two different voices | audience button | campus |
| Cael | new moon | `on_forces_met` (theirs), `on_audience_open` (any other seat), `on_deed` table, in order | audience button | campus |
| Ondria | new moon | `on_deed`, the first two different deeds | audience button | campus |
| Bram | new moon | `on_combat_end`, won or lost, the next two fights | audience button | campus |

## Appendix C: Packages

| Folder | Panels | Beats | Lines | Lore | Patch |
|---|---|---|---|---|---|
| `arc_aurel_v1` | 9 | 15 | 14 | 3 | `resolutions_aurel.patch` |
| `arc_hess_v1` | 3 | 6 | 8 | 2 | `resolutions_hess.patch` |
| `arc_joren_v1` | 10 | 17 | 15 | 6 | `resolutions_joren.patch` |
| `arc_namer_v1` | 10 | 14 | 11 | 3 | `resolutions_namer.patch` |
| `arc_conductor_v1` | 10 | 13 | 15 | 3 | `resolutions_conductor.patch` |
| `arc_engineer_v1_0_1` | 9 | 13 | 12 | 3 | `resolutions_engineer.patch` |
| `chronicle_part_one_v1_0_3` | 21 | 20 | 97 | 16 | (unchanged pool patch) |

**Verified:** every package builds against `main` and every other package (keys, ids, titles, flags, hooks, tokens, copy rules, tuning); the seven audience patches apply together in any order; `_build/simulate_seats.py` plays all six arcs, every trial order and weather, both unite routes, second readings and all five shadow arcs to both endings, over the shipped JSON with Part I and Wenna; 43 injected faults in the six specs are each rejected (`_build/negtest.py`), and Part I's and Wenna's 34 still are.

**Not verified:** nothing has run in Godot; C1, C3 and C5 do not exist yet.

