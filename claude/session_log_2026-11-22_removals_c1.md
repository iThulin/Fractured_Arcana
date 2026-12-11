# Session log 2026-11-22: removals Tier C, steps 1 and 2

Windows checkout, branch `ui/daylight-glass`, uncommitted over `43e3804`.
Plan: `docs/field_p7_removals_plan.md`.

## Step 1: the switch (built, played by Magos: nothing broke)

`StrategicView.CastleSortieRetired` hid the Sortie button and made `CanSortie` refuse, so
nothing could launch a castle run. No code was deleted.

## Step 2: the deletion on the strategic side (`Claude outputs/removals_c1/apply_c2.py`)

No build run yet. 350 lines removed from `StrategicView.cs`, 2 changed in
`StrategicView.Dispatch.cs`.

Removed:

- `ShowDeployConfirm`: the launch drawer. It only ever opened for the castle's sortie.
- `CanSortie`, `CastleLaunchPoint`, `OnSortiePressed`.
- The Sortie button: its field, its creation, its refresh, its place in the orders row.
- The castle's half of `Deploy`. `Deploy` now sends a field party or logs an error.
- The castle's branch of `OnStagingClicked`: every beacon is a place card.
- The step 1 switch and its line.

Kept, and why:

| Thing | Why |
|---|---|
| `ExpeditionRunKind.Castle` | The home-party value for fights off the expedition map (prologue, portal strike, the return to the map) |
| `CycleState.CastleSortie` and its readers (`ExpeditionAnchors`, `ForcesScreen`, `Interval`, `FirstLunation`, `Administrator`, `SortieThreats`, `StrategicView.Tutorial.GoHome`) | A save with a castle sortie in progress can still be resumed and ended. Remove with Tier D |
| The castle's row on the scrying table | Same reason |
| `SortieThreats.cs` | `FieldWork` and `ProvinceControl` call it too |
| `BuildConsumableLoadout`, `DeployWindowRadius` | Now unused. Dead, harmless, to go with Tier D |
| `FirstLunation.Sortie` (the step's id) | The counter a field dive ticks. Renaming it would break saved progress |

## Next: Tier D, inside `ExpeditionManager.cs`

The castle-run branches: Hull, crew, fuel, weather on the hull, the creeping fog, the
single-step prompts, sighting halts, `DebugClassicExploration`, the 2D view, the old spell
effects kept for castle runs. To be done in several builds, one concern at a time.

Proposed order, smallest and safest first:

1. The debug paths (`DebugClassicExploration`, the dead checkbox) and the 2D view toggle.
2. The castle's language and readouts in the expedition HUD.
3. Crew and chassis effects on a run.
4. Fuel as a run budget, then Hull as a name for health.
5. The creeping fog and the single-step prompts.

Before step 1, a decision is needed on saves with a castle sortie in progress: end them on
load (the castle returns to camp), or keep resume working until the end of Tier D.
