# Class identity: Adept and Fundamentals v1

**Status:** Ruled 2026-10-02 (Magos):
- **The Adept drafts again.** This reverses the 2026-07-10 "the Adept never drafts" ruling.
- **The current Adept cards split** into the Fundamentals (neutral) pool and a new Adept-only pool.
- **Breadth is the Adept's engine.**

**Ruled again 2026-12-28 (Magos: "Build it as recommended") and built.** Section 9 is the record. Where it differs from sections 1 to 8, section 9 wins.

Closes the class identity pass (`docs/class_identity_*_v1.md`). Extends the verb ownership table in `docs/class_identity_elementalist_v1.md` §0 and the four-way split in `docs/class_identity_arcanist_v1.md` §1.

## 1. Identity

**Fundamentals:** the common curriculum every school learns. Fair rate, no school riders (`starter_deck_redesign_v1_1` §14a, unchanged).

**Adept:** the undeclared generalist, and **the party's glue**. It plays from many schools, cashes in its allies' board state, and is paid for breadth rather than depth.

**Fundamentals own:**
- Negate (Counterspell; the four-way split's "negate")
- Damaging attackers (thorns: Riposte)
- Revealing *current* intents (Chronomancer reads ahead)
- Flat heals
- Basic small pushes
- Basic scry (shared with Chronomancer)
- Mana and draw

**Rule:** Fundamentals may hold basic, rider-less versions of any verb **except** the school signatures: reactions, Defer and Advance, Pen, Names and glyphs, growth and woad, memorials and the Tally, constructs and parts.

**Adept owns:** Breadth, and supporting allies across schools (Study Partner, Group Study, Office Hours).

**Never (both pools):** traps; any school signature verb; a legendary. The Adept's milestone reward is the conferral itself (narrative frame §9.8).

## 2. Pools

| Pool | Cards | Who drafts it |
|---|---|---|
| Fundamentals | The current 24 Adept cards (one rework, §5) | Every school's last draft slot (unchanged); the Adept's slots 1–2 |
| Adept-only | 10 new cards (§4) | The Adept's slots 1–2 only |
| Off-school | Cards from schools the guild is **Fluent** in, passing the personal-counter filter (§3b) | The Adept's slot 3 only |

**Data:** add `"pool": "fundamentals" | "adept"` to Adept-school card JSON. Every other school's neutral slot reads `fundamentals` only.

## 3. The Adept draft (reverses "never drafts")

### 3a. Slots

| Slot | Offers |
|---|---|
| 1–2 | Fundamentals or Adept cards |
| 3 | An off-school card from a Fluent school. Before any school is Fluent (the early first cycle), slot 3 offers Fundamentals. |

- **The Academy stipend** (doubled splinters) is **removed**. The +1 max mana stays.
- **Why:** every guild starts as an Adept, so without drafting the first cycle has no deck growth during the run. That is the biggest retention risk in the game.
- **It honours the organizing law** (off-school rewards pay in mastery): SchoolMastery and Fluency are what earn the Adept access to a school.

### 3b. The personal-counter filter
- **Board-state engines are shared** by the party: imbued tiles and reactions, growth, glyphs, Names, memorials, constructs, Links.
- **Personal counters are not:** Charge, Foresight and Overdraft, Wilding, Weave, Grief, Heat, Schematics, Elementalist attunement, the Register's leaf.
- **A card is offered in slot 3 only if neither half references a personal counter.** On current data that is **111 of 173** off-school cards (only 24 have both halves free of *any* school engine, which is why the narrower filter was rejected). The count shifts after each class's rework.
- **Derived from effect types,** not card text: `gain_charge`, `spend_charge`, `gain_foresight`, `gain_wilding`, `gain_weave`, `gain_grief`, Heat and Schematics effects, `pen` and so on mark a card as excluded. No hand-tagging.
- **The draft card shows what it needs** from the board, e.g. "Needs memorials (Necromancer ally)".

### 3c. Board-state defaults for non-owners
Off-school board cards cast by an Adept, or granted as signature spells to another school, need a fallback when the caster has no matching attunement. For example, a construct cap of 2 for non-Tinkers (`docs/class_identity_tinker_v1.md` §2d). Each school's engine owner supplies a default.

## 4. Breadth (the Adept's engine)
- **The count:** distinct schools among the cards played this turn. Fundamentals and Adept cards count as one school (Adept).
- **UI:** a row of school sigils on the HUD, lit as each school is played (reuses the card-face sigils).
- **No passive tiers.** Adept cards read the count.

### Adept-only cards (10)

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Cross-Examination | C | 1 mana, Studied: Deal 2 damage per different school among the cards you've played this turn (minimum 2). | 1 mana, Reflex: Draw until you draw a card from a school you haven't played this turn (max 3 cards). |
| Common Ground | C | 1 mana, Studied: Deal 4 damage, or 7 if an ally of another school is adjacent to the target. | 1 mana, Reflex: Gain 3 shield, +2 per different school among your allies within 2. |
| Office Hours | C | 1 mana, Studied: Target ally gains 1 of its school's counter (not Grief; Grief comes only from loss). | 1 mana, Reflex: Move 2 tiles. Gain 2 shield. |
| Pop Quiz | C | 1 mana, Reflex: If you've played cards from 3 or more schools this turn, negate target enemy's next attack. | 1 mana, Studied: Reveal the current intents of every enemy within 4. |
| Syllabus | U | 2 mana, Studied: Look at the top 5 cards. Take one card of each school among them; the rest go to the bottom. | 1 mana, Reflex: Gain 1 mana per school in your hand (max 3). |
| Group Study | U | 2 mana, Studied: Each ally within 2 draws 1 card. | 1 mana, Reflex: Gain 1 mana per different school among allies within 3 (max 2). |
| Study Partner | U | 1 mana, Studied: Target ally within 3: the next card it plays this turn from a school that's in your hand costs 1 less. | 1 mana, Reflex: Gain 3 shield. |
| Lecture Circuit | U | 2 mana, Studied: Deal 3 damage to a target, then 3 to a further target for each additional school you've played this turn (max 3 extra). | 1 mana, Reflex: Move 2 tiles. |
| Recital of Forms | R | 3 mana, Studied: For the rest of the fight, your first card from each school each turn costs 1 less. | 2 mana, Reflex: Draw 2 cards. |
| Undeclared | R | 3 mana, Studied: For the rest of the fight, whenever you play a card from a school you haven't played yet this fight, draw 1 card and gain 2 shield. | 2 mana, Reflex: Shuffle your hand into your deck, then draw that many plus 1. |

## 5. Fundamentals changes
- **Rote Glyph** (top): **Deal 3 damage. The target is Slowed for 1 turn.** It placed a glyph trap (Enchanter's verb). Its bottom half (Mark) is unchanged; its ladder needs its tier text updated.
- Everything else is unchanged.

## 6. Upgrades (checked 2026-10-02)
- **The Fundamentals ladders are this pool's unique feature** ("drilled fundamentals", 2026-07-10): 22 of the 24 cards have full ladders that climb to a **named perfected form** (The Perfect Missile, Killing Form, Absolute Denial, Worldbreaker…). Appraise and Invigilation stop at tier 1.
- **Live bug:** `CardUpgradeScreen` stops every Adept-school card at 1/1 (`isGeneric` early return: "Generic cards cannot be further refined."). **None of the perfected forms are reachable in play.** The ladders use the same half-track format as every school, so removing the early return opens them. Patch: `fundamentals_ladders_unlock.patch` (removes the block and the now-unused `isGeneric` local). Not compiled.
- **The split does not affect upgrades.** Fundamentals keep their ladders in every deck that drafts them. The 10 Adept-only cards need ladders in the same drilled style (one perfected form each, ~50 tier entries). Off-school cards in an Adept deck keep their own school's ladders.
- **Appraise and Invigilation** need their ladders completed.

## 7. Signature tie-in
An Adept guild's signature library ends up holding cards from many schools. Allied wizards of those schools can use them with their full engines, so the Adept Administrator is the natural librarian for a mixed party. No new code beyond §3c.

## 8. Build order
1. Apply the ladder unlock patch; complete the Appraise and Invigilation ladders; apply the Rote Glyph rework.
2. The `pool` flag; neutral slot reads `fundamentals`.
3. The Adept draft: slots, Fluency gate, the effect-type filter, "needs" labels; remove the stipend.
4. The Breadth tracker and sigil row; the 10 Adept-only cards with drilled ladders.
5. Board-state defaults for non-owners (§3c), one per engine.
6. Register triggers: first Adept draft with an off-school offer, first Breadth 3.

## 9. As ruled and built, 2026-12-28

Magos asked for a plan ("I don't have a plan for the adept"), and ruled all five
recommendations in it. The numbers are estimates and have not been played.

### 9a. Rulings that change this spec

1. **Breadth counts the whole party's cards**, not only the Adept's own. Alone,
   an Adept almost never reaches 3 schools in a turn. The card being cast
   counts. It resets when your turn starts, so a Reflex card on the enemy's turn
   still reads your last turn. Fundamentals and Adept cards are one school.
2. **The off-school slot opens early.** A school is open when an arcane
   companion of that school is in the active party, or when the guild has
   8 mastery in it (`SchoolMasteryService.DeclarableThreshold`). Fluency
   (60 mastery) cannot be reached in one timeline. While no school is open the
   slot offers an Adept card.
3. **The filter reads both halves.** A card is left out if either half needs,
   spends or gains a resource only its own school has.
4. **The ten cards below** replace the table in section 4, with five upgrade
   steps each. Office Hours became Private Tuition.
5. **No Legendary.**

### 9b. The cards

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Cross-Examination | C | **Cross-Examination** (1, Studied): Deal 2 damage for each school your party has played from this turn (at least 4). | **Follow-Up Question** (1, Reflex): Look at the top 4 cards of your deck. Keep 1 from a school your party has not played from this turn. The rest go to the bottom. |
| Common Ground | C | **Common Ground** (1, Studied): Deal 4 damage, or 7 if an ally is adjacent to the target. | **Quorum** (1, Reflex): Gain 3 shield, plus 2 for each ally within 2 (max 7). |
| Private Tuition | C | **Private Tuition** (1, Studied): Target ally gains 1 of its school's resource. A Necromancer, or an ally with no resource, gains 4 shield instead. | **House Call** (1, Studied): Allies adjacent to you gain 3 shield. Move 2 tiles. |
| Study Partner | C | **Study Partner** (1, Studied): Target ally's next card this turn costs 1 less, or 2 less if you hold or have played a card of the same school this turn. Requires an ally who plays cards. | **Buddy System** (1, Reflex): You and target ally each gain 3 shield. |
| Pop Quiz | U | **Pop Quiz** (1, Reflex): If your party has played from 3 or more schools this turn, negate target enemy's next action. Otherwise it is Weakened for 1 turn. | **Read the Room** (1, Studied): Reveal every enemy's intent this turn. Draw 1 card. |
| Syllabus | U | **Syllabus** (2, Studied): Look at the top 5 cards of your deck. Keep 1 of each school. The rest go to the bottom. | **Course Credits** (1, Reflex): Gain 1 mana for each different school in your hand (max 3). |
| Group Study | U | **Group Study** (1, Studied): You and each ally within 3 draw 1 card. An ally with no deck gains 3 shield instead. | **Shared Notes** (1, Reflex): Target ally gains 2 mana. An ally with no deck gains 4 shield instead. |
| Lecture Circuit | U | **Lecture Circuit** (2, Studied): Deal 5 damage. For each other school your party has played from this turn, deal 4 damage to another enemy within 3 of the target (max 3 enemies). | **Travel Day** (1, Studied): Move 3 tiles. |
| Recital of Forms | R | **Recital of Forms** (3, Studied): For the rest of the fight, your first card from each school each turn costs 1 less. | **Encore** (2, Reflex): Draw 3 cards. |
| Undeclared | R | **Undeclared** (3, Studied): For the rest of the fight, the first time each turn your party has played from 3 schools, draw 2 cards and gain 3 shield. | **Change of Major** (2, Reflex): Shuffle your hand into your deck. Draw that many cards plus 1. |

The upgrade steps are in the card files. Appraise and Invigilation now have full
ladders as well.

### 9c. The off-school slot in the code

- `Scripts/Cards/OffSchoolCards.cs` holds the rules. An open school is picked
  first, each equally likely, then a card by rarity weight.
- The filter reads the rules text for the names of the resources, plus a short
  list of effect types whose text names none. The text is what the player
  reads, and `--verify-cards` already holds text and effects together. No card
  is tagged by hand. On 2026-12-28, 118 of 238 ready cards pass. The Arcanist
  has only 5, because nearly all of its cards touch Charge.
- The draft shows "Needs memorials", or "Bottom half needs glyphs", under an
  off-school card. A line that only adds a bonus is not a need.
- A party without a Tinker can keep 2 constructs. That came with the Tinker
  redesign (`docs/class_identity_tinker_v1.md`) and covers the Adept. For every
  school, a deploy card cast at the limit is now refused and costs nothing. It
  used to be paid for and do nothing.

### 9d. Working choices (Claude's, not ruled)

- "Target ally" on these cards never means yourself. Spirits and constructs are
  not allies here.
- The cards say "schools your party has played from this turn". The word Breadth
  is only on the row of symbols in the fight.
- Study Partner refuses an ally who has no deck.
- Undeclared pays nothing in the turn it is cast if the party had already
  reached 3 schools.
- Recital of Forms and Undeclared can each be cast once per fight.
- House Call shields before you move. One Front shields the ally with the least
  HP beside the target.
- Private Tuition gives an Elementalist attunement in its highest element, and a
  Tinker Schematics.
- Cards cast from items do not count for Breadth.
- A guild of another school can still learn an Adept-only Rare at the Library.
- An upgrade step on an off-school card may add its school's resource. That part
  does nothing for an Adept.

### 9e. Not built

- The Register's two lines (section 8, step 6).
- A default for each engine beyond constructs (section 3c). The filter leaves
  out the cards that would need one.
