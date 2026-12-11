# Session log — 2026-08-05: Scriptorum first-visit upgrade gate

## Symptom (playtest report)

Build a Scriptorum, click it, land on `CardUpgradeScreen` — no card can be upgraded.
Return to campus, re-enter the Scriptorum, upgrades work. Reproducible on the first
visit only.

## Root cause

`BuildingEffectApplier` now gates every building effect on
`BuildingSaveData.IsFunctional` (`GuildSaveData.cs:418` — `Tier > 0 && IsPlaced`),
not on `Tier` alone. Siting is therefore a required second step, and it is the step
that was not wired to a feature-flag recompute.

Sequence, matching the playtest console verbatim:

1. **Build.** `CampusScreen.TryBuildOrUpgrade` sets `Tier = 1`; `IsPlaced` is still
   `false`. Its caller (`CampusScreen.cs:801`) runs `RefreshAll()` →
   `CalculateRunBonuses`, which **skips the building** (`!IsFunctional`). No flag set.
   Console shows `Built Scriptorum tier 1.` with **no** `[Building] Feature unlocked:`
   line — that absence is the whole bug in one line of log.
2. **Site.** `OnCampusPlacementConfirmed` → `CampusGridManager.PlaceBuilding` sets
   `IsPlaced = true`, then called **`RefreshBuildingList()`, not `RefreshAll()`**.
   The map re-rendered; `PlayerSession`'s flags were never recomputed.
3. **Enter Scriptorum.** `CardUpgradeScreen.cs:617-622` reads
   `PlayerSession.HasFeature("card_upgrade_stage_N")` → `maxUpgradeStage = 0` →
   `gated = true` → every upgrade button disabled, gate label shown.
4. **Return to campus.** Scene reload → `RefreshAll()` → building now `IsFunctional`
   → `[Building] Feature unlocked: card_upgrade_stage_1` finally prints.
5. **Re-enter.** Works.

The deeper fault: `PlayerSession._activeFeatures` is *derived* state recomputed at
four scattered call sites (`CampusScreen.RefreshAll`, `ExpeditionManager`,
`DeckEditorUi`, and nothing else). Any save mutation that changes `IsFunctional`
without passing through one of them leaves the flags stale.

## Fix applied

1. `CampusScreen.OnCampusPlacementConfirmed` — `RefreshBuildingList()` → `RefreshAll()`.
   Siting a building now applies its effects immediately (feature flags, `MinDeckSize`,
   `CardSlotCost`, `DisenchantSplinterBonus`, negotiation tokens).
2. `CardUpgradeScreen._Ready` — recompute flags on entry
   (`ClearRunState` / `CalculateRunBonuses` / `ApplyCampusEffects`), mirroring the
   defensive block `DeckEditorUi.cs:262-264` already had. The screen no longer depends
   on which scene ran last.

Not compiled or run-verified in this session.

## Blast radius of the same staleness

- `CardMintService.cs:143-145` reads the same three `card_upgrade_stage_*` flags for
  mint stage caps — fixed by (1) on the campus path, still has no defensive recompute
  of its own.
- `DeckEditorUi.cs:652` (`card_disenchant`) was already immune via its own recompute.
- `forbidden_archives` is still set and never consumed (see
  `docs/progression_card_acquisition_v1.md` §1).

## Recommended follow-up

Collapse the four recompute sites into one `BuildingEffectApplier.Sync(save)`, or make
`PlayerSession.HasFeature` derive from `SaveManager.ActiveSave` on demand so no caller
can observe a stale flag. The current shape guarantees this bug recurs the next time a
screen reads a flag without refreshing first.
