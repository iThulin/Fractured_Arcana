# Session log, 2026-11-02: Standing Orders O1a, the interval's rules

**Asked:** "yeah go ahead and give me any rulings you need to keep working." The ladder's rulings came back (W1, K1, S1 as recommended; F1 the other way), and U19's order put O1 next (D140).

**Delivered:**
- `docs/standing_orders_o1_interval_rules_v1.md`: the interval's rules, path by path, with decisions D143 to D153. It supersedes section 9.1 of the Standing Orders doc where they differ.
- O1a, built and checked here. The Mac was offline at about 01:50 your time, so nothing was written then.
- **Written to the Mac at 10:54 your time**, once you brought it back. Every base blob still matched, every anchor matched exactly once, and the sixteen results match the checked copies by hash. Both em dash greps are empty and no git lock files were left. L2, W1 and O1a now sit uncommitted together over `0aea3fb`.
- **Fix 1, written to the Mac at 11:40 your time,** after your first play: the debug panel and the game stay reachable while the interval walks (D154 to D156, below).

## How it was researched

Three read-only passes over the code (the Mac's tree: `0aea3fb` plus L2 and W1):
1. every writer of the calendar and every place that charges days;
2. every reader of the home city;
3. the castle's first placement, the map's opening camera, and the First Lunation's machinery.

What they changed in the plan:
- **The hold leaks four ways** if only the day-charging sites are zeroed: Pass time steps the world anyway; an emergency recall owes a lunation that the next load pays with the whole world tick; a camp's refuel and launch point wait for its days; field marches, postings and injuries run on days and moons.
- **The home is entered in one place** (`WorldAtlas3D.EnterCityMode`), but the dock is a free step for any party and "the dock refuel" is really every castle sortie's.
- **The founding needs the home city view** (the Anchorhold), so the shut door must key on the interval having begun, never on "not founded".
- **The walk-out has already sited the castle at home with 40 fuel**, so placement must overwrite it.

## O1a: what it does

- **A debug walk.** Guild panel, Debug Mode, PROLOGUE: **Walk the Interval** and **End the Interval**. Walk holds the moon at today's date, shuts the home's door, places the route, and stands the castle on a road with 8 fuel (of 40 plus its castle's bonus) and the party beside it. End sets the door, lets the moon run, and berths the castle at home with a full furnace. New guilds do not enter the interval yet (D143).
- **The route** (logged as `[Interval] Route: ...`): a city about 12 tiles from home, the store 10 to 15 tiles past it, and the start 5 to 6 tiles past the store. Each lies on the far side from home and on a road where one fits. The ground within 3 tiles of the start is charted. The start sights nothing (D151).
- **The hold** (D144 to D148):
  - Pass time and +1 day are disabled, and the date reads "Before the first new moon".
  - A sortie charges no days, and a camp takes none (it still sights).
  - A recall owes no lunation, and a lost fight rolls no death or injury.
  - Field marches and postings are refused, and the castle marches but does not take the field.
  - Owed lunations are dropped. The lunation tick and the day step log an error and do nothing if anything reaches them.
- **The shut door** (D149, D150):
  - Entering the home is refused with "The door is not set." This covers the view toggle, Return to Campus, the home's rooms and the wheel's slip (silently).
  - The map rises from the castle.
  - Home is drawn as the city it is, and the dock's beacon is hidden.
  - Home Camp is marked unavailable.
  - The dock is not a waystone, and the castle cannot march onto the home's ground.
  - A party reaching the seat in a sortie gets the door line instead of the dock's mending.
- **State:** one new struct, `IntervalState` on `CycleState.Interval`, round-trip asserted (Assert Round-Trips). The held date is checked on every map load: `[Interval Assert] PASS at the map's load`.

## Prepared for the Mac

Base blobs are the Mac's as last read (L2 and W1 written, uncommitted, at `0aea3fb`). The results are the copies checked here.

| File | Before | After | Edits |
|---|---|---|---|
| `Scripts/Data/SaveState/CycleState.cs` | `6e3791c` | `e431b53` | 1 |
| `Scripts/Systems/Strategic/StrategicView.cs` | `9811194` | `661f937` | 12 |
| `Scripts/Systems/Strategic/StrategicView.Dispatch.cs` | `d53c48a` | `19caff5` | 1 |
| `Scripts/Systems/Strategic/StrategicView.Tutorial.cs` | `8f19e91` | `0ad7dee` | 1 |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | `71305ae` | `7f47af6` | 4 |
| `Scripts/Data/FeatureBuilders/ExpeditionAnchors.cs` | `8bff5c2` | `2417d90` | 2 |
| `Scripts/Data/FeatureBuilders/CompanionInjurySystem.cs` | `9fa57b8` | `50383d3` | 2 |
| `Scripts/Systems/Strategic/FieldMarch.cs` | `0c82d68` | `29966db` | 2 |
| `Scripts/Systems/Strategic/FieldPostings.cs` | `9aa81c3` | `21107e0` | 1 |
| `Scripts/Systems/Strategic/CastleMarch.cs` | `06a54c3` | `9102977` | 1 |
| `Scripts/Systems/Strategic/WorldClock.cs` | `0723345` | `89e6487` | 1 |
| `Scripts/Systems/Strategic/WorldAtlas3D.cs` | `4f0a4be` | `63eac19` | 4 |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `c04f809` | `64d2e4c` | 2 |
| `Scripts/Data/SaveState/IntervalState.cs` | new | `6d56eaa` | Claude's |
| `Scripts/Systems/Tutorial/Interval.cs` | new | `93161be` | Claude's |
| `Scripts/Systems/Verification/IntervalSaveAssert.cs` | new | `dcadb8f` | Claude's |

**Checks run here:**
- Every anchor matched exactly once.
- The C# lexer is clean on all sixteen files.
- Every member the new code names was traced to its declaration.
- Both em dash greps are empty, and every added line is ASCII except the section-rule characters in `Interval.cs`.
- The git patch applies cleanly to the expected tree.

Not compiled: there is no .NET SDK in either shell.

## Fix 1, after your first play

**What you hit:**
1. In the game, during the interval, going to the campus for the debug panel gave "The door is not set."
2. From the title screen's Guild Hall, after using the debug panel, there was no way into the game.

**Why:**
- The door shut every way into the campus, and the Debug Mode tick box lives in the Guild panel, inside it.
- The standalone campus (the Guild Hall) had only Quit in its title bar, and Quit closes the game. Its tab bar is hidden under the diegetic hub, so nothing else led out. The old tooltip's "quit to the title screen" could not be done from there.

**What changed:**
- **D154.** While the door is shut, Debug Mode lets the HUD's Return to Campus and the view toggle open the campus's panels over the map, on the Guild panel. The home's city view stays shut. Without Debug Mode the door line stands, so test the door itself with Debug Mode off.
- **D155.** The standalone campus has **To the World Map** at the left of its title bar while a reading is live and has not ended (the Z14 button takes that place when it has).
- **D156.** **Walk the Interval** and **End the Interval** save, then open the map at once from either host.

| File | Before | After | Edits |
|---|---|---|---|
| `Scripts/Systems/Campus/CampusScreen.cs` (BOM kept) | `b7af2cd` | `bfad7ea` | 1 |
| `Scripts/Systems/Strategic/StrategicView.cs` | `661f937` | `3137701` | 4 |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `64d2e4c` | `751a2bf` | 2 |

**Checks:** every base blob matched on the Mac and every anchor matched once; the three results match the checked copies by hash; the lexer is clean; every added line is ASCII; both em dash greps are empty; no CR and no lock files. Every member the new code names was read in the tree (`CampusScene.tscn`'s root is the `CampusScreen` node, so "standalone" is `GetParent() == GetTree().Root`; the overlay sets its leave handler before the deferred `BuildUI` runs; `HudManager` refreshes on the new scene's node). Not compiled here.

**One limit:** Debug Mode does not survive a relaunch, and nothing in the game leads back to the title screen (the Menu's Quit closes the game, and its Return to Campus reloads the map). So once Debug Mode is off during the interval, the way back to the debug buttons is a relaunch: title screen, Guild Hall, tick Debug Mode, To the World Map.

## Your steps

1. Written (see above); the patch is no longer needed.
2. `dotnet build`. It covers L2, W1, O1a and fix 1 together.
3. Title screen, **Guild Hall**, tick **Debug Mode**. VERIFICATION, **Assert Round-Trips**: the new block should end "RESULT: ALL PASSED. The interval round-trips clean."
4. PROLOGUE, **Walk the Interval**. The map opens at once. Check:
   - The map rises from the castle on a road, the date reads "Before the first new moon", and Pass time is held.
   - The log has `[Interval] Route: ...` and `[Interval Assert] PASS`.
   - With Debug Mode on, the top bar's Return to Campus and the view toggle open the Guild panel over the map, and the log has `[Interval] Debug Mode: ...`.
   - March the castle a tile or three: the camp takes no days and still sights.
   - Send the party out from the camp and come back. No days pass, and no one is hurt for a moon.
5. Return to Campus again, then **End the Interval**: the map opens, the castle berths at home, and the moon runs again.
6. The door as a player sees it: Walk the Interval again, then Return to Campus, untick Debug Mode, and leave the panels. Now Return to Campus says "The door is not set.", and so does the view toggle (as a toast, or as its tooltip once it greys out at its next refresh, such as selecting the castle). Getting back to the debug buttons from here takes a relaunch (see the limit above).
7. Commit L2, W1, O1a and fix 1 together: nineteen paths in `git status` (fifteen changed, four new), plus the `.uid` files Godot made for `CampSight.cs` and the three new O1a scripts.

## Next

O1b: the Standing Orders quest and its Next line. That means `Data/Quests/standing_orders.json`; an interval quest machine copied from the First Lunation's with its own `interval:` counters (D153); the First Lunation yielding while the interval walks; the quest log's category; the U17 skip; and its assert.
