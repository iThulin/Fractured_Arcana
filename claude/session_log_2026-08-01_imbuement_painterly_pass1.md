# Session log — 2026-08-01 — Imbuement painterly pass 1–2

Steps 1 and 2 of `docs/imbuement_painterly_redesign_v1.md` are on disk. Four
files changed, nothing new created. **Not compiled, not run** — the shaders are
written against the Godot 4 spatial spec and statically checked, but no
toolchain was reachable, same gap as the cipher.

## What changed

| File | Change |
|---|---|
| `Assets/Shaders/imbuement_aura.gdshader` | full rewrite — banded composite, shared world-space wind, UV warp, capped alpha |
| `Assets/Shaders/imbuement_glyph.gdshader` | shapes untouched; shared wind, ink wobble, gust-driven pulse, capped alpha |
| `Scenes/Combat/ImbuementOverlay.tscn` | `Painterly_wind_noise.tres` wired into both materials; intensities retuned |
| `Scripts/UI/UITheme.cs` | the eight `ElementTint*` colours muted (one-match replace) |

`ImbuementOverlay.cs` is untouched. It already duplicates both materials per
tile and pushes `element_id` + `tint_color`; nothing about that needed to change,
which is the correct outcome — this pass should be invisible to the C# layer.

## The two findings that mattered

**1. The wind values live on the material, not in the shader.**
`painterly_grass.tres` overrides nine of eleven wind uniforms, several by more
than an order of magnitude — `wave_speed` is 0.075 live against a 0.5 shader
default, 6.7× off. Copying the shader defaults would have produced a column
moving on a plausible wind in phase with *nothing*, and it would have looked
correct in every diff. The aura's defaults are now the material's values, with
the provenance written into the file so the next person does not "fix" them back.

**2. `WindNoise.CreateSeamless()` is the wrong texture.**
The obvious C#-side helper builds 256² at frequency 0.015 with 3 octaves. The
grass samples `Painterly_wind_noise.tres`: 1024², FastNoiseLite at 0.0081.
Different noise, different phase, no error message. The `.tres` is now referenced
directly from `ImbuementOverlay.tscn`, and the reason is a comment in the file.

Both traps have the same shape: **the thing that reads as authoritative (the
shader, the helper) is not the thing that is live (the material, the asset).**

## Design decisions worth defending

**Banded the composite, not the pattern.** One `toon_band()` pass on
`pattern * vertical_fade * intensity` rather than banding each separately.
Banding both gives two sets of contour stripes crossing each other; banding the
product gives contours that follow the actual image, which is what flat painted
regions look like. `toon_band` is copied byte-for-byte out of
`painterly_grass.gdshader` — the entire value of that function is that every
surface steps identically, so it must not be "improved" in one file.

**Sampled the gust at the model origin, not per vertex.** The column is one
object in one gust and should lean as one object. It also makes the value
constant across the mesh, which is what lets lightning's flash fire across the
whole bolt at once instead of rippling.

**Compressed the motion rates instead of deleting them.** The eight elements ran
at 0.15–8.0 on private `TIME` multipliers. They now run at 0.25–1.6 on a shared
gust-driven clock. Fire is still the fastest and frost still the slowest —
that ordering is characterisation and worth keeping — but the *spread* is what
made the column read as a foreign object, and the spread is gone.

**Warped the coordinate rather than redrawing the runes.** Every element mark is
a threshold on a distance field, so warping the input bends the stroke *and*
varies its width in one term, across all eight, without touching a single shape.
The shapes are gameplay state (§2 of the redesign doc) and this pass is not
allowed to cost any of them. It is a preview of step 5, not a substitute.

**Kept `blend_add` and kept writing `ALPHA`.** The style guide's
opaque + dither-discard rule binds things that join the scatter passes. This
overlay is a transparent-queue object and does not. Changing the blend mode is
step 4's problem, and step 4 is the first one that can cost legibility. Steps
1–2 were supposed to be reversible; they are.

**Muted the palette but preserved hue separation.** The originals pinned channels
at 1.00 and 0.08 — exactly the saturation the style guide rules out — and
additive blending then pushed them to white over lit grass. Lightning moved off
pale violet to straw gold, because once Frost, Lightning and Air are all muted
they otherwise collapse into three shades of "pale". Those eight colours are read
by `ImbuementOverlay.cs` and nothing else, so no UI moved.

## The honest cost of this

Muting the palette and capping the additive blend **takes brightness away from a
gameplay-state indicator.** That is the trade §2 of the redesign doc says not to
make casually. It is defensible only because the debt is scheduled: steps 3a/4/5
pay it back with a ground mark and per-tile terrain treatment, which carry
legibility through *shape and weight* rather than brightness — the same lesson
the cipher's tile decal learned the expensive way.

**If the elements are hard to pick out at maximum camera distance, that is this
change, and the knobs are `alpha_ceiling` (0.55 aura / 0.72 glyph) and
`intensity` (0.85 / 1.1).** Do not solve it by re-saturating the tints.

