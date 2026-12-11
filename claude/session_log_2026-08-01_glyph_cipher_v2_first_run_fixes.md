# Session log addendum — 2026-08-01 — Glyph Cipher v2 first-run bug fixes

Two bugs from the first in-game run, one of them a design error. Both fixed on
disk; needs a rebuild.

## Bug 1 — card sigil overflowed its panel

`Control.SetAnchorsAndOffsetsPreset` derives its offsets from the **current
parent's rect**. `CardUi` called it while `_cipherView` was still orphaned, so
the offsets were computed against nothing and the resulting rect was larger than
the art panel — the sigil spilled past the card border.

Fixed: `AddChild` first, *then* preset, with `LayoutPresetMode.Minsize, 8` for an
inset so the rim does not touch the border. Also `MoveChild(_cipherView, 0)` so
the school badge and element tags draw over the glyph rather than under it.

**Rule worth remembering: never preset a Control's layout before it has a parent.**

## Bug 2 — tile decal never fired (design error)

Symptom: `[PrepareGlyph] placed 1 glyph(s) [Enter].` in the log, but the tile
still showed the ✦ placeholder.

Cause, visible in the user's own log line — `Cast (preselected) → Snare Glyph
[Studied] (stack size 1)`. **Casting is two-phase.**
`Rules.TryCastWithTargets` pushes a `StackItem` and returns; its `finally` clears
`GameState.CostContextCard` (and the `CostContextHalf` this session had added)
*immediately*. The stack resolves later, and only then does
`PrepareGlyphEffect.Resolve` run — by which point the pin it was reading has long
been nulled. The glyph was always stamped with `""`.

The previous session's spec (§9.2) specified exactly this broken approach, and it
looked correct on inspection because `TryCastWithTargets` receives the `Ability`.
Nothing but running it would have caught the timing.

**Fix: stamp at LOAD time, not cast time.** `JsonCardLoader.StampGlyphSource`
walks each half's effect tree after `BuildCard` and writes the half's
`(SourceCardId, SourceHalf)` onto every `PrepareGlyphEffect` it finds. An effect
instance belongs to exactly one half of one blueprint, so its origin is a
compile-time constant — no runtime plumbing, no GameState, immune to stack timing.

This is strictly better than the original design and made three things dead code,
now removed:

- `GameState.CostContextHalf`
- the pin/clear in `RulesManager.TryCastWithTargets`
- `PrepareGlyphEffect._sourceCardId` / `_sourceHalf` (now public, load-stamped)

`RulesManager.cs` and `GameStateManager.cs` are byte-identical to HEAD again —
the cipher's blast radius dropped from 12 live files to **10**.

## Bug 3 — latent, found while fixing 2

`HexTile.ShowGlyph` made the `Sprite3D` visible and hid the ✦ *before* the
texture existed. A failed bake — no texture service, unknown blueprint, driver
returning an empty viewport — would have left the tile with **no marker at all**,
which is a gameplay bug, not a cosmetic one.

Now `ShowFallbackMarker()` runs unconditionally first, and the sprite only
replaces it inside the callback once a non-null texture is actually in hand.

## Diagnosability

`GlyphCipherTexture._Ready` now prints `[GlyphCipherTexture] Ready. Instance set:
True`, matching the house style (`[TooltipManager] Ready. Instance set: True`).
"Is the autoload even up?" is now answerable from the log instead of by
inspection.

## Tooling note

`device_stage_files` silently returned **stale** copies when re-staging paths that
had already been staged this session — it reported the new byte counts but the
files in the container were the pre-edit versions. Every anchor failed to match,
which is how it was caught. Working from the container's own post-edit copies
(verified byte-size-identical against the device) was the reliable path. Worth
knowing for any future session that edits the same file twice.

## Still outstanding

**`GlyphCipher.cs` has never been compiled.** Unchanged from before —
`godot --headless -- --verify-cipher` is still the gate, expecting aggregate
`0x47082FED`.

`_to_delete/` still needs deleting by hand; the bridge cannot remove files.

---

## Bug 4 — tile sigil barely visible on the board

Symptom: the rose hub rendered fine on the tile, but the stave around it was
almost invisible.

Not an opacity *bug* — an opacity value that was simply wrong. The Tile LOD
composite dimmed the identity layer to **0.30 alpha**, and with `DarkBackground`
on, the ink is `CipherInkLight` (`#EDE4D3`, near-white). Near-white at 30%,
composited straight onto bright green grass through a transparent viewport, has
almost no contrast. The sigil read as a floating hub with nothing attached.

