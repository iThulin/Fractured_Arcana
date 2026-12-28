# Class identity: Elementalist v1

**Status:** Ruled 2026-10-02 (Magos). First pass of the class-by-class identity work. Read alongside the verb ownership table in §0, which every later class doc extends.

## 0. Verb ownership (cross-school, carried forward)

| Verb | Owner | Notes |
|---|---|---|
| Transform a tile into an element; element reactions; terrain height; battlefield weather; large pushes | **Elementalist** | Pushes belong to the Storm element |
| Growth that changes and spreads over time; Root | Druid | |
| Conditional triggers written on tiles (glyphs, traps); redirecting or compelling enemy intents | Enchanter | |
| Memorials (only from death or loss); the discard pile | Necromancer | |
| Structures that bend spells; copying a spell *now*; spell shape | Arcanist | No traps |
| Constructs and construct parts | Tinker | Workshop runes become parts |
| *When* things happen: scheduling, postponing, reading intents ahead, durations | Chronomancer | Owns no tiles |
| Negating, damaging attackers (thorns), revealing current intents, scry | Fundamentals / Adept | Chronomancer shares scry |

## 1. Identity

**In one line:** the Elementalist doesn't attack the enemy so much as make the ground the enemy stands on hostile.

**Never does:** copy spells; place traps or other conditional triggers on tiles; Root (Earth anchors instead); summon creatures (Terraform's Colossus is the single legendary exception); thorns; recursion from the discard pile; random element choices.

**Existing engine this builds on:**
- `ElementalAttunement`: four counters; Fire and Ice cancel, as do Storm and Earth; tiers are +1 damage, auto-imbue, enhanced effect, burst.
- `TileEntryReactions`: Fire sears on entry, Storm conducts on forced entry, Earth stops forced movement, Frost slides.
- Crucible of Storms T3 doctrines: Monoelement (burst at 3, one element only) and Confluence (the third different element cast in a turn bursts for free).

## 2. Reactions (RULED: all six)

Imbuing a tile that already holds a different element triggers a reaction instead of replacing it.

| Pair | Reaction | Effect | Lasts |
|---|---|---|---|
| Fire + Ice *(opposed)* | **Steam** | Blocks line of sight through the tile | 2 rounds, then clears |
| Storm + Earth *(opposed)* | **Fulgurite** | 5 damage to the occupant; the tile becomes rubble (difficult terrain, stops forced movement) | Permanent rubble |
| Fire + Earth | **Magma** | Can't be walked into; forced entry deals 6 and ends the movement | 3 rounds, then cools to Earth |
| Fire + Storm | **Wildfire** | At the end of each round, spreads Fire to the adjacent open tile closest to the nearest enemy | 2 rounds |
| Ice + Storm | **Brittle** | Occupant takes +3 damage from each hit; a Frozen unit here shatters for 8 and thaws | 2 rounds or until it shatters |
| Ice + Earth | **Glacier** | Wall, 8 HP, blocks movement and line of sight. If the tile is occupied, the occupant is Frozen 1 turn instead. | 2 rounds, then melts to Frost |

**Rules:**
- Opposed pairs blow up once; compatible pairs leave something behind.
- Every reaction is deterministic.
- Any imbue can trigger one: player, companion, enemy caster, or weather map event.
- Under Confluence, a reaction counts as casting both of its elements.

**Build cost:** `TileData.ReactionState`, six cases in `TileEntryReactions`, a line-of-sight hook (Steam, Glacier) and an end-of-round tick (Magma, Wildfire, Steam, Brittle, Glacier). About one slice. Numbers are starting values.

### 2a. Communicating reactions (REQUIRED, per ruling: "they just need to be communicated well")

1. **Cast preview.** Before casting, the preview (already sim-gated through `CombatSim`) shows the predicted reaction on every tile the card will imbue: the reaction's icon, its name, and a pulsing outline.
2. **A form standing on the tile.** Each reaction gets a distinct 3D form, following the imbuement redesign's rule that gameplay state is shown by a form, not the ground texture: a steam column, a cooling magma crust, a glass-and-rubble spur, a running flame front, cracked frost plates, an ice wall with an HP bar.
3. **Tile hover tooltip.** Reaction name, one-line effect, rounds remaining.
4. **Reference chart.** A 4×4 element chart in `StatusCatalog`, reachable from the Card Library and the pause menu.
5. **First-time toast.** The first reaction in a save fires a one-time explanation, reusing the quest toast widget.
6. **Combat log line.** For example "Fire meets Frost → Steam (blocks line of sight, 2 rounds)".
7. **Enemy intents.** If an enemy's intent will cause a reaction, its nameplate intent shows the reaction icon.

## 3. Archetypes and new cards (14; pool 28 → 42, RULED ok)

Speeds: Studied = your turn only; Reflex = also castable in enemy reaction windows. Tags are attunement levels.

### A. The Weaver (reactions; supported by Confluence)
Existing cards that fit: Elemental Convergence, Thermal Vent, Primordial Surge, Worldshaper.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Quench | C | 1 mana, Studied, Ice: Deal 3 damage. Imbue the target's tile with Frost. | 1 mana, Reflex, Fire: Imbue a tile within 3 with Fire. |
| Shatterpoint | C | 1 mana, Studied, Ice: Deal 3 damage. If the target is Frozen or on Brittle ground, deal 12 instead; it thaws. | 1 mana, Reflex, Storm: Imbue target tile within 4 with Storm. |
| Thunderhead | U | 2 mana, Studied, Storm: Imbue target tile and its ring with Storm. Each tile that reacts deals 3 damage to its occupant. | 1 mana, Reflex, Ice: Imbue your tile with Frost. Gain 1 attunement for each different element on adjacent tiles. |
| Catalyst Spark | U | 1 mana, Studied, Fire+Storm: Imbue target tile with Fire, then Storm. | 1 mana, Reflex: Draw 1 card per reaction on the board (max 3). |
| Alchemy of Ruin | R | 3 mana, Studied, all: Every imbued tile within 3 reacts with the element you hold the most attunement in. | 2 mana, Reflex: Clear every reaction within 3. Gain 1 attunement in each element of each reaction cleared. |
| The Long Argument | L (Regalia) | 4 mana, Studied: Rest of the fight: whenever a reaction forms within 4 of you, gain 1 attunement in each of its elements, and it deals 3 to the nearest enemy. | 3 mana, Reflex: Imbue every unoccupied tile adjacent to an enemy with the element opposed to that tile's current element. |

### B. The Oathbound (one element; supported by Monoelement)
Each Oath is a lasting effect active only while you hold attunement in no other element. Fire spreads, Ice locks enemies down, Storm moves them around, Earth fortifies.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Oath of the Pyre | U | 2 mana, Studied, Fire: Rest of the fight, Fire only: at the start of your turn, each of your Fire tiles spreads to the adjacent open tile nearest an enemy. | 1 mana, Reflex, Fire: Deal 2 damage to each enemy standing on Fire. |
| Oath of the Rime | U | 2 mana, Studied, Ice: Rest of the fight, Ice only: Frozen enemies take +2 damage from every source; your Ice bursts freeze for 2 turns. | 1 mana, Reflex, Ice: The next enemy that slides on Frost this round stops adjacent to you and is Slowed. |
| Oath of the Gale | U | 2 mana, Studied, Storm: Rest of the fight, Storm only: every tile a pushed enemy passes through becomes Storm; Storm also conducts on walked entry. | 1 mana, Reflex, Storm: Push an adjacent enemy 2 tiles. |
| Oath of the Mountain | U | 2 mana, Studied, Earth: Rest of the fight, Earth only: at the start of your turn, raise your tile by 1 (max 3) and gain armor equal to its height. | 1 mana, Reflex, Earth: Gain 4 armor. Forced movement can't move you this round. |

### C. The Geomancer (height)
Existing cards that fit: Avalanche Verdict, Tectonic Shatter, Boulder Hurl, Tremor Step.
**RULED:** lowering the tile under a unit counts as a fall (3 damage per level, for drops of 2 or more).

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Sinkhole | C | 1 mana, Studied, Earth: Lower target tile by 2. Its occupant falls and is Slowed. | 1 mana, Reflex, Earth: Raise your tile by 1. Gain 3 armor. |
| Ridge Line | U | 2 mana, Studied, Earth: Raise a line of 3 tiles by 1. | 1 mana, Reflex, Earth: Raise a tile adjacent to you by 2; it blocks line of sight. |

### D. The Stormcaller (weather)
Reuses the existing `weather_turns` map event handler.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Call the Front | R | 3 mana, Studied, Fire+Ice+Storm: Choose Thunderstorm, Blizzard or Ashfall for 3 rounds. | 1 mana, Reflex: End the current weather. Gain 2 attunement in its element. |
| Raise the Glacier | C | 1 mana, Studied, Ice+Earth: Imbue an empty tile with Frost, then Earth (a Glacier rises). | 1 mana, Reflex, Ice: Gain 5 shield. If you stand on Frost, slide 1 tile in a direction you choose. |

## 4. Changes to existing cards

| Card | Change |
|---|---|
| Threefold Argument | Earth mode: "the target's tile becomes Earth; it can't be force-moved this round" (no Root). Bottom: "Gain 2 shield; imbue your tile with the element you hold the most attunement in" (no thorns). Tag each mode with its element. |
| Ragnarok (RULED deterministic) | Top: deal 12 to all enemies; imbue each tile with the element opposed to the one it holds (empty tiles take your highest-attunement element), setting off reactions across the board. |
| Primordial Surge (RULED deterministic) | Imbue with your highest-attunement element instead of a random one; damage per unique adjacent element is unchanged. |
| Avatar of Elements (RULED deterministic) | Imbue with the element you most recently cast instead of a random one. |
| Starter deck | Swap one Frost Lance for Quench so the starter teaches reactions in the first fight. |

Ties in highest attunement go Fire > Ice > Storm > Earth, a fixed order shown in the tooltip.

## 5. Pool after the changes
42 cards, roughly 16 C / 15 U / 7 R / 4 L. Ice moves up from the lowest tag count to roughly even. Ridge Line and Catalyst Spark are the first cuts if the pool needs to shrink to 40.

## 6. Build order
1. Reactions engine plus the full §2a communication set (no reaction ships without its preview and form).
2. Deterministic conversions and the fall-on-lower rule.
3. The 14 cards, Weaver and Oathbound first, since they back the existing Crucible doctrines.

## 7. As built: the Oaths, Call the Front and Raise the Glacier (2026-12-28)

All 14 cards of section 3 are now in the game. These six were the last, and they were built together with the rules they needed: lasting Oaths, weather called during a fight, and slides that go where they are sent. Backdraft and Cinder Cone were finished later the same day (section 8).

Where section 3 left a question open, the choices below were made while building. None of them is ruled. Every number is a starting value for the balance pass.

**Every Oath**
- It works while you hold attunement in no other element. If you gain another element it sleeps, and it wakes when that element is gone. The chip over the wizard says which.
- Each Oath can be sworn once per fight. You may swear several, but each needs its own element alone, so only one works at a time.
- From the second upgrade of the top half, swearing also empties your other elements.

**Each Oath**
- *Pyre:* only Fire your own side made spreads, never the map's own fires and never onto a tile one of your side stands on. Every such tile spreads each turn, so one tile can become 2, then 4, then 8. This is the largest balance risk of the six.
- *Rime:* the bonus is added to each hit on a Frozen enemy. The Ice burst freezes for 2 turns.
- *Gale:* the tile where the push ends becomes Storm too. A walk onto Storm hurts only enemies: the walker and each enemy beside it, 2 damage each.
- *Mountain:* the armor is added every turn and stays, so it grows through a long fight.

**Black Ice:** the caught enemy keeps sliding toward you, tile by tile, until it is beside you or something blocks it. It waits until your next turn, not only until the end of the round.

**Call the Front**
- It strikes at once and again at the start of each later round, for 3 strikes in all. Each strike picks the 3 nearest enemies afresh.
- Thunderstorm: 3 damage and a Storm tile. Blizzard: Slowed for 1 turn and a Frost tile. Ashfall: a Fire tile. The tiles set off reactions as any imbue does.
- It takes the place of the map's own weather while it lasts. A second one replaces the first. It ends if its caster falls.
- *Break the Weather* also ends the map's own weather, for the rest of the fight. Rain counts as Ice. Under a clear sky it gives nothing.

**Raise the Glacier:** a tile that already holds Fire or Storm reacts with the Frost first, so no Glacier rises. *Glissade* moves you exactly one tile. Choose your own tile to stay where you are.

**Two older cards corrected on the way:** the fires that Ragnarok and Maelstrom start now belong to the caster, so a Wildfire they cause runs toward the caster's enemies.

**Known differences left alone:** Ashfall met on the world map still brings lightning to a fight, while the card's Ashfall brings fire.

**Check:** `tools/combat_playtest/run.py elementalist`. Its first case plays every half at every tier on a staged board.

## 8. As built: Backdraft and Cinder Cone (2026-12-28)

Both cards are in the draft pool, with upgrades to tier 4. This replaces the 2026-12-27 hold. The choices below are not ruled, and every number is a starting value.

- **Backdraft, top:** unchanged. **Bottom, Indraft** (1 mana, Reflex): "Deal 2 damage to target enemy. Pull it 2 tiles toward the nearest empty Fire tile." The old bottom was the same as Flashover's. An enemy dragged onto the Fire is seared by it, and Backdraft's top then hits it for the higher damage. With no empty Fire tile on the board it only deals the damage.
- **Cinder Cone, top:** unchanged. **Bottom, Ash Step** (1 mana): now "+2 move range this turn. Gain 2 armor. Tiles you leave become Fire." It is Studied, because card halves that move you are never Reflex (ruled 2026-07-10).

**Check:** the same staged case as section 7.