## Step 3 was mis-costed, and the doc now says so

`§3.1` claimed "frozen grass stops swaying" *costs one uniform*. It does not.
`INSTANCE_CUSTOM.r` is already consumed by `stiffness_from_instance_height`;
`mm.UseCustomData` is conditional on whether heights are written at all, so any
`.g`/`.b` design silently no-ops on some maps; and grass is chunked at
`GrassChunkTiles = 3`, so nine tiles share one MultiMesh and nothing per-chunk
can express per-tile state.

The step is really two steps with costs an order of magnitude apart:

- **3a — ground treatment.** Cheap. Terrain tiles are individual
  `MeshInstance3D`s and `terrain_splat.gdshader` already uses Forward+ instance
  uniforms (`vista_fade`, set by `HexTile.MarkAsVista`). An `imbue_*` instance
  uniform follows that exact pattern.
- **3b — grass wind response.** Not cheap. Needs a world-space imbuement field
  texture keyed by axial coordinate, sampled in `painterly_grass`'s `vertex()`.
  ~15 shader lines plus a ~150-line `ImbuementField`. It pays for itself only
  because flowers, canopy and terrain can all then read the same texture.

Full write-up in `docs/imbuement_painterly_redesign_v1.md` §6.

**Do 3a first.** It is additive and reversible; 3b edits the most widely used
shader in the game, where a regression is a regression everywhere.

## Verification actually performed

- Brace / paren / bracket balance on both shaders.
- `group_uniforms` open/close pairs balanced (2/2 each).
- Every declared `varying` is assigned in `vertex()`.
- All nine shared wind defaults compared programmatically against
  `painterly_grass.tres` — all match.
- Confirmed `painterly_grass.tres` is the material actually in use:
  `Battlefield.tscn` sets `PainterlyGrassMaterial`, and the builder returns an
  explicit material as-is without touching wind parameters.
- Confirmed nothing but `ImbuementOverlay.cs` reads `UITheme.ElementTint*`.
- `UITheme.cs` patched by anchored one-match replace, asserted in the patch
  script; no BOM added or removed, LF endings preserved.

## Not verified

**Neither shader has been compiled.** Godot's shader compiler is the gate. The
likeliest failure points, in order:

1. `texture()` called in `vertex()` — legal, and `painterly_grass` does exactly
   this, but it is the least ordinary thing in the file.
2. `MODEL_MATRIX[3].xyz` for the instance origin.
3. `;` comment lines in `ImbuementOverlay.tscn` between the `ext_resource` block
   and the first `sub_resource`. The original file used `;` comments in other
   positions, so the parser tolerates them; this position is new.

Also unverified visually: whether the CylinderMesh side-UV winding matches the
original shader's comment. **That expression was deliberately left alone** —
`pow(1.0 - uv.y, 1.4)` — precisely because the comment and the code may disagree
and the existing look was known-good. If the column's fade direction changes,
that is not it.

## Still outstanding from before

`GlyphCipher.cs` has still never been compiled — `godot --headless -- --verify-cipher`
expecting `0xEF7EE845` remains the gate. `_to_delete/` still needs deleting by
hand.

---

# Addendum — pass 3: per-element response tables + hand-inked runes

Two things came back from the first in-game run, and only one was about motion.

## The motion complaint was half right

Compressing eight private clocks into one shared one was correct. Compressing
the eight *characters* into one was not — I over-corrected, and everything ended
up moving alike.

The fix is a per-element table in each shader (`element_motion`, `element_ink`),
and the distinction that makes it safe is written above both: **the ladder
selects parameters, never code, and every row draws from the same phase source.**
Per-element `TIME` multipliers would look like these tables and are not these
tables.

| element | lean | flutter | rate | facets | rune |
|---|---|---|---|---|---|
| Fire | 0.75 | 1.40 | 1.60 | 1.0 | no turn, guttering, unsteady hand |
| Frost | **0.00** | 0.00 | 0.30 | **1.7** | **locked** |
| Lightning | 0.10 | 0.30 | 1.40 | 0.7 | no turn, snappy pulse |
| Earth | 0.04 | 0.00 | 0.22 | 0.7 | inert |
| Water | 0.55 | 0.20 | 0.70 | 1.3 | undulates, no spin |
| Air | **1.45** | 1.60 | 1.30 | 1.0 | spins hardest |
| Arcane | 0.30 | 0.60 | 0.90 | 1.3 | slow drift |
| Shadow | 0.45 | 0.20 | 0.40 | 1.0 | crawls, very unsteady |

Frost's `lean = 0` is not a tuning value, it is the point of frost — the frozen
tile now sits dead still while the field rolls past it. That is the §3.1 beat,
delivered on the aura *before* the grass version, which is still gated behind
the world-space imbuement field.

Most runes no longer rotate at all. A spinning snowflake was the loudest
remaining "this is a shader effect" tell, and ice that spins is ice that is not
frozen. Only Air and Arcane turn; Shadow crawls.

