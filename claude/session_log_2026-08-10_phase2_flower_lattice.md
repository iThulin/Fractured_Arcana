# Session log — 2026-08-10 — Phase 2 — the flower lattice (LatticeVersion 3)

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana` via device
bridge. **COMMITTED** (6 files). Supersedes the "strict corner" cut in
`session_log_2026-08-10_phase2_strict_corners_plateau.md`.

## Why (user's scribbled /3 diagram)
The literal /3 rep-tile puts children at 1/√3 rotated 30° — the six pieces around
the centre child ARE the corner pieces (they sit on the tile's vertices, shared
3-ways). Excluding them leaves ONE tile per district, which is why the strict rule
collapsed counts and forced a 7-district founding. The user's scribble + "still
leaves 6 tiles per district" + the earlier bonus-corner sentence describe the
next-finer cut of the family: **children at 1/3 scale, UNROTATED** — each district
holds a whole 7-hex flower entirely inside its strategic tile (ring children touch
the tile edge EXACTLY: 0.5774 + 0.2887 = 0.8660 = the parent apothem), and the
cells on the tile's vertices are the shared corner pieces.

## The lattice (verified numerically, incl. C# % semantics)
- `DistrictCentre(dq,dr) = (3dq, 3dr)` — trivial index-9 sublattice, no rotation.
- District tiles: centre (Plaza) + 6 ring (Lawn) — ALWAYS present, wholly inside.
- Vertex (corner) cells: at the 6 diagonal child-offsets `(2,-1),(1,1),(-1,2),
  (-2,1),(-1,-1),(1,-2)` from a centre; `CornerOwners` finds the 3 owning districts
  (the diagonal neighbours that are ≡0 mod 3 in both coords). A corner cell is laid
  ONLY when all three owners are unlocked → the "expand into both neighbours, get
  the bonus tile" mechanic.
- Atlas grounds transform: `Scale = 1/3`, **no rotation** (was 1/√3, −30°), on the
  home tile at plateau height. Campus child hexes now share the world's flat-top
  orientation.

## Founding restored to 3 districts
`GenerateDefault`: (0,0),(1,0),(0,1) unlocked; rings 1–2 lockable. Tiles = 3×7
flowers + the one vertex all three share (child (1,1)) = **22 tiles**.
`LatticeVersion = 3`; SaveManager migrates `< 3` by regenerating (dock preserved) +
unplacing stranded buildings.

## Placements — the ORIGINALS come back
All 11 valid, zero collisions: grand_hall(0,0), dormitory(1,0), armory **(2,0)**
(reverted to original), gatehouse_yard **(0,2)** (reverted), observatory **(1,2)**
(reverted), sanctum(1,1) — now sits on the founding BONUS CORNER (the tri-district
vertex; thematically apt), belfry(0,-1), refectory(1,-1) (kept from last round),
infirmary(-1,0), gatehouse(0,1), library_wing(-1,1). Free founding tiles: 11.

## Test in Godot
1. Load → one migration line; campus tab shows 3 flowers + the shared corner tile
   (22 tiles), no console errors; all foundational buildings/landmarks placed.
2. World map → city on its raised 3-tile plateau; zoom in (or Return to Campus):
   each bordered strategic tile holds a complete small 7-flower INSIDE it; the one
   corner tile sits on the vertex the three districts share; nothing overhangs.
3. Buildings click through to panels as before; portal beacon/seat/POIs hidden in
   city view.

## Watch for
- Child hexes are now 1/3 world-tile scale (small): check label legibility at the
  city-view zoom floor (CamDistMinCity 1.5) — labels may want a size pass later.
- Empty vertex notches at the city's outer corners (locked-corner cells) are the
  decorative-space hook, deliberately unfilled.

## Next
- Floating building panels over the city (retire the overlay).
- Growth trigger: UnlockDistrict spend → annex tile; bonus-corner reveal moment.
- Decorative dressing for locked vertex notches; district tint pass.
