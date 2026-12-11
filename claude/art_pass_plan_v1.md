# Fractured Arcana — Art Pass Plan v1

**Date:** 2026-07-15 · **Renderer:** Forward+ · **Scope:** what to build so all 16 combat map types read as distinct, finished biomes.

This is organized in two halves. **Part 1** is the shared systems — build these once and they lift many maps at the same time. **Part 2** is the per-map punch list, each item tagged with the system it depends on so you can sequence the work. A rough priority ordering closes the doc.

---

## Part 1 — Cross-Cutting Systems (build once, benefit many maps)

### S1. Animated painterly water shader — *the single biggest visual gap*
Water currently renders as flat static blue splat hexes. Every wet map (Water, Coast, Lake, Swamp, Marsh, Wetlands, the frozen ponds) inherits this.

Build a dedicated water surface — either a separate mesh plane spawned over water-classified tiles, or a water branch inside `terrain_splat.gdshader`. A separate plane is the better call: it lets you do transparency and animation without touching the opaque terrain shader (keep the terrain splat opaque per the style-guide rule — the *water plane* is the one legitimate transparent surface, and it's a single large mesh so the MultiMesh sorting bug that killed the grass doesn't apply).

Feature list, in build order:
1. **Vertex ripple** — 2–3 overlapping sine/noise waves in the vertex shader, painterly amplitude (subtle, ~0.03–0.06 world units).
2. **Depth tint** — darker color where the terrain under the plane is deeper (sample tile height or use `DEPTH_TEXTURE` on Forward+; you have it now).
3. **Shore foam** — a light band where water meets land. Cheapest version: distance-to-nearest-land-tile baked into vertex color at spawn time; no per-frame depth reads needed.
4. **Flow direction** — a per-tile flow vector for streams/rivers so the ripple scrolls downstream. Data already exists in the recipe features (`river`, `stream` have from/to).
5. **Per-recipe water tint** — murky green (wetlands/marsh), grey-blue (coast), clear blue (lake), near-black (swamp night variants later).
6. **Water continuation into the vista ring** — the known open item. Features currently stop at the playable boundary; let `lake`/`river` features also paint `VistaTiles`, and for Coast/Water let the vista ring default to water outward so the sea reads as endless.

### S2. Sand terrain layer — *the blocking code change*
The splat shader has exactly 7 layers (grass, forest, stone, water, ice, lava, arcane). There is no Sand, so Desert and Coast are stone/grass approximations. This needs: a new `TileTerrainType.Sand`, an 8th texture slot in `terrain_splat.gdshader`, palette/recipe support, and a painterly sand texture (warm tan, visible brushstroke grain). Once it exists, rewrite `sunbaked_barrens` and `coastal_shallows` palettes around it. This is the highest-leverage single code change in the whole plan — it unlocks two entire biomes and improves a third (Marsh mudflats).

### S3. Canopy meshes — *system built, art missing*
The canopy scatter system is done and integrated with the vista ring; `CanopyMeshes` is simply unassigned in Battlefield.tscn. You need 2–3 painterly tree meshes (a broadleaf, a conifer, a dead snag). Assigning them completes Forest, gives verdant_woods its vista treeline, and the snag variant gets reused by Swamp and Volcanic. This is pure asset work — no code.

### S4. Recipe-driven scatter prop palettes — *the identity system*
Right now grass/flowers/rocks scatter with grassland-flavored assets on every map. The scatter systems themselves are solid (chunked, LOD'd, CustomAabb'd); what's missing is **per-recipe asset selection**. Add a `props` block to the map recipe schema that names which mesh sets and which tint each scatter system uses, and have `SpawnPainterlyGrass`/`SpawnFlowerProps`/`SpawnRockProps`/`SpawnCanopyProps` read it instead of their scene exports. Fall back to the current exports when the recipe omits the block.

