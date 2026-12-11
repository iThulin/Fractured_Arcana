# Session log, 2026-11-02: knowledge ladder L2, camp sighting

**Asked:** "ok its been committed. go ahead and continue building." Next in U19's order: the knowledge ladder's L2 (spec `docs/knowledge_ladder_spec_v1.md`, section 4.1 and the unvisited ring of section 8). C1 is taken at the recommended value (D131).

**Built:** written to the Mac (`mac-lan`, `~/Development/Fractured_Arcana`, clean at `0aea3fb`). Not compiled here (no .NET SDK in either shell); checked by lexing, by tracing every name and type against the live code, and by both em dash greps.

## What it does

- **Every camp looks around.** `ExpeditionAnchors.ParkCastleAt`, the one write path for every camp (a march's arrival, a sortie's end in the field, a banked furnace), now ends with `CampSight.Sight`.
- **Radius:** 8, plus the camp tile's high ground (Hills +1, Mountain +2, the `FogOfWarManager` constants), plus 1 while the Lens Room is worked by a matched, non-Wary hand (the sortie's scry test).
- **Sighting:** every undiscovered place in the radius becomes Sighted (`WorldPoi.Discovered`), and its tile goes from Unseen to Charted, never down. Concord nodes are skipped. Nothing grants staging. Leads on sighted places resolve (`LeadService.Prune`).
- **Report:** one desk note, "<castle>: seen from camp", listing every new place nearest first ("a hostile encampment, 3 tiles to the northeast"). One line of frontier news on the map with the nearest three. Narrative places read as their `PoiSignal` signal. Nothing new, no note.
- **Log:** `[CampSight] radius R sighted N at (x,y): M tile(s) of places marked, W in the wild; high ground +g, Lens Room +l; L lead(s) resolved.` Under Classic Exploration it logs that it is off and does nothing.
- **The ring:** on the atlas, a Sighted place in the wild that is neither Known nor resolved wears a thin flat ring in its kind's color (`PoiColor`, so UITheme).
- **Staging on foot:** `WriteVisibleToWorld` now grants a settlement's staging on every revealed settlement tile, not only on the un-discovered to discovered flip. A camp-sighted town still grants when a party sees it.
- **Known on resolve:** `ConsumeWorldPoi` sets `Known` (spec 6.1, "resolving the place").

## Written to the Mac (2026-11-02)

One script checked every live file's blob and that the new file was absent, applied each edit in memory with its anchor exactly once, then wrote. A second run refuses. The results match the copies checked here byte for byte. Both em dash greps are empty and no git lock files were left.

| File | Before | After | Edits |
|---|---|---|---|
| `Scripts/Data/FeatureBuilders/ExpeditionAnchors.cs` | `c3fd45f` | `8bff5c2` | the hook at the end of `ParkCastleAt` |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | `71ac7e0` | `71305ae` | staging on foot; `Known` on resolve; a null-safe staging scan; one stale comment |
| `Scripts/Systems/Strategic/WorldAtlas3D.cs` | `ec090fe` | `4f0a4be` | the unvisited ring in `RebuildMarkers` |
| `Scripts/Systems/Strategic/CampSight.cs` | new | `13d3486` | Claude's |

No new save fields: `Known` is L1's, and `LeadsSaveAssert` already round-trips it.

## Delegated decisions

