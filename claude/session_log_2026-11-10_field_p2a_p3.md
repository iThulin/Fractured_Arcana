# Session log 2026-11-10: the field, P2a (march fixes) and P3 (density)

Spec: `docs/province_field_v1.md`. Applied to the Mac checkout over `7a92659` plus P1 and P2,
all uncommitted. Not compiled on Claude's side.

## P2a (`Claude outputs/field_p2/apply_p2a.py`), confirmed working by Magos

Found by play: the trader window opened mid-march, the party walked on, a patrol caught it.

- `StrideStep` ends the march when `_narrativePanel` is visible.
- The roamer does not make contact on a step where `_ambushPending` is set.
- `OnPatrolCapturedPlayer` arms the castle defence only when `!_fieldRun`. A caught field
  party fights a plain fight. This was a ruling made by Claude. Revert if a field party
  should defend a Castle Heart.

## P3 (`Claude outputs/field_p3/apply_p3.py`), awaiting a build

- New `Scripts/Systems/Overworld/WorldGen/ProvinceField.cs`. `Fill(world, col, row)` runs once
  per province (`Province.FieldFilled`, saved). Target is one site per 6 tiles, clamped 8 to
  20, minimum spacing 2, fights capped at a third. Mix per 20: 6 fights, 4 story, 4 stashes,
  2 shrines, 2 refuges, 2 parleys. Existing places count toward the target.
- Called in `ExpeditionManager._Ready` before the window is built, field runs only, not in
  the pre-founding interval. Existing timelines gain sites province by province.
- New kinds appended last: `PoiKind.Stash`, `PoiKind.Shrine`, `POIType.Stash`,
  `POIType.Shrine`. Stash pays 12 to 24 gold plus splinters. Shrine gives 4 Essence. Both
  resolve on arrival with no window. Colours, window mapping, camp phrase and site card
  lines added.
- `OpenProvinceGround` now prints the province name, its tile count and how many tiles
  opened, so the reveal can be checked from the log.

## Known limits

- The window is radius 12. A province that runs past it opens as the window slides.
- Fill is not terrain aware: no preference for roads, junctions or high ground (P4 work).
- Site modifiers (F8) and the enemy roster on the card are still not built.
- Stash and Shrine use the plain coloured marker. No model.
- Numbers (density, mix, stash pay, shrine Essence) are first guesses for the P3 gate.

## Next

Tune P3 by play, then P4: chokepoints, guards and the province border.
