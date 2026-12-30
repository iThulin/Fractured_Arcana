# The Eternal Academy: campus projects (spec v1, 2026-12-29)

Source: Magos's design document "The Eternal Academy" (v1.0, 29 December 2026),
written against `main` at bccce5e. This spec records what is built from it on
`combat/c3-posts`, where the live game made a different shape the right one, and
what is left. Its numbers are first test settings.

Built so far: work packages 1 to 3. Every shared building's tiers 2 and 3 are
projects with the document's prices, and so is the Refectory. The Crucible of Storms
is a school seat (work package 5): it has the document's prices already and is still
bought in one press.

## 1. What the player gets

A project raises a building to its next tier. You pay for it in parts, in any
timeline, and you prove it once, in one of a few ways. What you pay in stays when
the timeline ends.

| Project | Price | Proof, and what it covers |
|---|---|---|
| Expanded Stacks (Arcane Library, tier 2) | 140 gold, 100 materials | Bring home the original catalogue after a fight (40 materials). Copy it, two more days away (25 materials). Agree copying rights with a scholar (40 gold), or pay them 60 gold (covers nothing). |
| Drilling Yard (Training Grounds, tier 2) | 110 gold, 90 materials | Pass the relief drill (25 materials). Bring home the drill manual after a fight (40 materials). |
| Relight the Refectory (landmark) | Free | Find the kitchen ledger. |

The table above is the first playable version. The others are in section 13.

## 2. The founding purse

- A new guild starts with 60 materials (ruled by Magos 2026-12-30, was 150). The
  cheapest building needs 75, so the first one waits for an expedition. The number 60
  is Claude's: the playtests brought home about 10 materials for each fight won, so one
  good expedition pays for the rest of a first building. Starting gold is unchanged.
- The first timeline's grant can build. Whatever part of it you spend is used up.
- A later timeline still opens with 150 materials, because they cannot build.
- In a later timeline the fresh grant is restricted: it pays for anything except
  construction. Only the unused part of the first grant still builds.
- Ordinary spending takes the restricted part first. Construction takes only what
  is not restricted. An older save counts everything it holds as earned.
- Construction means a building tier, a deposit and a district. Repairs, cleansing
  and rebuilding a ruin are ordinary spending.
- Every place that sells construction shows both numbers when they differ.

Code: `CampusFunds.cs`. State: `CycleState.RestrictedGold`, `RestrictedMaterials`,
`FoundingGoldLeft`, `FoundingMaterialsLeft`. `Gold` and `BuildMaterials` are
properties, so no spending path can miss the rule.

## 3. What is saved

- `EternalLedger.Campus` (`CampusDevelopment`): the pin, and a `ProjectProgress` for
  each project that has been touched.
- `BuildingSaveData.RuinedAtTier`: the tier a destroyed building had.
- `CycleState`: `ProjectLeads` (each party's marked site), `ProjectClaims` (what a
  party has staked or carries), `MealPlan`, `PartyMeals`.

Two new structs, the cap for one session. The save version stays 102: every new
field has a safe default. A deposit debits the timeline and credits the guild, and
`SaveFiles` already writes those two files as a matched pair.

## 4. Project rules

- One project per tier, in `Data/CampusProjects/<id>.json`. The tier points at it
  with `projectId`. The price stays on the tier.
- A project opens when the tier below it works. The first payment fixes the price.
- A payment is any whole amount up to what is owed. It is never shrunk to fit and
  never given back. The card starts with what a proof could still cover left out.
- One proof counts, once. What it covers is capped at what is still owed.
- Finishing needs full payment, a proof, a whole building and ground that is not
  blighted. It costs nothing more, and it is never automatic.
- One project can be pinned. Pinning is free.

## 5. In the field

- An expedition with a pinned, unproved project always marks one site. It is the
  nearest quiet place (an unspent encounter, stash, shrine or refuge) at least three
  steps out that the party can walk to, or bare ground when there is none.
- The place under the site is left as it was and opens after the page.
- The site can be left and visited again on the same expedition.
- What the party takes is carried. It is settled with the spoils when the party
  comes home, and lost with them when the expedition fails. A signed agreement holds
  at once.
- Withdrawing from the fight for the original leaves the site there.
- The scholar is met in any settlement that is not the guild's own.
- A patrol can catch the party on the site's own tile. The page opens when that
  fight's card is closed.

## 6. Ruins

