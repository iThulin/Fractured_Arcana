# Class identity: Enchanter v1

**Status:** Ruled 2026-10-02 (Magos): Names punish choices rather than forbid them; Compel is walked movement; the Benefactor archetype is accepted (Names on allies, same keyword); the rewording list and the legendary rename (The Grand Design → The Architecture) are accepted. Extends the verb ownership table in `docs/class_identity_elementalist_v1.md` §0 and the four-way split in `docs/class_identity_arcanist_v1.md` §1.

## 1. Identity

**In one line:** the Enchanter writes rules onto the battlefield and onto units, then lets the enemy break them.

Design brief, from the Namer (Cael Morn): *"An Enchanter does not stop you from doing things. An Enchanter makes sure that whatever you do, the next thing you have to do is worse."* *"It is not personal. It is architectural."*

**Owns:**
- Glyphs: conditional triggers on tiles (traps, links, networks)
- Names: conditions on units ("if it moves, attacks or casts, then it pays")
- **Who** an attack hits: redirecting and swapping enemy intents (four-way split)
- Compelled walking
- Enchanting allies (Boons)

**Never does:** Root (Druid); push (forced movement is Storm's); scry; change when an attack lands; change what a spell does; negate an action.

**Lockdown rule:** Names punish; they don't forbid. Flat lockdown ("half damage, cannot move") exists only on the Weave burst (the Seventh Layer, and the card of that name) and at rare rarity.

## 2. Engine changes

### 2a. Compel (walked movement)
- A compelled enemy **walks** the path: entry uses the **walked** rules in `TileEntryReactions`.
- Walked: glyphs trigger, Fire sears, Frost slides. No collision damage, no falling, Storm doesn't conduct, Earth doesn't halt.
- The Elementalist **shoves** (forced rules); the Enchanter **compels** (walked rules). Same displacement, different rules, two owners.
- New effect `compel_walk { tiles, mode: direction | toward_caster | chosen_path }`. A blocked step ends the walk.
- The cast preview shows the path and every glyph or element tile the walk will touch.

### 2b. Names as conditions
- One keyword for enemies and allies: "Name an enemy/ally for N turns: condition → consequence."
- A Named enemy that triggers its condition has **broken** it. Each break raises a `NameBroken` event (consumed by cards and the Weave).
- **Nameplates must show the condition**, e.g. "If it attacks: 5". This is required: three condition systems (glyphs, Names, compelled walks) are only readable if every one is visible.

### 2c. Weave
- It holds while you have prepared glyphs **or Named units** (previously glyphs only).
- **+1 Weave whenever a Named enemy breaks its condition.**
- Tiers and the Seventh Layer burst are unchanged.

## 3. Archetypes and new cards (14; pool 22 → 36)

### A. The Wardwright (glyph networks)
Existing cards that fit: Runic Trap, Binding Rune, Glyph Network, Runic Cascade, Ensnaring Web, Fate Weaver, Maze of Mirrors. Inscribe brings the glyph-cipher grammar into play.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Inscribe | C | 1 mana, Studied: Discard a card from your hand. Prepare a glyph within 3 that resolves that card's bottom half on the enemy that triggers it. | 1 mana, Reflex: Gain 1 Weave. Draw 1 card. |
| Tripwire Sentence | C | 1 mana, Studied: Prepare linked glyphs on 2 adjacent tiles within 3. When an enemy enters either: 3 damage and its movement ends. | 1 mana, Reflex: Compel target enemy within 3 to walk 1 tile. |
| Seven-Layer Ward | R | 3 mana, Studied: Prepare a glyph within 4 with seven layers. Each trigger deals 3 damage and peels one layer; it remains until all seven are gone. | 2 mana, Reflex: Trigger every glyph you control once, without consuming them. |

### B. The Geas-Binder (names that punish choices)
Existing cards that fit: Geas (the template), Mana Tithe, Hex Mark.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Oath-Breaker's Price | C | 1 mana, Studied: Name an enemy for 2 turns: if it attacks, it takes 5 damage. Gain 1 Weave. | 1 mana, Reflex: Deal 3 damage, or 6 if the target is Named. |
| Forbidden Word | U | 2 mana, Studied: Name an enemy caster for 2 turns: if it casts, the spell lands on its own tile instead. | 1 mana, Reflex: If a Named enemy broke its condition this round, gain 2 Weave. |
| Terms and Conditions | U | 2 mana, Studied: Name every enemy within 2 of the target for 1 turn: whichever acts first takes 6 damage. | 1 mana, Reflex: When a Named enemy breaks its condition, draw 1 card. |
| The Price Compounds | R | 3 mana, Studied: For the rest of the fight, each time a Named enemy breaks its condition, its Name lasts 1 more turn and its penalty grows by 2. | 2 mana, Reflex: Name an enemy for 2 turns: each time it moves, attacks or casts, it takes 4 damage. |

### C. The Puppeteer (who and where)
Combines with Chronomancer: Defer an attack, then compel an enemy to walk onto its locked tile.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Puppet's Errand | C | 1 mana, Studied: Compel target enemy to walk up to 3 tiles along a path you choose. | 1 mana, Reflex: Gain 3 shield. Gain 1 Weave. |
| Speak It Wrongly | U | 2 mana, Studied: Name an enemy for 1 turn: its next attack's locked tile moves onto the nearest other enemy. | 1 mana, Reflex: Compel target enemy to walk 1 tile. |
| Borrowed Will | R | 3 mana, Studied: Take control of a non-elite enemy for its next activation: you choose its movement and its attack's locked tile. Uses `DominateAura`. | 2 mana, Reflex: Name an enemy for 1 turn: it can't target you (it must pick another unit). |

### D. The Benefactor (enchanting allies)
Enchanter supports **units**; Arcanist supports **spells**; Chronomancer supports **durations**.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Name of Courage | C | 1 mana, Studied: Name an ally for 3 turns: +2 damage, immune to Weakened. | 1 mana, Reflex: Gain 1 Weave per Named unit (max 3). |
| Name of Warding | U | 2 mana, Studied: Name an ally for 3 turns: whenever it's attacked, the attacker is Weakened for 1 turn and you gain 1 Weave. | 1 mana, Reflex: Move a Name from one ally to another. |
| Litany of Names | U | 3 mana, Studied: Name every ally for 2 turns: each one's first card each turn costs 1 less. | 2 mana, Reflex: Each Named ally gains shield equal to twice your Weave. |

### Legendary (Regalia candidate)

| Card | Top | Bottom |
|---|---|---|
| The Seventh Name | 4 mana, Studied: For the rest of the fight, your Names last 1 extra turn, and Naming an enemy also prepares a glyph beneath it. | 3 mana, Reflex: Name every enemy for 1 turn: each takes 4 damage whenever it moves, attacks or casts. |

## 4. Final text for the existing 22 cards

| Card | Top | Bottom |
|---|---|---|
| Binding Chains (U) | **Name an enemy for 2 turns: if it attacks, the attack deals half damage and it takes 3. Gain 1 Weave.** | keep |
| Binding Rune (C) | **Prepare a glyph within 3. An enemy here at the start of its turn takes 3 damage, and 3 more if it leaves this turn. Lasts 2 turns.** | keep |
| Charm Drift (C) | **Compel target enemy to walk 2 tiles in a direction you choose. Walking onto your glyph triggers it.** | keep |
| Compel (C) | **Compel target enemy to walk up to 2 tiles toward you.** | keep |
| Contingency Glyph (U) | keep | **Gain 1 Weave. Draw 1 card.** |
| Dispel Walk (C) | keep | keep |
| Dominion (R) | **Name every enemy within 2 of the target for 1 turn: each that moves or attacks takes 4 damage. Gain 2 Weave.** | keep |
| Ensnaring Web (U) | keep | keep |
| Fate Weaver (R) | keep | keep |
| Geas (U) | keep | keep |
| Glyph Network (R) | keep | keep |
| Hex Mark (C) | keep | keep |
| Mana Tithe (U) | keep | keep |
| Maze of Mirrors (R) | keep | keep |
| Mirror Ward (U) | keep | keep |
| Runic Cascade (U) | keep | keep |
| Runic Trap (C) | keep | keep |
| Snare Glyph (C) | **Prepare a glyph on a tile within 3. When an enemy enters: it takes 4 damage and its movement ends.** | keep |
| Sovereign Will (L) | keep | keep |
| **The Architecture** (L), renamed from The Grand Design | keep | keep |
| The Seventh Layer (R) | keep (the one rare lockdown) | **Swap the locked tiles of two enemy attacks.** |
| Warding Step (C) | keep | keep |

**Starter deck:** unchanged. Compel ×2 and Charm Drift teach compelled walking in the first fight.
**Pool:** 36 cards, roughly 13 C / 12 U / 8 R / 3 L.

## 5. Build order
1. `compel_walk` plus path preview; convert Compel and Charm Drift.
2. Name conditions, the `NameBroken` event, and condition text on nameplates.
3. The Weave changes.
4. Rewording (§4) and the rename; then new cards by archetype: Geas-Binder, Puppeteer, Benefactor, Wardwright.
5. Register triggers: first Name, first break, first compelled walk (`docs/the_register_v1.md` §5).
