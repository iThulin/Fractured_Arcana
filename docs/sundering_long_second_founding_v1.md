# The Sundering, the Long Second and the founding (design v1)

**Status, 2026-10-28:** ruled; **S1 to S4 are built and played** (sections 12 to 16), with S4a, the Sundering's whole floor kept. **The debug unlock** (section 17) and **S5, the first lunation** (section 18) are built, to be played. You accepted every default in section 11 (Z1 to Z16) on 2026-10-27. S1 built and played clean on your machine (your commit `0914e48`), about 8 to 10 minutes from start to finish. S2 (the freeze, the Long Second and the Margin in the hall, the walk out, the tableau) built and played clean on its first build (your log of 2026-10-27, 23:38). S2b answers that play: slower watched phases, the hold shown every time it catches a blow, the Provost's clauses in a speech bubble, four breaches blown through the walls, and stray spells across the hall all fight. S3 builds the frozen hall you go back into, on every visit, until the Fracture. S2b and S3 played clean together (your log, sent 2026-10-28, 11:05). S4 founds the guild in the Grand Hall, between the Anchorhold and the Door, and played clean with the hall seen again keeping the fight's floor (your log, sent 2026-10-28). S5 teaches the strategic layer from the founding on, and S6 waits on C6. The design builds on `docs/prologue_script_v1.md` (P3 to P6), `docs/canon_sheet_v1.md`, `docs/ceremony_hall_map_v1.md`, `docs/convergence_finale_spec_v1.md` and `docs/chronicle_finale_v1.md`. Code facts were read from the working tree (`ea27628` plus the uncommitted passes of 2026-10-27).

**Asked:**

> "ok. Now lets work on the invasion portion of the fight. The original intent is that this invasion is fought by all members of the archmages, but no matter how hard they try the fight is an inevitable loss. The timer is the only thing that "saves the day" in that once the round timer ends the fight ends and the long second takes effect freezing everyone in the fight. This is the setup for the begining of the finale after the player plays through a year. The first fight to kick off the finale is the forced return to this combat, which will resume, this time with the player having made advances, gathered, allies, ect. This battle should be explosive and brutal, all archmages, players, allies, invaders sening out their most powerful spells trying to devastate one another. The invaders get the advantage for surprising the party. The scene should be one of pure violence and chaos as the examination hall almost instantly becomes a battle ground. The goal of the player is just to survive, and this is the one time in which i think a bit of deus ex machina to keep a wounded player alive is acceptabel. My rationale for this is that the spell that is determining their class and position is still being cast so there is some sort of magicla energy preventing the player from dying before the spell is realized. The final casting of the spell by the proctor ends the fight and freezes the hall. WE then need to create a transition scene out of the invasion fight that is still frozen around the player. Any time you return to the hall the exact fight scene that was playing out at the moment of ending the fight shoudl be visible until the final fight. There also needs to be some sort of transition into the player being the founder of the guild, getting their moving castle, and being placed in a place of power to give commands and essentially play the rest of the game. There also needs to be a tutorial for how the city works, how to send out expeditions and all of the other aspects of the game."

**The reading taken** (each is a ruling in section 11):
- **"The proctor"** is read as the **Provost**, Wenna Aldric. The spell "determining their class and position" is the conferral, and canon has her speaking it. The Long Second is the Erratum's anchor, fastened to the instant of the naming, and it closes "an instant before the discipline is spoken". So the sentence itself is the timer (Z1).
- **"All members of the archmages"** are the ones in the hall: the four loyal archmagi of the five who can be the traitor, plus the Examiner. Kassian is on the ridge, Hess left by the side door, the traitor has their palm on the sphere, and Wenna is speaking (Z2).
- **"The forced return"** is the Fracture: the finale's phase 2, at the Convergence, when every seat is answered (canon R-F2). The resumed fight there is this frozen one (section 8).

---

## 0. Summary

**The strongest case against this** (moderate to high confidence): a fight the player can neither win nor lose has one real risk. It can play as a long cutscene with a turn structure.
- Every round, ten or more Keepers, four archmagi, the Examiner and the class each act with an animation, and the player's own turn is a small part of the round.
- If a round takes a minute to watch, five rounds are five minutes of the game playing itself, at the exact moment it should hook the player.
- "Explosive" is mostly spectacle: volleys, projectiles, bursts, a hall coming apart. That is the most expensive thing to build, and the least proven part of this engine. There is no allied AI today (only constructs act on their own), and the board is 13 by 5.

**The answer:**
1. **Give the fight a stake that survives the hold.** Every Keeper still standing at the freeze is still standing, frozen, a year later, and moves again at the Fracture. The candidate cannot fall, so the question the Sundering asks is how much of the hall you take back before the sentence ends. The finale answers it.
2. **Keep the board for the player.** Canon puts every named figure off the floor at the instant: the archmagi at their chairs on the dais, the traitor at the sphere, the Provost at the lectern, the candidate on their mark, the Examiner at the foot of the dais. So the faculty and the class fight from the dais and the tiers as volleys, and the floor is the candidate against the Keepers. That makes the frozen floor free to be wherever the fight left it, while every canon image holds (section 1).
3. **Make each side one beat.** The faculty and the class each resolve as one volley a round, the Keepers' counter-volleys are scripted, and the presenter runs fast for this fight. The timer is short and visible: five clauses of the sentence, written out in the Provost's hand as they are spoken. The camera opens on the dais with the invasion behind you, then frames the hall from the side so the dais and the doors are both in view (2.7).
4. **Make the hold safe and brutal at once.** The candidate is held at 1 health by the unfinished sentence, so the player can spend the folio recklessly and still take every hit.

**Confidence:**
- High on canon fit, with the dais staging.
- Moderate on the engine plan. The volley phase, the enemies-first opening, the freeze and the walk-out are new. The hall stage (section 5) is the riskiest piece.
- Low on pace and feel until it is played.

**Cost:** six slices, each ending runnable. About 8 to 12 sessions in all.

| Slice | What | Sessions | Waits on |
|---|---|---|---|
| S1 | The Sundering, rebuilt (section 2) | 2 to 3 | nothing |
| S2 | The freeze, the walk-out, the tableau saved (sections 3, 4) | 1 to 2 | S1 |
| S3 | The hall, revisited: the frozen fight visible on every visit (section 5) | 1 to 2 | S2 |
| S4 | The founding: the guild, the bastion, the lectern (section 6) | 1 | S3's stage |
| S5 | The first lunation: the strategic tutorial (section 7) | 2 to 3 | S4 |
| S6 | The Fracture, resumed from the tableau (section 8) | 1, inside C6 | C6 (finale I2) |

---

## 1. Where canon stands, and what this changes

**Already built or written** (the prologue script, P3 to P6):
- **`prologue_sundering_open`:** the wards break from inside, the Keepers come through the east doors, the traitor stands and speaks, and the Provost does not stop speaking. Choice: "Put yourself between them and the Provost."
- **The fight** (`prologue_sundering`): protect the Provost (`provost_wenna`, a ward) for 3 rounds, alone, with the folio you sat. 4 Keepers, then waves at rounds 2 and 3. The Register is silent.
- **`prologue_sundering_cast`:** the last clause, the traitor's spell, "You are standing in front of her."
- **`prologue_long_second`:** the freeze and the Erratum's speech. **`prologue_the_margin`:** you take the Register.
- **P5, in the city view:** `prologue_anchorhold` (the frozen campus), then `prologue_the_door` (the gate, the Bastion Errant, "The candidate is, procedurally, the door").
- **P6** on the first sortie: `prologue_legible`.

**The frozen instant canon fixes** (canon 3.3 and 8.1, the Long Second panel):

| Who or what | Where it froze |
|---|---|
| The traitor | Mid-stride on the dais, one palm on the sphere |
| The spell | An arm's length from your chest, pointing past you at the lectern |
| The Provost | At the lectern, her mouth open on the next word |
| The Examiner | At the foot of the dais, mid-nod, and the nod is for you |
| The sphere | Mid-break, its six shards a finger's width apart |
| Two chairs | Empty: the Astrologer's and the Witness's (T9-7). See the note below on a third. |
| Your folio | At knee height, pages fanned |
| The Keepers | Mid-step, every one of them |

**The hall set already places all of this off the floor** (`HallSet.cs`): the dais is a stepped hexagon at the west end with the sphere at its center and seven chairs in a ring, the lectern stands at the foot of the dais, and "the candidate's mark" lies between the two. The floor (the board) is east of them, and the east doors are the Keepers'.

**A third empty chair** (found while checking the staging, moderate to high confidence that it is a real gap). The seven chairs are the six archmagi's and the Astrologer's (ceremony hall D10, from T9-7). The traitor is one of the six, and at the instant they are mid-stride at the sphere, out of their chair. So the frozen dais has three empty chairs, not two: the Astrologer's, the Witness's and the traitor's. Hess's hour inside says "two chairs stand empty". The stage would show three, and the copy pass would amend her line so it stays true: two were left before the wards broke (Z16).

**What this design changes:**

| Today | Proposed |
|---|---|
| Protect the Provost for 3 rounds | Survive the sentence: 5 clauses, one a round (Z3) |
| You alone against the Keepers | The archmagi and the class fight beside you, from the dais and the tiers (Z2) |
| The Keepers come in on your first turn | They strike first: the opening is theirs (Z4) |
| You can fall (a loss still routes on) | The sentence holds you at 1 health until it ends (Z5) |
| The cast and the freeze are two panels | The climax and the freeze happen in the fight (S1, S2) |
| The Long Second and the Margin are panels | They play in the frozen hall, and you walk out through it (S2) |
| The frozen hall is a hex on the campus and panels | The hall shows the frozen fight every visit, until the Fracture (S3) |
| The guild exists from the founding screen | You found it in the story, in the Grand Hall (S4) |
| No strategic tutorial | The first lunation teaches the strategic layer (S5) |
| The Fracture's Keepers are a fresh roster | They are the ones still standing when the hall froze (S6) |

**Canon this amends** (section 10): R25 ("the Sundering is a fight to protect her") becomes a fight to survive the sentence. You still end it in front of her, and you still know the spell was hers.

---

## 2. S1: the Sundering, rebuilt

### 2.1 The staging

**On the floor (the board, 13 by 5):** you, with the folio you sat, and everything you summon or build. The Keepers come in through the east doors, at the far end of the floor. The recipe already puts you at the west end (`ceremony_hall_sundering`, anchors 0.25 and 0.75), between them and the dais, which is where "Put yourself between them and the Provost" leaves you.

**Off the floor (set figures, not units):**

| Figure | Where | What it does in the fight |
|---|---|---|
| The four loyal archmagi | At their chairs on the dais | One great spell each, every round, until spent (2.4) |
| The Examiner | At the foot of the dais | One precise bolt a round |
| The class (26) | Along the north and south walls, on the tiers | One scattered volley a round, weak |
| The Provost | At the lectern | Speaks the sentence: the timer (2.2) |
| The traitor | At the sphere, mid-stride, one palm on the glass | Draws one spell at the Provost for the whole fight (2.5) |
| Your mark | Between the lectern and the dais | Empty until the climax (2.6) |

**Why off the floor** (moderate to high confidence): every canon image of the instant is off the board already, so putting the people there keeps all of them true at the freeze, whatever the fight did. It also means no archmage can die on the floor, which canon forbids: every seat survives the afternoon.

**What it costs:** the Keepers cannot walk up and hit an archmagus, and you cannot shield one. Their counter-volleys at the dais are scripted instead (2.4). The alternative is the faculty as allied units on the floor, which needs a full allied planner and empties the dais at the freeze, where canon has the faculty in their chairs (Z2).

### 2.2 The timer is the sentence

**The objective:** "Survive the sentence". The banner shows the sentence so far, one clause added at each round boundary, so the timer is the thing being cast. The objective carries only the label (a survive objective with no rounds, as the checklist fights now have); the five clauses are the Sundering's own timer, so no plain "You held for 5 rounds" victory ever fires.

(This doc says "timer", never "clock": canon gives clocks to Kassian, and the Long Second is stillness imagery only, canon 3.3.)

| Round | The Provost has said |
|---|---|
| 1 | "...and by the hand of this Register," |
| 2 | "...and by the hand of this Register, the Aldric Academy" |
| 3 | "... the Aldric Academy names {wizard_name}" |
| 4 | "... names {wizard_name} into the discipline" |
| 5 | "... into the discipline of" |

- These are the words of the existing `prologue_sundering_cast` panel, split in five. Nothing new is said. The canonical line stops on "of".
- **No early ending.** The fight ignores an empty board (`endsOnSentence`), and it cannot end on your fall (the hold). It ends when the fifth clause does.

### 2.3 The opening is theirs

- **The wards break from inside**, the east doors open, and the Keepers act first: an enemy phase before your first turn, with no telegraph. That is the surprise.
- **The log:** "The wards break from inside. The Keepers do not wait for you to turn around."
- **Engine:** a script flag `enemiesOpen`. After deployment (auto-confirmed, as every scripted fight but the practical), the fight runs an enemy phase before `StartPlayerTurn`, on the intents planned at spawn. The opening counts as neither a clause nor a round: the enemy turn's tail normally advances the round and spawns that round's wave, so the opening takes a path that skips both.

### 2.4 The faculty, the class and the Keepers

**The volley phase** (new, after the construct phase, before the enemy turn). Each figure not yet spent casts once, through the presenter (a projectile from the dais or the tiers to a tile, a burst, the damage numbers), at the target its spell names.