A destroyed building keeps its tier. It is rebuilt where it stood, whole, for 30% of
the materials its tiers list, at least 60 and at most 120, plus 8 for each hex past
the first. A tier 3 Library costs 114. Blight in the ground stays. A foundational
building is still never destroyed.

## 7. The relief drill and the meals

**The drill.** Two martials, two soldiers, two marked tiles, two rounds. End round 1
with a martial on a mark. End round 2 with the other one on the same mark and the
first still standing. Killing both soldiers does not pass it. The martials are
copies, two of the guild's own where there are two and lent ones otherwise. It takes
no time, hurts nobody, pays nothing, and can be run again at once.

**The meals.** With the Refectory restored, every party sets out with the meal
chosen there. A Packed Lunch heals 10% of full health after the first fight won. A
Hot Supper heals 5% after each of the first two. Each serving rounds up and raises
nobody who has fallen.

## 8. On screen

The project card is one block (`CampusProjectCard`), drawn on the building's card and
at the end of a timeline. The Grand Hall shows its own project in full and lists
the others with their pins. The last page of a timeline lists what each unfinished project still needs. On the map a
building shows stakes and rope once anything is paid, one deck of scaffolding from
half the price, and a second when it is paid in full.

## 9. Checks

- `--verify-saves`, group "campus projects" (`CampusProjectAssert`): round trips, an
  older save, and the rules in sections 2, 4, 5, 6 and 7 on a guild made for it.
- `--verify-campus-projects` (`CampusProjectDrill`): the same rules through the real
  scenes, with two protection fights and the deeds a fight can hold done by real casts,
  glass and maneuvers. Needs an empty user folder: set `XDG_DATA_HOME` to one. `FA_SHOTS=<folder>`
  saves pictures when there is a display. `FA_PART=first` and `FA_PART=protection` run
  one half each, and `FA_PART=cards` stops after the building cards.

## 10. Where this differs from the document, and why

1. **No transaction file for saves.** The save layer written on 2026-12-27 already
   writes both halves together and recovers a matched pair.
2. **No switch for the new economy in each save.** The branch is the gate. Two sets of
   prices in one build would need every rule tested twice.
3. **The site is found as the party sets out**, not when the project is pinned. A
   party's reach is only known then. It also makes the document's "after two failed
   tries" fallback unnecessary, because no expedition goes out without a site.
4. **The meal is a standing order**, not a question before every expedition. It can be
   changed at the Refectory at any time.
5. **A third place sells construction**, the end of a timeline. It follows the same
   rules as the other two.
6. **The Armory and Dormitory panels are gone** (ruled 2026-12-27). Their parts in the
   document belong to the Forces screen.
7. **The Druid is playable now**, and the Necromancer, Druid, Tinker and Adept were
   redesigned after the document's branch. Its section 7 has to be checked against
   those redesigns before any school seat is built.
8. **The drill is not kept mid-fight.** It lasts two rounds and costs nothing to run
   again, so closing the game in it starts it over.
9. **A bug from the document's own audit is fixed** (its test A12): slot prices and
   the disenchant bonus no longer grow each time buildings are recounted.

## 11. Rulings (Magos, 2026-12-30)

1. **The meals heal each party member's own health**, the health that carries between
   fights.
2. **A ruin can be rebuilt out of the restricted grant**, so an early disaster never
   locks a guild out.
3. **Districts cannot be bought from the restricted grant.**
4. **Prices stay as they are. The starting purse was too large** (section 2).
5. **Each site finished without a fight brings home about 5 building materials**
   (section 17).
6. **Halls need no open path to the Gatehouse Yard.** Only landmarks are kept clear
   (section 16).

## 12. Not built yet

- From the first version: one finished art prop per project. Every building has a simple model
  now (section 17), and its crown is the place for that prop.
- From section 14: finished art for the courtyard table and the restored landmarks. The
  table is built from plain shapes.
- From work package 7: sound, which Magos has put off, and finished models (section 17).

## 13. The shared catalogue (work package 3)

### Ways to prove a project

| Pattern | What the player does | When it counts |
|---|---|---|
| Recovery | Take the thing at the marked site, usually after a fight. | When the party comes home. |
| Protection | Win a fight with a goal at the marked site: keep a neutral unit alive, or hold out, for four rounds. Beating every enemy sooner also wins. | When the party comes home. |
| Accord | Agree terms with a contact in a settlement, or pay 60 gold (tier 2) or 90 gold (tier 3). Paying covers none of the cost. | At once. |
| Demonstration | Do something in ordinary play. No pin is needed, except to carry a dispatch. | In the field, when the party comes home. At the campus or at a new moon, at once. |

