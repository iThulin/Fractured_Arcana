# Session log — 2026-08-10 — Phase 2 /3 lattice — strict corners, city plateau, portal

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana` via device
bridge. **COMMITTED** (6 files). Follows `session_log_2026-08-10_phase2_slash3_lattice.md`.

## User feedback addressed (screenshots)
1. Campus tiles rendered BEHIND/UNDER neighbouring world prisms → **city plateau**.
2. Campus tiles poking out of districts → **strict corner rule** + growth bonus tile.
3. Gold city beacon (= the PORTAL BUILDING) looming in city view → hidden there.
4. Return-to-Campus framing broken / clipping (camera aimed at y=0 under the raised
   city) → **camera target at plateau height** + framing factor 1.3.

## Strict corner rule (CampusMapSaveData)
`RebuildTilesFromDistricts`: each unlocked district lays its CENTRE child (Plaza);
a CORNER child exists ONLY when **all three** districts sharing that corner are
unlocked (`CornerOwners(q,r)`: of a child's 6 neighbours exactly 3 are sublattice
points; inverse map dq=(a−b)/3, dr=(a+2b)/3). Nothing pokes out of the city, and
unlocking the third district around a corner CREATES that corner tile — the user's
"bonus tile" mechanic, exactly.

**Consequence:** 3-district founding would yield only 4 tiles — cannot seat the 5
foundational buildings + 6 landmarks. **Founding is now the 7-district city** (home
+ all six neighbours; `GenerateDefault` rings loop, dist ≤1 unlocked, ring 2
lockable) → 13 build tiles (7 plazas + the 6 corners of the home tile).
`LatticeVersion = 2`; SaveManager migrates `< 2` by regenerating (EntryDockType
preserved) + unplacing stranded buildings.

**Placement remaps** (verified in Python: all valid, no collisions; 7 of 11 survived):
- armory.json startsBuiltAt (2,0) → **(2,−1)** (east district plaza)
- gatehouse_yard.json (0,2) → **(−1,2)** (plaza beyond the gatehouse, adjacent)
- CampusLandmarkData: refectory (3,−1) → **(1,−1)** (corner by the Dormitory);
  observatory (1,2) → **(1,−2)** (south-east district plaza)
- Unchanged & valid: grand_hall(0,0), dormitory(1,0), sanctum(1,1), belfry(0,−1),
  infirmary(−1,0), gatehouse(0,1), library_wing(−1,1). Free tiles left: (−2,1),(−1,−1).

## City plateau (WorldAtlas3D)
`_cityPlateau` = max `TileHeight` over city tiles AND their 6 neighbours **+ 0.35**,
computed in `ComputeCityFootprint`. `TileHeightAt` returns it for city tiles, so the
city renders as a raised acropolis standing PROUD of everything beside it — campus
can never be occluded/clipped by neighbouring prisms. Routed through: RebuildTiles,
RebuildEdges (hA/hB), MarkerPos, window-preview ring, GhostPos. Grounds sit at
plateau+0.02, borders at plateau+0.06.

## Camera framing
`_cityCentre.Y = _cityPlateau` — the descend fly and city framing aim at the city
SURFACE, not the y=0 plane far beneath (this was the broken Return-to-Campus shot).
Fit factor 1.15 → 1.3. Wheel auto-enter/exit SNAP the target Y (no tween — FlyTo
lerps _camDist and would stomp wheel input for 0.8s).

## Portal + marker hiding
`AddMarker(node, col, row)` overload: any marker standing on a city tile joins
`_cityHiddenMarkers` (renamed from _homeSeatMarkers) — hidden in city view, back on
the world map. Applied to POI orbs and staging beacons (the beacon on the city IS
the portal building, per user) plus the existing seat block + label.

## Static verification
Comment/string-stripped delimiter balance OK ×4; all four JSONs parse; Python
verification of the strict rule (13 founding tiles, remap validity, corner-owner
triples, bonus-tile example (2,0) ← {(1,0),(0,1),(1,1)}).

## Test in Godot
1. Load → migration line ("regenerating; stranded buildings are unplaced") once.
   Campus tab: 13 tiles, no landmark/building errors in console.
2. World map: the 7-tile city reads as a RAISED plateau above its surroundings;
   nothing overlaps it; buildings/labels visible on it.
3. Return to Campus → framed shot of the whole city surface (no more ground-level
   terrain wall); borders around all 7 tiles; beacon/seat/POI markers GONE while
   zoomed in; back when you leave.
4. No campus tile pokes outside the bordered city; the 6 corner tiles sit fully
   inside (each corner's 3 owner tiles are all city).
5. Wheel out past 24 → world state returns markers; wheel in under 7 over the city
   → city state (target rises to the plateau in one step).

## Watch for
- Plateau +0.35 step and fit 1.3 are knobs.
- Migrated saves: armory/gatehouse_yard become UNPLACED (their JSON anchors moved);
  re-place them from the campus build list, or start a fresh guild to see the new
  founding layout with everything seated.
- Water neighbours flattened into the city plateau read as odd water-columns —
  acceptable for now (thematically the dock district); revisit at polish.

## Next
- Floating building panels over the city (keeps you in place; retires the overlay).
- District growth trigger: spend gold → UnlockDistrict (annex a strategic tile),
  bonus-tile celebration when a corner completes.
- Decorative dressing for locked-corner overhang space inside the city border.