The prop sets to author (each is 1–3 small meshes reusing the painterly grass shader family):
- **Reeds/cattails** — Swamp, Marsh, Wetlands, Lake shore
- **Dead trees/snags** — Swamp, Volcanic (scorched variant), Tundra (sparse)
- **Ice shards + snow drifts** — Snow, Frozen Basin, Tundra
- **Cacti/dry brush/bleached bones** — Desert/Barrens
- **Arcane crystals** (emissive) — Arcane Ground
- **Driftwood/shells/dune grass** — Coast
- **Heather/shrub clumps** — Hills, Tundra
- **Rubble/broken masonry** — Ruins

### S5. Per-terrain grass tinting — *cheapest win in this document*
The painterly grass mass tints are green everywhere. The shader already supports mass tints; expose them per recipe (same `props` block as S4) so Barrens gets dry straw-yellow blades, Frost Steppe gets blue-grey, Arcane gets violet-tipped, Tundra gets desaturated olive. One data plumb, enormous identity payoff — do this first inside S4, or even before it as a standalone.

### S6. Emissive + glow pipeline
Forward+ gives you real glow. Enable `glow` on the WorldEnvironment, add an `EMISSION` write to the lava layer of the splat shader (animated pulse via `TIME`), and make the arcane crystal props emissive. Volcanic without glowing lava will never land; this is what makes it read as *molten* instead of red-painted.

### S7. Ambient particle system (one emitter per map, recipe-driven)
A single `GPUParticles3D` node configured from a recipe `ambient` field. Presets: **embers+smoke** (Volcanic), **falling snow** (Snow, Frozen Basin), **drifting mist/fireflies** (Swamp, Marsh, Wetlands), **arcane motes** (Arcane), **heat-haze dust** (Desert), **pollen/seeds** (Grassland, Forest — subtle). Cheap on GPU, but remember the no-GPU laptop: gate behind a quality setting and keep counts low (≤200 particles).

### S8. Snow ground treatment
Frozen Basin currently reads as a flat pale-blue ice sheet — ice and snow are the same layer. Two options: (a) an 8th/9th splat slot for Snow distinct from Ice, or (b) shader-based top-down snow — blend a snow color onto any surface where `NORMAL.y > threshold` and the recipe enables it. Option (b) is better: it automatically frosts tile tops, rock props, and ruins without new textures, and it composes with every other layer.

### S9. Slope-based splatting
Blend stone/dirt onto steep faces via `NORMAL.y` in the splat shader. This was deferred "once geometry feels right" — geometry now feels right. It is the main fix for Mountain reading as grey-painted steps, and it improves Hills and Volcanic for free.

### S10. Road injection
The carve-lane road stamp from combat_environments §5 is still unbuilt. Road maps are literal grassland duplicates until it exists: a `carve_lane`-style feature that paints a dirt/stone strip tile path (needs either the Sand/dirt layer from S2 or stone), flattens height along the lane, and biases prop scatter away from the roadbed. Add roadside props (fence posts, milestone, cart wreck) via S4.

### S11. Cliff/rock face treatment for tall elevation steps
Mountain's remaining problem after S9: vertical hex skirts between big height steps still read as extruded columns. Options in ascending effort: darker striated rock texture on skirts (skirt flag already exists in the shader — `is_skirt`), noise-displaced skirt vertices, or authored cliff-face meshes snapped to tall edges. Start with the skirt texture; it may be enough.

### S12. Per-biome vista backdrop / sky
Currently the horizon is fog color only. A recipe-driven `ProceduralSkyMaterial` gradient (or a painted sky panorama later) plus optional distant silhouette cards (mountain range, treeline) behind the vista ring would finish the "not a floating board" work. Low priority — the vista ring already does the heavy lifting.

### S13. Ground decals
Forward+ supports decals. Crack decals (Volcanic, Desert), rune circles (Arcane), flagstone/rubble patches (Ruins), hoof-worn ruts (Road). Nice-to-have layer after everything above.

