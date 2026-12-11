# The Marginalia — spec v1 (CANONICAL rulings, 2026-08-04)

**Status:** Rulings user-confirmed 2026-08-04 (this session); **BUILT the same day**
(§5). Companion to `docs/progression_card_acquisition_v1.md` §8 (the verb),
`docs/progression_card_acquisition_v1_2.md` §B6 (named this the last unwired
constant). Closes that item. **Not the Bestiary** — `Bestiary.cs` is Druid wildlife
(v1 §1c). Flag namespace: `marginalia_<family>`.

---

## 1. Premise corrections (verified against the live tree this session)

1. **"Reskinning an enemy key as a card half" is oversold.** Enemy ability keys
   (`requiem`, `deathburst`, …) dispatch through `CombatManager.Triggers`' handler
   map; card effects are a separate JSON-declarative registry (`JsonCardLoader` +
   `CardScriptRegistry.*`, ~200 effect types). Nothing dispatches an enemy key from
   a card half. What survives: the card vocabulary is rich enough that each
   Marginalia card is **JSON-only authoring, zero new C# effects** — a real
   authoring job per family, not a reskin.
2. **No per-unit kill recording exists.** `combat_won` is recorded once per fight
   at `ExpeditionManager.EmitCombatDeed` — victory-gated, expedition path only.
   `Unit.DefinitionId` and `Unit.FactionId` are present at
   `CombatManager.HandleUnitDeath`, which is the tally seam.
3. **No family field exists.** The roster (84 units): 25 archmage-faction units
   across 8 factions (`FactionId` → `Data/Archmagi/*.json` → `School`, free);
   8 `caster_*` (school via `CasterSpell`, incl. mind→Adept); ~21 wildlife with
   **no school**; 5 `generic_*` (dominant in encounter pools — Ranger 133 tokens vs
   5–14 for faction units, elites ~2); 25 `debug_*`.
4. **A direct card grant is cycle-mortal by architecture** — the stash lives on
   `CycleState`, wiped by `BeginNewCycle`. `UnlockedCardBlueprintIds` is the only
   permanent form, and since v1.2 §B4 anything in it is also **mintable**, so the
   deterministic acquisition path already exists.
5. Trivia with teeth: the Arcanist roster already contains a unit named
   **Marginalia** (`aurel_marginalia`). No namespace collision (ledger flags vs
   unit ids), but the word is in the game pointing at aurel.

## 2. Rulings (all user-confirmed 2026-08-04)

| # | Question | Ruling |
| --- | --- | --- |
| R1 | What is a family? | **The 8 archmage factions.** Family id = `FactionId` (wenna, aurel, astrologer, hess, joren, namer, conductor, engineer); school comes from `Data/Archmagi`. 8 authored cards. Schema stays open for later wildlife/caster families. |
| R2 | Threshold N | **By unlocked card's rarity: 8 Common / 12 Uncommon / 20 Rare.** Kills of **any** family member count (elites are too rare to require). Tallied per fight, **committed to `DeedCounts` only on victory** (combat_won precedent; closes kill-and-retreat farming). |
| R3 | Card or grant? | **Breadth.** Completion writes the blueprint to `UnlockedCardBlueprintIds`. No direct copy. Minting is the "I want it now" path. |
| R4 | §2a off-school | **Unlock always.** The blueprint unlocks whenever the entry completes, regardless of played school; a dormant off-school unlock is *access*, not a card payment — §2a's letter survives because no card reaches the hand. SchoolMastery credits the enemy's school either way. |
| R5 | Read surface | **All three:** a Marginalia section in the Records tab (Hall of Records), a lock-reason note in the CardLibraryUi detail panel, and a post-combat toast on advance/completion. |
| R6 | SchoolMastery pay | **Scales with rarity: 2 / 3 / 5** (Common/Uncommon/Rare), replacing the flat `PointsMarginalia = 1`. Symmetric with R2. |

## 3. Shape of the build

- **Deeds:** `EternalLedger.DeedCounts["marginalia_kill_<family>"]` via `RecordDeed`,
  written at combat-victory return — `ExpeditionManager.EmitCombatDeed` for
  expedition fights, `CampusScreen.ConsumeCampusCombatReturn` for campus-launched
  guardian trials and resolution boss fights (§5 defect 1) — from a per-fight
  tally kept by `CombatManager` (enemy team, non-player, `FactionId` non-empty,
  summon-seam units excluded via `Unit.IsMidFightSummon`; debug fights excluded).
  `QuestTracker` can read `deed:marginalia_kill_<family>` for free.
- **Settlement:** a `SweepMarginalia` pass in `ProgressionSweep` — derives unlocks
  from `DeedCounts` ≥ threshold, awards SchoolMastery, stamps
  `prog_paid_marginalia_<family>` + the public flag `marginalia_<family>`.
  Retroactive and self-healing like every other sweep.
- **Taxonomy + reads:** new `MarginaliaService` (FeatureBuilders) — family table,
  card-id map, thresholds derived from card rarity, progress rows for UI.
- **Seed exclusion:** `StarterDeckLoader.SeedUnlockedPool` skips
  `MarginaliaService.IsMarginaliaCard` — without this, 6 of the 8 cards
  (Common/Uncommon) would seed unlocked on day one and void the entries.

