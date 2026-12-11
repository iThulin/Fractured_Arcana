# Session log 2026-11-22: removals Tier D

Windows checkout, branch `ui/daylight-glass`, uncommitted over `43e3804` together with
Tier C (`claude/session_log_2026-11-22_removals_c1.md`). **No build has been run on any of
it.** 728 lines removed across five files, 117 added.

## Rulings (Magos, 2026-11-22)

1. First: keep resuming a castle sortie working. Steps 1 and 2 were done under that.
2. Then: "do the castle removals". A castle sortie in progress is ended when the strategic
   map loads, which frees the rest.

## Steps 1 and 2 (`Claude outputs/removals_d/apply_d1d2.py`)

- One view: no M key, no "Switch to 2D" button, every outing opens on the 3D table. The
  "Classic Exploration" debug checkbox is gone (the flag stays, always false in play).
- The castle's words: 23 places that chose between a party's wording and the castle's now
  say the party's.

## The castle's run (`apply_e.py`, `apply_e2.py`, with `cs_scan.py`)

**E1.**
- `ExpeditionAnchors.PruneDeadSorties` (run as the strategic map loads) banks a live castle
  sortie with `BankFrozenCastle`: the castle makes camp where it stood, with its fuel and
  what it had gathered, and a report says so.
- `ExpeditionManager._Ready` always runs as a field party. If the scene is entered with
  the castle's run kind it logs an error and runs as the primary party.
- The scrying table's castle row is gone.

**E2, by a scanner that reads C# strings and comments properly.**
- 20 `if (_fieldRun)` and `if (!_fieldRun)` statements settled: the field's branch kept,
  the castle's deleted. Among them: the chassis and crew set-up of a run, the castle's
  fuel write-back, the leash drain on the Hull, the lens charting a site the castle cannot
  work, the castle's gate defence compile, the castle's sortie slot and busy days, the
  weather line's fuel, Hull and scry readout.
- 22 conditions that only added `_fieldRun &&` or `!_fieldRun ||` lost that part.
- Six methods always returned before their castle half. Those unreachable halves are
  deleted: `RecordCastleWorldPosition`, the dry-furnace dialog, parking from the dry
  furnace, the docking after a run, `ParkCastle`, the one-step `SpellRetrace`.
- The last plain reads settled: ford penalty, extra patrols, field rules, brisk walk,
  spell rules, stride cost text, sortie days, Make Camp never shown, `CanRetrace`.

`_fieldRun` is read 4 times now (was 97 on 2026-11-10). It is always true.

**How it was checked without a compiler:** every edit keeps the branch a field run already
took, so a field run's behaviour is unchanged by construction. Braces and parentheses
balance in code (strings and comments excluded) after each script. Each deleted range was
checked to be balanced on its own.

## Left for a later build

| What | Where |
|---|---|
| Three castle-only methods that return at once for a party (`if (... \|\| _fieldRun \|\| ...) return;`), and `onRoad` | `ExpeditionManager.cs`: Make Camp's handler, road-follow, road-pick |
| Now-unused private members: `ShowPrologueLegible`, `CrewSummary`, `IsCastleLogisticsPoi`, `_crew`, `_crewAssign`, `_hasLastMove` and its fields, `OnView3DTogglePressed`, `CloseWindow3D`, `BuildConsumableLoadout` | `ExpeditionManager.cs`, `StrategicView.cs` |
| `CycleState.CastleSortie` and its readers (never live after load now) | `ForcesScreen`, `Interval`, `FirstLunation`, `Administrator`, `SortieThreats`, `StrategicView` (Bank the furnace, the castle's "in the field" status), `StrategicView.Tutorial.GoHome` |
| "Hull" and "MaxHull" as names for health; "fuel" as the name of the party's days (`MaxFuel`, `StepsRemaining`) | `ExpeditionManager.cs`, about 200 uses |
| The creeping fog | Stays. A party outside its province is in fog |

## If the build fails

Everything is uncommitted, so `git checkout -- Scripts` returns to `43e3804`. The scripts
are in `Claude outputs/removals_c1` and `Claude outputs/removals_d`, in the order:
`apply_c1.py`, `apply_c2.py`, `apply_d1d2.py`, `apply_e.py`, `apply_e2.py`.
Likely warnings, not errors: unused private members and locals.