---

## Part 2 — Per-Map Punch List

Each item is tagged with its system dependency. "Asset" = pure art, no code.

### 1. Grassland (heathland) — *baseline, already good*
- Pond water gets the S1 shader (currently static blue).
- More flower mesh variety (Asset) — 2–3 new species so meadows don't repeat.
- Optional: pollen/seed particles (S7), very sparse.

### 2. Road — *currently a grassland clone*
- Road injection (S10) — the whole identity of this map.
- Roadside prop set: fence posts, milestone, cart (S4/Asset).
- Wheel-rut decals along the lane (S13).

### 3. Forest (verdant_woods)
- **Canopy meshes (S3) — the blocker.** Everything else is polish.
- Undergrowth: fern/broadleaf clump meshes in the grass scatter (S4/Asset).
- Fallen log prop for obstacle clusters (Asset).
- Denser treeline in the vista ring (data tweak once S3 lands).

### 4. Ruins (overgrown_ruins) — *"ok" today*
- Ruin prop set: broken column, wall segment, rubble pile, toppled statue (S4/Asset). This is what turns "ok" into a biome.
- Ivy/overgrowth variant of the grass tint pulling toward deep green (S5).
- Flagstone patch decals under the ruins (S13).

### 5. Mountain (highland_crags) — *you don't like it; these are the fixes*
- Slope-based splatting (S9) — steep faces become rock, tops stay grass/scree. Biggest single improvement.
- Skirt rock treatment (S11) so tall steps stop reading as extruded columns.
- Scree/boulder scatter variant with larger, sharper rock meshes (S4/Asset).
- Snow-capped high tiles via the S8 top-down snow above an elevation threshold — free drama.

### 6. Hills (rolling_hills) — *height now exists*
- Heather/shrub scatter on crests (S4/Asset).
- Exposed rock outcrops on hilltops — already have `rocky_outcrop`; tune counts up.
- Slope splat (S9) puts dirt on the steeper hillside faces.
- Subtle grass tint shift by elevation (lusher in basins) — stretch goal.

