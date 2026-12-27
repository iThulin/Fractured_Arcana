# Session log, 2026-12-27: Waystones, and the last cuts

Both of the open rulings from `session_log_2026-12-27_cuts_round_2.md` were
answered by Magos: the previews are no longer opened, and the field party
raises Waystones.

## Built

- **Raise a waystone.** A field party standing on a discovered site can be
  posted to raise one: 60 materials, 7 days. Stopping early gives the materials
  back. It is a new posting in `FieldPostings`, so splitting the party, counting
  the days and the threats are the existing code. Spec: `docs/waystones_v1.md`.
  No saved field was added.
- **The waystone's card** says in plain words how many expeditions are left,
  what its traits are, and what Temper and Deepen do.
- **The posting sheet** says "No supplies." for a posting that uses none.

## Cut

- `CharacterStagingPreview`, its scene and its two panels.
- The standalone mode of `ExpeditionWindow3D`. The live view is unchanged.
- The random map generator from before map recipes: its layouts, density
  settings, theme accents and helpers. Every battlefield comes from a recipe. A
  grid given none takes the one its terrain maps to in
  `Data/Maps/terrain_map.json`, and an unknown recipe name is reported as an
  error and falls back the same way.
- `DensityPreset` stays: grass, flowers, rocks and trees read it.

## Checked

Compiled. The headless checks, one smoke suite and one campaign case ran, and
the campaign gives the same result as before the change. The tactics lines of
`--verify-maps` are identical before and after the cut. The drawing checks ran
on a software renderer.

Two drawing checks needed edits, because their boards are now recipe maps:
`verify_canopy.gd` looks up the middle tile instead of assuming one and uses a
forest that starts without elements, and
`verify_meadow.gd` allows for a rock that already pressed the grass.

The posting sheet and the waystone's card were looked at on a rendered map.

## Not done

- Castle modules cannot be installed from any screen, so the Waystone Conduit
  (one more expedition per waystone) cannot be had.
- Foreboding and True Names still show nothing on the 3D map, and the city's
  building card still lacks tier and blight text.

## Still to verify in the game

- Raise a waystone with a detachment while the rest of the party goes on.
- Step to it with another party, start an expedition from it, and see it close
  on the way back.

## Rulings needed

- Are 60 materials, 7 days and 1 expedition the right numbers? A new guild
  starts with 150 materials.
