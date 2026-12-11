# Session: Quest Event Shim (Step 1 of 9)
**Date:** 2026-07-21

## What shipped
`QuestEvents.cs` — the quest event shim (quest spec §8.1, architecture step 1).

### New file
- `Scripts/Data/FeatureBuilders/QuestEvents.cs` — static class, 14 event-ID
  constants, `Raise(eventId, kingdom?, qualifier?)` sets `qe_*` world flags
  and returns Snapshot-Diff toasts, plus `RaiseBuilding` convenience and
  `PushToasts` helper.

### Modified files (4)
- `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs`
  - `OnNegotiationReturned`: raises `negotiation_deal` / `negotiation_walkaway`
  - `RestoreFromCombat` win branch: raises `combat_won` / `patrol_slain`
  - `RestoreFromCombat` loss branch: raises `combat_lost`
  - Patrol compulsion path: raises `patrol_compelled`
- `Scripts/Systems/Strategic/KingdomTickSimulation.cs`
  - `FallToAggressor`: raises `siege_fell`
  - `SeizeForGuild`: raises `siege_seized`
  - `ResolveWarfront` repelled branch: raises `siege_repelled`
  - `ApplyIntervention`: raises `intervention_won` / `intervention_lost`
- `Scripts/Systems/Overworld/Expedition/CorruptionSpread.cs`
  - Corruption advance loop: raises `corruption_advanced` (with `lv{N}` qualifier)
  - Archmage flip: raises `archmage_corrupted`
- `Scripts/Systems/Campus/CampusScreen.cs`
  - `TryBuildOrUpgrade`: raises `building_completed` via `RaiseBuilding`

### Flag convention
All flags are `qe_`-prefixed, timeline-scoped (WorldFlags via `SetFlag`).
Quest JSON objectives gate on them by name:
- `qe_negotiation_deal` / `qe_negotiation_deal_{kingdom}`
- `qe_patrol_compelled` / `qe_patrol_compelled_{kingdom}`
- `qe_combat_won_{kingdom}` / `qe_patrol_slain_{kingdom}`
- `qe_siege_fell_{kingdom}` / `qe_siege_seized_{kingdom}`
- `qe_corruption_advanced_{kingdom}` / `qe_corruption_advanced_lv2`
- `qe_building_completed_{buildingId}_t{tier}`

### Architecture plan appended
Build order (steps 1–9) added as §7 of `docs/quest_hooks_compendium_v1.md`.

### Correction logged
Previous session claimed `CampusHexGrid` existed with `BuildingClicked`/
`TileClicked` events and a radius-5 disc. This is wrong — the campus is
`CampusScreen.cs`, a tabbed UI with building cards and buttons. Step 2
(campus vignette host) must create the spatial interaction layer from scratch.

## Next steps
Step 2: campus vignette host (landmark markers + narrative panel on campus).
Or step 3: cycle sweep + log regroup if content authoring isn't blocked on
campus interaction yet.