- **D132.** Camp sighting also posts one line to the map's frontier news (`PendingSiegeReports`), besides the spec's desk note. The desk lives only in the expedition scene, and the gate ("march, camp, and see two or three new places listed") is read on the map straight after a march. The panel shows newest first, so the march line sits above the sighting line.
- **D133.** Places inside a settlement are marked but reported as their settlement ("a town", "a city", "a seat of power"), once, and only when the settlement was not on the map before this camp. The guild's home is never announced. Wild places are reported one per tile.
- **D134.** The settlement staging grant moved out of the discovery flip. It is idempotent (it skips a tile that already stages), and nothing in code removes a settlement's staging point, so granting on every sight costs one list scan. Side effect: a settlement first revealed remotely without staging (envoy intelligence, a survey, the debug reveal) now grants staging when a party sees it, as the foot-contact rule intends. The spymaster chart path keeps its own remote grant, unchanged.
- **D135.** Resolving a place sets `Known`. Without it, a harvest site that regrows (`HarvestSites` clears `Consumed`) would read as unvisited again.
- **D136.** Only places a party visits in person ring: Combat, Rest, Narrative, Negotiation, Outpost, Prison and Companion, and only in the wild. Caches cannot be entered in a sortie (they map to no window POI), so they would ring forever. Settlements, seats and Concord nodes have their own faces on the map.
- **D137.** The Lens Room's +1 uses the sortie's scry test (best-in-slot and not Wary), so one rule decides what a worked Lens Room is.
- **D138.** The report gives compass bearings, computed on the odd-q layout with row 0 as north (the atlas's default view). Moderate to high confidence that this matches what you see; an orbited camera turns the map but not the words.
- **D139.** Placeholder copy for the copy pass: "a hostile encampment", "a refuge", "a meeting place", "an outpost", "a prison", "someone in trouble", "a supply cache", "a seat of power", "a city", "a town"; "From the walls, the lookouts mark..."; "Places in the wild are ringed on your map until someone goes to look."

## Found while building (read, not run)

1. **The Convergence is added once per capital.** In `WorldGenerator`, the `AddPoi(... PoiKind.Convergence ...)` call sits inside the capitals loop, so roughly one duplicate per kingdom stacks on Kassian's seat. The atlas draws stacked dabs there and `StrategicView` stacked labels. CampSight counts and reports per tile, so it is unaffected. The fix is to hoist the call above the loop (new worlds only); not made.
2. **The sortie's signal is keyed on window coordinates.** `PoiSignal.Label` is called with window-local axial coordinates, so one place reads differently from window to window, and differently from the camp's desk note (world coordinates). L3 should key the in-window signal on world coordinates.
3. **L3 caution.** The spec's L3 reveals the tiles of Sighted places at window build. With D134, revealing a camp-sighted settlement's tile that way would grant staging without foot contact. L3 must leave settlement tiles out of that reveal.
4. **Density.** W1 is still unruled, so the wild holds about five places per kingdom. Expect most inland camps to list zero or one wild place; towns will make up most reports. That is spec section 0's warning, not a fault in L2.

## Your steps

1. `dotnet build`.
2. On the strategic map, march the castle toward unexplored ground. The frontier panel should show "From the camp, the lookouts mark ..." under the march line, and the log a `[CampSight] radius ... sighted ...` line. New wild places on the map wear a thin ring in their kind's color.
3. Ending a sortie in the field, or banking the furnace, should log a `[CampSight]` line too. The next sortie's desk holds the note.
4. Walk a party to a town the camp sighted: "New staging point secured" should appear when it comes into view.
5. Resolve a ringed place. Its ring is gone when the map next rebuilds.
6. Classic Exploration on: marching logs `[CampSight] off` and sights nothing.
7. W1 shows only in a new world: start a new game to see the denser wild.
8. Commit the five files (`WorldGenerator.cs` included) and the `.uid` Godot makes for `CampSight.cs`.

## Rulings (2026-11-02, 00:57 your time)

You were asked the knowledge ladder's four open rulings:

| # | Ruled |
|---|---|
| W1 | 8 wild places per kingdom, adding story places (as recommended) |
| F1 | Some rumors are false, with a tell (not the recommendation) |
| K1 | Known shows derived facts only (as recommended) |
| S1 | The Scrying Chambers make places Known at each camp: tier 1 one, tier 2 two, tier 3 all (as recommended) |

F1's consequences are written into the spec as section 4.6, a proposal for L4's design pass:
- a false rumor is an empty ring, never an ambush;
- its source is the tell: the Register and companions never lie, and a city's talk has a reliability you learn from its record;
- `Lead` gains a hidden `False`, a per-source record joins it, and `LeadService.Prune` must keep a false lead until it is searched.

The arc's own leads are scripted true.

## W1 and the Convergence, written to the Mac (2026-11-02, about 01:10 your time)

Same method as L2: a blob check, the edits applied in memory with each anchor exactly once, then the write. The result matches the copy checked here. Both em dash greps are empty and no git lock files were left.

| File | Before | After | Edits |
|---|---|---|---|
| `Scripts/Systems/Overworld/WorldGen/WorldGenerator.cs` | `d672ba1` | `20f7381` | `WildPoiPerKingdom` 5 to 8; the wild kinds; the Convergence placed once |

- **Wild kinds:** three fights, two story places, one meeting place, one refuge and one outpost, drawn at random per place as before. Fights stay at about three a kingdom on average.
- **New worlds only.** A save keeps its world. A seed you know generates a different world, because the scatter draws more often.
- Wild story and meeting places were checked against the sortie: a story place picks its encounter by terrain and handles none found, and a meeting place takes the tile's kingdom (empty in unclaimed land).

## Delegated decisions (continued)

- **D140. The build order, corrected.** U19 puts O1 next: O1 waits only on the ladder's leads and camp sighting, which L1 and L2 now provide. My L2 report said L3 was next; that was wrong. The ladder's other pieces go in where the arc first needs them:
  - before O3: L3 (sighted places as beacons in a sortie, so the store is visible) and L4's leads on the map (the Rumored ring, scripted leads, the resolution note);
  - before O4: L4's companion and city sources, with F1;
  - L5 and L6 after the arc, unless a chapter needs them sooner.
- **D141.** The Convergence is placed once, hoisted out of the capitals loop, in W1's pass (found item 1 above).
- **D142.** Y1 (a way to set the Next line aside part way) is taken at its default, no: the interval's answer to wandering off is a Next line that always points back. Overrule it if you want a hide button.

## Next

O1, the interval: the held calendar, the shut door, the castle on the road, the quest and its Next line. Its "verify first" reading (section 9.4 of the Standing Orders doc) has started.