## 4. The eight cards (authored 2026-08-04)

| Family | Card (id) | School | Rarity | N | Pts | Signature echoed |
| --- | --- | --- | --- | --- | --- | --- |
| wenna | Invigilation (`adept_invigilation`) | Adept | Common | 8 | 2 | invigilator's pressure — damage + Weakened / draw |
| conductor | The Wake (`necromancer_the_wake`) | Necromancer | Uncommon | 12 | 3 | final_service — damage + memorial / armor per memorial |
| astrologer | Foregone Conclusion (`chronomancer_foregone_conclusion`) | Chronomancer | Uncommon | 12 | 3 | foregone/read_ahead — tile delayed damage / scry |
| hess | The Watching Pack (`druid_watching_pack`) | Druid | Uncommon | 12 | 3 | root_warden/old_growth — entangle / seed growth |
| joren | Threefold Argument (`elementalist_threefold_argument`) | Elementalist | Uncommon | 12 | 3 | the three Arguments — choose_one fire/storm/earth / retaliate |
| engineer | Bench Turret (`tinker_bench_turret`) | Tinker | Uncommon | 12 | 3 | bench_turret — turret summon / repair |
| aurel | Second Verse (`arcanist_second_verse`) | Arcanist | Rare | 20 | 5 | second_verse — echo_last full value + draw / scry |
| namer | The Seventh Layer (`enchanter_seventh_layer`) | Enchanter | Rare | 20 | 5 | the layers — Named 3 turns / negate_action Reflex |

All effects are existing registered types; each card ships a tier-1 "both"
upgrade (an accepted pattern — 20 existing cards are tier-1-only).

## 5. Build record + adversarial review (2026-08-04, same session)

19 files written to the working tree (8 card JSONs, `MarginaliaService.cs` new,
10 modified), md5-verified on both sides. **NOT compiled** — same dark-network
condition; verification was balance parse + symbol cross-reference + two
adversarial review rounds. Round 1 found 4 real defects, round 2 found a
regression introduced by a round-1 fix (the recurring pattern). All fixed:

1. **Campus-launched fights dropped kills + stale tally on the scene-persistent
   router.** Resolution boss fights are faction-pure — the most Marginalia-dense
   fights in the game — and committed nothing. Now committed + cleared in
   `ConsumeCampusCombatReturn`; victory write gated on `!PlayerSession.DebugCombat`.
2. **The `named` status had appliers but ZERO consumers.** Every "Name an enemy"
   card (binding_chains, snare, rune…, and the Weave-cap Naming) was a silent
   no-op — inherited breakage the new Rare landed on. **Implemented:** half
   outgoing attack damage (`ModifyOutgoingAttackDamage`) + movement hard stop
   (`EffectiveMovement`), matching every card's printed text.
3. **`replicate_last_spell` ignores its JSON params** (`retain_buffs` never read),
   making Second Verse a strictly-worse copy of day-one Replicate. Re-authored —
   and the round-1 re-author (replicate + draw in a sequence) turned out to
   self-echo: the aura fires on its own cast, doubling the draw and re-arming
   itself. Final form uses `echo_last` (resolves during resolution — cannot echo
   itself) at `value_mult: 1` + draw, text per Afterimage's convention.
4. **Deed writes never called `SaveManager.MarkDirty()`** — a re-fought hex with
   no other dirtying mutation would toast a completion that never reached disk
   (this also covered the pre-existing `combat_won` deed). Fixed in
   `EmitCombatDeed`; the campus path already had MarkDirty.

## 6. First-launch checklist

1. Build in Godot; fix whatever the compiler finds (nothing here is compiled).
2. New game → console shows the unlock seed WITHOUT the 8 marginalia ids
   (`[StarterDeckLoader]` count should be 8 lower than the C+U total).
3. Card Library → the 8 new cards render, show the Marginalia lock note, and
   cannot be scribed while locked.
4. Win an expedition fight vs faction units → toast "Marginalia: <faction> — N/M
   defeated"; Records tab row advances; save file shows
   `marginalia_kill_<family>` in DeedCounts.
5. Debug-set a count past threshold, save → `[ProgressionSweep] Marginalia ...
   settled`, card draftable + mintable, SchoolMastery +2/3/5 logged, both flags
   stamped.
6. Cast Binding Chains → the Named enemy actually deals half damage and cannot
   move (this is NEW behavior — the status was inert before).
7. Cast Second Verse after another spell → the previous spell re-resolves once at
   full value, ONE card drawn, no self-echo loop.
8. Win a campus-launched resolution boss fight → Marginalia toasts fire on the
   campus return.

## 7. Open (not blocking)

- Wildlife families (school-less) and caster families — later tranche; schema
  admits them (family table is data in `MarginaliaService`, and R1's factions
  don't preclude additions).
- Whether entry progress should surface *before* the first kill of a family
  (spoiler question) — v1 shows all 8 rows.
- Rarity spread (1C/5U/2R) and the specific card effects are playtest-tunable;
  thresholds and points auto-follow any rarity change via `MarginaliaService`.
