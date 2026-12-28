# Class identity: Arcanist v1

**Status:** Ruled 2026-10-02 (Magos): the Bench is accepted as the combat form of **the Register**, the guild-wide babbling book (§2, Option B; full design in `docs/the_register_v1.md`); the four-way split for answering enemy spells is cross-school law (§1); Living Spell is reworked; dependencies are specced in §5. Extends the verb ownership table in `docs/class_identity_elementalist_v1.md` §0.

## 1. Identity

**In one line:** the Arcanist edits spells while they're being cast. It changes their shape, their content and how many times they happen, for its own spells, its allies' and its enemies'.

Source: Aurel Pendry, the Reviser. *"A fire spell passes through the room and he lets it pass. A moment later, in a way nobody can quite trace, it is still burning."*

**The four ways to answer an enemy spell (RULED, cross-school law):**

| School | What it does to an enemy spell |
|---|---|
| Fundamentals / Adept | Negates it entirely |
| Chronomancer | Changes **when** it lands |
| Enchanter | Changes **who** it hits |
| Arcanist | Changes **what it does**: removes a rider, reduces it, or steals it |

**Owns:** copying a spell now; metamagic (area, range, number of targets); rewarding many spells cast in one turn; Charge; structures that bend spells; the Register's leaves (its card zone).

**Never does:** traps; scry; the discard pile; push or pull; redirecting a spell to a different target; paying HP as a cost. HP costs belong to Chronomancer (Overdrawn) and Necromancer (Martyr). Charge overflow stays as card draw, as it is now.

**Structure rule:** Arcanist structures never attack by themselves; they only change spells that pass through or near them. The Register's leaves are not structures (§2).

## 2. The Register's leaves (the Bench)

The babbling book is **the Register** (ruled guild-wide, Option B). This section covers only its combat form for Arcanists; everything else is in `docs/the_register_v1.md`.

### 2a. Leaves
- When the guild declares Arcanist, the Register lends a **leaf** to every Arcanist wizard: the player's wizard and any Arcanist companion, so field parties without the Administrator keep the mechanic.
- A leaf has **3 open pages**. **Pen** is the card keyword: "Pen a card" moves it from hand or deck onto an open page, face up.
- Cast either half of a penned card by paying its mana **plus 1 Charge**. The card then goes to the discard pile.
- Pages carry over between turns and return to the deck after the fight.

### 2b. Babble (it can't finish a sentence, so it keeps starting them)
- At the end of your turn, if all 3 pages are full, the leaf **recites the oldest page's top half for free** at the nearest legal target: the nearest enemy for a hostile half, you for a self half, the lowest-HP ally for an ally half. That card is then **exiled for the rest of the fight**.
- **The trade:** a free cast now versus losing the card for the fight.
- **Telegraphed:** when the pages are full, the oldest page glows "about to babble", and the end-turn preview shows the recital and its target.
- Rapid Notation's bottom half triggers a recital on demand.

### 2c. Memorized page (the Living Spell rework)
Infinity Loop's bottom half memorizes a spell onto a **fourth page**, which is permanent for the fight. At the end of each of your turns the leaf recites its top half at the nearest enemy for 1 Charge (skipped if you have none). No structure attacks on its own.

### 2d. Voice in combat
Uses the Register's bark system (`docs/the_register_v1.md` §4). Combat triggers: penning a card, a babble, a recital, overflow, and combos it can comment on.

## 3. Archetypes and new cards (14; pool 24 → 38)

### A. The Cascade (many spells per turn, copy now)
Existing cards that fit: Mana Conduit, Replicate, Second Verse, Spell Storm, Spell Weave, Warding Theorem.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Rapid Notation | C | 1 mana, Studied: Deal 3 damage. If this is your 3rd or later spell this turn, deal 6 instead and gain 1 Charge. | 0 mana, Reflex: Your leaf recites its oldest page's top half now, for free. That card is exiled for the fight. |
| Run-On Sentence | U | 2 mana, Studied: Deal 2 damage per spell you have cast this turn to the target, then the same to the nearest other enemy. | 1 mana, Reflex: Pen a card from your hand. Draw 1 card. |

