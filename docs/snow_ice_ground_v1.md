# Snow and ice ground v1

Status: Stage 1 BUILT 2026-11-24 in the Mac checkout, uncommitted. Not yet seen in engine. Nothing here was compiled or rendered by Claude. Every colour and threshold is a first guess to be tuned in the inspector.

Owner request (2026-11-24): snow maps are "just a giant field of blue", combat tiles other than water and grass "are really lacking in identity", and effects should "come directly from the models". Target look: painterly snow scenes with white snow, blue shadows, dark exposed rock, ochre dry grass, a dark pond, a warm sun.

## 1. Why the basin was blue (read from live code)

1. No scene assigns `IceTexture`. The Ice layer fell back to `UITheme.CombatTileIce` (0.65, 0.85, 0.98), a flat saturated blue.
2. `terrain_splat.gdshader` had procedural treatments for grass, stone, sand and cliffs, and none for ice.
3. `frozen_basin` lit the board with a blue sun, blue ambient and blue fog.
4. Rocks, grass, flowers and canopy scatter only on Grass, Forest and Stone. Ice ground was bare.
5. The palette made every tile between the waterline and the peaks `ice`. There was no Snow terrain.
6. Frost imbuement tints ground toward near-white, so on a pale map the tiles that slide looked like snow.

## 2. Rules of the look

- Snow is the lightest thing on the board and it is lit warm. Blue belongs to shadow and hollows only.
- Ice is the darkest ground on a snow map: deep teal, smooth, with pale cracks and a sky sheen. It is where you slide.
- Rock and bare earth show through. They are the dark and warm accents that stop the board reading as one value.
- One rule, one material: **dark ice means you slide.** Ice terrain now slides, the same as Frost ground.

## 3. What Stage 1 builds

### 3.1 Snow terrain
- `TileTerrainType.Snow` appended (ordinal 8). The enum stays append-only. Old saves are unaffected.
- No texture. `snow_ground` block in the splat shader, same pattern as sand:
  - lit tone and hollow tone mixed by two rotated noise octaves
  - a bare-ground tone (ochre dry grass) breaking through where the noise is low, set by `snow_bare_amount`
  - light mottle and fake drift relief bent into the normal
- Move cost 1, walkable, no rule. Snow does not slide.

### 3.2 Ice material
- `ice_ground` block on the existing Ice layer (6):
  - deep to light teal by low-frequency noise
  - sparse pale crack lines (contour lines of the shared noise, two scales)
  - normal flattened so the sheet reads smooth against the drifted snow
  - a view-angle sheen toward a sky colour (the splat shader has specular disabled, so the sheen is mixed into the colour)
  - a pale frosted rim where ice meets other ground

### 3.3 Snow cover on objects
- `Assets/Shaders/snow_cover.gdshaderinc`: one function, `snow_cover_mask(up, noise01)`, plus four tuning uniforms per material.
- One global shader uniform, `snow_cover` (0 to 1), declared in `project.godot` under `[shader_globals]` and registered at runtime as a guard. Set per map from the recipe atmosphere key `snow_cover`. Reset to 0 on maps that do not name it.
- Used by:
  - `painterly_rock.gdshader`: snow caps on upward faces of every scattered rock
  - `terrain_splat.gdshader`: snow on Stone tops (rock shows through in patches, `snow_on_stone`) and on the upward parts of cliff faces
- Not yet used by the canopy shader. Canopy does not scatter on Snow or Ice today.
- No shelter test. Ground under an overhang still gets snow. Accepted.
- Because it is one global number, a fight can change it. A storm event could raise it over a few rounds. Not built.

