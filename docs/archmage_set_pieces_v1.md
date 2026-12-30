# Archmage set pieces (spec v1, 2026-12-28)

Overthrowing an archmage is a staged battle on its own ground. It replaces the
three generic units that `ResolutionEncounterBuilder.BuildOverthrowCombat` fields
at 1.8 strength. Ruled by Magos on 2026-12-28 ("Approve all as recommended").

Built: the shared parts and all seven fights. The old three generic units remain in the
code only for an archmage without a file in `Data/SetPieces`.

## 1. Rulings

| Id | Ruling |
|---|---|
| AF-1 | Stage two always has three tasks. Whatever is left undone makes the duel harder. |
| AF-2 | At each gate everyone heals half their full health, the fallen stand up at half, and discarded cards go back into the deck. |
| AF-3 | Losing: start again from the last gate, as you were when it opened, at no cost. Leaving starts the whole fight over. |
| AF-4 | Up to 450 tiles and 8 enemies at once. |
| AF-5 | Strength 1.0, and 1.3 for the archmage of the player's own school. No extra phase for the own school. |
| AF-6 | An archmage lost to corruption still cannot be fought. |
| AF-7 | The fights use seven places the game already has. |
| AF-8 | Ondria's fight is built complete first. Then stop and play. |

## 2. What every set piece shares

1. **Break in.** 3 or 4 of the archmage's troops hold the approach. The gate opens by
   its winch, by breaking it, or by clearing the ground (the advancing fight rules).
2. **The archmage's problem.** Three tasks while up to 6 troops defend. The gate has no
   winch and cannot be broken. It opens when all three tasks are done, or at the end
   of the fifth round, whatever is finished.
3. **The duel.** The archmage, 2 troops, and one rule of their own. Killing the
   archmage wins and the others flee (Joren is the exception).

Target length is about 15 rounds: 4, 5 and 6. Nothing in a set piece is random, and
whatever happens next round is marked on the ground first. Rewards are unchanged.

### 2.1 Opening moment

When a stage opens the camera moves to the new ground, a panel gives the stage's name,
one line from the archmage, and the rule in plain words, and the log repeats the rule.
The panel closes on a click or after 14 seconds and never blocks the board. The
objective line always says which stage it is, what to do, and how many rounds are left.

### 2.2 Recovery at a gate (AF-2)

- Every living unit on the player's side heals half its full health.
- A fallen party member stands up at half health beside the party, with its statuses
  gone. It can act on the player's next turn.
- Every discard pile is shuffled back into its deck. Hands are kept.
- A gate does not open while no party member is standing. With the party down and the
  ground clear the fight is lost, whatever summons are left.

A fallen party member is therefore kept, not freed, for as long as a set piece runs.

### 2.3 Starting again (AF-3)

The fight records itself at its first quiet moment and at the first quiet moment after
each gate opens. The record is an ordinary `SceneMoment` (`docs/scene_moment_v1.md`)
held beside the running one, and written to the slot's own `slot_N_gate.json`. It is
only used when it carries the same launch dice as the fight that asks for it.

On defeat the fight asks before anything is settled: start again from the last gate, or
leave. Starting again puts back the save, the statics and the board as they were, so
nothing that happened since the gate remains, honored dead included. Leaving, or
forfeiting from the pause menu, ends the fight as lost. Neither spends an Anchor.

A fight started from the debug launcher keeps its record in memory only. It is never
written to a slot.

### 2.4 The limit of 8 (AF-4)

Survivors of an earlier stage stay in the fight. When a new stage's troops would make
more than 8, the fewest needed fall back, those furthest from the party first, and the
log says so.

### 2.5 Strength (AF-5)

1.0, or 1.3 when the archmage leads the player's own school. The founding scenario's
enemy difficulty still applies on top, as it does to every fight. The yearly escalation
does not: the ruling names one number, and the numbers in section 3 were measured at it.

### 2.6 Parts

- `Data/SetPieces/<archmage id>.json`: the stages, their words, rosters and numbers,
  read by `SetPieceRegistry`.
- `EncounterDefinition.SetPieceId` marks a fight as a set piece. The director, the
  objective roll, the pressure roll, the barrier roll and the biome kit all stand down.
- The ground is an advancing fight in a place file. A stage may list `sites`, points
  the stage's own rule uses, and may leave out `winch`.
- `CombatManager.SetPieces.cs` runs the stages, the recovery and the restart.
  Each archmage's own rule is in its own partial file.
- An encounter template with `"set_piece"` lets the debug launcher and the headless
  player open the fight. A real pick never chooses it.