The facet multiplier is the other half of "adjust to each element": banding is
silhouette, so frost at 1.7x reads as cut crystal and earth at 0.7x as stacked
slabs, out of the same eleven lines of code.

## The runes are now drawn by the cipher's own renderer

New `Scripts/Systems/Combat/Glyphs/ElementRunes.cs`: eight `CipherGlyph`s built
from authored, jittered polylines and rendered through `GlyphCipherView` — the
same code that draws an Enchanter's sigil. Baked once each and cached forever.

**Authored, not generated, and that is a deliberate refusal.** Running the eight
element names through `GlyphCipher.Build` would give perfect hand-consistency for
free. It would also destroy the only property that matters: a spell sigil may be
unreadable on first sight — there are forty-two, learned over a campaign — but an
element rune must be read across the board in a quarter second while deciding
whether to step on that tile. The shapes are therefore conserved from the SDFs
they replace. Only the hand changes.

Three things fell out of the implementation worth keeping:

- **Baked at `CipherLod.Tile`, not `Card`.** A 0.017-unit stroke bakes to ~2.2px
  in a 256px Card composite, and the mip chain averages thin strokes toward
  transparent as the camera pulls back. That is the exact failure the tile decal
  already paid for. Tile thickens the identity layer 1.7x and its backing alpha
  is 0, which is precisely what is wanted here.
- **Identity layer only.** The bake's RGB is discarded — the shader takes alpha
  and colours it from the tile's element tint — so a rose function stroke would
  bake to identical alpha and the layer distinction would vanish *silently*.
- **Its own RNG stream.** `GlyphCipher`'s xorshift is private and must stay
  private: its draw order is pinned by 42 golden checksums. `ElementRunes` copies
  the algorithm into its own type under its own seed namespace
  (`"element_rune:"`). Nothing here can move the goldens.

Fallback is preserved and is not politeness: `use_rune_tex` starts false, the
analytic SDFs stay live, and the flag only flips once a non-null texture is in
hand. Every failure path — no autoload, bake in flight, empty viewport, unknown
element — still shows a correct symbol. A tile with no element marker is a
gameplay bug.

Re-imbuing a tile mid-bake clears the flag first, so you get two frames of the
plain symbol rather than two frames of the *previous element's* rune. Ugly beats
wrong when the thing being drawn is gameplay state.

## Verification

Ported the rune geometry to Python (`tools/glyph_cipher/element_runes_ref.py`)
and rendered a contact sheet before touching the engine — the same
edit → verify → render loop the cipher uses. This caught the first Fire draft
reading as **a tent**: eight knots was too few around the shoulders and the
silhouette straightened into facets. Thirteen knots and an inward lick fixed it.
Earth's strata were also sitting too low, crowding the bottom vertex.

Sheet is at `docs/element_runes_sheet.png`. All eight stay distinguishable at
quarter scale.

Also checked: brace/paren balance on all six touched files with comments and
string literals stripped; every new symbol resolves to a declaration in the tree;
`Card` LOD confirmed to carry no backing disc before ruling it out for the wrong
reason; `GenerateMipmaps` confirmed present in the bake, so
`filter_linear_mipmap` on `rune_tex` is correct rather than a silent no-op.

## Files

New: `Scripts/Systems/Combat/Glyphs/ElementRunes.cs`,
`tools/glyph_cipher/element_runes_ref.py`,
`tools/glyph_cipher/render_element_runes.py`, `docs/element_runes_sheet.png`.

Patched: `GlyphCipherTexture.cs` (`BakeAsync` split so an authored glyph shares
the two-frame viewport path; `RequestRuneAsync`), `ImbuementOverlay.cs`
(`RunePixels`, `UseInkedRunes`, `RequestInkedRune`), both imbuement shaders.

Still not compiled. Still the gate.

---

# Addendum — pass 4: elemental silhouettes replace the column

"I don't love the vertical portions of the hex" is a silhouette complaint, and
no amount of shader work fixes a silhouette. Every imbued tile wore the same
object — a tapered hex cylinder with noise inside it — and it read as a
translucent dome because that is what it was.

## New: `Scripts/Systems/Combat/Core/ImbuementForms.cs`

One procedural builder, eight parameter rows. A form is N shards; a shard is a
leaning, curling spine swept into one or two quads. Built on first use, cached
forever, eight meshes for the whole game.

**The counterargument, which is real:** one shape guarantees one legibility
profile. *"Is this tile imbued at all?"* is a cheaper and more frequent question
than *"which element?"*, and a shared silhouette answered it from any angle.
Eight shapes means eight profiles and the worst one sets the floor — which is
now Water at 0.20 units, and that is written into the file header so the next
person tuning it knows which row bounds the system.

It is worth it because it is a table, not eight meshes (redesign §3.7 applied to
geometry), and because every row is constrained to the same footprint.

