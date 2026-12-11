# Session Log — 2026-07-24 — Painterly Water (S1 items 1–3 + Ghibli mirror + shoreline rework)

Art pass plan S1 ("the single biggest visual gap"), iterated live with in-game screenshots
to a working at-grade marsh shoreline. Written to the working tree on the Windows machine
(D:\Development\Fractured Arcana) — **not yet git-committed**.

## Files touched

- **`Assets/Shaders/painterly_water.gdshader`** — the one sanctioned transparent surface.
  Vertex ripple (2 crossing swells + noise, calmed near shore), per-pixel normals by
  finite-differencing the height function (the mirror *wobble*), banded sky-mirror with
  noise-wobbled band edges, drifting cloud reflections smeared by the ripple normal (the
  strongest mirror cue at a 30°+ tactical camera), fresnel body↔mirror blend, depth tint
  (baked + gated `hint_depth_texture` true thickness), depth-based shore foam, spill
  feather, sparkle dabs toward `sun_direction`, banded toon diffuse + banded glint.
  `render_mode depth_draw_opaque, cull_disabled, specular_disabled`.
- **`Scripts/Systems/Combat/Terrain/HexGridManager.WaterPlane.cs`** — spawner partial:
  welded plane over water tiles (playable + vista) + one-tile shore skirt, per-body
  waterlines, generation-time basin dig, baked vertex channels, grass-pattern material
  resolution (`WindNoise.CreateSeamless(512, 0.008, 24680)`). Exports under the user's
  `[ExportGroup("Water Shader")]` — preserve it.
- **`HexGridManager.cs`** — generate sequence: `GenerateVistaRing(field)` →
  `DigWaterBasins()` → `ApplyTileHeights()`; `SpawnWaterPlane()` after `SpawnCanopyProps()`.
- **`HexMeshBuilder.cs`** — beach blend + texture/height split + weighted corner weld
  (all below).

## The shoreline model (final form — reached through 4 user-screenshot iterations)

**Design intent (user-directed):** water sits AT GRADE — a hair below its lowest bank —
and seeps into neighboring tiles' noise dips. Marsh, not dug pond.

1. **Basin dig (`DigWaterBasins`)**: every connected water body (incl. vista water) is
   excavated ≥1 height step below its lowest adjacent land, AFTER the vista ring exists,
   BEFORE heights bake. Guarantees a bed under the surface; already-legal ponds untouched.
   Gameplay caveat: water tile Heights drop on maps that trigger it (push-falls etc).
