# Session log addendum — 2026-08-01 — Glyph Cipher v2 installed into the repo

The cipher is now applied to `D:\Development\Fractured Arcana`, branch
`u3-enemy-identity`. **219 insertions across 12 live files, 6 new source files,
plus docs and the reference toolchain.** Uncommitted — review before staging.

## What went in

**New (6):**
`Scripts/Systems/Combat/Glyphs/GlyphCipher.cs`, `GlyphCipherTags.cs`,
`GlyphCipherTexture.cs`, `Scripts/UI/GlyphCipherView.cs`,
`Scripts/Dev/GlyphCipherSelfTest.cs`, `Scripts/Dev/GlyphCipherGallery.cs`.

**Modified (12), every edit a verified one-match replace:**

| File | Change |
|---|---|
| `UITheme.cs` | 4 cipher colours |
| `GameBootstrap.cs` | `--verify-cipher`, F10 self-test, F11 gallery |
| `CardUi.cs` | sigil on the full-card art panel |
| `CardRuntime.cs` | `CardHalf.SourceCardId` / `.SourceHalf` |
| `JsonCardLoader.cs` | stamps both halves in `BuildCard` |
| `GameStateManager.cs` | `GameState.CostContextHalf` |
| `RulesManager.cs` | pins/clears the half beside `CostContextCard` |
| `EnchanterEffects.cs` | `PrepareGlyphEffect` stamps the placed glyph |
| `GlyphData.cs` | `SourceCardId` / `SourceHalf` |
| `HexTile.cs` | billboarded `Sprite3D` decal + `ShowGlyph(GlyphData)` overload |
| `GlyphManager.cs` | passes the glyph to `ShowGlyph` |
| `project.godot` | `GlyphCipherTexture` autoload |

## The tile decal is no longer blocked

Previous sessions specified but did not write this, because `RulesManager.cs` and
`JsonCardLoader.cs` had not been read line-by-line. Reading them made it simpler
than the spec assumed: **`TryCastWithTargets(Ability a, …)` already receives the
half being cast**, so `s.CostContextHalf = a as CardHalf` needs no new derivation
— no loader-side "currently compiling" state, no thread-local, nothing.

Chain: `JsonCardLoader.BuildCard` stamps `(SourceCardId, SourceHalf)` on each
half → `RulesManager` pins the half for the cast → `PrepareGlyphEffect.Resolve`
reads it and `Configure` copies it onto the `GlyphData` → `GlyphManager.Prepare`
hands the glyph to `HexTile.ShowGlyph(g)` → a `Sprite3D` textured from
`GlyphCipherTexture`.

**`ShowGlyph()` kept its zero-arg form via a defaulted parameter**, so all four
existing call sites compile untouched. Glyphs the cipher cannot name — legacy
`PlaceGlyphEffect` glyphs, Runic Cascade's self-spread copies, anything placed
outside the cast pipeline — fall through to the original ✦ label. That fallback
is correct behaviour, not a stub: a tile with no marker would be a gameplay bug.

## Verification actually performed

- **Reference implementation run on the user's machine against the repo's own
  `Data/Cards`** — all invariants pass, and it reproduces aggregate
  **`0x47082FED`**, exactly the constant baked into `GlyphCipherSelfTest.cs`.
  The golden table is confirmed against live data.
- All 24 touched/new `.cs` files brace-, paren- and bracket-balanced.
- Every referenced new type resolves to a declaration in the tree.
- All 12 commits landed with `expectedMtimeMs` guards and **zero rejections**, so
  nothing drifted underneath the edit.
- `tools/glyph_cipher/corpus.py` now resolves `Data/Cards` relative to the repo,
  so `verify.py` runs from a clean checkout.

## Still not verified — the same gap as before

**`GlyphCipher.cs` has still never been compiled.** No C# toolchain was reachable
in any session so far (both apt mirrors 403; the device VM has no dotnet). The
golden *values* are confirmed; what is unconfirmed is whether the C# transliterates
the reference faithfully. That is exactly what the headless run answers:

```
dotnet build FracturedArcana.sln
godot --headless -- --verify-cipher     # exit 0, aggregate 0x47082FED
```

A checksum failure there is almost certainly a reordered RNG draw — draw sites are
numbered `DRAW SITE 1..6` in the file.

## Renderer fidelity — three Godot API gaps, closed

The contact sheet came from a Python/SVG renderer; `GlyphCipherView` is an
independent implementation. Verified against the Godot docs rather than assumed:

1. **`DrawPolyline` has no line-cap or joint control.** SVG used round caps; Godot
   gives butt caps. Now capped by hand with an antialiased disc at each end —
   visible on a stave, where arms and crossbars are short strokes.
2. **`DrawCircle`'s `antialiased` parameter defaults to `false`.** Every disc now
   passes it explicitly.
3. **`DrawColoredPolygon` has no antialiasing parameter at all.** The hub is the
   most-read mark and often ~20px; `FillPolygonSmooth` fills then strokes the
   outline in the same colour to feather it.

Accepted: Godot mitres joints (no joint here bends far enough to show), and
markers draw immediately after their stroke rather than in a separate pass.

## Housekeeping

`_to_delete/_cipher_payload.tgz` is a leftover transfer artifact — the mount does
not permit deletion from the bridge. **Delete `_to_delete/`.**

Pre-existing uncommitted work on the branch (`docs/build_order_v3.md` modified,
`build_order_v4.md` and `negotiation_v63_verification.md` untracked) was left
untouched.

## Next

1. `dotnet build` → expect only the two pre-existing warnings.
2. `godot --headless -- --verify-cipher` → the real gate.
3. **F11** in a debug build: the gallery, every Enchanter half through the
   shipping renderer. Compare against `docs/glyph_cipher_sheet.png`.
4. Hover an Enchanter card for the art-panel sigil; prepare a glyph in combat for
   the tile decal.