| | shards | placement | reads as |
|---|---|---|---|
| Fire | 9 | clustered centre | flames, dissolving at the tips |
| Frost | 11 | **hex edges, tilt −34°** | crystals growing inward |
| Lightning | 3 | ring 0.20 | bare filaments |
| Earth | 6 | corners | heaved slabs |
| Water | 10 | ring 0.60, flat ribbons | a low rippling collar |
| Air | 6 | ring, curl −0.85 | orbiting ribbons |
| Arcane | 7 | ring, **lifted 0.20** | floating shards |
| Shadow | 8 | ring, curl 1.05 | tendrils falling past horizontal |

## Three reversals in the aura shader

1. **`blend_add` → `blend_mix`.** Additive glow was the loudest disagreement
   with the style guide and it made half the table impossible — additive cannot
   express "this ground is wrong now", so Shadow could never have worked. It
   also blew every colour toward white over lit grass, which is what forced
   `alpha_ceiling` down to 0.55 and cost the elements their read at distance.
   Ceiling is back up to 0.88.
2. **ALPHA now comes from the MESH.** `ImbuementForms` writes solidity into
   `COLOR.a` per vertex. The thing that decided how tall a shard is also decides
   where it stops being solid. This permanently retires the UV-derived fade,
   which was guessing at `CylinderMesh`'s side-UV winding — a guess that never
   had to be made and was flagged as unverified two passes ago.
3. **The noise moved from ALPHA to ALBEDO.** On a cylinder, noise-in-alpha was
   the only way to have any texture. On real geometry it reads as a dissolving
   particle cloud. `element_look().x` (`pattern_cut`) says how much noise may
   still eat alpha: 0.75 for fire, **0.02 for earth** — the elements that are
   supposed to be *objects* keep their volume.

Facets come from `abs(dot(N, key_dir))` through the same `toon_band`, two-sided
because the shards are `cull_disabled` single-sided quads. Hand-placed key
rather than the scene sun, because these are stylised objects, not lit ones.

## What the preview caught before the engine did

Ported the builder to Python and rendered the eight silhouettes in a 3/4 view
first — same loop as the runes, and it earned its keep twice:

- **Frost read as horns.** Taper 2.30 curves the width profile inward, which
  makes a spike look like a leaf. Taper 1.00 gives straight-sided crystal.
- **Earth read as paddles.** The width model was `Width · (1−t)^Taper`, which is
  **always zero at the tip** — a plate was not expressible. Added `TipFrac`;
  Earth at 0.72 is a slab.
- Water's crossed shards read as a crown of teeth, so `Cross` became a per-row
  flag: flat ribbon or crossed quads. Only used where a form has many
  overlapping pieces, since a lone flat ribbon vanishes edge-on.

Sheet at `docs/imbuement_forms_sheet.png`, tool at
`tools/glyph_cipher/imbuement_forms_ref.py` + `render_imbuement_forms.py`.

## Wiring

`ImbuementOverlay.ApplyElementalForm` swaps `AuraMesh.Mesh` on `SetElement` and
pushes `ImbuementForms.HeightOf(element)` into `column_height` — the shader
normalises `VERTEX.y` against it to anchor the wind lean at the base, and a
stale value tilts the form rigidly instead of bending it.

`FitToParentTile` lost the half-height offset and the rescale-against-authored-
height. Both existed only to place a cylinder centred on its own origin and both
became silent sources of error the moment the mesh stopped being that cylinder.
`AuraHeight` is now a multiplier on the table's heights, not an absolute — a
fire and a puddle should not be the same size. New exports: `FormScale`,
`FormYawDegrees` (rotate the edge/corner placements onto this project's hex
bearing rather than editing the table).

The `CylinderMesh` stays in the `.tscn` for exactly two reasons, both written
into the file: `_Ready` needs *some* mesh to read the surface material off, and
it is the fallback if `MeshFor` ever returns null.

## Needs eyes

The table is tuned against a flat-shaded Python projection, not against the real
shader, colour, alpha and camera. Expect to move numbers. `FormYawDegrees` is
the first thing to check — Frost and Earth assume a hex aligned at 0° and I have
not verified this project's `HexMesh` bearing.

Still not compiled.

---

# Addendum — pass 5: fire, lightning, and the terrain field

## Per-shard seeds

`ImbuementForms` now writes a per-shard random into `COLOR.r` (`.a` was already
solidity; g/b spare). The aura shader reads it as `v_seed`.

This is what makes "flicker" possible at all. Without it, every shard in a form
samples the same clock at the same phase, so a flicker is the *entire fire
pulsing in unison* — which reads as a heartbeat, not as combustion. It is a
**phase offset, not a second clock**: the tempo still comes from the rate column
of `element_motion()`. That distinction is the one the whole table rests on.

## Fire

Spread: `Cluster` radius **0.30 → 0.72**, count 9 → 14, height variance 0.38 →
0.52 so the fire has a ragged edge instead of a rim. It was a candle in the
middle of the tile; it is now a fire on the tile.

