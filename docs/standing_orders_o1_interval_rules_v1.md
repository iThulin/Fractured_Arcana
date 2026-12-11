# Standing Orders O1: the interval's rules, as built

**Status, 2026-11-02:** decided under the standing delegation (D143 to D165; D154 to D156 came with fix 1, after the first play, and D157 to D165 with O1b, section 6); no new rulings needed. Where this differs from section 9.1 of `docs/standing_orders_first_reading_v1.md`, this wins. Grounded in three read-only passes over the code at `0aea3fb` plus L2 and W1 (the calendar's writers, every reader of the home city, and the castle's first placement with the First Lunation's machinery).

---

## 0. The counterargument

O1 touches every place time passes and every way into the home, for a stretch that is played once. Each gate is a place where the real game can break.

The answer:
- one predicate, `Interval.Walking(cycle)`, and every gate is a no-op unless it is true;
- a guard wherever a day could still pass, which logs an error and does nothing;
- the interval is reachable only from a debug button until the chapters exist (D143).

---

## 1. What the reading found

**Section 9.1 was wrong about the hold.** It said holding day 0 changes only the sites that charge days. Four routes leak:
1. Pass time steps the world (the resupply, marches, field work, camp threats) even when the calendar refuses a day, because its loop calls `WorldClock.StepDay` after `AdvanceDay`.
2. An emergency recall owes a lunation (`PendingStraggleLunations`), and the next map load pays it with `AdvanceLunation` and the whole world tick.
3. A camp's refuel, its banked hold and its launch point all open only when its days count down, so a camp of zero days refuels nothing.
4. Field marches (4 days a tile) and postings move only as days pass, and a lost fight rolls injuries that heal by the moon and a death roll (against U16).

**The home is entered in one place, but left open in others.**
- Every way into the home city passes `WorldAtlas3D.EnterCityMode`.
- The "dock refuel" is not a home effect: every castle sortie starts with a full tank, and every way one ends refuels it where it launched.
- The dock is a free step for any party at any distance (`FieldMarch.IsWaystone`).
- The founding needs the home city view (the Anchorhold plays only there), so a door keyed on "not founded" would leave a new save stuck before the founding.

**The start is already spent.** The walk-out sites the castle at home with 40 fuel and puts the party beside it, before the founding. The map's rise from home is the founding's `ZoomFromHomeOnOpen`. The First Lunation is a static class hard-coded in about fifteen places.

---

## 2. Decisions

- **D143. Two passes, and debug first.**
  - O1a builds the interval's rules: the hold, the shut door, the castle on the road, the rise from the castle, the asserts, and debug Walk and End buttons.
  - O1b builds the quest and its Next line.
  - Until the chapters can be walked, only the debug button starts the interval, and new guilds keep walking the First Lunation. The Door's marker (`interval_begun` at "Go out.") switches on when the arc can be played end to end.
- **D144. The hold is gated where time passes, not only where orders charge it** (section 3).
- **D145. The castle marches but does not take the field in the interval.** A castle sortie starts full and refuels on every return, so it would skip the store. The party dives from the castle's camp.
- **D146. Field marches and postings are refused in the interval:** they move only as days pass. A party may still step through a waystone, except the dock.
- **D147. A lost fight or a recall in the interval rolls no death and no injury, and owes no lunation** (U16: nothing is unmade). Carried HP still clears.
- **D148. Camps in the interval take no days.** The camp's launch point opens at once. The castle is not refueled and the hold stays aboard; the store refuels it (O3).
- **D149. The door is keyed on the interval having begun and the door not set**, never on "not founded".
- **D150. Entering the home is refused in `EnterCityMode`** (every way in passes it), and the map says why. The wheel's own slip into the city stays silent, or it would repeat on every tick. Also refused while the door is shut:
  - Home Camp as a launch point, supply anchor or free extraction (marked unavailable, and its beacon hidden);
  - the dock as a party's waystone;
  - a castle march onto the home's ground;
  - a party docking at the guild's seat in a sortie.
- **D151. Placement writes the castle and its camp directly, not through `ParkCastleAt`,** so the start sights nothing: chapter II's first camp is the one that sights the store. The route is chosen now and recorded. The store's place is a road tile; supply caches are not reused, because a cache has no face inside a sortie.
- **D152. Left for later:**
  - O5: the home's ground stays revealed from world generation (chapter IV wants the camp to sight {home}); the camp's report skips the home; the sortie window draws the campus at {home}.
  - The copy pass: the place card's "the guild's dock", the help card and the world hint, and a recruit's default "at the campus".
- **D153. O1b's quest uses its own counter prefix (`interval:`) and flags (`interval_`),** so `FirstLunation.DebugForget` (Walk First Lunation Again), which removes every `tutorial_` flag, cannot wipe it.
- **D154. The shut door yields to Debug Mode, and only for the campus's panels.**
  - While the door is shut and Debug Mode is on, the HUD's Return to Campus and the view toggle open the campus's panels over the map, on the Guild panel, where the debug buttons are.
  - The home's city view stays refused, and so does everything else in D150. Without Debug Mode the door line stands.
  - Why: Debug Mode is a session flag ticked in the Guild panel. With the door shut that panel could not be reached in the game, so a test of the interval could not be ended or walked again without leaving the game.
- **D155. The standalone campus (the title screen's Guild Hall) leads into the reading.** Its title bar carries "To the World Map" while a reading is live and has not ended. Before, it had only Quit, which closes the game. It is also where Debug Mode is first ticked during the interval, since the flag does not survive a relaunch.
- **D156. Walk the Interval and End the Interval save and then open the map at once,** from either host, so the castle and the date are drawn as they now are. They no longer ask you to quit to the title screen.

---

## 3. The gates (O1a)

| Where | While the interval walks |
|---|---|
| `StrategicView.PassTime` | returns at once |
| `StrategicView.OnPassTimePressed` | refuses: "The moon will not turn until the guild is founded." |
| `StrategicView.Dispatch.RefreshTimeBar` | the date reads "Before the first new moon"; Pass time and +1 day are disabled with that line |
| `StrategicView.ProcessPendingStraggle` | drops any owed lunation, with a log line |
| `StrategicView.RunLunationTick`, `WorldClock.StepDay` | log an error and do nothing |
| `ExpeditionManager.ChargeSortieDays` | charges zero days |
| `ExpeditionManager.EmergencyExtract` | owes no lunation; says the party falls back to the castle |
| `CompanionInjurySystem.ApplyWipe`, `ApplyExtractionCheck` | no death, no injury; carried HP still clears |
| `ExpeditionAnchors.ParkCastleAt` | zero days of resupply (the camp still sights) |
| `ExpeditionAnchors.UnparkCastle` | no refuel |
| `StrategicView.CanSortie` | refuses the castle's sortie |
| `FieldMarch.CanMarchTo`, `FieldPostings.Begin` | refuse |

| Where | While the door is shut |
|---|---|
| `WorldAtlas3D.EnterCityMode` | refuses the home and raises `HomeEntryRefused`; the map shows "The door is not set." |
| `WorldAtlas3D.MaybeAutoCityTransition` | does not slip into the home |
| `WorldAtlas3D.RebuildMarkers` | the home draws as the city it is, not "your seat"; the dock's beacon is hidden |
| `StrategicView` landing (`StartInCityOnOpen`, `ZoomFromHomeOnOpen`) | the map rises from the castle |
| `StrategicView.OnViewTogglePressed`, `TryDescendToCampus`, the view toggle's state, `OpenHomeRoom` | refuse with the line, before any camera move. In Debug Mode the first two open the campus's panels over the map instead, and the toggle stays enabled (D154) |
| `CastleMarch.CanMarchTo` | refuses the home's ground |
| `FieldMarch.IsWaystone` | the dock is not a waystone |
| `ExpeditionManager` seat arrival | no docking at the seat; the line instead |
| Home Camp (`Source "Start"`) | `Available = false` until the door is set |

---

## 4. Placement

Run once, in `StrategicView._Ready` just before `ExpeditionAnchors.EnsureCastleSited`, when the interval walks and is not yet placed. Every distance is a hex distance; every choice is deterministic, with ties broken by row, then column.

1. **The city:** a city (not the home, not Kassian's seat) nearest 12 tiles from {home}, preferring 10 to 15; never nearer than 6.
2. **The store:** a free land tile (no water, no settlement, no place) 10 to 15 tiles from the city, on the far side from {home}. It must lie close to the line from {home} through the city, and a road is preferred.
3. **The start:** a free land tile 5 to 6 tiles from the store, farther from the city than the store; a road is preferred.
4. **The castle:** it stands at the start, parked, with no resupply and not busy, its furnace at 8 of 40 plus its castle's bonus (45 for the Bastion Errant), and its own launch point. The ground within 3 tiles is charted. Every party that is at an anchor joins it.
5. **The dock:** Home Camp is marked unavailable.

If a step finds nothing, it widens its band; if the city or the store still cannot be found, the castle stays where it is and the log says why. The placement logs every distance.

**End** (the debug button now, U17's skip and the founding later): the door is set and the moon runs again. The castle berths at {home} with a full furnace and the parties beside it, and Home Camp is available again.

---

## 5. State

One new struct, `IntervalState` on `CycleState.Interval`:

| Field | Meaning |
|---|---|
| `Active` | the interval is being walked |
| `Placed` | the route is placed and the castle stands on the road |
| `DoorSet` | the door hangs at {home} |
| `HeldLunation`, `HeldDay` | the date held for the whole interval, for the assert |
| `RoadX`, `RoadY` | the castle's start |
| `StoreX`, `StoreY` | the Academy's field store (O3) |
| `CitySettlement` | the city of chapter III (O4), an index into `WorldData.Settlements` |

Eternal flags on the ledger: `interval_begun` (Walk) and `interval_done` (End). Asserts: `IntervalSaveAssert` (every field set, and a save from before the interval), run by Assert Round-Trips; and the held date, checked on every map load while the interval walks.

---

## 6. O1b: the quest and its Next line (as built)

**What the code reading found** (the first lunation's machine, `FirstLunation.cs`, and everything that reads it):
- The machine is static and keyed by step ids. Its counters are a family in `QuestTracker` (`tutorial:`), its ticks are Eternal flags, and its finish is a line in a profile file.
- The top bar owns one Next line (`HudManager.RefreshNextLine`, twice a second), and it serves one machine.
- The first lunation is unlocked by the founding. In the arc as designed the founding comes at the end of the interval, so the two never overlap. On a founded guild walking the interval by the debug button they do, and its line would ask for "Pass time to the new moon", which the hold refuses.

**Decisions:**
- **D157. One quest, five steps, its own machine.**
  - `q_standing_orders` ("Standing Orders", Eternal, category "Standing Orders"), opened by `interval_begun`.
  - Five objectives on the `interval:` counters: `hearth`, `store`, `quorum`, `door` and `orders`, one per chapter.
  - `StandingOrders.cs` is the first lunation's machine, copied. Its ticks are `interval_step_<step>` (D153). No new save struct.
- **D158. What counts a step done:** its tick, written at the verb's own site (O2 to O6), or the save's own state:
  - the fire, once the interval has begun (it begins at the gate's "Go out.", with the castle lit);
  - the door, once it is set;
  - the orders, once `standing_orders_adopted` is set (O6's "So ordered.").
  - The store and the quorum are ticks only: their sites are O3's and O4's.
- **D159. The Next line belongs to the interval while it walks.** Standing Orders' line shows only then, and the first lunation's yields, so it cannot ask for a new moon the hold refuses. After the interval, the first lunation's line comes back where it still has steps.
- **D160. Clicking the line picks the castle and says where the step's place lies**, as a line on the map: "The Academy's field store: 6 tiles to the northeast of the castle." It shows no marker, because the store is only Rumored until a camp sights it; the ring is the ladder's (L3, L4). The orders step opens the Grand Hall, once the door is set.
- **D161. The quest log** shows the quest first while the interval walks, and last once it is walked to the end. It is not shown before the interval begins, once it is skipped, or when the interval ended part way (the debug panel's End).
- **D162. The finish and the skip (U17).**
  - Walked to the end (not skipped), the quest is stamped and the finish is noted on this computer: `user://interval_completed.txt`.
  - The skip is offered where that line exists and this guild has not ended or skipped the interval (`SkipOffered`).
  - `Skip` counts every step done and ends the interval; where the interval has not begun, it marks it over (`interval_done`).
  - The gate that offers it is O2's. The founding's end state (the founding itself, the quorum, the orders) is O6's to add.
- **D163. The door can be set before the interval ends** (`Interval.SetDoor`, chapter IV's "Set the door" in O5). The home and the dock open, and the castle berths at {home} with a full furnace. The moon stays held until the founding. End does the same and lets the moon run.
- **D164. The top bar's date** reads "Before the first new moon" while the interval walks, as the map's time bar does. Both read `Interval.DateLine`.
- **D165. Debug:**
  - **Walk the Interval** forgets the quest first (its ticks, stamp, skip, note and the adopted orders) and clears `interval_done`, so it is walked again.
  - **Next Standing Order** does the current step as its chapter will: the store and the quorum are ticked, the door is set, the orders are adopted.
  - Both save and open the map at once (D156).

**Files:**

| File | Before | After | What |
|---|---|---|---|
| `Scripts/Systems/Tutorial/StandingOrders.cs` | new | `1f4f4a7` | the machine, the skip, the debug calls, the assert |
| `Data/Quests/standing_orders.json` | new | `be36f24` | the quest |
| `Scripts/Systems/Tutorial/Interval.cs` | `93161be` | `f2c3b44` | `DateLine`, `SetDoor`, a walk begun again is not over |
| `Scripts/Systems/Tutorial/FirstLunation.cs` | `92d85f5` | `8a742c5` | its Next line yields while the interval walks |
| `Scripts/Data/FeatureBuilders/QuestTracker.cs` | `6b33400` | `a6ca520` | the `interval:` family (target 1) |
| `Scripts/Data/FeatureBuilders/QuestLogView.cs` | `b2efdf8` | `82fae8e` | the category's place and filter; a checklist without counts |
| `Scripts/Systems/HudManager.cs` | `b9400f2` | `5748ab8` | the Next line serves the interval first; the held date |
| `Scripts/Systems/Strategic/StrategicView.cs` | `3137701` | `6d28d33` | the assert, the help card's line, a step asked for from another screen |
| `Scripts/Systems/Strategic/StrategicView.Tutorial.cs` | `0ad7dee` | `b240371` | `StandingOrdersGo`, `SayWhere` |
| `Scripts/Systems/Strategic/StrategicView.Dispatch.cs` | `19caff5` | `a76c5ae` | the time bar reads `Interval.DateLine` |
| `Scripts/Systems/Strategic/CampSight.cs` | `13d3486` | `5b5e941` | `Bearing` is public |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `751a2bf` | `f4d39fe` | Walk forgets the quest; Next Standing Order |
| `Scripts/Systems/Verification/IntervalSaveAssert.cs` | `dcadb8f` | `784a49c` | Assert Round-Trips runs the quest's checks |

**The assert** (`StandingOrders.AssertFailures`; on the hub's first load as `[Standing Orders Assert]`, and in Assert Round-Trips):
1. The quest is there, Eternal, in its category, opened by `interval_begun`, with the five `interval:` objectives in order.
2. On scratch saves, never saved:
   - a save that has not begun walks nothing;
   - a walking save starts at the store;
   - a tick, the door and the orders each move it on;
   - every step finishes it;
   - the skip counts every step done but is not "walked";
   - a save whose interval ended part way has no step and is not shown;
   - the quest log's counters read the same.
3. The first lunation's Next line yields while the interval walks, and only then.
4. The profile file writes and reads (on a scratch file).
