**Starter Deck Audit & Redesign — v1.1**

***v1.1 — 2026-07-10, end of session.** Sections 1–10 are the morning
audit and rulings, preserved as written (their speed vocabulary —
Sorcery/Instant/Reaction — predates the §13 cutover; read Sorcery as
STUDIED and Instant/Reaction as REFLEX). Sections 11–16 record
everything designed, ruled, implemented, and playtested since: the
reaction system, the Time Bank, the two-speed ruling, the Studied/Reflex
vocabulary, the Adept rework with the neutral commons pool, and the
Elementalist stone ruling. Deck lists in §5 are superseded where noted.*

***v1.0 — 2026-07-10.** Audited against the live working copy (staged
from D:\Development\Fractured Arcana this morning; the GitHub clone of
June 22 was materially stale and was not used). Every engine claim below
is cited to a file. All proposed deck changes are data-only
(Data/StarterDecks, Data/Cards) unless marked ENGINE. Two OPEN RULINGS
are flagged for your decision (§7, §8.5).*

**1. Purpose & Method**

The complaint under investigation: starter decks have identity but are
inconsistent, cannot interact with enemies, and in some cases cannot
play the game — the Chronomancer’s reactions never trigger, and there is
no targeted damage in the base deck. The audit confirms all three
complaints and locates each one precisely: one is an engine/content
contract violation (§3a), one is a content floor violation (§3b), and
one is a deck-plumbing problem misread as draw variance (§3c). §5 gives
revised 10-card lists per school; §6 gives the one new card the fix
requires; §7 and §8 order the engine work by leverage.

Method: all 162 card JSONs, all 7 starter lists, the bestiary, the
generic and conductor unit rosters, and the faction encounter tables
were parsed programmatically; the trigger bus, reaction gating, effect
registry, targeting, and deck-construction code paths were read
directly. Deck math was recomputed from the live JSON, not from memory
or docs.

**2. Combat Economy Baseline**

The numbers every deck must be tuned against (all verified in code):

- **Player wizard:** 20 HP, 3 mana (full refill each turn, no ramp), 3
  AP / move 3 (CombatManager.cs:2896-2911). School changes the deck and
  attunement only — never stats.

- **Hand:** refill to 5 at every player turn start (DrawToFull,
  UnitDeckData.cs:95). Deck = exactly the 10 starter cards; discard
  reshuffles when the draw pile empties; no fatigue. You therefore see
  your whole deck by turn 2–3 — every fight, every time.

- **Dual halves:** one half per play, that half’s mana cost, whole card
  discards on resolve. Sorcery = main phase only; Instant and Reaction
  are legal on your own turn too (RulesManager.cs:151).

- **Enemies:** telegraphed plan-then-execute AI dealing direct damage
  (EnemyIntents.cs). Skirmish = 2 units, battle = 3, siege = 4–5. The
  canonical early skirmish (covenant_watch) is Wizard (12 HP, 9 dmg,
  range 5, 2-turn channel) + Soldier (20 HP, 5 dmg melee): **32 HP to
  kill while taking 5–14 per round against your 20 HP.** A starter that
  cannot project ~8+ damage per turn by turn 2, or deny an enemy action,
  loses this fight on rate.

**3. The Three Systemic Failures**

**3a. Reaction speed is a promise the engine does not keep**

Engine truth (CombatManager.Triggers.cs, RulesManager.cs): the only
trigger events ever fired are **onDeath** (Deathburst) and
**onAllyDeath** (Requiem) — QueueDeathTriggers is the sole producer, and
the handler map implements exactly those two keys. onAttack, onStruck,
onSpawn, onTurnEnd, everyNRounds exist in the declared taxonomy
(UnitDefinition.cs:90) but are never queued anywhere. A reaction window
therefore opens **only when a unit dies carrying a Deathburst/Requiem**,
and only the conductor roster (Necromancer faction) has such units.
Ordinary enemy attacks, moves, channels, and releases push nothing onto
the stack — ever.

Two aggravating facts. First, **there is no trigger-matching field on
cards**: when a window opens, any Reaction-speed half that can pay its
mana is legal, regardless of what its rules text says it responds to
(UnitHoldsCastableReaction filters on Speed alone, Triggers.cs:428).
Second, the rules texts promise events that do not exist: "When an enemy
casts", "When an enemy targets you with a spell", "When an enemy moves
to attack an ally." **No enemy in the game casts a spell.** The generic
Wizard’s channel-release is a plain StrikeTile, not a stack cast; enemy
card-casting is explicitly out of v1 scope (archmage_unique_units v1.2
§1).

Consequence by school: the Chronomancer carries **9 of the game’s 14
Reaction halves** (Arcanist, Elementalist, Necromancer, Tinker have zero
— the "4 schools at 0" standing item). In its starter, 6 of 20 halves
are Reactions. Three of them (Misdirection top, Sidestep, Hinder) are
pure no-ops: castable on your own turn via the Sorcery-only timing rule,
but their redirect/postpone effects find no enemy spell or charge to act
on. The player reads "when an enemy casts: …", waits a whole fight for a
trigger that structurally cannot occur, and concludes — correctly — that
the deck does not play the game.

**3b. The interaction floor**

Counting damage-capable halves per starter (recomputed from live JSON):

