# Class identity: Druid v1

**Status:** Built 2026-12-28 (see section 7). Ruled 2026-10-02 (Magos):
- Growth is deterministic.
- Wildlife stays under direct control.
- The rewording is accepted.
- Shapeshifting is **rejected**; the **woad warband** replaces it (grove-tender, woad warrior, Celtic druid).
- Deadwood is kept as **Samhain's rot stage**.
- The Celtic names are accepted (Samhain, Imbolc, Ríastrad).

Extends the verb ownership table in `docs/class_identity_elementalist_v1.md` §0.

## 1. Identity

**In one line:** the Druid is the warband's grove-priest. She knows where the land is going, speeds it up, paints her people for war, and wades in with a sickle where the grove is strongest.

Source: Hess, the Witness. *"The river goes where it wants. I happen to know where that is."* *"She decides which wounds are permitted to close."* *"The animals that follow her are not pets."*

**Owns:**
- Living terrain that persists, matures and spreads by itself
- Root
- Harvest (growth turned into mana, healing or cards)
- Wildlife you control directly
- Woad
- Healing that comes from the land
- Supporting martial allies (Edge) on its own ground

**Never does:** push (Storm's verb); scry; copy or schedule spells; traps; anything random; geasa (the geas is Celtic, but Enchanter owns it). Pulls are allowed only on enemies standing on your growth.

**Boundaries:**
- **Fire versus growth:** Elementalist Fire spreads destructively for 2 rounds and burns out (Wildfire, Oath of the Pyre). Growth persists and matures.
- **Woad versus Names:** woad is body paint that works **only on living ground** and scales with the growth stage underfoot; it's best on martials and beasts. An Enchanter Name is a condition that works anywhere.
- **Summon control models (all three kept):**

| School | How its summons are controlled |
|---|---|
| Tinker | Constructs act on their own |
| Necromancer | Spirits move when a card tells them to |
| Druid | Wildlife is controlled directly, like a martial companion |

## 2. Engine changes

### 2a. Deterministic growth ("the Witness")
Replaces the random spread in `GrowthManager` (`BaseSpreadChance` 0.35, carcass bonus, and the shuffle when a Riot places wildlife).

- **Each tick,** every Thicket or Old Growth tile spreads a Sapling to **one** adjacent eligible tile. The tile is chosen in this order:
  1. The best terrain affinity (Fertile, then Edge, then Sparse)
  2. Carcass ground before plain ground
  3. The tile nearest an enemy
  4. A fixed hex-direction order
- **At Stirring** (Wilding tier 1), Saplings spread too. This replaces "spreads faster".
- **Riot wildlife** spawns on the Old Growth nearest enemies, using the first species in that terrain's profile, capped at 2.
- **Preview:** next tick's growth shows as faint sprouts.
- `growth_profiles.json`: `baseSpreadChance` and `carcassSpreadBonus` are retired, and the profiles' `spreadMult` becomes an affinity rank. Numbers are starting values; retune by simulation.

### 2b. Deadwood (Samhain's rot stage)
- A fourth growth state after Old Growth: the tree falls. It's made by Samhain, Leaf-Fall and other card effects.
- Difficult terrain. Enemies that start their turn on it are **Poisoned for 1 turn.**
- Harvestable. Harvested ground becomes carcass (fertile) ground, closing the cycle: life, death, rot, fertile ground.
- Doesn't spread and doesn't advance.

### 2c. Woad
- A status on a unit, lasting N turns.
- **While the unit stands on living ground:** +2 damage, or +3 on Old Growth. "Living ground" means any living tile owned by your side.
- **Visual:** a blue woad tint or decal shader on the existing unit. **No new models.**

### 2d. The Druid's own strike
Golden Sickle and Ríastrad give the Druid a melee strike that reuses the martial attack path wildlife already use (`IsMartial`, AP-billed).

### 2e. Hunted mark
`hunted` status: wildlife deal bonus damage to the unit, and a beast that kills it heals.

### 2f. Known gap to verify
The legacy summon path doesn't wire `OnDied` for bonded wildlife (`CombatManager.cs` comment, 2026-07-28). Wildlife may not leave carcasses on death, even though carcass ground is one of Druid's engines. Check this in-engine before tuning.

## 3. Archetypes and new cards (13; pool 26 → 39)

### A. The Grove-Tender (growth and harvest)
Existing cards that fit: First Green, Take Root, Deepening, Deadfall, Grovekeeper, Reclamation, The Wood Provides.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Witness the Land | C | 1 mana, Studied: Your next growth tick happens now (the preview shows where). Gain 1 Wilding. | 1 mana, Reflex: Heal 2 for each of your living tiles adjacent to you (max 6). |
| Permitted to Close | U | 2 mana, Studied: Heal target ally 3 for each growth stage under it. It is immune to Poison for 2 turns. | 1 mana, Reflex: Advance the growth under each ally by 1 stage. |

### B. The Pack (wildlife you fight alongside)
Existing cards that fit: Wolves Come, Call the Boar, The Bear's Ground, Heart of the Wood, Old Growth Rises.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Scent of Blood | C | 1 mana, Studied: Mark an enemy for 2 turns: wildlife deal +3 damage to it, and a beast that kills it heals 4. | 1 mana, Reflex: A Wolf comes out of the nearest living ground within 3. |
| Pack Tactics | U | 2 mana, Studied: Each of your wildlife may move 2 and attack now, for free. | 1 mana, Reflex: Your wildlife within 2 gain 3 armor. |
| Alpha's Call | R | 3 mana, Studied: Choose one of your wildlife. For the rest of the fight it is the Alpha: your other wildlife within 2 of it gain its behaviour tag. | 2 mana, Reflex: Summon the wildlife the nearest Old Growth calls for. |

### C. The Woad Warband
The Druid is the caster that makes martial companions better on its own ground (Warband's Blessing feeds Edge). Woad also works on wildlife.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Woad | C | 1 mana, Studied: Paint yourself, an ally or a beast with woad for 3 turns: while it stands on living ground it deals +2 damage, or +3 on Old Growth. | 1 mana, Reflex: Gain 1 Wilding. Draw 1 card. |
| Golden Sickle | C | 1 mana, Studied: Strike an adjacent enemy for 6. Harvest the living tile under it: heal 2 per stage harvested. | 1 mana, Reflex: Seed a Sapling on your tile. Gain 3 armor. |
| Warband's Blessing | U | 2 mana, Studied: Paint every ally within 2 with woad for 2 turns. Painted martial allies also gain 1 Edge. | 1 mana, Reflex: Painted allies standing on living ground heal 3. |
| Ríastrad | R | 3 mana, Studied: The battle-fury takes you for 2 turns: +6 armor and a 1-AP melee strike for 7. Every enemy you strike on living ground is Rooted for 1 turn. | 2 mana, Reflex: Paint yourself with woad. Gain 2 Wilding. |

### D. The Turning Year (Wilding, Riot and Samhain's rot)
Existing cards that fit: The Wild Wakes, Spores, Hexweed.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Leaf-Fall | C | 1 mana, Studied: Every Old Growth within 2 of the target falls as Deadwood. Enemies standing there are Poisoned for 2 turns. | 1 mana, Reflex: Gain 2 Wilding. |
| Samhain | U | 2 mana, Studied: Trigger a Riot now. Old Growth that would advance falls as Deadwood instead. | 1 mana, Reflex: Harvest all Deadwood; draw 1 card per tile (max 3). |
| Imbolc | R | 3 mana, Studied: For 3 rounds your growth doesn't spread or decay, and neither does your Wilding. When it ends, gain Wilding equal to your living tiles (max 4). | 2 mana, Reflex: Seed Saplings on every carcass tile. |

### Legendary (Regalia candidate)

| Card | Top | Bottom |
|---|---|---|
| The River Goes Where It Wants | 4 mana, Studied: For the rest of the fight, all your growth spreads every tick, and you choose the direction of one spread per tick. | 3 mana, Reflex: Every living tile on the board advances a stage. Enemies on Thickets or Old Growth are Rooted for 1 turn. |

*Deferred:* a Nemeton (sacred grove) card for the Grove-Tender, held to keep the pool at 39.

## 4. Changes to existing cards (RULED)

| Card | Change |
|---|---|
| Call the Boar (bottom) | **Your nearest Boar charges the target in a line and deals its damage +4.** (Was a push.) |
| Pathmaker (bottom) | **Seed a Thicket beneath target enemy. It is Slowed for 1 turn.** (Was a push.) |
| Nettle Bed (bottom) | **Deal 3 damage. If the target is adjacent to you, it is Rooted for 1 turn.** (Was a push.) |
| Nettle Bed (top) | **Enemies standing on your growth within 3 are dragged 2 tiles toward you by roots, then Rooted for 1 turn.** |
| Grasping Loam (top) | **Enemies standing on your growth within 3 are dragged 1 tile toward you, then Rooted for 1 turn.** |
| The Wood Provides (top) | **Harvest living tiles within 2: heal 2 per tile consumed. Gain 1 Wilding.** (Scry removed.) |

The other 20 cards stay as they are. **Starter deck:** unchanged.
**Pool:** 39 cards, roughly 14 C / 15 U / 7 R / 3 L.

## 5. Fire and growth
Does Fire destroy growth? **Ruled 2026-12-28 (Magos): yes, Fire destroys living growth.** See section 7.

## 6. Build order
1. Deterministic growth plus preview; deterministic Riot wildlife. Verify the wildlife `OnDied` gap.
2. The rewording (§4).
3. Woad status and shader; the Druid's strike (martial path).
4. Deadwood state; Samhain, Leaf-Fall, Imbolc.
5. New cards: Woad Warband, then Pack, Grove-Tender, Turning Year.
6. Register triggers: first growth tick preview, first Riot, first Deadwood, first woad.

## 7. As built (2026-12-28)

Sections 2 to 4 are built. Growth on a fixed rule and its forecast were already in. Where the text above left a gap, this is what the code does. These are working choices, not rulings.

**Deadwood** (`TileData.IsDeadwood`, not a fourth stage)
- Costs 1 more movement for everyone. It does not block sight and is not living ground, so Woad, healing and roots ignore it.
- It belongs to the side whose tree fell. Enemies of that side are Poisoned for 1 turn when their turn starts on it.
- Every card that harvests takes it as a tile of 1 stage, and those cards say so. It leaves carcass ground.

**Poison** (ruled 2026-12-28: it lasts turns, not the rest of the fight)
- A Poisoned unit loses 3 max HP at the start of each of its turns. The number on a card is how many turns. The max HP does not come back during the fight.
- A second poison does not add up: the longer one counts, as with every other status.
- It is a harmful status, so it counts down when its bearer's turn ends (`StatusTiming.cs`).
- The Grave-Caller's bolt poisons for 2 turns, like the other casters' Burn and Bleed.
- Permitted to Close stops new poison and holds off the poison that is there, which keeps running out meanwhile.
- 3 a turn and 2 turns for the Grave-Caller are Claude's. The turn counts on the cards are the numbers they already had.

**Growth**
- Witness the Land ticks your side's growth only. Carcass ground does not age on it.
- Imbolc: growth neither spreads nor recedes, but it still matures.
- The River: Saplings spread too. "You choose the direction" is a Steer Growth button on the action bar: click an open tile next to your growth, and the next tick spreads there. It is free, and it is chosen again for each tick. Unsteered spreads follow the usual rule.
- Samhain resets Wilding to 0, as any Riot does. Only ground that was Old Growth before the Riot falls.

**Fire** (ruled 2026-12-28)
- Living growth of any stage is destroyed the moment Fire or Magma takes its tile, whoever lit it. Before this it burned at the next growth tick, so a tile could still be harvested or healed from first.
- Burned ground leaves no carcass, and nothing grows there while the Fire or Magma lasts.
- Imbolc does not protect growth from Fire.
- Frost and Fire on one tile make Steam, which destroys nothing.
- Deadwood does not burn: the ruling named living growth.

**Woad**
- +2 on living ground of your side, +3 on Old Growth. It counts for strikes, techniques, reactions and damage spells, and for wildlife. The body is tinted blue.

**Strikes**
- Golden Sickle strikes through the martial attack path, so Woad and equipment count. The card pays for it, not AP.
- While Ríastrad runs, the Druid has the Strike button: melee, 1 AP. Its armor is ordinary armor and does not leave when the fury ends (ruled 2026-12-28).

**The Pack**
- Pack Tactics: you still direct each beast. It has one free move and one free strike this turn. Both are lost when the turn ends.
- Alpha: one per side. It shares Pack, Charge and Bulwark with your other wildlife. Crows have no trait to share and cannot be chosen.
- Call the Boar: the Boar needs an open straight line no longer than one move. The card pays, so it keeps its AP, and the run does not feed its own Charge bonus.
- Hunted adds 3 damage from wildlife. The beast that makes the kill heals 4.

**Who counts as an ally:** you, your companions and your wildlife. Constructs, spirits and structures do not.

**Cards**
- Nettle Bed is finished and can be drafted (ruled 2026-12-28). Its upgrades are Claude's.
- Hexweed and Spores keep their effects and use the new poison rule.
- Deadfall's bottom half was called Leaf Fall. It is now Leaf Litter, because the new card has that name.
- The upgrade steps of the 13 new cards, Call the Boar, Pathmaker and Grasping Loam had no ruling and are Claude's.
- The pool is 39: 15 C, 14 U, 7 R, 3 L. The starter deck is unchanged.

**The gap in section 2f** was already closed: wildlife that dies leaves carcass ground.

**Checking it:** `python3 tools/combat_playtest/run.py druid --godot <path>`. Its first case casts the new and reworded halves on a staged board and checks the results, casts every half of every Druid card at tiers 1 to 4, then plays the fight out with the River, an Alpha and Woad in it.
