# Field march v2: the strategic map march by terrain (2026-11-10)

Ruled by Magos on 2026-11-10. Built as FM1 and FM2, uncommitted over `03a64f8`, untested.

## Why

A 40-tile march cost 168 days (4 a tile), half a timeline. A party whose straight line
started on water never moved at all (the seat on a lake shore).

## Rules

| # | Rule |
|---|---|
| M1 | A party takes the quickest way over land (FM1 flood, FM2 weighted). The straight line is only the fallback when there is no way. |
| M2 | Days to enter a tile: open ground and roads 1; forest, hills, swamp, marsh, snow 2; mountain, volcanic 3. A river edge with no bridge adds 1. Crossing into a province whose court is Hostile adds 3, once. |
| M3 | Within the castle's reach every tile costs 1 (as PR82). |
| M4 | A party may be ordered onto any land tile, charted or not. It charts a corridor as it walks. |
| M5 | Second tries: no change for now. Revisit after play. |

## Code

`FieldMarch.cs`: `StepDays`, `DayDistances` (cached per destination, day and castle),
`DaysBetween`, `DaysLeft`, `NextStep`, constants `OpenDays`, `RoughDays`, `MountainDays`,
`RiverDays`, `HostileBorderDays`. `CanMarchTo` no longer refuses unseen ground.
`WorldClock.cs` and `StrategicView.cs` read `DaysLeft`. The march dialog and the move hint
state the costs. `ProvinceSaveAssert.Reach.cs` accepts a far walk equal to its tile count.

## Left as is

- `FieldMarch.DaysPerTile = 4` and `TilesPerLunation` still exist (the assert, and the reach
  ring in `StrategicView.Dispatch.cs` line 696, which now understates a moon's walk).
- "Tiles to go" is the straight-line distance, so it undercounts a detour.
- Open bug: a field deploy at the castle near (75,13), Southwest Rime (seeped, garrisoned),
  opened the expedition scene with no field UI and the flat grid. Looks like an exception
  in `ExpeditionManager._Ready`. Needs the Godot error text.