|              |                    |                   |                     |                 |                                                       |
|--------------|--------------------|-------------------|---------------------|-----------------|-------------------------------------------------------|
| **Starter**  | **Dmg halves /20** | **Unit-targeted** | **Reaction halves** | **Draw/filter** | **Verdict**                                           |
| Arcanist     | 10                 | 10                | 0                   | 3               | Benchmark. Kills the skirmish turn 1–2.               |
| Elementalist | 10                 | 9                 | 0                   | 0               | Healthy; 3 halves are terrain-gated (§6b).            |
| Tinker       | 6                  | 5                 | 0                   | 4               | Workable; construct-conditional density high.         |
| Necromancer  | 6                  | 4                 | 0                   | 5               | Workable; HP-tax engine too steep (§6e).              |
| Enchanter    | 7                  | 1                 | 0                   | 3               | Below floor: damage exists but cannot be aimed.       |
| Druid        | 2                  | 2                 | 1                   | 2               | Below floor: 5 seed halves, no turn-1 pressure.       |
| Chronomancer | 2                  | 0                 | 6                   | 1               | Non-functional: zero targeted damage, 3 no-op halves. |

The contrast in play: Arcanist turn 1 (5 cards, 3 mana) routinely opens
Mana Conduit (0m, +2 mana) → Spell Weave (2m, 5 dmg, next spell −1/+2) →
Cascade Bolt (1m after discount, 9 dmg) → Arcane Missile (1m, 3 dmg):
**~17 damage turn 1** — the Wizard is dead before its channel releases
and the Soldier is half gone. Chronomancer’s entire deck output against
the same fight is Time Walk: 4 damage per turn to a fixed tile the enemy
must volunteer to stand on. Best case ~4/turn against 32 HP while taking
5–14/turn against 20. The fight is lost on rate before any decision is
made. This is the precise mechanical meaning of "unable to play the
game."

**3c. "Inconsistency" is prerequisite chains and plumbing, not draw
luck**

A 10-card deck with a 5-card refill hand has almost no draw variance —
you hold half your deck at all times and cycle it every 2–3 turns. What
reads as inconsistency is halves whose preconditions are not met when
drawn: growth stages (Druid: 4 payoff halves need living ground that
costs 2–3 seed casts to exist), glyphs (Enchanter: pushes, teleports,
Sigil Link, Glyph Bolt all reference glyphs), memorials (Necromancer:
Final Escort **cannot be cast at all** without a memorial, and the only
starter source is losing 4 of your 20 HP), constructs (Tinker: 9
conditional halves). The engine-school design is sound; the ratio of
setup to payoff inside a 10-card list is what’s off.

Three plumbing defects compound it (all verified in
CombatManager.cs:367-529):

- **Arcane companions fight with random piles.** Each non-martial
  companion gets CardDatabase.BuildRandomDeck(school, 10) — 10 uniformly
  random cards from the school’s whole pool, rares and legendaries
  included, duplicates allowed, different every fight. The code comments
  mark this a placeholder. Half your party’s decks are noise, and the
  player has no way to know that.

- **Companions dilute the archmage’s deck.** Each active companion’s 2
  contributedCardIds are appended to YOUR deck (a 3-companion party = 16
  cards, ≈60% school purity). Consistency degrades exactly when the
  player feels strongest.

- **The Adept school is unreachable.** All 22 Adept cards — including
  precisely the clean targeted damage the weak decks lack (Focused
  Strike 1m/6dmg, Magic Missile, Primer Bolt) — appear in no starter and
  cannot be drafted: GetDraftChoices filters on save.SelectedSchool
  (CardRewardScreen.cs:143). The only Adept cards that can ever enter
  play are Wren Holloway’s two contributed cards. A whole base-set
  safety valve is disconnected from every acquisition path. (Ruling
  needed — §8.5.)

**4. The Starter Deck Floor**

Rules applied to every revised list in §5. A starter may break one of
these deliberately; the current lists break four or five at once.

- **F1 — Aim:** ≥ 4 unit-targeted damage halves. The deck must be able
  to point removal at the Wizard before its release, every game.

- **F2 — Clock:** ≥ 8 expected damage per turn from turn 2 on, using 3
  mana, against the covenant_watch skirmish.

- **F3 — Setup ratio:** ≤ 4 of 20 halves may require board state that
  doesn’t exist at deploy; every setup half must be castable turn 1 and
  its payoff must arrive by turn 2.

- **F4 — No fiction:** zero Reaction halves whose stated trigger the
  engine never fires. Until the trigger bus grows past deaths (§7),
  starters carry at most 1 Reaction half, and only if it functions when
  cast proactively.

- **F5 — Closed loops:** every keyword resource generated in the deck
  (Foresight, Wilding, Weave, charge, Grief) must have at least one
  in-deck spender, and vice versa.

- **F6 — One free cantrip:** at least one 0–1 mana half that replaces
  itself (draw/filter), so no turn is ever fully dead.

**5. Per-School Diagnosis & Revised Lists**

Format: verdict, what actually happens in play, revised 10-card list,
and what changed. Card counts total 10 per list. Every card named exists
in Data/Cards today except the single new card specced in §6.

**5a. Chronomancer — rebuild (the deck that cannot play)**