Flicker: rate 1.60 → 2.40, `pattern_cut` 0.75 → 0.88, plus two new terms —
a per-shard `gutter` that momentarily starves a flame, and a `tipflick` biased
to the top. Both are **multiplicative on the pattern, not on brightness**: a
dimming flame reads as a light being turned down, a thinning one reads as
burning.

## Lightning

Now the busiest thing on the board, which is what it should always have been.
Rate 1.40 → **3.20**, the fastest in the table. Three stacked behaviours, all
seeded per filament so no two agree:

1. **Strobe** — `step()` on a `floor()`ed clock, so a filament snaps between
   existing and not. Snapping instead of fading is the entire difference between
   lightning and a glow.
2. **A charge running up the filament**, wrapping, so an "off" filament still
   shows the head passing through it.
3. **The whole-form flash on the gust crest** — kept, because it is the one beat
   every element shares.

Geometry: 3 → 5 filaments, radius 0.20 → 0.34, twist 40 → 55. Still sparse:
lightning is an event, and a dense form reads as continuous.

## The terrain field — step 3b, built

New `Scripts/Systems/Combat/Terrain/ImbuementField.cs`. A 512² RGBA texture
covering the board in world space, stamped from `HexTile.SetElement`.

| channel | element | what the grass does |
|---|---|---|
| R | Frost | snow settles on the **tips**, blades shorten, **and stop swaying** |
| G | Fire | chars, and the blade **collapses to nothing** — burnt grass is gone, not dark |
| B | Water | darkens and cools |
| A | Shadow | desaturates toward its own luminance |

Lightning, Earth, Air and Arcane write **nothing**, deliberately. A ground effect
for every element turns the board into a rash, and those four have no obvious
thing they do to grass.

This is the step the doc originally costed at "one uniform" and §6.2 corrected.
The world-space lookup is what dodges all three blockers at once: the grass asks
*"what is happening at MY world position"*, a question `GrassChunkTiles = 3`
cannot interfere with. `terrain_splat`, `painterly_flower` and
`painterly_canopy` can now read the same texture for free — that was the
argument for paying for it, and it is still available.

**Frozen grass no longer sways.** One multiply on `sway`. The redesign doc called
this the most "this game and no other" idea available; it is finally in.

### Safety on the most dangerous file in the project

`painterly_grass.gdshader` is the most widely used shader in the game, so:

- `use_imbuement_field` **defaults to false**. Every added line is skipped and
  the file behaves exactly as before. Only `ImbuementField.Attach()` turns it on,
  and it sets the texture and the switch together.
- `hint_default_transparent`, **not** `hint_default_black` — Godot's default
  black is `(0,0,0,1)` and alpha is *wither*, so an unassigned texture would
  desaturate every blade on the map. Confirmed to parse here
  (`painterly_water` already uses it).
- `repeat_disable` **plus** an explicit `0..1` bounds check. Either alone leaves
  a way to paint phantom snow on terrain nobody imbued — wrap-around from the
  far side of the board, or the edge texel smeared to the horizon.
- Fire consumes the blade by scaling `VERTEX.y`, not by discarding in the
  fragment shader: burnt grass then costs nothing to draw and the *silhouette*
  changes. `v_stiffness` is left alone on purpose — it is the position along the
  blade and drives the colour gradient, which must not slide up as the blade
  shortens.

Verified my grass edit is brace-balanced by reconstructing the pre-patch text
and comparing: the file carries a pre-existing `{`/`(` off-by-one that my
comment-stripping regex trips on, and the delta from my patch is exactly one
balanced pair.

## Knobs

- Fire too busy → `element_motion` row 0, rate column.
- Lightning too strobey → the `0.42` in its `strobe` term, or rate 3.20.
- Snow/scorch too strong or too soft → `snow_strength`, `scorch_strength`,
  `scorch_consume`, and the `0.55` falloff in `ImbuementField.Repaint`.
- Effects landing on the wrong footprint → `ImbuementField.TileRadius` (1.0) and
  `Extent` (96). **Both are assumptions I have not verified against
  `HexGridManager.HexRadius` or the actual board size.** If the board is larger
  than 96 world units the field silently ignores the outlying tiles.

Still not compiled.

---

# Addendum — pass 6: fire gets a lifecycle, storm gets rebuilt

## Fire was static because it was an object

The swelling was the giveaway. A shard whose only animation is its own width
growing and shrinking reads as breathing, and breathing is what a *thing* does.

**Fire is not an object that moves. It is a population of short-lived things.**
New `element_anim()` table, used by Fire alone:

- `life_rate 0.55` — each shard runs its own birth→death cycle, offset by
  `v_seed`, so fourteen flames are always at fourteen different points in their
  lives.
- The envelope is **asymmetric** — `smoothstep(0, 0.16)` rising against
  `smoothstep(0.42, 1.0)` falling. A symmetric one is breathing again.
