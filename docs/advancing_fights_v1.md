# Advancing fights (spec v1.1, 2026-12-10)

**Status:** ruled and built. **Not compiled or run by Claude.** Applied to the checkout on `combat/c3-posts`, on top of `aca8dbc`, uncommitted. This is stage PF3 of `docs/place_first_maps_v1.md`.

## 1. What it is

A fight played as a push through a place: the party clears one area, opens the way, and the next area comes into the fight. Magos, 2026-12-09: "advancing feels correct for what I want".

## 2. Rulings (Magos, 2026-12-10: "your defaults look good")

| # | Ruling |
|---|---|
| PF-R3 (earlier) | The area behind stays open |
| AF-R1 | Every stage's ground is on the board from the start. Ground behind a gate is **sealed**. Nothing is created or rebuilt mid-fight. This replaces "its vista ground becomes tiles" in the place-first spec |
| AF-R2 | A gate opens when a party member works its winch (1 AP, Interact), and by itself when no enemy is left alive on open ground |
| AF-R3 | The next stage's defenders are placed when its gate opens. Not standing in view beforehand |
| AF-R4 | A new template, `village_push`, beside the fixed fights |
| AF-R5 | A gate that is open stays open |
| AF-R6 | Sealed ground is drawn as normal ground. Hover text says it is not in the fight yet |

Added while building, same spirit as AF-R2: a gate also opens when any one of its pieces is broken.

## 3. As built

### Sealing (`HexGridManager.Places.cs`)

A sealed tile is **not walkable and not blocked**, the state water already has. `TileData.CanEnter` and `TrySetOccupant` refuse it, so no unit can stand on it, be moved onto it or be placed on it, and `ArrivalTilesNear` and `SpawnMapObject` pass it over. Because it is not blocked, its grass still grows and it draws as it will look when open. Buildings, fences and water inside a sealed stage are closed already and are left alone.

- `PlanPlaceStages` (end of `PaintActivePlace`): each tile's stage is the first stage, in order, whose areas hold it; a tile in none opens with the first gate. Gate pieces (`barricade_gate`) and winches (`gate_winch`) go into `PendingMapObjects`.
- `SealPlaceStages`, `OpenPlaceStage`, `ReassertPlaceSeals` (a card that changes a tile's ground can make it walkable; this puts it back, and seals a tile whose object has gone).
- `PlaceSealedNote` gives the hover text; `TooltipManager.ShowTileTooltip` shows it (one patch).

### Stages (`CombatManager.Stages.cs`, new)

- `InitPlaceStages`: from `ConfigureAndGenerateMap` after every map object stands and before the enemy is placed. Finds each gate's pieces and winch, then seals.
- `CheckPlaceStages`: from `StartPlayerTurn`, the top of `CheckCombatEnd`, and the winch's "gate is open" branch. Opens the next stage when its gate is breached or the open ground is clear of enemies.
- Opening: the gate's pieces and its winch are removed, the ground unseals, the defenders are placed at the stage's post from the fight's own roster (about 60% of the roster's number for a middle stage, 50% for the last, between 2 and 5), each given a plan, and the log says what happened in plain words.
- A staged reach fight builds no barricade ring round the exit (`SpawnReachBarricade` returns early): the last gate stands in for it, so there is no gate keeper either.

### Measuring (AF0)

`PlanAllEnemyIntentsTimed` wraps the planning at the end of the enemy's turn, in every fight: `[Measure] round N: the enemy planned in X ms (E enemy unit(s), T tile(s) on the board, O open). Longest this fight: Y ms.` Frame time at round 1 is not logged.

### Format

- Fight: `"stages": [ { "areas": [...] }, { "areas": [...], "gate": [[x,y], ...], "winch": [x,y], "post": [x,y] }, ... ]`. The first stage is open at the start. `"middle"` is where the first defenders stand.
- Area: a strip may have `"square_ends": true`. A stage needs that, or the round end of a street would reach back over the gate across it.
- Recipe: `"fight": "suits:push"` asks for any fight of the place with that in `suits`.

### Content

- Hand-drawn village: `push_west_to_east`. West approach (to x = -45), a gate into the square, a gate into the east street. 460 tiles, 344 open, 37 tiles' walk (simulated).
- Generated villages: the first two ways through each village are also laid out as `push_armA_to_armB`. The arm the party comes up is 26 m long in place of 16. A gate crosses each arm's mouth 0.9 m out from the centre's rim; the middle of the mouth is gate, the two ends by the house fronts are fixed barricade, so one winch reaches every piece. Simulated on 150 seeds: every push fight passed the checks, boards of 291 to 481 tiles, 19 to 34 tiles' walk.
- Recipe `village_push` (`Data/Maps/pl_village_push.json`). Template `village_push` ("Street by Street", reach, pursuit from behind), weight 2. `occupied_village` is now weight 1, `village_square` 2.

### Live files patched (each matched once)

`CombatManager.cs` (three lines), `CombatManager.WorkObjects.cs`, `CombatManager.Reach.cs`, `CombatManager.EnemyIntents.cs`, `TooltipManager.cs`.

## 4. Not checked, and what could go wrong

- Whether every card that moves or places a unit goes through `CanEnter`. Anything that sets a unit's tile directly would get past a seal.
- Enemy posts (C3) and guard approaches (C2b) may want to stand an enemy on sealed ground at the start. It should be refused and fall back; unseen.
- The first defenders are seated round `middle`, about 4 tiles short of the first gate. If the seating reaches further than that, some may be refused a tile.
- New defenders arrive during the player's turn and act in the enemy turn that follows, with a plan made on arrival.
- Sealed ground still shows a tile outline if the board draws one for every tile (AF-R6 asked for none).
- The exit's gold outline is on sealed ground from round 1.

## 5. To verify in the game

1. Build. Launcher, template `village_push`.
2. The log explains the gates on the first turn. Hovering ground past the first gate says it is not in the fight yet.
3. No card can put a unit past a closed gate. Try every move and teleport you have.
4. Work the winch: the gate goes, defenders appear in the centre, the winch is gone.
5. Kill everything without touching the winch: the gate opens by itself.
6. Break one gate piece: the gate opens.
7. Reach the exit behind the second gate and win.
8. Recipe `village_authored` with the reach objective still gives a fixed fight; `village_push` on a bad seed falls back to the hand-drawn push.
9. Read the `[Measure]` lines on a fixed fight and on a push, on the MacBook.
