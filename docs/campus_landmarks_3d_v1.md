# Campus landmarks on the 3D grid — spec v1

Date: 2026-08-03
Restores the landmark layer that went dark when the 2D `CampusHexGrid` was
retired in favour of Grant's 3D `CampusGridManager` (`489d95d`).

---

## 0. Correction to the merge analysis: the geometry never changed

The 2026-08-03 merge analysis (deleted, in git history) characterised the two campus schemas
as **disc (radius 5) vs rectangle (11×11)**. That was wrong, and the decision to
adopt Grant's system was made partly on that false premise.

`CampusMapSaveData.GenerateDefault` on Grant's side emits a **hex disc of radius
5** — the same coordinate space as before:

```csharp
GridWidth  = radius * 2 + 1,   // 11 — a bounding-box descriptor, not a layout
GridHeight = radius * 2 + 1,   // 11
...
for (int q = -radius; q <= radius; q++) {
    int rMin = Math.Max(-radius, -q - radius);
    int rMax = Math.Min( radius, -q + radius);
    ...
}
```

`GridWidth`/`GridHeight` describe the bounding box of a disc, not a rectangular
grid. The error was inferring layout from field names without reading the
generator body.

**Consequence, and it is good news:** every authored landmark coordinate is still
valid. All six sit within radius 5 of the origin:

| landmark | label | Q, R | hex distance from origin |
|---|---|---|---|
| `belfry` | BL | 0, −4 | 4 |
| `refectory` | RF | 3, −4 | 4 |
| `infirmary` | IF | −3, 1 | 3 |
| `observatory` | OB | 3, 1 | 4 |
| `gatehouse` | GH | 0, 4 | 4 |
| `library_wing` | UW | −3, −1 | 4 |

No landmark positions need re-authoring. This is a wiring and rendering job, not
a content job.

The 2D→3D decision itself stands — that difference was real
(`Node2D` + `_Draw()` vs `HexGridManager` subclass with 3D tiles).

---

## 1. Design constraint

Grant deliberately kept campus-only concepts out of the shared combat types —
`_buildableMask` and `_buildingAtHex` are parallel dictionaries on
`CampusGridManager` rather than new fields on `TileData`, with the stated reason
that `TileData` is a shared combat type. **Landmarks follow the same rule.**

Practically: no `CampusLandmarkData` type may appear in `TileData`, `HexTile`, or
`HexGridManager`. The campus maps landmark state to a plain `Color` and `string`
before it crosses that boundary.

---

## 2. Data layer — no changes

`CampusLandmarkData` (687 lines) and `CampusLandmarkRegistry` are pure data with
no Godot dependency. `State(Func<string,bool>)` and
`GetEncounter(Func<string,bool>)` already do the flag-derived phase resolution.

Only fix needed: the stale header comment at line 22 naming `CampusHexGrid.cs` as
its rendering collaborator.

---

## 3. `HexTile` — one generic addition

`HexTile` already carries three independent `Label3D` overlays (`_glyphLabel`,
`_growthLabel`, `_memorialLabel`). `SetMemorial(MemorialData)` at line 816 is the
closest precedent: an authored point of interest on a hex with a floating label.

Add a campus-agnostic equivalent, modelled on `SetMemorial`'s lazy-construction
pattern:

```csharp
/// <summary>Generic point-of-interest label. Campus landmarks use this; nothing
/// combat-side does yet. Deliberately takes a plain string and Color so no campus
/// type crosses into this shared combat node (same rule as CampusGridManager's
/// _buildableMask).</summary>
public void SetPoiLabel(string text, Color tint)
public void ClearPoiLabel()
```

Reuse `_memorialLabel`'s font size / offset constants from `UITheme` rather than
introducing new ones.

**Do not** route this through `RefreshVisualState()` — `CampusGridManager` runs
with `UseBlendedTerrainMesh = false`, so `ApplyVisualToTile` takes the
colour-switch branch and never calls it.

---

## 4. `CampusGridManager` — the bulk of the work

### State, parallel to the existing masks

```csharp
/// <summary>Parallel to Tiles — empty string = no landmark. Mirrors _buildingAtHex
/// so a click can resolve a hex back to its landmark id.</summary>
private readonly Dictionary<Vector2I, string> _landmarkAtHex = new();

/// <summary>Parallel to _landmarkAtHex — the flag-derived phase, cached at stamp
/// time so redraws don't re-run the flag predicate per tile.</summary>
private readonly Dictionary<Vector2I, CampusLandmarkData.LandmarkState> _landmarkStateAtHex = new();
```

Add both to `ClearTiles()` (currently clears `Tiles`, `_buildableMask`,
`_buildingAtHex` — line ~142).

### Accessor, mirroring `GetBuildingIdAt`

```csharp
public string GetLandmarkIdAt(Vector2I coord) => _landmarkAtHex.GetValueOrDefault(coord, "");
```

### `LoadLandmarks` — port of the retired 2D method

Port the logic from `858054d:Scripts/Systems/Campus/CampusHexGrid.cs` lines
133–170, preserving all three of its behavioural rules:

1. **Clear first.** Wipe existing stamps and restore each affected tile's base
   visual via `ApplyVisualToTile(tile)` before re-stamping, so a refresh is clean.
2. **Buildings win.** If `_buildingAtHex[coord]` is non-empty, skip the landmark
   entirely — the building *is* the restoration.
