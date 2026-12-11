# Combat C11: destroy and seize missions (spec v1, 2026-11-28)

Status: BUILT in the Mac checkout (`/Users/ianthulin/Development/Fractured_Arcana`, branch `combat/c3-posts`), uncommitted, on top of the uncommitted C10 work. Not compiled, not played. **Debug launcher only**: neither kind is in any real fight's objective pool yet.

Follows `docs/combat_overhaul_v1.md` section 5, which listed both, and `docs/combat_c5_c9_as_built_v1.md`, which built the parts they need.

## 0. Defaults taken by Claude (open to overrule)

| # | Question | Built |
|---|---|---|
| M1 | How many objects, how many to win | 3 placed, 2 needed, for both missions |
| M2 | Where | Round the enemy's start: 2 to 4 tiles from its anchor, spread as far apart as that allows |
| M3 | Does killing everything still win | Yes, as with every objective |
| M4 | Seize: how is a cache taken | Interact beside it, at the usual cost. The cache leaves the board and the unit carries it |
| M5 | Seize: how many can a unit carry | One |
| M6 | Seize: is a carrier slowed | No. Not built. See section 5 |
| M7 | Seize: a carrier that falls | Drops the cache on its tile, or the nearest free one |
| M8 | Seize: the exit | Your deployment tiles (green outline), with Withdraw: 1 action point, round 2 or later, no enemy adjacent |
| M9 | Seize: units still on the board at the win | Lose half their health, as in reach |
| M10 | Can a cache be broken | Yes, but it has 30 health so it does not happen by accident. A broken cache is lost |
| M11 | Barrier | Both missions may roll a barrier, so some are raids through a palisade |

## 1. Destroy

"Break the Supply Stores."

- 3 Supply Stores (10 health each, do not block sight) stand near where the enemy starts.
- The fight is won the moment 2 are broken, by any damage from anyone, whatever is still standing.
- Banner: "Break the Supply Stores: 1 / 2 broken. 2 still standing, near where the enemy started."
- Start line: "The enemy has 3 Supply Stores near where it starts. Break 2 of them and the fight is won, whatever is still standing."

Enemies do nothing special to defend them. They fight as they always do, and the stores are behind them.

## 2. Seize

"Carry the Caches out."

- 3 Caches stand near where the enemy starts.
- A party unit beside one picks it up with Interact. A plain click on the cache also does it. Summons and structures cannot carry.
- The carrier walks back to the exit and leaves with Withdraw. That cache is out.
- The fight is won the moment 2 caches are out. Units still on the board lose half their health.
- The Withdraw button shows in every seize fight, because it is how the objective is met.
- Banner: "Carry the Caches out by your exit (green outline): 0 / 2 out. 1 being carried, 2 on the board." It says when too few are left for the objective to be met.
- The line above the Withdraw button says whether the selected unit is carrying a cache, and when the press wins the fight.

## 3. Files

| File | Change |
|---|---|
| `Scripts/Systems/Combat/Core/CombatManager.Missions.cs` | new: placement, both counts, pick-up, the carrier, banners, the Withdraw line |
| `CombatObjectiveDef.cs` | `KindDestroy`, `KindSeize`, known and implemented |
| `MapObjectCatalog.cs` | Supply Stores, Cache |
| `CombatManager.cs` | one call after the reach barricade |
| `CombatManager.MapObjects.cs` | one call when a field object breaks |
| `CombatManager.WorkObjects.cs` | the Cache as a work object |
| `CombatManager.Outcome.cs` | Withdraw offered in seize, the exit hook, the carrier's death, the Withdraw line |
| `CombatManager.Objectives.cs` | banner and default labels |
| `CombatManager.Posts.cs`, `CombatManager.Obstructions.cs` | the start line, the barrier allowed |
| `CombatManager.Reach.cs` | the left-behind line reworded so it fits both missions |
| `CombatDebugLauncher.cs` | two objective boxes |

## 4. Verification owed (Magos)

Destroy:
1. Debug launcher, "break the Supply Stores": 3 red objects near the enemy's start. The banner counts 0 / 2.
2. Break one: the banner reads 1 / 2. Break a second: victory with enemies alive.
3. Kill every enemy first: victory as normal.

Seize:
4. Debug launcher, "carry the Caches out": 3 gold objects near the enemy's start, and the green exit outline on your deployment tiles.
5. A unit beside a cache: Interact is on the action bar and says it picks the cache up. Do it: the cache is gone and the banner reads 1 being carried.
6. The same unit beside a second cache: refused, no cost.
7. Kill that carrier (or let it fall): the cache is back on the board where it fell.
8. Carry one out with Withdraw: 1 / 2 out. The line above the button said it counted.
9. Carry the second out: victory. Units left on the board lost half their health, and the line above the button warned of it.
10. Withdraw a unit that is not carrying: it leaves, nothing is counted.

Both:
11. Obstruction set to barrier: the objects are on the far side of the palisade.

## 5. Known gaps

- **Probably too easy as built.** Nothing guards the objects in particular. If play shows a rush wins on round 2, the levers are: post an enemy on each object (C3 posts), move the objects further back, or raise the store's health.
- **A carrier is not slowed.** The overhaul doc asked for it. Movement here is action points and a move range, and the cleanest way to slow one unit has not been looked up. Until then carrying costs nothing but the pick-up action.
- **Enemies do not go after a carrier**, and do not pick a dropped cache back up.
- **A carrier is not marked on the board.** Only the banner counts them. It needs a nameplate marker.
- **Not in any real fight.** Adding them to `Data/Encounters/battlefield_rotation.json` is a data change to make once they are judged.
- The guard approaches on the field (C2b) do not offer either mission yet.
- Destroy counts stores broken by enemy area damage as well as the party's.