- What is done in a fight counts only if that fight is won.
- One deed proves every open project that asks for it.
- A deed counts only while its project is open, so nothing is guessed about the past.
  A sworn Patron is the exception: the court's own record is read.
- A protection fight is lost if the unit it protects falls, and a lost fight ends the
  expedition as any other does. The choice says so before the fight.

### The projects

T, C and D are the document's credits: 25, 40 materials and 40 gold at tier 2, and 40,
60 materials and 60 gold at tier 3.

| Building | Tier 2 | Tier 3 |
|---|---|---|
| Grand Hall | Great Hall, 220/150. T bring home the muster roll with a companion in the party, or break a siege with one. D a civic charter from a friendly court. | Seat of the Guild, 420/280. C a foundation stone. D endorsements from two friendly courts, in any timelines. |
| Arcane Library | (section 1) | Deep Stacks, 260/180. T finish a commission. C a sealed manuscript. |
| Scriptorium | Divided Folio, 130/95. T cast both halves of one refined card. C a split folio. | Master Transcription, 240/155. T cast a Stage 2 half. D a copyist's instruction. |
| Dissolution Chamber | Refined Formulae, 160/110. T disenchant a card that is not in the active deck. C solvent notes. | Master Deconstruction, 255/170. T win with exactly ten cards in the deck. D a conservation treatise. |
| Enchanter's Workshop | Scripting Chamber, 150/120. T win wearing a stat enchant. C a ward plate. | Master's Floor, 265/190. T have a scripted enchant take effect. C a cursed implement. |
| Scribe's Tower | Glass Loft, 150/105. T use a scroll, a tablet or spellglass. D a glassmaker's instruction. | High Bench, 250/170. C the original mould. T cast two different glass spells on one expedition. |
| Training Grounds | (section 1) | Proving Grounds, 210/150. T use two different maneuvers in one battle. D a garrison's instruction. |
| Scrying Chambers | Far Sight, 175/120. C a field lens. D an astronomer's survey notes. | Third Eye, 275/190. T cast through the lens in a field fight. C an observatory's counterweight. |
| Embassy | Diplomatic Corps, 200/100. D swear a Patron. C a courier's credentials. | Seat of Statecraft, 330/160. D sign a deal in the land of a Trusted court. T protect a delegation. |
| Courier Station | Regional Network, 155/100. T carry a dispatch to any settlement. C a route chart. | Long Roads, 270/160. T keep an overseen supply cache through a new moon. D a mail agreement. |
| Undercroft | Handler's Table, 185/115. T a report from a placed informant. C a cipher book. | Silent Floor, 300/175. T a finished contract that kills nobody. D safe passage for a defector. |
| Teleport Sigil | Recall, 230/175. T step through the Sigil to a held site, then come home from an expedition. C a waystone core. | Open Circle, 360/250. T hold a test breach for four rounds. D waystone rights with a friendly kingdom. |

### Prices

Every tier in the table uses the document's price, tier 1 included. New districts cost
120, 180, then 250 gold each, counted from the three a campus starts with.

### What is saved

No new struct. `ProjectProgress.Endorsements` lists the courts that have endorsed a
project. `CycleState.ProjectNotes` lists what each party has shown, as
"party|event|detail|state".

### Differences from the document, and why

1. **"A successful expedition" is a fight won, then the party home.** One rule covers
   every deed done in a fight.
2. **"A marked encounter" is any fight won in the field** for Master Transcription.
   Deeds count without a pin, so there may be no mark to fight at.
3. **"A marked objective" is the Great Hall's own site, another project's site, or a
   siege broken.** Expeditions here have no other fixed goal.
4. **A controlled breach is held for four rounds.** It uses the survive goal, which any
   battlefield can host.
5. **The dispatch needs the pin.** It is something the party is given to carry.

## 14. Restoration and recovery (work package 4)

### The six services

A restored landmark is a door. It reads only its permanent completion flag, so a guild
that restored one before this version has its service at once. The restoration page is
followed straight away by the service, so its first use is offered on the spot.