**What happens in play:** you scry (Precognition), you look at intents
(Glimpse), you move (Stutter Step) — and then you have nothing to DO
with the information. Zero unit-targeted damage halves; the only damage
is Time Walk’s stationary-tile hit. Six Reaction halves, of which
Misdirection (both halves) and Hinder are structural no-ops (§3a), and
Borrowed Seconds / Ward of Hours only function because Reaction speed
happens to be castable on your own turn — with rules text that lies
about when they work.

**The identity that actually works in this engine:** the AI telegraphs;
postpone effects (Delay Rune, Lag) genuinely cancel/shift planned enemy
actions; scheduled damage (Time Walk) plus schedule-advance (Sands of
Time) is a real engine; Paradox Bolt rewards casting sequences; Rewind
re-casts your best spell. Chronomancer should be the Into-the-Breach
school — deny the action, then punish the delay — not a counterspell
school in a game with no enemy spells.

|                           |                                                                                                                                                                                 |
|---------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **Revised list (10)**     | **Why**                                                                                                                                                                         |
| 2× temporal_anchor        | Paradox Bolt (bottom): 4 dmg, 8 as 2nd spell, 8+draw as 3rd — the school’s bread-and-butter targeted damage, rewarding tempo sequencing. Anchor top is free repositioning tech. |
| 2× split_second (NEW, §6) | A 1-mana common: targeted 4 dmg that feeds/spends Foresight, plus a move+Foresight bottom. Closes the F1/F2 gap without importing Adept.                                        |
| 2× precognition           | Kept. Filter + discount + Foresight; Haste bottom moves allies.                                                                                                                 |
| 1× glimpse                | Was 2. Intent-read + Foresight; Ward of Hours bottom is a functional 6-shield when pre-cast (re-text per §7).                                                                   |
| 1× delay_rune             | Kept. Postpone is real interaction vs telegraphed AI: it cancels the Wizard’s release turn outright. Slow Field bottom.                                                         |
| 1× time_walk              | Was 2. The scheduled-damage payoff — now supported by roots/slows and worth doubling with Rewind, but no longer the deck’s only damage.                                         |
| 1× rewind                 | Re-cast your last spell (an 8-dmg Paradox Bolt, or Time Walk) and spend the Foresight the deck now banks. Temporal Shield bottom is the panic button.                           |

**Out:** borrowed_time, hasten_and_hinder, misdirection (to the draft
pool, re-specced per §7), 1× glimpse, 1× time_walk. **Floor check:** 6
damage-capable halves incl. 4 unit-targeted (F1 ✓); turn-2 line Paradox
Bolt + Split Second + Split Second = 4+8+4 = 16 potential, realistic
~8–12 (F2 ✓); Foresight loop closed by rewind/split_second spenders (F5
✓); zero fictional reactions in the starter (F4 ✓).

**5b. Druid — rebalance setup:payoff**

**What happens in play:** turn 1 you seed, turn 2 you seed again while a
6-damage Boar is already in your face; the deck’s only aimed damage is
2× Creeping Thorn at base 3 until growth exists. Five of 20 halves place
growth; four more require living ground to do anything. The engine is
coherent but the starter is all rhizome, no thorn.

|                               |                                                                                                                    |
|-------------------------------|--------------------------------------------------------------------------------------------------------------------|
| **Revised list (10)**         | **Why**                                                                                                            |
| 2× creeping_thorn             | Kept — the scaling poke, now with more stages to scale off, faster.                                                |
| 1× first_green + 1× take_root | Was 2+2. Two dedicated seeders (plus Quiet Grove and Forage below) is enough; Quicken the Wood bottom accelerates. |
| 1× bramblewall (pool)         | Lash Out bottom: 5 dmg +2/stage — a second real attack; top seeds+roots in one cast (setup AND payoff).            |
| 1× mire (pool)                | Sink bottom: slow + scaling damage; top is seed+root. The deck’s answer to the Boar charge.                        |
| 1× spores (pool)              | Poison target + adjacent: growth-independent pressure the deck completely lacked; Wither Touch bottom.             |
| 1× foragers_path              | Kept. Seed top; Provision bottom (draw 2) is the F6 cantrip.                                                       |
| 1× quiet_grove                | Kept. Armor + Wilding + draw — the defensive glue.                                                                 |
| 1× bramble_guard              | Kept, flagged: top is Reaction-speed; functions pre-cast (armor+root) but re-speed to Instant per §8.              |

**Out:** hexweed, 1× first_green, 1× take_root. **Floor check:** 5
damage-capable halves, 4 unit-targeted (F1 ✓); setup halves down from ~9
to 6 with two dual-purpose (F3 ≈); Wilding still generated by 4 halves
(F5 ✓).

**5c. Enchanter — give the traps a trigger finger**

**What happens in play:** you lay glyphs; the telegraphed AI walks where
it was always going to walk; nothing steps on anything. The deck’s
displacement (the actual trigger mechanism — push/pull ONTO glyphs) is
only 2 halves, and its only aimable damage is one Glyph Bolt. The
identity — trap-and-shove control — is excellent for this AI; the ratio
is inverted: too many traps, not enough shoving.