- `rise 0.55` stretches the shard over its life; `whip 0.10` at `3.4/s` on two
  axes at different rates so the tip traces a figure rather than a line, scaled
  by `h01²` so the base stays planted.
- `v_life` multiplies alpha, so a flame actually **goes out** and a new one
  starts elsewhere in the cluster.

`v_life` is pinned at 1.0 for every element without a `life_rate`, so the
multiply is free everywhere else. Only Fire gets one, and that is deliberate:
everything else on the board genuinely *is* an object.

## Storm rebuilt — crystals, and arcs between them

Bare filaments gave the eye nothing to hold between flashes, so no amount of
shader speed fixed it. The user's concept is better and is now the design:
**conductor crystals that persist, with lightning arcing between them.**

- Row is now 5 crystals on a ring at 0.46, height 0.50, taper 1.0 (straight
  sides), solid 1.00 → 0.90. They are objects.
- New `ArcCount` map — Lightning only — emits jagged crossed ribbons between
  crystal *tips*. Endpoints are EXACT (same rule as the cipher's strokes: a
  connection that misses reads as a bug, not as energy); interior points get a
  seeded lateral zigzag plus a `sin(πt)` bow that is zero at both ends by
  construction.
- Arc vertices carry **`COLOR.g = 1`**, the channel reserved two passes ago.
  That is how one element holds two behaviours without a second material.

Shader, keyed on `v_isarc`:

- **Arc** — `step()` on a `floor()`ed clock, so it exists in bursts and is
  *absent* the rest of the time, plus a head racing along `uv.y` so even a short
  burst has direction. Anything smooth here reads as a glowing wire.
- **Crystal** — persistent, with a charge climbing it and a brightening on the
  shared gust crest. This is what keeps the tile readable in the gaps.

`element_look` for Storm is now `pattern_cut 0.06` — the crystals are solid —
and arcs override it to 1.0 via `mix(k.x, 1.0, v_isarc)`, because a bolt that is
only ever *dimmer* is a wire.

**`element_motion` lean for Storm is 0.00 and must stay there.** The arcs are
built against fixed crystal tips; any wind lean detaches them.

## What the preview caught

Arcs at width 0.030 with an 0.18 bow read as **a fence strung between the
crystals** — a continuous cage rather than energy. Now 0.013 wide, 0.09 bow,
0.11 jag. Crystals narrowed 0.110 → 0.080 and raised 0.42 → 0.50 so they read as
spikes rather than sails.

In engine only ~38% of arcs are lit at any instant (`step(0.62, ...)`), so the
cage never appears — but the preview renders them all at once, which is exactly
why it is worth having.

## Knobs

- Fire too frantic / too sparse → `element_anim` row 0, `life_rate`.
- Flames popping in and out too hard → widen the `0.16` / `0.42` envelope.
- Storm arcing too often or too rarely → the `0.62` in its `burst` term.
- Arcs missing their crystals → check nothing gave Storm a non-zero lean.

Still not compiled.

---

# Addendum — pass 7: Storm becomes an amethyst bed

## Geometry

Storm's row is now **6 clusters scattered over the whole tile** (`Place.Cluster`
at 0.78), each a quartz-like central spire with **5 smaller shards crowding its
foot** — a new `Satellites` map, sibling to `ArcCount` and for the same reason:
four more constructor arguments that are zero in seven rows out of eight is not
a table, it is a wart.

Satellites are deliberately **not** added to the arc tip list. Lightning leaps
between the tall spires, not the gravel.

Solidity dropped to **0.72 base / 0.52 tip** — these are the only gems in the
table and they have to be semi-translucent.

## Golden-angle placement

`Place.Cluster` no longer uses uniform-random sampling. Uniform random over a
disc is *correct* and looks *wrong*: six samples reliably bunch on one side and
leave half the tile bare, which reads as a bug rather than as nature. It now
uses a **golden-angle spiral with jitter** — even coverage, no visible pattern.
Sunflowers use it for exactly this reason.

Fire gets this for free and is better for it: fourteen flames now cover the tile
instead of clumping.

## Arcs pick nearby partners

Pure random pairing sent half the arcs across the full tile, which reads as a
cage. `PickPartner` takes the **best of two random candidates by distance** —
electricity jumps the shortest gap it can find, and two samples is enough to
bias short without making the pairing deterministic. Bow dropped 0.09 → 0.055.

## Shading: gems and hot bolts

- `element_look().z` is now **rim**, a silhouette brightening from
  `pow(1 - abs(dot(NORMAL, VIEW)), rim_power)`. `NORMAL` and `VIEW` are both
  view-space in the fragment stage, so it costs no new plumbing. Storm 0.95 —
  the most translucent thing on the board. Opaque elements sit at 0, because on
  an opaque form a rim term reads as a bad outline shader.
