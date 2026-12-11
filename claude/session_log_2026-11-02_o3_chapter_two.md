# Session log, 2026-11-02: Standing Orders O3, chapter II (the first heading)

**Asked:** "Everything works. Lets continue". L3 and L4a played clean. Next in U19's order (as corrected by D140) is O3.

**Delivered:**
- `docs/standing_orders_o3_chapter_two_v1.md`, written and uploaded before the code. It has the counterargument, what the reading found, decisions D187 to D197, the flow, the files and the assert.
- O3, written to the Windows checkout at about 23:00 your time, over `62a17c0` plus O1b, O2, L3 and L4a (all uncommitted).
  - Same method as before: twelve live files staged, patched here, compared byte for byte with the copies checked against the mirror, and written back with a guard that refuses a file changed since it was staged. The new file went to its place directly.
  - Every base matched, every anchor matched once, both JSON files parse, and all thirteen results were confirmed on the machine by hash.

## What it does

1. **The store is a real place.** When the route is placed, the Academy's field store becomes a fight place on its tile, not yet sighted. A walk placed before O3 gets its store at the next map load, and Walk the Interval reuses the same store every time.
2. **The itinerary.** At the map's first quiet moment in chapter II, the Register reads the summer term's itinerary. "Make for the store." draws the Register's lead: a gold ring of 3 around the store. The camera swings to it, and the Register explains the furnace.
3. **The Next line** points at the ring while the lead stands, and at the store once it is sighted.
4. **The first march.** March the castle toward the ring. The camp sights the store, and the reports name it: "the Academy's field store". The lead goes with "A lead held true."
5. **The first dive.** The party takes the field from the camp, and the store stands as a named beacon. Its scout report shows the looters: two soldiers and a ranger, at 0.8.
6. **Taken.** The spoils card adds three lines: the furnace full, 60 gold from the store's cash box, and the kitchen-master's order book (Relight the Refectory's recover beat). The store step is ticked at once, then the store's page plays. On the map, a frontier line waits.
7. **Lost.** In the interval a lost fight spends no place. The party falls back to the castle, and the store is still there.
8. **Debug.** Next Standing Order on the store step takes the store back as the chapter does, and Walk the Interval forgets the itinerary.

No new save struct: one field, `IntervalState.StorePoiIndex`, round-trip asserted.

## Files

| File | Before | After | What |
|---|---|---|---|
| `Scripts/Systems/Tutorial/IntervalStore.cs` | new | `d45983b` | the store's place, the itinerary and its lead, the looters, the provisions, the debug path, the assert |
| `Scripts/Data/SaveState/IntervalState.cs` | `6d56eaa` | `bd96b62` | `StorePoiIndex` |
| `Scripts/Systems/Tutorial/Interval.cs` | `ced27d1` | `7f2eb81` | `Begin` detaches the old store; `EnsureStarted` places it |
| `Scripts/Systems/Tutorial/StandingOrders.cs` | `1f4f4a7` | `6e0917e` | `Tick(save, step)`; Next Standing Order's store; Walk forgets the itinerary |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | `0f674bf` | `264849e` | the looters pinned; the provisions on the win; the store's page; no place lost in the interval; the store's name on its beacon |
| `Scripts/Systems/Strategic/CampSight.cs` | `b0ab3eb` | `f58b3c4` | the store's name in the reports |
| `Scripts/Systems/Strategic/StrategicView.cs` | `6d28d33` | `b333776` | the itinerary at a quiet moment |
| `Scripts/Systems/Strategic/StrategicView.Tutorial.cs` | `b240371` | `d05a744` | the itinerary read; the Next line's ring |
| `Scripts/Systems/Strategic/WorldAtlas3D.cs` | `77be709` | `0f87250` | `RefreshMarkers` |
| `Scripts/Systems/Verification/IntervalSaveAssert.cs` | `784a49c` | `ea13e64` | the new field; runs the store's checks |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `9e62a85` | `d7b94b6` | Next Standing Order's tooltip |
| `Data/Encounters/prologue.json` | `e5951b4` | `46b26b0` | the itinerary and the store's page |
| `Data/Register/barks.json` | `d13b511` | `8512e13` | `interval.first_furnace` |

## How it was checked

- The C# lexer is clean on all eleven C# files, and both JSON files parse.
- Every member the new code names was read in the tree:
  - `WorldData`, `WorldTile`, `WorldPoi`, `IntervalState`, `GuildSaveData` (`Gold`, `Ledger`, `Cycle`), `CycleState` (`CastleFuel`, `CastleMaxFuel`, `Leads`, `PendingSiegeReports`);
  - `StandingOrders` (`Current`, `Done`, `Store`), `LeadService` (`AddScripted`, `Stands`, `Prune`), `PrologueDirector` (`Panel`, `ApplyChoice`), `RegisterBarks.For`, `RegisterManager.Fire`;
  - `EncounterDefinition`, `EnemySlot`, `UnitRegistry.TryResolveId`, `CombatSummaryPanel.Show`'s closing callback, `NarrativeEncounterPanel.ShowEncounter`;
  - `StrategicView.ShowFloatedPanelNarrative`, `WorldAtlas3D.FlyToTile`, and the scout report's and the fight's return's locals.
- Both em dash greps are empty on the Windows checkout. Every added line is ASCII apart from section rules. There are no CRs and no git lock files.
- Not compiled: there is no .NET SDK in either shell.

## Your steps

1. **Build.** `git status` shows 30 paths: the 27 from O1b to L4a, `IntervalState.cs`, `barks.json`, and the new `IntervalStore.cs`. Godot adds that file's `.uid`.
2. **Asserts.** Guild panel, Debug Mode, VERIFICATION, **Assert Round-Trips**. The interval block shows "The store: PASS" and ends "RESULT: ALL PASSED. The interval round-trips clean, and its quest and its store check out." A line before it says the [Leads] and [StandingOrders] lines around it come from scratch saves.
3. **Start chapter II.** Walk the Interval (PROLOGUE), or found a guild with Walk the Arc and walk chapter I. A save already walking the interval gets its store when the map loads, unless its store step was already ticked; then walk the interval again.
4. **The itinerary.** At the first quiet moment: "The Itinerary", then "Make for the store." The gold ring appears, the camera swings to it, and "The furnace" is explained. Click the Next line: "The Register's itinerary puts the field store inside the ring: ...".
5. **The march.** Select the castle and march toward the ring; a march may only end on charted ground. The frontier panel should list:
   - "From the camp, the lookouts mark the Academy's field store, ...";
   - "A lead held true. On your map now: the Academy's field store."
   The ring is gone, and the store wears the unvisited ring.
6. **The dive.** Take the field from the castle's camp. The store stands as a beacon named "the Academy's field store". Walk onto it: the scout report shows "Looters".
7. **The fight.** Win it. The spoils card shows the furnace full, +60 gold and the order book, then the store's page. Come back to the castle:
   - the furnace is full;
   - the frontier line is there;
   - the Next line reads the quorum.
   To check the other branch, lose instead: the party falls back, and the store is still there.
8. **Debug.** On a fresh walk, Next Standing Order at the store step takes the store back at once.
9. Commit when it plays.

## Found while reading (in the design doc's section 6)

1. Field dives in the interval cost nothing, so a party can work every place in reach before the founding. Worth a ruling before O6.
2. The guild already holds the founding gold, so the store's coin is not its first.
3. The generic encounter "An Order Never Delivered" still sets the order book's flag and excludes nothing.

## Next

L4b, before chapter III (D140): city talk and companions' memories as lead sources, with F1's false rumors and the in-window ring. Then O4, chapter III: the city, the hiring hall, Wren, and Brannoc's lead.
