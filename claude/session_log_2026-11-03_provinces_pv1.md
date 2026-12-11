# Session log 2026-11-03: provinces spec and slice PV1

Follows claude/session_log_2026-11-03_resolve_from_camp.md (the castle-role review, rulings X1 to X7, M1, Z1, T1, and the province proposal in its section 7).

## 1. Asked

Magos accepted the province proposal at 14:24 and committed the in-progress files: "This is much closer to what i was originally planning, and i think it is the correct direction to move... ready to start this rework." Rulings:

- **P1** about 6 provinces per kingdom (settlement-seeded, bounded by rivers and ridges).
- **P2** influence of 60 or more holds a province without sovereignty; a won Seize gives sovereignty and turns the kingdom hostile.
- **P3** fronts per province; a kingdom falls with its seat province.
- **P4** the castle moves province to province, animated, "and there might be some overworld spell casting that allows for more complicated manuevers for a castle".
- **P5** troops and about six lines now, more in the DLC.
- **P6** troops in battle by deploy and order cards plus their own intents, in sieges, assaults and fronts only.
- **P7** "Province".

## 2. Done

- **Spec:** docs/provinces_v1.md. The case against comes first, then the thesis, the rulings, the data and the generation (as built), legacy worlds, PV1's gate, and proposals for PV2 to PV8: influence and holding, fronts per province, the Bastion with ten maneuver spells mapped from the existing book, small places, the Keeper, troops (six lines), and the Standing Orders thaw. It closes with a table of what provinces replace, the build order with gates, and open rulings PR1 to PR9.
- **Slice PV1:** provinces as data. They are built at generation and for legacy worlds, drawn on the Political lens, named on the place card, reported and asserted from the guild panel. No gameplay change.

## 3. Decisions

- **D230 Storage.** `WorldData.Provinces` (List<Province>) plus `WorldData.ProvinceMap` (byte[], one byte per tile, 255 = no province), with `HasProvinces()`, `ProvinceIndexAt()` and `ProvinceAt()` as methods so the serializer skips them. The map is about 20 KB of base64, against about 270 KB for an int field on every tile. The list is frozen once built. Save data outside WorldData names a province by Id.
- **D231 Partition.** Each kingdom's land is grown by a multi-source cost flood: `1 + 12 x max(0, elevation - 0.50)`, plus 8 across a river (territories use 5). Seeds come in this order: the seat, cities, then towns (7 hexes apart); then seedless pieces of land of at least the minimum size; then the farthest tile. The target is `clamp(round(6 x land / mean kingdom land), 3, 9)`.
- **D232 Relax.** Seeds on no settlement move to the middle of their province's land and the kingdom floods again, for two rounds. Added after a stand-in world showed farthest-tile seeds sitting on peninsula tips.
- **D233 Balance.** A province over `max(2 x minimum, 2.2 x mean)` is cut along its long axis, with seeds half a standard deviation either side of its middle settling for four rounds; a cut is refused if either half falls under the minimum. A province under `max(20, 0.35 x mean)` folds into the same-kingdom neighbour it shares the most border with. Isolated provinces and small islands join the nearest province of their kingdom, and the capital province is never folded away. Then a second split pass. This replaced a farthest-tile cut that left a 500-tile province whole on a stand-in world.
- **D234 Unowned land.** ExpeditionManager can open water into marsh, which leaves land with an empty KingdomId. At the build, such land joins the kingdom of the nearest owned land (a breadth-first walk from all owned tiles). Land opened after the build has no province until PV2. Validate allows both cases.
- **D235 Description.** The seat is the seat city, else the chief settlement on the province's main land, else the middle tile. The character is Lowland unless that is under half, else the most common other ground. Neighbours include provinces across kingdom lines. Tones are greedy, four per kingdom. Placeholder names: "Crownland" for the capital, otherwise compass point plus ground word ("North Weald"), with Far, Outer or a number for repeats. Ids are `province:<kingdom>:<n>`.
- **D236 Wiring.** WorldGenerator step 5i (no RNG). The legacy build runs in CycleInitializer.EnsureCycleWorld and saves at once. Political lens shading: province tone, plus one-sided border darkening of 30% inside a kingdom. The place card shows the province name. The guild panel gets the Province Report button, and Assert Round-Trips now includes ProvinceSaveAssert.

Next free decision number: **D237**.

## 4. Files

Applied by `Claude outputs/provinces_pv1/apply_provinces_pv1.py`, which checks blobs, requires each anchor exactly once, writes nothing unless every edit succeeds, and refuses a second run. It was dry-run and then run on the Mac checkout; every written blob verified and the second run refused.

