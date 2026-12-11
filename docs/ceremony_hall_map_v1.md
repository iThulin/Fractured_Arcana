# The Ceremony Hall map (as built)

**Status, 2026-10-26:**
- Pass 3 (the board laid into the floor as dressed stone, a ceiling, bronze bowls, a clearer sphere) was built, played and committed by the user as `f3788cf` on `main`.
- **Pass 4, "the turn",** is written to the PC (`D:\Development\Fractured Arcana`) on top of `f3788cf`, uncommitted. Build: pending. It makes the floor perfectly flat, turns the trial and the practicals to face the dais, opens the east doors for the Sundering, and has scripted fights skip the opening-hand sculpt and deployment.

**Why it exists:** the 2026-10-25 playtest put the prologue's fights on a coast map with broken water. That was a bug (section 5, item 1). The user asked for a set built for these fights: a feast hall around a narrow duel floor, so the prologue's teaching stays focused and the player can see the battle and the room around it. After the first look, the user asked for it to be "less directly hogwarts main hall" and "more towards a unique look".

**User rulings:**
1. Built in code, with swappable models.
2. The floor is 5 hexes wide.
3. The hall is empty of figures for now.
4. Not Hogwarts: make the look unique.
5. After seeing the second look: "the stone texture and raised platform feels off for the room", otherwise "a pretty decent stand in building" (2026-10-26).
6. After playing pass 3 (2026-10-26):
   - "the dueling ground should be turned 180 degrees, so the player is facing the archmagi rather than the door, this will help with the surprise element of the invasion happening behind you"
   - "it should just be perfectly flat with no height variation"
   - "the mulligan and deployment selection options should either be worked into the tutorial, or disabled during the tutorial"

## 1. The idea

Canon already says what this hall is, and it is not a dining hall:

- **Whose it was** (canon sheet 3.6, ruled R24): "The seat of the university began as the Fast's house of the sphere: the cathedral built to keep the Six Refusals in the magisphere." Wenna took the conferral, and "the hall came with it".
- **The Fast is lean.** Its clergy wear undyed cloth, its altars are bowls turned upside down, and it shutters its windows at dusk.
- **The feast is in the Refectory**, with its twenty-seven place settings. In the hall, the families sit "in their rows".

So the second look builds an austere house of the sphere, refitted by the Academy as an examination theater:

- limewashed walls on plain hexagonal piers
- round-headed windows with timber shutters
- stone tiers of benches facing the floor
- a stepped hexagonal dais with the sphere at its heart, ringed by six turned bowls

Nothing in it is Hogwarts: no long tables, no high table, no floating candles, no house banners, no pointed windows. Color is kept for the sphere's six lights and their six bowls.

## 2. What the player gets

All ten prologue fights use this hall: the trial duel, the eight practicals, and the Sundering.

| Fight | Recipe | The candidate starts | Facing |
|---|---|---|---|
| `prologue_trial`, and the Arcanist, Chronomancer, Enchanter, Necromancer, Druid, Tinker and Adept practicals | `ceremony_hall` | east, at 75% of the board | west: the dais and the archmagi |
| `prologue_practical_elementalist` | `ceremony_hall_frost`: the same hall, plus a radius-1 frost patch at the enemy anchor | east, at 75% | west |
| `prologue_sundering` | `ceremony_hall_sundering`: the same hall with the east doors open (pass 4) | west, at 25%, by the lectern | east: the open doors |

### Layout

Meters. The board is the 13 x 5 rectangle. X runs west to east; Z runs south to north.

