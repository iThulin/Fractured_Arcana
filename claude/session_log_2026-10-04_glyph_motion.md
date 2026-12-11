# Session log 2026-10-04: glyph motion and emanation

User request: the glyphs feel static. They want layers moving independently while the glyph spins or moves gently, small pops of colour morphing through the glyph, and light emanating, to sell "temporarily bound arcane spells".

## glyph_sigil.gdshader

### Layers on their own clocks
| Layer | Speed (rad/s) | Before |
|---|---|---|
| ring_spin (outer ring or star, plus ticks) | 0.05 | |
| band_spin (band ring or star) | -0.08 | |
| ornament_spin (hexagram or rosette, satellites) | 0.14 | 0.06 |
| rune_spin | -0.10 | -0.035 |
| cipher_spin | 0.035 | 0 |

- cipher_sway: 0.07 rad of rocking on top of the cipher's turn. The cipher may move now because the tooltip carries its meaning.
- breath_amount 0.005: the outer and band ring radii swell out of step (0.8 and 0.63 Hz).

### Energy, `pop_color`, set per palette
- Ring comets: one runs the outer ring and one runs the band ring the opposite way (current_speed 0.12 laps/s), each with a glowing head.
- Rune flickers: individual runes light up now and then.
- Cipher pulse: once bound, a pulse rolls from the hub out through the strokes every wave_period (3.4 s).
- Hue drift: the stave colour drifts toward pop_color and back (hue_drift 0.18).

## NEW Assets/Shaders/glyph_aura.gdshader
A faint light column on an open CylinderMesh over each glyph:
- Height 1.1; radius 0.88 × the decal radius, slightly flared at the top.
- Blend add, unshaded, cull disabled, depth draw never.
- Brightest at the ground and fading by the top, with slow streaks drifting up and about 35% of the 22 columns carrying rising motes.
- strength 0.42 (kept dim so units standing in it stay readable).
- `progress` rises the column after the inscription seals.

## HexTile
- _glyphAura / _glyphAuraMaterial are built once in EnsureGlyphDecal (node lifetime rule) and only shown or hidden.
- Hidden on fallback and on ClearGlyph.
- The aura takes aura_color and mote_color from the palette.
- On cast, the column rises over 1.2 s after a delay of 0.85 × inscribe time.
- Palettes: friendly pop (0.80, 0.62, 1.0) lavender; hostile pop (1.0, 0.76, 0.38) amber.
- Hidden glyphs never show the column.

Verified the sigil shader in the WebGL port (3-frame strip at Claude outputs/glyph_motion_strip.png). The aura shader is not previewed. Device md5 69c1b88c... over 3 files.