| Who | Their spell in the Sundering (starting values) |
|---|---|
| Aurel Pendry (Arcanist) | **The Corrected Text:** the Keeper with the worst intent takes 6, and its next action is struck from the minutes (a negate) |
| Joren Kall (Elementalist) | **The First Argument:** storm over a cluster, radius 1: 6 to each Keeper, the tiles imbued with Storm |
| Cael Morn (Enchanter) | **Terms:** the two Keepers nearest you are Named for 2 turns: 6 if they move |
| Ondria Vell (Necromancer) | **Last Orders:** one Keeper that fell this round rises where it fell as a spirit on your side, and her spirits strike |
| Bram Korro (Tinker) | **Write That Down:** once, a turret off the apparatus lands on the floor as your construct, and after that 6 to the nearest Keeper |
| The Examiner | **The Examiner's mark:** an unerring bolt, 8, at the Keeper nearest you |
| The class | **What they sat this morning:** four bolts of 3 at random Keepers |

- **Whichever archmagus is the traitor casts nothing:** they are the one at the sphere.
- **The Keepers' counter-volleys** hit the tiers and the dais, scripted, one a round from round 2:
  - at the class: "From the east doors the Keepers read one spell together, at the tiers. The class goes down behind the benches. Not fallen. Spent."
  - at an archmagus: "From the east doors the Keepers read one spell together, at the dais. {archmage} goes down on one knee. Not fallen. Spent."
- **A spent figure** stops casting and sinks to one knee (the rig lowered and tilted; art later). One goes at each round boundary, so four in all, in a fixed order that never spends the Examiner: the class first, then the loyal archmagi in the order Bram, Joren, Ondria, Cael, Aurel, skipping the traitor. By the last clause one archmagus and the Examiner are still casting, and you are nearly alone. That is the inevitable loss made visible. Aurel is last on purpose: his annotation is what turns the spell aside at the Fracture (F-3).
- **The Keepers on the floor** play their own intents, as now, at you and at your summons. Waves come through the east doors every round, more each round, and the last ones bring the Foregone Conclusion:

| Boundary | Wave (starting values) | Announce |
|---|---|---|
| Opening | 2 Read-Ahead, 2 Keeper of the Unmaking, 1 Keeper of the Seal | (the opening log line) |
| Round 2 | 2 Read-Ahead, 1 Keeper of the Unmaking, 1 Keeper of the Seal | "The east doors give. The faculty are falling back." (existing) |
| Round 3 | 2 Keeper of the Seal, 1 Read-Ahead, 1 Foregone Conclusion | "They do not hurry. They were always going to arrive now." (existing) |
| Round 4 | 2 Read-Ahead, 2 Keeper of the Unmaking | "The doors are off their hinges now. More come through." |
| Round 5 | 2 Keeper of the Seal, 1 Foregone Conclusion | "The last of them walk in as if they were expected." |

- **Keeper of the Unmaking** (`hunt_ward`) has no ward to hunt here, so it plays `melee_advance`, as its planner already does with no ward standing.
- **Keeper of the Seal** (`hold_until_near`, `bulwark`) holds by the doors until someone comes near, so the Seals stack up at the east end as a wall. The Foregone Conclusion's death puts one more Seal in the gap (its `deathburst`).
- **A floor minimum:** at each boundary, if fewer than three Keepers stand, that round's wave adds the difference. The volleys above at full strength deal about 45 to 60 a round: Aurel's 6, Joren's 18 on a cluster of three, the Examiner's 8 and the class's 12 make 44, Bram adds 6 from round 2, and Cael's Names up to 12. The Keepers have 18 to 34 health before the fight's 0.85 scale. With your own spells on top, the opening five could all fall in round 1 without this.

### 2.5 The traitor's spell

- From the opening, a line runs from the traitor's hand at the sphere to the lectern, with the tooltip: "{traitor_short} has one palm on the sphere and the other hand drawn back toward the lectern. It lands when the sentence does."
- It is not a unit: nothing on the floor can reach it, and nothing should.
- **Engine:** an aim line from a world point (the existing aim-line code draws unit to tile; this needs a point-to-point variant).

### 2.6 The hold, and the climax

**The hold** ("Being Written"):
- **How it works:** a unit field, `HeldBySentence`, read beside `immortal` in `Unit.ComputeMitigation`, which live damage and the drag preview share (R22), so lethal damage leaves you at 1. Its save logs "The sentence holds you." where `immortal`'s logs its own line. It is a field and not a status for the wards' reason: nothing can strip it, neither a Keeper nor your own cleanse. Its chip is raised from the field, as the wards' chip is.
- **Its chip:** "The sentence naming you is not finished. Until it is, lethal damage leaves you at 1 health."
- **When it saves you:** the ink of the half-written line flares around you and the log says "The sentence holds you." The flare and the line come once a round at most; the hold itself never lapses.
- **The Provost is held the same way.** She is off the floor, so only scripted damage could reach her, and none does.

**The climax** (at the fifth clause's end, after that round's enemy phase):
1. **"Step forward and be written."** The candidate is drawn off the floor onto their mark, between the lectern and the dais. It is the hold's last act, and the move canon needs: "You are standing in front of her."
2. The traitor's hand comes up, and the spell leaves it, down the line it has been drawn on all fight.
3. An arm's length from your chest, everything stops (S2).

**Its text** is the existing `prologue_sundering_cast` body, shown in the scene as the caption over the climax. The panel stays in the data as the resume fallback (3.4).

### 2.7 Spectacle and pace

**The camera** (Z15, which also answers H10; moderate confidence until it is seen):
- **What you asked for before:** after pass 3 you turned the morning's floor so the candidate faces the archmagi, to "help with the surprise element of the invasion happening behind you" (ceremony hall ruling 6). The Sundering kept the old facing (D21): the camera looks from your zone to the enemy's (`controller.FaceToward(playerCenter, enemyCenter)`), so it looks at the open doors. H10, whether to turn it, is still open.
- **Either fixed facing loses half the fight.** Facing the doors puts the dais behind the camera, so the faculty's volleys, the counter-volleys and the traitor's line all happen out of frame. Facing the dais puts the Keepers behind it for the whole fight.
- **Proposed: three framings.**
  1. **The opening:** the morning's view, on the dais and the lectern, with the doors behind you. The Keepers' opening lands from behind, out of frame. That is the surprise you asked for.
  2. **The fight:** at your first turn the camera swings to the side, over the south tiers looking north. The dais is at the left of the screen, the doors at the right, and the 13 by 5 board runs across a wide screen. The south wall group cuts away as it does for any camera, and the north wall and its gallery are the backdrop. You can still turn the camera, as in any fight.
  3. **The climax:** the camera closes on the dais and your mark for the spell and the freeze.
- **Engine:** `FaceToward` with authored points instead of the two zone centers, and a tween between framings.

**The hall comes apart.** Each round boundary is one moment: the Provost adds a clause, the counter-volley spends a figure, the hall breaks somewhere, and the wave comes through the doors.

| Boundary | The Provost adds | Spent | The hall |
|---|---|---|---|
| The opening | (the first clause) | none | The crack of the broken wards runs up the east wall, and the doors open. |
| 1 to 2 | "the Aldric Academy" | the class | A bench block on the south tiers breaks, and the window above it blows in. Its shaft of light fills with dust. |
| 2 to 3 | "names {wizard_name}" | the first archmagus in the order | A lamp-stand on the north walk goes over, and its light rolls along the stone. |
| 3 to 4 | "into the discipline" | the second | A stretch of the gallery's parapet comes down onto the walk. |
| 4 to 5 | "of" | the third | The great west window behind the sphere cracks across. |

- **The set pieces exist, batched:** `HallSet` already builds the tiers' bench blocks, the windows, the lamp-stands, the gallery and the west window (`docs/ceremony_hall_map_v1.md`, section 2, "Layout"), but it draws each group's pieces as one MultiMesh per primitive and paint. So each of the five pieces that breaks is built into a small group of its own, and its beat hides, tilts or swaps that group, with a burst at the point.
- **The frozen hall shows all five,** since all five have happened by the freeze. The tableau stores none of them.
- **The dust** in the broken south window is the dust canon stops in the window light at the freeze.

**Pace:**
- **The presenter runs at 2x for this fight** (`CombatPresenter.SpeedScale`; Skip is 6x), and each volley is one beat.
- **The timer is five rounds,** not more.
- **Starting values only.** The numbers above are first guesses, tuned in play. The one firm rule: the floor must never empty before the fifth clause (the floor minimum, 2.4).

### 2.8 Data and code (S1)

**Data:**
- `prologue_fights.json`, `prologue_sundering`:
  - the objective "survive" with no rounds (the label only), and the five clauses in the script
  - the opening roster and the five waves
  - script flags: `enemiesOpen`, `endsOnSentence`, `volleys` (the faculty and the class), `hold` (the wizard is held by the sentence), `hallCamera` (the three framings)
  - the provost stays as a set figure, not a ward