### 3.4 Slide rule
- `TileData.IsSlick`: Frost element or Ice terrain. `TileEntryReactions.TrySlide`, the move preview line and the tile tooltip read it.
- Frost laid on Snow ground during a fight (the Snow kit's storm) renders as a dark ice glaze, not a white tint, so storm ice is visible. Gated by `imbue_frost_glazes_snow`. This is the only imbuement change. The imbuement system itself is untouched and is due its own review.

### 3.5 Maps and light
- `frozen_basin`: palette becomes water (under 0.14), ice (under 0.27, the frozen shallows), stone (over 0.8), snow. The frost `element_patch` becomes an ice `patch`. Warm sun, blue ambient at lower energy, paler fog, `snow_cover` 0.7.
- `frost_steppe`: warm sun, `snow_cover` 0.35. Palette unchanged (grass steppe with ice).
- Ten battlefield recipes, `Snow` skin: default ground becomes snow, same light as the basin, `snow_cover` 0.7.
- Ten battlefield recipes, `Tundra` skin: warm sun, `snow_cover` 0.35. Default ground stays grass.
- Both skins: the ice band is narrowed because it now slides. Was "under 0.35" (a third of the board). Now "under 0.20" on dry boards. On `bf_ford` and `bf_causeway` the old ice rule sat behind the water rule and never matched. It is now a shore band just above the waterline (0.40 to 0.48, 0.45 to 0.53).
- No-recipe fallback (`MapField.ClassifyTerrain`): Snow and Tundra themes give snow, with ice under 0.26.
- Vista bias and castle fields on Snow or Tundra hexes use snow.
- Rocks scatter on Snow (`RockOnSnow`, default on).

### 3.6 Ground marks
- Off by default. Hold Alt in a fight to show them (refresh is on the 0.2 s outcome tick). The code stays. Alt is also the station-weapon click modifier. The overlap is harmless.
- The turn panel says "Hold Alt to show element tiles." (Option on a Mac) from deployment until the fight ends, and only while Alt would show something: a tile with a mark or, on a map with trees, any element or reaction. Asked for by Magos on 27 December 2026.

## 4. Files

New:
- `Assets/Shaders/snow_cover.gdshaderinc`
- `Scripts/Systems/Combat/Terrain/HexGridManager.SnowCover.cs`

Patched:
- `Assets/Shaders/terrain_splat.gdshader`, `Assets/Shaders/painterly_rock.gdshader`
- `project.godot` (new `[shader_globals]` section)
- `TileData.cs`, `HexMeshBuilder.cs`, `HexGridManager.cs`, `HexGridManager.Visuals.cs`, `HexGridManager.Rocks.cs`, `MapRecipe.cs`, `MapField.cs`, `CastleDefenseCompiler.cs`
- `TileEntryReactions.cs`, `CombatManager.cs`, `CombatManager.Outcome.cs`, `TooltipManager.cs`, `UITheme.cs`
- `Data/Maps/frozen_basin.json`, `Data/Maps/frost_steppe.json`, and `bf_amphitheater`, `bf_cauldron`, `bf_causeway`, `bf_courtyard`, `bf_ford`, `bf_grove`, `bf_kiln`, `bf_spine`, `bf_terraces`, `bf_warren`

## 5. Tuning guide (inspector, terrain_splat material unless noted)

| If you see | Change |
|---|---|
| Snow blown out to pure white | lower `snow_lit`, or `sun_energy` in the recipe |
| Snow still reads blue | lower `snow_shade_amount`, or desaturate `snow_shade` |
| Too much or too little dry grass showing | `snow_bare_amount` (0 turns it off) |
| Ice too dark or too close to water | `ice_deep`, `ice_light` |
| Cracks too busy or invisible | `ice_crack_strength`, `ice_crack_width`, `ice_crack_scale` |
| Stone tops all white or all bare | `snow_on_stone` |
| Rocks buried or bare | `snow_cover` in the recipe, then `snow_cover_threshold` on the rock material |
| Hard snow line on rocks | `snow_cover_softness`, `snow_cover_jitter` on the rock material |

## 6. Rulings taken by default (owner delegated)

- SG1: Ice terrain slides. Balance change on every map with Ice tiles, softened by the narrower ice bands in 3.5.
- SG2: Snow is procedural. The unused
  `Assets/Terrain/Snow_Hextile_texture` was deleted on 2026-12-27.
- SG3: Ground marks are off unless Alt is held.
- SG4: Readability style guide rule 2 changes from "ground with a rule gets a drawn pattern" to "ground with a rule gets its own material". Drawn marks are for things with no body: telegraphs, zones, posts. The guide itself is not yet rewritten.

## 7. Known gaps and debts

- `ice_ridge` and `ice_spire` have no bespoke model.
- No dark trees. Canopy does not scatter on Snow.
- The far field and sky are untouched (Stage 3). The far field does pick up Snow from the palette.
- `frozen_basin` still fails its own tactics check (cover 0.09 under 0.20). Scattered rocks are dressing, not cover.
- The imbuement look is unreviewed.
- Enemy planners do not know ice slides. They never avoided Frost either.
- Possible old bug seen while reading: the sand and water blocks of the splat shader build their fake-relief normal Y-up (`vec3(x, 1, z)`) and write it to `NORMAL_MAP`, which reads X and Y and rebuilds Z. The new snow block uses Z-up. If sand looks oddly dark or flat, this is the first place to look. Not touched.

## 8. Stage 2 and 3 (not built)

- Stage 2: ochre grass tufts on Snow, models for ice ridge, ice spire and dead or snow-laden trees, snow cover in the canopy shader.
- Stage 3: far field mountains, sky colour and clouds.
