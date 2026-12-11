# Session log — 2026-08-04 — The Marginalia, implemented

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Continues the
2026-08-04 progression session (still UNCOMMITTED on `main` at `84269fc` — this
session's files stack on top of that working tree). Spec + rulings:
`docs/marginalia_spec_v1.md` (canonical; §5 there is the authoritative build record).

## NOT COMPILED

Same dark-network condition (no dotnet on the Mac, container registries 403).
Verification: brace/paren/string balance on all touched files; symbol
cross-reference of every consumed member against its declaration; **two
adversarial subagent rounds** — round 1: 4 real defects, round 2: 1 regression
introduced by a round-1 fix. All fixed; details in spec §5. md5 verified on all
19 files both sides after `tar xzf --overwrite`.

## Files (19)

**New:**
- `Scripts/Data/FeatureBuilders/MarginaliaService.cs` — family table (8 archmage
  factions → card ids), deed/flag namespaces (`marginalia_kill_<family>`,
  `marginalia_<family>`, `prog_paid_marginalia_<family>`), thresholds 8/12/20 and
  points 2/3/5 derived from card rarity, `CommitKills`, progress rows.
- 8 card JSONs (`Data/Cards/`): adept_invigilation, necromancer_the_wake,
  arcanist_second_verse, chronomancer_foregone_conclusion, druid_watching_pack,
  elementalist_threefold_argument, enchanter_seventh_layer, tinker_bench_turret.
  All effects are existing registered types; each has a tier-1 "both" upgrade.

**Modified:**
- `SchoolMasteryService.cs` — `PointsMarginalia = 1` → `PointsMarginaliaCommon/
  Uncommon/Rare = 2/3/5` (ruling R6).
- `ProgressionSweep.cs` — `SweepMarginalia` pass (guarded, deferral-safe when the
  card DB is empty or a card id is missing — never stamps on a deferral).
- `StarterDeckLoader.cs` — `SeedUnlockedPool` skips Marginalia cards (without
  this, 6 of 8 seed unlocked on day one — found before review, by reading the
  seeder rather than assuming).
- `Unit.cs` — `IsMidFightSummon` (summon-farm guard) + **implemented the `named`
  status** (half outgoing attack damage, movement hard stop). This fixes every
  existing "Name an enemy" card, which were ALL silent no-ops.
- `CombatManager.cs` — per-fight `_marginaliaFightTally` (cleared at both queue
  points), increment in `HandleUnitDeath` (enemy, non-player, factioned,
  non-summon), victory handoff to router gated `!PlayerSession.DebugCombat`,
  defeat clears; `SpawnRegistryUnit` marks summons.
- `EncounterRouter.cs` — `SavedCombatFamilyKills` carrier field.
- `ExpeditionManager.cs` — commit + toasts in `EmitCombatDeed`, plus
  `SaveManager.MarkDirty()` (deed writes previously never dirtied the save —
  also covered pre-existing `combat_won`).
- `CampusScreen.cs` — `ConsumeCampusCombatReturn` commits + clears the tally
  (campus resolution-boss fights are faction-pure — the densest Marginalia
  fights; they committed nothing before review round 1).
- `CampusRecordsPanel.cs` — "The Marginalia — Field Notes on the Enemy" section
  above the deal ledger, 8 rows.
- `CardLibraryUi.cs` — `BuildMarginaliaNote` lock note in the detail panel.

## Design notes worth keeping

- Kill flow: CombatManager tallies → victory hands to EncounterRouter →
  return host (Expedition OR Campus) commits to DeedCounts → ProgressionSweep
  derives the unlock on the next save. Losses/retreats/debug fights commit
  nothing. The sweep never double-pays (paid flags) and never stamps a deferral.
- `echo_last` vs `replicate_last_spell`: the replicate AURA fires on the cast
  that creates it when composed in a sequence (it reads `LastResolvedItem`
  *after* resolution) — self-echo. `echo_last` reads it *during* resolution and
  cannot echo itself. Use `echo_last` for "copy my previous spell" compositions.
- `ArchmageDefinition.IsVillainFaction` is true only for `astrologer` — the
  villain's forces still carry a Chronomancer-school Marginalia entry, which is
  correct (they're the most-fought faction).

## First-launch checklist

See `docs/marginalia_spec_v1.md` §6 — 8 items, including the two NEW behaviors
that predate this feature but ship with it: `named` actually working, and the
MarkDirty on deed writes.
