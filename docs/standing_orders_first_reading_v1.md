# Standing Orders: the first reading's arc (design v1)

**Status, 2026-10-31 (your time):** ruled. You accepted every default in section 12 (U1 to U19). The build order is U19's: Z14 and the purse (U18) first, then the knowledge ladder's next slice, then O1 to O6. Z14, the purse and the ladder's L1 are written to your Windows checkout (2026-10-31, over `766c548`), to be built and played; see `claude/session_log_2026-11-01_standing_orders_design.md`.

**Status, 2026-11-02:** Z14, the purse, the ladder's L1 and L2, and W1 are written to the Mac. O1's rules are worked out in `docs/standing_orders_o1_interval_rules_v1.md`, which supersedes section 9.1 where they differ (the hold has to be gated where time passes, not only where orders charge days). O1a (the interval's rules, behind a debug button) was written to the Mac, played and committed as `62a17c0`; see `claude/session_log_2026-11-02_o1a_interval_rules.md`. O1b (the quest Standing Orders, its Next line, the skip's machinery; D157 to D165) is written to the Windows checkout over `62a17c0`, to be built and played; see `claude/session_log_2026-11-02_o1b_standing_orders_quest.md`. Its objectives use the `interval:` counters (D153), not the `tutorial:` ones section 7.2 names. O2 (chapter I, behind the per-guild switch Walk the Arc until O6; D166 to D174) is written to the Windows checkout too; see `docs/standing_orders_o2_chapter_one_v1.md`. The ladder's L3 and the arc's share of L4 (L4a: scripted leads, the Rumored ring, the note when a lead holds true) are written to the Windows checkout too; see `docs/knowledge_ladder_spec_v1.md` section 13 (D175 to D186). O3 (chapter II: the store as a place, the itinerary and its lead, the looters, the provisions; D187 to D197) is written to the Windows checkout too; see `docs/standing_orders_o3_chapter_two_v1.md`. You played O3 and committed O1b to O3 as `00f7cbb`. O3b (the held world, rails on the interval's dives; D198 to D207) is written to the Mac over `00f7cbb`, and you played it. O3c (why the world is held: until the guild first sits, the only business in order is founding it; D208 to D211) is written with it; see `docs/standing_orders_o3c_out_of_order_v1.md`. You played both. The ladder's L4b1 (city talk, F1's false rumors and their search, each kingdom's record, the field's ring; D212 to D222) is written to the Mac with them; see `docs/knowledge_ladder_spec_v1.md` section 14. Next: L4b2 (companions' leads, RevealPois outside a sortie), then O4 (D140).

**Builds on:**
- `docs/sundering_long_second_founding_v1.md`: S4 (the founding) and S5 (the first lunation), both built.
- `docs/canon_sheet_v1.md`, `docs/prologue_script_v1.md` (P5, P6) and `docs/main_story_outline_v1.md` (Part I).
- `docs/knowledge_ladder_spec_v1.md`, `claude/progression_persistence_model_v1.md` and `docs/shard_acquisition_spec_v1.md`.

**Code facts** were read from GitHub `main` at `fb7e96e` (2026-10-28). That is your Windows HEAD as of SD3. The Windows machine was not reachable this session, and nothing here touches the uncommitted stage-direction files. Nothing was run.

**Asked:**

> "So I think we need to make another structured tutorial section that takes place ditectly after where this tutorial ends. The problem I am running into is that there is no continuity between the naming ceremony and being placed into the role of commander of this faction. What I would like to do is create a mini arc that would be played only as the first cycle for a player, where after the assault on the capital they are given a series of tutorials to help explain the other actions they will be doing in the game. So in my imagination the player now has the power to command the walking castle for the academy because they are now the person the book is taking orders from. I want to make it so that there is a series of events where the player runs from the fight in the campus, has to learn about the walking castle, do some series of actions to get the first castle walking again. Then they have to using their limited resources learn to pilot the castle, learn how companions, martial characters, and the overworld map system work. The end of this arc should be the player having a brief overland expedition in which they must find their way to the campus, where through some narrative they take over as the guild administrator and begin playing the overworld game in earnest. The process of taking over should be directly tied to the persistent mechanic and its explainer, so that the actions the player takes to gain power over the castle give them the narative starting point for each future arc to start in the campus with the unlock system activated. Maybe the player has to do a brief series of missions that mirrors the quest line for obtaining a shard, that allows them to reawaken the main campus facilities?"

**The reading taken** (each one is a ruling in section 12):
- **"The naming ceremony" and "the assault on the capital"** are Commencement's conferral and the Sundering. Canon puts the seat of the university at the Convergence kingdom's capital (PIII-2), so "the capital" is right.
- **"The book"** is the Register. **"The walking castle" and "the first castle"** are the Bastion Errant, the Adept's chassis (R26, canon 3.3).
- **"Runs from the fight in the campus"** is the walk-out of the frozen hall (S2, built), then the first march away from the Academy's gate. Nothing in the Anchorhold can chase you, because it is stopped.
- **"The campus" the expedition must find** is the guild's seat: the settlement on the world map whose doorway the Anchorhold's door hangs in (in code, the settlement with `IsGuildHome`). It cannot be the Anchorhold itself, because you wake inside the Anchorhold (U1).
- **"Guild administrator"** is the head of the guild, who gives its orders from the lectern. A1 stands: the wizard still leads the field (U2).
- **"The persistent mechanic and its explainer"** is the two-layer model (the permanent layer and the timeline layer) and the three places the game tells it today: the new-reading minute, the `cycle.first_unmaking` explanation and the school picker.
- **"Each future arc"** is each later reading. **"The unlock system"** is declaring disciplines in the Grand Hall (`DeclarationService`) and the next reading's school picker, which offers only declared schools.
- **"The quest line for obtaining a shard"** is a fragment arc: rumor, seek, trial, recover, then the piece placed in the sphere.
- **"The main campus facilities"** are the five foundational buildings every guild starts with: the Grand Hall, the Armory, the Sanctum, the Dormitory and the Gatehouse Yard.

---

## 0. Summary

**The strongest case against this** (moderate to high confidence): it moves the start of the real game later, at the point where players decide whether to keep playing, and the one thing it promises to explain cannot be felt for hours.
- **Time to agency.** By my estimate the prologue reaches the world map in about 30 minutes today (your S1 play put the Sundering alone at 8 to 10). This arc adds 50 to 65 guided minutes, so the player is 80 to 95 minutes in at the founding. If the game sells on Steam, a refund is granted on request within 14 days of purchase and under 2 hours of play. An undecided player makes that call inside this arc.
- **Persistence is felt late.** What carries over is felt at the first unmaking, a whole reading (12 lunations) after the founding. Told at the founding, it is a promise. Felt at the unmaking, it is a lesson. Hours apart, the promise is forgotten.
- **The geography contradicts canon.** You wake inside the campus, so "find their way to the campus" needs a new rule or a canon change.

**The answer:**
1. **The arc is the real game on rails, not a separate game.** It uses the real castle, the real map, real fights and the real hiring hall. Scripting only places the destinations and opens the hub in stages. You are playing in earnest from the first march, about 6 minutes after the walk-out.
2. **It replaces the first lunation rather than adding to it.** S5's ten steps become the arc's lessons, and its Next line and counters become the arc's engine. The real time cost is the difference, roughly 20 to 30 minutes by my estimate, not the whole arc.
3. **It happens in the interval:** the weeks between the Sundering and the first new moon. Canon already puts those weeks outside every reading (R6: each reading begins at the first new moon). That makes "only once" canon rather than a flag, and lets the world hold still while you learn.
4. **One small rule fixes the geography:** a door has to hang in a doorway the guild holds. Until it does, the bastion carries the door and the campus is shut. "Find the campus" becomes reaching the Academy's field house at {home} and setting the door there.
5. **Persistence is tied to the takeover by name.** The founding adopts five standing orders, one earned by each chapter. Each order names a real piece of the permanent layer. Every later reading opens by reading them back, so the promise is repeated at the moment it is felt.
6. **The unlock system is the founding's last beat.** The Grand Hall's lectern takes the conferral from then on, one line at a time, in the hand of whoever can teach it. Every later reading opens with the school picker.

**Confidence:**
- **High:** the reading taken, the helmsman and the companion beats. All three are already in canon and in the data.
- **Moderate to high:** the interval fiction. It uses R6 and the Door's own words, and adds two small rules (section 3).
- **Moderate:** the engine plan. The held calendar and the shut home are the riskiest pieces. Both are gates on existing systems, not new systems.
- **Low:** pace and feel, until played. The target is 50 to 65 minutes from the gate to the founding.

**Cost:** six slices, each ending runnable, about 9 to 12 sessions in all. Two things come first: Z14 (the next reading's dead end) and the knowledge ladder's next slice (its leads and camp sighting; slice 1 built only the lures, the stride's halt and sortie sight).

| Slice | What | Sessions | Waits on |
|---|---|---|---|
| O1 | The interval: the held calendar, the shut door, the castle on the road, the quest and its Next line | 2 | the ladder's leads and camp sighting |
| O2 | Chapter I, the last fire: the Grand Hall's first visit, and the gate | 1 | O1 |
| O3 | Chapter II, the first heading: the store, the first march, the first fight | 1 to 2 | O2 |
| O4 | Chapter III, a quorum: the city, the hiring hall, Wren | 1 to 2 | O3 |
| O5 | Chapter IV, the seat: the overland march, the patrol, the picket, the door | 2 | O4 |
| O6 | Chapter V, the founding (moved), the standing orders, the first new moon, and every later reading's opening | 2 | O5, Z14 |

---

## 1. What happens today, and where the seam is

### 1.1 The sequence today (built)

| Step | Where | What you get |
|---|---|---|
| The Sundering, the freeze, the Margin | The ceremony hall | The Register |
| The walk-out | The frozen hall | Out through the east doors |
| The Anchorhold | The city view | The frozen campus, in a panel |
| The founding (S4) | The Grand Hall stage | Your guild's name in the lintel, "Members present: one", "Take the lectern." |
| The Door | The Grand Hall stage | The Bastion Errant, "The candidate is, procedurally, the door.", "Go out." |
| The world map | Rising from the home city | The castle at the dock |
| The First Lunation (S5) | The hub | Ten steps by the Next line: the ledger, the forces, the Armory, the cards, the world, a sortie, a fight, home, the new moon, the quest log |

### 1.2 What the request finds missing

1. **Why you command anything.** The founding happens to you a minute after the walk-out, with one member present. Nothing you did earns it.
2. **Why the castle walks.** The Door says its hearth "has gone strange and still". The next time you see it, it stands at the dock, ready. Nothing lights it.
3. **Where the people come from.** The Forces screen opens on a party. The helmsman is seeded into every reading (`CompanionRoster.EnsureStartingDriver`), with no scene.
4. **What the tutorial is for.** The first lunation teaches the controls in the hub's order: the ledger first, the castle sixth. It is a checklist, not a journey, and there is no story between its steps.
5. **What lasts, and why.** The game says it for the first time at the first unmaking, a whole reading later.

### 1.3 What canon already supplies

- **The cold hearth.** "Its hearth has gone strange and still. A splinter of this second has lodged in it like a seed." (the Door, P5). Canon never says what lit it again.
- **The helmsman.** Brannoc Helm is a Fighter with the Warden vocation. He "was walking it before the guild had a name, and he has never once asked where it was going" (`Data/Companions/brannoc_helm.json`). His greeting ends "Where to?", and canon has him say it word for word at the start of every reading (PI-9). His arc already has a night march (stage 1) and a scene at the campus dock (stage 2).
- **The Register's procedure.** It is fussy about procedure, writes what is said in the hand of whoever says it, and already calls the candidate "procedurally, the door".
- **A time before every reading.** Each reading begins at the first new moon after the Sundering (R6). Out past the gate, "it is weeks after Commencement already" (the Door). The weeks in between belong to no reading.
- **The door moves.** "The door opens in a different place each reading" (canon 3.3). The new-reading minute ends: "The door opens onto {door_region} this time."
- **A companion made for this.** Wren Holloway (Adept, a Scout) washed out of three specializations at the Academy, "then the Academy stopped mid-sentence". Her stage 1 is on the road. Her stage 2 is "Only you can bring someone through the bubble's edge. She has asked, carefully, exactly once." (`Data/Companions/Arcs/wren_holloway.json`).
- **Restoration that mirrors a fragment.** Each campus landmark's quest is a beat at the landmark, an item recovered in the world, and the landmark finished (`Data/Quests/campus_restoration.json`). The Refectory's item is "the kitchen-master's undelivered supply order" for the feast that was never served.
- **The unlock path.** A companion of a school at arc stage 2 is a teacher, and each arc stage pays 4 mastery in that school, so stage 2 also brings the school to the threshold of 8 (`ProgressionSweep`, `SchoolMasteryService.DeclarableThreshold`). The code says it was built for this: "the first discipline is declarable off the first arcane companion".

### 1.4 Where the request and canon disagree

1. **"Find their way to the campus."** You wake inside the campus. The Anchorhold is the campus, inside the Long Second, and the world map's home is its door. Taken literally, the request needs the campus to be somewhere else. Section 3 keeps canon and adds one rule instead: the door has to hang in a doorway the guild holds, and until it does, the campus is shut.
2. **"Take over as the guild administrator."** On 2026-09-21 the wizard became the campus Administrator. On 2026-10-12 A1 reversed that: the wizard leads the field. This doc reads "administrator" as the head of the guild, and keeps A1 (U2). If you meant the Administrator who stays home, that reverses A1, and it is a much larger ruling.
3. **"Runs from the fight."** The fight is stopped. The run is the walk-out (built) and the first march away from the gate. A live chase out of the Anchorhold would break the stillness, which canon keeps as the player's alone.

---

## 2. Three ways to place the arc

| | A. The interval (recommended) | B. The first lunation, told as a story | C. Reading zero |
|---|---|---|---|
| When | Between the walk-out and the first new moon, once per save | Reading I's first lunation or two | A short scripted reading that is unmade at the founding |
| The campus | Shut until you set the door, which is the arc's goal | Open from the start | Shut until the founding |
| The founding | At the end, with the quorum present | Where S4 put it: a minute after the walk-out, one member present | At the end |
| The calendar | Held: orders cost no days, and the world takes no turn | Runs: the world turns while you learn | Runs, then the reading is unmade |
| Why only once | Canon: every reading begins after it (R6) | A flag | A flag, and the unmaking itself |
| Persistence | Promised at the founding, recited at every new reading | Promised in panels | Shown: you watch the first reading close |
| What it costs the story | Nothing. Part I opens at the gate, as today | Nothing | I-10 and I-11 spent in the first hour. Part II opens at once (PII-1's first gate is the first unmaking). The quorum you just gathered are strangers as the tutorial's payoff |
| Engine | Highest: the held calendar, the shut home, the placement | Lowest | Medium: a scripted unmaking |

**Recommended: A** (moderate confidence).
- **B** cannot make "find the campus" or "take over" true: you start at home, and you are founded at once.
- **C** teaches the loop best, by doing it. It pays with the story's first great beat and with the player's first friends.

---

## 3. The fiction, in one page

1. **The interval.** These are the weeks between the Sundering and the first new moon. Each reading begins at that new moon (R6), so the interval comes before every reading and is lived once.
   - What you do in it that lands in the world (the store you emptied, the city you visited) is ordinary timeline state for reading I, and it is struck through with reading I.
   - What it writes into the Register (the guild and its standing orders) is the permanent layer.
2. **The fire.** The Grand Hall is the one room the Stillness never reached, and its hearth is the only fire left in the Academy (S4).
   - The walking hall's lantern was lit from that hearth at the start of every term.
   - The splinter in the bastion's hearth will take a light from nothing else. So Brannoc has sat on its step since Commencement morning, waiting for a class that is not coming out.
3. **The door.** The candidate is, procedurally, the door, and the bastion carries the candidate. A door is hung in a doorway, and the Academy's one doorway in the running world is its field house at {home}, where the walking hall berthed between terms.
   - Until the guild sets the door there, the campus is shut.
   - In every later reading the door opens in a new doorway, already set: it is on file.
4. **The quorum.** The Academy's statutes ask four things of a chapter house: a fire, a quorum, a doorway and standing orders. The Register will not minute a founding with one member present.
5. **The standing orders** are the orders that stand when the sitting rises. Everything else is sessional business, and it lapses at every new reading. They are the permanent layer under its own name (section 5).

New canon this adds: rule 3 (a door needs a doorway the guild holds) and rule 4 (a founding needs a quorum). Section 10 lists every change.

---

## 4. The arc, chapter by chapter

Each chapter gives what happens, what it teaches, when it is done, and draft copy. Every line of copy is a placeholder for your text pass.

The quest **Standing Orders** (Eternal) carries the arc. Its five objectives are the five chapters, and the Next line walks them (section 7).

### 4.0 Before the arc (built, unchanged)

The Sundering, the freeze, the Margin, the walk-out and the Anchorhold panel. Its choice already reads "Walk to the Grand Hall." (S4).

### 4.1 Chapter I: The Last Fire (about 4 minutes)

**Where:** the Grand Hall stage (S4's set and lens), then the gate.

**What happens:**
1. **The Grand Hall, first visit.** No name cuts itself into the lintel yet. You set the Register on the lectern. It begins to minute a founding, counts the members, and stops.
2. **The statutes.** It reads out what a chapter house needs: a fire, a quorum, a doorway and standing orders. The quest opens.
3. **The fire.** "Take a light from the hearth." The walking hall's lantern hangs by the hearth, where it always hung.
4. **The gate.** This is the Door, amended. Brannoc stands up from the bastion's step when he sees the lantern. "Light the hearth." The splinter takes the fire, and the bastion stands. Then Brannoc's greeting, whole, ending "Where to?".
5. **"Go out."** It sets `prologue_complete`, so Part I opens, as today. Legible plays here, as the bastion first crosses the edge (moved from the first sortie), and the gate closes behind it.

**Teaches:** the castle is yours because the minutes are; the quest log's first entry; the Next line.

**Done when:** the bastion is lit and out of the gate (objective 1, "A fire").

**Draft copy.** The Grand Hall:

> The Stillness has followed you as far as the doors of the Grand Hall, and no farther. Inside, the hearth is still burning: the only fire left in the Academy.
>
> You set the Register on the lectern. Its pages turn to a clean leaf on their own.
>
> 'Be it recorded,' it says, 'that a guild was...' It stops. It counts. 'Members present: one.'
>
> A longer pause. 'The Academy's statutes are very clear about chapter houses. A fire. A quorum. A doorway the world can knock on. And standing orders, so the house still stands when the sitting rises.' The pages settle. 'The Register has the fire. It is missing... the rest.'

Choice: "Take a light from the hearth." Result:

> The walking hall's lantern hangs on its hook by the hearth, where it hung every spring until the summer road. You light it. It is the only light in the Academy that moves.

The Door, amended. Its four paragraphs are unchanged. A new one goes after the bastion's paragraph and before the Register's:

> On its step sits a big man with a cap in his hands, who stands when he sees the lantern. He looks past you at the arch, for the twenty-six who are not coming out. 'Fire went out the afternoon of the ceremony,' he says. 'Wouldn't take a light from anything I had.'

Choice: "Light the hearth." Result:

> The coal goes in, and the splinter takes it like a held breath taken back. The timbers settle. Somewhere below you, something very large shifts its weight from one foot to the other.
>
> 'Brannoc Helm,' he says, and puts out a hand like a plank. 'I walk the castle. Never asked where to, and I'm not about to start. Where to?'

Then the existing choice, "Go out.", and Legible.

### 4.2 Chapter II: The First Heading (about 12 minutes)

**Where:** the world map, from the bastion's place on the summer road (not the home), then the Academy's field store.

**What happens:**
1. **The map rises from the bastion.** The date line reads "Before the first new moon". The furnace is low: 8 of 45 to start, which is eight tiles of march.
2. **The first lead.** The Register reads the walking hall's itinerary for the summer term. Its first station is the Academy's field store, a few tiles down the road: a lead from the Register, Rumored, a ring on the map.
3. **The first march.** You march the castle toward the ring. A march costs 1 fuel a tile (`CastleMarch.FuelPerTile`), meets nothing, charts the tiles within 2 of its path, and ends in a camp. The camp sights every place within 8 tiles (the ladder's camp sighting), so the store becomes Sighted.
4. **The first dive.** The store is an encounter place, which the castle charts but does not work. The field party dives: the wizard and Brannoc. Looters have broken into the store. This is the first fight since the prologue: deployment, the opening hand, a martial's Edge and maneuvers.
5. **The store.** It refuels the castle to full wherever the castle stands (the store's own wagon brings the fuel), gives the guild its first coin, and holds the kitchen-master's undelivered order for the Commencement feast (U10). The party comes home to the castle.

**Teaches:** selecting the castle, the furnace, the march against the stride, camps and sighting, leads, the field party's dive, the first fight, coming home, refueling.

**Done when:** the castle is refueled at the store (objective 2, "Provisions").

**Draft copy.** The itinerary:

> The Register turns back to a page from the spring: the walking hall's itinerary for the summer term, in the Provost's hand. 'The first station on the summer road,' it reads, 'is the Academy's field store. Provisioned for twenty-seven.'
>
> It turns to the furnace's tally. 'The furnace holds what was left from the spring term. Enough to reach the store. If nobody... wanders.'

At the store, after the fight:

> The store's door is off its hinges, and most of what was meant for twenty-seven is gone. Most. The fuel was too heavy to steal. On the shelf by the door, under a sack of meal, is the kitchen-master's order book, open at a page headed "The Feast". The last order on it was never delivered.

### 4.3 Chapter III: A Quorum (about 15 minutes)

**Where:** the nearest city with services on the summer road, and its hiring hall. Halls live in cities today, not towns (`HiringHallService`).

**What happens:**
1. **Brannoc's lead.** The next lead is his memory: the city where the class would have bought their boots. It is a companion lead, as the ladder spec defines them.
2. **News of the Fall.** In the city, I-1 plays: the running world's account of Commencement, an almoner's sermon, and nobody speaking of a survivor. The city's rumor adds a lead, as the ladder's city rumors do.
3. **The hiring hall** offers Wren Holloway, always, beside its usual stock (U8). The hall already guarantees an authored companion; the arc pins which one.
   - The Register finds the Academy's scholarship fund on file: one stipend, unclaimed. It pays for the first hire.
   - The store's coin is yours to spend on a second hire, who rides in a crew station or waits for the Dormitory (U9).
4. **The Forces screen:** you, Brannoc and Wren. The Armory is behind the shut door, so equipping happens on the Forces screen, which S5 already allows.
5. **Brannoc signs.** He was on the Academy's books. The Register asks if he will be on the guild's.

**Teaches:** cities and rumors, the hiring hall, vocations (Wren is a Scout, Brannoc a Warden), a martial and a caster in one party, the Forces screen, loadouts.

**Done when:** three members are on the roll (objective 3, "A quorum").

**Draft copy:**

> 'Three members make a quorum,' says the Register. 'The statutes say three. The Register would... settle for three.'
>
> Brannoc turns his cap over. 'I was on the Academy's books.'
>
> 'And will be on the guild's,' says the Register, 'if you sign.' He signs. His hand is large and very careful, and the Register writes the name in it.

Wren, at the hall (a placeholder; her recruit line is yours):

> She knows the robe before she knows your face. 'You were in the hall,' she says. 'I was supposed to be. I'd washed out again by then.' She looks at the Register under your arm. 'Is that... are they taking students?'

### 4.4 Chapter IV: The Seat (about 18 minutes)

**Where:** the overland road to {home}, and the Academy's field house there.

This chapter is the brief overland expedition, and it is the arc's small fragment arc (section 6).

**What happens:**
1. **Rumor.** The Register reads the Academy's estate, as minuted: one hall (stopped), one walking hall (walking), and one field house at {home}, with a doorway that belongs to the Academy. The lead is a ring around {home}.
2. **Seek.** This is the longest march of the arc. The camp sights {home}, and a Keeper patrol on the road.
   - The patrol is placed as a fight on the road, so a stride halts when it comes into sight (the halt is built for places). You can march around it, which is the run, or take it, which plays Borrowed Words, I-2 (U12).
   - Brannoc's stage 1 plays on the night march: for the first time, he wants to know why this heading.
   - Wren's stage 1 plays on the road: the specialization that hurt to lose.
3. **Trial.** A Keeper picket holds the field house. Kassian read that something of the Academy's would come to this door, and could not read what, so he posted a picket in front of the blank: "Read around it." The field party dives, and the fight's objective is to break the picket at the door (U11).
4. **Recover.** "Set the door." You stand on the field house's step with the Register open. The doorway goes still, and through it is the campus. On the map, {home} becomes the guild's home (Known), its city view opens, and the castle berths in the Gatehouse Yard.

**Teaches:** leads from Rumored to Known, long marches, the road against open country, patrols and strides, the dive into a guarded place, combat objectives, the home and the dock.

**Done when:** the door is set (objective 4, "A doorway").

**Draft copy.** The estate:

> 'The Academy's estate, as minuted,' says the Register. 'One hall: stopped. One walking hall: walking. And one field house at {home}, where the walking hall berthed between terms. It has a doorway that belongs to the Academy.' A pause. 'Procedurally, the Academy is whoever keeps its minutes.'

Setting the door:

> 'Be it recorded,' says the Register, 'that the door of the Academy is hung at {home}.'
>
> The doorway goes still in a way doorways do not. Through it, where the field house's front room should be, is the campus: the bell's note, the steam over the refectory, and at the far end, the Grand Hall's fire.

### 4.5 Chapter V: The Founding (about 8 minutes)

**Where:** through the door, into the campus. This is S4's founding scene, moved here.

**What happens:**
1. **Through the edge.** You bring the quorum through. Only you can. Wren's stage 2 plays: it is the moment she asked for, carefully, exactly once.
2. **The Refectory** (U10). You clear the frost from the hall, then light the ovens with the kitchen-master's order. The feast that was never served is served. The twenty-six places stay laid; the guild sets its own table. This completes `q_relight_refectory`, one of the six in The Academy Wakes.
3. **The Grand Hall.** The founding, as S4 built it, now earned:
   - the guild's name cuts itself into the lintel, letter by letter;
   - the Register goes on the lectern, and the Roll of Cycles takes its first line;
   - "Members present: {members}."
4. **The standing orders.** The Register reads the five orders into the minutes, one at a time (section 5). Then "Take the lectern."
5. **The facilities wake.** The Armory, the Sanctum, the Dormitory and the Gatehouse Yard each explain themselves the first time you use them (their S5 explanations).
6. **The first new moon.** The moon goes dark over {home}. The interval ends, the calendar starts at lunation 1, and reading I begins at the campus. Brannoc's stage 2 plays at the dock, when he does not know what to do with his hands.
7. **The unlock system.** The Register explains that the sentence can be finished here now, one line at a time, in the hand of whoever can teach it. The first goal names what your stated intention still needs: a teacher and the mastery.

**Teaches:** what lasts and why, the campus's five rooms, the first goal, declarations.

**Done when:** the orders are adopted and the lectern taken (objective 5, "Standing orders").

**After the arc: "The first morning."** These are the remaining S5 steps, as the reading's first steps: open the guild's ledger, look over your cards in the Sanctum, open the quest log. Pass time is taught when it is first met, by the existing `strategic.first_lunation` explanation.

**Draft copy.** The founding, amended from S4:

> 'Be it recorded,' says the Register, 'that a guild was... founded. Inside the interruption. Members present: {members}.' It does not stop to count this time.

The first new moon:

> That night the moon goes dark over {home}. Somewhere above the weather, the sky begins its first reading of the year. 'Be it recorded,' says the Register, 'that the first reading has... begun.'

---

## 5. Standing orders: the explainer

### 5.1 The orders

Each order is earned by a chapter, and each names a real piece of the permanent layer.

| Order | Earned in | What it keeps | Where it lives |
|---|---|---|---|
| I. "The guild keeps a fire." | I, the last fire | The castle and everything built into it. It stands lit at the start of every reading, with its helmsman at the Helm. | `GuildSaveData.CastleModules` sits outside the timeline. `EnsureStartingDriver` seats the helmsman in every reading |
| II. "The guild keeps a roll." | III, a quorum | Every name the guild learns: everyone met, the honored dead, the Roll of Cycles. The people themselves are not kept: "they were in the timeline." | `known_<id>` flags, `HonoredDead`, `LoopHistory` |
| III. "The guild keeps a seat." | IV, the seat | The campus and everything built in it: buildings, tiers, restorations. The door hangs wherever the reading puts it. | `Ledger.Buildings`, `CampusMap`, restoration flags. The home is sited anew each reading |
| IV. "The guild confers." | V, the founding | What the guild has learned to teach: declared disciplines, school mastery, card mastery, the Regalia. | Declared flags, `SchoolMastery`, `CardMastery`, Regalia |
| V. "The guild keeps its minutes." | V, the founding | What is written stays written: lore, finished quests, the fragments brought home, deals made. | `UnlockedLoreEntries`, `CompletedQuestIds`, fragment flags, `DealRecords` |

**Sessional business** lapses at every new reading: "the kingdoms, the roads, and everyone on them", the purse, the armory's items, and the cards in hand. Each reading's deck is the starter of the discipline it is played in, plus the Regalia carried. This matches the canonical model (`claude/progression_persistence_model_v1.md`, sections 2 and 5).

### 5.2 Draft copy (the founding)

> 'Standing orders,' says the Register, 'are the ones that stand when the sitting rises. Everything else is sessional, and lapses.' It reads them into the minutes one at a time, and leaves a space after each for you to answer.
>
> 'The guild keeps a fire.' 'The guild keeps a roll.' 'The guild keeps a seat.' 'The guild confers.' 'The guild keeps its minutes.'
>
> 'Sessional business,' it adds, 'lapses at every new reading: the kingdoms, the roads, and everyone on them. The purse. The armory. The cards in hand.' A pause. 'The Register regrets the cards.'

Choice: "So ordered." It sets `standing_orders_adopted`. A card beside the panel shows the five orders and one line each, in plain words, from the table above.

### 5.3 Where the explainer appears

This is the "directly tied" part. What you built in the interval is what the game says lasts, and every reading opens by reading it back.

1. **Adopted at the founding** (5.2).
2. **Recited at every new reading.** The new-reading minute becomes the orders:
   > 'A new reading. The standing orders stand: the fire, the roll, the seat, the conferral, the minutes. Sessional business lapses: the kingdoms, the roads, and everyone on them. The door opens onto {door_region} this time.'
3. **At the first unmaking.** The `cycle.first_unmaking` explanation points at the orders, and its note loses "fragments start fresh", which reads as if collected fragments were lost (they are kept).
4. **In the Hall of Lore:** a "Standing Orders" entry, a plain summary in the second person (W7-4).
5. **In the school picker and at the Conjunction.** The picker's "Your campus, your card knowledge, your mastery and your regalia endure." and the Conjunction gate's "keep everything you have learned" are reworded to the orders. The picker's "Choose the school" and "Kassian weaves the world anew" go: canon never has a discipline chosen, and the sky re-reads the world (canon 3.4, 10.1).

### 5.4 Every later reading's opening

This is the "narrative starting point for each future arc":
1. **The reading ends:** Let It Unmake, a defeat, or past the Conjunction.
2. **The anchor reels you back.** The first time, "The Sky Re-reads Itself" (I-10) plays.
3. **The new-reading minute** recites the orders and says where the door opens this time.
4. **The school picker** offers the declared disciplines: the unlock system, working.
5. **The first new moon over the new seat.** The castle is lit in the Gatehouse Yard, and Brannoc is at the Helm, a stranger again, with his greeting word for word. In the second reading this is Strangers (I-11), which today waits for the first sortie.
6. **The world map rises from the home.**

**Two things this needs** (both found while reading):
- **Z14.** You ruled it in on 2026-10-27, and it is still not in code: an ended reading's campus does not lead to the next reading.
- **A purse.** Later readings start with no gold and no materials. Nothing seeds them after the founding, so this needs U18.

---

## 6. The shard mirror

The request asks for missions that mirror the fragment quest line and wake the campus. The arc has three recover-and-bring-home chains, and chapter IV is a whole fragment arc in small.

| Fragment arc (built) | The fire (I) | The order (II) | The seat (IV) |
|---|---|---|---|
| Rumor (a lead) | The Register's statutes | The itinerary's first station | The Academy's estate: a ring around {home} |
| Seek ("Chart the way into...") | The walk to the hearth | The first march, the camp's sighting | The long march: the camp, the patrol, the road or the open country |
| Trial (the guardian gate) | (none) | The looters | The Keeper picket at the door |
| Recover (the sanctum claim) | A light from the hearth | The kitchen-master's order | "Set the door." |
| Placed (I-7: into the sphere, an angle plays) | The bastion lit | The Refectory relit at the founding | The campus opens, and the founding |

**What each chain wakes.** The campus opens all at once when the door is set, but each room wakes on its own beat at the founding, named for what woke it:

| Room | Woken by | Its first beat |
|---|---|---|
| The Gatehouse Yard | The fire (I): the lit bastion berths there | `campus.first_gatehouse` (new) |
| The Dormitory | The quorum (III): its members' beds | `campus.first_dormitory` (new) |
| The Refectory | The order (II): the ovens lit | Relight the Refectory's last beat (U10) |
| The Grand Hall | The door (IV): the founding at its lectern | The founding and the standing orders |
| The Armory and the Sanctum | The founding: the guild's arms and cards come home | `campus.first_armory`, `campus.first_deck` |

**What it teaches for the real thing:**
- Leads have sources, and a ring tightens to a tile as you look.
- Marches chart, camps sight, and strides halt on what they see.
- A guarded place is opened by the party; the wizard claims (A1, section A2).
- What you bring home changes the campus for good.

**Options for the recovered things (U10):**
- **M1. Fold in Relight the Refectory** (default). The order is its recover beat, and the founding feast is its last. One of the six restorations becomes the same for every save. It is the most welcoming of the six, and the other five stay for the long game.
- **M2. Arc-only items** with no restoration attached. They are cheaper to write and teach the same shape, but the founding loses its feast.
- **M3. A facet.** Rejected. Facets are deeds at real fragment zones (survey, gate, sanctum, seat, blight; `Facets.cs`). A tutorial facet would be fake, or would spend a real zone in the first hour.

---

## 7. What it teaches, and where

### 7.1 The lessons

| Lesson | Chapter | Explanation |
|---|---|---|
| The Register's minutes give the orders | I | (copy) |
| The quest log and the Next line | I | `strategic.first_quests` |
| The castle: selecting it, the furnace | II | new `interval.first_furnace` |
| March against stride; camps and sighting | II | `strategic.first_march` |
| Leads: Rumored, Sighted, Known | II, IV | the ladder's own |
| The field party's dive | II | `strategic.first_dive` |
| The first fight: deployment, the opening hand | II | T2's two explanations |
| A martial: Edge and maneuvers | II | the combat's own |
| Coming home, refueling | II | `strategic.first_return` |
| Cities, rumors, other cities' services | III | `strategic.first_city_services` |
| The hiring hall and vocations | III | new `interval.first_hire` |
| The Forces screen and loadouts | III | `strategic.first_forces` |
| Companion arcs and loyalty | IV | new `interval.first_arc` |
| Patrols on roads | IV | new `interval.first_patrol` |
| Combat objectives | IV | the fight's own |
| The door and the dock | IV | new `interval.door` |
| Restoration | V | `campus.first_landmark` |
| What lasts: the standing orders | V | new `interval.standing_orders` |
| The five rooms | V | `campus.first_ledger`, `campus.first_armory`, `campus.first_deck`, and new `campus.first_dormitory` and `campus.first_gatehouse` |
| Declarations and the first goal | V | `campus.first_declaration` |

That is eight new explanations. The rest already exist.

### 7.2 Where S5's ten steps go

| S5 step | Now |
|---|---|
| 1. The guild's ledger | The first morning |
| 2. Your forces | III |
| 3. Equip someone | III, on the Forces screen |
| 4. Your cards | The first morning |
| 5. The world map | II (you start on it) |
| 6. Sortie the castle | II: the march and the dive |
| 7. Win a fight | II |
| 8. Come home | II |
| 9. Pass time to the new moon | V: the founding is the first new moon. Pass time is taught when first met |
| 10. The quest log | I, and the first morning |

**The quest data.** `Data/Quests/standing_orders.json` has five objectives on the `tutorial:` counters:
- new: `tutorial:hearth`, `tutorial:store`, `tutorial:quorum`, `tutorial:door`, `tutorial:orders`;
- S5's, reused: `forces`, `equip`, `world`, `sortie`, `fight` and `home` tick inside the chapters;
- `ledger`, `deck` and `quests` make the first morning.

`q_first_lunation` stays for saves already walking it.

---

## 8. Play, in numbers (starting values)

| Chapter | Minutes | Fights | Marches | Dives |
|---|---|---|---|---|
| I. The Last Fire | 4 | 0 | 0 | 0 |
| II. The First Heading | 12 | 1 (looters) | 1 | 1 |
| III. A Quorum | 15 | 0 | 1 | 0 |
| IV. The Seat | 18 | 1 or 2 (the picket, and the patrol if taken) | 1 to 2 | 1 |
| V. The Founding | 8 | 0 | 0 | 0 |
| **Total** | **50 to 65** | **2 or 3** | **3 to 4** | **2** |

**The route** is placed around the home at the start of reading I:
- the bastion's road, 5 to 6 tiles before the store;
- the store, 10 to 15 tiles before the city;
- the city, 10 to 15 tiles before {home}.

**The furnace.** It starts at 8, which is eight tiles of march at 1 fuel a tile, so the store is the only way on. It is full after the store: 45, which is 40 (`OperatingRange`) plus the Bastion Errant's 5 (`CastleTypeDef`). That covers the remaining 20 to 30 tiles with a margin, and leaves the road patrol worth going around.

**The fights** (scale as the Sundering's are scaled, and tuned in play):
- the looters at the store, three brigands from the existing rosters, at 0.8;
- the road patrol, two Read-Aheads, at 0.8;
- the picket, two Read-Aheads and a Keeper of the Seal at the door, at 0.9.

---

## 9. Engine and data, by slice

### 9.1 The interval's rules (O1)

- **The calendar is held** at lunation 1, day 0, for the whole interval.
  - No order costs days: the sortie's days are not charged, a camp is made at once, and the store's resupply is immediate.
  - Pass time is off, with a reason line: "The moon will not turn until the guild is founded."
  - The world takes no turn. No day passes, so nothing that runs on days can fire, and an assert checks it.
  - At the founding the hold lifts, and reading I begins at lunation 1, day 0, exactly as a reading begins today.
  - Why not a lunation 0: `MoonIndex` is `(CurrentLunation - 1) % 8`, which is negative at lunation 0, and 88 readers of `CurrentLunation` would need checking. Holding day 0 changes only the sites that charge days.
- **The door is shut.**
  - {home}'s city view refuses entry: "The door is not set."
  - The castle cannot dock or resupply there.
  - The home's other effects (the dock refuel, threats against the home, the help card on first entry) wait for the door.
- **The castle starts on the road** (`CastleX`, `CastleY`) with the furnace at 8, and the map rises from it, not from the home.
- **The quest and the Next line.** `FirstLunation`'s Next line serves Standing Orders' steps, and the hub's clicks go to the arc's places.
- **The skip** (U17) and a debug button, "Walk the Interval Again".

### 9.2 State

| What | Where | Note |
|---|---|---|
| `IntervalState` (new struct) | `CycleState.Interval` | `Active`, the road tile, the store's place, the city's id, the field house's place, `DoorSet`. One struct; round-trip asserted before anything reads it |
| `interval_begun`, `interval_done`, `standing_orders_adopted` | Eternal flags | Strings on `MetaNarrativeFlags` |
| The chapters | The quest's `tutorial:` counters | As S5's steps are |
| `user://interval_completed.txt` | The profile | Offers the skip, like `first_lunation_completed.txt` |

That is one struct, inside the two-struct rule. The ladder's `Lead` belongs to its own slice.

### 9.3 Files

**New** (Claude's):
- `Scripts/Systems/Tutorial/Interval.cs`: the rules, the placement, the gates and the asserts.
- `Data/Quests/standing_orders.json`.
- `Data/Encounters/interval.json`: about ten panels.
- Three encounters: the looters, the patrol and the picket.
- Eight explanations in `barks.json`.

**Changed** (surgical, live files):
- `PrologueDirector.cs`: the Grand Hall's first visit; the Door amended; `FoundingDue` keyed on the door; the full skip lands at the gate with the lantern lit.
- `FoundingStage.cs`: a second staging (the hearth), the members count, the orders panel.
- `StrategicView.cs` and `WorldAtlas3D.cs`: the shut door, the rise from the castle, the date line, Pass time off.
- The sites that charge days (the sortie's return, the camp, the resupply): zero during the interval.
- The castle's first placement (`ExpeditionAnchors`).
- `HiringHallService`: Wren in the arc's city, and the stipend.
- `FirstLunation.cs`: its Next line serves the arc.
- `chronicle_part_one.json`: the new-reading minute and `strangers_line`.
- `barks.json`: the unmaking's note.
- `CampusExpeditionPanel.cs`: the picker's words.
- `StrategicView.cs`: the Conjunction's line.

### 9.4 Verify first

1. **Every site that advances the calendar or charges days**, so that the hold is whole. There are 10 readers of `AbsoluteDay`; the writers are the ones to find.
2. **Every reader of `IsGuildHome`** (10 sites in 6 files) and `WorldAtlas3D.EnterCityView`, so that the door is shut everywhere.
3. **What the hub does when the castle starts away from home** on reading I's first strategic load.
4. **Which force fights a field dive today.** `EncounterRouter` keeps the wizard's health between fights, and `ChronicleScheduler` has the primary field party stand in for A1's Wizard's Party.
5. **That a city's hiring hall opens during the interval.** Its stock refreshes per lunation, and the interval has one.
6. **That the Grand Hall stage builds a second staging** without the founding's name and Roll beats.
7. **That a companion arc's stage can be raised on the road** at a scripted camp (`CompanionArcTracker.GetStageEncounterId`).

---

## 10. Canon this adds or changes

1. **The interval.** The weeks between the Sundering and the first new moon (R6) are lived once, before every reading.
2. **The fire and the helmsman.** The walking hall waited for the class at the start of the summer road, with its helmsman. The splinter stopped its hearth. Only the Grand Hall's fire would light it.
3. **The statutes.** A founding needs a fire, a quorum, a doorway and standing orders. The Register will not minute one with a member present alone.
4. **The doorway.** A door is hung in a doorway the guild holds. The first was the Academy's field house at {home}. In every later reading the door opens in a new one (frame section 5's re-siting, given a rule).
5. **The founding moves** from a minute after the walk-out to the end of the interval, with "Members present: {members}".
6. **The standing orders** are the permanent layer's name in the fiction, and sessional business is the timeline layer's.
7. **Brannoc's greeting** is first said at the gate, in the interval. `strangers_line` changes "on the first morning of the first reading" to "the morning the hearth took".
8. **The Refectory** (if U10): relit at the founding. The feast that was never served is the guild's first meal.
9. **Legible** plays as the bastion first leaves the gate, not on the first sortie.

---

## 11. Risks, and found while reading

### 11.1 Risks

1. **Time to agency** (section 0). Mitigated by real play from the first march, the skip, and replacing S5 rather than adding to it.
2. **The hold misses a site that charges days.** A timer would then never expire (the castle busy for good), or the world would turn in the interval. Mitigated by one gate in the day-advance path, and an assert that the interval never passes a day.
3. **Placement fails in some world:** no city in reach, or the store over water. Fallbacks: the nearest city at any distance with a fuller furnace, and the store made at a road tile if no cache fits. The placement logs its distances.
4. **Softlocks.**
   - An empty furnace. On the map a march with too little fuel is refused (`CastleMarch`); the Hull cost of pushing on exists only inside a sortie. So the store sits inside the starting furnace, the party can always reach it on foot from any camp, and clearing it fills the furnace wherever the castle stands.
   - A lost fight: U16.
   - Wren dismissed before the founding: the arc keeps the quorum's members until the founding.
   - Wandering off: the Next line always points back.
5. **Canon load:** two new rules, and the founding moved.
6. **Veterans and second guilds:** the skip.
7. **Older saves.** Saves past the founding never see the arc, as with D118.
8. **Content:** about ten panels, eight explanations, three encounters and one quest. The copy pass grows.
9. **A1 is not built.** The arc says "the wizard's party"; until A1, the primary field party stands in.

### 11.2 Found while reading (read, not run)

1. **Later readings start with no gold and no materials** (moderate to high confidence). The founding sets 200 gold plus the scenario's adjustment, and 150 materials (`SaveManager.NewGame`, `NewGameScreen`). Nothing seeds them again: not `BeginNewCycle`, not `BeginNextCycle`, not `CycleInitializer`. See U18.
2. **Z14 is still not in code.** An ended reading's campus does not lead to the next reading.
3. **The unmaking's note** says "The kingdoms, companions and fragments start fresh." Collected fragments are kept (shard spec 6a, the new-reading minute, the code), so it misleads.
4. **The school picker** says "Kassian weaves the world anew. Choose the school of this cycle." Both halves break canon (3.4, 10.1).
5. **The six school companions other than Wren and Elara** start unavailable, each behind a designed unlock (a united Arcanist, Favored standing at a court, a signed deal, three honored dead, a finished building, a rescue). This is why the quorum's caster is Wren (U8).

---

## 12. Rulings (all accepted at their defaults, 2026-10-31)

| # | Question | Default, now ruled |
|---|---|---|
| U1 | "The campus" the expedition finds: the guild's seat (the settlement whose doorway the door hangs in), with the rule that a door needs a doorway the guild holds? | **Yes.** The alternative amends canon so that the campus is a place in the running world. |
| U2 | "Guild administrator": the head of the guild at the lectern, with A1 standing (the wizard leads the field)? | **Yes.** The other reading reverses A1. |
| U3 | Where the arc sits: A (the interval), B (the first lunation, told as a story) or C (reading zero)? | **A.** |
| U4 | The interval's calendar: held at lunation 1, day 0, with no days charged, no world turn and Pass time off? | **Yes.** |
| U5 | The campus shut until the door is set? | **Yes.** |
| U6 | The founding moved to the arc's end (S4's scene reused, members present counted)? | **Yes.** |
| U7 | The fire and the helmsman: the bastion lit from the Grand Hall's hearth, Brannoc on its step, his greeting first said at the gate? | **Yes.** |
| U8 | The quorum's caster: Wren for every guild? The alternative is your stated intention's companion, made available for reading I, which puts the first declaration in reach at the founding. But it makes the intention grant something, which R7b forbids ("gates, grants and costs nothing"), and it bypasses six designed unlocks. | **Wren.** |
| U9 | The first hire paid by the Academy's stipend, and the store's coin free for a second? | **Yes.** |
| U10 | M1: fold Relight the Refectory into the arc (the order from the store, the feast at the founding)? | **Yes.** |
| U11 | The field house's guardian: a Keeper picket, fought, in v1. "Show the deed" (a negotiation path, as the matrix's Sanctioned delve) waits for later. | **Yes.** |
| U12 | The road patrol in chapter IV: avoidable by marching around, with Borrowed Words if fought? | **Yes.** |
| U13 | Five standing orders, called "standing orders" and "sessional business", adopted at the founding? | **Yes.** |
| U14 | The explainer everywhere: the new-reading minute recites the orders, and the unmaking's note, the picker and the Conjunction line are reworded (fixing 11.2 items 3 and 4)? | **Yes.** |
| U15 | The First Lunation retired as its own quest, its machinery running Standing Orders, and its hub steps made the first morning? | **Yes.** |
| U16 | A lost fight in the interval: the party comes back to the castle hurt, nothing is unmade, and the place can be tried again? | **Yes.** |
| U17 | The skip, offered at the gate once the interval has been finished on this computer, landing at the arc's end state? | **Yes.** |
| U18 | Seed each reading's purse from the founding scenario (11.2 item 1), as its own small pass? | **Yes.** |
| U19 | Build order: Z14 and the ladder's next slice (leads and camp sighting) first, then O1 to O6, without waiting for A1? | **Yes.** |

**Still open from before:** Y1 to Y3 (S5's Next line; Y2 and Y3 are answered by U15); J4 and J6; SD4 and SD5; S6 (inside C6); W5 and W6; T3, T4, H1; C6, A1, RevealPois; the knowledge ladder's K1, S1, R1, C1, F1 and W1; the copy pass; the `TerrainNoiseAmplitude` cleanup.

---

## 13. Sources

**Project docs:**
- `docs/sundering_long_second_founding_v1.md` (sections 6, 7, 16, 18)
- `docs/canon_sheet_v1.md` (2, 3.3, 3.4, 5, 8.1, 9, 10)
- `docs/prologue_script_v1.md` (P5, P6)
- `docs/main_story_outline_v1.md` (P5, P6, I-1 to I-11)
- `docs/chronicle_part_one_v1.md` (I-10, I-11, the new-reading minute, `strangers_line`)
- `docs/knowledge_ladder_spec_v1.md` (3, 4, 7) and `claude/exploration_information_gap_2026-10-30.md`
- `claude/progression_persistence_model_v1.md` (2, 4, 5)
- `docs/shard_acquisition_spec_v1.md` (1 to 3)
- `docs/quest_system_narrative_spec_v1.md` (2, 3)
- `docs/field_party_addendum_a1_wizard_leads.md`, and `docs/mobile_fortress_expedition_spec_v1.md` (the furnace)

**Code and data at `fb7e96e`:**
- `CompanionRoster.cs` (`EnsureStartingDriver`), `CycleInitializer.cs`, `SaveManager.cs` (`NewGame`, `BeginNewCycle`)
- `CycleState.cs` (the castle's fields), `GuildSaveData.cs` (`CastleModules`), `EternalLedger.cs`, `CalendarState.cs`
- `DeclarationService.cs`, `SchoolMasteryService.cs`, `ProgressionSweep.cs`, `CompanionArcTracker.cs`
- `HiringHallService.cs`, `BuildingDatabase.cs`, `FirstLunation.cs`, `ChronicleScheduler.cs` (`DoorRegion`, `CarriesWizard`)
- `CampusExpeditionPanel.cs`
- `Data/Companions/` (Brannoc, Wren and the school companions, with their arcs)
- `Data/Quests/campus_restoration.json`, `Data/Quests/first_lunation.json`, `Data/Register/barks.json`, `Data/World/start_scenarios.json`, `Data/Buildings/`

**On the refund window:**
- [Steam Is Now Offering Refunds On Games For Any Reason (Game Informer, 2015)](https://www.gameinformer.com/b/news/archive/2015/06/02/steam-is-now-offering-refunds-on-games-for-any-reason.aspx)
- [Steam has changed its policy for issuing refunds (Tom's Guide)](https://www.tomsguide.com/gaming/steam-has-changed-its-policy-for-issuing-refunds-heres-what-you-should-know-before-playing-an-early-access-game)
