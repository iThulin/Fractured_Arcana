# Session log addendum — 2026-08-01 — Glyph Cipher v2 (radial stave)

v1 was rejected on sight: "random scribbling." The verdict was correct and the
cause was structural, not parametric.

## Why v1 failed

**Chords across the interior of a circle, connecting letter nodes in sequence, is
a random walk on a ring.** It reads as scribble because it *is* scribble. Nothing
in the parameter space — bow factor, stroke weight, jitter amplitude, sign
variety — turns a random walk into a deliberate mark. Two full tuning passes went
into v1 before this was obvious; the lesson is that when output reads as
undesigned, interrogate the mark language before the constants.

## Mark languages tried (see `docs/glyph_cipher_language_study.png`)

| | Verdict |
|---|---|
| **L0 chords (v1)** | scribble |
| **L1 kamea / straight chords** | sharper, *more* chaotic — sharp vertices amplify the randomness |
| **L2 polar arcs** (travel through angular space, never crossing the interior) | fixes the crossing but the arcs pile onto two radii and read as a smudge |
| **L3 single vertical stave** | reads as *designed* — but every name becomes the same feather. A comb of branches on a straight line has almost no silhouette variation. Order without distinctiveness. |
| **L4 mirrored chords** | symmetric so it reads as intentional, but a dense lace: muddy, and double the ink |
| **O1 circular ogham + hub** | genuinely good; best small-scale behaviour of all of them. Rejected only because a ring of tick groups registers as a gauge or dial rather than a rune. **Worth revisiting if the tile decal ever needs to work at 32px.** |
| **R1 radial galdrastafur** | **chosen.** Strongest silhouette, unmistakably a magic seal. |

The two failure modes are opposites and equally bad: v1 was distinctive but
chaotic; the fern was orderly but samey. The target is order *and* distinctiveness.

## v2 grammar

Six arms from a central hub at θ = 0, 60, …, 300. Six function spokes at θ = 30,
90, …, 330 — offset by exactly 30° so **the two layers can never collide**
(asserted as INV-7, not left to chance).

- Letters fill arms **contiguously** (`m = ceil(n/6)`), so reading is "walk arm 0
  outward, then arm 1" with no interleaving to reconstruct.
- One **crossbar per letter**: half-length encodes the slot (0.061…0.253 over 13
  slots), full-vs-one-sided encodes ring membership. Symmetric-vs-one-sided beats
  left-vs-right, which flips meaning as the arm rotates.
- **Terminal ornament per arm** (6 kinds, from the last letter's slot mod 6).
  This is the important channel — it puts variation in the *silhouette*, which is
  what survives being shrunk to a tile.
- **The deepest arm reaches the rim; shallower arms stop short.** Normalising
  every arm to full length was tried and reintroduced the fern's sameness.
- Hub shape = recipient (disc / punched disc / diamond / triangle), **filled not
  outlined** — an outlined diamond vanishes into the six arms behind it at 64px.

Distinctiveness channels: arm count (3–6) × arm depth (1–3) = 9 silhouette
classes over the corpus, multiplied by crossbar patterns and ornaments.

## What carried over unchanged from v1

The semantic layer was never the problem. Unchanged:

- Six verbs **WARD · MOVE · INSCRIBE · INVOKE · BIND · STRIKE**, four recipients
  SELF / ALLY / TILE / ENEMY. 42/42 corpus coverage, zero fallthrough.
- Frequency-balanced letter fold (outer = 13 most common, inner = 13 least), not
  A–M / N–Z. Angular-mass CV 0.378 vs 0.659.
- Extraction from the compiled `CardHalf` — leaf tags only, `Glyph` disambiguated
  by effect type.
- Determinism contract: FNV-1a 32 over `"{cardId}#{half}"`, xorshift32, doubles,
  draw order is part of the format.
- The two pre-existing data smells: `retarget` mis-tagged `Damage`; `scry`
  untagged.

## What was lost

**The single continuous stroke.** v1's whole-glyph-is-one-unbroken-line property
does not survive a radial stave and cannot be recovered. The draw-on animation is
now a *reveal* — arms grow outward in reading order, crossbars and ornament
follow, then the spokes, and the hub lands last so the sigil visibly seals. This
is better for the fiction (growth reads as inscription) but it is a real
capability that went away, and it should not be re-argued later as though it were
free.

## New checksums

Aggregate over all 42 halves: **`0x47082FED`** (v1 was `0xF9AC9E08` — different
grammar, different goldens).

| canonical decode | arms × depth | checksum |
|---|---|---|
| Snare Glyph (`enchanter_snare_glyph#top`) | 5 × 2 | `0xEB8B4C3D` |
| Absolute Territory (`…the_grand_design#bottom`) | 6 × 3 | `0x7C08644F` |
| Sap (`enchanter_mana_tithe#bottom`) | 3 × 1 | `0x4F25180D` |

## Still true, still blocking

**`GlyphCipher.cs` was never compiled** — no C# toolchain was reachable (both apt
mirrors 403'd; the device VM has no dotnet). The Python reference implementation
passes every invariant against the live corpus and produced the contact sheets;
the C# is a careful transliteration. `godot --headless -- --verify-cipher` is the
real gate. A checksum failure there almost certainly means an RNG draw-order
divergence — the draw sites are numbered in the file.

**The hex-tile decal is still blocked on `GlyphData` carrying no card identity.**
Four-step plumbing specified in spec v2 §9.2; steps 1–3 touch `RulesManager.cs`
and `JsonCardLoader.cs`, which were not read line-by-line, so they are specified
rather than patched. Card art and inspection zoom are complete.

## Files

`docs/glyph_cipher_spec_v1.md` is now a tombstone pointing at v2 — do not
implement from it. Live: `docs/glyph_cipher_spec_v2.md`,
`docs/glyph_cipher_patches_v2.md`, four `.cs` files, `tools/glyph_cipher/`.
