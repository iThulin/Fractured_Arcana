# Session log — 2026-08-04 — Progression & Card Acquisition v1, implemented

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-5.
**UNCOMMITTED** — working tree only, on `main` at `84269fc`. Every modified file was
clean at that commit, so `git checkout -- <file>` is a complete undo.

Companion to `docs/progression_card_acquisition_v1.md` (written earlier the same day,
canonical). This log is what was *built*.

---

## NOT COMPILED — read this before trusting anything below

No `dotnet` on the Mac; the cloud container's package registries were 403 across the
board (apt, nuget, pypi, npm — the same dark-network condition as the 2026-07-16
session). **Nothing here has been through a compiler.** Substituted verification:

1. Brace / paren / bracket / string-literal balance parse on all 13 files.
2. Symbol cross-reference — every type and member the new code touches was grepped
   against its declaration before use.
3. **Two adversarial subagent review rounds.** Round 1 found 11 defects, round 2 found
   5 more (including a regression introduced by a round-1 fix). All 16 are fixed.
4. md5 comparison of all 13 files between the container and the working tree.

**First Godot build is the real test.** Highest residual risk: a Godot 4 API surface
detail in `CampusExpeditionPanel.BuildRegaliaCarrySection` (Button.ToggleMode /
ButtonPressed / Toggled).

---

## What was inert before this session (verified, not assumed)

- `UnlockedCardBlueprintIds` — written by `PlayerDeckService.AddCardToCollection`,
  read by **nothing**. Every card in the game was offerable on run one.
- `EternalLedger.SchoolMastery` — class, dictionary, and `GetMastery()` all existed;
  **zero call sites**. Nothing ever awarded a point.
- `CardDatabase.GetDraftChoices` — **dead code**. It held the 2026-07-10
  Adept-as-neutral ruling; the live path (`CardRewardScreen`) did not, so ~34% of
  drafts offered no Adept card. A ruling logged as shipped was never in effect.
- `CampusExpeditionPanel.cs:340` told the player their card knowledge and mastery
  endure. Two of three clauses were hollow.

---

## Built

**3 new files** (`Scripts/Data/FeatureBuilders/`):

- **`SchoolMasteryService.cs`** — award + read API over the existing Ledger field.
  Tunables in one table: `FluencyThreshold = 60`, `DeclarableThreshold = 12`, and the
  seven point values. Milestones stamp automatically on threshold crossing
  (`fluent_<school>`, `declarable_<school>`). Carries a loud header warning about the
  **SchoolMastery vs CastMastery** name collision.
- **`RegaliaService.cs`** — ownership, carry limit `K = 1 + shards/2`, per-cycle
  selection, deck seeding, and `PickLegendaryForSchool` (deterministic, not random).
- **`ProgressionSweep.cs`** — the single automatic writer.

**Architectural call worth knowing:** progression awards are a **reconciliation
sweep**, not ~8 scattered award calls. It runs from `SaveManager.Save()` and again at
the top of `BeginNewCycle` (before `CycleState` is replaced — dispositions and
companions live on the cycle and would otherwise be destroyed before being read).
Consequences, all deliberate: it cannot be missed by a new reward site, it self-heals
after a crash, and it pays **retroactively** on existing saves. Idempotency is carried
by `prog_paid_*` flags on `MetaNarrativeFlags`, one flag per reward — never one flag
per event, so a partial failure can still heal.

**10 modified files.** The load-bearing ones:

- `CardDatabase` — new `DraftablePool` / `WeightedDraftPool`: the single gate applying
  school filter → **Legendary exclusion** → **unlock filter** → **owned-Regalia
  exclusion**, with a logged fallback rather than an empty screen. `GetDraftChoices`
  deleted. `BuildRandomDeck` / `BuildWeightedDeck` now also exclude Legendaries (they
  back companion AI decks and the missing-starter fallback, both of which handed out
  Legendaries for free).
- `CardRewardScreen` — uses the gate; the Adept-last-slot ruling is now actually in
  effect; `GenericChance` gone.
- `StarterDeckLoader` — new `SeedUnlockedPool`: all Commons + Uncommons in **every**
  school (breadth must exist for schools you are not running yet), plus every starter
  entry regardless of rarity. Rares stay locked. Called before the already-seeded
  early return, so existing saves get a pool.
- `SaveManager` — sweep in `Save()` and pre-swap in `BeginNewCycle`; cycle-completion
  award (25, guarded by `prog_paid_cycle_<n>`); Regalia seeded after the starter deck.
- `CampusExpeditionPanel` — truthful copy, SchoolMastery shown per school button, and
  the Regalia carry picker.
- `DeckEditorUi` — **Regalia cannot be disenchanted.** This was a repeatable splinter
  faucet: `SeedCarriedIntoDeck` re-mints carried artifacts every cycle, so K × 12
  splinters, forever.

**Schema additions** (no migration needed — `IncludeFields = true`, plain fields, old
saves fall back to initializers): `EternalLedger.RegaliaBlueprintIds`,
`CycleState.CarriedRegaliaIds`, `OwnedCard.IsRegalia`.

---

## Needs a ruling — the fragment → school map

`ProgressionSweep.FragmentSchool` credits the shard milestone. **Two of six are
doc-confirmed; four are my inference from zone names:**

| key | school | basis |
| --- | --- | --- |
| `primal` | Elementalist | **confirmed** — shard spec §9 |
| `moment` | Chronomancer | **confirmed** — narrative frame R3 (the Moment Eternal) |
| `deathless` | Necromancer | inferred — "The Deathless Reliquary" |
| `binding` | Enchanter | inferred — "The Bound Vault" |
| `axiom` | Arcanist | inferred — "The Infinite Athenaeum" |
| `schema` | Tinker | inferred — "The Pattern Sanctum" |

`axiom`/`schema` are the pair most likely swapped. One-line fix; affects only which
school is credited. Druid is deliberately unmapped (7 schools, 6 fragments).

---

## Known gaps

- **Not compiled.** See above.
- **Save round-trip not executed** — verified by inspection only.
- `PointsTuition` and `PointsMarginalia` have no callers yet; those verbs
  (negotiation tuition, the Marginalia) are §8 work, not built.
- `MeetsDeclarationThreshold`, `AddMilestone`, `Ranked`, and the milestone-id helpers
  are written but uncalled — they are the API the **Declare a Discipline** screen
  (design doc §7) will consume. That screen is the next tranche.
- Per-school campus buildings still do not exist; the faculty gate's third leg was
  replaced by the Grand Hall (design doc §7d).

## First-launch checklist

1. Build in Godot. Fix whatever the compiler finds.
2. New game → confirm `[StarterDeckLoader] Unlock pool seeded: +N` in the console.
3. Win a fight → the draft should show **no Legendaries** and the **third card should
   always be Adept**.
4. Load an existing save and hit save → `[ProgressionSweep]` should retroactively pay
   for archmagi already resolved and fragments already collected.
5. End a cycle → the carry picker appears; confirm the deck starts at 10 + K.
6. Confirm no `✕ +N✦` disenchant button on a Regalia card.