3. **Missing hex is an error, not a crash.** `GD.PrintErr` and `continue` when a
   landmark's `(Q,R)` has no tile. With the coordinate spaces confirmed identical
   (§0) this should never fire; keep it as the canary if `GenerateDefault`'s
   radius ever changes.

```csharp
public void LoadLandmarks(System.Func<string, bool> hasFlag)
```

Must be called **after** `LoadFromSave` — it reads `_buildingAtHex`, which
`LoadFromSave` populates.

### Visual application

After `ApplyVisualToTile(tile)` has set the terrain colour, overlay the landmark
tint on the tile node and set the label:

```csharp
Color tint = state switch
{
    CampusLandmarkData.LandmarkState.Ruined   => /* desaturated / dim */,
    CampusLandmarkData.LandmarkState.Active   => /* highlight — this is the call to action */,
    CampusLandmarkData.LandmarkState.Restored => /* settled, positive */,
};
tile.TileView.SetBaseColor(<terrain colour>.Lerp(tint, <strength>));
tile.TileView.SetPoiLabel(lm.HexLabel, tint);
```

Lerp rather than replace, matching how `ApplyVisualToTile` already blends spawn
tints (`color.Lerp(UITheme.SpawnTintPlayer, UITheme.SpawnTintStrength)`). Add the
three colours and the strength constant to `UITheme` next to the existing
`CombatTile*` / `SpawnTint*` entries — do not inline literals.

`Active` must be the loudest of the three; it is the only state with player
action available.

---

## 5. `CampusInputController` — one signal, one dispatch branch

Grant's signals are Godot `[Signal]` delegates, not C# events. Match that.

```csharp
[Signal] public delegate void LandmarkClickedEventHandler(string landmarkId, Vector2I axial);
```

`HandleClick()` (line 179) currently dispatches building-or-empty. Insert
landmark between them:

```csharp
string buildingId = _grid.GetBuildingIdAt(coord);
if (!string.IsNullOrEmpty(buildingId))
    EmitSignal(SignalName.BuildingSelected, buildingId, coord);
else if (!string.IsNullOrEmpty(_grid.GetLandmarkIdAt(coord)))
    EmitSignal(SignalName.LandmarkClicked, _grid.GetLandmarkIdAt(coord), coord);
else
    EmitSignal(SignalName.TileClicked, coord);
```

Building stays first. `LoadLandmarks`' buildings-win rule already guarantees a hex
never holds both, so this ordering is belt-and-braces, not load-bearing.

---

## 6. `CampusScreen` — three edits

The handler `OnCampusLandmarkClicked(string landmarkId, Vector2I coord)` already
exists at line 3032 and is currently dead code. Its body already calls
`CampusLandmarkRegistry.Get(landmarkId)` and drives the narrative panel. It needs
no changes — only re-connection.

**a. Subscribe** — after line 692, matching the existing block exactly:

```csharp
_campusInput.LandmarkClicked += OnCampusLandmarkClicked;
```

**b. Stamp on load** — in `LoadCampusGrid()`, after line 2444:

```csharp
_campusGrid.LoadFromSave(save.Ledger.CampusMap, save.Ledger.Buildings);
_campusGrid.LoadLandmarks(save.HasFlag);          // ← add
_campusCameraController?.FrameGrid(_campusGrid.CampusGridBoundsMin, _campusGrid.CampusGridBoundsMax);
```

`save.HasFlag` is the same predicate the retired 2D call site used.

**c. Re-stamp after narrative completion.** Two existing comments already assert
this happens — line 3127 ("Landmark states may have advanced (ruined → active →
restored)") and line 3331 ("Landmark restamping happens in the RefreshAll that
follows (BuildUI)"). Confirm the `RefreshAll` → `BuildUI` path actually reaches
`LoadCampusGrid`; if it does, (b) covers this and the comments become true again.
If it does not, add an explicit `LoadLandmarks` call on that path. **This is the
one item in the spec I could not verify by reading alone** — it depends on
runtime call order through `RefreshAll`.

---

## 7. Verification

1. `dotnet build` clean.
2. Godot **4.6.1**, errors panel clean.
3. New game → all six landmarks visible at their authored coordinates with the
   correct two-letter labels (BL, RF, IF, OB, GH, UW). If any hex logs
   "landmark has no matching hex tile", §0's assumption has broken.
4. Click each landmark → its narrative panel opens with the correct current beat.
5. Complete a beat that sets a `RestoredFlag` → the tile's tint and state change
   without a scene reload (this exercises §6c).
6. Site a building on a landmark hex → the building wins visually, and clicking
   that hex emits `BuildingSelected`, not `LandmarkClicked`.
7. Landmark tints must not leak into combat — load a battle and confirm tile
   colours are unchanged.

---

## 8. Estimated shape

| file | change |
|---|---|
| `CampusLandmarkData.cs` | 1-line comment fix |
| `HexTile.cs` | +~35 lines (`SetPoiLabel`/`ClearPoiLabel`) |
| `UITheme` | +4 constants |
| `CampusGridManager.cs` | +~70 lines (2 dicts, accessor, `LoadLandmarks`, `ClearTiles` update) |
| `CampusInputController.cs` | +1 signal, +2 lines in `HandleClick` |
| `CampusScreen.cs` | +2 lines |

No new scenes, no new assets, no save-schema change.