This extends the advancing fights and the scene moments. There is no second stage
system and no second save path. Two new saved types carry the state: `SetPieceState`
and `SetPieceTask`.

## 3. The seven fights

### 3.1 Ondria Vell, the Ruined Abbey (built)

50 health, 4 damage at range 4. 11 enemies in all.

1. **The porch.** Three Honored Dead and a Wake-Keeper hold the door. Each has a name.
   The player's own fallen companions are used first, newest first, then names from
   the file. They are not written into the guild's honored dead a second time.
2. **The long table**, in the cloister. Three guests, also named, rise from three marked
   graves, with one Wake-Keeper. A guest who falls rises again at full health when the
   next round starts. End a round with a unit on a grave to settle that guest for good,
   standing or fallen. "End a round" is read after the enemy's turn. A grave with
   anyone standing on it when its guest would rise holds the guest down for that round.
3. **The choir.** Ondria and two troops. The guests not settled leave the cloister and
   wait. The first is marked as the stage opens and rises a round later, at half
   health, and another every second round after that. The tile is marked a round ahead.
   If anyone stands on it when the round turns, nobody rises. A raised guest who falls
   can be raised again. While 8 enemies stand the mark stays and nobody rises. With
   all three guests settled, nobody rises at all.

This is her finale power, used against the player.

### 3.2 Bram Korro, the Open Pit Quarry (built)

45 health, 3 damage at range 4. About 10 enemies.

1. The weighbridge. Bench Turrets cover the road.
2. The derrick. The crew assembles a Grand Turret from a frame, a barrel and a boiler,
   16 health each. Destroy the parts within 5 rounds.
3. The test. Bram fights beside whatever was built. The turret is the ordinary Grand
   Turret, less what you destroyed: no frame, no armor; no barrel, 2 less range; no
   boiler, 3 less damage. With no part left it never stands.

Misfires. In the test, every second round one marked device misfires when the round
ends: 4 damage to the device and to everyone within 1 tile, both sides. A device is the
Grand Turret or a Bench Turret, and the one nearest your party is marked. The marked
tiles show from the start of the round. Destroy the device first and nothing misfires.

### 3.3 Aurel, the Fractured Observatory (built)

50 health, 4 damage at range 4. About 10 enemies.

1. The star gate. Annotators shoot across the broken spans.
2. Three lenses each rewrite the player's spells: 1 more mana, 2 less damage, 1 less
   range. Break a lens to end its note.
3. The high archive. Unbroken notes stay. Each turn Aurel marks the most expensive card
   in the wizard's hand, which costs 1 more mana until it is cast.

The rules, exactly:

- The notes begin when stage two opens. Breaking a lens ends its note at once.
- Cost: every card of yours that costs mana costs 1 more, never above the caster's full
  mana. Free cards stay free.
- Force: each hit dealt while a card of yours resolves is 2 less, but at least 1. Basic
  attacks, techniques of martials and burning ground are not cards. The damage preview
  shows the lower number.
- Reach: a card's range is 1 less, but at least 1. Shapes around the caster keep their
  size.
- The mark: at the start of your turn, once the hand is drawn, Aurel marks the dearest
  card in the wizard's hand whose price can still rise. A card that already costs the
  wizard's full mana is passed over, and so is one he has marked. A mark stays with the
  card, in the discard pile too, until the card is cast. The objective line names the
  marked cards in hand.
- The lenses have 16 health and stand 6 to 11 tiles behind the gate.

### 3.4 Cael, the River Wall (`siege_lines`) (built)

50 health, 4 damage at range 4. About 11 enemies. Six layers: two gates, three wards
and Cael. The fight stands on the mill side of the wall, not at the customs ford, because
the ford reaches the square by a single tile.

1. The outer gate, held by a First Layer and two Bound Servants. All three wards already
   work.
2. The wards, 16 health each. Break a ward to end its rule. The gate opens when all three
   are broken, or after 5 rounds.
3. The square. Cael carries every rule left. With none left Cael still punishes
   adjacent attacks.

The rules, exactly:

- Motion: each move action costs the unit that moves 1 damage, however far it goes.
- Speech: cast 3 or more cards in a turn and the strongest enemy (most damage, then most
  health) acts twice in the enemy turn that follows.
- Touch: an attack from an adjacent tile costs the attacker 2 damage, once for each action
  however many enemies it hits.

### 3.5 Hess, the Oldgrowth Forest (built)

55 health, 6 damage in melee. About 12 enemies.