### 7. Swamp (wetlands)
- Murky water shader variant (S1: green tint, algae film, near-zero ripple).
- Reeds/cattails at water edges (S4/Asset).
- Dead snag trees (S3's snag variant, scattered standing in water).
- Ground mist particles (S7).
- Lily pad floating prop on still water (Asset, sits on the S1 plane).

### 8. Marsh (marsh_flats)
- Same S1/S4 dependencies as Swamp but *open and grassy* rather than treed: sedge tufts, standing-water sheen, no snags.
- Mudflat ground between water — wants the S2 sand/mud layer tinted brown.
- Low fog + mist particles (S7) — the misty atmosphere is already in the recipe; particles complete it.

### 9. Arcane Ground (arcane_meadow) — *reworked, needs its props*
- Emissive crystal formations (S4 + S6) — clusters along the arcane "vein" patches. This is the map's identity object.
- Violet-tipped grass tint (S5).
- Arcane mote particles (S7).
- Rune-circle decals on the arcane patches (S13).
- Replace the placeholder stone pillar landmark with an authored monolith mesh (Asset).

### 10. Volcanic (volcanic_scar)
- **Lava emission + animated pulse (S6) — the blocker.** Unlit red splat will never read as molten.
- Ember + smoke particles (S7).
- Scorched snag trees and ash-grey rock variant (S4/Asset).
- Crack decals radiating from lava bands (S13).
- Slope splat (S9) for the cone faces.
- Stretch: faint orange point lights over large lava pools (Forward+ handles many lights well).

### 11. Water (open water / coastal_shallows recipe)
- S1 water shader with real waves + shore foam.
- Vista ring defaults to water outward (S1 item 6) so the sea is endless.
- Sand layer (S2) for the shallows-to-land gradient.

### 12. Coast
- Sand layer (S2) — beach gradient from water → wet sand → dry sand → grass. The defining feature; impossible today.
- Foam line at the surf edge (S1 item 3).
- Driftwood/shell/dune-grass scatter (S4/Asset).
- Sea-side vista = water (S1 item 6).

### 13. Lake (lakeshore)
- Clear-blue S1 water with visible depth tint — lakes should look *deep* in the middle.
- Shore reeds (S4, shared with Swamp).
- Lily pads near shore (shared with Swamp).
- Optional landmark: dock or beached rowboat prop (Asset).

### 14. Desert (sunbaked_barrens)
- **Sand layer (S2) — the blocker.** Currently brown stone standing in for sand.
- Dry straw-yellow grass tint, sparse density (S5 + recipe tweak).
- Cacti/dry brush/bleached bones scatter (S4/Asset).
- Cracked-earth decals (S13).
- Heat-shimmer dust particles (S7).

### 15. Tundra (frost_steppe)
- Blue-grey desaturated grass tint (S5) — cheapest fix, do first.
- Top-down snow at low strength (S8) — patchy frost rather than full cover.
- Sparse hardy shrub + lichen-covered rock scatter (S4/Asset).
- Thin drifting-snow particles (S7).

### 16. Snow (frozen_basin) — *currently a flat pale-blue sheet*
- Snow distinct from ice (S8) — snow-covered ground with the frozen ponds reading as *ice within snow*, not one continuous sheet.
- Cracked-ice look on the frozen ponds: a static variant of S1 with a crack normal texture and high specular, no ripple.
- Snow drift + ice shard scatter (S4/Asset); frost the dark obstacle slabs via S8 top-down snow.
- Falling snow particles (S7).
- Snow-tuft grass variant, very sparse (S5).

---

## Suggested Build Order

**Tier 1 — unlocks the most maps per unit of work:**
1. **S5 grass tinting** (days, not weeks — instant identity for Tundra/Desert/Arcane/Snow)
2. **S1 water shader** (fixes 7 maps at once; do items 1–3 first, flow + vista continuation after)
3. **S2 Sand layer** (unblocks Desert and Coast entirely)
4. **S3 canopy meshes** (unblocks Forest; system already waiting)

**Tier 2 — identity props and light:**
5. **S4 recipe-driven prop palettes** (the framework, then author sets biome by biome — order by which maps you'll show first)
6. **S6 emissive/glow** (unblocks Volcanic, powers Arcane crystals)
7. **S8 snow treatment** (fixes Snow/Tundra/Mountain caps)

**Tier 3 — terrain finish:**
8. **S9 slope splatting** + **S11 skirt treatment** (the Mountain fixes)
9. **S10 road injection**
10. **S7 particles** (quality-gated for the laptop)

**Tier 4 — polish:**
11. **S13 decals**, **S12 sky/backdrops**

Everything in Tiers 1–2 is either data plumbing into systems that already exist (S4, S5), a self-contained new shader (S1), or one well-understood code change (S2). Nothing requires touching the scatter/LOD/vista architecture built this week — it was designed to be fed exactly this kind of content.

---

## Standing Reminders (from this week's sessions)

- **Opaque rule:** every new scatter/prop shader stays fully opaque with dither-discard fades. The S1 water plane is the sanctioned exception (single mesh, no MultiMesh sort hazard).
- **CustomAabb:** any new MultiMesh scatter (reeds, crystals, cacti) needs the explicit CustomAabb pattern or fields will pop on camera turns.
- **Forward+ atmosphere:** FrozenBasin/VolcanicScar/OvergrownRuins hardcoded themes in Themes.cs still carry Compatibility-era values — retune alongside their art passes.
- **Particles and glow are quality-gated** — the no-GPU laptop is the floor spec.
- **Nothing from this week is git-committed yet** — commit the existing work before starting the art pass so you have a clean baseline.