**Root cause: that 0.30 was tuned against controlled backdrops.** The contact
sheet renders on paper; the LOD mock used a flat `#171312` swatch. Neither is a
real board. The number was never once tested against terrain.

Two-part fix:

1. **Backing disc** (`UITheme.CipherTileBacking`, alpha scaled by the LOD
   profile's new `BackingAlpha`, 0.62 on tiles). Drawn under everything. This is
   the structural half: without a controlled backdrop the decal composites onto
   grass, sand, stone or water, and **no single ink alpha is legible across all
   of them.** It also reads as a rune scorched into the ground, which suits.
2. **Stave alpha 0.30 → 0.85**, now that the backdrop is controlled.

The design intent — function layer foregrounded over identity — is unchanged, but
it is now carried entirely by **weight** (~3× the stave's width at tile LOD)
rather than by making the stave faint. Weight is terrain-independent; alpha is
not. That is the general lesson: when a composite has to work over arbitrary
content, encode hierarchy in something the content cannot wash out.

Spec §8's LOD table updated to match, with the wrong-number history recorded so
it is not "restored" later.

Tuning knob if the disc reads too heavy: the `0.62` in
`GlyphCipherView.ProfileFor`.

---

## Bug 5 / feature — the decal was a billboard; it is now a ground rune

The tile visual was a `Sprite3D` with `Billboard.Enabled` — a node whose entire
purpose is to turn and face the camera. That is the wrong node for "a rune
sketched on the ground waiting for a trigger," and no amount of tuning fixes a
category error.

**Now:** `MeshInstance3D` + `QuadMesh`, rotated -90° about X so it lies face-up
on the ground plane.

**Height** comes from `HexTile.MeasuredTileTopY()`, which reads the HexMesh AABB
rather than assuming a Y — the same technique `ImbuementOverlay.FitToParentTile`
uses, and for the same reason: it survives Hex_mesh scale changes, blocker
variants and `SetHeight` adjustments instead of silently sinking into or floating
above them. Clearance above that surface is `GlyphDecalHeight` = 0.055.

### `Assets/Shaders/glyph_sigil.gdshader`

Deliberately shaped like its sibling `imbuement_glyph.gdshader`, but
**`blend_mix`, not `blend_add`** — this sigil carries a dark backing disc so it
stays legible over grass, sand, stone or water, and additive blending would erase
exactly that. The glow is reconstructed in-shader instead.

- **Halo** — eight-tap ring blur of the sigil's own alpha, squared to pull the
  bloom back against the strokes rather than fogging the disc.
- **Breathing** — slow pulse with a per-tile `phase` derived from the axial
  coords, so a field of prepared glyphs does not throb in unison. Derived from
  coordinates rather than randomised, so it is stable across saves.
- **Inscription sweep** — `progress` 0→1 over 0.55 s on prepare, revealing
  clockwise from the top. **The shader's θ convention matches the cipher's
  exactly** (spec §2), so the sweep reveals arm 0 first and walks round in
  reading order *for free*, with the hub landing last so the sigil visibly seals.
  That was not designed in; it fell out of the two conventions agreeing.
- **Slow spin**, 0.045 rad/s.

### Supporting changes

- Bake raised 128 → **256 px**: the sigil now lies where the camera can get close,
  and blurring its alpha for the halo magnifies any softness in the source.
- `GlyphCipherTexture` calls `img.GenerateMipmaps()` before creating the texture.
  A ground decal is routinely viewed at a grazing angle, where an unmipped
  texture aliases badly along every stroke — and the shader samples with
  `filter_linear_mipmap`, which silently falls back to the base level without them.
- Backing disc is now a six-step accumulating vignette rather than one flat fill:
  a hard-edged circle on grass reads as a sticker, a soft one reads as scorched
  ground.

### Tuning

Shader uniforms live-reload — edit the `.gdshader` and save while the game runs.
`glow_strength` 1.15 · `glow_radius` 0.022 · `pulse_speed` 0.55 ·
`pulse_amount` 0.35 · `spin_speed` 0.045.
C# side: `GlyphDecalSize` 1.30 · `GlyphDecalHeight` 0.055 ·
`GlyphInscribeSeconds` 0.55 · backing `0.62` in `GlyphCipherView.ProfileFor`.

---

## Refinement — enclosing ring + sequential inscription

### Grass clipping: kept, deliberately

Grass blades intersect the decal, some in front and some behind. **This is
correct and was left alone.** A rune scorched into the earth should have grass
over it; the inconsistency is exactly what sells it as being *in* the ground
rather than stuck on top. Raising `GlyphDecalHeight` would fix a problem that
does not exist and would cost the illusion.

### The enclosing ring had to be procedural

The baked sigil's own rim sits at unit radius 1.0, which maps to the texture's
inscribed circle — there is **no room inside the image for anything outside it.**
So the ring cannot be baked at any resolution.

Solution: the texture is mapped to the inner `sigil_scale` (0.80) of the quad and
the leftover annulus belongs to a procedural ring. `GlyphDecalSize` 1.30 → 1.50
so the sigil keeps its former size. Being procedural is a win anyway — the ring
pulses with the glow and draws on with the sequence.

This forced the backing into the shader as well: a *baked* backing stops at the
sigil's edge and would leave the ring floating on bare grass. `GlyphCipherView`'s
Tile profile now has `BackingAlpha = 0`, so the F11 gallery's Tile preview shows
no backing — the dev preview being honest about what the texture contains.

### Sequential stave drawing

The first cut was a smooth angular wipe. Now the inscription is **one beat per
arm**, and within its beat an arm is drawn **outward from the hub** — each stave
is struck from centre to tip, then the next.

- `sector = floor((θ + 30°) / 60°)` centres sector 0 on arm 0.
- `t = progress × 6`; `floor(t)` is the arm being struck, `fract(t)` its progress.
- Sectors below `floor(t)` are complete, above it are empty, and the current one
  reveals radially.
- The ring closes behind the sweep; the hub seals last.

Two things that matter:

**The tween is LINEAR on purpose.** An eased tween front-loads the motion, so the
first arms flash past and the last ones crawl. A sequence of equal strokes has to
advance at an equal rate to read as a sequence at all.

**Duration 0.55 → 0.95 s.** Six sequential strokes at 0.55 s is 0.09 s each —
too fast to perceive as a sequence, which defeats the whole change.

### Knobs

Shader uniforms live-reload; edit the `.gdshader` and save with the game running.
Ring: `ring_radius` 0.455 · `ring_width` 0.009 · `ring_softness` 0.010 ·
`ring_strength` 1.0. Backing: `backing_alpha` 0.55 · `backing_radius` 0.470 ·
`backing_softness` 0.090. Layout: `sigil_scale` 0.80. Sequence: `sweep_sectors` 6.

---

## Refinement — stave legibility at distance

Symptom: the sigil reads perfectly close up, but as the camera pulls back the
stave fades out while the pink ring and hub stay strong. Reported as "may just be
a colour thing."

**It is not colour. It is minification.** Three different things were happening:

- The **ring** is drawn procedurally in the shader, so it is sharp at any scale
  and cannot fade.
- The **hub** is a large solid area, which mipmapping preserves.
- The **stave** is thin strokes in a *texture*. At a 256 px bake the stave was
  ~2.2 px wide against ~6.6 px for the rose spokes — so the mip chain averaged
  the thin strokes toward transparent long before anything else went, and the
  sigil lost its entire identity layer at range.

Anything that only changed the ink colour would have left this untouched.

### Three fixes, all aimed at minification

| | |
|---|---|
| `IdentityWeightMul` 1.7 on the Tile profile | stave bakes at ~3.7 px instead of ~2.2 px, dropping the stave:rose width ratio from 3.0 to 1.8 |
| Tile `IdentityAlpha` 0.85 → **1.00** | fully solid; there is no longer a reason to dim it, since the function layer is foregrounded by width |
| `mip_bias` −0.6 in the shader | holds a sharper mip level than the hardware would choose, so thin strokes stop dissolving |
| `alpha_gain` 0.55 (pow on sigil alpha) | pushes partially-covered texels back toward opaque — and partial coverage is *exactly* what minification produces, so this re-fattens thin lines at range |

`backing_alpha` also 0.55 → 0.62 for contrast at distance.

`alpha_gain` is the interesting one: mipmapping's failure mode for thin lines is
that it turns a fully-opaque 2 px stroke into a wide band of low-alpha texels.
Raising alpha to a fractional power inverts that specific curve, so the fix is
matched to the cause rather than just cranking brightness.

### If it now shimmers

`mip_bias` trades aliasing for sharpness. If the stave crawls or sparkles as the
camera moves, raise it toward −0.3 before touching anything else; that is the
only new setting that can introduce temporal noise.

---

## Refinement — arm-tip ornaments enlarged (goldens regenerated)

Request was "make the circles on the ends of staves more pronounced." Granted,
but there was also a **bug hiding in it that the request happened to surface**.

Open rings — the `OpenDot` ornament, the `Terminal` marker, the `Retrace` ring —
are drawn with the identity stroke width. The previous pass thickened that 1.7×
at tile LOD to survive minification, but left the ring *radii* alone. **A ring
whose radius stays put while its stroke thickens closes into a solid blob.** The
ornaments were quietly filling in, which costs the silhouette variety they exist
to carry (spec §1.1) — at exactly the range where silhouette is all that survives.

| marker | was | now |
|---|---:|---:|
| Start (filled disc) | 0.034 | 0.042 |
| Terminal (open ring) | 0.044 | 0.054 |
| Retrace (ring) | 0.042 | 0.050 |
| Ornament dot | 0.028 | 0.038 |
| Ornament ring | 0.040 | 0.055 |

### The full loop was run, not shortcut

These feed `CipherStroke.Weight`, so they are stroke data and they invalidated
the goldens. Integration guide §4 documents the procedure; this is the first time
it has actually been exercised end to end:

1. `tools/glyph_cipher/glyph_cipher_ref.py` constants updated.
2. `verify.py` → ALL ASSERTIONS PASS.
3. `goldens.py` → new 42-row table, aggregate `0x47082FED` → **`0xEF7EE845`**.
4. `GlyphCipher.cs` constants mirrored.
5. `GlyphCipherSelfTest.cs` table + aggregate replaced.
6. Spec marker table, spec aggregate, the three worked-decode checksums, the
   integration guide and the tools README all updated. Verified afterwards that
   no stale checksum survives anywhere in `Scripts/` or `docs/`.

The tempting shortcut — scaling markers in the renderer only — was rejected. It
would have left the spec describing sizes the game does not draw, which is the
exact drift the golden mechanism exists to prevent.

### Contact sheet now renders from the reference implementation

`docs/glyph_cipher_sheet.png` was regenerated, and the renderer replaced:
`stave2.py` + `render2.py` (a prototype module predating the reference) are gone,
replaced by `render_sheet.py`, which draws from `glyph_cipher_ref.build()`
directly. The sheet can no longer drift from the grammar the goldens assert —
previously two independent implementations were feeding the docs and the tests.

The old prototypes were moved to `_to_delete/` (the bridge cannot delete).
`docs/glyph_cipher_sheet.png` is also now in the repo for the first time; the
integration guide has always told you to put it beside the F11 gallery.