1. The forest road. The Watching Pack hunts.
2. The valley. Living ground spreads one ring a round from three heart-roots. Her units
   on it heal 2 a round. Destroy the roots. Fire burns living ground away.
3. The hollow. Hess does nothing until damaged. Each root left heals her 2 a round.

The rules, exactly:

- The ground is the Druid's own growth (`GrowthManager`), owned by the root. So fire
  destroys it, a harvest takes it, and it is low cover for both sides. It never grows
  past a Sapling and does not spread by the Druid's rules.
- It starts as the root's tile and those around it. When a round ends enemies on it heal
  2, the roots included, and then it takes the tiles 1 further from each root. A tile
  that fire has cleared is not taken again. Water and burning tiles are never taken.
- A destroyed root's ground dies with it. What is left dies when the last gate opens.
- Living ground is outlined on the board, and hovering a tile says what it does.
- Hess: her plan says that she does nothing until she is damaged. The first hit changes
  her plan at once. The 2 units with her fight as usual.
- The roots left heal her together at the end of each round, up to full health.

### 3.6 Joren, the Flooded Marsh (built)

45 health, 4 damage at range 4. About 11 enemies.

1. The levee, crossed in a storm. Lightning is marked a round ahead.
2. The argument. The ground changes each round in a fixed order: fire, frost, lightning,
   earth. Three standing stones speak for Fire, Storm and Earth. Work a stone to quiet it.
3. The landing. The ground keeps changing. When Joren falls each voice not quieted rises
   where he stood. Defeat everyone.

The rules, exactly:

- Lightning: one party member's tile and the tiles around it are marked, a different
  member each round. When the round ends everyone on them takes 4 damage, on both sides.
- The ground: one open tile in three, always the same ones, so there is always a way
  between them. A tile with a unit on it does not change, nor does one that already
  carries an element or a reaction. Last round's tiles go back to normal first. The
  objective line names this round's element and the next. The tiles then behave as any
  tile of that element does.
- A stone: stand beside it and Interact, for the price of working a winch. It cannot be
  broken. A quiet voice's round leaves the ground calm. Frost has no stone. Stones can
  no longer be worked once the last gate opens.
- The voices: the Fire's, the Storm's and the Earth's Argument, at full health, on the
  nearest free tiles. The limit of 8 applies. The fight is won when nobody is left.

### 3.7 Wenna, the Old Wall (`pass_ruins`) (built)

50 health, 5 damage at range 4. About 9 enemies.

1. The entrance paper. Invigilators go for the most wounded.
2. The practical. Three papers: defeat an enemy with a spell, end a turn with two units on
   the marked ground, cast two different cards in one turn.
3. The viva. Wenna repeats three attacks in a fixed order. Each own-school card cast raises
   her damage by 1, at most 2 more. Each failed paper raises that limit by 1.

The rules, exactly:

- Paper 1: an enemy dies while a card of yours is resolving. Burning, terrain and martial
  strikes do not count. If this is the only paper left and no enemy stands, the gate
  opens at once and the paper is failed.
- Paper 2: when your turn ends, two of your units stand on two of the 3 marked tiles.
  Summons count.
- Paper 3: two cards with different names in the same turn. Two halves of one card are
  one card.
- The viva: an ordinary shot, then a split shot at up to 2 units for 2 less damage, then
  a stone over cover at range 2 to 4 for 1 less damage. With nobody in reach she moves
  and shoots as usual, and the order goes on.
- Her damage rises as a card is cast, whichever unit casts it, when the card's school is
  that unit's own. An attack she has already planned keeps its damage.

## 4. Order of work

1. Magos checks the frame rate on the MacBook with the staged village fight. If it is
   well under 30, the 450 tile limit comes down.
2. Ondria complete. Done 2026-12-28.
3. Stop and play.
4. Bram and Cael (done 2026-12-30), then Wenna and Joren (done 2026-12-30).
5. Aurel and Hess. Done 2026-12-30.

Frame rate risk: Ondria, Aurel and Bram low; Cael and Wenna medium; Joren and Hess high.
Not included: new models or music, corrupted versions of ordinary units.

## 5. Checking it

- Debug launcher: templates `ondria_table`, `bram_proving_ground`, `cael_layers`,
  `wenna_practical`, `joren_argument`, `aurel_lenses` and `hess_heart_roots`.
- Headless: `tools/combat_playtest/run.py set_piece`, and again with
  `--moments reload` for saving and reloading after every action.
- `godot --headless -- --verify-saves` holds the round trip of the saved types and of
  the gate record. `--verify-maps` walks the ground stage by stage.
