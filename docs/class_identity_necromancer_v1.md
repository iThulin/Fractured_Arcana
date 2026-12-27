# Class identity: Necromancer v1

**Status:** Ruled 2026-10-02 (Magos):
- Necromancer heals only by spending the dead.
- Grief comes only from loss, with the three cards reworded.
- Raised enemies keep their own attack and intent pattern (the Tally).
- The rewording is accepted.

**Ruled 2026-12-27 (Magos):** build it now, and what the Grief tiers give (section 2d). **Built 2026-12-27:** section 6 is the as-built record.

Extends the verb ownership table in `docs/class_identity_elementalist_v1.md` §0.

## 1. Identity

**In one line:** the Necromancer keeps faith with the dead: they owe the living, and the living owe them. She remembers them, sends them back to work, and calls in the favours.

Source: the Conductor, Hostess of the Long Table. *"She heals the living by asking the dead to chip in."* *"Never lost a patient in either direction."* *"He still owes me eighty silver."*

**Owns:**
- Memorials, which only come from death or loss
- Spirits, which move when a card tells them to
- The discard pile (the departed)
- Grief
- Raising fallen enemies (the Tally)
- Healing by spending the dead

**Never does:** push (Storm's verb); Root (Druid's verb); create memorials for free; heal passively (the legendary is the only exception); scry.

**Boundaries:**
- **Healers:**

| Who | How they heal |
|---|---|
| Druid | From the land |
| Fundamentals | Flat heals |
| Necromancer | Only by **consuming a memorial or dismissing a spirit** |

- **HP costs:** Necromancer pays HP **by choice**, as a sacrifice that creates memorials (The Price of Knowing). Chronomancer **loses HP as a penalty** for Overdraft. Arcanist never pays HP.
- **Raising versus controlling:** Necromancer raises a **dead** enemy; Enchanter's Borrowed Will controls a **living** one.
- **Pull:** Disturbed Rest's top half keeps its pull, because dragging enemies across memorials is the class's core combo (memorials stir on forced entry).

## 2. Engine changes

### 2a. Grief only from loss
`GriefAttunement` is unchanged in shape: it builds and decays each turn, and the Flood at 4 refreshes spirits.

**Grief sources:**
- A unit dies nearby (existing)
- One of your spirits falls
- A memorial is consumed
- A card is exiled from your discard pile
- Card text conditioned on loss ("if a unit died this turn", "if an ally took damage this round")

No card grants Grief unconditionally.

### 2b. The Tally (raised enemies)
- A fallen enemy rises under the player's control as a **copy of its own unit definition** (`UnitRegistry`): **its own attack and its own intent pattern**, at reduced HP (set per card).
- **Its intent still telegraphs,** now aimed at enemies, so the player can read what their risen enemy will do.
- **Control:** a risen enemy acts on its own `IntentCycle` during the player phase, after the player's units have finished. The player doesn't choose its actions; cards like Settle Accounts spend it.
- **Visual:** a spirit tint on the existing enemy model. No new art.
- **Cost:** spawning from `UnitRegistry` onto the player team, plus intent planning against the enemy side. Moderate; nothing like this exists yet.
- **Lore:** the archmage file's ally ability calls her "Ondria"; canon is Maren Gravesong / the Conductor. Fix this in the lore pass (also flagged in `NewGameScreen`).

### 2c. Discard-pile reads
Count cards and distinct names in the discard pile; allow exiling from it. Small.

### 2d. What each Grief tier gives (ruled 2026-12-27)
The tiers add up.

| Grief | Gives |
|---|---|
| 1 | Spirits you raise get +2 HP |
| 2 | Your spirits also deal +1 damage |
| 3 | Cards that heal by spending the dead also heal 2 more |
| 4 | The Flood, unchanged |

## 3. Archetypes and new cards (13; pool 23 → 36)

### A. The Procession (spirit army)
Existing cards that fit: Final Escort, The Procession, March and Remember, Call to Purpose, They Chose to Stay, The Honored Dead.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Pallbearers | C | 1 mana, Studied: Two adjacent spirits each move 2 and attack. If both hit the same enemy, +4 damage. | 1 mana, Reflex: Summon a Spirit Wall on a memorial within 3. |
| Call the Regulars | U | 2 mana, Studied: Summon a Spirit (6 HP) on each memorial within 2 of you. | 1 mana, Reflex: All your spirits gain 2 armor. |

