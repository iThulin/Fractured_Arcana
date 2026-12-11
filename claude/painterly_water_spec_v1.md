# Painterly Water v1 — Design Spec (S1 items 1–3 + stylized mirror)

**Date:** 2026-07-24 · **Target:** Godot 4.6 mono, Forward+ · **Floor spec:** integrated-GPU laptop
**Scope:** S1 build-order items 1–3 (vertex ripple, depth tint, shore foam) plus the stylized
Ghibli "mirror" reflection. Flow direction, per-recipe tints, and vista continuation are S1
items 4–6 — deferred, but the data channels for them are reserved in this design.

---

## 1. What "Ghibli mirror water" actually is (and is not)

Studio Ghibli water (Totoro's stream, Spirited Away's flooded rail line, Ponyo's harbor) is
**not a physically correct mirror**. Deconstructed, it is:

1. **A flat, calm color field** dominated by *reflected sky color*, not by the water's own
   albedo. The surface reads as "a piece of sky lying on the ground."
2. **Banded, quantized value steps** — the reflection gradient is painted in 2–4 discrete
   tones, not a smooth gradient. Band edges are irregular (brush wobble), not straight.
3. **Slow drifting cloud shapes** in the reflection — big soft blobs of a lighter tone
   moving at cloud speed, distorted by surface movement. This is the single strongest
   "mirror" cue at a tactical camera angle, because at 30–60° downward pitch the reflected
   vector mostly sees sky, not scenery.
4. **Sparkle dabs** — small white paint daubs that pop in and out where the sun glances,
   rather than a continuous specular streak.
5. **Foam as drawn lines** — an off-white shore line with a wobbling edge, often with a
   *second thin detached line* parallel to it (the signature hand-drawn shorthand).
6. **Soft darkening with depth** — shallow water is lighter/greener and more transparent,
   deep water is darker/bluer and more opaque.

A true planar reflection (SubViewport) reproduces #3 "for free" but fights #1/#2 (it's too
literal, needs re-stylization) and costs a second scene render. The stylized model below
paints cues 1–6 directly and runs on the laptop. Real reflections remain a later,
quality-gated layer if wanted.

## 2. Architecture

- **One `MeshInstance3D` water plane per map** (`WaterPlane`, group `water_plane`), built by
  a new `HexGridManager.WaterPlane.cs` partial after `ApplyTileHeights()`. Rebuilt on regen
  (F6) like every scatter field.
- Geometry: one **subdivided hex fan per water-classified tile** (center + mid ring + edge
  ring ≈ 42 tris/tile), welded into a single `ArrayMesh` via `SurfaceTool`, with
  `GenerateTangents()`. A 20-tile lake ≈ 850 tris — trivial.
- **Water surface Y**: `WaterSurfaceY = -0.35 * HexTile.HeightStep` (export-tunable). Water
  tiles sit at `Height ≤ -1` (tile top −0.6), land at `Height ≥ 0` (top 0.0), so the plane
  sits visibly below the land lip and above the submerged tile top — the bank reads.
- **Vertex COLOR channels** (baked at spawn, no per-frame cost):
  - `R` — **shore distance** 0..1 (0 = at land edge, 1 = open water). Computed per vertex as
    smooth world-space distance to the nearest land tile hex, not per-tile BFS, so foam
    bands curve smoothly across tile boundaries.
  - `G` — **depth** 0..1 (submerged tile top vs. surface, normalized by a max-depth export).
  - `B`,`A` — **reserved** for S1 item 4 flow vector (x,z) later.
- The mesh's own AABB is real (regular MeshInstance3D, identity transform) — no CustomAabb
  dance needed. Grown slightly in Y for the ripple amplitude via `ExtraCullMargin`.

## 3. Shader model (`painterly_water.gdshader`)

The **one sanctioned transparent surface** (style guide §2.3 / art plan S1): single mesh, no
MultiMesh buffer-order hazard. `render_mode depth_draw_opaque, cull_back, specular_disabled`
— depth writes on, so opaque scatter/units intersect it per-fragment.

| Layer | Implementation | Cost |
|---|---|---|
| Vertex ripple (S1.1) | 2 directional sines + 1 scrolled noise sample, world-space, amp ~0.04, damped near shore (calm edge = stable foam) | vertex only |
| Surface normal | Recomputed per-pixel by finite-differencing the same height function (4 cheap taps) + a fine micro-ripple normal layer. Per-pixel normals are what make the reflection *wobble* like liquid | fragment, cheap |
| Sky mirror | `reflect(-V, N)` → vertical sky gradient (`sky_horizon`→`sky_zenith`), **quantized into noise-wobbled bands** | fragment, no texture |
| Cloud reflections | Low-freq noise drifting at cloud speed, sampled at world XZ **offset by the ripple normal** (so clouds shimmer), thresholded soft | 1–2 noise taps |
| Fresnel | Powered fresnel blends body color ↔ mirror; glancing angles go full mirror | trivial |
| Depth tint (S1.2) | `COLOR.g` shallow→deep gradient; optional `hint_depth_texture` soft-edge fade at terrain intersections (uniform-gated for the laptop) | baked / gated |
| Shore foam (S1.3) | `COLOR.r` band + scrolled noise wobble on the edge, **two-line Ghibli foam** (main band + thin detached outer line), toon-quantized | baked + 1 tap |
| Sparkle | High-freq two-noise product, thresholded → white EMISSION dabs, biased toward the sun-glint region (sun dir pushed in from C#) | 2 taps |
| Toon light() | Banded diffuse (guide §2.2 model, single-sided since water is planar) + 2-step banded Blinn glint | standard |

**Conventions honored:** `group_uniforms` sections, `/** */` doc comments on every uniform,
`source_color` hints, `hint_range` sliders, float literals with digits both sides, no
reserved-word identifiers, noise texture NOT auto-injected (assign in `.tres`, same as
grass `wind_noise`).

## 4. Explicit non-goals for v1

- No refraction (`hint_screen_texture`) — cost on the floor spec, and Ghibli water doesn't
  refract; it occludes softly. Transparency alone carries the shallow read.
- No real scene reflections (planar/SSR) — see §1. The uniform set is designed so a planar
  layer could be mixed in later behind a quality gate without re-authoring.
- No TAA interaction concerns: ripple is vertex/fragment animation, MSAA 4× policy stands.
- Frozen ponds (FrozenBasin) keep the static splat for now — the art plan's "cracked ice"
  variant is a separate static shader, not this one with ripple zeroed.

## 5. Integration points (to finalize against live files)

1. `HexGridManager` — call `SpawnWaterPlane()` where the other painterly fields spawn
   (after heights + terrain classification; same regen path that rebuilds grass).
2. Water surface must also respond to **runtime terrain edits** if any card can create/remove
   water mid-combat (raise_terrain exists; check whether anything paints Water at runtime —
   if so, rebuild the plane on that event; it's a millisecond-scale build).
3. `Assets/Material/painterly_water.tres` — ShaderMaterial with the noise texture slot
   assigned (grass `wind_noise` texture reusable; separate `water_noise` also fine).
4. Sun direction uniform set from the map's DirectionalLight at spawn (per-theme sun
   angles differ).
5. MSAA/Environment: no changes required; shader tuned against Linear tonemap baseline.
