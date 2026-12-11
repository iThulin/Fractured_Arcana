# Standing Orders O3c: out of order (why the world is held)

**Status, 2026-11-03:** asked for ("the 'not yet...' tag works but it feels hollow as a boundary. I feel like we need to inject more of a narrative reason for not allowing the player to do these actions"), and decided under the standing delegation (D208 to D211). Written to the Mac at about 00:55 your time, over O3b, and uncommitted with it. Not yet built or played; see `claude/session_log_2026-11-03_o3c_out_of_order.md`. Every line of copy here is a placeholder for the copy pass.

---

## 0. The counterargument

**A reason for a wall is still a wall, and a procedural reason can read as the book saying no at greater length.** Players argue with reasons ("my wizard would just fight them"), and more words draw the eye to the wall.

The answer:
- **The reason has a stake inside the game's own rules.** The Register will not risk the founding, and the founding is what makes the standing orders stand. They are what carries from one reading to the next.
- **It is said before the wall, not only at it.** Chapter I's statutes plant it, and the field's tooltip and the stride's halt mark a held place before anyone walks there.
- **At the wall, each kind of place gets its own beat** in the Register's voice, and most end in a promise: "Entered for the first sitting."
- **It pays off at the founding (O6).** The house sits, and the order of business the interval gave it is long.

Confidence:
- high that it fits canon;
- moderate that it no longer feels hollow, until played.

---

## 1. The fiction (D208)

The guild is a chapter house of the Academy, and the Register keeps its minutes. The house does not sit until it is founded. The founding is its first sitting, at the first new moon. Until then, the only business in order is founding it: a fire, a quorum, a doorway and standing orders. Those are the Register's errands. Everything else in the world is sessional business, and out of order until the first sitting.

The Register will not take business out of order, and it will not risk the founding. A house that does business before it sits is no house, and only a house's orders stand.

The running world runs as before: weeks pass out there, looters loot, and cities trade. It is the guild that waits. That keeps the Long Second's stillness its own (canon 3.3).

**The canon it uses:**
- **The statutes** (chapter I): a chapter house needs a fire, a quorum, a doorway and standing orders, "so the house still stands when the sitting rises".
- **Standing orders and sessional business** (U13): the orders stand when the sitting rises; sessional business lapses at every new reading.
- **The Register** is fussy about procedure, and minutes councils already ("The council is in session. Minutes will be kept.").
- **Reading ahead** is the Fast's gravest sin ("eating the future before it is served") and the Astrologer's habit. Here it is one line, the story place's, as a seed.

**Canon it adds:**
- Until a house first sits, the only business in order is founding it, and the Register will take no other.
- The first sitting is the founding, at the first new moon. Every reading after it is a sitting, which is why sessional business lapses with it.

---

## 2. Where the player meets it (D209)

1. **Chapter I's statutes** (the Grand Hall's first visit). One paragraph goes after "It is missing... the rest.":
   > 'Until it has them,' it adds, 'the house does not sit. And until the house sits, the Register takes no business but... founding it.'
2. **The field's tooltip** on a held place ends "(out of order until the first sitting)".
3. **The stride's halt** on a held place names it, then says "Out of order until the first sitting. Press on." In the interval, places still halt a stride, because the halt is one of the arc's lessons.
4. **Arriving at a held place**, by kind:

| Kind | Line |
|---|---|
| Fight | Whoever holds this place would fight for it. The Register closes on your thumb. 'Out of order,' it says. 'Entered for the first sitting.' |
| Refuge | A refuge, and someone keeping it. 'Sessional business,' says the Register. 'It will keep for the first sitting. Refuges do.' |
| Story place | Something here is waiting to be told. The Register turns its page face down. 'Entered for the first sitting. The Register does not... read ahead.' |
| Meeting place | Someone at the meeting place looks up, ready to deal. 'A guild that has not sat cannot treat,' says the Register, 'and this one has not sat.' |
| Outpost | An outpost, held for whoever takes it. 'The house holds nothing before it sits,' says the Register. 'Not even this.' |
| Jail | A jail, and someone in it. 'Entered first in the order of business,' says the Register, very carefully, 'for the first sitting.' |
| A shard zone's gate or sanctum | The air here tastes of the hall, the afternoon it broke. The Register goes very still. 'Not this,' it says. 'Not before the guild sits.' |
| A blight site | Something bright lies in the blighted ground. 'The guild will want that,' says the Register, 'once there is a guild to carry it home.' |
| Anything else | 'Out of order,' says the Register. 'Entered for the first sitting.' |