### B. The Long Table (the dead chip in; healing by spending)

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Pour One Out | C | 1 mana, Studied: Consume a memorial. For 3 turns, allies on that tile and adjacent to it heal 2 at the start of your turn. | 1 mana, Reflex: Gain 3 shield per memorial adjacent to you (max 9). |
| Chip In | C | 1 mana, Studied: Dismiss a spirit adjacent to an ally. That ally gains shield equal to the spirit's HP; the spirit leaves a memorial. | 1 mana, Reflex: When an ally would drop to 0 HP this round, a memorial within 3 is consumed instead and the ally stays at 1. |
| A Seat at the Table | U | 2 mana, Studied: Consume a memorial. An ally within 3 heals 3, or 6 if the memorial was Strong, and is cleansed. | 1 mana, Reflex: If an ally took damage this round, gain 1 Grief. |
| Last Call | R | 3 mana, Studied: Dismiss all your spirits. Each heals the nearest ally by its remaining HP. Gain 1 Grief per spirit. | 2 mana, Reflex: Consume every memorial within 2. Each heals adjacent allies 3. |

### C. The Eulogist (the discard pile as the departed)
Existing cards that fit: Remembrance.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Rollcall of the Fallen | C | 1 mana, Studied: Draw 1 card per 4 cards in your discard pile (max 3). | 1 mana, Reflex: Put a card from your discard pile on top of your deck. |
| Eulogy | U | 2 mana, Studied: Exile 3 cards from your discard pile. Deal 4 damage to the target per different name exiled. Gain 1 Grief. | 1 mana, Reflex: Exile a card from your discard pile; leave a memorial on a tile within 2. |
| Read the Names | R | 3 mana, Studied: For the rest of the fight, whenever a card is exiled from your discard pile, deal 2 damage to every enemy adjacent to a memorial. | 2 mana, Reflex: Shuffle your discard pile into your deck. Gain 1 Grief per 5 cards. |

### D. The Tally (raising fallen enemies)

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| He Still Owes Me | C | 1 mana, Studied: Mark an enemy for 2 turns. If it dies while marked, it rises under your control (8 HP) with its own attack and intent pattern. | 1 mana, Reflex: If an enemy died this turn, gain 1 Grief. |
| Settle Accounts | U | 2 mana, Studied: Dismiss every risen enemy you control. Each deals its attack to the nearest enemy as it goes. | 1 mana, Reflex: Your risen enemies gain +2 damage until end of turn. |
| Borrow the Body | R | 3 mana, Studied: An enemy that died this turn rises under your control for 2 turns, at half HP, with its own attack and intent pattern. | 2 mana, Reflex: Consume a memorial. Gain 2 mana. |

### Legendary (Regalia candidate; the one passive healer)

| Card | Top | Bottom |
|---|---|---|
| The Long Table | 4 mana, Studied: For the rest of the fight, the first enemy to die each round rises under your control, and every memorial heals adjacent allies 1 at the start of your turn. | 3 mana, Reflex: Summon a Spirit from every memorial. Each heals the nearest ally 3 when it arrives. |

## 4. Final text changes to the existing 23 cards (RULED)

| Card | Change |
|---|---|
| Communion (bottom) | **If a unit died this turn, gain 1 Grief. Draw 1 card.** |
| Remembrance (bottom) | **Exile a card from your discard pile. Gain 1 Grief.** |
| The Ossuary (bottom) | **Consume target memorial within 3: draw 2 cards and gain 1 Grief.** |
| The Wake (top) | **Deal 4 damage. If the target is below half HP, mark it: when it dies, it leaves a Strong memorial.** |
| Disturbed Rest (bottom) | **Every memorial within 2 of the target stirs against it for 3.** (Top keeps its pull.) |
| The Procession (bottom) | **Deal 4 damage, +3 if the target is adjacent to a memorial.** |
| Dirge (top) | **Every enemy within 2 of a spirit or memorial takes 3 damage and is Haunted for 1 turn.** |
| Unfinished Business (top) | **Target enemy can't move away from the nearest memorial or spirit this turn. Requires a memorial or spirit within 2 of it.** |

The other 15 cards stay as they are. **Starter deck:** unchanged; Unfinished Business now teaches the memorial tether.
**Pool:** 36 cards, roughly 12 C / 14 U / 6 R / 4 L.

