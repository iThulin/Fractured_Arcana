# Post-Mortem — 2026-07-24 — The Black Triangles at Water/Land Corners — RESOLVED

Companion to `session_log_2026-07-24_painterly_water_s1.md` and
`..._water_s1_5_profiles.md`. Recording the full hunt because the failure mode
(plausible geometry theories vs a shader flag collision) is worth never repeating.

**STATUS: FIXED, confirmed in-game, git-committed by the user (all session files).**

## The bug

Small black triangles at land-water corners, present in some form SINCE BEFORE the
water work (the old "grey triangles at water corners" were the same artifact).
Shape did not follow hex lines. Survived every geometry fix.

## ROOT CAUSE (confirmed by instrumentation)

`terrain_splat.gdshader`: vertex COLOR carries the four splat weights AND
COLOR.a doubles as the skirt-face flag (map-edge skirts bake alpha = 1).
`SplatForEdge` packed the B-corner's third-neighbour weight INTO THE ALPHA
CHANNEL. Two feeders:

1. **Ancient (the old grey triangles):** a 2-member texture component at a shore
   corner → weight EXACTLY 0.5 → tripped the `step(0.5, v_skirt)` skirt test.
2. **New (this session's black recolor/amplification):** the water-side texture
   continuation wrote weight **1.0** into alpha at water corners whose only land
   member is the third slot — above ANY threshold.

The misclassified fragments painted `skirt_color` (0.10, 0.09, 0.14 — near-black).
A fragment-level artifact: matched no hex line, immune to all geometry fixes.

## THE FIX (two layers)

1. **Structural (the real one):** per-half index layouts in `SplatForEdge` —
   A-half slot2 = nA, B-half slot2 = nB, slot3 unused — so **no weight can ever
   occupy the alpha channel**. Bridge halves / cliff walls / skirts each take
   their half's index layout (safe: each half emits its own vertices, so
   triangles never mix layouts). Alpha is exclusively the skirt flag again.
2. **Threshold margin:** `is_skirt = step(0.75, v_skirt)` retained as belt-and-braces.

## The hunt (what was tried and why each felt right)

1. **WaterShoreCornerSink pinch-wedge theory** — corner weighting creates steep
   wedges the cliff retexture darkens. Default reverted to 1.0 — kept. Didn't fix.
2. **Mixed blend/cliff shore corners** — shores NEVER cliff under beach blend
   (any Δ). Kept — good on merits (no shore wall slivers). Didn't fix.
3. **Slope-based cliff retexture underwater** — `cliff_mix *= above_water`.
   Kept — correct. Didn't fix.
4. **Terraced blend bands at shores** — shores and all edges touching water
   corners take the smooth band path (mesh + sampler in lockstep). Kept — real
   improvement. Didn't fix.
5. **USER BISECT (the turn):** water plane OFF → still there (terrain-side);
   beach blend OFF → black gone, old grey returned (same family, recolored).
6. **Instrumentation:** `debug_surfaces` uniform false-colors every fragment
   (GREEN backface / MAGENTA skirt / RED wall / ORANGE steep / dim ordinary).
   ONE screenshot: **all magenta** → skirt misclassification → root cause.
7. First threshold-only fix (0.75) insufficient → arithmetic exposed feeder #2
   (continuation's 1.0) → structural repack closed it. CONFIRMED FIXED.

## Lessons (style-guide grade)

- **A channel that is both a weight and a flag WILL collide.** Any boolean
  packed in a shared channel needs its own channel or a margin above every
  legitimate value — and every NEW writer of that channel re-opens the wound
  (the texture continuation innocently wrote 1.0 there).
- **Bisect + instrument beats hypothesis iteration.** Four defensible geometry
  theories died in-game; a two-toggle bisect plus one false-color screenshot
  found the truth in minutes. `debug_surfaces` stays in the shader (default
  off) — flip it on any tile via Remote inspector next time.
- **"It doesn't match the hex grid" was the key witness statement** — fragment
  artifacts don't follow geometry lines.
- Fixes 1–4 all remain deliberately: independently justified improvements.

## Final state

Everything git-committed by the user 2026-07-24. Water pass (S1 items 1–3, 5, 6
+ shoreline integration + personalities) COMPLETE. Remaining water family:
S1.4 flow vectors (COLOR.b reserved), FrozenBasin cracked-ice variant (map 16),
per-theme mirror sky colors (S12), possible planar-reflection quality tier.