5. **The explanation**, once, at the first held arrival: `interval.out_of_order`, titled "Out of order". It was renamed from `interval.held`, so a guild that saw the old one sees this one.
   - Line: "A house that does business before it sits is no house at all. And only a house's orders... stand."
   - Note: "Until the guild first sits, at the first new moon, the only business in order is founding it, and the Register will not risk the founding on anything else. Every other place is entered for the first sitting and waits there, unspent. Nothing roams the roads yet, a dive pays nothing of its own, towns grant no staging, and a fight lost here costs nothing and counts for nothing."
6. **A fight lost in the interval.** The banner reads: "Expedition failed: The Register does not minute a rout. Before the guild sits, a rout costs bruises, not lives, and teaches nothing. The place is still there." It says in the fiction what D147, D195 and D206 do.

---

## 3. The payoff (D210), for O6

At the founding's first new moon, after "'Be it recorded,' says the Register, 'that the first reading has... begun.'":

> 'The house is sitting,' it says, and turns to a page that has grown long. 'The order of business is... considerable.'

No new state: the order of business is the places the guild has sighted, which the map already keeps.

---

## 4. Rejected (D211)

- **The world held still, or empty until the reading** (camps with their people frozen, or nobody there yet). The running world runs in the interval: the Door says "the weeks are still passing", the store was looted in them, and the city's hall is open. Stillness imagery belongs to the Long Second alone (canon 3.3).
- **Danger as the reason** (the Keepers would read the party and come for it). Outside the bastion's walls the party is legible anyway (canon 3.3, R15), and a threat invites a defiance that the rails cannot allow.
- **Reading ahead as the whole reason.** It is the right theme, but a moral reason with no rule behind it is advice, not a boundary. It stays as one line.
- **The bare "Not yet"**, which is what you played.

---

## 5. Files

| File | What |
|---|---|
| `Scripts/Systems/Tutorial/Interval.cs` | the lines: `HeldLineFor` by kind, `PlaceHeldLine`, `HeldTip`, `HeldSightTail`, `RoutLine`; `HeldBark` renamed |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | `HeldKindAt` (the held check, now read by the arrival, the tooltip and the halt), `HeldTipAt`, the arrival's line by kind, the halt's words, the rout's banner |
| `Data/Register/barks.json` | `interval.held` becomes `interval.out_of_order` |
| `Data/Encounters/prologue.json` | the statutes' last paragraph |

No save data changes.

---

## 6. Test

1. In the interval, hover a sighted place that is not the store: the tooltip ends "(out of order until the first sitting)".
2. Stride toward it: the halt names it and says "Out of order until the first sitting. Press on."
3. Walk onto it: the Register's line for that kind of place, and the "Out of order" explanation the first time (your save has not seen it under its new name).
4. If a camp, a refuge or a story place is near, try each: each has its own line.
5. Lose the store fight: the banner reads "Expedition failed: The Register does not minute a rout...".
6. To read the statutes' new paragraph, walk the arc again from chapter I (debug).

---

## 7. Open

- **The copy pass:** every line here, with D139's, D186's and D197's.
- **The atlas** (the world map) does not mark held places; the field does. If players plan dives from the atlas, mark them there too.
- **A real order of business**, a list of what was entered and read out at the founding, would make the promise concrete. It needs state, so it waits for O6's design.