| File | Blob | Change |
|---|---|---|
| Scripts/Systems/Overworld/WorldGen/Province.cs | new 364870b | Province, ProvinceCharacter |
| Scripts/Systems/Overworld/WorldGen/ProvinceBuilder.cs | new 04d3cb5 | Build, EnsureBuilt, Validate, Report |
| Scripts/Systems/Verification/ProvinceSaveAssert.cs | new 52e7308 | Eight assertion groups |
| Scripts/Systems/Overworld/WorldGen/WorldData.cs | 7537704 to 6f2bc2e | Fields and province lookups (+45 -1) |
| Scripts/Systems/Overworld/WorldGen/WorldGenerator.cs | 20f7381 to 4de0205 | Step 5i (+5) |
| Scripts/Systems/Campaign/CycleInitializer.cs | d091744 to e673bf4 | Legacy build, saved at once (+12) |
| Scripts/Systems/Strategic/WorldAtlas3D.cs | 9168e39 to f053a59 | Political lens province shading (+42) |
| Scripts/Systems/Strategic/StrategicView.cs | b333776 to 7c8fc36 | Place card names the province (+4) |
| Scripts/Systems/Campus/CampusGuildPanel.cs | cd8b7c9 to 08e21c8 | ProvinceSaveAssert; Province Report button (+6) |

Also in `Claude outputs/provinces_pv1/`:

- `province_port.py`: the Python mirror of ProvinceBuilder.
- `run_on_save.py`: runs the mirror on a save's JSON, prints the report's numbers and can draw the map. It reads the save and never writes it.

Godot will add .uid files for the three new scripts on its next import. Commit them with the scripts.

## 5. Verification

No .NET SDK and no route to nuget, dot.net or apt from either shell, so nothing compiled here.

- **Python mirror:** a line-for-line port of ProvinceBuilder with the same steps, tie-breaks and constants.
  - The assert's scratch world (48 x 32; two kingdoms, a ridge, a river, a lake, a 9-tile island and a 56-tile island) passes every rule.
  - Each kingdom gets 6 provinces. The 9-tile island joins a west province that also holds mainland. The 56-tile island becomes a province of its own. The lake is in no province.
  - The river is a province border on 57 of its 63 edges. With the river weight set to 0 it holds on only 12, so the assert's three-quarters threshold tells a working river cost from a broken one.
  - The town in the woods heads a Woodland province. Two builds give an identical map.
  - Opened land: marsh opened before the build joins an east province and the rest of the map is unchanged; marsh opened after the build is in no province, and every rule still holds.
- **Stand-in worlds:** nine full-size worlds (158 x 96, 25% to 60% land, 2 to 20 landmasses). These are noise worlds with a port of AssignTerritories, not the game's generator.
  - 51 to 57 provinces each, and no rule broken.
  - Median province size 69 to 172 tiles; the largest 147 to 333.
  - The Python build takes 0.10 to 0.14 s; C# will be faster.
  - Uneven per-kingdom counts (1 to 12) come from the stand-in's capital placement, which puts capitals at the map's extremes. The in-game report will show the real spread.
- **Structural lexer:** passes on all three new files and on all six patched files, before and after.
- **Scope checker** (`/home/claude/check/cs_scopes.py`, written this session) for CS0136 and CS0128, local names declared in overlapping scopes. It caught all five errors planted in a test file and two planted in a copy of ProvinceBuilder. It passes all three new files and all six patched files, before and after, with no new flags.
- **Name tracing:** every member the patches and new files use exists with the right shape. That covers `_lens`, StrategicLens.Political, `_world` in the atlas and the view, the Act signature, SaveManager.MarkDirty and SaveIfDirty, HexDistance, the HexCoord helpers, all TerrainType names, SettlementTier, and SaveManager.JsonOptions (camelCase, IncludeFields, enums as numbers).
- **Save path:** no custom converter, clone or field-by-field copy of WorldData exists, and the world is created only by WorldGenerator. EnsureCycleWorld runs in StrategicView._Ready (line 273) before the atlas's SetWorld (line 577).
- **House style:** both CLAUDE.md greps are empty after the patch.

The first real proof is Godot's build, then Assert Round-Trips.

## 6. How to test (Magos)

1. Build in Godot. Expect no errors. If there are any, they are mine: paste them.
2. Open any save and go to the strategic view. Expect a log line: `[Provinces] Built N provinces over ... land tiles in 10 realm(s) ...`. That line prints once per legacy save; a new cycle builds them at generation.
3. Guild panel, VERIFICATION, Assert Round-Trips: `PROVINCES SAVE ROUND-TRIP ASSERTIONS ... RESULT: ALL PASSED`, with a live-world line, `Live world (N provinces): PASS`.
4. Guild panel, VERIFICATION, Province Report: sizes, seats, the river and high-ground border shares against all edges, island pieces, grounds, each kingdom's provinces by name and size, and `Checks: all hold`.
5. Strategic panel, Reveal Strategic Map on; Political lens. Provinces show as tones inside each kingdom's color, with dark lines between them. A staging point's card reads `... · North Weald, <realm>`.
6. Gate PV1 (spec section 6): three or more worlds, by eye. If six per kingdom reads wrong, change `TargetPerKingdom` and nothing else first.