- **Arcs blow toward white** (`arc_hot 0.80`), mixed in on `v_isarc`. A bolt is
  not the colour of the crystal it leaps between — it is the colour of the air
  it just ionised. Without this, purple crystals produce a glowing purple wire.
  This is the payoff for having put the arc flag in the *geometry* rather than
  in a second material.

## Palette

`ElementTintLightning` → **amethyst (0.60, 0.42, 0.86)**. Straw gold was chosen
when Storm was bare filaments and hue was doing all the separation work; the
geometry carries that now.

`ElementTintArcane` nudged toward magenta **(0.80, 0.44, 0.70)**. Not a
preference — two violet elements on one board is a legibility problem, and which
element a tile carries is targetable state. Shape separates them (floating
shards vs. ground clusters), but hue should not be doing nothing.

## Knobs

- Crystals too sparse / too crowded → Storm's `Count` (6) and `Satellites` count.
- Arcs too frequent → the `0.62` in the shader's `burst` term.
- Arcs reading as wire rather than lightning → `arc_hot`.
- Gems too glassy or too solid → the row's `BaseSolid`/`TipSolid`, then `rim`.

Still not compiled.

---

# Addendum — Earth rocks, second pass

Three problems in the first in-game shot, all visible at once.

## One mesh, seven times

`BuildFor` picked a single boulder per tile and stamped every instance from it.
Seven copies of the same dome, however rotated, reads as repetition, not rubble.

`Build` now samples **3 distinct meshes without replacement** and buckets the
instances across them, emitting one `MultiMesh` per variant — the same shape
`HexGridManager.Rocks` uses. `ImbuementOverlay` holds a list of scatter nodes
rather than one; a MultiMesh carries exactly one mesh, so multiple variants
means multiple nodes, and there is no way around that.

Sampling *without* replacement matters at these counts: picking at random per
variant repeats often enough to be the very thing being fixed.

## Too big, too tight

`ScaleMul` was **1.15** — above the ambient stone-tile scatter — and the seven
stones merged into one lumpy mass filling the tile centre. It reads as "a
boulder happens to be here", not "someone put these here".

Now **0.80**, radius 0.60 → **0.72**, count 6 → **7**. A landmark is made by
count and spread, not by size; distinguishable stones say "placed", one blob
does not.

## The rune was buried

The stones are ~1 unit tall and `GlyphBaseHeight` is 0.55, so the Earth rune sat
*inside* the rubble — losing the one thing keeping Earth in the same family as
the other seven elements, which is the whole justification for it leaving the
shard grammar in the first place.

`Build` now returns the form's **measured** top via `out float topY`, taken from
each chosen mesh's own `GetAabb()` scaled by that instance's transform. The
overlay lifts the glyph plane to clear it by `GlyphRockClearance` (0.22).

**Measured, not estimated.** A guessed clearance is a rune buried in the rubble
on any rock pool the guess was not written against — and the pool changed under
this code once already today.

`_glyphLift` is threaded through `FitToParentTile`, `_Process`'s bob, and a new
`RefreshGlyphHeight`, and reset to 0 whenever the tile stops being a prop
element.

## Worth noting

The user swapped `MountainRockMeshes` to the `Medium_Rock_*` set between passes
and this code needed no change — which is the payoff for reading the pool,
material and tuning off the live `HexGridManager` instead of naming files.

Also: the stone-pillar summon imbuing its own tile produces a pillar standing in
a ring of its own rubble. That was not designed; it is a consequence of the two
changes meeting, and it is the best-looking thing in the shot.

Still not compiled.

---

# Addendum — uprooting: dirt and the rise

Two additions, both out of the pool that is already there.

## Dirt costs no new art

Debris clods are **the same rock meshes**, crushed to 18% height, sunk to the
shoulder and tinted earth-brown. `painterly_rock.gdshader` already reads
`INSTANCE_CUSTOM.rgb` as a palette tint and falls back to `fallback_tint` when
it is zero — so stones and clods share one material and one shader with no
branch: stones ship `UseCustomData = false`, debris ships `true` and a brown.

A squashed grey rock at 18% height is unreadable as a boulder, which is what
makes this work rather than just being cheap.

## The rise is per-instance, on purpose

Each stone starts **fully buried plus 15%** — measured from its own mesh AABB,
so nothing peeks before it moves — and is driven up on its own seeded delay
(0–0.45 of the run). Ease-out cubic. Clods scale in from nothing 0.22 behind
their stone: a clod that *slides up* looks like a small rock rising; one that
appears looks like soil being thrown.

Staggered because seven stones surfacing in unison reads as a platform being
raised, not as ground breaking.

**Implemented by rewriting per-instance transforms each frame**, not by
animating the node and not by touching the shader:

- The node moves everything together, which is the one thing this must not do.
- The rock shader is shared with every rock on the map and **must not become
  imbuement-aware** — that is a regression surface across the whole board for a
  one-second effect on a handful of tiles.
- Seven instances for under a second is not worth a cleverer answer.

## The bug this nearly shipped with