|                        |                                                                                                                                                   |
|------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------|
| **Revised list (10)**  | **Why**                                                                                                                                           |
| 2× runic_trap          | Kept. The clean 5-dmg trap; Sigil Slide bottom is mobility + a defensive glyph.                                                                   |
| 2× compel (was 1)      | Pull-2-onto-glyph is the deck’s core verb — doubled. Sigil of Focus bottom draws (F6).                                                            |
| 1× charm_drift         | Kept. Push-2-onto-glyph; Ward Stone bottom for defense + Weave.                                                                                   |
| 1× snare_glyph (was 2) | Kept single. Root-trap; Rune Step bottom teleports + draws.                                                                                       |
| 1× geas (pool)         | The anti-telegraph tech: "if it moves, 6 damage" against an AI that has already declared it will move. Near-guaranteed aimed damage, on-identity. |
| 1× mana_tithe (pool)   | Sap bottom: 5 targeted damage + steal a buff — the deck’s direct removal.                                                                         |
| 1× hex_mark            | Kept. Hex + Weave; Empower Rune bottom.                                                                                                           |
| 1× dispel_walk         | Kept. Glyph Bolt bottom now scales off a denser glyph web.                                                                                        |

**Out:** warding_step, binding_rune, 1× snare_glyph. **Floor check:**
unit-targeted/aimable damage up from 1 to 4 (Sap, Geas, Glyph Bolt, +
forced-movement triggers) (F1 ≈✓); displacement halves up from 2 to 3
with 5 glyph sources (F3 ✓).

**5d. Necromancer — cap the blood tax**

**What happens in play:** the engine works — Price of Knowing (0m) into
Final Escort (2m) fields a Spirit turn 1 — but 2× Price of Knowing
invites spending 8 of your 20 HP on ramp in a game where a Wizard
release hits for 12. And with only one memorial source, both Final
Escorts and Release and Remember all queue behind the same self-harm
bottleneck.

|                                 |                                                                                                                           |
|---------------------------------|---------------------------------------------------------------------------------------------------------------------------|
| **Revised list (10)**           | **Why**                                                                                                                   |
| 2× grief_strike                 | Kept. Reliable 4/6 targeted damage; Hollow Step bottom draws off memorials.                                               |
| 1× the_price_of_knowing (was 2) | One copy = one deliberate 4-HP ramp per cycle, not a death spiral.                                                        |
| 1× communion (pool)             | Deal 6, heal 4 near memorials — damage that REFUNDS the blood tax; Grief Harvest bottom (draw + Grief) is the F6 cantrip. |
| 2× final_escort                 | Kept. The summon core.                                                                                                    |
| 1× elegy                        | Kept. 5 + Haunted targeted damage; Memorial Step bottom.                                                                  |
| 1× release_and_remember         | Kept. Mana + draw recycling; Mourning Shroud bottom.                                                                      |
| 1× the_procession               | Kept. Spirit advance top; Shove bottom (4 dmg + push).                                                                    |
| 1× unfinished_business          | Kept. Root near memorials/spirits; Drawn Back pull bottom.                                                                |

**Floor check:** 5 unit-targeted damage halves (F1 ✓); expected HP
self-cost per cycle halved; memorial loop still closed (F5 ✓).

**5e. Tinker — one more real threat**

**What happens in play:** turn 1 Turret (2m) + Conduit Bolt (1m) is
fine; the deck then leans on one 5-dmg Turret while 9 of 20 halves ask
"do you control a construct?" It works, but a single construct dying
(8–10 HP vs 9-dmg Wizard hits) turns half the hand off at once.

|                            |                                                                                                                                       |
|----------------------------|---------------------------------------------------------------------------------------------------------------------------------------|
| **Revised list (10)**      | **Why**                                                                                                                               |
| 2× deploy_turret           | Kept — the engine heart; Recalibrate bottom draws.                                                                                    |
| 2× conduit_bolt            | Kept — 4/6 targeted damage, live without constructs.                                                                                  |
| 1× fabricate_armor (was 2) | One copy of the armor conditional is enough.                                                                                          |
| 1× deploy_cannon (pool)    | A second real gun (8 dmg r5, 1-turn setup) so losing the Turret isn’t losing the deck; Mobile Barrier bottom blocks LoS/charge lanes. |
| 1× arc_bolt                | Kept. 5 targeted + link synergy; Kinetic Plate bottom.                                                                                |
| 1× conduit_link            | Kept. Damage-splitting keeps constructs alive; Magnetic Clamp bottom (pull + 4) is aimed interaction.                                 |
| 1× shock_net               | Kept. Root + conditional damage; Wire Trap bottom.                                                                                    |
| 1× deploy_sentinel         | Kept. The defensive construct; Repair Pulse bottom.                                                                                   |

**Floor check:** F1–F6 all pass; construct-conditional halves drop from
9 to 8 with a second independent threat added.

**5f. Elementalist — one swap, one warning**

**What happens in play:** the deck is the second benchmark — 9
unit-targeted damage halves and terrain synergy that rewards but does
not require setup. One swap: **1× lava_flow → 1× frost_shard** (4 dmg +
slow Instant, plus Gust push bottom). This trims the third "Requires
Stone tile" half — Stone Wall, Earth Anchor, and Stone Skin’s armor mode
are all dead on maps without stone terrain, which is a map-pool
dependency the starter shouldn’t double down on — and duplicates cleanly
with Elara’s contributed frost_shard. No other changes; this deck is the
tuning reference alongside Arcanist.

**5g. Arcanist — no changes (the benchmark)**