- **The examination floor:**
  - The board is 30.9 x 15.2 (padded bounds). Every tile is at height step 0 with a flat top (`"flat": true`, pass 4). Pass 3's board still had the field's default hills (section 5, bug 6).
  - It is laid into the hall floor: the hall floor sits 4 cm under the tile tops (pass 3; before that, 0.6 under, a stage).
  - The tiles are dressed floor stone: pale warm tones (0.70, 0.67, 0.61) to (0.78, 0.73, 0.64), barely mottled, near-flat normals. The joints, the hex grid lines and the 4 cm of tile edge, are (0.30, 0.28, 0.25).
  - It sits in a slate panel that shows round it as a 0.6 frame and in the notches of its hex edge, with a brass line outside.
  - There is no tile-top noise and no grass, flower, rock or canopy scatter.
  - The fighters start six hexes apart, at 25% and 75% of the board's length. In the trial and the practicals the candidate takes the east end and faces the dais, with the doors behind; in the Sundering the candidate takes the west end, in front of the lectern, and faces the doors (D20, D21).
- **The families' rows**, down both sides:
  - a 1.2 aisle
  - four stone tiers, each 0.9 deep with a 0.4 rise, with timber benches (seat at 0.42) at the back of each tier. The benches stand in three blocks per side with two 1.2 aisles between.
  - a 1.8 walk along the wall, one step above the top tier
  - four iron lamp-stands per side along the walk (at its ends and at each aisle), each with a warm omni light
- **The hall:** 54.8 long by 28.4 wide, with walls 18 high. The background is a deep slate color, (0.06, 0.062, 0.07).
- **The ceiling** (pass 3): limewashed boards on the wall tops, with a dark tie beam over each pair of piers and two long beams.
  - It hides while the camera is within 1.5 m of it or above, so from overhead the hall stays open.
  - It casts no shadows.
- **The long walls:**
  - limewash, with eight round-headed windows each (2.2 wide, 8 upright plus the round head, sill at floor + 4.5)
  - an iron upright and cross bar in each window, and a timber shutter either side
  - a hexagonal pier between each pair of windows, flat face to the hall
- **The south wall:**
  - Its shutters stand open into the hall at 110 degrees.
  - A shaft of daylight falls from each window at 65 degrees and lands on the walk or the tiers, 3.4 to 4.0 m from the wall. The board's edge is 6.6 m out.
  - The side door is under the window nearest the dais, west of the tiers.
- **The north wall:**
  - Its shutters are folded back at 172 degrees.
  - The gallery runs along it: a timber deck at floor + 7.0 over the walk, on stone brackets at the five piers above the tiers (25.7 long), with a parapet, rail, posts and two benches. It is empty.
- **The west end**, from the floor outward:
  - the lectern, 1.0 out, with the Register open on its slope. Its slope faces east, because the Provost reads standing east of it, facing the dais.
  - the candidate's mark, 2.0 out: a brass ring set in slate
  - the dais, whose lowest step is 2.8 out. It is a stepped hexagon, with corners north and south and flat faces east and west: two 0.4 steps, each ring 0.6 wider, and a top 1.2 above the floor with a 6.6 corner radius.
  - two unlit lamp-stands at the dais's foot
- **On the dais:**
  - The magisphere sits at the center: a hexagonal pedestal, a round cradle lip (1.0 to 1.3 above the dais), and the glass (radius 1.45, center 2.5 up) with the six lights turning inside. Pass 3 gave the glass more body, a cool glow and a rim, and made the lights larger, so the sphere reads against the pale room.
  - **Six turned bowls**, 5.6 from the center toward the six corners. Each is an old bronze bowl (pass 3; it was pale stone and read as a large white egg), 1.0 across and turned down on a low hexagonal plinth. Each is ringed at its foot in its school's border color, which is the color of its light in the glass. From the north corner round by east: Elementalist, Arcanist, Chronomancer, Enchanter, Tinker, Necromancer.
  - **Seven chairs** in a ring, backs to the sphere, 24 degrees apart, facing out and centered on the hall.
    - The honored chair faces the hall at 1.9 from the center. That makes it the nearest the sphere, with 16 cm between its back and the cradle lip (chronicle angle 1: "one hand resting behind them on the cradle").
    - The other six sit at 3.0.
    - The Astrologer's chair is the north end.
  - An undyed linen runner runs from the honored chair to the dais's east edge.
  - One omni light hangs over the dais.
