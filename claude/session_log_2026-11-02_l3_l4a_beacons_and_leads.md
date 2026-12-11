# Session log, 2026-11-02: knowledge ladder L3 and L4a (beacons in the field, scripted leads)

**Asked:** "ok it works we can keep moving foward". O2 played clean on the Windows machine. Next, by D140: the ladder's L3 and the arc's share of L4 (L4a), before O3.

**Delivered:**
- `docs/knowledge_ladder_spec_v1.md`, updated and uploaded before the code.
  - Section 13 is new: the counterargument, decisions D175 to D186, the asserts and the files.
  - Sections 3, 5, 8 and 10 note what was built, and the build order splits L4 into L4a (now) and L4b (before chapter III).
- L3 and L4a, written to the Windows checkout at about 14:20 your time, over `62a17c0` plus O1b and O2 (all uncommitted).
  - Same method as O2: the eight live files were staged from the checkout, patched here, compared byte for byte with the copies checked against the mirror, and written back with a guard that refuses a file changed since it was staged.
  - Every base matched, every anchor matched its expected count, and every result was confirmed on the machine by hash.

## What it does

- **Beacons in the field (L3).** When you take the field, every place your map already shows stands in the window as a beacon, even if its tile was only charted. That means places sighted from camp, by an envoy or by a survey.
  - In 3D a beacon is a light column with its label; in 2D it is a glow and a ring.
  - Places that stream into the window as you walk get the same.
  - Left out: places on a settlement's tiles (a revealed town grants staging, and staging is contact by foot), caches, and places already resolved.
  - They never halt a stride: you knew about them already.
  - Off under Classic Exploration.
  - Log: `[Window] N sighted place(s) stand as beacons in the field.`
- **One signal per place (D179).** A story place's signal ("carrion birds circling") is keyed on its world tile. It reads the same in every window, in the tooltip, the stride's halt note and the 3D label, and it matches the camp's desk note.
- **Scripted leads (L4a).** `LeadService.AddScripted` is the call O3 makes for the Register's lead. The ring's center is set off the place by the world seed, so it holds the place without pointing at it, and it is the same ring every time you load.
- **Rumored rings.** On the map, each lead draws as a translucent gold ring of its radius, with its line as a label.
- **Held true.** When a lead's place is Sighted, by any path, the lead goes with a desk note ("A lead held true") and a line of frontier news ("A lead held true. On your map now: a hostile encampment."). When that happens on opening a save, the save is written at once, so the note never comes twice.
- **Debug: Rumor the Nearest Place** (Guild panel, Debug Mode, STRATEGIC MAP & COURT). It puts a lead on the nearest undiscovered wild place to the castle, and saves. Each press takes the next place.

No new save struct: `Lead` is unchanged.

## Files

| File | Before | After | What |
|---|---|---|---|
| `Scripts/Systems/Strategic/LeadService.cs` | `6ff497b` | `08c3fb4` | replaced whole: `AddScripted`, `RingCenter`, the radii, `Stands` public, `Prune` announces |
| `Scripts/Systems/Strategic/CampSight.cs` | `5b5e941` | `b0ab3eb` | `WildPlace`, `FieldBeacon`, `PlacePhrase` public |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | `7f47af6` | `0f674bf` | `StampSighted` at build and on a slide; `SignalKey` at four sites |
| `Scripts/Systems/Strategic/WorldAtlas3D.cs` | `63eac19` | `77be709` | `AddLeadRings` |
| `Scripts/Systems/Campaign/CycleInitializer.cs` | `047d388` | `d091744` | saves at once when the open-time prune takes a lead |
| `Scripts/Dev/StrategicDebug.cs` | `c701f19` | `f4894a6` | `RumorNearestPlace` |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `e06e53b` | `9e62a85` | the button |
| `Scripts/Systems/Verification/LeadsSaveAssert.cs` | `e8ce74d` | `e4970ce` | three checks: the scripted lead, held true, field beacons |

## How it was checked

- The C# lexer is clean on all eight files.
- Every member the new code names was read in the tree:
  - `WorldData` (`Disc`, `TryIndex`, `InBounds`, `GetTile`, `HexDistance`), `WorldTile.ShardZoneIndex` and `CycleState` (`WorldSeed`, `ScryInbox`, `CastleX`);
  - `CalendarState.AbsoluteDay`, `ScryInbox.Post` and `ScryChannel.Note`;
  - `ExpeditionManager` (`_world`, `_overlay`, `SetOverlay`, `_grid.Hexes`) and `WorldWindowBuilder` (`LocalOf`, `TryLocalToWorld`);
  - `FogOfWarManager.RevealHex`, `WorldAtlas3D` (`RowSpacing`, `MarkerPos`, `StackedLabel`, `AddMarker`) and `UITheme.BeaconMark`.
- One API is new to the codebase: `Label3D.AutowrapMode` and `Label3D.Width`. Godot 4's Label3D has both (high confidence).
- Both em dash greps are empty on the Windows checkout. Every added line is ASCII; the only exception is the tooltip's existing middle dot. There are no CRs and no git lock files.
- Not compiled: there is no .NET SDK in either shell.

## Your steps

1. **Build.** `git status` shows 27 paths: O1b's and O2's 21, and 6 more. `CampSight.cs` and `CampusGuildPanel.cs` carry earlier and new changes together, so commit everything as one, or split those two with `git add -p`.
2. **Asserts.** Guild panel, Debug Mode, VERIFICATION, **Assert Round-Trips**. The knowledge ladder block shows "Scripted lead: PASS", "Held true: PASS" and "Field beacons: PASS", and ends "RESULT: ALL PASSED. Leads and Known round-trip clean, and the scripted leads, their notes and the field beacons check out."
   - The log also has `[Leads] Heard ...` lines and `[Leads] register:0 held true: ...` from the assert's scratch worlds. Those are the assert's own, not your game's.
3. **L3's gate.**
   1. On the map, march the castle into unexplored ground, or use **March Castle**. The frontier panel lists what the lookouts mark.
   2. Take the field from the castle's camp. Each marked wild place inside the window stands as a beacon (in 3D, a light column with its label), and the log has `[Window] N sighted place(s) stand as beacons in the field.`
   3. A marked wild place with no beacon is a fault. Towns and caches have none, by design.
   4. Hover a story place: its signal is the camp note's words.
4. **L4a's gate.**
   1. STRATEGIC MAP & COURT, **Rumor the Nearest Place**. The log names the place, its tile and the ring.
   2. Open the map: a translucent gold ring, labeled "Word (debug): ..., somewhere to the ...".
   3. March the castle until it camps within 8 tiles of the place (the log's tile). The ring is gone, and the frontier panel reads "A lead held true. On your map now: ...". The desk note waits at the next sortie.
5. **The baseline.** With Classic Exploration on, a march sights nothing, so no new beacons come from camps.

## Next

O3, chapter II: the store becomes a place, the Register's lead rings it, the first march, a camp sights it, the looters' fight, and the refuel at the store.
