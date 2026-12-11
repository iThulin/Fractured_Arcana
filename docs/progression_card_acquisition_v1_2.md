# Progression & Card Acquisition — v1.2 amendments (CANONICAL)

**Status:** Canonical as of 2026-08-04, user-ruled. Amends
`docs/progression_card_acquisition_v1.md` and sits alongside
`docs/progression_card_acquisition_v1_1.md`. Where these conflict, the highest
version number wins for the sections it names.

v1.2 covers one idea: **knowledge is permanent; power is not — and two systems had
it backwards.**

---

## B1 — The premise that started this was wrong, and the correction inverts it

The proposal was that card mastery already produces natural progression, so the
system needed less. Verified against the live tree, three parts of that were false:

1. **There is no card creation system.** `PlayerSession.CardSlotCost` (30 gold) is
   the price to *slot* an owned card into the active deck (`DeckEditorUi.MoveCard`),
   not to mint one. Discovery made a blueprint *offerable in a draft*; there was no
   path from "discovered" to "owned."
2. **Nothing carried upgrades to a new copy.** Every `new OwnedCard` in the codebase
   set `TopTier = 0, BotTier = 0`. Upgrades were strictly per-instance.
3. **Cast mastery was wiped every cycle.** `CastMasteryTracker` incremented
   `OwnedCard.CastCount`, a field on `PlayerDeckSave` → `CycleState.PlayerDeck`,
   which `BeginNewCycle` replaces wholesale. `CardMasteryThresholds` gates upgrade
   points on that count — so **every cycle the player re-cast a card 10/20/35 times
   to re-earn points they had already earned in a lost timeline.**

The system described as the reason not to build more progression was the strongest
argument for it. The *shape* was right; it just wasn't built, and the part that was
got deleted every few hours.

---

## B2 — Card mastery moves to the loom

`EternalLedger.CardMastery` : `Dictionary<string, CardMasteryRecord>`, where the
record holds lifetime `Casts` and the high-water `BestTopTier` / `BestBotTier` /
`BestPointsSpent`.

- `CastMasteryTracker` records to the ledger **first and unconditionally**, before
  the per-copy path — so casts of cards with no owned copy (companion-contributed
  cards) now count too.
- Both upgrade gates in `CardUpgradeScreen` read `CardMasteryService.Casts`, which
  takes the **max** of the permanent record and the per-copy counter. No existing
  save goes backwards.
- Both purchase paths call `RecordTiers`, which is monotonic — disenchanting or
  losing a copy never costs the ceiling you proved.
- `AbsorbOwnedCopies` folds an existing save's per-copy numbers in on load and again
  before every cycle swap. Casts absorb by **max, never sum** — summing would
  double-count on every call and re-inflate forever.

Splinters are still spent per copy. What persists is the *right* to spend them and
the ceiling you have reached.

---

## B3 — Spell knowledge moves to the loom

`EternalLedger.KnownSpellIds`. `GrimoireState.KnownSpellIds` stays as the per-cycle
working list — **all ~22 existing read sites are untouched** — and is re-seeded from
the ledger at cycle start instead of starting empty.

`SpellKnowledgeService.Sync` reconciles both directions and is idempotent:
cycle→ledger runs first (the grandfather leg, so a pre-existing save's spells are
captured before anything reseeds), then ledger→cycle (the re-seed). Called on load,
before the cycle swap, and after the new cycle exists.

**Correctly still cycle-scoped:** `PreparedSpellIds` (a loadout), `ScrollInventory`
(consumable stock), Essence, per-expedition cast caps, beacons. Knowledge persists;
preparation and resources do not.

**This amends `overworld_spell_system_v1_1` §5/§13** and the `CycleState` comment
*"Spell knowledge is timeline knowledge — dies with the cycle."* That ruling put
knowledge on the timeline layer while lore and card blueprints sat on the permanent
one — a straight contradiction of `progression_persistence_model_v1` §2. S4 had also
removed the starting seed, so a fresh timeline knew **nothing**.

---

## B4 — Minting: the Library research verb, finally built

v1 §8 flagged the deterministic conversion as the omission that would generate the
most complaints: *"a player chasing an archetype is hostage to RNG across multiple
cycles… the difference between 'slow reveal' and 'grind'."* Minting is that verb.

**Where:** the Arcane Library's card detail panel — it already lists every blueprint
in the game. The card goes to the **stash**, not the active deck; slotting is still
the separate gold cost.

**The cap is the safety design.** Mints per cycle = the Arcane Library's tier
(1/2/3, and 0 without one), stored on `CycleState.MintsThisCycle`. Unbounded minting
would make the post-combat draft pointless and the reseed cosmetic — you would
rebuild your best deck in ten minutes and the roguelite loop would flatten. Bounded,
it converts the reseed from a **power** reset into a **deck-building** reset.

