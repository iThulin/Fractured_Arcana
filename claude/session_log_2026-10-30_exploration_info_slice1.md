# Session log, 2026-10-30: exploration diagnosis, rulings, slice 1, knowledge ladder spec

**Asked:** exploration falls short of the original vision; "you are sending commands but not actively making choices other than clicking around a map that you don't have any information about." Then the rulings: "three layers, yes for reveal. List of leads. One tile. Yes."

**Read as:**
1. A diagnosis, written up as `claude/exploration_information_gap_2026-10-30.md`.
2. Rulings on its five questions: three-stage ladder; the camp sights places; the rail becomes a list of leads; sortie sight stays one tile with the high-ground bonus; a stride halts on a sighting.
3. Build what is built today (step 2 of the plan plus the two sortie rulings), and spec the rest.

**Where:** your Windows checkout (`D:\Development\Fractured Arcana`), over `fb7e96e` and your uncommitted stage-direction, S4 and S5 work. Every file matched its expected starting blob before each write; both scripts refuse otherwise and on a second run.

**Status:** written, to be built and played.

## What was built (slice 1, then fix 1)

- **Lures in 3D.** `ExpeditionWindow3D.RebuildMarkers` now draws every `Landmark` tile (the three frontier lures, Scrying Chambers' sortie reveals, the Fog-bound affix's marks, intel `RevealPois`, the warfront stronghold) as a column of light 5 units tall in the place's colour, with its signal floating above it. The label comes from the host through `LureLabel`, using the same `PoiSignal.Label` call as the tooltip, so the two never disagree. The stronghold column is gold and reads "the stronghold".
- **Stop on a sighting.** `StrideStep` snapshots the visible places before each step; if the step brings a new wild place into view (inside the sight just used, so ground streaming in at the window's edge never counts), the march stops at the top of the next beat with the halt card "Something sighted" (blue, `HaltTone.Choice`): "Carrion birds circling, 2 tiles off. 1 more in view. Press on, or turn aside."
- **High ground.** `FogOfWarManager.UpdateVision` adds Hills +1 and Mountain +2 to the one-tile base, reading terrain from the world through an injected `TerrainQuery` (the hex node is the isolation fallback). `LastRevealRange` records the sight actually used.
- **A/B switch.** Debug Mode, EXPEDITION, **Classic Exploration (A/B baseline)** turns all three off, so the decision audit compares both in one build. Not saved.

## Ruled here (under the delegation)

- **Which places stop a stride (fix 1):** wild places only. Any kind except a settlement's or seat's own marker, on a tile outside every settlement footprint (`WorldTile.SettlementIndex < 0`). The first cut excluded Settlement, Seat and Outpost by kind; reading the generator afterwards showed that a town's studs (Rest, Negotiation, Combat, and Narrative in cities) sit inside its footprint, so walking past a town would have stopped the march at stud after stud, and that wild Outposts are genuine finds (an unclaimed forward base). Fix 1 corrects both.
- **The goal tile and the party's own tile never trigger a sighting.** The goal is already the order; the party's tile opens its own encounter.
- **Castle and party strides both stop.** The castle cannot work a place, but it can raise a waystone toward it, so a sighting is a decision for the castle too. If castle halts grate in play, scope `NoteStrideSighting` to `_fieldRun`.
- **No compass direction in the halt text.** The 3D camera orbits (Q/E), so "north-east" could lie. The halt names the distance; the new dab sits inside the sight ring, a few tiles from the pawn.
- **The sighting is reported at the start of the next beat,** after the pawn lands, and before the arrival check, so a sighting on the final step is still announced. `EndStride` clears any pending sighting so it cannot leak into the next order.

## Written to Windows

| File | Before | After |
|---|---|---|
| `Scripts/Data/SaveState/PlayerSession.cs` | `7f31d87` | `b48f56d` |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `2cd48c3` (your uncommitted version) | `973d72d` |
| `Scripts/Systems/Overworld/Expedition/FogOfWarManager.cs` | `461fe2e` | `dce4daa` |
| `Scripts/Systems/Overworld/Expedition/ExpeditionWindow3D.cs` | `c071e46` | `60219be` |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | `183d795` | `397be7c` (slice 1), then `71ac7e0` (fix 1) |

The scripts and the delimiter checker are in `Claude outputs/exploration_info_slice1/` (excluded from compile by the csproj): `apply_exploration_info_slice1.py`, then `fix1_wild_sightings.py`. Running both in order on the starting files reproduces the live tree byte for byte; each was dry-run on an identical copy first with the same result hashes.

`CampusGuildPanel.cs` already carried your uncommitted changes; this slice adds two lines beside "No Enemy Ambushes". Commit it with whichever change set you prefer.

## Checks run here

- Every edit matched exactly once in its file; nothing is written unless all edits in all files succeed.
- C#-aware delimiter balance (comments, chars and every string form skipped): `{} () []` all unchanged in all five files, after both scripts.
- Both em dash gates empty across `Scripts`, `Data`, `Scenes` and `README.md`.
- Every member the new code uses traced to its declaration: `UITheme.POIObjective`, `UITheme.RoadChoiceOutline`, `PoiColor`, `_markers`, `WindowOverlayModel.OverlayAt` and `All`, `WorldWindowBuilder.LocalOf`, `TryTileAt`, `WorldTile.SettlementIndex`, `TerrainAt`, `PoiSignal.Label`, `OverworldHexGrid.Distance` and `Hexes`, `_strideGoal`, `_roadFollow`, `EndStride`, `HaltTone.Choice`, `FogOfWarManager.FogAt`, `OverworldHex.Terrain`. `CylinderMesh` with `Rings = 1` has precedent in `HallSet.cs`; the `Label3D` fields used have precedent in the same file.
- New names checked for collisions: none in the classes touched; no local in `StrideStep` or `_Ready` shadows the new ones; no call to the retired `IsSightingKind` remains.
- **No compiler here.** Neither this container nor the computer's sandbox can reach NuGet or a .NET SDK. Engine-API mistakes would surface at your build.

## Your steps

1. **`dotnet build`.**
2. **Take the field in 3D.** Up to three tall coloured columns stand out over the mist, each labelled ("carrion birds circling", "Combat", "Supply Cache"). With Scrying Chambers built, its charted sites are columns too.
3. **Order a long stride into fog.** When a wild fight, rest, story, negotiation, cache or outpost comes into view, the march stops with "Something sighted". Walking past a town does not stop it at each of the town's places. A stride ordered onto a place you can already see does not stop for that place.
4. **Step onto Hills, then a Mountain.** The revealed ring grows by one, then two. A storm still subtracts.
5. **Debug Mode, EXPEDITION, Classic Exploration on:** plain dabs, no sighting stops, no high-ground sight. Toggle it before taking the field; the stride and the sight read it live, the columns on the next redraw.
6. **The audit:** one lunation with Classic on, one with it off, bins as in the gap report.
7. **Send** the Godot output, and **commit** the five files plus `Claude outputs/exploration_info_slice1/`.

## Known edges

- Off-screen lures have no edge arrow (parked since July).
- Columns draw without depth test, like the existing dabs, so they show through terrain in front. Intended: they are map pins.
- High ground reads terrain type, not elevation, so the player can plan it from the tooltip.
- The retired 2D view is unchanged.

## Revert

`git checkout --` the four clean files. For `CampusGuildPanel.cs`, delete the two "Classic Exploration" lines (yours stay).

## Spec written

`docs/knowledge_ladder_spec_v1.md`: Rumored, Sighted, Known, with the three rulings folded in (camp sighting, list of leads, three stages). It keeps `Discovered` as the Sighted stage, so no migration, and adds `WorldPoi.Known` and one struct, `Lead`. It also records a finding the gap report missed: the wild holds about 48 places on a typical world, 60% fights, and no Narrative or Negotiation sites outside settlements apart from companion rescues.

## Open

- **Rulings in the spec, section 12:** W1 (wild composition), K1 (Known content), S1 (Scrying's new role), R1 (city rumour cadence), C1 (camp radius), F1 (no false rumours).
- **Next build:** L1, data and asserts, after your build of slice 1.
- **Carried over:** as in the 2026-10-28 log. RevealPois outside a sortie is now spec section 4.4.