Ten damage halves, all aimable, a mana engine with damage bottoms,
recursion, and filtering. Every revised list above is tuned toward this
deck’s tempo, not away from it: the goal is to raise six floors, not
lower one ceiling. If anything is touched later, it’s Spell Weave’s
discount stacking with Mana Conduit (a turn-1 17-damage ceiling that
trivializes skirmishes once the player finds it), but leave it until the
others are field-tested.

**6. New Card Spec (JSON-ready)**

One new common closes the Chronomancer gap. Every effect/predicate key
below is already registered in the live effect registry (gain_foresight,
spend/conditional keys verified against chronomancer_glimpse.json,
chronomancer_rewind.json, temporal_anchor.json patterns) — zero engine
work.

|                          |                                                                                                                                                                                           |
|--------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **Field**                | **Value**                                                                                                                                                                                 |
| id / school / rarity     | chronomancer_split_second · Chronomancer · Common · status: ready                                                                                                                         |
| TOP — Split Second       | 1 mana, Sorcery, target unit r6. "Deal 4 damage. If this is your 2nd+ spell this turn, gain 1 Foresight." → sequence\[damage 4, conditional(spells_cast_this_turn≥2 → gain_foresight 1)\] |
| BOTTOM — Between Moments | 1 mana, Instant, self. "Move 2 tiles. Gain 1 Foresight." → sequence\[move 2, gain_foresight 1\]                                                                                           |
| Upgrade sketch           | T1: top 4→5 dmg. T2 top: also draw 1 if 3rd+ spell. T2 bottom: move 3. T3 top: spend 1 Foresight → +4 dmg. T4 top: "Deal 5. Cast it again if you have 3+ Foresight (once)."               |

**7. OPEN RULING — What to do with the Reaction suite**

Fourteen Reaction halves exist; nine are Chronomancer’s. Three options,
orderable:

- **Option A (recommended, data-only, now):** re-speed the
  enemy-cast-keyed halves to Instant with honest text. Borrowed Seconds
  → "Instant: Slow target enemy (r8). Gain 1 Foresight" (its effect
  chain already does exactly this).
  Hinder/Drag/Undertow/Misdirection-top leave starters and get
  postpone-style effects or park as status: wip until Option C. Ward of
  Hours → Instant "Gain 6 shield until your next turn." Sidestep →
  Instant tile-denial or wip. Nothing lies to the player; nothing waits
  on engine work.

- **Option B (small ENGINE, next):** wire the onStruck/onAttack
  producers the taxonomy already declares — QueueDeathTriggers is the
  40-line pattern to copy (Triggers.cs:142). This makes "when you would
  be hit" reactions real (Ward of Hours, Riposte, Bramble Guard) and
  gives 4 schools their first honest reaction designs.

- **Option C (the follow-on your R3 ruling anticipated):** make the
  enemy Wizard’s channel a stack object. archmage_unique_units v1.2 §1
  already notes enemy casting becomes "a natural follow-on rather than a
  re-architecture" under stack-first. The moment one enemy actually
  casts, Counterspell, Misdirection, Undertow, and Hinder all become
  real cards — and the Chronomancer’s printed identity finally has a
  target. Recommend pairing with a responds_to field on card halves so
  windows filter legality by event (today ANY reaction is legal in ANY
  window, Triggers.cs:428 — that will read as a bug the first time a
  player Counterspells a Deathburst… or possibly as brilliance; ruling
  yours).

**8. Plumbing Fixes (ordered by leverage per line of code)**

- **8.1 — Arcane companions: starter list, not random pile.**
  InitializeUnitDecks (CombatManager.cs:412) calls Initialize(DeckSize)
  → BuildRandomDeck. Change to
  StarterDeckLoader.BuildStarterCards(unit.School). One line; converts
  every companion from noise into a designed deck. Do this first.

- **8.2 — Companion contribution cap.** Contributed cards are fine
  flavor at 1–2 companions and dilution at 3+. Either cap total
  contributed cards at 4, or make them a separate "companion sideboard"
  the player opts into at deploy. Ruling on which; the cap is one guard
  clause.