- **The west wall:** one great round-headed window behind the sphere (6 wide, sill at floor + 3.0, two uprights). Its shaft falls at 35 degrees across the dais onto the cradle.
- **The east end:**
  - 6.5 of floor past the board, then the east doors: two plain leaves, 8 high, strapped in iron, in a stone frame.
  - For the Sundering (`doors_open`, pass 4) each leaf stands swung back into the hall against the frame, 2.55 deep, and the 5.2 x 8 doorway is a panel of daylight. There is no exterior behind it; the doors reach 2.6 into the hall and stop 3.9 short of the board.
  - Above the doors is a hexagonal oculus, 5.8 corner to corner, barred corner to corner by three stone bars. Its shaft falls steeply (72 degrees) onto the floor in front of the doors.
  - A round-headed window stands to each side.
- **The shafts** are additive light sheets, two crossed sheets per window, fading out at their long edges (alpha 0.11 from pass 3). A check of all 20 sheets found none passing over the board.

## 3. Files

| File | Pass 4 change | Blob on the PC after pass 4 | In `f3788cf` |
|---|---|---|---|
| `Scripts/Systems/Combat/Terrain/HallSet.cs` | `DoorsOpen` | `22279716c830b5cd5a4f6d6fcaedbb0ef98d4689` | `f29771653fad917255fff40c9332236323ab6b18` |
| `Scripts/Systems/Combat/Terrain/HexGridManager.Interior.cs` | passes `DoorsOpen` to the set | `c78c2c72fc9ff33b4123e44f0ac7c669247c5024` | `cbc25d3db57ba1aef9fda295f016eca6874333a4` |
| `Scripts/Systems/Combat/Terrain/HexGridManager.Recipes.cs` | applies `flat` | `0a2c84703bb67cc84e3ed5f979e5257570ca9f01` | `9052f90a9636451479079718710a854982f6eb93` |
| `Scripts/Systems/Combat/Terrain/HexGridManager.Spawns.cs` | the spawn halves follow the anchors | `8c3667268944f8a218972ca307e212d10931cec7` | `0eaf0d27c31a174567698046e979deddd042f3f8` |
| `Scripts/Systems/Combat/Terrain/MapRecipe.cs` | `flat`, `doors_open` | `5be512829cb7e139c2c2e356b610108daaa541e1` | `04a1a2976437ba88ab7a0392f08f2d3624833a49` |
| `Scripts/Systems/Combat/Core/CombatManager.cs` | sculpt gate; deployment timer | `3d88a3d0a7268d8607e6e7c2bf370481e36d8426` | `6b8ae570fef7df9b752f59d69d54b9780cbe1696` |
| `Scripts/Systems/Combat/Core/CombatManager.Scripted.cs` | `AutoConfirmScriptedDeployment` | `d7779139e82f4e115f2830a111abf5f7ef1ffc3a` | `59cae45775f88c47c190d78a51cb6f35532aa087` |
| `Scripts/Systems/Combat/Terrain/HexGridManager.cs` | none | `0e210f9ca3795d6978a1c7f11c6246e20f405294` | same |
| `Data/Maps/bf_ceremony_hall.json` | `flat`; anchors 0.75 / 0.25 | `a05d430544b0c46e15880502ffc9e0a6deeaabf6` | `2145a5eccf143794b2762ea85847965c8764c970` |
| `Data/Maps/bf_ceremony_hall_frost.json` | `flat`; anchors 0.75 / 0.25 | `c4979408ca18a8aec09483c235d071a4fa6a2301` | `804354ca01899abc3339e6c4642bcda6e730777c` |
| `Data/Maps/bf_ceremony_hall_sundering.json` | new | `0b08b4feeed2e893f7e3d52a81aa3d68c166c7af` | none |
| `Data/Encounters/prologue_fights.json` | the Sundering's recipe | `d99d6086a9db0607de7d69654480833a5b8947e3` | `fd7cd5df445cd79402775cf9f17a774d998408fd` |
| `Data/Encounters/prologue.json` | the Register line (D25) | `b9af04e36992b0e57f8d299d70dd3612054b173c` | `e881a718a83e2f6f7f7d6791351c99c3ce25355a` |