### B. The Reviser (metamagic on your spells and your allies')
Existing cards that fit: Spell Stitch, Arcane Echo, Mana Vortex.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Widen | C | 1 mana, Studied: Your next single-target spell this turn also hits every enemy adjacent to its target. Gain 1 Charge. | 1 mana, Reflex: Deal 4 damage. |
| Extend | C | 1 mana, Studied: Your next spell this turn gains +3 range and ignores line of sight. | 1 mana, Reflex: Gain 3 shield. Gain 1 Charge. |
| Twin Cast | U | 2 mana, Studied: Your next single-target spell this turn targets two units, each taking 60% of its value (rounded up). | 1 mana, Reflex: Deal 5 damage. |
| Peer Review | U | 1 mana, Reflex: The next spell an ally casts within 3 of you this round gains +3 damage and is Widened. | 1 mana, Reflex: When an ally casts a spell within 3 of you this round, gain 1 Charge and draw 1 card. |

### C. The Annotator (editing enemy spells)

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Strike the Clause | C | 1 mana, Reflex: Target enemy's next attack loses its rider (status, push, imbue or area). Only its damage remains. | 1 mana, Studied: Deal 4 damage. If the target has a buff, gain 1 Charge. |
| Purloin | U | 2 mana, Studied: Steal target enemy caster's telegraphed spell. It doesn't land; instead you cast it this turn, centred on a tile within 4 that you choose. | 1 mana, Reflex: That enemy's next spell costs 2 more. |
| Red Ink | U | 1 mana, Reflex: When an enemy spell resolves within 3 of you, reduce its damage by 4 and gain Charge equal to the amount reduced. | 2 mana, Studied: Deal 5 damage. |
| The Humane Clause | R | 3 mana, Studied: Your next spell this turn ignores its drawbacks (self-damage, damage to allies, Overdrawn, Rooted, Charge lockout). | 2 mana, Reflex: Strip every buff from target enemy. Gain 1 Charge per buff stripped. |

### D. The Architect (structures that bend spells)
Existing cards that fit: Disintegrate's Nexus, Spell Prism, Magnum Opus's Singularity Crystal.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Focus Stone | C | 1 mana, Studied: Raise a Focus Stone within 2 (HP 6). Spells you cast while adjacent to it gain +1 range and +1 damage. | 1 mana, Reflex: If you are adjacent to one of your structures, gain 2 Charge. |
| Mirror Plane | U | 2 mana, Studied: Raise a Mirror Plane (HP 8) across 2 tiles within 3. Your bolt spells that hit it bounce to the nearest enemy behind it with +2 damage. | 1 mana, Reflex: Deal 4 damage, +3 if the bolt passes adjacent to one of your structures. |
| Grand Apparatus | R | 3 mana, Studied: Raise the Apparatus (HP 15). While it stands, gain 1 Charge at the start of your turn for each structure you control (max 3). | 1 mana, Reflex: Move each of your structures up to 2 tiles. |

### Legendary (Regalia candidate)

| Card | Top | Bottom |
|---|---|---|
| The Revised Edition | 4 mana, Studied: For the rest of the fight, whenever any spell (an ally's or an enemy's) resolves within 3 of you, you may pay 1 Charge to cast a copy of its top half. | 3 mana, Reflex: Pen up to 3 cards from your hand. |

## 4. Final text for the existing 24 cards

Unchanged halves are marked "keep".