**The price charges full freight for the tiers**, read directly from
`CardUpgradeScreen.CardUpgradeCosts` so the two can never drift:

> `mint = rarityBase + (what the Scriptorum would charge to reach those tiers)`

Rarity base: Common 20, Uncommon 35, Rare 60. **Legendaries are not mintable** — they
are Regalia, and letting the Library print them would undo §6a through the back door.
(The rarity check runs *before* the discovery check, which matters: `RegaliaService`
deliberately adds Legendary ids to `UnlockedCardBlueprintIds`.)

Tier ceiling: the Scriptorum's `card_upgrade_stage_N` flags. Minting reproduces
mastery; it does not bypass the building that grants tiers.

**Two options per card** — mastered, and plain at base. Without the base option a
player who took a card to 3/3 could price themselves out of ever copying it, so
mastery would make a card *more* expensive to own. That is backwards.

### B4a — Why the price is what it is

Charging rarity alone (the first draft) sold a mastered 3/3 Common for 20✦ against
the **115✦** it costs to upgrade one by hand — an 83% discount on the whole upgrade
economy, three times a cycle, forever. It also made **mint→disenchant net-positive**
on Commons: a minted 3/3 has `PointsSpent = 5`, disenchanting for `3 + 5×4 = 23`
against a 20✦ mint. The cap became a free-reroll budget rather than a cost.

Verified after the fix — every rarity, every tier, strictly loss-making:

| | 0/0 | 1/1 | 3/3 | 4/4 |
| --- | --- | --- | --- | --- |
| **Common** mint / disenchant | 20 / 3 | 35 / 7 | 135 / 23 | 225 / 31 |
| **Uncommon** | 35 / 6 | 50 / 10 | 150 / 26 | 240 / 34 |
| **Rare** | 60 / 12 | 75 / 16 | 175 / 32 | 265 / 40 |

---

## B4b — Tuition is wired (2026-08-04)

`PointsTuition = 2` is now awarded at `ExpeditionManager`'s negotiation-return, where
a Cordial close teaches a spell. **Being taught by someone of a school is the only
acquisition route that pays SchoolMastery** — finding a working in a ruin, or hearing
one from the dead, is discovery rather than instruction and awards nothing.

Two properties worth recording, because they are why the number can stay at 2:

- **Unfarmable by construction.** `SpellAcquisition.Learn` returns false for anything
  already known, and B3 made spell knowledge permanent — so each spell can pay
  tuition exactly **once, ever, across every timeline.** The permanence change closed
  the farm before it existed.
- **"General" spells pay nothing.** The four Generals carry `School = "General"`,
  which is not a `CardSchool` member, so the `TryParse` guard filters them.

The loop this creates is the point: sweet-talk a Necromancer scholar into teaching
you at a cordial table, and you are two points closer to declaring Necromancer.
Negotiation now feeds the faculty gate.

Note the row in v1 §4 read "learn a **card** of school X via negotiation tuition."
What is built is **spell** tuition — same fiction, and the live funnel — so the award
hangs off that. Card tuition (§8, "Negotiate → tuition") is still unbuilt.

---

## B5 — Third "mastery" in the codebase

Now unavoidable, so it is a naming law:

| Name | Scope | Gates |
| --- | --- | --- |
| **CardMastery** | per blueprint, permanent | upgrade points, mint tier |
| **SchoolMastery** | per school, permanent | Fluency, Communion, declaration |
| **CastMastery** (`CastMasteryTracker`) | per owned copy, cycle-scoped | nothing now — shadowed by CardMastery |

**Never write bare "mastery"** in code, comments, or docs. Every one of the three
services carries this warning in its header.

---

## B6 — Open

- **Playtest the mint cap.** 1–3 per cycle is a guess. If the draft still feels
  irrelevant, lower it before lowering the price; if archetype-chasing still feels
  like grind, raise the cap before making tiers cheaper. The price is anchored to the
  upgrade economy and should move last.
- ~~**`PointsMarginalia`** remains uncalled.~~ **CLOSED 2026-08-04, same day** — the
  Marginalia is built and ruled: see `docs/marginalia_spec_v1.md` (canonical) and
  `claude/session_log_2026-08-04_marginalia_impl.md`. Families = the 8 archmage
  factions; `DeedCounts` hosts `marginalia_kill_<family>` as predicted here;
  thresholds 8/12/20 and SchoolMastery pay 2/3/5 scale with the unlocked card's
  rarity (the flat `PointsMarginalia = 1` is replaced by three constants); 8 cards
  authored; settlement lives in `ProgressionSweep.SweepMarginalia`.
- Nothing in v1.2 is compiler-verified. See the session log. (The Marginalia build
  is likewise uncompiled — its spec §6 carries the first-launch checklist.)