Base: `f3788cf` ("[feat] Reworked prologue dueling hall"). Before the write, every changed file on the PC matched its `f3788cf` blob byte for byte, and each write had a modification-time guard; afterwards all twelve matched by hash.

## 4. How it works

### Recipe

`MapRecipe` gains two blocks and one key.

`"base_terrain": {"flat": true}` (pass 4) puts every tile at height step 0. `max_height_step` and `min_height_step` cannot say flat, because their 0 means "use the field's default", -2 to 3. `flat` wins over both, and `WithSkin` carries it.

`"interior"` parses into `InteriorSpec`. Its keys:

| Key | What it does |
|---|---|
| `set` | The set id. `ceremony_hall` builds `HallSet`. An unknown id still turns the outdoor world off and warns. |
| `background` | The background color. |
| `tile_relief` | Caps every terrain's tile-top noise. |
| `board_rise` | How far the tile tops stand above the set's floor; negative means a full-skirt stage. |
| `floor_cool`, `floor_warm`, `floor_joint` | The dressed floor's tones and joints. |
| `doors_open` | The set's great doors stand open (pass 4; the Sundering). |

`"anchors": {"player", "enemy"}` applies only where no deployments block exists:

- 0 is the board's west end and 1 its east end.
- The defaults, 0.12 and 0.88, are the old behavior.
- Either side may take either end (pass 4). Each side draws its spawn tiles from the half of the board its anchor stands in. Before, the player always drew from the west half, so a recipe with the player east collapsed both zones onto the center column (section 5, bug 7).
- `WithSkin` carries both blocks.

The hall recipes have no deployments block on purpose: a deployment axis would place the anchors along a hex direction, 30 degrees off the strip.

The hall's atmosphere is now cool daylight:

- sun (1.0, 0.95, 0.86) at 0.75
- ambient (0.60, 0.61, 0.64) at 0.72
- fog (0.06, 0.062, 0.07) at 0.004

### Generation

`HexGridManager.Interior.cs` hooks five steps into `GenerateMap`:

1. **`PrepareInteriorGeneration`**, after `ResolveRecipe`:
   - It hands back the scene's splat template if an interior copy is in use, before anything in the generation writes to it. `DigWaterBasins` writes its waterline there.
   - For an interior, it caps the eight per-terrain `*NoiseAmp` exports at `tile_relief`, then restores them on the next outdoor map. These exports are what `HexMeshBuilder` reads; stone's own is 0.52.
2. **`ApplyInteriorGroundStyle`**, after `DigWaterBasins` and before the sand style:
   - With floor tones, it paints the tiles on a `Duplicate()` of the splat template: stone_strength 1, the two tones, mottle 0.05, no strata, no elevation lightening, normal_strength 0.12, and the joint color on the grid lines and skirts.
   - `Assets/Materials/terrain_splat.tres` is a shared resource, and it is never written to.
3. **`PrepareInteriorEnvironment`**, before the atmosphere: the scene gets its own `Duplicate()` of the environment. `Combat_Environment.tres` is shared with the campus viewport.
4. **`ApplyInteriorBackground`**, after the lens: `BGMode.Color` with the recipe's background.
5. **`BuildInteriorSet`**, after `RecomputeGridBounds`:
   - It frees any previous set and builds `HallSet` from the grid bounds.
   - The set's floor is the lowest tile top less `board_rise`, or `_lastWorldFloor` without one.

While an interior is active, `GenerateMap` also builds no vista rings, no far field and no ground scatter.

### The set

`HallSet` is a `Node3D` and sets `TopLevel`, so it works in world coordinates.

**Batching.** Every piece is a box, a cylinder, a hexagonal prism, a sphere, a dome or a light sheet. Pieces are batched into one `MultiMeshInstance3D` per (wall group, primitive, paint, shadow), with each instance's color.

