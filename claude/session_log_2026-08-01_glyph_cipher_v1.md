# Session log — 2026-08-01 — Enchanter Glyph Cipher v1

Procedural sigil generator for Enchanter spells. Spec, generator, both renderers,
verification harness, and a Python reference implementation.

**Deliverables:** `docs/glyph_cipher_spec_v1.md`, `docs/glyph_cipher_patches_v1.md`,
four new `.cs` files, `tools/glyph_cipher/` (reference implementation).

---

## What shipped

| File | State |
|---|---|
| `docs/glyph_cipher_spec_v1.md` | complete — grammar, node tables, 6 open questions resolved |
| `Scripts/Systems/Combat/Glyphs/GlyphCipher.cs` | complete, pure C#, no Godot dependency |
| `Scripts/Systems/Combat/Glyphs/GlyphCipherTags.cs` | complete — `CardHalf` → recipient + verbs |
| `Scripts/UI/GlyphCipherView.cs` | complete — `_Draw`, 3 LOD composites, draw-on trace |
| `Scripts/Systems/Combat/Glyphs/GlyphCipherTexture.cs` | complete — SubViewport bake + per-key cache |
| `Scripts/Dev/GlyphCipherSelfTest.cs` | complete — 42 goldens + 6 invariants + live-corpus check |
| `tools/glyph_cipher/` | Python reference implementation + SVG contact sheets |

Patches (strict one-match, in `glyph_cipher_patches_v1.md`): `UITheme.cs` (3 colours),
`GameBootstrap.cs` (`--verify-cipher`, F10), `CardUi.cs` (sigil on the art panel).

**Not applied to the repo.** `GlyphCipherView` references `UITheme.CipherInk`, so
dropping the files in without the UITheme patch breaks the build — and no C#
toolchain was reachable to verify the build before handing it over.

---

## Corpus findings (from the live 42 halves)

- **Name lengths run 3–17**, not the 6–15 the handoff assumed. `Sap` = 3, `Absolute
  Territory` = 17. A cap at 15 would have truncated two live cards.
- **An A–M / N–Z letter fold is angularly unbalanced.** J K L M and W X Y Z all land
  on the same four adjacent slots, leaving a quarter of the ring dead. Replaced with
  a frequency-balanced fold (outer = 13 most common letters, inner = 13 least, each
  alphabetical). Angular-mass CV 0.659 → 0.378. Biggest single visual improvement.
- **Zero ally-targeted Enchanter cards** (`friendlies_only` appears nowhere). The
  ALLY node is reserved anyway — ally-benefit payloads already ride inside
  tile-targeted glyphs (`Empowerment Field`, `Geas` bottom).