2. **Waterline (per body)**: land-touching body → `lowestAdjacentBankTop − WaterShoreLip`
   (default 0.06 → at-grade marsh; raise to 0.2–0.3 for a recessed pond look — this ONE
   knob is the shoreline's personality and the natural S1.5 per-recipe parameter).
   Landless body (open sea) → `deepestBed + WaterFillDepth`.
3. **Beach blend (`BeachBlendWaterShores`, HexMeshBuilder)**: the historical "water/land
   seams ALWAYS cliff" veto is lifted in the three sync points — `Build()` edge rule,
   `BlendConnected`/`CornerComponent`, `SampleSurfaceWorldY` — which MUST stay in
   agreement or props float. Seams past `CliffHeightThreshold` (2) still cliff.
4. **Texture ≠ height**: texture/color components NEVER cross a water/land straddle
   (`textureRules` flag on `CornerComponent`; `texBlends` at mid-edges) even though
   heights weld — else the blue splat smears up the bank (observed). Land keeps grass to
   the waterline; the bed keeps blue. Hard texture handoff at the submerged boundary is
   acceptable pre-S2-sand.
5. **Weighted corner weld (`WaterShoreCornerSink`, default 2)**: water members count
   double in shore-corner means, sinking the whole boundary ring below the waterline.
   Unweighted, a 2-land/1-water corner lands EXACTLY on the default waterline →
   alternating above/below → spiky wedges + z-coplanar flicker (observed). Uniform
   components unaffected (constant weights cancel).
6. **Shore skirt + spill feather**: the plane extends one tile under adjacent land
   (buried = depth-culled; the waterline is the noisy terrain∩surface intersection — no
   hex silhouette, no vertex jittering). At-grade water legitimately floods neighbor
   noise dips, so COLOR.a bakes spill distance across the skirt and the shader fades
   spilled water out over `spill_fade_start`(0.40)→`spill_fade_end`(0.85) — nothing ever
   reaches the skirt's outer hex edge.
7. **Vista water joins the plane** (S1 item 6, forced by the Coast map seam): all water
   gathering/adjacency/skirt/shore-bake goes through `GetTileOrVista`; bodies span the
   playable boundary; the sea is one continuous surface.

## Baked vertex channels

COLOR.r = shore distance (0 at land edge), COLOR.g = depth (vs `WaterMaxDepthWorld`,
bed sampled via `SampleSurfaceWorldY`), COLOR.a = skirt spill distance, COLOR.b reserved
for S1.4 flow (packed angle).

## Foam

Depth-based by default (`foam_from_depth`, band `foam_depth_range` 0.18 wu): hugs the true
waterline and free-rims rocks/units standing in water. Baked-shore fallback when depth
reads off. Two-line Ghibli foam OFF by default (busy on hex ponds; re-enable
`foam_line_pos` for coasts). `edge_fade_distance` 0.08 — keep below the foam band.

## GOTCHAS (style-guide-§8 grade)

- **Godot front faces are CLOCKWISE seen from the front** (opposite OpenGL RH rule).
  First plane rendered only from underneath: built, logged, AABB fine, normals fine
  (normals do NOT affect culling), invisible from camera. Natural 60°·i corner order IS
  CW from +Y. Shader kept `cull_disabled` as insurance.
- **Container-side staged copies can be STALE cache** — trust `device_stage_files`
  metadata (bytes/mtime) over a same-turn local read when they disagree.
- **Stale conversation attachments** ("Download and open" an old one) silently revert
  newer on-disk state — cost the user's `[ExportGroup]` twice. Rule: stage-and-diff
  before every write, commit with the mtime guard.

## Decisions

- Stylized painterly reflection over planar SubViewport / SSR (user choice); uniforms
  leave room for a planar quality tier later.
- Transparent + depth_draw_opaque is safe ONLY because it's a single mesh — never copy
  ALPHA into scatter shaders.
- No refraction; TAA off; MSAA 4× unaffected.

## Verified against live files

- Tile top = `Height * HexTile.HeightStep` (0.6). `AxialToWorld` flat-top with `HexRadius`
  (default 1), corners at 60°·i. `CliffHeightThreshold = 2`. Terrain code lives in
  `Scripts/Systems/Combat/Terrain/` (GitHub sync stale on layout).
- Vista store: `VistaTiles` dict + `GetTileOrVista` (Vista.cs:65/78).

## Tuning entry points

- Live-tune via Remote inspector (disk edits don't hot-reload).
- Shoreline: `WaterShoreLip` (the big one), `WaterShoreCornerSink`, `spill_fade_*`,
  `foam_depth_range`/`foam_strength`, `TerrainSolidFactor` (wider/lazier ramps).
- Mirror: `reflection_strength`/`reflection_base`, `cloud_strength`/`cloud_scale`,
  `sky_horizon`/`sky_zenith`, `sparkle_threshold`.
- Depth mood: `WaterMaxDepthWorld`, `deep_color`, `alpha_deep`.

## Open threads

- **S1.4 flow vectors** (COLOR.b reserved) and **S1.5 per-recipe variants** (murky swamp /
  grey coast / clear lake — `WaterShoreLip` + tint + ripple per recipe) are the next bites.
- FrozenBasin ponds still splat — cracked-ice static variant is art plan map 16.
- Per-theme sky colors for the mirror await S12; sand layer (S2) completes the submerged
  texture handoff and the wet-bank read.
- Hex grid lines show through the water (terrain splat) — readability feature for now.
- Water tiles' dug Heights: watch push-into-water falls / MovementZoneRenderer.
- Style guide §8/§11 should absorb the winding + shoreline learnings once the look settles.
- Nothing git-committed; suggest one commit: shader + WaterPlane partial + HexMeshBuilder +
  HexGridManager hook, message "Painterly water S1: at-grade shorelines, sky-mirror shader".