## 7. Known edges and follow-ups

- KingdomState's and KingdomTickSimulation's Phase 1 comments call a kingdom a "province". Reword them when those files are next touched.
- The 2D MultiMesh path (StrategicView.TileColor) is untouched; the atlas is the map.
- Marsh opened from water after the build stays outside every province until PV2 adopts it in the same breadth-first way.
- Names are placeholders (PR1). Repeats get Far, Outer, then a number.
- The real world's partition has not been seen. Earlier in this session I asked for read-only access to `~/Library/Application Support/Godot/app_userdata/Fractured Arcana/saves`, to run the Python mirror on a real world before writing the C#. The auto mode classifier denied the request. Nothing was read. `run_on_save.py` is ready for whenever a save is shared or the folder is granted.

## 8. Next

PV1's gate, then PV2 (influence and holding, spec section 7) with its own spec pass on the PV2 numbers and rulings PR3 and PR4.

## 9. Rulings after the build (15:26)

- **PR3: yes.** Held at 60, lost below 50.
- **PR4: yes.** A kingdom's PlayerInfluence is derived, as the tile-weighted mean of its provinces.
- **PR6: a variant.** Magos: "Theres a world in which you immediatly gain any regions at a high enough rating, but the others fall into nuetral zones." It is written into spec section 8 as the proposed collapse rule:
  - the aggressor keeps what it took;
  - the guild gains sovereignty over the fallen kingdom's provinces it holds (60 or more);
  - the rest go neutral.
  - New open rulings: PR10 (the guild claims a neutral province by holding it) and PR11 (kingdoms take neutral provinces through an annexation bar, in PV3's scope). Pending confirmation.
- **Mountain ranges.** Magos asked whether the generation takes them into account. It does, through elevation. MountainShaper's ridged uplift raises Elevation, and the flood charges 2.4 or more to enter a Hills tile and 4.8 or more for a Mountain tile, so a range costs about one to two river crossings. The gap is a province straddling a range when no seed stands beyond it. Spec 4.4 has the explanation; PR12 holds the remedy, a climb term, if the PV1 gate shows it.

## 10. Ranges and diplomacy (15:35)

Magos: "I like the idea of big ranges becoming their own regions. Yes to the defaults. Would it make sense to integrate the diplomacy side of the game into influence generation? It could help expand your options for gathering terrain other than just parking a castle in a region."

- **Rulings.** PR6 (the collapse rule), PR10 (the guild claims a neutral province by holding it) and PR11 (annexation bars, in PV3) are ruled yes. PR13, big ranges as provinces of their own, is ruled yes and built.
- **D237 Ranges.** A range is a run of a kingdom's land at or above MountainShaper.MountainFloor (0.82). It is big when at least 8 of its tiles have all six neighbours on the run, so a thin ridge has none and stays a border. Each big range seeds a province, whatever the target, unless a settlement seed stands on it.
  - Its whole run is the flood's source, and its seed never relaxes.
  - Both halves of a cut range stay range provinces.
  - It reads as Mountain, or Frozen or Volcanic where more of it is snow or volcanic rock.
  - A single-tile seed lost the range to the lowland seeds climbing in; it fell under the minimum and was merged away. Seeding the whole run fixed it, but the province then spread far into the plains. That led to D238.
- **D238 The descent penalty.** A range province pays 40 more per tile below MountainShaper.HillsFloor (0.62), so it keeps to its mountains and hills. A hard wall left 62 land tiles in no province on stand-in world 101, in a pocket reachable only across a range. The penalty still lets a range take such a pocket.
- **Files.** `apply_ranges.py` checks the starting blobs, writes, verifies and refuses a second run. Dry-run, then run, on the Mac checkout:
  - ProvinceBuilder.cs: 04d3cb5 to e2dc2a6.
  - ProvinceSaveAssert.cs: 52e7308 to b783f5d.
  - province_port.py (the Python mirror) updated to match.
- **Checks.**
  - Python mirror, scratch world: unchanged, with the river 57 of 63 and the islands and woods as before.
  - Python mirror, new range world: the 81 mountain tiles and their 40 hills become one Mountain province, "East Peaks", of exactly 121 tiles.
  - Both scratch worlds rerun with float32 elevations, as the C# stores them, give identical results.
  - Nine stand-in worlds: no rule broken; zero to three range provinces each, from 93 to 328 tiles.
  - Lexer and scope checker pass. The scope checker caught a planted error in the new BigRanges method first.
  - CLAUDE.md greps are clean.
- **Diplomacy.** Proposed as spec section 7a, PR14 to PR21. Diplomacy reaches the land through courtiers' estates and favors, never through the standing number:
  - Regard sets a decay floor in a courtier's estate.
  - A favor called in is a deed, by type.
  - The Patron's estate counts as held.
  - Court standing multiplies deeds.
  - Envoys do not pump influence.
  - Betrayal and conquest have costs.
  - Pending confirmation.

Next free decision number: **D239**.