## 5. Build order
1. Grief-only-from-loss: the three rewordings and the new Grief sources.
2. The other rewordings (§4).
3. Discard-pile reads; the Eulogist cards.
4. The Tally: spawning raised enemies, intent planning against enemies, the spirit tint.
5. Long Table cards; Procession cards; the legendary.
6. Register triggers: first memorial, first Grief from a loss, first risen enemy.

## 6. As built (2026-12-27)

Sections 2 to 5 are built. Where the text above left a gap, this is what the code does. These are working choices, not rulings.

**Grief**
- A card that costs a loss (a memorial consumed, a spirit dismissed, a card exiled from the discard pile) pays 1 Grief once, however many it spends. A card whose text names its own Grief pays that instead.
- A spirit that falls pays 1. Memorials spent by something other than a card pay nothing, except Chip In's bottom half, which pays 1 when a memorial takes the death.
- At 3 Grief, Pour One Out heals its extra 2 once, when it is cast.

**Who counts as an ally:** a person on your side, you included. Spirits, risen enemies, constructs and structures do not.

**Risen enemies** (`CombatManager.Tally.cs`)
- They plan and act through the enemy AI with the two sides swapped, after your units and constructs. They act on the turn they rise.
- They keep their attack and intents and lose their abilities. Where the card names no HP they rise with half, rounded up.
- Constructs, objects and enemies with no attack cannot rise. Nothing rises twice.
- The death still leaves its memorial and still counts as a death that turn. A risen enemy that falls is not added to the Honored Dead.
- A risen caster aims its charged spell again as it lands, because the enemies are not warned to step away.

**"This turn"** starts over when each side's turn begins. **"This round"** (Tell Me About It) counts damage since the round began, so it is mostly a card for the enemy's turn.

**Cards**
- Pallbearers moves the target and the strongest spirit adjacent to it. Borrow the Body raises the largest enemy that died. Last Call and The Long Table heal the nearest wounded ally, not one at full HP.
- The upgrade steps of the 13 new cards had no ruling and are Claude's.

**Checking it:** `python3 tools/combat_playtest/run.py necromancer --godot <path>`. Its first case casts the new and reworked halves on a staged board and checks the results, casts every half of all 36 cards at tiers 1 to 4, then plays the fight out with risen enemies in it.

## 7. The older cards brought into line (ruled 2026-12-27)

Magos ruled that the older cards follow section 1, and that risen enemies keep only their attacks (they already did). Numbers and replacements are Claude's.

| Was | Now |
|---|---|
| **Healing from damage or from standing near a memorial:** Communion (top), Necrotic Surge (Call to Purpose), Communion Strike (Grief Strike, tier 2) | Each consumes one memorial to heal. With none close enough, they only deal damage. |
| **Pushes:** The Great Wave and its later tiers (The Honored Dead) | Pull each enemy 2 tiles toward its nearest memorial |
| **Pushes:** Dirge (Unrest, tier 4), The Departure at tiers 2 to 4, The Reckoning at tiers 3 and 4 | Haunted for 1 turn |
| **Pushes:** Last Line and The Covenant (Final Escort) | 6 damage to the attacker, up from 4 |
| **Roots:** Last Rite at tiers 2 to 4, Mass Grave (Disturbed Rest) | The enemy cannot move away from the nearest memorial or spirit |
| **Roots:** Hallowed Ground at tiers 2 to 4 (The Memorial Seat) | Haunted for 1 turn |
| **Grief each turn:** The Soul Well (The Ossuary), Deep Mantle (Hollow Mantle) | 1 more Grief when one of your spirits falls |
| **Grief from damage:** Grief Drain (Call to Purpose) | 2 Grief, for the memorial it consumes |

- The healing rule is read as being about people. Structures that mend spirits (The Ossuary, The Memorial Seat) are unchanged.
- A target killed by Communion leaves its memorial first, so that memorial can pay for the heal.
- The Procession's upgrades drag enemies onto memorials, which section 1 allows. Their short descriptions said "pushed" and now say "dragged".

**Open:** section 1 also says memorials are never created for free. Memorial Ground, the hallowing cards, Memorial Walk, Spirit Trail, Leave a Mark, Ghost Road and Full Crossing do that. They were not in the list Magos ruled on, so they are unchanged.
