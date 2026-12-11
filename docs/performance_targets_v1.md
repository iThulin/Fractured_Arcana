# Performance targets v1

Status: PROPOSED 2026-11-24 by Claude at the owner's request ("lets do steps 2-4"). The numbers are Claude's defaults. The owner has not ruled on them.

Owner's decision (2026-11-24): keep building, do not run a dedicated optimisation phase now. The Windows development PC is "very overbuilt compared to the average player" and shows none of the problems. The MacBook (Apple M2, Retina) is the low-end test machine.

Background and every measurement: `docs/combat_render_performance_notes_v1.md`.

## 1. Targets

Measured in a combat scene, zoomed out to the default framing, on the heaviest biome (grassland).

| Machine | Preset | Target |
|---|---|---|
| Mid-range desktop graphics card, 1080p | Quality | 60 fps |
| MacBook M2 at native Retina (the canary) | Quality | 30 fps |
| MacBook M2 at native Retina | Balanced | 45 fps |
| MacBook M2 at native Retina | Performance | 60 fps |

No mid-range desktop is available to test on. Until one is, the MacBook rows are the ones that can be checked.

Where things stood on 2026-11-24, MacBook, Quality: desert about 27 fps. Grassland not re-measured after the ground shader fix (it was 10 to 13 before).

## 2. Presets (SettingsManager.GraphicsQuality)

| Preset | 3D render scale | Edge smoothing |
|---|---|---|
| Performance | 0.67 | FXAA |
| Balanced | 0.80 | MSAA 2x |
| Quality (default, the authored look) | 1.0 | MSAA 2x |

The UI is always drawn at full resolution. Only the 3D scene is scaled.

Known problem: the owner found reduced render scale "looked bad", with noisy grass. The grass fades by dithered discard, which turns to visible noise when the image is scaled. The lower presets are not acceptable until the grass fade is reworked. They exist so weaker machines have something, and so the hook is in place.

## 3. Tools

- **Frame-rate readout**: F3 anywhere, or Settings, Graphics, "Show frame rate". Shows fps and milliseconds per frame, refreshed four times a second (`Scripts/UI/FpsOverlay.cs`).
- Godot Debugger, Monitors tab: FPS, Total Draw Calls.
- Root viewport in the Remote tree: "Disable 3D" separates script and UI cost from rendering.
- Not useful on the Mac: the Visual Profiler (no GPU timings) and the Profiler (no C# breakdown).

## 4. The rule while building

Run each new visual system on the MacBook once before calling it done. Look at the frame-rate readout with the system on and off. Three things get a second look every time, because they are what cost the most on 2026-11-24:

1. **Work done on every pixel of the screen.** A full-screen shader pays for every lookup on every pixel. Skip work that cannot affect the pixel.
2. **Cut-out materials** (anything that can `discard`: grass, foliage, fades). They are expensive where they overlap.
3. **Transparency.**

Adding more solid, opaque meshes is comparatively cheap.

## 5. Deferred to one optimisation pass, when the look is closer to final

- Grass: the fade method, a cheaper tuft for distance, whether the solid near-chunk shader helps.
- Shadow cascades and filtering.
- Triangle density of the distant ground.
- Further trimming of the ground shader (the sand block, slope and cliff pixels).
- The canopy shader (discards, and loops over 16 occluders per pixel).