- Seven volley entries in a new `Data/Encounters/sundering_volleys.json`: the five archmagi of the traitor pool (the traitor's is skipped at run time), the Examiner and the class. Each has its spell, its target rule, its place in the spend order and its log lines.
- `prologue.json`: `prologue_sundering_open`'s choice keeps its words; the cast panel stays as the fallback.
- `barks.json`: nothing. The Register is silent in the Sundering (P-5).

**Code:**
- **`CombatManager.Sundering.cs`** (new partial, Claude-authored): the timer, the volley phase, the counter-volleys, the set beats, the floor minimum, the climax, `endsOnSentence`, `enemiesOpen`, the hold, the three camera framings, and the staging of the set figures.
- **Hooks in live files:**
  - `CombatManager.cs`: the volley phase after `RunConstructPhase`; the clause at the round boundary; `CheckCombatEnd` ignores an empty board when `endsOnSentence`; the enemies-first opening; the camera branch beside `FaceToward`
  - `Unit.cs`: `HeldBySentence`, read beside `immortal` in `ComputeMitigation`, and its log line
  - `HallSet.cs`: the five breakable pieces in groups of their own, and a call that breaks one
  - `StatusCatalog.cs`: the chip, raised from the field the way the wards' chip (`apparatus_ward`) is
  - `PrologueDirector.cs`: the new script fields; the four archmagi are this save's pool of five minus the traitor
  - `AimLines`: a point-to-point line
- **Set figures:** the hall is "empty of figures for now" (your ceremony hall ruling 3), and H4 put the figures "later, with the finale's hall work". S1 brings that forward: it needs figures on the dais, the tiers and the lectern. The strategic map's figures already use the shared rig (`CompanionFigure`). First pass: that rig, tinted by school, standing. Art later.

---

## 3. S2: the freeze and the walk-out

### 3.1 The freeze

- **At the spell's arm's length,** a new phase, `Frozen`: no turns, no AI, no input but yours.
- **Everything else stops where it is:** every unit's processing and animation, every projectile and burst still in the presenter's queue, the dust motes, and the bell's held note.
- **The traitor's spell** is the one projectile that must be mid-flight, so the climax launches it and the freeze catches it.
- **The sphere** separates its six shards a finger's width (a set state), and **the folio** drops from your arm and stops at knee height (a prop at your mark).
- **The tableau is saved here,** at the instant (section 4).

### 3.2 The Long Second and the Margin, in the hall

- The Erratum's speech (`prologue_long_second`) shows as the scene's caption panel over the frozen hall, with its two choices. Then the Margin (`prologue_the_margin`): "Only one other thing in the hall is moving", and you take the Register from the lectern beside you.
- Both set their flags as before (`prologue_long_second_seen`, `prologue_register_taken`), and `prologue_sundering_done` is set at the freeze.

### 3.3 Walking out

- You step down from your mark onto the floor. Nothing else in the hall can move; you can.
- **Movement:** free, with no AP, around the frozen Keepers (they block, as units do).
- **Hover anything** for one line: a Keeper "stopped mid-step"; a memorial; a burst caught open like a flower.
- **The east doors** are the way out: reaching the doors' tiles ends the scene and returns to the city view for P5 (`prologue_anchorhold`), unchanged.
- **Engine:** the `Frozen` phase in `CombatManager.Sundering.cs`; a narrative panel host in the combat scene (today only the city, the campus, the expedition and the prologue screen host `NarrativeEncounterPanel`); the doors as exit tiles.

### 3.4 Resuming

Combat is never saved mid-fight. A save closed during the walk-out resumes, after the last set flag, at the existing panels:
- after the freeze: `prologue_long_second`
- after the Erratum: `prologue_the_margin`
- after the Register: P5

The tableau is already on the ledger, because it is saved at the freeze.

---

## 4. The tableau (save data)

**Where:** the Eternal ledger. It is inside the Long Second, so it survives every unmaking, and a save captures it once, at its one Sundering.

**Two structs** (the house limit):

```csharp
public sealed class LongSecondTableau
{
    public bool Captured;
    public string MapRecipe = "";        // ceremony_hall_sundering
    public int Clause;                   // 5
    public string TraitorId = "";        // the pinned co-conspirator
    public List<string> SpentFaculty = new();  // archmage ids spent at the freeze, in order
    public List<TableauFigure> Figures = new();
    public List<string> Tiles = new();   // "q,r|element|reaction|growth|memorial|glyph", only tiles with any
}

public sealed class TableauFigure
{
    public string UnitId = "";           // DefinitionId
    public int Team;
    public string Kind = "";             // keeper, summon, construct, spirit
    public int Q, R;
    public float Facing;                 // radians
    public int Health, MaxHealth;        // the Fracture resumes them as they were
    public string Statuses = "";         // "rooted:1;named:2"
}
```

- **What is not stored:** the canon figures (the archmagi, the traitor, the Provost, the Examiner, the class, the spell, the folio) and the hall's five breaks. They are where canon and the fight's fixed beats put them on every visit, so the stage places them from the traitor id and the spent list alone.
- **The spent list is stored, though it could be derived** (the order is fixed and all four counter-volleys always land): a later retune of the order must not change a hall the player has already seen.
- **The candidate is not a figure:** you walked out. Your mark is empty, and the spell hangs where your chest was.
- **Round trip:** an assert writes a tableau, reloads it and compares field by field before this ships (the save-adjacent rule).
- **A skipped prologue** (P-2's full skip) has no fight, so the director writes the default tableau from `Data/Encounters/sundering_default_tableau.json`: an authored mid-fight floor, the same for every skip.

---

## 5. S3: the hall, revisited

**What the request needs:** "Any time you return to the hall the exact fight scene that was playing out at the moment of ending the fight should be visible until the final fight."

**Today** the Ceremony Hall is a landmark hex on the campus grid (`CampusLandmarkData`, `ChronicleHall`). A click raises `on_hall` and shows a chronicle panel: an angle, a report, the hall at rest.

**Proposed:** the click goes into **the hall stage**, a 3D scene of the frozen ceremony hall, with the hall's chronicle panel over it.
- **The stage builds** the ceremony hall from the tableau's recipe, places every tableau figure frozen on its tile with its tile states, and places the canon figures: the traitor at the sphere, the four archmagi at their chairs (the three spent ones down on one knee), the Provost at the lectern, the Examiner mid-nod, the class along the walls (down behind the benches), the spell an arm's length from your empty mark, the folio at knee height. The hall shows its five breaks.
- **The camera** is a slow, bounded orbit you can turn. "Leave" returns to the city.
- **The hall's beats are unchanged.** A fragment brought home still goes back into the breaking sphere and is "the only warm part" of it (PI-5); the stage shows the warm shards from the save's flags.
- **Until the final fight:** from the Fracture on, the frozen fight is gone (it moved again), and the hall shows what the finale leaves.

**The engine choice** (to verify at the start of S3, moderate confidence):
- **Preferred:** a stage mode on the combat scene. The fight's own hall and units appear exactly as they froze, from the same code. It needs an early branch in combat start that skips the encounter and the turn loop.
- **Fallback:** a small scene of its own that builds the grid and the set from the recipe. It depends on whether `HexGridManager` builds a recipe without `CombatManager`.

---

## 6. S4: the founding

**What the request needs:** "a transition into the player being the founder of the guild, getting their moving castle, and being placed in a place of power to give commands and essentially play the rest of the game."

**What canon already says:**
- "The guild is what the player founds inside the Anchorhold" (canon 3.3).
- The Grand Hall is "the one room the Stillness never reached all the way into. The guild's name is cut over the door; the roll of every cycle you have spent is kept inside" (`grand_hall.json`).
- At the finale, "the player stands where the Provost stood."

**The founding screen stays** (R7d): you still name the wizard and the guild and state the intention before the prologue. That is the player's setup. The story's founding comes after the Long Second.

**The sequence:**
1. **P5 `prologue_anchorhold`** (the city view, first arrival), with one change: its choice "Walk to the gate." becomes "Walk to the Grand Hall."
2. **New: `prologue_founding`**, on the Grand Hall stage (E3's set, `HallSet.GrandHall.cs`, which already cuts `GuildName` into the lintel and keeps the Roll of Cycles):
   - The Stillness reaches the doors and no farther in. The hearth still burns.
   - The letters of {guild_name} cut themselves into the lintel one at a time, in your own handwriting from the founding.
   - You set the Register on the lectern, where a reader stands to face the room. The Roll of Cycles takes its first line.
   - The Register: "Be it recorded that a guild was... founded. Inside the interruption. Members present: one." A pause. "The Register will need a new section." (It does not say "door": the Door's last line, next, is the reveal.)
   - **Choice:** "Take the lectern." This is the place of power: you stand where a Provost stands, and the finale's mirror staging begins here.
3. **P5 `prologue_the_door`**, unchanged: the gate, the Bastion Errant waiting where the road begins with a splinter of the Second lodged in its hearth like a seed, and the Register's "The candidate is, procedurally, the door." The bastion is the moving castle the request names, and from here on it is the guild's piece on the world map.
4. **The world map opens from the lectern.** The camera rises off the Register's open page into the world map, with the bastion at the door. It is the home screen, and the guild's command from here on.

**Copy is drafted for your text pass.** Every line above is a placeholder in the house voice, and the Register keeps its ellipses only after the sentence stopped (it trails off from here on).

---

## 7. S5: the first lunation (the strategic tutorial)

**What the request needs:** "a tutorial for how the city works, how to send out expeditions and all of the other aspects of the game."

**What exists today** (read from code, high confidence; nothing was run):
- **"Your Guild Seat" help card** (`ShowHelpCard`, button "?  How this works"): shown once per session, not saved.
- **The hint line** (`RefreshHint`) and refusal tooltips on disabled buttons.
- **Register explanations for nine verbs:** `strategic.first_sortie`, `first_lunation`, `first_posting`, `first_waystone`, `first_council`, `first_negotiation`, `first_shard_zone`, `lore.first_entry`, `cycle.first_unmaking`.
- **The first goal** (`first_goal.json`): the stated intention's declaration, as live steps in the quest log.
- **No first-use explanation** for marching the castle, a field party's dive, depots, warfronts, the Forces screen, building and annexing, the Armory, the deck, declaring, restoration, other cities' services or the Conjunction. A field party's first dive gets nothing: Legible and `strategic.first_sortie` run on castle sorties only.
- **No highlight or arrow system.** (`WorldAtlas3D.HighlightDispatch` only lights destination rings.)
- **Stale text the tutorial must not repeat:** the help card says "Each expedition costs one lunation of the calendar", and the hint says "Click a gold beacon to deploy an expedition". Both have been wrong since the castle became a piece that sorties (2026-09-24) and days became the unit of time (28 to a lunation, 12 lunations to the Conjunction; a sortie's days are charged when it comes home).

**The design:**
- **A guided quest, "The First Lunation"**, first in the quest log from the founding until the first new moon. Its objectives are ordered steps, each a live counter in a new `tutorial:` family (the first goal's `declare:` family is the pattern), each ticked at the verb's own site.
- **The Register explains each step once,** the first time it is done (its explain barks, in its own trailing voice from here on).
- **A "Next" line in the top bar:** the current step's label. Clicking it goes there: opens the Forces screen, leaves the city, selects the bastion. It stands in for a highlight system, at a fraction of the cost.
- **The help card and the hint line are rewritten** to the model the game has now.
- **A skip for veterans:** like the prologue's, once the first lunation has been finished on this computer the founding offers to mark the steps done. Register explanations are per profile already, so a veteran is not told twice either way.

**The steps** (the loop in the order it is played; labels are drafts):

| # | Step | Ticks on | Teaches | Register key |
|---|---|---|---|---|
| 1 | Take a charter in the Grand Hall | a charter taken | The guild's seat; one doctrine per reading | new `campus.first_charter` |
| 2 | Review the Wizard's Party (Forces) | `OpenForcesScreen` | Forces, members, who goes where | new `strategic.first_forces` |
| 3 | Equip the party at the Armory | an item equipped | Loadouts follow the person | new `campus.first_armory` |
| 4 | Look over your cards (the Sanctum) | the deck editor opened | The Academy's cards, as an Adept | new `campus.first_deck` |
| 5 | Go out to the world map | the city left | The world is home; the city is a zoom | new `strategic.first_world` |
| 6 | Sortie the bastion | the castle's `Deploy` | Fuel, the Grimoire prep, provisions | `strategic.first_sortie` (Legible) |
| 7 | Win a fight in the field | the first won fight after the prologue | Deployment, the opening hand | T2's barks, built |
| 8 | Bring the party home | the sortie's return | Days are charged on return | new `strategic.first_return` |
| 9 | Pass days to the new moon | the first `RunLunationTick` | Days, lunations, the world's turn | `strategic.first_lunation` |
| 10 | Read your first goal (Quests) | the quest log opened | Quests, the first goal, the Hall of Lore | new `strategic.first_quests` |

**Taught when first met, not as steps:** marching the castle, a field dive (new, a Legible of its own), postings, waystones, depots, warfronts, audiences, the council, building and annexing, the restoration landmarks, other cities' services, shard zones, declaring a discipline and the Conjunction. Six of these have keys already; eight more are new, one bark each.

**Data and code (S5):**
- `Data/Quests/first_lunation.json`, and the `tutorial:` counter family in `QuestTracker`.
- About fifteen new explain barks, and their raise sites (one line each).
- The "Next" line in `HudManager`, with a click handler per step.
- The help card and hint rewrites in `StrategicView`.
- The skip in the founding, on a profile file like `user://prologue_completed.txt`.

**Found while reading: the next reading has no visible way to begin** (high confidence in the code path, read through every control on that screen; not run in play):
- **The exits:** "Let It Unmake" (`StrategicView.LetItUnmake`) and, after the finale, "Let It Rest" and "Return to the Campus" (`ToCampus`) all set `PlayerSession.CycleEndedByConjunction` and load the standalone campus scene.
- **What that scene shows:** the Guild tab, with the tab bar hidden (`DiegeticHubOnly`). Its controls are the Card Library, the deck, upgrades, the exam cards and the save slots; the top bar has only Quit. Esc opens the main-menu pause (Resume, Settings, Card Library, Quit to Desktop), because `PauseManager` reads a campus scene path as the main menu.
- **Where the next reading begins:** only on the Expedition tab, whose "Open Strategic Map" opens the screen that starts the next reading (`ShowNewCycleSchoolPicker`, then `BeginNextCycle`). Nothing on the Guild tab reaches it.
- **The one way through is an accident:** the deck screen's Back returns to the strategic scene (`DeckEditorUi.ReturnScenePath`), the ended reading's city, and the Gatehouse there sends an ended reading to the Expedition overlay (`BeginDeployFlow`).
- **The flag is not saved,** so quitting there reloads the ended reading as if it were live, and the Conjunction's gate comes back the next time days pass.
- **The fix** (Z14): the standalone campus opens on the Expedition panel when the reading has ended (`CycleEndedByConjunction`). About three lines in `CampusScreen._Ready`, as its own small pass, separate from this design.

---

## 8. S6: the Fracture, resumed

**What the request needs:** "The first fight to kick off the finale is the forced return to this combat, which will resume, this time with the player having made advances, gathered, allies, ect."

**Canon already has the shape** (F-2, F-3, the convergence spec's phase 2):
- At the Convergence, opening the Anchorhold opens its edge all the way round. Through the east doors is the running world's hall, roofless, in the rain.
- "Everything in here that is his moves again (the Keepers stopped mid-step, the spell); everything that is yours holds (the naming, the people)."
- You stand at the lectern beside the Provost, in front of the letter of ink: the Anchor the Fracture protects.

**What the tableau adds** (with C6, the finale director, I2):
- **The Fracture opens on the tableau.** Every Keeper still standing at the freeze moves again from its tile, with the health it froze with. Its statuses resume, and its tile states hold.
- **The spell resumes its flight** toward the letter (F-3: with Aurel's annotation it misses by a hand's breadth; otherwise it strikes the letter, which holds).
- **Your side holds:** the frozen archmagi, the class and your own summons stay as statues. Your allies come through with you and deploy where the archmagi stood (mirror staging). The waves follow the convergence spec.
- **So the Sundering sets the finale's opening.** A floor you cleared then is a quieter one now. That is the stake that makes the unlosable fight matter (section 0).
- **"Forced":** today's Convergence offers "Open the Anchorhold" or "Let It Unmake" (I1). This design keeps the choice. Forcing the fight is a separate ruling (Z12).

**Nothing in S6 is built before C6.** S2's tableau carries what it will need: health, statuses and tiles.

---

## 9. Engine work, by slice

| Slice | New | Changed (live files, surgical) | Verify first |
|---|---|---|---|
| S1 | `CombatManager.Sundering.cs`; `sundering_volleys.json`; the hold; set figures on the shared rig | `CombatManager.cs` (five hooks), `Unit.cs` (hold), `StatusCatalog.cs`, `HallSet.cs` (five breakable pieces), `PrologueDirector.cs`, `AimLines`, `prologue_fights.json` | That `RunEnemyTurn` runs clean on spawn-time intents for the opening; the presenter's speed for a whole fight; the three camera framings |
| S2 | The `Frozen` phase; exit tiles; a combat-scene panel host; `LongSecondTableau`, `TableauFigure` and their assert | `EternalLedger` (one field), `PrologueDirector.cs` (flags, resume) | Freezing a node's processing stops its tween and animation mid-flight |
| S3 | The hall stage | `CampusLandmarkData` (the hall click), `CampusScreen` or `StrategicView` (the round trip) | Whether the combat scene can host a stage mode cleanly |
| S4 | `prologue_founding` and the Grand Hall stage's founding staging | `prologue.json` (one choice), `PrologueDirector.cs` (the step) | The Grand Hall set builds outside an exam |
| S5 | Section 7 | Section 7 | Section 7 |
| S6 | The Fracture's tableau resume | C6's director | (C6) |

---

## 10. Canon changes this would make

1. **R25 amended:** the Sundering is a fight to survive the sentence, not to protect the Provost. You still end it in front of her, and you still know the spell was hers.
2. **The faculty fought.** The four loyal archmagi and the Examiner cast from the dais while you held the floor, and the class cast from the tiers. Each was spent in turn by the Keepers' counter-volleys. No one died before the freeze.
3. **The timer is the conferral.** The Provost speaks five clauses through the fight, and the Long Second closes on the last word before the discipline ("of").
4. **The hold.** The unfinished sentence would not let the candidate fall before it was spoken.
5. **The frozen floor is the fight's.** The Keepers, your summons and the floor's elements and growth froze wherever the fight left them, and the hall shows them so until the Fracture.
6. **The founding is a scene:** the guild is founded in the Grand Hall, at the lectern, with the name cut over the door.
7. **"The proctor"** in the request is read as the Provost. Canon has no proctor at the naming. The Examiner refereed the examination and did not confer (Z1).
8. **Three chairs stand empty at the freeze:** the Astrologer's, the Witness's and the traitor's. Hess's hour inside is amended in the copy pass so it stays true (Z16).
9. **The hall broke as the fight went on:** a bench block on the south tiers, the window above it, a lamp-stand on the south walk, the shutters of a second south window, and the great west window, cracked across. The frozen hall shows all five. (Amended with S1, 2026-10-28: the lamp-stand was on the north walk and the fourth break was the gallery's parapet, until the side view turned to look south. See section 12.) Canon's other images still hold: the Keepers of the Seal hold the east doors, so Hess still sees "the Keepers stopped in the east doors".

---

## 11. Rulings (all accepted at their defaults, 2026-10-27)

| # | Question | Default, now ruled |
|---|---|---|
| Z1 | "The proctor" who casts the final spell: the Provost, Wenna, speaking the conferral (canon), or the Examiner? | **The Provost.** The sentence is the timer. |
| Z2 | Where the archmagi fight: from the dais as volleys (as designed), or on the floor as allied units? | **From the dais.** Every canon image of the instant holds, no seat can die, and no allied planner is needed. |
| Z3 | The timer: five clauses, one a round? | **Five.** |
| Z4 | The surprise: the Keepers act before your first turn, unannounced? | **Yes.** |
| Z5 | The hold: lethal damage leaves the candidate at 1 health until the sentence ends; the faculty are never targeted on the floor and are only spent? | **Yes.** |
| Z6 | The board: keep 13 by 5? A wider board widens the hall itself, since the set is built around the board, and the trial and the practicals are the same room that afternoon. | **Keep 13 by 5.** |
| Z7 | Does the Sundering set the Fracture's opening (every Keeper standing at the freeze moves again at the finale)? | **Yes**, revealed only at the Fracture. |
| Z8 | The walk-out: the Long Second and the Margin play in the frozen hall, and you walk out through the east doors (the panels stay as the resume fallback)? | **Yes.** |
| Z9 | The hall stage: the frozen fight on every visit to the hall, until the Fracture? | **Yes.** |
| Z10 | The founding: a scene in the Grand Hall, at the lectern, between the Anchorhold and the Door? | **Yes.** |
| Z11 | The first lunation (section 7): its steps and its form? | Section 7's defaults. |
| Z12 | "Forced": keep the Convergence's choice to open the Anchorhold or let the reading unmake? | **Keep the choice.** Defeat there is already final for that reading. |
| Z13 | Build order: S1 to S5 now, S6 inside C6? | **Yes.** S1 first. |
| Z14 | The next reading's dead end (section 7): open the standalone campus on the Expedition panel whenever the reading has ended? | **Yes,** as its own small pass, after you confirm it in play. |
| Z15 | The camera (2.7), which answers H10: open on the dais with the invasion behind you, swing to the side (over the south tiers) for the fight, and close on the dais for the climax? | **Yes.** The fallback is D21's facing, on the doors, with the dais out of frame. |
| Z16 | Three empty chairs at the freeze (section 1): show three, and amend Hess's "two chairs stand empty" in the copy pass? | **Yes.** |

**Still open from before:**
- W5 and W6 (the Arcanist's queued modifier, the spell count), next as their own pass.
- T3, T4; H1 (Z15 answers H10).
- The copy pass for `docs/prologue_script_v1.md`, which this design changes again (P3 and P4).
- Slice 3 (C6), the Remembrancer's Hall anchoring, A1, RevealPois, the `TerrainNoiseAmplitude` cleanup.

---

## 12. S1 as built (2026-10-28)

**Status:** built and played clean on your machine (2026-10-27, your time; your commit `0914e48`). No errors, and about 8 to 10 minutes from the opening to the cast panel, played by someone who knows the fights. No change was asked for after play, so the south-facing side view stands ("Changed from the design text", below). Before that, it was checked here: a C# lexer and structure check on every touched file, every member and call traced to a declaration, both JSON files round-tripped, and the em dash greps.

**Files:**
- **New:** `Scripts/Systems/Combat/Core/CombatManager.Sundering.cs` (the fight), `Scripts/Systems/Combat/Terrain/HallSet.Sundering.cs` (the hall's points, its figures and its breaks), `Scripts/Systems/Prologue/SunderingScript.cs` (the volley set's reader), `Data/Encounters/sundering_volleys.json`.
- **Patched:**
  - `CombatManager.cs` (seven hooks) and `CombatManager.Objectives.cs` (two)
  - `CombatManager.AimLines.cs` (a straight line)
  - `Unit.cs` (the hold) and `StatusCatalog.cs` (its chip)
  - `CombatPresenter.cs` and `VisualEvent.cs` (a cast from a world point, and the fight's base speed)
  - `CameraController.cs` (`SwingToward`) and `CombatUI.cs` (the objective line's hover text)
  - `HallSet.cs` (the five breakable groups)
  - `PrologueDirector.cs` (the script fields, `ScriptFor`, the assert) and `prologue_fights.json`

**How a fight runs:**

| When | What happens |
|---|---|
| Deployment | The figures stand, the candidate is held, the presenter goes to 2x, and the camera frames the dais over the candidate's shoulder. |
| The opening | Dust at the doors. The opening strike (6) flies from the doors into the candidate's back. Then the Keepers' phase, with the camera left on the dais. No round passes and no wave comes. |
| Each player turn | The floor minimum and the hold. On the first turn, the camera swings to the side view 0.35 s in. |
| After the constructs | The volley phase. In data order: Aurel, Joren, Cael, Ondria, Bram, the Examiner, the class. The traitor and anyone spent are skipped. Each volley is one beat, and your input waits. |
| The enemy phase | As in any fight. |
| Each boundary (into rounds 2 to 5) | The clause, then the counter-volley that spends one figure. Then the hall breaks, and the wave comes through the doors. |
| After round 5's enemy phase | The climax and the win. The cast panel follows, as before. |

**Delegated decisions (D37 to D51), each a default you can overturn:**

| # | Decision | Why |
|---|---|---|
| D37 | The opening ends with a scripted strike of 6 from the doors, before the Keepers' phase. | The opening Keepers spawn at the east end, out of reach. Without the strike, "the opening is theirs" would be a phase of movement. |
| D38 | The side view looks south from over the north tiers. The 2-to-3 and 3-to-4 breaks moved to the south side. | See "Changed from the design" below. |
| D39 | The traitor's seat is the honored chair. The others take Commencement's order (Aurel, Hess, Joren, Cael, Ondria, Bram) from the south end, skipping the traitor. Hess's chair stays empty, and so does the Astrologer's (the north end). | The honored chair sits nearest the sphere, where the traitor stands. Hess left before the wards broke (T9-7). |
| D40 | The figures stand in front of their chairs. A spent archmagus sinks to one knee, and the class drops behind the benches. | They are casting, and a seated figure reads as idle. The freeze (S2) can seat them. |
| D41 | No families in the rows. The 26 of the class stand along both walks. | The hall was "empty of figures for now". The class is the one crowd the fight needs. |
| D42 | The traitor's line is a straight white ribbon, from the hand to the Provost's chest at the lectern. Its words are in the objective line's hover text. | A ribbon cannot be hovered. Canon calls it "the spell in its line of white fire". |
| D43 | S1 ends at the climax: drawn onto the mark, the spell stops an arm's length away and hangs, and the fight is won. The cast panel follows. | The freeze and the in-scene caption need S2's panel host. |
| D44 | The hold also covers a death that is not damage (`KillFromEffect`: an overdraft, a maximum drained to nothing). | Those paths lower health first and then kill. Without this, a Time Bank overdraft could end the unlosable fight. |
| D45 | Volleys play through the presenter from an explicit origin, and their damage goes through `ApplyDamage`. They carry no delivery, so cover and the veil do not apply. | One playback path with real numbers. Spells from off the board are not stopped by cover on it. |
| D46 | Last Orders falls back to a bolt at the nearest Keeper when nothing fell and no spirit of yours stands beside one. | Otherwise Ondria loses most turns in round 1. |
| D47 | Write That Down's turret lands on the nearest free tile within 2 of you, toward the Keepers on a tie. Failing that, it bolts, and the turret tries again next round. | Close enough to protect you, and the construct cap is respected. |
| D48 | The floor minimum is checked at each player turn start, after the wave. It tops up with Read-Aheads at 0.85, through the wave placer. | The same moment as "at each boundary", with the wave already counted. |
| D49 | The 2x is the presenter's alone. The Keepers' own beats (`EnemyFocusBeat`) are unchanged until you have played it. | Pace is the design's top risk, and it should be tuned on evidence. |
| D50 | The breaks are visual only: dust, a tilt, a fall. They have no log lines and no effect on the board. | The board is the player's. The hall only frames it. |
| D51 | After the climax the phase line reads "The Last Clause", not "Victory". | Winning here is the sentence ending, not the Keepers falling. |

**Changed from the design text:**
1. **The side view's direction** (2.7 and Z15). The design says "over the south tiers looking north", with the dais at the left. Those two cannot both hold: a camera looking north (+Z) has the west, and the dais, at the right of the screen. As built, the camera sits over the north tiers looking south. The dais is at the left, the doors at the right, and the south windows and their light are the backdrop. The north wall cuts away, as any wall does. To get the original direction instead, flip the south-pointing vector in `FrameSunderingSide` and `FrameSunderingClimax`. The dais then sits at the right, the gallery is the backdrop, and the south-side breaks fall behind the camera.
2. **The breaks follow the camera.** The north-walk lamp-stand and the gallery's parapet would be behind the camera, so those two beats moved south:
   - 2 to 3: a lamp-stand on the south walk goes over, and its light goes low.
   - 3 to 4: the shutters of a second south window tear away onto the walk.
   Canon change 9 is amended to match.
3. **The opening's doors** were already open (the recipe's `doors_open`), so their beat is dust at the doorway, not a door swinging.
4. **The climax's caption** waits for S2 (D43). The `prologue_sundering_cast` panel still follows the fight, as the design keeps it for the resume path.
5. **The class's four bolts** each fly from a different member of the class, chosen at random from those standing.

**New copy (placeholders for your text pass):**
- **Phase lines:**
  - "The Opening", with the hint "The Keepers act first."
  - `Round N - The Faculty` (the existing phase-line format), with the hint "The dais and the tiers answer."
  - "The Last Clause"
- **The clause in the log:** `The Provost reads on: "...the Aldric Academy names {wizard_name}"`.
- **The objective line:** `Survive the sentence: "<the sentence so far>"`. Its hover text is the volley set's `bannerTooltip`, then the traitor's line.

**Verify in play** (section 9's list, still open):
1. The opening's enemy phase on spawn-time intents, out of frame.
2. 2x for the whole fight, and whether a round reads in well under a minute.
3. The three framings: the dais, the side view, and the climax. The climax's rig is pinned to the board's west edge by the pan clamp, so it looks across at the mark rather than standing over it.
4. The figures' scale against the units, and their placement on the dais and the walks.
5. Whether the traitor's line reads against the hall, and whether the five breaks read.
6. The floor never empties at a turn start, and the hold flares at most once a round.

**Known limits:**
- The figures are the shared rig's stand-in, with no poses. The traitor's palm and drawn-back hand are points the line starts from, not a pose.
- Write That Down goes through the shared summon path, so it uses up a Tinker player's pending deploy bonus or etching ward on that tile, if one is waiting.
- If you turn the camera, the volley phase and each boundary swing it back to the side view, because those beats happen at the dais and the doors. Between them the camera is yours.

---

## 13. S2 as built (2026-10-28)

**Status:** built and played clean on the first build (your log of 2026-10-27, 23:38): no errors and no warnings, from the hall screen's assert to the city. Written to your Windows checkout over `0914e48`: every file matched its expected starting version before the write, and all twelve matched after it. Checked here as S1 was: a C# lexer and structure check on every touched file, every member and receiverless call traced to a declaration, both JSON files round-tripped, ASCII, and both em dash greps.

**What the log showed:**
- `[Prologue Assert] PASS`, now including the Long Second's tableau.
- The tableau on the ledger at the climax: 9 Keepers and your turret, 14 marked tiles, clause 5, spent `[class, engineer, joren, conductor]` (Aurel was the traitor, last in the spend order, so skipped).
- The count line: "Nine of them still stand, every one stopped mid-step." Ten units stopped in all.
- The way out: 55 open tiles (the board's 65 less the 10 frozen), 4 of the 5 door tiles open. Out through the doors to "The Anchorhold", and P5 ran after it.
- **The timing line:** 6:38 from the opening to the freeze. Your turns took 5:36 (84%, about 67 s a turn). The watched phases took 1:02: the faculty 0:21, the Keepers 0:27, the boundaries 0:04, the opening 0:07 and the climax 0:03. That is about 10 s a round to watch. The cast panel's 0:15 is not counted.

**What the timing says** (one run, by someone who knows the fight): the design's first risk, a fight that plays itself, did not happen. The fight is the player's turns. The opposite risk is now the one to watch: at 2x the faculty's volleys take about 4 s a round, and each boundary (the clause, a figure spent, a break, the wave) about 1 s, which may be too quick to read. There is time to spend there: running the presenter at 1x would add about 50 s to the whole fight and still leave three quarters of it to the player. Also from the log: the opening alone is lethal (the strike of 6, then 14 from the first three Keepers), so the hold carries the candidate from before the first turn.

**Files:**
- **New:** `Scripts/Data/SaveState/LongSecondTableau.cs` (the tableau and `TableauFigure`, the tile rows, the default floor and two checks), `Data/Encounters/sundering_default_tableau.json` (the authored floor).
- **Claude's own, extended:** `CombatManager.Sundering.cs` (the climax, the freeze, the hall's panels, the way out, the capture, the timing line), `HallSet.Sundering.cs` (the stillness, the sphere's break, the folio, the Register, the window dust), `SunderingScript.cs` and `sundering_volleys.json` (ten new lines of copy).
- **Patched:**
  - `CombatManager.cs`: the `Frozen` phase, and three hooks (input, the per-frame hover, the end check)
  - `HallSet.cs`: the Register in a group of its own, and the six lights stop when the hall is still
  - `PrologueDirector.cs`: `NoteSunderingClimax`, `ExitToWorld` (moved from the hall screen), a forfeit's resume, and two lines of the assert
  - `PrologueScreen.cs`: its way out is the director's
  - `EternalLedger.cs`: `Tableau`, additive, no version bump
  - `CombatUI.cs`: `SetTurnControlsVisible`

**How the end runs:**

| When | What happens |
|---|---|
| After round 5's enemy phase | "The Last Clause". The hand and the turn controls go, and the camera frames the climax. Once the presenter and the trigger stack settle, the board is saved to the ledger as the tableau and the fight's result is written, so a quit from here resumes at the cast panel. The candidate is drawn onto the mark. |
| The cast panel | `prologue_sundering_cast` shows over the hall. Its answer ("There is no time to move.") sets `prologue_sundering_done` and releases the spell. |
| The spell (0.9 s) | It leaves the hand down its line. The flash at the hand opens slowly. The sphere parts into six shards with light in the seams, and the six lights pull apart. The folio falls from under your arm toward knee height, its pages fanning. Everything slows into the stop. |
| The freeze | The phase becomes `Frozen` ("The Long Second"). Every unit but you stops where it is, with the presenter, every burst, projectile, particle system, animation player and tile overlay, and the hall's figures, shards, folio and window dust. The plates still follow the camera. The log counts the Keepers still standing, and the Godot output gets the timing line. |
| 1.6 s later | `prologue_long_second` over the frozen hall, then `prologue_the_margin`. When you take the Register, it is gone from the lectern. |
| The way out | You step down from the mark onto the nearest free tile. The doors' tiles are outlined in gold. Click any open tile to walk there, free; hover anything for one line. On the doors' tiles the hall lets you go, out to the city ("The Anchorhold") for P5, as before. |

**Delegated decisions (D52 to D66), each a default you can overturn:**

| # | Decision | Why |
|---|---|---|
| D52 | The tableau is saved at the climax, once the presenter and the trigger stack settle, not at the freeze. The fight's result is written then too. | Nothing on the board acts between the two, so it is the same board. Saving it earlier keeps it through a quit at the cast panel or the Long Second. |
| D53 | The cast panel is the climax's caption, over the hall, and its answer releases the spell. | The design asks for its body as the caption. As a panel, its one choice is the moment the spell leaves the hand. |
| D54 | The fight never ends through the router: no Victory and no `CombatCompleted`. The walk out clears the round trip itself and leaves by `PrologueDirector.ExitToWorld`, now the one way out of the hall for both scenes. | The router's return would show the cast panel again in the hall screen. |
| D55 | The freeze is Godot's own `ProcessMode.Disabled`, which stops a node's tweens, animation players and particles where they are (checked in the 4.6.2 source). The plates stay live so they follow the camera. The hall itself stays live for its cutaway, and its six lights stop by a flag. | One mechanism, and nothing to restore, since the scene ends. |
| D56 | The walk is its own: the shortest open path over floor no living unit stands on, no action points, 0.16 s a step, the body moved directly. No tile reacts and nothing is logged. | Moving through the rules would trip glyphs and reactions on a frozen floor, and wait on a stopped presenter. |
| D57 | The way out is the board's east column, at the doors, wherever you can reach it. If frozen Keepers wall it off, it is the east-most tiles you can reach, and the hint says so. | The hall must never shut anyone in. |
| D58 | Hover: one line in the hint slot, for the tile under the mouse: who stands there (with the hover ring and the full plate), the doors, a memorial, or the ground. | Bursts are not on tiles. The one open at the freeze is the flash at the traitor's hand. |
| D59 | The flash at the hand opens over twice the spell's flight, so the freeze catches it half open. | It is the burst "caught open like a flower". |
| D60 | When the first south window breaks, its shaft of light fills with dust, and the freeze stops the dust mid-fall. | Canon's "the dust in the window light stops falling" needs dust that is falling. |
| D61 | The shards lift 0.06 m apart, a little more than a finger's width, with light in the seams, and the six lights spread to 1.3 times their ring. | A true finger's width does not read at the camera's distance. |
| D62 | The folio falls 0.5 m beside the mark, to knee height, and fans nine pages between its covers. | Canon: "hangs at knee height, pages fanned". |
| D63 | From the last clause the hand and the turn controls are hidden. The rest of the HUD stays, and the objective line keeps the unfinished sentence. | There are no turns left, and the sentence never finishes. |
| D64 | A save that leaves the hall without a tableau (the full skip, or a forfeit before the climax) is given the authored floor in `ExitToWorld`: this save's traitor, the first four of the spend order skipping the traitor, and every Keeper at full health for the fight's difficulty. | One way out, so one place to ensure it. |
| D65 | Facing: the fight never turns a unit, so the tableau records what each one was turned toward. A Keeper faces its plan (none is left after the last enemy phase), else your mark; a unit of yours faces the nearest Keeper. The convention is `HallSet.PlaceFigure`'s: 0 faces north and -pi/2 faces west. | The stage (S3) can turn the figures with it. |
| D66 | A forfeit from the pause menu after the cast panel resumes in the hall screen by the flags, not at the cast panel again. | Otherwise the cast panel would show twice. |

**Changed from the design text:**
1. The tableau is saved at the climax, not at the freeze (D52).
2. `prologue_sundering_done` is set by the cast panel's answer, 0.9 s before the freeze.
3. The bell's held note is missing: the game has no bell sound yet.
4. The Examiner's nod and the Provost's open mouth are not shown: the figures are stand-ins without poses.
5. D43 and D51 are superseded: the climax no longer wins the fight. It freezes it.

**New copy (placeholders for your text pass):**
- **The freeze's log line:** "{count} of them still stand, every one stopped mid-step.", with one and none variants.
- **The walk's hint:** "You can move. Nothing else can. Walk out through the east doors." When walled off: "They stand between you and the doors, and they will not move. Get as near the doors as you can."
- **Hover lines:** "A Read-Ahead, stopped mid-step."; "Your turret, stopped where you left it."; "The east doors, and the way out."; "The storm here stopped where it was."; "Where a Read-Ahead fell."
- **Phase lines:** "The Long Second", "The Way Out".

**The timing line** (the Godot output, at the freeze) answers S1's pace question. With illustrative numbers:
`[Sundering] Timing: 8:12 from the opening to the freeze, 51% of it watching. Your turns 4:01. The faculty 1:10, the Keepers 1:55, the boundaries 0:40: about 0:45 a round to watch, over 5 round(s). The opening 0:20, the climax 0:06; the cast panel's 0:09 is not counted.`
It counts real time, so the pause menu counts.

**Verify in play:**
1. `dotnet build`, then the `[Prologue Assert] PASS` line in the Godot output when the hall screen loads. It now also checks the tableau's round trip and the default floor.
2. The climax: the draw, the cast panel over the hall, the spell on your answer, the sphere, the folio, and everything stopping.
3. The stillness: when you can turn the camera again, the Keepers' plates follow it, and the dust in the broken south window hangs where it was.
4. The log's count line, and the timing line.
5. The Long Second and the Margin over the frozen hall, and the Register gone from the lectern.
6. The walk: the gold doors, the hover lines, a click to walk, and out to the city with "The Anchorhold".
7. A resume: quit from the pause menu at the Long Second, reload, and the hall screen shows the Long Second.

**Known limits:**
- No bell.
- First-pass art: the shards, the seams, the folio and the dust.
- You glide on the way out (stand-in figures, no walk cycle), and nothing turns to face where it goes.
- Anything a shader animates from global time (some floor effects) keeps moving through the freeze.
- Saves that left the hall before S2 have no tableau. S3's stage asks for the default floor (`EnsureDefault`) on the way in.

## 14. S2b as built (2026-10-28)

**Asked**, after S2 played:

> "I agree that we can lengthen the watched section, they feel too fast. Adding some sort of animation once lethal damage is taken would help comunicate that you are still alive. The "survive the sentance"" quotes feel out of place, maybe we do comic style speach bubbles over the provost of her speaking the lines? I think more destruction is the way to go. Lets blow out some walls and show more chaos in the spel lcasting in generl. Other than that we are good to go to S3"

**Status:** built and played clean (your log, sent 2026-10-28, 11:05), written to your checkout together with S3 over your commit `6222799`. No change was asked after play. Checked here as S1 and S2 were: a C# lexer and structure check on every touched file, every member and receiverless call traced to a declaration, no new name clashes, both JSON files round-tripped and ASCII, the house words, and both em dash greps. The breach geometry was checked offline too: the hole algorithm ported with .NET's seeded `Random`, so the four holes it drew are the ones the game makes. Each panel's faces and its hole add up to the panel exactly, with no gap, no degenerate triangle and one winding.

**What the log showed:**
- No errors and no warnings. Every beat fired in order: the opening's breach, the hold's line in three rounds, the class then Bram, Joren and Ondria spent, the three later breaches at their boundaries, and "Step forward and be written." at the climax.
- **The timing line:** 3:18 from the opening to the freeze, 51% of it watching. Your turns took 1:36 (a fast run, about 19 s a turn against 67 s in S2's). Watching took 1:41, about 18 s a round against 10 s in S2's run. At S2's pace of turns the same watching would be about 23% of the fight, so the fight is still mostly yours.

**What changed, in play:**
- **The pace.** The presenter runs at 1x for this fight, as it does for every other (`presenterSpeed` 2.0 to 1.0), and every watched beat holds longer: 0.6 s before the faculty's first volley and 0.4 s between volleys; at a boundary, 1.2 s to read the new clause, 0.7 s after the spent figure goes down, 1.4 s after the break; 0.9 s after the draw onto the mark. Expect about 20 to 25 s a round to watch, against about 10 before. The timing line will say.
- **The hold, shown.** Every time it catches a blow: you squash down onto your feet and spring back up, the last words of the clause circle you in gold ink and fade, the ink flares, and HELD rises over you. The first time in a round the screen's edges flush gold and the camera jolts. A blow it takes whole no longer shows "absorbed".
- **The Provost's words.** Each clause appears in a comic speech bubble over her at the lectern: paper, an ink outline and a tail to her head, typed in, held 7 s. The objective line now reads "Survive the sentence: clause 2 of 5". At the climax she says "Step forward and be written.", then the last clause, which stays through the cast panel. At the freeze the bubble stops in the air with the hall: "...into the discipline of", one word short of the discipline, through the Long Second, the Margin and the walk out.
- **The walls.** Four breaches: beside the east doors at the opening (it comes in from outside, behind you), under the first stripped south window at clause 3 and under the second at clause 5 (a Keepers' spell from the doors finds the wall first), and on the other side of the doors at clause 4. Each is a real hole with daylight through it, blackened at its ragged edge, with the wall's pieces thrown across the walk and the tiers (or the floor before the doors, never the board), a shaft of daylight falling to the floor with dust in it, a blast, dust and a hard camera shake.
- **The hall at war.** From the opening to the freeze, stray spells cross the hall and burst on its stone: the Keepers' from the doors (now and then from one of them on the floor) at the dais end, the faculty's and the class's at the doors' end. Every faculty volley throws wild spells with it, the class's most of all; the storm brings lightning down on the Keepers it takes; each counter-volley flies in a storm of eight. As the traitor's spell leaves the hand, both sides throw what they have left, timed so the freeze catches most of it in the air.

**Files:**
- **New:** `Scripts/UI/SpeechBubble.cs`.
- **Claude's own, extended:** `CombatManager.Sundering.cs`, `HallSet.Sundering.cs`, `SunderingScript.cs` and `sundering_volleys.json` (three new words and four breach beats).
- **Patched:**
  - `HallSet.cs`: the long walls' and the east wall's slabs are recorded as they are batched (`Slab`); they look the same until a breach
  - `CombatPresenter.cs`: `EmitCallback` (a queued callback, for the hold behind its blow); a blow the hold took whole shows no "absorbed"
  - `VisualEvent.cs`: the `Callback` kind
  - `CameraController.cs`: `Shake`, a decaying jolt of the lens
  - `PrologueDirector.cs`: one line of the assert (the new words)
  - `prologue_fights.json`: `presenterSpeed` 1.0

**Delegated decisions (D67 to D79), each a default you can overturn:**

| # | Decision | Why |
|---|---|---|
| D67 | The presenter at 1x, and longer holds at each beat (the numbers above). | 1x is every other fight's pace; the holds are where the reading happens. |
| D68 | The hold shows every time it catches a blow, queued in the presenter behind that blow (a new callback event), so it plays as the blow lands. A small one within 0.45 s of the last is skipped. | Once a round was too rare to read as "still alive", and a flurry of blows should read as one. |
| D69 | The stagger squashes the whole unit about its feet and springs it back (elastic ease, 0.6 s). | The body mesh is not rooted at the feet; the unit is. Its plate dips with it. |
| D70 | The ring is the clause's last whole words (up to 24 letters) in Caladea Bold, the Register's hand, gold on ink. HELD is in the same hand, above where a blow's number rises. | The hold is the sentence itself, so it shows its words. |
| D71 | The bubble draws over the HUD (layer 91) and moves clear of the left panel and the party strip. Carlito Bold, 20 px, 38 letters a second, wrapped at 360 px. The log keeps "The Provost reads on: ..." as a transcript. | Under the HUD it could hide behind the left panel; the log is where a missed line can be read again. |
| D72 | The objective line counts the clauses ("clause {clause} of {clauses}", new copy). | The words moved to the bubble; the line keeps the timer. |
| D73 | At the climax the bubble says canon's formula, "Step forward and be written.", then the last clause, held until the freeze stops it. | Canon: the Long Second closes an instant before the discipline is spoken. |
| D74 | Four breaches, where the walls are plain stone: between the door frame and the side window on each side of the doors, and under the two south windows whose shutters are already gone, between their piers, below the sill stone (which stays, as a lintel). | Real holes need clear wall, and the south ones face the fight's camera. |
| D75 | A breach is a real hole: the wall's slab leaves its batch and the wall is laid again round a panel with the hole in it, its sides 1.2 m deep, with a daylight card outside. Its shape (a rounded square with lumps, alternate bites and three crack tips) and its debris come from its id, the same every run. | A painted hole reads flat from any angle but straight on; S3 needs the same holes. |
| D76 | The south breaches are found by a Keepers' spell from the doors first; the east ones come in from outside. Each throws 22 pieces of wall (9 in a heap at its foot), off the board. The light it lets in stays when the cutaway hides the wall. | The cause on screen, and nothing that could be read as a change to the board. |
| D77 | Every piece can break at once, as it lies afterward (`BreakPiece(id, instant: true)`), with no motion and no dust, and the window's dust already in its shaft. | S3's stage builds the frozen hall that way. |
| D78 | Stray spells all fight: every 0.25 to 0.7 s in the watched phases and the climax, 0.9 to 2.2 s in your turns and while the cast panel is read, 8% sooner a round (to 60%). The Keepers' share starts at 45% and grows 7% a round as the faculty is spent. They burst on the walls, the dais between the chairs and its edge, and the floor before the doors: never the board, never a figure. The pause menu holds them. | Chaos you can read past: nothing on the board is touched. |
| D79 | Camera shakes move only the lens, never the rig: the opening strike 0.25 m, the round's first hold 0.12, a counter-volley landing 0.3, the storm 0.15, a breach 0.45, a heavy stray 0.05, each dying away in 0.2 to 0.55 s. | The framing, the pan clamp and the glides are untouched. |

**Changed from the design and S2:**
1. The objective line no longer shows the sentence; it counts the clauses.
2. The hold's flare is no longer once a round; the log line still is.
3. The hall breaks in ten places, not six.
4. The Sundering's presenter runs at 1x, not 2x.

**New copy (placeholders for your text pass):**
- **The objective's count:** "clause {clause} of {clauses}".
- **The hold's word:** "HELD".
- **The climax:** "Step forward and be written." (canon's formula).
- **The breaches' log lines:** "The wall beside the east doors comes in."; "A spell from the doors blows out the wall under a south window."; "The wall on the far side of the doors comes in."; "Daylight pours in through the south wall."

**Verify in play:**
1. `dotnet build`, then `[Prologue Assert] PASS` when the hall screen loads (it now checks the three new words too).
2. The opening: the first clause in the Provost's bubble, the boom behind you as the east wall comes in, the strike's jolt, and strays starting to cross the hall.
3. The hold, from before the first turn: the stagger, the ring of ink, HELD, and (once a round) the gold edges and the jolt. No "absorbed" on a blow it takes whole.
4. A round: the faculty's volleys with wild spells, the storm's lightning, the class's barrage; then the boundary: the clause in the bubble, the counter-volley in its storm, the figure going down, the break. Clause 3 and 5 put holes under the south windows, clause 4 beside the doors.
5. The climax: "Step forward and be written.", the last clause in the bubble through the cast panel, strays frozen in the air with the spell, and the bubble frozen over the Provost on the way out.
6. Send the `[Sundering] Timing:` line again.

**Known limits:**
- The stray spells, the wild spells and the breach bolts are visual only.
- First-pass art: the holes, the debris (boxes) and the flat daylight outside them. Debris can land in a bench or on a kneeling member of the class.
- The bubble covers what is under it for about 9 s a clause; it keeps clear of the left panel and the party strip, not the action log.
- The stagger scales the whole unit, so its plate dips with it.

## 15. S3 as built (2026-10-28)

**Asked:** section 5's request, "Any time you return to the hall the exact fight scene that was playing out at the moment of ending the fight should be visible until the final fight.", and, after S2 played, "Other than that we are good to go to S3".

**Status:** written to your checkout together with S2b (over your commit `6222799`), and played clean (your log, sent 2026-10-28, 11:05). The log showed every piece lying broken, the sphere set down, and the ten Keepers and fourteen marked tiles the fight saved; the hall's panel was answered, and Leave went back to the city. Not yet seen in a log: the campus screen's way in, a second visit, and a warm shard (no fragment is placed yet). Checked here as S1 to S2b were: a C# lexer and structure check on every touched file, every member and receiverless call traced to a declaration, no new name clashes, the JSON round-tripped and ASCII, the house words, and both em dash greps. Since nothing here compiles C#, every call the stage makes outside its own file was also read against its declaration for its parameters and types.

**What it does, in play:**
- **The way in.** While the Long Second holds, clicking the Ceremony Hall in the city, or on the campus screen, takes you into the hall behind the curtain: "The Ceremony Hall", "The Long Second holds."
- **The hall as it stopped.** It is the fight's own hall, built by the fight's code. Every piece the fight broke lies broken: the doors, the bench block, both south windows' shutters, the lamp-stand, the west window and the four breaches, with their daylight and their dust hanging in the shafts.
  - The loyal archmagi stand at their chairs, the spent ones down on one knee. The Witness's, the Astrologer's and the traitor's chairs stand empty.
  - The traitor is at the sphere, the Provost at the lectern and the Examiner at the foot of the dais. The class lines both walks, down behind the benches if it was spent.
  - The sphere hangs in its six shards, and each one whose fragment you have brought home is warm. The folio hangs at knee height, fanned. The Register is gone from the lectern. The spell is stopped an arm's length from your empty mark, its flash half open.
- **The floor from your save.** Every Keeper and summon stands on its tile, turned the way it was going, in the colors the fight gave it. The marked tiles are as the fight left them: elements, reactions (magma as molten fire, fulgurite as rubble), growth, memorials where something fell, and glyphs.
- **Strays in the air.** Seven of the fight's stray spells hang where the stop caught them, each with its trail behind it. They are the Keepers' from the doors and the faculty's still casting, and the same seven on every visit.
- **The Provost's last words** hang in her speech bubble, whole and still: the clause the fight stopped on. The bubble follows her as you turn the camera.
- **The camera** starts where the climax framed it, at the dais end looking south. Then you can turn and zoom it freely, bounded to the hall as in the fight.
- **Then it all stops.** The line at the top reads "Nothing in the hall has moved since you walked out." A moment later the hall's own panel shows over it, as it did over the city: the chronicle's `on_hall`, which is an angle, a report or the hall at rest. Its answer is applied as the city's are. "Leave the hall" goes back to the city, behind a curtain with your guild's name.

**How it is built.** Section 5 had two options, and the stage is closest to the fallback. It is a scene of its own (`HallStage`), but it builds the fight's own battlefield scene, with the fight's nodes taken out before it enters the tree. So the hall, the grid, the camera, the light and the environment all come from the fight's code, and nothing in the fight's start needed a branch. Verified before building:
- The grid builds its recipe on its own, a frame after it enters the tree, and builds the hall in the same pass as its tiles.
- The camera looks for the card handler without assuming it, and carries on without it.
- The movement-zone and canopy renderers do nothing without a fight.
- A unit's ready has nothing of the fight in it.
- `ceremony_hall_sundering` is authored throughout, so any seed builds the same hall.

Two pieces moved so the fight and the stage share them:
- **The cast's staging** moved from the fight onto the hall (`HallSet.StageSundering`). The fight calls it too, so the two cannot stand the cast differently.
- **The city's narrative applier** moved out of `StrategicView` into `NarrativeOutcome`, which the stage uses too.

**Files:**
- **New:**
  - `Scripts/Systems/Prologue/HallStage.cs`: the stage
  - `Scenes/Prologue/HallStage.tscn`: its root
  - `Scripts/Systems/Strategic/NarrativeOutcome.cs`: the applier
- **Claude's own, extended:**
  - `HallSet.Sundering.cs`: the cast's staging, moved from the fight; the sphere and the folio set down where they stopped; the warm shards; the spell hung at its stop
  - `CombatManager.Sundering.cs`: stages the cast through the hall and shares its figure constants
  - `SpeechBubble.cs`: `ShowStill`, a line shown whole and stopped
  - `SunderingScript.cs` and `sundering_volleys.json`: five lines of the stage's copy
- **Patched:**
  - `StrategicView.cs`: the hall's click goes into the stage while the Long Second holds, and the narrative applier delegates to `NarrativeOutcome` (same effects, same toast)
  - `CampusScreen.cs`: the same branch for the campus screen's hall
  - `PrologueDirector.cs`: one line of the assert (the stage's words)

**Delegated decisions (D80 to D94), each a default you can overturn:**

| # | Decision | Why |
|---|---|---|
| D80 | The stage is a scene of its own that builds the fight's battlefield scene and frees the fight's nodes (the fight, its HUD, the hand and the cards) before it enters the tree. | The fight's hall from the fight's code, with no branch in the fight's start. |
| D81 | The cast is staged by one method on the hall, moved from the fight, which calls it too. | The stage and the fight cannot drift apart. |
| D82 | The stage holds from the walk out until the finale's second phase, the Fracture. From then the hall's click shows the city's panel, as before S3, until S6 builds what the finale leaves. | "Until the final fight", and S6 owns the hall after it. |
| D83 | Every piece breaks at once, as it lies afterward, and the sphere and the folio are set down where they stopped, with no motion. | As the freeze left them (D77). |
| D84 | The figures stand on bare tiles first, and the floor's marks go down after them as plain writes. Before the figures, the last fight's conduit links are cleared, and before the floor, the ground's element field. | Placing a unit runs its tile's entry reactions: fire would sear a Keeper standing in it, a glyph under one would fire and clear, and a link left from the fight (its units gone, its line still listed) would zap a figure set down on it. The ground's field keeps every stamp until something clears it, so an earlier scene's scorch or frost would show on the hall's floor. |
| D85 | Each figure is built as the fight built it. A registry unit (every Keeper, and any summon the registry resolves) uses the dummy's scene and its definition's color. Wildlife uses the player's unit scene, in your summons' blue. Any other summon uses the dummy's scene: a pillar or a boulder in stone, one of yours in your summons' blue. A spirit takes the fight's cool ghost look, the one it wears with no ally's record; in the Sundering the dead are Keepers. A summon is named as the summon handler names it ("Boar"), for the units that show a name. Health is as saved, and there is no plate (its node is stopped before it ever shows). | The picture should be the fight's. The stage claims no record from the honored dead, so it takes nothing from them. |
| D86 | Reactions show their marks without their effects (magma as molten fire, fulgurite as rubble). Memorials are faint, and glyphs show as the plain marker. | The tableau keeps a glyph's name, not its card, so its sigil cannot be drawn. |
| D87 | A placed fragment (`fragment_{key}_placed`) warms its own shard, by its place in `ShardZones.FragmentKeys`. | Canon: the placed fragments are the only warm parts of the sphere. Canon does not say which shard is which, so the order is fixed but arbitrary. |
| D88 | The spell hangs only when there is a traitor. | It is the traitor's spell. |
| D89 | Seven strays, static. Five are the Keepers' from the doors and two the faculty's still casting, never a spent one's (all seven are the Keepers' if none of the faculty still casts). Each sits 30 to 80% along its flight with a 1.4 m trail. They are seeded from the traitor and the number spent. | The fight's strays are random and were not saved. A fixed few reads as the same moment every visit. |
| D90 | The bubble shows the saved clause whole, over the Provost, clear of the line at the top. | Where S2b's bubble stopped. |
| D91 | The camera is the fight's: the climax's framing, then free to turn and zoom, bounded to the hall. There is no orbit. | It frames the last thing you saw, and a camera you turn reads better than an orbit you wait on. |
| D92 | Everything stops three frames after it stands, and the hall's panel shows 1.2 s later (a pause holds it back). The camera and Leave wait while the panel is up. A companion arc's step shows as a toast, as in the city. | The still hall reads first, then its panel, as the city showed it on the click. |
| D93 | The way in and the way out go behind the curtain. If anything is missing (no save, no battlefield, or no hall after 300 frames), the stage goes back to the city with a warning in the log. | The hall must never strand anyone. |
| D94 | In the stage the pause menu is the title's (Resume, Settings, Card Library, Quit), and the HUD bar hides, as in the prologue's scenes. | The scene sits with the prologue's, and Leave is the way out. |

**Changed from the design text:**
1. The engine: neither of section 5's options exactly. It is the fallback's scene of its own, but it builds the fight's scene, so the fight's code builds the hall (D80). Section 9 expected `CampusLandmarkData` to change; only the two clicks did.
2. The camera is the fight's, not a slow orbit (D91).
3. The Examiner does not nod: the figures are stand-ins without poses (as in S2).
4. From the Fracture on, the stage stands aside and the hall shows the city's panel until S6 (D82).

**New copy (placeholders for your text pass):**
- **The way in:** "The Ceremony Hall", over "The Long Second holds."
- **The line at the top:** "Nothing in the hall has moved since you walked out."
- **The way out:** "Leave the hall", and the curtain's "{guild_name}" (capitalized).

**Verify in play:**
1. `dotnet build`, then `[Prologue Assert] PASS` when the hall screen loads (it checks the stage's words too).
2. Play through the walk out to the city, then click the Ceremony Hall. You should see the curtain, then the hall as you left it: the Keepers on their tiles, your turret, the marked floor, the breaks and the breaches, the shards, the folio, the spell at your empty mark, the Provost's bubble and the strays.
3. Turn and zoom: the bubble follows the Provost, and nothing else moves.
4. The hall's panel, a moment later. Answer it, then Leave, back to the city.
5. Go in again from the campus screen: the same hall, the same strays.
6. In the Godot output: `[HallStage] The hall, as it stopped: ...` and `[HallStage] Over the hall: ...`.

**Known limits:**
- No hover lines in the stage.
- The strays are static (a core and a trail), not the fight's projectiles.
- Statuses do not show on the figures, a glyph shows as the plain marker, and a Glacier's block of ice is not rebuilt (its tile's mark shows).
- A spirit that wore an ally's record in the fight, or its shape, is drawn in the cool look.
- Anything a shader animates from global time keeps moving, as in the freeze.
- Which shard warms for which fragment is a fixed order, not canon.
- Saves that left the hall before S2 get the authored floor on the way in.

## 16. S4a and S4 as built (2026-10-28)

**Asked:**

> "Alright the files are committed. I think this particular fight should keep all of the damage and ground textures in the save file so the fight starts from the same place. Lets go ahead and move onto the founding"

**Read as:**
1. **S4a, the full floor:** the Sundering's tableau keeps everything the fight leaves on the floor, and each unit's whole damage, so the hall seen again and the Fracture (S6) start from exactly that floor.
2. **The leak fix**, for every fight: the ground's element field is cleared as a fight starts. The Sundering's marks live in its save, so the fix cannot lose them.
3. **S4, the founding**, as section 6 lays it out.

**Status:** written to your checkout over your commit `d600370`, to be played. Checked here as S1 to S3 were: a C# lexer and structure check on every touched file, every member and receiverless call traced to a declaration, the calls into the rest of the game read against their declarations, the JSON round-tripped and ASCII, the house words, and both em dash greps.

### 16.1 S4a: the full floor

**What a fight can change on a tile**, from reading every write to a tile in the card and combat code:
- **Elements**, with their strength.
- **Reactions**, with their rounds and side: a Glacier raises a block of ice (an obstacle), Fulgurite leaves rubble, and Magma leaves a hazard.
- **Rubble**: from the Elementalist's shatter, the rubble effect, Raise Terrain, or a broken obstacle.
- **Terrain**: the Elementalist's terraform turns ground to lava, ice or stone.
- **Height**: Raise Terrain lifts a tile.
- **Growth**, with its age and owner.
- **Memorials**, with their state, strength, side and age.
- **Glyphs**, with their card, half, side, trigger and reflect charges.
- **Carcasses**, the Necromancer's summon discount, and the terrain scar a tile's view shows.

Map events (flooding, chasms, ground rising or sinking) cannot happen in the Sundering, whose recipe has none, but the fields they touch are kept anyway.

**The row:** the six fields stay. A seventh carries the ground and every detail of the marks as named values:
- the ground: `h`, `terrain`, `mod`, `scar`, `cost`, `basecost`, `hazard`, `walk`, `blocked`, `sight`, `cover`, `obstacle`, `obstaclehp`;
- the reaction and the growth: `strength`, `rounds`, `team`, `growthage`, `growthteam`;
- the soil: `carcass`, `discount`, `discountturns`;
- the memorial: `mstate`, `mstrength`, `mally`, `mteam`, `msource`, `mturns`;
- the glyph: `gcard`, `ghalf`, `gteam`, `gtrigger`, `greflect`.

Every key is written. A key the reader does not know is passed over, so a later key never breaks an older build. A row from before S4a reads as it did, with its ground left as the map builds it.

**The units** keep their armor, shield, poise and withered maximum health as well as their health. The default floor's Keepers are given full armor and poise, as they were given full health.

**The hall seen again** lays the floor in three passes:
1. The ground: heights, terrain, rubble, hazards, obstacles and scars, so every figure stands at its tile's height and none on an obstacle.
2. The figures, on tiles with no marks yet.
3. The marks: elements at their strength, reactions with their rounds and side, growth with its age, memorials in their state (their tints differ), and glyphs drawn in their own sigils, not the plain marker.

### 16.2 S4: the founding, in play

1. **The Anchorhold**, in the city, as before. Its choice now reads "Walk to the Grand Hall."
2. **The way in**: at the city's (or the campus's) next quiet moment, the curtain: "The Grand Hall", "Inside, the hearth is still burning."
3. **The doors**: you stand inside the east doors, seen from behind, as the guild's name cuts itself into the lintel over them, one letter at a time.
4. **The lectern**: a cut through black to the west end. You stand at the lectern's east side, and the Register comes down onto its slope. On the west wall behind it, the Roll of Cycles writes its first line.
5. **The founding's panel** over the hall. Its one choice, "Take the lectern.", writes the guild founded and walks you round the lectern to where a reader stands, turned to face the room. The lens moves with you.
6. **The Door**, unchanged in its words, as the Register's next entry. Its "Go out." completes the prologue.
7. **The way out**: the lens comes down onto the Register's open page, seen over your shoulder. Then the curtain ("{guild_name}", "The world is still moving."), and the world map rises from your city, where the bastion waits at the dock.

### 16.3 Files

- **New:**
  - `Scripts/Systems/Prologue/FoundingStage.cs`: the founding
  - `Scenes/Prologue/FoundingStage.tscn`: its root
  - `Scripts/Systems/Prologue/StageField.cs`: the battlefield without its fight, moved out of the hall seen again and shared by both
  - `Data/Encounters/founding_stage.json`: the founding's curtains
- **Claude's own, extended:**
  - `LongSecondTableau.cs`: the full row (`TableauTileRow`, never saved itself), the units' damage, and the round trip
  - `CombatManager.Sundering.cs`: the floor at the opening, and the full capture
  - `HallStage.cs`: the floor in three passes, built on StageField
  - `HallSet.GrandHall.cs`: the name's letters and the Register in groups of their own, the Roll's line for the cycle being spent, and the founding's points and beats
  - `PrologueDirector.cs`: the founding's panel and flag, `FoundingDue`, `Founded`, the Door out of the city, and the assert
  - `prologue.json`: the founding's panel, and the Anchorhold's choice
- **Patched (your files):**
  - `CombatManager.cs`: one line, the ground's field cleared as a fight starts
  - `HexTile.cs`: one getter, the scar a tile shows
  - `StrategicView.cs` and `CampusScreen.cs`: the way in to the founding

### 16.4 Delegated decisions (D95 to D110), each a default you can overturn

| # | Decision | Why |
|---|---|---|
| D95 | The tile row grows a seventh field of named values; no new save struct. | The session's two-struct limit, one place to read and write a row, and old rows still read. |
| D96 | A row for every tile with a mark, and for every tile whose ground differs from the fight's opening (a snapshot taken before anyone acts); every tile when there was no opening. | The Fracture builds the same map, so an unchanged tile needs nothing, and the rows stay small. |
| D97 | Each unit keeps its armor, shield, poise and withered maximum health as well as its health. Statuses and Names are kept as before. Its plan and its place in its cycle are not. | Damage in this engine lands on all four. The plan is not damage, and the Keepers plan again when they move. |
| D98 | Every fight clears the ground's element field as it starts, before its map is built (one line in `CombatManager._Ready`). | Nothing cleared it, so a fight's scorch and frost showed on the next scene's ground. The Sundering's marks are in its save. |
| D99 | The hall seen again lays the ground before the figures and the marks after them. | A figure stands at its tile's height when it is placed, and a mark under it would react (D84). |
| D100 | The founding is a scene of its own built like the hall seen again: the fight's battlefield without the fight, on the exams' Grand Hall recipe. That part is now `StageField`, which both scenes use. | The Grand Hall from the exams' own code, with no second copy of the field. |
| D101 | The founding has a lens of its own (a camera inside the hall), not the fight's camera, which stays and takes no input. | The fight's camera always looks down at the board (30 to 75 degrees) and cannot look up at a lintel. With the eye inside the hall the cutaway keeps every wall and the roof. |
| D102 | Four shots: from inside the doors (the name); a cut through black to the lectern, seen from the north-east with you beside it; the reader, seen from the room; and the page from over your shoulder. | You never stand between the lens and what it shows, and the page faces the reader, so the last shot is the reader's view of it. |
| D103 | The Grand Hall's letters and its Register are now groups of their own (exams look the same). The founding hides them, cuts the name in one letter at a time over 2.6 s, and sets the Register down over 0.5 s. | The founding's beats need them separate; the batches do not care. |
| D104 | The Roll keeps a line for the cycle being spent from the founding on, in ink, under the spent ones. An exam after the founding shows it. | Canon: the Roll takes its first line at the founding. A spent line takes its school's color, so the one still being spent stays ink. |
| D105 | The Door shows in the Grand Hall after the founding, as the Register's next entry, and no longer in the city. | Section 6's order (the Anchorhold, the founding, the Door, the world map from the lectern) puts it there, and the founding's Register line saves "door" for it. |
| D106 | The city and the campus overlay send you to the Grand Hall at their next quiet moment once the Anchorhold has been seen, and again after a quit (`PrologueDirector.FoundingDue`). | One rule for the first time and every resume. |
| D107 | "Go out." brings the lens down onto the page, then the world map opens rising from the home city (`PlayerSession.ZoomFromHomeOnOpen`, the strategic view's own ascent). | "The camera rises off the Register's open page into the world map", in two halves either side of the curtain. |
| D108 | A save that made the founding's choice and quit comes back to the founded hall, at the reader's place, for the Door. A missing panel writes its flag and goes on. A hall that cannot be built writes the founding and the prologue done and opens the world. | No save is ever sent round in a loop. |
| D109 | You stand in the class's undyed robe on the shared rig, and glide. | No discipline has been spoken yet (canon), and the figures are stand-ins. |
| D110 | The founding's flag, `prologue_founding_done`, is the director's, added to its choice as the Anchorhold's is. | The panel's data stays copy; the step's flags stay with the director. |

### 16.5 Changed from the design text

1. **The Door moved** from the city to the Grand Hall (D105). Its words are unchanged.
2. **"The camera rises off the Register's open page into the world map"** is two halves either side of the curtain: down onto the page in the hall, then up out of the home city on the map (D107).
3. **"You set the Register on the lectern, where a reader stands to face the room":** you set it down from the room's side, and take the reader's place on "Take the lectern."
4. **The Roll's line** stays for the rest of the cycle, so exams after the founding show it (D104).

### 16.6 New copy (placeholders for your text pass)

- **The Anchorhold's choice:** "Walk to the Grand Hall."
- **The founding:** "The Founding", and its body:
  > The Stillness has followed you as far as the doors of the Grand Hall, and no farther. Inside, the hearth is still burning. Over the door, {guild_name} cuts itself into the lintel one letter at a time, in your own hand. You set the Register down on the lectern, where a reader stands to face the room. On the west wall, the Roll of Cycles takes its first line. 'Be it recorded,' says the Register, 'that a guild was... founded. Inside the interruption. Members present: one.' A pause. 'The Register will need a new section.'
- **Its choice:** "Take the lectern."
- **The curtains:** "The Grand Hall" over "Inside, the hearth is still burning."; "{guild_name}" over "The world is still moving."

### 16.7 Verify in play

1. `dotnet build`, then `[Prologue Assert] PASS` when the hall screen loads. It now checks a full tile row's round trip, a row from before S4a, the units' new fields, the founding's panel and its words.
2. **The floor:** play the Sundering on a new save, leaving some fire, a Glacier, rubble or a raised tile behind if your folio makes them. The tableau line reads "N tile(s) of floor (M marked, K with the ground changed alone)". Then the Ceremony Hall should show that floor exactly: the heights, the rubble and its scar, the ice, the memorials' tints, and a glyph's own sigil.
3. **The founding:** the steps in 16.2, and `[FoundingStage]` lines in the Godot output.
4. **A quit at the Door:** reload, and you come back to the founded hall at the reader's place, with the Door again.
5. **An exam after the founding:** the Roll shows the cycle's line.

### 16.8 Known limits

- The figures glide and have no poses: you walk round the lectern on a curve.
- The founding's lens is fixed: you cannot turn it.
- The Stillness outside the doors is told, not shown: the doors stay shut.
- A glyph in the hall seen again draws its sigil in again as you come in (its decal bakes on showing).
- Not tried at the Grand Hall's tier 3, where the lectern stands on the dais; the shots follow it there.
- Kept but not shown: statuses; a glyph's full rules (the Fracture rebuilds its effect from its card, S6's work); the growth's owner, kept as a side.

## 17. The debug unlock (2026-10-28)

**Asked**, after S4 played:

> "Everythi9ng seems to work and the hall reloads teh fight state upon reentering the hall. Can we add a dubugger option to unlock all of the classes so i can test them in the prologue sections? We are free to move onto S5 once these changes are in."

**Read as:** a debug switch that lets a new guild play another school in the prologue. The only parts of the prologue a school changes are the practical (since R7e every candidate sits the common one, the Adept's) and the Sundering, which deals the folio of the practical sat (`folio_sat`). So the hall seen again shows that school's floor too: memorials, growth, glyphs, constructs.

**Status:** written to your checkout over your uncommitted S4 (four files, each matched its starting version first), to be played. Checked as the slices are, plus a check of its own in the prologue's assert.

**In play:**
1. In the campus Guild panel, turn on Debug Mode. The new **PROLOGUE** section has **Unlock All Classes**.
2. Found a new guild. The founding screen shows every school without its lock, with an amber line saying what the founding will do.
3. The school you state as your intention is the practical you sit in the prologue (its apparatus, folio and checklist), and its folio is the one you carry into the Sundering.
4. Part one can be waived at the skip offer, since a prologue has been finished on this computer.

**Files:**
- **Claude's own, extended:** `PrologueDirector.cs`: `DebugAllClassesFlag`, `UnlockAllClassesForDebug`, the rule in `PracticalSchool`, and its check in the assert.
- **Patched (your files):** `PlayerSession.cs` (`DebugUnlockAllClasses`), `CampusGuildPanel.cs` (the PROLOGUE section; Debug Mode off turns it off), `NewGameScreen.cs` (no locks, the debug line, the tooltip, and the flag written at founding).

**Delegated decisions (D111 to D114), each a default you can overturn:**

| # | Decision | Why |
|---|---|---|
| D111 | The unlock changes which practical the save sits, and so the Sundering's folio. The guild still founds as an Adept, and the trial is still the Adept duel. | The trial deals the save's deck, and its checklist was built on the Adept deck. A guild founded as the school would also have it declared for good on its next load (`GrandfatherCurrentSchool`), which would spoil a test of that school's declaration in the Grand Hall. Under R7b as amended (2026-10-13) the practical was the intention's and the trial the Adept's, so the prologue was built for this rule. |
| D112 | The switch lives in the session (`PlayerSession.DebugUnlockAllClasses`, under Debug Mode and off with it), and the founding writes a flag onto the save (`prologue_debug_all_classes`). | The prologue resumes from its flags, so a quit and reload keeps the school whatever the debug panel says then. |
| D113 | `PracticalSchool` reads the flag only until a practical begins. A save that began the common practical keeps it, and one that began a school's keeps that (its brief's Begin writes the school's flag). | A debug save never changes practical half way. |
| D114 | Two lines stay as they are: the Examiner's "Every candidate sits the common practical this morning" and the apparatus's "This morning it wears the common one." | They are wrong only on a debug save. |

**Verify in play:** `[Prologue Assert] PASS` ends with "the debug unlock", and founding with the unlock on logs `[Prologue] Debug: every class unlocked. This save sits the <school> practical.`

## 18. S5 as built (2026-10-28)

**Asked:** "We are free to move onto S5 once these changes are in." S5 is section 7, which you ruled at its defaults (Z11).

**Read as:** section 7 as written, changed only where the code says a step cannot be done (D115) or where its words name something the game calls otherwise (18.4).

**Status:** written to your checkout over your commit `d600370` plus the uncommitted S4 and the debug unlock (sixteen files changed, three new; every changed file matched its starting version before the write, and all nineteen after it), to be played. Checked here as S1 to S4 were: a C# lexer and structure check on every touched file, every member and receiverless call traced to a declaration, the calls into the rest of the game read against their declarations, the JSON round-tripped canonical and ASCII, the house words, and both em dash greps.

### 18.1 In play

**The quest:** "The First Lunation", in the quest log's ETERNAL list. It leads the list while it is walked and goes to the end once it is done. Its steps read as a checklist (no "(0/1)").

**The Next line:** in the top bar between the readouts and the buttons, in gold: "Next: <the first step not yet done>". Its tooltip says which step of ten it is. Clicking it goes there. In a fight, an expedition or a negotiation it is greyed, a reminder only.

**The steps:**

| # | Step | Done when | The Next line goes to | Explained by |
|---|---|---|---|---|
| 1 | Open the guild's ledger in the Grand Hall | the Grand Hall's panel is shown | the city, and the Grand Hall's panel over it | new `campus.first_ledger` |
| 2 | Look over your forces | the Forces screen opens | the Forces screen | new `strategic.first_forces` |
| 3 | Equip someone at the Armory | anything is equipped, at the Armory or on the Forces screen | the city, and the Armory's panel | new `campus.first_armory` |
| 4 | Look over your cards in the Sanctum | the deck editor opens | the Sanctum (its Back lands in the city) | new `campus.first_deck` |
| 5 | Go out to the world map | the city is left, or the hub shows the world map | up to the world | new `strategic.first_world` |
| 6 | Sortie the castle | a sortie or a dive launches (or the save shows one) | the castle's sortie drawer, or the castle picked and why it cannot go | `strategic.first_sortie` (Legible) |
| 7 | Win a fight in the field | the save has an expedition fight won | as step 6 | the fight's own (deployment, the opening hand) |
| 8 | Come home from the field | a sortie has ended, any way | the force in the field, and where its way home is | new `strategic.first_return` |
| 9 | Pass time to the new moon | the save has passed a new moon | Pass time | `strategic.first_lunation` |
| 10 | Open the quest log | the quest log opens | the quest log | new `strategic.first_quests` |

**Taught when first met** (an explanation the first time, not a step): a building at its doctrine tier in the charter list (`campus.first_charter`), a discipline that can be declared (`campus.first_declaration`), arming Build or Annex (`campus.first_build`), a landmark's beat (`campus.first_landmark`), the castle's march (`strategic.first_march`), a field dive (`strategic.first_dive`), a depot's dialog (`strategic.first_depot`), a warfront's (`strategic.first_warfront`) and another city's services (`strategic.first_city_services`). Postings, waystones, the council, a negotiation (and so an audience), shard zones and the unmaking keep the explanations they had.

**The help card and the hint line**, rewritten:
- The help card says: the world map is home and the city one zoom of it; the city's buildings are rooms (the Grand Hall, the Armory, the Sanctum); Build and Annex; FORCES gives orders; the castle sorties from where it stands, fuel is the budget and the days are charged when it comes home; days pass only on Pass time, which stops at the next thing that needs you; every 28-day moon the world takes its turn, and after 12 the Grand Conjunction ends the reading. While there is a step, it points at the Next line.
- The hint line on the world map has four parts: "Pick a force in FORCES to give it orders", "Pass time lets the days go by", "Q/E to rotate" and "wheel in over your city to go home". In the home city its last part is now "Escape goes up to the world map."

**The skip:** a guild founded after the first lunation has been finished on this computer is asked, as you go out of the Grand Hall: "Skip the first lunation?" ("Mark them done" or "Walk it again").

**Debug:** the PROLOGUE section has **Walk First Lunation Again**: this guild's steps go back to undone. The ones its own state shows (a sortie, a won fight, a new moon) tick again at once.

### 18.2 Files

- **New:**
  - `Scripts/Systems/Tutorial/FirstLunation.cs`: the steps, when each is done, the Next line, the skip and the assert
  - `Scripts/Systems/Strategic/StrategicView.Tutorial.cs`: where the Next line goes on the hub
  - `Data/Quests/first_lunation.json`: the quest and its ten steps' words
- **Claude's own, extended:**
  - `FoundingStage.cs`: the skip's question on the way out
  - `PrologueDirector.cs`: the first lunation's checks in the assert
  - `barks.json`: sixteen explanations, after `cycle.first_unmaking`
- **Patched (your files), a line or a few each:**
  - `QuestTracker.cs`: the `tutorial:` counters
  - `QuestLogView.cs`: the category's place, and no count on its steps
  - `HudManager.cs`: the Next line
  - `StrategicView.cs`: the world step, the sortie's tick, the step from another screen, the hub's assert, the help card and the hint line, and six explanations where their verbs are first met
  - `ForcesScreen.cs`, `CampusArmoryPanel.cs`, `DeckEditorUi.cs`, `QuestLogScreen.cs`, `HomeBuildingPanelHost.cs`, `CampusScreen.cs`: a step's tick each
  - `ExpeditionManager.cs`, `CampusGuildPanel.cs`, `CharterSection.cs`: an explanation each (the dive, a declarable discipline, the charter), and the debug button on the Guild panel

### 18.3 Delegated decisions (D115 to D127), each a default you can overturn

| # | Decision | Why |
|---|---|---|
| D115 | Step 1 is "Open the guild's ledger in the Grand Hall", not "Take a charter". The charter is taught when first met: when a building first reaches its doctrine tier. | A charter needs a building at its third tier (`Charters.CanHoldDoctrine`). A new guild has five buildings at their first tier and at most 400 gold, so no charter can be taken in the first lunation. The ledger is the same room, and always open. |
| D116 | Most steps tick at the verb's own site. Four also read the save: a sortie launched or ended (`TotalRuns`, a sortie in the field), an expedition fight won (the `combat_won` deed), a new moon passed. The top bar writes those ticks as it sees them. | A save from before S5 counts what it has already done, and a step done stays done in every reading after. |
| D117 | The world step also counts when the hub shows the world map, live. | The founding opens the map there (D107), so a player who never goes into the city would otherwise be held at step 5. |
| D118 | The quest is Eternal and unlocks on the founding's flag (`prologue_founding_done`): only a guild founded in the story walks it. A save from before S4, or one that took the prologue's full skip, never sees it. | A guild well into its readings would be walked through what it already knows, and the full skip is already the veteran's way. |
| D119 | The Next line is flat gold text between the bar's two clusters. Clicked on the hub, it goes to the step. From a card screen or the campus, the hub comes up in the city and takes the step at its first quiet moment; the Sanctum is gone to directly. It is greyed in a fight, an expedition or a negotiation. | It stands in for a highlight system (section 7), through the hub's own controls, so the tutorial teaches the controls the player will use. |
| D120 | The Grand Hall's and the Armory's panels open over the city as their doors open them, with the camera on the building. Where a step cannot be done from the hub (the castle busy, a force still out), the castle or the force is picked and a notice says why. | The same panels and verbs as a click on them. |
| D121 | A field dive counts for "Sortie the castle", and "Come home from the field" counts any way a sortie ends: extract, emergency, park, failure, or banking the furnace from the map. | The lessons are the drawer and the days charged on return; both forces teach them. |
| D122 | Sixteen new explanations: seven for the steps and nine taught when first met (18.1). The sortie, the fight and the new moon keep the explanations already in the book. | Section 7's list, plus the charter (D115). |
| D123 | An explanation shows once on this computer, whatever the save, as every explain bark does (`user://register_seen.txt`). A step's tick is written only for a save walking the first lunation. | A veteran is not told twice, and an older guild still learns a verb the first time it meets it. |
| D124 | In the quest log the first lunation leads the ETERNAL list while it is walked and goes to the end once done. A skipped one is not shown. Its steps have no count. | The last step is opening the log, so the finished card is there to see; after that it stays out of the way. |
| D125 | The skip is a system question as you go out of the Grand Hall, like the prologue's own (P-2, P-3). It is offered once the first lunation has been finished on this computer (`user://first_lunation_completed.txt`, written when a guild finishes it). | Section 7: "like the prologue's". The founding's panel keeps its one choice. |
| D126 | A debug button, Walk First Lunation Again, takes this guild's ticks, its skip and its quest stamp back. | So the steps can be played again without founding a guild through the prologue. The Register's notes stay seen. |
| D127 | The help card keeps its title and its once-a-session showing; its lines and the hint line are rewritten (18.1). | Section 7: both still said one lunation an expedition and "click a gold beacon". |

### 18.4 Changed from the design text

1. **Step 1** is the ledger, and the charter is taught when first met (D115).
2. **"Review the Wizard's Party"** is "Look over your forces": the party is still "Field Party" in play until A1 makes the wizard lead it.
3. **"Sortie the bastion"** is "Sortie the castle": every control calls it the castle.
4. **"Bring the party home"** is "Come home from the field" (D121).
5. **"Read your first goal"** is "Open the quest log": a guild that left its intention unstated has no first goal.
6. **"Ticked at the verb's own site"**: four steps also read the save (D116), and the world step the map (D117).
7. **"First in the quest log from the founding until the first new moon"**: first while it is walked, last once it is done, gone if skipped (D124).
8. **"The founding offers to mark the steps done"**: as a system question on the way out (D125).

### 18.5 New copy (placeholders for your text pass)

- **The quest:** "The First Lunation", its summary, and the ten steps in 18.1, all in `first_lunation.json`.
- **Sixteen explanations** in `barks.json` (a title, one line in the Register's voice and a note each): The guild's ledger; Forces; The Armory; The Sanctum; The world; Home again; The quest log; A charter; A discipline in reach; Building; A landmark; The castle marches; Into the field; A supply depot; A warfront; Another city.
- **The help card's lines and the hint line** (18.1).
- **The Next line:** "Next: ...", and its tooltip "The first lunation, step N of 10. Click to go there."
- **The skip:** "Skip the first lunation?", "You have finished the first lunation before on this computer. Mark its steps done? The top bar's Next line and the quest log will not walk you through it again.", "Mark them done", "Walk it again".
- **The notices** from the Next line: "The castle cannot sortie yet" (with the sortie's own reason); "The castle is still in the field" ("End the sortie in the field: extract it from a supply anchor. Or press Bank the furnace here, which ends the sortie and makes camp where the castle stands."); "{party} are still in the field" ("End the dive in the field: extract from a supply anchor.").
- **Debug:** "Walk First Lunation Again" and its tooltip; the PROLOGUE section's note.

### 18.6 Verify in play

1. `dotnet build`. On the way into the hub, `[First Lunation Assert] PASS`. The prologue's PASS line now ends "the founding, the first lunation and the debug unlock."
2. **Your current guild** was founded in S4, so it walks the first lunation now: the Next line appears at once. Steps your save already shows (a sortie, a won fight, a new moon) tick on their own, and the world step ticks while the hub shows the world map.
3. **Walk the steps by the Next line**, and watch for each explanation once and a `[FirstLunation] Step N of 10 done` line in the Godot output.
4. **The quest log:** the first lunation leads ETERNAL while walked, with no counts on its steps; once all ten are done it is at the end, all ticked, and the Next line is gone.
5. **The skip:** after a guild has finished it, found another and play through the founding. On the way out of the Grand Hall you are asked.
6. **Debug:** Walk First Lunation Again brings the Next line back for this guild.

### 18.7 Known limits

- The Next line goes nowhere from a fight, an expedition or a negotiation; there it is a reminder.
- Clicked while a full screen is open over the hub (the Forces screen), its panel opens behind that screen. The Forces screen can equip, which does step 3 in place.
- Each explanation shows once on this computer, so a second test guild sees none of them again unless `user://register_seen.txt` is cleared.
- The ledger step counts when the Grand Hall's panel is shown, whether or not it is read.
- A declarable discipline and a charter are explained when the Guild panel draws them, and the campus screen draws every panel when it refreshes.
- A guild founded before S4 gets the first-met explanations but no quest.
- The help card shows once a session, unbidden, on the first entry into the home city, so the first click of the Next line into the city can bring it up over the panel.

### 18.8 Rulings you may want to make

| # | Question | Default |
|---|---|---|
| Y1 | A way to set the Next line aside part way, besides the founding's skip (a close button beside it, say)? | No: the skip is the veteran's way, and the line goes once the steps are done. |
| Y2 | When A1 makes the wizard lead the primary party, does step 2 become "Look over the Wizard's Party"? | Yes, with A1. |
| Y3 | The charter as a step again once a guild can reach a doctrine tier early (a cheaper tier 3, or a starting building at it)? | No: taught when first met. |