- **The handoff's proposed verb set does not partition the corpus.** "Control" and
  "debuff" are inseparable here (Geas, Hex Mark, Mana Tithe are both, and the
  project's own tag vocabulary uses a single `Control` tag). It also has no node for
  glyph *manipulation* — 7 of 42 halves, and the school's actual mechanical identity.
  Adopted set: **WARD · MOVE · INSCRIBE · INVOKE · BIND · STRIKE**. 42/42 coverage,
  zero fallthrough, max 2 verbs per half.
- Verb distribution: INSCRIBE 19, INVOKE 10, BIND 9, MOVE 7, WARD 2, STRIKE 2.
  A school that is 45% INSCRIBE with two damage halves is exactly what "the Namer"
  should look like — the distribution validates the taxonomy.
- **The 42 halves produce only 16 distinct function-layer signatures**; 14 are
  `TILE · INSCRIBE`. Correct for a tile decal: at a glance you want "that's a trap
  tile," not "that is specifically Tripwire." Identity lives in the black layer.

## Two pre-existing data smells surfaced

Neither blocks the cipher; both are worth fixing on their own merits.

1. **`retarget` is registered `.WithTag("Damage")`** (`JsonCardLoader.cs`) but is a
   *composite* wrapping an arbitrary child. In Dominion it wraps an `apply_status`
   that deals no damage. Any tag-driven statistic over card effects is wrong for
   that card. The cipher sidesteps it by reading tags from leaves only.
2. **`scry` carries no tag** (`CardScriptRegistry.Arcanist.cs`). Should get
   `.WithTag("Foresight")`.

## Two defects found and fixed during design

Both by the assertion harness, not by eye:

1. **Radial bowing degenerates to zero on near-diametric chords** — the midpoint's
   own radius is parallel to the chord there, so the "bow" slid the control point
   along the line and cleared nothing. Black chords ran straight through the SELF
   node. Fixed: bow perpendicular to the chord.
2. **A constant-tuned centre guard silently failed on 1 of 42 halves** when the
   painterly wobble's random sign bowed a chord inward. Fixed structurally: the
   control point is now verified against the actual sampled curve and the
   sign/magnitude escalated until it clears. Worst measured approach 0.180 against
   a 0.10 guard.

## Design rulings worth remembering

- **Semantic sector at the bottom**, not the top. At the top it leaves the upper
  third of every glyph empty but for a thin red arc; at the bottom the black web
  fills the head of the sigil and the red reads as its foot. Verified by rendering
  the corpus both ways.
- **Uniform outward bowing kills the weave.** Every chord bulging the same way
  nests them into a crescent and they stop crossing. Seeded ± sign on the wobble is
  what makes it read as woven.
- **Stroke weights scale by render RADIUS, and need a pixel floor.** At a 64 px tile
  the function layer's linear weight is 0.64 px — the one layer carrying gameplay
  information becomes the least visible thing on the tile. Tile composite: ink 22%,
  rose ×2.0, floors 1.0/2.4 px.
- **Each spell half gets its own glyph** — 42, not 21. A half is its own spell with
  its own name, and the cipher encodes a name.
- **No length cap.** Truncation destroys the premise. Defensive guard at 24 letters.
- **X marker = "this node is read twice"**, not "retrace the last segment" — the
  latter decodes to `X, Y, X`, which is not a doubled letter.

## Verification status — stated honestly

The grammar, geometry and golden values were produced and checked by a Python
reference implementation of the spec, run against the live 42-half corpus. All
invariants pass; the contact sheets are rendered from it.

**`GlyphCipher.cs` itself was never compiled.** No C# toolchain was reachable in
this session (both apt mirrors 403'd; the device VM has no dotnet). It is a careful
transliteration of the verified reference, and `GlyphCipherSelfTest` exists to close
that gap. **`godot --headless -- --verify-cipher` is the real gate — run it before
looking at anything on screen.** A checksum failure there most likely means an RNG
draw-order divergence; the draw sites are numbered in `GlyphCipher.cs`.

## Blocked: the hex-tile decal

The tile visual today is a `Label3D` showing `✦` (`HexTile.ShowGlyph`, billboarded,
y=0.6) — the board is 3D, so the decal is a billboarded `Sprite3D`, not a 2D overlay.

The real blocker is upstream: **`GlyphData` carries no reference to the card that
created it.** It has `OwnerId` (a unit name), `OwnerTeam`, `Owner`, `GameState` —
nothing identifying which spell armed the tile, so `ShowGlyph` cannot know which
glyph to draw. Four-step plumbing specified in spec §10.2:

1. `CardHalf` gains `SourceCardId` / `SourceHalf`, stamped by `JsonCardLoader`.
2. `GameState` gains `CostContextHalf`, pinned alongside `CostContextCard` in
   `RulesManager` (set `:266`, cleared `:407`).
3. `GlyphData` gains `SourceCardId` / `SourceHalf`; `PrepareGlyphEffect.Configure`
   copies them.
4. `HexTile.ShowGlyph` → `GlyphCipherTexture.Instance.RequestAsync(...)` → `Sprite3D`.

Steps 1–3 touch `RulesManager.cs` and `JsonCardLoader.cs`, neither read
line-by-line this pass, so they are specified rather than patched. Card art and the
inspection zoom work today and are independent of this.

## Sequence note

This was a deliberate insertion ahead of committed work and it stays that way. It
touches no save data and blocks nothing. Still outstanding and still ahead of it:
C5 debt (the `PrisonPoiIndex` stable-key fix, three round-trip assertions on
`HeraldReport` / `StandingPenalty` / `ImprisonedEnvoy`, the `CouncilPanel` reference
grep, two `ExpeditionManager` `EncounterLockout` integrations) and the Espionage &
the Veiled Concord v1 design doc.

## Not in v1

Other schools; a `WeaveTier` ring around the tile decal (worth doing, separate
system); AoE / magnitude / duration / trigger type encoding; upgraded-card variants
(`Binding Rune+` renders the base glyph — whether an upgrade should alter the sigil
is a design question, not a technical one).
