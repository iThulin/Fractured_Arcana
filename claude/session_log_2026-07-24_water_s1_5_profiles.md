# Session Log — 2026-07-24 — Water S1.5: Per-Recipe Water Personalities (+ shoreline polish)

Follow-on to `session_log_2026-07-24_painterly_water_s1.md` (which covers the shader,
shoreline model, and all gotchas). The S1 items 1–3 + shoreline work was **git-committed
by the user** before this phase. This phase written to the working tree, not yet committed.

## What was built

- **`WaterProfile`** (in `HexGridManager.WaterPlane.cs`): one water personality — tint
  (shallow/deep/foam colors), `ReflectionStrength`, `CloudStrength`, `RippleScale`
  (scales swell/ripple amplitude + micro-normal wobble + swell speed), `FoamStrength`,
  `FoamLinePos` (second detached foam line, depth-band units, coasts), `SparkleScale`,
  `AlphaShallow/Deep`, **`ShoreLip`** (the shoreline's personality: 0.03 marsh film /
  0.10 lake edge / 0.12+ coast), `MaxDepthWorld`.
- **Four presets**: `clear_lake` (shader defaults; lip+depth follow the inspector exports
  so live tuning still works), `murky_swamp` (green, near-still, weak mirror, opaque,
  film lip 0.03, saturates deep at 0.8), `grey_coast` (grey-blue, choppy ×1.5, strong
  foam + the second detached line at 1.6, lip 0.12), `black_bog` (near-black, ripple
  0.15, STRONG dark mirror 0.9 — reserved for future night/bog variants).
- **Resolution chain**: recipe `"water"` block → named preset → inline field overrides;
  no recipe → `ThemeDefaultWaterProfile` (OvergrownRuins → murky_swamp, else clear_lake).
- **Application**: `SpawnWaterPlane` duplicates the base material per map and writes the
  profile onto the instance (user-assigned `WaterMaterial` export stays pristine).
  Waterline solve uses `profile.ShoreLip`; depth bake uses `profile.MaxDepthWorld`.
  Spawn log prints the resolved profile name.
  **Motion/sparkle bases (0.04/0.025/0.22/0.45/0.25/2.2) mirror the shader's authored
  defaults — retune both together if those change.**
- **`MapRecipe.cs`**: `WaterSpec` (profile string + raw override bag) parsed from the
  optional `"water"` recipe key.
- **`Schemas/map.schema.json`**: `water` $def with profile enum + all override fields.
- **Recipes assigned**: wetlands → murky_swamp; marsh_flats → murky_swamp (+foam 0.45,
  alpha_shallow 0.6, ripple 0.35 — opener, wetter-looking marsh); coastal_shallows →
  grey_coast; lakeshore → clear_lake (+shore_lip 0.10); overgrown_ruins → murky_swamp
  (+cloud 0.35, sparkle 0.5). All validated against the updated schema (jsonschema).
  heathland/arcane_meadow/frost_steppe fall through to clear_lake via theme default.

## Shoreline polish round (after 5-map user screenshot review)

User verdict: profiles read ("pretty good overall"); remaining artifact = strict hex
geometry visible under water at the land border. Three coordinated changes:

1. **Shore splat dither** (`terrain_splat`, `shore_dither` group): world-noise mottling
   of the land↔water splat weights so the bed handoff reads as painted patches, not a
   fade that kinks exactly at the hex boundary. **SUBMERGED-ONLY** (gated by
   `above_water`) — the first version dithered the emerged bank band too and pushed
   water texture onto dry land (dark shards at the waterline, observed in-game).
   Reuses the pre-existing `water_layer` uniform (had a stale default 3 + "VERIFY"
   comment; TerrainTextureLibrary packs layer = (int)TileTerrainType → Water = 1 —
   if no dithering appears, set water_layer=1 on the material).
2. **Grid lines fade underwater** (`grid_fade_below_y`/`grid_fade_span`): the waterline
   is pushed into the SHARED splat template in `DigWaterBasins` — i.e. BEFORE tiles
   duplicate their materials (they dup per-tile for highlight uniforms; setting the
   template later does nothing). Reset to -1000 each generation so dry maps don't
   inherit stale waterlines. Readability note: underwater grid lines were accidentally
   marking impassable water — foam is now that outline; watch playtests on murky maps.
3. **Horizon melt split** (the white-sea bug): vista tiles' albedo melt toward fog color
   was visible THROUGH the water as a white seabed. Top-face vista melt is now
   suppressed underwater; instead the WATER SURFACE melts (painterly_water `horizon`
   group: `water_horizon_color` + radial `board_center`/`horizon_melt_start/end/max`,
   wired at spawn from the splat template's `horizon_color` + grid bounds + vista depth,
   alpha → opaque at the far edge so the bed vanishes with it). Endless sea preserved.

## New process gotcha

Container-side staged file *content* can be stale cache while stage *metadata* is fresh.
Ground truth for "did the user edit this?" = `device_bash` reading the file on the
device directly (wc/grep/stat). Burned two false alarms before adopting this.

## Open threads

- S1.4 flow vectors (COLOR.b reserved) — next water bite.
- FrozenBasin: still splat ice ponds by design (cracked-ice variant, art plan map 16).
- Sky colors per theme (S12) would complete the per-map mirror; water horizon melt is
  already per-atmosphere via horizon_color.
- Murky-map readability: if playtesters misread impassable swamp water, raise murky
  profiles' foam_strength (~0.45) — foam is the impassability outline now.
- Tuning suggestions offered: grey_coast cloud_scale → ~0.02 (bigger sea clouds);
  marsh clearer/shallower than wetlands if more distinction wanted.
- Not git-committed; suggest commit "Water S1.5: personalities + shoreline polish".