| Landmark | Service | How often |
|---|---|---|
| Refectory | A meal for every party (section 7). | Every expedition. |
| Belfry | Names the court closest to opening the Teleport Sigil: what it knows of the pattern, how much is needed, and what it gains each moon. Sends one alert when a court is a moon from knowing it. | Always. |
| Infirmary | One injured companion recovers one moon sooner. Raises nobody. | Once a moon. |
| Observatory | Opens the Hall of Records. Also names one faction the guild has beaten before: the first fight of each expedition with that faction in it shows its enemies' plans for round 1. | Every expedition. |
| Gatehouse | Takes up to 10 off the first hit to a campus building's integrity. Breaking the Sigil's circle by choice does not use it. | Once a timeline. |
| Library Wing | Brings one commission a moon closer, and delivers it at zero. Before commissions open it shows one card they could find, and pins the Library's project. | Once a timeline. |

Knowing the pattern is not an attack. A court that knows it has a 40% chance each moon,
and the Belfry says so.

The five landmarks that need something from the field can be pinned like a project, so an
expedition can always find it. The Library Wing needs nothing from outside.

### The Academy Wakes

When all six are restored, in any order:

- One celebration page is shown in the home city, after any story page that is waiting.
  It is shown once ever, and closing it costs nothing.
- A table with twenty-seven places stands on open ground in the courtyard, and warm
  lamps light the six landmarks. Both are permanent and change no rule.
- The Grand Hall's card names the three empty chairs. A name is only a label.
- The Grand Hall's card keeps three doctrine layouts. Using one shows first what changes,
  which halls are missing, whether there is room, and the total cost. It is applied
  whole or not at all.

### Ruins and overrun halls

**Recovery.** While a ruin costs more materials than the guild has, one recovery fight a
moon can be fought at home. Winning takes 40 materials off that ruin's price, for good.
Nothing is paid out, so it cannot be farmed.

**Emergency cleansing.** While a hall is overrun and no overrun hall can be cleansed with
what the guild has, one cleansing fight a moon can be fought at home. Winning lowers one
chosen hall's ground by one step, which reopens it.

Both are the same fight: keep one person alive for four rounds, or beat every enemy
sooner. The home party fights it. Won or lost it is that moon's fight. It pays no
gold, splinters, materials or card, and losing it spends no Anchor. A fight closed
before it ends does not count. Both are offered in the Grand Hall's card, which always
works. The ruin's own row and the overrun hall's own card offer them too.

**Commissions** stand still while the Library is below tier 2, overrun or a ruin. They
keep their gold and the moons they had left.

### What is saved

No new struct. Timeline: `InfirmaryMoon`, `RecoveryMoon`, `CleansingMoon`,
`StudiedFaction`, `PartyStudies`, `GatehouseSpent`, `LibraryWingSpent`, `CampusFight`.
Ledger: `CampusDevelopment.CelebrationSeen`, `.Chairs`, `.DoctrineLayouts`.
Building: `RecoveryPaid`. The three moon stamps are cleared when the year turns.

### Differences from the document, and why

1. **An enemy type is a faction.** The Hall of Records keeps kills by faction, and no
   record of single enemies exists. A new one would start empty on every save.
2. **A lost fight uses the moon, and spends no Anchor.** Any other lost fight with the
   wizard in it spends one. This is the way back for a guild that is already losing, so
   its price is time.
3. **A layout leaves out a hall that cannot hold its doctrine** and says so, rather than
   refusing the rest. Room and cost still refuse the whole layout.
4. **Recovery always takes off 40** (or what is left). The document says "up to 40" and
   gives nothing to scale it by.
5. **The umbrella quest shows after the first landmark visit.** It waited for the
   Refectory, so restoring the Refectory last hid it.

## 15. School seats (work package 5)

Checked 2026-12-30 against the class redesigns in the code. The seats of
`campus_building_upgrades_design_v1.md` section 8d that were never built are replaced by
these.

### Rules every seat shares

- One hex. Tiers cost 120/90, 180/120 and 300/190 gold and materials. Tier 1 needs the
  discipline unlocked. The Adept's is unlocked from the start.
- Tiers 2 and 3 need 3 and 5 of the school's facets. Exceptions:
  - **Druid.** Tier 2: the Infirmary restored, and an expedition extracted with a Druid in
    the party. Tier 3: Hess's facet, and a Riot in an extracted expedition.
  - **Adept.** Tier 2: 3 facets of any schools. Tier 3: 8 facets from at least 3 schools.