- **8.3 — RulesManager.cs is truncated on disk.** The live file ends
  mid-method inside TryCastWithTargets (line ~251, at "// Pay at full
  price,") with unbalanced braces — it cannot compile as staged this
  morning. Presumably a mid-edit working state; flagging so it isn’t
  discovered by the build.

- **8.4 — nearest_memorial targeter unregistered.**
  SelectNearestMemorialTarget exists (TargetSelectors.cs:569) but has no
  RegisterTargeter binding — first card to use it fails silently. One
  registration line while you’re in the file.

- **8.5 — OPEN RULING — Adept acquisition.** Recommendation: keep
  starters mono-school (identity) and open Adept in drafts — e.g. each
  draft’s 3 choices roll their school as today, but slot 3 rolls Adept
  at 25–35%. Gives every school access to generic aim/defense without
  flattening school texture. Alternative (rejected): splashing 2 Adept
  cards into weak starters — fixes symptoms, blurs identity, and §5’s
  in-school fixes make it unnecessary.

**9. Implementation Checklist (data-only, ~1 session)**

- Write chronomancer_split_second.json (§6). Update 5 starter JSONs:
  chronomancer, druid, enchanter, necromancer, tinker; 1-card swap in
  elementalist. Arcanist untouched.

- Re-speed/re-text per §7 Option A: chronomancer_borrowed_time (bottom),
  chronomancer_glimpse (Ward of Hours bottom), druid_bramble_guard
  (top), chronomancer_misdirection + hasten_and_hinder + sands_of_time
  (bottoms) → Instant or status: wip.

- One-line companion deck fix (8.1). Then playtest order: Chronomancer
  solo vs covenant_watch (the old auto-loss), Druid solo vs boar pack,
  Enchanter vs academy_patrol.

- Exit criteria mirroring §4: each revised starter beats the skirmish
  tier solo at least half the time, with ≥ 2 meaningful decisions per
  turn, and no half that a player can read and be lied to by.

**10. Design Direction Rulings (added 2026-07-10, post-audit
discussion)**

Four strategic questions raised after the audit, ruled with rationale.
These are direction-setting: they say what NOT to build as much as what
to build.

**10.1 — RULED: no pool expansion until the floors land**

Question: add more cards per school for a better spread of what each
class does? Ruled no, for now. Pool size was never the defect — 20 cards
× 2 halves is a 40-option pool feeding a 10–20 card deck, and every card
costs ~10 design units (2 halves + 4 upgrade tiers). Adding cards also
degrades draft consistency: with 3-choice drafts, every addition lowers
the odds of being offered the piece an archetype needs. Procedure
instead: after the §5 lists are field-tested, run a **role-matrix pass**
per school — aim, clock, defense, mobility, engine, each covered at
common rarity — and author only into holes the matrix or playtests
expose (the audit found exactly one: Chronomancer aim, closed by §6).
Revisit pool breadth only when drafts feel samey across multiple runs.

**10.2 — RULED: the wizard-duel feel is an enemy-side feature, not a
card-count feature**

Question: add more interaction cards? Ruled: build no new interaction
cards until the engine gives the existing 14 Reaction halves something
to react to. The duel feel arrives in three escalations, in this order:

- **Duel step 1 (small):** the generic Wizard’s channel becomes a stack
  object — it is already a 2-turn telegraph, so the fiction is perfect.
  Counterspell, Misdirection, Undertow, and Hinder become real cards the
  same day. (= §7 Option C, promoted from option to plan.)

- **Duel step 2 (medium):** rival archmage encounters cast 3–5 signature
  stack objects per school — the archmage_unique_units R3 ruling
  explicitly made enemy casting "a natural follow-on rather than a
  re-architecture." Ship with a responds_to field on halves so windows
  filter legality by event.

- **Duel step 3 (later, content decision):** enemy responses to the
  PLAYER’s casts. The AI auto-pass is currently one-directional by
  design; a duel where only one side can say "no" is half a duel. Author
  response content for elite/boss casters only.

**10.3 — RULED: positional damage over radius AoE**

Question: more AoE / non-direct damage to exploit the hex grid? Ruled no
on radius-blob AoE, yes on positional damage — and the lever is
encounter design, not the card pool. AoE value scales with enemy count,
and encounters are 2–3 units; meanwhile the decks that failed the audit
failed for lack of AIM, and Druid/Enchanter/Chronomancer already carry
heavy indirect content. What the hex grid actually rewards: displacement
(push-collision, pulls onto glyphs, charge redirection), terrain that
punishes movement (Storm-crossing damage, fire trails), and **shaped
damage** — lines, cones, rings, all already implemented in the targeting
layer — which reward the player’s positioning instead of requiring
enemies to clump. Action items: build pack/formation/chokepoint
encounters (5–6 weak bodies, wolf packs, Bear walls) so existing sweep
halves (Spread, Vein Pulse, Static Burst, Chain Lightning) get their
moments; prefer line/cone shapes over radius blobs in any future damage
design.

**10.4 — RULED: the dual-half layout stays. Codify pairing discipline
instead**

Question: replace dual-half cards with single cards? Ruled emphatically
no. The dual layout is the game’s consistency engine: a 10-card deck
offers 20 options per cycle, and a defensive bottom on a damage top
means no draw is ever dead in the wrong situation. Removing it would
resurrect the exact "inconsistent, nothing to do" complaint this audit
set out to fix — while costing a rewrite of 162 cards, the upgrade-tier
schema, the drop handler, channeling, and the card UI. (Gloomhaven is
the existence proof that top/bottom halves carry a tactical hex game.)
The two real irritations get targeted fixes, not amputation:

- **Pairing rule (design law for commons):** a card’s two halves must be
  two expressions of the same plan — setup/payoff, proactive/reactive,
  or commit/escape. Ember Bolt (aggression/defense) and Grief Strike
  (memorial damage/memorial draw) already do this; every common should.
  Halves that read as two unrelated cards stapled together are redesign
  candidates, not layout evidence.

- **Standard bottom vocabulary:** common bottoms draw from a small verb
  set — Move 2, Shield 3–4, Draw 1, minor push — so a hand of 5 parses
  at a glance. Exotic bottoms are a rare/legendary privilege. This
  attacks the true cost of dual cards (10 rules texts per hand) at the
  templating layer, alongside the combat_ui v2.1 readability work.

**11. The Reaction System (Options B+C, as built)**

RULED and implemented the same day: reactions/interrupts are the
Chronomancer’s core identity, and the engine grew the trigger surface to
make that true. Every enemy strike — melee, ranged, boar charge, and the
Wizard’s blast (labeled “Charged Blast”) — now enters the stack as a
respondable object whenever any player unit can actually pay for a
response; otherwise the old direct path runs and pacing is untouched.
StrikeTile is the single choke point, so all four damage paths got this
in one mechanism.

- **Dodge is real:** strikes target tiles, and the strike object
  re-reads its tile at resolution — vacate the tile with a Reflex
  teleport and it “strikes at empty ground.” Verified in playtests 3 and
  6.

- **Redirect is universal:** RedirectEffect swaps the strike object’s
  target unit, so Misdirection redirects ANY attack, not just spells.
  The channel-release slow rider follows whoever was actually hit
  (LastStrikeVictim) — nobody on a dodge, the new victim on a redirect.

- **Window UX (playtest-driven):** one Pass covers the whole exchange —
  after the player passes, windows skip while the stack only shrinks and
  re-arm if anything new is pushed (a Deathburst mid-resolution). If a
  cast leaves the player with no further playable response, the window
  closes itself. Common case: hold one response, cast it, everything
  resolves, zero extra clicks.

Fixed along the way: the full-bank free response had never actually
worked — the preselected cast path (all card drops) bypassed the
affordability check but still paid, and never consumed the grant. It now
skips payment, logs, and consumes.

**12. The Time Bank (Fate attunement, final form)**

The old Fate attunement (passive Foresight per cast, discount at 2+,
burst-and-reset at 4) is retired. Final rules after three playtest-tuned
iterations:

- **Time passes:** at the end of every player turn the bank gains 1
  automatically, PLUS any unspent mana. Cap 4. Holding mana is
  acceleration, not a prerequisite — the ruling that resolved the 33%
  tempo tax of reserving mana on a 3-mana turn.

- **Spending:** during the enemy phase, response costs pay from mana
  first, then the bank 1:1. The responder gate sees the same math, so
  windows open on bank-only affordability.

- **Full bank** at enemy-turn start grants one free response that phase
  (consumed on use; the bank does NOT reset — it still backs later
  casts).

- **Income pruning (playtest 4 found the bank pegged at 4/4 from round
  2):** the ≥2 Instant/Reaction discount is DELETED (it was a feedback
  loop — cheaper casts left more mana to bank); the +1s baked into the
  Scry and PeekIntent effect code are removed (scry filters, peek
  informs, nothing more); Glimpse’s explicit rider is gone; Split
  Second’s sequencing reward became a card draw. Stolen Moment is the
  school’s single dedicated generator card.

Current Chronomancer starter (supersedes §5a): temporal_anchor ×2,
split_second ×2, stolen_moment ×2, precognition, glimpse, delay_rune,
rewind. Time Walk and one Precognition moved to the pool. UI: the
attunement panel reads “Time Bank — Bank: n/4 → FULL ⚡ / FREE ⚡” with
tooltips.

**13. Two Speeds: STUDIED and REFLEX**

RULED (user proposal): the three-speed taxonomy is gone. **Studied** =
your turn only, main phase. **Reflex** = your turn OR any reaction
window. Every school can interrupt by reserving mana — which evaporates
at turn start, a real gamble — while the Chronomancer’s bank persists
across turns. Identity through economy, not exclusivity. The “4 schools
at 0 reactions” gap closed by rule: every Reflex half in the game is
interrupt-capable. Window pacing self-regulates because a window only
opens when a unit can PAY — spending everything is opting out.

**Vocabulary:** Sorcery/Instant were legally safe (words and mechanics
aren’t copyrightable; Flesh and Blood uses “Instant”, an entire TCG is
named “Sorcery”) — the rename to Studied/Reflex is flavor, chosen anyway
and cut over COMPLETELY: the PlaySpeed enum is { Studied, Reflex }, all
164+ card JSONs, the schema, ten C# sites, and every UI string. The
loader maps legacy vocabulary (sorcery→Studied, instant/reaction→Reflex)
so old JSON never breaks. Kept as ordinary English: “Reaction Cascade”,
“Chain Reaction”, “The Split Instant”.

**13a. The movement ruling (window-trap sweep)**

Playtest 5 exposed the trap class: caster move-range effects (move,
imbue_path, move_per_spell_cast, movement temp_buffs) do nothing during
the enemy phase — a Reflex “dodge” that grants move range is a lie.
RULED: **caster move-range halves are Studied; direct displacement stays
Reflex** (teleports, pushes, pulls, spirit advances — all genuinely act
in windows). Fifteen halves flipped across all seven schools; kept
deliberately at Reflex: Gust/Updraft, Memorial Step, Rune Step, Drawn
Back, Magnetic Clamp, Compel, and The Procession — “when an enemy
attacks, your spirits advance” is an interrupt nobody designed and
everybody should keep. Bug filed: Chainflex’s Redeploy says “move a
construct” but grants caster move range — miswired on any turn; needs a
construct-displacement effect.

**14. The Adept & the Neutral Commons Pool**

RULED: the 22 old Adept cards are the game’s shared commons pool, and
the Adept class is the generalist — can do anything, masters nothing —
expressed through economy, not flavor text:

- **+1 max mana, no attunement engine.** The Adept archmage spawns at 4
  mana. Flat capability that never scales — and doubles as Reflex access
  without a bank.

- **Every other school’s draft is 2 school cards + 1 neutral choice**
  (last slot, normal rarity odds). Generic aim and defense are finally
  reachable by everyone — closes the §8.5 acquisition ruling.

- **The Adept never drafts.** On a combat win the splinter reward
  DOUBLES (“Academy stipend”) and the run continues — deck building
  happens at the campus. KNOWN GAP: the campus can upgrade cards but not
  acquire them; the splinter card-acquisition screen is the one
  remaining feature-sized build for this identity.

- **Adept starter (10):** magic_missile ×2, focused_strike, jolt,
  force_push, ward, riposte, blink, field_step, arcane_sight —
  fundamentals with heavy Reflex presence. Counterspell held out pending
  verification of negate_action against the strike stack.

**14a. Neutral pool costing and tiers**

**Rate rubric: neutral cards are rate-fair but rider-less** — clean
numbers at par (1 mana ≈ 4 targeted damage), with the schools’ edge
coming from engine riders, never from the neutral pool being under rate.
The stand-in numbers were ~25% under; playtests 5→6 measured the fix (10
rounds → 8 on the same skirmish tier).

**Tier philosophy: drilled fundamentals.** All 22 cards carry full
ladders (110 tier entries): numbers grow, ranges widen, small generic
riders appear — never school-engine mechanics. Every card climbs to a
named perfected form: The Perfect Missile, Killing Form (kill refunds 2
mana), Thunderclap, Master’s Riposte, Absolute Denial, Untouchable,
Worldbreaker (still hits your allies — the drawback is the identity),
All In. The Survey/Arcane Sight duplicate is resolved: Sight is the draw
engine, Survey the intel engine. Every effect validated against the
registered key whitelist.

**15. Elementalist Stone Ruling: built, never found**

Stone terrain left mapgen (stone becomes decorator props later),
stranding four “Requires Stone tile” halves. The engine already pointed
at the fix: the terrain predicate and requirements checker match Stone
terrain OR Earth imbuement — player-made stone counts — and the cards’
own tier-2 upgrades already said “No stone required.” RULED: pull the
ungating to the base. Attack halves are base-castable with an on-Stone
bonus (Boulder Hurl 6/9, Tectonic Shatter raises stone beneath the
target and then shatters it); defense halves self-fuel (Earth Anchor
imbues its own tile; Stone Wall’s pillar IS the stone source). The
result is a real loop: Tremor Step, Earth Anchor, and pillars create
stone; Stone Skin, Boulder Hurl, and the freeze synergies spend it.
Watch item: if decorator-prop stones ever become mechanical, the bonuses
double-dip.

**16. Playtest Ledger & Open Items**

|        |                                 |                      |                                                                                                |
|--------|---------------------------------|----------------------|------------------------------------------------------------------------------------------------|
| **\#** | **Setup**                       | **Result**           | **What it proved / exposed**                                                                   |
| 1      | Chronomancer v2, debug Battle   | Crash r5             | Deck functional; Rewind self-recursion crash (fixed: LastResolvedItem post-loop + guard)       |
| 2      | Same, rebuilt                   | Loss r8 (above tier) | Rewind exact-lethal replay ✓; Foresight burst explained; burst reward was dead content         |
| 3      | Chronomancer, reaction loop     | Systems ✓            | Ward absorbed mid-phase; Slip dodge ✓; discount+bank double-reward exposed                     |
| 4      | Chronomancer, tightened economy | Victory              | Bank pegged 4/4 → income pruning + “time passes” tick ruling                                   |
| 5      | Adept vs workshop_patrol        | Victory r10          | Stipend/4-mana/no-draft ✓; stand-in rates anemic; Sidestep move-trap found                     |
| 6      | Adept vs korro_scouts (retuned) | Victory r8           | Rate pass ✓; two \[Teleport\] dodges ✓; 173-card duplicate-file warning; AoE drop feedback gap |

**Owed engine work, in leverage order:** companion random-deck one-liner
(CombatManager InitializeUnitDecks — arcane companions still fight with
random piles); campus splinter card-acquisition screen (completes the
Adept); construct-displacement effect (Chainflex); counterspell
negate_action verification vs the strike stack; undertow chosen-redirect
plumbing; shared echo/replicate recursion guard; AoE drop feedback;
enemy-turn dead-air polish; card.schema.json deep reconciliation (~72
nested errors).

**Owed playtests:** Druid vs boars and Enchanter vs academy_patrol —
both decks redesigned in §5 and never played. Elementalist run covers
the stone loop AND the reserve-mana Reflex feel for a non-Chronomancer
school. **Owed cleanup:** duplicate card files in Data/Cards from zip
extraction (boot count must equal unique ids).

**Balance watch:** neutral tier splinter pricing vs the stipend (target:
Adept affords a tier every 2–3 fights); bank oscillation under the tick;
Adept 4-mana tempo vs Arcanist; Rewind’s 1-Foresight cost; stone-economy
pacing.

***Verification note.** Deck counts, damage-half counts, and every cited
card text were recomputed from the staged live JSON this morning; engine
claims were read from source at the cited lines; the four-line contrast
math in §3b uses live costs and enemy stat blocks (generic_wizard.json,
generic_soldier.json, Elementalist.json factionEncounters). Companion
contributedCardIds all resolve against the live card set — the July 9
session-log item about Bram/Elara missing refs appears already fixed on
disk.*