The explicit `CustomAabb` had to grow **downward** (−2.0 rather than −0.5).
A fully buried stone sits below the old box, so the scatter would have
frustum-culled itself out of existence for the first half of its own animation —
and only from some camera angles, which is the worst kind.

New export: `RockRiseSeconds` (0.85). The clock runs to `1 + RiseSpread` so the
last-delayed stone still lands.

`RockScatter` is now a real type carrying the geometry *and* the animation state,
rather than an out-param — the state belongs with the geometry that defines it,
not reconstructed by whoever plays it back.

Still not compiled.

---

# Addendum — the dirt was underground

"I'm not seeing the dirt." Two causes, one of them plain arithmetic.

With `s ≈ 0.75` (the live stone scale), a clod was `0.30–0.65 × s` wide and then
squashed to **18%** — roughly **0.05 world units tall** — and then *sunk* below
the surface by `sink + ds*0.18*0.35`. It was underground before anything else got
a say.

The second cause survives the first fix: **the grass on this map stands about
0.3 units.** Anything shorter than that is not subtle, it is absent. The squash
factor has a floor and it is a physical one, not an aesthetic one.

Retuned: squash **0.18 → 0.42**, clods wider (`0.45–0.95 × s`), ringed further
out (`0.55–1.20 × s`) so a stone does not sit on top of its own spoil, resting
**on** the surface (`-sink * 0.25`) rather than in it, and 4 → 5 per stone.

## Still open: Earth cannot clear the grass

Even a correct clod is half-swallowed by turf. The proper fix is the one Frost
and Fire already have — write into `ImbuementField` and let the grass shader
shorten itself — but **the field is out of channels**: R snow, G scorch, B wet,
A wither, and Earth was deliberately left writing nothing.

Three ways out, in order of preference:

1. **Earth borrows the scorch channel.** One line in `ChannelOf`. Earth at ~0.55
   gives shortened, darkened grass, which for churned soil reads as mud rather
   than char. Cheap, and reversible. The cost is that the data no longer
   distinguishes fire from earth, so any future divergence is painful.
2. **Repack the field to id + strength.** A tile has exactly one element, so
   R = element id, G = strength frees two channels and covers all eight
   elements. The cost is real: ids do not interpolate, so the soft blended edges
   between neighbouring tiles — a stated feature, the thing that makes drifts
   read as weather rather than as a grid — stop working across an element
   boundary.
3. **A second texture.** Trivial, doubles the upload, and admits defeat on
   packing.

Not done blind — it changes the field's data model and (2) gives up something
that was chosen on purpose.

Still not compiled.

---

# Addendum — the ground responds, and the scatter stays on its tile

## Clearing the grass revealed the next problem

Option 1 worked: an Earth tile's grass now thins and darkens. What it revealed
was the terrain's own albedo — **a flat green pad**, which reads worse than the
grass did. Clearing grass is only half the job; the ground has to agree that
something happened to it.

`terrain_splat.gdshader` now reads the **same field** the grass reads: snow,
bare, wet and wither, applied to top faces only. This was the argument for
building the field as a world-space texture in the first place — the second
consumer costs a uniform block and eight lines.

Same safety rules as the grass patch, because this shader draws every tile on
the board: `use_imbuement_field` defaults **false**,
`hint_default_transparent` (default black is `(0,0,0,1)` and alpha is *wither*),
`repeat_disable` **plus** an explicit bounds check.

**Skirts excluded.** A tile's skirt is the side of a cliff and nothing was imbued
onto it; tinting it turns a stone tile into a striped box.

Attached in `HexGridManager.Visuals.GetTerrainMaterialTemplate`, which is the one
place the template is built and covers the `TerrainMaterialOverride` path too.

### The bug that would not have compiled

The block reads `top_face`, which the grid-line block declares **inside its own
braces**. Caught by reading the surrounding scope rather than by trusting the
line the anchor matched. Recomputed locally as `imb_top` — the same expression,
deliberately duplicated rather than hoisted, because hoisting edits a block this
change has no other business touching.

## Floating rocks: an old bug that terrain height made visible

Reported as rocks and dirt floating on a tile raised above its neighbours.

Nothing about the vertical anchoring is wrong — the scatter simply **overhangs
the rim**. Stones are placed at up to 0.72 tile radii and clods a further
1.2 x their stone's scale, and a hex's **apothem is 0.866**, not 1.0. Anything
past that is over the edge. On a flat board the overhang blended into the
neighbouring grass and nobody saw it; at +2 height it is hanging in mid-air.

`ClampToTile` pulls each placement back inside `Apothem * 0.90`, minus the width
of the thing standing there (from its own mesh AABB, not a guess). Applied to
stones and clods.

Clods also retuned down — at the previous size they read as small boulders
rather than spoil: `ds` 0.45–0.95 to 0.34–0.74, ring 0.55–1.20 to 0.50–1.05, and
`DirtTint` darkened to (0.30, 0.22, 0.15).

Still not compiled.