- A seat helps every guild wizard of its school in the fight, companions included.
  Summons never count as casters.
- A limit is per wizard per fight unless the seat says otherwise.
- The printed effect happens first, then the seat. What a seat gives never sets off the
  same seat again.
- Blighted ground darkens a seat's doctrine and leaves tiers 1 and 2. Overrun ground stops
  the seat. The Crucible keeps its own blighted form.
- A choice made at home is made in the School Seats room, under any seat's building card.
  It lasts for the timeline and is kept in `CycleState.SeatChoices`. The Collegium's swap
  is kept in `CycleState.SeatLoans` while the party is out.
- A choice made in a fight is a button on the wizard's action bar. It is free, and it says
  what is used up.

### The seats

| Seat | Tier 1 | Tier 2 | Doctrines |
|---|---|---|---|
| Grand Manufactory, Tinker | Choose at home: the first construct of a fight gets +2 HP, or +1 damage. | The first construct deployed after you lose one gets the same bonus, once. | **Assembly Line:** the first two constructs you lose each give 1 more Schematics. **Precision Engine:** nominate a construct. While it is your only one, it has +2 HP and +1 damage. |
| Resonance House, Enchanter | Your first timed glyph lasts 1 more round. | The first time your Weave would come undone, it holds. | **Long Thread:** your first three timed glyphs, instead of one. **Chosen Name:** mark an enemy. Your first Seventh Layer names it instead of the nearest. |
| Sacred Grove, Druid | In round 1, plant a Sapling on open fertile ground next to you. It gives no Wilding. | Your first Wilding decay is prevented while you have living ground. | **Husbandry:** your first harvest of 2 or more stages takes 1 stage less and leaves a Sapling. **Wild Hunt:** your first Riot calls 1 more beast. |
| House of Communion, Necromancer | The first spirit you raise has 1 more HP. | Your first Grief decay is prevented while you command a spirit. | **Procession:** see below. **Vigil for One:** choose a spirit. At your next Flood it also heals to full and gains 2 shield. Unchosen, the most wounded spirit is taken. |
| Hall of Hours, Chronomancer | Choose at home. Vigil: your first spell on the enemy's turn gives 1 Foresight. Sequence: your first second spell in a turn does. | A free Reflex you did not use is kept for a later enemy turn, once. | **Watchfire:** twice instead of once. **Phase Echo:** see below. |
| Theorem Hall, Arcanist | Choose a card from the wizard's deck. Its first paid cast gives 1 Charge. A companion uses its first signature spell, or its first paid spell. | See below. | **Precedent:** see below. **Corollary:** the third different spell you pay for in a turn gives 2 Charge, once. |
| Collegium, Adept | Before an expedition, swap one starter for one of two Common cards. | Three choices, one Uncommon among them. | **Visiting Faculty:** one more choice, a Common from an open school. **Practicum:** one martial swaps an equipped stance for another legal one. Both go back when the expedition ends. |

### Where a redesign changed what the document meant

Put to Magos 2026-12-30. Built as below unless ruled otherwise.

1. **Procession.** Every raised spirit can already act at once, so "act immediately" gives
   nothing. The first two spirits you raise act twice on the turn they rise.
2. **Phase Echo.** Foresight no longer bursts and resets. The first time you end a turn
   with a full bank, you may return to the hex where the turn began.
3. **Precedent.** Only two cards still copy the last spell. Once per fight, the first spell
   you cast in a turn goes to an open page of the Register's leaf instead of the discard.
4. **Theorem Hall, tier 2.** Charge over the limit draws cards and is not wasted. The first
   overflow still draws, and 1 of it comes back after your next Charge payment.

### Differences from the document, and why

1. **Choices are marked ahead** (Chosen Name, Vigil for One, Precision Engine). The Seventh
   Layer and the Flood happen in the middle of other effects, where the game cannot stop
   to ask. The document already marks ahead for Vigil for One.
2. **"One primary stat" is damage.** Constructs have no other.
3. **The Resonance House's tier 2 matters less often.** The Weave now also holds while
   anyone is Named. It is kept as written.
4. **The Theorem Hall's card** is the first in the deck by name until you choose one.
5. **Phase Echo, Precedent and Husbandry are switches** on the action bar. Each waits until
   it is used, so leaving it off spends nothing.
6. **A kept Reflex** lasts for one enemy turn. Watchfire can keep one twice in a fight.
7. **The Collegium's swap** reaches every Adept in the party who has that starter. A lent
   card earns no mastery.
