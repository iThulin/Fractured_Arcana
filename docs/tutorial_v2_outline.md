# Tutorial v2: outline for review (2026-11-22)

Status: **outline by Claude for Magos to rule on. No quest data, encounter or code is
touched.** It replaces Tier B of `docs/field_p7_removals_plan.md` and unblocks Tiers C
and D (removing the castle's sortie and the old exploration code).

Asked for by Magos on 2026-11-10: a new tutorial that walks the player through the
strategic map, play in the open world, the court system, the castle and field parties, the
overworld spells and the campus, with the Register as the conduit to the shards (SH14).

## 0. The case against, kept in view

1. **It teaches systems that are still moving.** The field, the march, the seep and the
   pact all changed this month. Every beat written now may be rewritten. The outline is
   cheap. The quest data and the encounter text are not, so those should wait for a
   build that has been played end to end.
2. **It is long.** The opening as built aims at 50 to 65 minutes before the founding, and
   this adds a guided first moon and a shard errand after it. A roguelike is replayed, so
   everything past the first timeline must be skippable (the skip exists: U17).
3. **Two tutorials already exist** (Standing Orders, First Moon), with asserts, counters
   and a profile file. Replacing them costs more than re-pointing them.

The outline answers these by keeping the story spine that exists, re-pointing what each
chapter teaches, and adding one new arc.

## 1. What exists today

| Part | What it is | What it teaches now |
|---|---|---|
| The prologue | The Sundering, the Margin, the walk-out, the Anchorhold | The Register, combat basics |
| Standing Orders (the interval) | Five chapters before the founding, calendar held: the last fire, the first heading, a quorum, the seat, the founding | The castle's sortie under the old rules: creeping fog, tile steps, no site fill |
| First Moon | Ten steps on the hub by the Next line: ledger, forces, Armory, cards, world, a sortie, a fight, home, the new moon, the quest log | The hub's buttons, in the hub's order, including "Sortie the castle" |

What is not taught anywhere: taking the field, destinations and days, sites known and
unknown, guards and patrols with intents, the march by terrain, province cards, courts and
the ruler's plan, castle maneuvers aimed on the map, overworld spells by edge, the shards.

## 2. The shape proposed

Three parts. The first two re-point what exists. The third is new.

| Part | When | Length | Skippable |
|---|---|---|---|
| A. The interval (Standing Orders, re-pointed) | Before the founding, calendar held | As now | Yes, as now |
| B. The first moon (First Moon, rewritten as errands) | Moon 1 | One moon of play | Yes |
| C. The Register's errand (new) | Moons 2 to 4, alongside free play | A handful of steps | Yes |

Rule for every step: it is done by using the real control on the real screen, the Next
line names one thing to do, and the Register says why in one remark. No step is a button
to press for its own sake.

## 3. Part A: the interval, chapter by chapter

The story of each chapter stays. What changes is what the player does and learns.

| Chapter | Story (kept) | Teaches now | Teaches under v2 |
|---|---|---|---|
| I. The last fire | The Grand Hall's first visit, the gate, the castle lit | The campus as a place | The same, plus **the Register as conduit**: with the castle lit, the Register marks six places on the map. He does not say what they are yet. |
| II. The first heading | The Academy's field store, the first fight | A castle sortie | **The castle marches, the party takes the field.** March the castle on the strategic map to the store's province (fuel, the camp, the reach). Take the field there: click a destination, pay in days, the province lies open, sites are unknown until near. One site, one fight, leave. |
| III. A quorum | The city, the hiring hall, Wren | Hiring | Hiring, plus **the province card**: whose land this is, what its court thinks of you, what its ruler is doing this moon. No action asked. |
| IV. The seat | The march home, the road patrol, the picket, the door | A sortie with a fight on the road | **Guards and patrols.** A guard holds the bridge on the way: beat it or go round. A patrol shows its intent. Then **one overworld spell**, taught by the Register at the picket: reveal what the sites ahead are. |
| V. The founding | The standing orders, the first new moon | The founding | The same. The campus opens. |

Kept from the interval's rules: the held calendar, the shut door, a lost fight costs
nothing permanent (U16).

Changed: the field's rules are on from the first outing (ruling PR2's default). No rival
plans, no seep and no weather until the founding.

