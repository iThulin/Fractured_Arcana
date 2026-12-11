# Combat C8: obstructions (spec v1, 2026-11-25)

Status: BUILT in the Windows checkout (`D:\Development\Fractured Arcana`, branch `combat/c3-posts`), uncommitted, on top of the uncommitted C5, C6 and C7 work. Not compiled, not played.

Owner (2026-11-25): "build in more map elements that obstruct the player's actions." Second of three ruled stages: work objects (C7), obstructions (this), enemy-side interactions (next).

## 0. What was already there

Read before building, after the mistake in C7.

- 37 obstacle kinds in `Data/Obstacles/obstacle_catalog.json`, in two roles. Low blocks movement and not sight. High blocks both. 24 of them have health and are broken with the Interact action. Each biome has its own kinds, and a recipe's palette resolves the role tokens "low" and "high" to them.
- 22 recipe feature kinds. Across 30 maps: 23 lanes, 14 cover lines, 10 obstacle clusters, 8 lakes, 6 crevices, 5 obstacle bands, 5 streams, 2 rivers.
- The obstructing features are short. A cover line is 4 to 6 tiles with a guaranteed gap, placed at one point. Nothing spans the board, so everything can be walked round in one move.

So the pieces exist. What does not exist is an obstruction that cannot be walked round.

## 1. What is built: the barrier

A wall across the whole board, between the two sides, laid over whatever map was rolled.

- **Where.** A straight line of tiles through the midpoint between the two layout anchors, across the fight's axis, from one edge of the board to the other.
- **What it is made of.** The role token "low", so the recipe's palette picks the kind: a drystone wall on the heath, an ice ridge in the snow, driftwood on the shore. It blocks movement and not sight. Most low kinds can be hammered down (4 to 12 health a tile). A few cannot (rock ledge, sandstone ledge, tidal rock).
- **Gaps it leaves.** Spawn tiles and open water are skipped, so a river crossing the wall is a second way through.
- **The gate.** The midpoint tile and the next tile along the wall are left open.
- **The winch.** A Gate Winch stands beside the gate on the party's side. Working it closes the gate (Barricade Gate pieces, 16 health each). Working it again opens it. A tile with a unit standing in it stays open.

The gate starts **open**. Closed, every melee enemy would stand behind the wall from round 1 while the party shot over it. Open, the wall is a chokepoint for both sides, and closing it is something the party chooses to spend an action on.

## 2. When a fight gets one

| Fight | Barrier |
|---|---|
| Debug launcher, "Obstruction" set to barrier or none | As set |
| Debug launcher, "(roll)" | Rolled as below |
| Reach | None. It has its own barricade (C6) |
| Hold a zone, protect a ward | None. The wall would cut the objective in two |
| Scripted fights, exams | None |
| Siege recipes, interiors, the castle deck | None. Authored layouts keep their own walls |
| Skirmish tier | 15% |
| Every other tier | 35% |

The roll uses the map's seeded generator, so a fight replayed from its saved seed gets the same answer. It also means maps generated from old seeds will differ from before, because one more number is drawn.

## 3. The winch now toggles

Changed from C7, where the winch opened a listed gate once. A winch now works whatever gate lies within 3 tiles of it: any Barricade Gate pieces standing there, and the map's own gate tiles. If pieces are standing it opens them. If none are, it closes the gate. The reach barricade's gate (which starts closed) and the barrier's gate (which starts open) are worked by the same code.

## 4. Player-facing text (instruction)

- Fight start: "A wall crosses the board with one gate, which is open. Stand beside the Gate Winch and use Interact to close or open the gate."
- Action bar: "work the Gate Winch: closes the gate" or "opens the gate".
- "[name] works the Gate Winch. The gate is closed." / "The gate is open."
- "The gate is closed on 1 of 2 tiles: the rest had something standing in them."
- "The gate cannot close: something is standing in it."
- "The Gate Winch is not tied to a gate."

## 5. Files

| File | Change |
|---|---|
| `Scripts/Systems/Combat/Terrain/HexGridManager.Obstruction.cs` | new: `ObstructionKind`, `ObstructionChance`, `ObstructionWall`, `ObstructionGateTiles`, `ActiveObstruction`, `ApplyObstruction`, `PaintBarrier` |
| `Scripts/Systems/Combat/Core/CombatManager.Obstructions.cs` | new: `ConfigureGridObstruction`, `AnnounceObstruction`, the two chances |
| `HexGridManager.cs` | one call, after the accent features and before connectivity |
| `CombatManager.cs` | one call, after `ConfigureGridForReach` |
| `CombatManager.Posts.cs` | one call |
| `CombatManager.WorkObjects.cs` | the winch finds its gate by distance and toggles it |
| `CombatManager.Reach.cs` | no longer keeps the gate list |
| `PlayerSession.cs`, `CombatDebugLauncher.cs` | `DebugObstruction`, the "Obstruction" dropdown in the first section |

## 6. Known risks

- **A closed gate may be an exploit.** Nothing was found that lets an enemy open a gate or hammer a wall. If melee enemies stand still behind a closed gate, the party can shut it and shoot over the wall for free. The next stage (enemy-side interactions) has to give enemies an answer. Until then this is the first thing to test.
- **Enemy movement with a wall in the way** has not been read. The connectivity pass guarantees a path through the open gate, so it should hold while the gate is open.
- **Real fights now roll this** at 15% and 35% with no play behind those numbers. Set both constants in `CombatManager.Obstructions.cs` to 0 to keep it debug-only.
- **Deployments that wrap round the middle** (pincer, surround) put spawn tiles on the wall's line. Those tiles are skipped, so the wall has extra holes there.
- **The wall follows a hex line**, so on a rectangular board it runs at whatever angle the axis gives it. It may look arbitrary on some layouts.
- **Low walls on steep ground** have not been looked at with the continuous ground mesh.

## 7. Verification owed (Magos)

1. Debug launcher, Obstruction set to barrier, grassland: a wall of the biome's low obstacle runs edge to edge between the sides, with a two-tile gap and a Gate Winch beside it on your side. The start line names it.
2. The same on snow and on shore: the wall is that biome's kind.
3. Work the winch: the gate closes. Work it again: it opens. Stand a unit in the gate and work it: that tile stays open and the log says so.
4. Close the gate with melee enemies on the far side and end the turn. Note what they do.
5. Hammer a wall tile with Interact until it breaks: the tile becomes passable.
6. Obstruction set to none: no wall. Reach ticked with "(roll)": no wall, the reach barricade as before, and its winch still opens its gate.
7. Twenty real field fights: roughly one in three battle-tier fights has a wall, and none of them is a siege, an interior or a reach fight.

## 8. Next

- **Enemy-side interactions** (ruled next): an enemy that works a winch or hammers a gate, a signal fire an enemy lights to call a wave and a party unit puts out.
- More obstruction kinds once the barrier is judged: a chasm with one rope bridge that can be cut, a river with one ford, a high wall that also blocks sight.
- Barriers placed by a recipe at a chosen point, for authored set pieces.