8. **A Riot skips an Old Growth with no open tile beside it**, so the next one answers.
   Before, the boxed-in one used up a beast. This applies with or without the Grove.

### In the code

- `SchoolSeats.StateFor` gives each wizard a `SeatState` when a fight begins. It counts the
  limits, is part of a mid-fight save, and spends nothing in a damage preview.
- `CombatManager.SchoolSeats.cs` holds the effects and the action bar button.
  `SchoolSeatGates.cs` holds the proofs, and `Collegium.cs` the swaps.
- Checks: `tools/combat_playtest/run.py seats` stages every new seat's combat effects.
  `--verify-saves` holds the assertions (`SchoolSeatAssert.cs`).
  `--verify-campus-projects` with `FA_PART=seats` walks the room, an expedition and a fight.

## 16. People and grounds (work package 6)

### Appointments

- One companion at a time can help one building project, until the next new moon. They must
  be recruited, uninjured and at the campus with no other job.
- They bring 20 gold or 15 materials, chosen when they start. A companion whose background
  fits brings 25 or 20. It is capped at what is still owed, and it needs no proof.
- One contribution for each tier, in any timeline.
- While they help they cannot join the castle crew or a field party, or go to a court.
- They are let go with nothing paid, and no penalty, when you cancel, when they are hurt,
  lost or leave, when the project is finished or its building stops working, and when the
  timeline ends.
- What they did stays on the project: who, which timeline and how much. The building's card
  tells it from then on.

| Background | Fits |
|---|---|
| Wizard | Arcane Library, Scriptorum, Scribe's Tower |
| Sapper or Quartermaster | Enchanter's Workshop, Teleport Sigil, Dissolution Chamber |
| Fighter or Ranger | Training Grounds, Grand Hall |
| Courtier | Embassy, Courier Station |
| Scout | Scrying Chambers, Undercroft |
| Wizard of the seat's school | That school seat |

### Moving a hall

- Any hall that is not foundational can be moved for free from its own card, turned in steps
  of 60 degrees. It keeps its tiers, its damage and what was paid into its project.
- It cannot move while its ground is corrupted, while an attack through the Sigil is waiting,
  or while a party's expedition is being played. The corruption stays in the ground.
- Halls may stand wall to wall, and none needs a way to the Gatehouse Yard. Only landmarks
  are kept clear: nothing can be built on one. This goes for new buildings as well.
- The card says which connections the move brings into range or takes out of it.

### Connections

- Six pairs can be connected once for 40 gold and 25 materials that can pay for construction.
  Each building needs tier 2, and each landmark has to be restored.
- A pair is in range when any of their hexes touch, or when both stand in the same district.
  Out of range, it needs 30 more gold, once for each pair.
- Two connections can be active at once. They are chosen at the Grand Hall in each timeline.
  One that was used stays active until the next new moon.
- Each is used once a moon, at the Grand Hall. It sleeps while either end is blighted, ruined
  or overrun.

| Pair | What it does |
|---|---|
| Library and Scriptorum | Mark a commission. Once it arrives, that card's first upgrade costs 5 fewer splinters. A mark counts for one card, and choosing another commission replaces it. |
| Scribe's Tower and Workshop | With an item that has a scripted enchant, the next spellglass sealed this moon costs 25% less gold. |
| Embassy and Courier Station | With a contact at a friendly court, trade 60 gold for 35 materials. Both sides are money that can pay for construction. |
| Training Grounds and Infirmary | After the Infirmary treats a fighter or ranger, another injured companion recovers 1 moon sooner. |
| Scrying Chambers and Observatory | Name a faction on record. The nearest place where you would fight it, and do not know yet, is put on your map. |
| Gatehouse and Teleport Sigil | One court forgets 1 part of the Sigil's pattern. |

### Monuments and honors

- Six plinths stand outside the campus wall, one for each shard. A plinth is bare until the
  guild holds its shard, read from the flag the shard already sets. The Grand Hall lists the
  shards you hold with what they do. For a shard won before this package, it says that the
  timeline was not recorded.
- Honors are kept from timeline to timeline: a banner for the first expedition brought home,
  a pennant for each court first allied, a trim for each school that finished a tier 3
  building, a seam on each building that an attack
  damaged and left standing, and a keepsake for each companion
  whose own story was finished.
- An honor stands at one building, and a building holds one. You choose at the Grand Hall.
  What it replaces goes back to the collection.