**The hexagonal prism** is built with `SurfaceTool`, with flat normals and Godot's clockwise front faces. A six-sided `CylinderMesh` would shade its faces as if round. The dome is a `SphereMesh` hemisphere.

**Paints:**

- **Stone, limewash and wood** use the painterly prism shader (mode 0, Land). The limewash's grain is lowest, so the 18 m walls do not streak.
- **Glow** (window light, lanterns, the bowls' rings, the six lights) is unshaded vertex color.
- **A shaft** is unshaded, additive and double-sided. A 1D gradient fades it out at its long edges.
- **The sphere** is transparent glass.

**Shadows.** The walls, piers, gallery, shutters and ceiling cast none, so the sun still lights the board. The tiers, benches, dais, bowls, chairs, lectern and lamp-stands cast them.

**Lights:** nine omni lights, none with shadows: eight on the walks and one over the dais.

### Cutaway

The hall has four wall groups. Each holds that wall's windows, shutters, piers and shafts; the north group also holds the gallery.

- Each group hides while the camera is within 0.5 of the wall's inner face, or anywhere past it.
- The ceiling hides while the camera is within 1.5 of it, or above.
- The tiers and the dais are never hidden.

### Swappable models

A model placed at `res://Assets/Hall/<piece>.tscn`, `.glb` or `.gltf` replaces that piece's code version. Each piece is looked up once per run; `HallSet.PieceGuide` lists sizes and origins.

| Piece | Size and origin |
|---|---|
| `bench_segment` | 3.6 long x 0.36 deep, seat at 0.42. Stretched along X to fit. |
| `chair`, `chair_honored`, `chair_astrologer` | Seat at 0.5, facing +X. Set in the ring. |
| `lectern` | Reading slope toward +X. |
| `magisphere` | Origin at the pedestal base. |
| `turned_bowl` | About 1.2 across and 0.75 tall. The colored ring is always added by code. |
| `lamp_stand` | Lantern near 2.5. The light is added by code. |

### Log lines

`[Hall] The Ceremony Hall: 54.8 x 28.4 m around a 30.9 x 15.2 m examination floor, floor at -0.04.`

In a scripted fight, after deployment starts: `[Scripted] Deployment confirmed: the party stands where the story puts it.`

## 5. Bugs found and fixed

1. **The wrong map (high confidence).** `CombatManager` only resolved a recipe when the encounter had a source terrain. The prologue's fights name their map but have no overworld terrain, so they fell through to the grid's inspector defaults: 25 x 25, theme 10, which is the lake map the playtest saw. Now a named recipe alone is enough.
2. **Unscripted joiners (high confidence).** Scripted fights still rolled the pressure add-ons ("stragglers" is 2 of 8 in the skirmish pool), which could join the duel or a practical. They also rolled an objective when they had none. Both are now gated on `!ScriptedFight`.
3. **The objective banner** read "...three rounds.: round 1 / 3". The ten descriptions are now short labels: "Stand against the Examiner", "Break the <apparatus>" (eight of them), and "Protect the Provost".
4. **The start distance.** On a 13-hex strip the default anchors put the fighters 10 hexes apart. Moved to six apart.
5. **Tile relief did nothing (high confidence; found in pass 3).**
   - The first build capped `TerrainNoiseAmplitude`, but nothing in the repo reads that export: it is dead. `HexMeshBuilder` reads the per-terrain `*NoiseAmp` exports instead.
   - Stone's is 0.52, which made the rocky board the 2026-10-26 screenshots show.
   - Pass 3 caps the per-terrain amplitudes. `TerrainNoiseAmplitude` is left in place as a cleanup item.
6. **The flat recipe had hills (high confidence; found in pass 4).** The hall recipes wrote `max_height_step` 0 and `min_height_step` 0 to mean flat, but `BuildFieldFromRecipe` reads 0 as "keep the default", so the board got the field's -2 to 3 steps. The prologue script's own recipe note ("height steps 0") had the same mistake. Fixed with the `flat` key.
7. **Swapped anchors broke the spawn plan (high confidence; caught before it shipped).** `GetSideCandidates` kept the player to the west half and the enemy to the east half whatever the anchors said. A simulation of the legacy plan on the 13 x 5 board, with the anchors swapped and the old filter, put both anchors on the same center tile, (6, -2), with only four candidates each. With the filter following the anchors, the turned plan is the mirror of pass 3: the player's zone at columns 9 and 10, the enemy's at 3 and 4, six apart. Every other recipe keeps the player west, so nothing else changes. The emergency fallback in `FindSpawnAnchor` follows the anchors too.

## 6. Decisions made in the build, with reasons

| # | Decision | Why |
|---|---|---|
| D1 | The board is framed in slate and brass. It stood 0.6 above the hall floor until pass 3 laid it in (D16). | The frame sets the floor apart from the room. |
| D2 | A dark background, and no roof over the set; pass 3 adds a ceiling seen only from below (D18). | The tactical camera looks down, so anything over the hall must lift away. |
| D3 | Walls, piers, the gallery and shutters cast no shadows. | 18 m walls would leave the board in shade for much of the sun's arc. |
| D4 | The environment is a copy. | `Combat_Environment.tres` is shared with the campus viewport. |
| D5 | The six colors are the six schools of the Seal: Elementalist, Arcanist, Chronomancer, Enchanter, Tinker, Necromancer. | Canon: the six fragments (progression A7). The Druids gave themselves and have no fragment. |
| D6 | The house-of-the-sphere look: limewash, hexagonal piers, round-headed shuttered windows, slate, dark timber, undyed linen. | Canon R24, and the Fast's leanness (canon sheet 3.6), in place of the first look's Hogwarts vocabulary. |
| D7 | Tiers of benches instead of long tables. | Canon: families sit "in their rows"; the feast is in the Refectory. Every seat faces the floor, which serves the user's goal of a focused arena. |
| D8 | The dais is a stepped hexagon with the sphere at its center. | The sixfold Seal, and the hex board. |
| D9 | Six turned bowls toward the dais's corners, one per school, ringed in its color. | The form is canon (every altar of the Fast is a bowl turned down), and so are the Six Houses, each keeping one refusal. **Placing them around the sphere, and the school order, are invented.** |
| D10 | Seven chairs in a ring, backs to the sphere. The honored chair at 1.9 faces the hall; the others are at 3.0; the Astrologer's is the north end. | Canon: six archmagi plus Kassian's empty chair, with Wenna at the lectern (ruled T9-7); "with their backs to the sphere"; the honored chair "nearest the sphere". The Astrologer's position is not in canon. |
| D11 | The cradle lip stands 1.0 to 1.3 above the dais. | Chronicle angle 1: a hand resting behind on the cradle. |
| D12 | The lectern faces east, with the candidate's mark between it and the dais. | Chronicle III: "the place in front of it, between the lectern and the dais". The spell runs from the dais past the candidate to the Provost. **The brass mark itself is invented.** |
| D13 | Light shafts only where they land off the floor: the south windows onto the tiers, the west window onto the dais, the oculus in front of the doors. | "The dust in the window light" (prologue P3), without washing out the board the player reads. |
| D14 | The gallery is on the north wall over the walk; the side door is on the south wall, west of the tiers. | Canon: "Korro watches from the gallery"; the Witness "leaves by the side door". |
| D15 | Copy: the trial opener's first-look line ("The long tables down both sides of the hall are laid for the families.") became "Benches stand in rows for the families." | The script's original line was "Chairs stand in rows for the families." The rows are benches now. `docs/prologue_script_v1.md` P1 still has "Chairs"; the copy pass should carry "Benches" over. |
| D16 | The board is laid into the floor: tiles 4 cm proud, in a slate panel. | User, 2026-10-26: the raised platform felt off. Four cm keeps the floor clear of the tile tops in the depth buffer, and shows a thin joint at the edge. |
| D17 | The tiles are dressed pale stone, painted on a copy of the splat template, with flat tops. | User, 2026-10-26: the rocky stone felt off. The copy keeps the grid lines, highlights and imbuement field working, and leaves the shared material untouched. |
| D18 | A ceiling that shows only from below. | The second look had a black void above the walls. A ceiling seen from overhead would hide the board, so it lifts away above 16.5 m. |
| D19 | The turned bowls are bronze and smaller; the sphere's glass is stronger and its lights larger. | In the screenshots the stone bowls read as large white eggs, and the glass was invisible against the pale room. |
| D20 | The trial and the practicals start the candidate at the east end, facing the dais (anchors 0.75 / 0.25). The camera faces from the player's zone to the enemy's, so it looks west at the Examiner or the apparatus, with the archmagi and the sphere behind them. | User ruling 6. The doors stay behind the candidate all morning. |
| D21 | The Sundering keeps the old facing: the candidate at the west end in front of the lectern, the camera on the open east doors. | The copy puts the candidate between the dais and the lectern ("You are standing in front of her") and the Keepers at the east doors. The camera always faces the enemy's zone, and the waves arrive in it, so facing the dais would bring the Keepers in from the dais end. The surprise lands in the text, with the doors behind you; the fight opens on what came through them. Reversing it is one line in `bf_ceremony_hall_sundering.json`, but the Keepers would then come from the dais. |
| D22 | `flat` is a new key, not a change to what 0 means. | Changing 0 would flatten every recipe that leaves the height steps unset. |
| D23 | Scripted fights skip the opening-hand sculpt. | User ruling 6 ("disabled during the tutorial"). The practicals' opening hands are authored (`innate`): a mulligan could bottom the very cards the lesson needs. |
| D24 | Scripted fights confirm deployment themselves, 0.25 s after it starts, through the same `EndDeploymentPhase` the button calls. | User ruling 6. A deferred call would run before `InitializeUnitDecks` (the old skip-deployment "one turn delay"); a timer runs after it. Pressing Enter first is harmless. Teaching deployment instead can come with the tutorial work. |
| D25 | Copy: "Behind you, the Register writes your answer" became "On the lectern, the Register writes your answer" (two panels). | After the turn the lectern is in front of the candidate. `docs/prologue_script_v1.md` P1 still has "Behind you"; the copy pass should carry it over. |

## 7. Found for the copy pass

**F1. Commencement names the traitor twice (high confidence).**

The text lists all six seated archmagi in their order, then says "{traitor_full} has the honored chair this year, nearest the sphere." The traitor pool is aurel, joren, namer, conductor and engineer, all of whom are in that list. So whoever the traitor is sits both in their own place and in the honored chair.

The fix is a `{dais_order}` line keyed on the traitor, which leaves them out of the list, as the finale already does per archmage (`{dais_<id>}`). It needs one more PrologueDirector token and five variant lines.

## 8. Rulings needed

| # | Question | Default if "go ahead" |
|---|---|---|
| H1 | F1: fix the Commencement double-naming with a `{dais_order}` token? | Yes, in the prologue copy pass. |
| H2 | Where does the Astrologer's chair stand? | The north end of the ring. |
| H3 | The roof. | Built in pass 3 as a ceiling seen only from below. |
| H4 | When do figures go in (the Examiner, the Provost, the archmagi, the families, the class along the wall)? | Later, with the finale's hall work. |
| H5 | Should the finale reuse this set (the Provost's Door behind the dais, the east doors open on the roofless running-world hall)? | Yes, in a later slice. |
| H6 | Keep the six turned bowls around the sphere, and their school order? | Keep, as built. |
| H7 | Pale limewash, or darker stone if the board reads poorly against it? | Limewash; tune from screenshots. |
| H8 | Open the east doors for the Sundering? | **Done in pass 4** (`ceremony_hall_sundering`). |
| H9 | Floor tone: dressed limestone as built, or another stone (marble, slate checker) or timber? | Limestone; the tones are recipe data. |
| H10 | The Sundering's facing (D21): toward the open doors as built, or the dais? | The doors. |