## 4. Part B: the first moon, as errands

The ten hub steps become six errands. Each is a small goal that needs a screen.

| # | Errand (the Next line) | Screen | Teaches |
|---|---|---|---|
| 1 | Equip someone at the Armory | Campus | Gear, the party's health |
| 2 | Change one card in your deck | Campus | The deck, the card library |
| 3 | Send the field party to a place two provinces away | Strategic map | The march: days by terrain, roads, the castle's reach, marching into unseen ground |
| 4 | Aim one castle maneuver at a province | Strategic map | Maneuvers on the map, Essence, the castle as the show of force |
| 5 | Take the field and work two sites | The field | Site kinds, stashes and shrines, leaving freely, being hunted |
| 6 | Pass time to the new moon and read the report | Strategic map | The day clock, the moon's report, the rulers' plans |

Dropped as steps: the ledger, the quest log and "go home". They are learned by use.

## 5. Part C: the Register's errand (new)

Opens at the second moon. It runs beside free play and never blocks it.

| # | Step | Teaches |
|---|---|---|
| 1 | The Register names the six marks: the vaults of the Arcanum's shards. He can feel them because he is a piece of the same thing. | SH13, SH14, the vault marks on the map |
| 2 | Open the card of a seeped province | The seep: stronger, richer, hunting. The excavation bar |
| 3 | Take the field in a seep and work one site | Digging. The wall at the seep's edge. Leaving the seep stops the dig |
| 4 | The Register warns that a realm is seeking a vault | The rival garrison and its clock |
| 5 | A choice the Register lays out, with no right answer: dig for the shard, or post a party to raise a grove | The one-shard rule, groves, what carries to the next timeline |

It ends there. The descent, the guardian and the reward are not taught: they are found.

## 6. What this unblocks

With Part A re-pointed, nothing in the opening uses the castle's sortie. Tier C (the
Sortie button and its code) and Tier D (the large cut in `ExpeditionManager`) can follow.

## 7. Build order, when it is ruled

| Stage | Work | Risk |
|---|---|---|
| T1 | Part A chapter II and IV re-pointed to the field (the two that use the sortie). The interval's field rules on. | Medium: `Interval.cs`, `FirstLunation.cs` and their asserts read `CastleSortie` |
| T2 | Part B: `first_lunation.json` rewritten as six errands, the counters and the Next line | Low |
| T3 | Part A chapters I and III: the Register's marks, the province card beat | Low, mostly text |
| T4 | Part C: a new quest and about five Register remarks | Low |
| T5 | Removals Tier C, then D | High (D) |

Text for the Register, the encounters and the errands is Story or Instruction under
`docs/voice_and_terms_v1.md`: the Register keeps his voice, and the Next line stays plain.

## 8. Rulings needed

| # | Question | Claude's pick |
|---|---|---|
| TU1 | Keep the Standing Orders story and re-point it (this outline), or write a new opening? | Keep and re-point |
| TU2 | Are the field's rules on from the first outing of the interval? | Yes, without rival plans, seep or weather |
| TU3 | Which overworld spell does the Register teach in chapter IV? | A Know spell (reveal the sites near you): it shows why knowing matters and cannot be wasted |
| TU4 | Does Part C exist as a guided errand, or are the shards left for the player to find from the marks? | Guided, and short. The one-shard rule is too costly to learn by mistake |
| TU5 | Courts: the outline only shows the province card and the moon's report. Should the tutorial also make the player send an envoy or attend a court? | No. Show, do not ask. Courts are a slow system and a forced step would be busywork |
| TU6 | When to build: now, or after the planned combat features and one played timeline? | T1 now, because it unblocks the removals. T2 to T4 after the systems settle |