- Every ended timeline leaves a tablet. The last three stand by the Grand Hall and the Hall
  of Records lists all of them.
- None of these change a rule, block the way or take up ground.

### Saved

Only new fields. `CampusDevelopment`: `Links`, `RemoteLinks`, `RefineMark`, `Honors`.
`ProjectProgress`: `HelpGold`, `HelpMaterials`, `Helpers`. `CycleState`: `Appointment`,
`ActiveLinks`, `LinkMoons`, `GlassMoon`, `TreatedMartial`.

### Differences from the document, and why

1. **Backgrounds come from what companions already have**: class, school and vocation. The
   document asks for new tags on each companion.
2. **The Observatory's connection names a faction**, because the game keeps no record of
   single enemies.
3. **No hall needs an open path.** The document asks for one, and it was first built that way,
   from the Gatehouse Yard. Magos ruled on 2026-12-30 to keep only the landmarks clear: no
   fight or system uses the path, and it left room for 6 more halls at the start at best. Now there are 10 free hexes.
4. **An honor stands at a building** instead of on separate sockets, so there is one place to
   choose and nothing new to find on the map.
5. **Every finished story gives a keepsake by itself**, a portrait until you choose another
   kind, so ending a timeline cannot lose it.

## 17. Looks and tuning (work package 7)

### The models

- Every building and landmark has a scene of its own in `Scenes/Campus/Buildings`, made of
  simple shapes. A building has one look for each tier, and each tier adds to the one before.
  The table shows what is added. The five that stand from the start and have no tiers have
  one look each, and so does the Ceremony Hall.
- The roof tells the kind of building from far off: red for the guild's own halls, blue for
  study, green for the outside world, and the school's own colour for a school seat.
- A landmark is a grey ruin, then a ruin with props against it while its story is under way,
  then whole.
- `tools/generate_campus_buildings.py` writes the scenes. A finished model can replace any one
  of them: put its id in the tool's `HAND_MADE` list, or the next run writes over it.
- The game joins each tier into one mesh for each paint when it first draws it, so a full
  campus stays cheap. A scene with lights or animation in it is used as it is.

| Building | Tier 1 | Tier 2 | Tier 3 |
|---|---|---|---|
| Grand Hall | Hall | Side bays | Gallery with the seven schools' banners |
| Arcane Library | Low stack room | Clerestory | Lantern roof |
| Scriptorum | Desk windows | Copyists' arcade | Tower with coloured glass |
| Dissolution Chamber | Stone laboratory | Exhaust flues | Brass retort |
| Enchanter's Workshop | Open bench | Back wall with script windows | Turning gantry |
| Scribe's Tower | Ink shop | Glass loft | Spiral roof |
| Training Grounds | Fenced yard | Stance posts | Viewing stand |
| Scrying Chambers | Reflecting pool | Lens frame | Turning crown |
| Embassy | Reception house | Garden court | Banner loggia |
| Courier Station | Road office | Loft | Signal tower |
| Undercroft | Cellar entrance | Stair | Lit grilles |
| Teleport Sigil | Broken circle | Linked arches | Hanging keystone |
| Crucible of Storms | Open furnace | Ring of wind vanes | Turning eye |
| Theorem Hall | House and scroll rack | Two floors | Hanging folio |
| Hall of Hours | Fire sanctuary | Terrace on four pillars | Star instrument |
| Grand Manufactory | Drafting shed | Machine hall | Turning crane |
| House of Communion | Iron courtyard | Sunken stage | Lanterns in a ring |
| Resonance House | Workshop | Wings and tuning rods | Tower with mirrors |
| Sacred Grove | Standing stones | Woad and an arch | Great tree |
| Collegium | Faculty desk | Lecture benches | Demonstration floor |

### What a project shows

| State | What stands there |
|---|---|
| Anything paid | Stakes and rope around the building |
| Half paid | Poles and one deck of planks |
| Paid in full, not opened | The next tier without its crown, behind two decks of planks |
| Opened | The next tier, whole |
| Destroyed | The broken walls of the tier it had, with "(ruin)" after its name, until it is rebuilt or the rubble is cleared |

### Names on the campus

A name stands at the foot of its own building, whichever way the camera is turned. It used to
float above the building and was read as the name of the one behind it.

### What a guild earns, against what the campus costs