| Card | Top | Bottom |
|---|---|---|
| Arcane Barrage (U) | keep | keep |
| Arcane Echo (U) | keep | keep |
| Arcane Missile (C) | keep | keep |
| Cascade Bolt (C) | keep | **Spend 1 Charge. Draw 1 card.** |
| Counterweave (C) | keep | keep |
| Disintegrate (R) | keep | keep |
| Eldritch Catalyst (C) | **Your next spell this turn gains +2 damage per buff on its target.** | keep |
| Grimoire Dive (U) | **Reveal the top 4 cards. Pen 1; the rest go to the bottom. Gain 1 Charge per card bottomed.** | **Cast a half from your leaf without paying its Charge.** |
| Infinity Loop (R) | keep | **Memorize a spell from your hand onto your leaf's fourth page for the rest of the fight. At the end of each of your turns, the leaf recites its top half at the nearest enemy for 1 Charge (skipped if you have none).** |
| Magnum Opus (L) | keep | keep |
| Mana Conduit (C) | keep | keep |
| Mana Vortex (U) | keep (its zone changes spells, so it's allowed) | keep |
| Marginalia (C) | **Pen the top card of your deck. Gain 1 Charge.** | keep |
| Omniscience (L) | **Draw your entire deck. This turn, all spells cost 0. At end of turn, discard your hand and exile the first 3 cards you cast this turn.** | keep |
| Overcharge (U) | **Spend all Charge (min 2). Deal 5 damage per Charge spent to target. Your Charge can't increase until the end of your next turn.** (replaces the HP cost) | **Pen a card from your hand. Its top half costs no Charge to cast from your leaf.** |
| Replicate (U) | keep | keep |
| Repulsor Ring (C) | **Deal 4 damage to each enemy exactly 2 tiles from the aim point.** | **Gain 3 shield. Gain 1 Charge for each enemy exactly 2 tiles from you (max 3).** (2026-12-28, not ruled: the old text repeated Counterweave and Extend) |
| Second Verse (R) | keep | **Pen a card from your hand. Draw 1 card.** |
| Spell Fracture (U) | keep | **Raise a Focus Stone within 2 (HP 6). Spells you cast while adjacent to it gain +1 range and +1 damage.** |
| Spell Prism (R) | keep | **"Imbue a tile" becomes "Draw a casting circle on a tile"; otherwise unchanged.** |
| Spell Stitch (C) | keep | keep |
| Spell Storm (R) | keep | keep |
| Spell Weave (C) | keep | keep |
| Warding Glyph (C) | **Renamed Warding Theorem.** Text unchanged. | keep |

**Starter deck:** unchanged. Marginalia introduces the leaf in the first fight.
**Pool:** 38 cards, roughly 15 C / 13 U / 7 R / 3 L.

## 5. Dependencies (checked against `main` 3c424c9)

`EnemyIntent` carries `Kind` (Attack, RangedAttack, Channel, Release, Guard, Imbue, Shove), `TargetTile`, `ThreatTiles`, `Value`/`BaseValue`, `ImbueElement`, and `ShoveTiles`/`ShoveCollision`. Caster riders come from the unit's `CasterSpell` key, applied on release (`CombatManager.EnemyIntents.cs` ~2513): ember = burn, chrono = deeper slow, grave = poison, thorn = root, mind = stun, geas = bleeding, arclance = none. **An "enemy spell" means a Channel, Release or Imbue intent.** Melee and ranged attacks are not spells.

| Card | Needs | Cost |
|---|---|---|
| Strike the Clause | `bool RiderSuppressed` on `EnemyIntent`, checked at the caster-rider switch, in Shove execution (no movement), and in Imbue execution (no element written). | Small |
| Purloin | Valid targets: Channel/Release or Imbue intents. The stolen intent is removed and becomes a one-use cast: its `Value` in the same `ThreatTiles` shape re-centred within 4, with its rider mapped to the player-side status above. An Imbue writes its element in that shape instead. | Moderate |
| Red Ink | A hook in strike/release resolution reducing `Value` for spell intents resolving within 3 of the Arcanist. | Small |
| Peer Review, The Revised Edition | Ally and enemy cast events on the existing `AbilityCast` bus, plus the release hook for enemy spells. | Small |
| Widen, Extend, Twin Cast | Reuse the "next spell" modifier pattern (Spell Weave, Eldritch Catalyst, Arcane Echo). Twin needs a second target selector. | Small–moderate |
| Mirror Plane | A bounce hook on `delivery: bolt` targeting. | Moderate |
| The Register's leaf | A new zone in `UnitDeckData`, a page panel beside the hand, the babble step in `EndPlayerTurn`, and the end-turn preview. Barks come from the Register's shared system. | Moderate |
| Overcharge lockout | A `ChargeLockedUntil` field on `ArcaneAttunement`. | Small |

## 6. Build order
1. The leaf: zone, Pen, page casting, babble and preview. The bark system is built once, for the Register (`docs/the_register_v1.md` §6).
2. The Grimoire Dive, Marginalia, Second Verse, Overcharge, Infinity Loop and Cascade Bolt rewrites, since they depend on the leaf.
3. `RiderSuppressed`, the Red Ink hook, then Purloin.
4. The metamagic cards, then the structures.