Measured on 2026-12-30 with `tools/combat_playtest/run.py purse`: 12 test guilds, 46
expeditions, 43 of them brought home. The test player is not a person, and it visits few
sites, so read these as rough.

| Fights won on the trip | Trips | Gold, average | Materials, average |
|---|---|---|---|
| None | 9 | 8 | 2 |
| 1 | 15 | 24 | 14 |
| 2 | 6 | 50 | 28 |
| 3 or more | 13 | 108 | 50 |

These include the materials from peaceful sites (below). Before that ruling the last column
read 0, 10, 22 and 36 on the same trips.

| Price in the middle of its tier | Gold | Materials |
|---|---|---|
| Tier 1 | 120 | 90 |
| Tier 2 | 180 | 120 |
| Tier 3 | 300 | 190 |

- **Materials set the pace.** A good trip earns twice as much gold as materials, and a
  building asks for about one and a half times as much.
- **The first building** needs 20 to 40 materials on top of the 60 a guild starts with, for
  most buildings. That is one trip with three fights, which is what the document aims for.
- **A tier 2** with its proof (worth 25 to 40) needs about two such trips. The document
  aims for two to four, so this is the quick end.
- **A guild that avoids fights** used to bring home no materials at all. It now earns them from
  the sites it works. The test player shows this badly: only one of its nine trips without a
  fight worked any site, and that one brought home 20.
- No price was changed, because Magos ruled on 2026-12-30 that prices suit the rewards.

### Materials from peaceful sites

Ruled by Magos on 2026-12-30: each site finished without a fight brings home about 5 building
materials, half of what a won fight paid in the playtests. The number is `SiteMaterials` in
`ExpeditionManager.SiteMaterials.cs`. The party carries them, and they are banked when it comes
home, like everything else it earns.

| Pays 5, once | Pays none, and why |
|---|---|
| Stash and shrine, on foot or by the Clockwork Skimmer | Settlement, city, supply depot: they are not used up, so they could be milked |
| Rest site and outpost | A fight site: the fight pays |
| Story encounter, unless the choice starts a guardian's fight | A caravan met on the road, or a campus project's site: no site is used up, and a project pays toward its building |
| Parley, when a deal is signed | A parley without a deal; a patrol talked down; an audience at court |

A site's card says what it pays before the party goes there, and the result says it again.
`--verify-moments` works each kind twice and checks that the second visit pays nothing.

## 18. The deck minimum and the first return

The last parts of the document's sections 1 and 4.

### The deck minimum

- A party that carries the wizard cannot take the field while the wizard's deck is under the
  minimum: 10 cards, or 7 under Thin Deck. This happens when Thin Deck ends and seven cards
  are left.
- "Take the field" says how many cards to add, its Go button is off, and a button beside it
  opens the deck. Adding a card is free while the deck is short.
- **Lent cards.** When the whole collection is too small to reach the minimum, the wizard's
  school lends starter cards for the difference. Cards the collection lacks are lent first. The
  expedition is allowed once every card of the guild's own that is needed is in the deck.
- A lent card is not upgraded. It is dealt into the fight and never saved, so it cannot be
  upgraded, disenchanted, transmuted or sold. It is gone as soon as your own cards fill the deck.
- A deck that has been emptied counts as 0 cards, so it is refused too.
- Only setting out is refused. An expedition already under way, a defence, an exam and the
  Convergence are still fought with the deck as it is, because some of them cannot wait.

### The first return

- Once, in a guild's first timeline, after its first expedition ends, one page introduces the
  campus. It offers the Library, the Training Grounds and the Refectory, each with its price
  and what it gives, then the whole build list, then "Not now".
- Choosing a hall that is not built turns on Build, and a line says what to click. The Refectory
  opens its own page. It needs no full purse: clearing the hall is free, the kitchen ledger is found
  on an expedition, and the last step takes 15 gold or whatever there is. Nothing is bought by the
  page.
- A hall that already stands is offered as its next step instead: its next project, on its card.
- It waits for the story pages, and for the home's door while the interval keeps it shut. A
  guild that skipped the tutorial is not shown it. Its one saved mark is
  `CampusDevelopment.WelcomeSeen`, so closing the game on the page shows it again.
- Code: `CampusWelcome.cs` and `StrategicView.CampusWelcome.cs`. Rules for the deck are in
  `CardHalls.cs`. Checks: `CampusReadyAssert.cs` (`--verify-saves`) and `FA_PART=welcome`.
