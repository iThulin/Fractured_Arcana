# Combat C9: enemy-side interactions (spec v1, 2026-11-25)

Status: BUILT in the Windows checkout (`D:\Development\Fractured Arcana`, branch `combat/c3-posts`), uncommitted, on top of the uncommitted C5 to C8 work. Not compiled, not played.

Third of three stages ruled on 2026-11-25: work objects (C7), obstructions (C8), enemy-side interactions (this).

## 0. What the enemy code does today (read before building)

- Every enemy has a behaviour key. A planner per key returns one intent for the round (attack, ranged attack, channel, release, guard, imbue, shove). `PlanAllEnemyIntents` runs more than once a round, so planners must not remember anything.
- A melee enemy moves with `MoveTowardTile`. Each move action it picks the tile within its move range that is closest to its mark **in a straight line**. Only when no tile is closer does it fall back to one step of real pathfinding.
- **Finding: that mover cannot get round a long wall.** Against a wall it stops at the tile nearest its mark. The fallback takes one step along the true path, and on the next move the straight-line rule walks it back. With the C8 barrier, melee enemies would have stood at the wall even with the gate open. This was a defect in C8 as shipped an hour earlier, not only an exploit when the gate is closed.
- Nothing lets an enemy damage an obstacle or a field object on purpose. One planner counts a cask or brazier when it shoves a unit into it.
- Stage C3 gave one enemy a post through a runtime-only behaviour key, a Guard intent that grants no armour, and a hook at the head of `ExecuteGuardIntent`. That is the pattern for anything an enemy does that is not an attack.

## 1. What is built

### 1.1 Enemies walk round a wall

On a map with a long wall (a C8 barrier or a C6 reach barricade), `MoveTowardTile` scores destinations by **walking distance** to the mark. The enemy goes along the wall and through the gate. On every other map the scoring is untouched.

### 1.2 Enemies break through when there is no way round

When no walking route to the mark exists (the gate is closed, or a ring is sealed), the enemy picks the nearest breakable thing that touches both the ground it can walk and the ground its mark can walk: a field object, or an obstacle tile with health. Weakest wins a tie. It walks there and hits it once, for its attack damage, with the action points it had kept for its strike.

- A closed Barricade Gate piece has 16 health. Two or three melee enemies open it in one or two rounds. Closing the gate buys time. It does not win the fight.
- The blow is not telegraphed. The intent still shows an attack on the unit it wants. The log says "[enemy] cannot reach you and hammers the Barricade Gate: 5."
- A post-holder never does this, so the reach warden does not break out of its own barricade.
- Ranged enemies are unchanged. They never used this mover, and a low wall does not block their shots.

### 1.3 The Signal Fire

The first object an enemy works.

- **The object.** Signal Fire, 8 health, does not block sight.
- **The runner.** At the start of the fight the plain melee enemy nearest the fire (not a post-holder, not the slay leader) becomes the runner. Its behaviour line reads: "Runs to the Signal Fire and lights it, which calls 2 more enemies 2 rounds later. Does not attack until the fire is lit, put out or broken."
- **Lighting.** The runner walks to the fire. On the activation it stands beside it, it lights it. 2 enemies copied from the fight's roster arrive 2 rounds later, from the far side of the board. The fight cannot be won on an empty board until they have arrived.
- **Stopping it.** Kill the runner. Break the fire (8 health, and a low wall does not block the shot). Or stand beside the fire and use Interact to put it out, at the usual cost.
- **After.** The runner becomes an ordinary soldier. A lit fire stays on the board, renamed "Signal Fire (lit)". Putting out a lit fire does nothing and costs nothing.
- **Where one appears.** Every C8 barrier map gets one, on the enemy's side of the wall, 4 to 6 tiles from the gate and as far from the enemy's start as that band allows. Otherwise only from the debug launcher's object list.

## 2. Player-facing text (instruction)

- Start: "[enemy] is running to the Signal Fire. If it gets there, 2 more enemies arrive 2 rounds later. Kill it, break the fire, or stand beside the fire and use Interact to put it out."
- "[enemy] runs for the Signal Fire."
- "[enemy] lights the Signal Fire. 2 more enemies arrive on round 5. The fight is not won until they have arrived and fallen."
- "[name] puts out the Signal Fire. No reinforcements can be called with it."
- "The Signal Fire is already lit. Putting it out now changes nothing."
- "[enemy] cannot reach you and hammers the [thing]: 5."

## 3. Files

| File | Change |
|---|---|
| `Scripts/Systems/Combat/Core/CombatManager.EnemyBreach.cs` | new: `LongWallOnMap`, `WallAwareField`, `ScoreAlongField`, `FindBreachTarget`, `StrikeBreach` |
| `Scripts/Systems/Combat/Core/CombatManager.SignalFire.cs` | new: the runner, the `light_signal` planner, lighting, the wave |
| `CombatManager.EnemyIntents.cs` | `MoveTowardTile` (field scoring, breach), one planner table row, one hook in `ExecuteGuardIntent` |
| `HexGridManager.Obstruction.cs` | `WalkField`, the fire's placement behind a barrier |
| `CombatManager.WorkObjects.cs` | putting the fire out |
| `CombatManager.Posts.cs` | `AssignSignalRunner` call, after the posts |
| `MapObjectCatalog.cs`, `UIContent.cs`, `CombatDebugLauncher.Patterns.cs` | the spec, the behaviour line, the debug object |

## 4. Known gaps and risks

- **`MoveTowardTile` is the mover every melee enemy uses.** The change is gated to maps with a long wall, but on those maps every melee enemy now moves by walking distance. Watch for enemies that stop moving or path oddly on barrier and reach maps.
- On a long-wall map the old one-step fallback for an enemy boxed in by its own allies is off, because it is what caused the walking back and forth. A boxed-in enemy waits a turn.
- A barrier fight now also has a Signal Fire and so a possible wave. With the 35% barrier roll that is a real rise in difficulty for a third of battle-tier fights.
- The breach blow is not shown in the intent.
- An enemy may pick a Powder Cask to hammer and be caught in its burst.
- The runner is told to light the fire even when the party is one tile away. It does not defend itself until the fire is settled.
- The runner's Guard intent shows the guard glyph. There is no glyph for "running to an object".
- The wave's size and delay are constants (`SignalWaveSize`, `SignalWaveDelay`), not scaled by tier.
- Enemies still do not work a winch. They break the gate instead.

## 5. Verification owed (Magos)

1. Debug launcher, Obstruction barrier, three or more melee enemies, gate left open: the enemies walk along the wall and come through the gate. None stands at the wall.
2. Close the gate before they arrive: they gather at the gate (or the weakest wall tile) and hammer it. The log says so. It breaks and they come through.
3. Obstruction none, an ordinary fight: enemies move exactly as before.
4. Reach: the warden stays inside the barricade and does not hammer it. Other enemies still reach the party.
5. Barrier map: a Signal Fire stands on the far side. The start line names the runner. Its nameplate tooltip shows the behaviour line.
6. Leave the runner alone: it reaches the fire and lights it, the log gives the arrival round, and 2 enemies arrive then. Kill everything before they arrive: the fight does not end until they have.
7. Shoot the fire down before the runner arrives: the runner turns and fights. No wave.
8. Put the fire out with Interact: the same.
9. Debug launcher, one Signal Fire on a map with no barrier: the same behaviour.

## 6. Next

- Enemies that work a winch (open a gate the party closed, or close one behind the party).
- A crewed weapon: an enemy that walks to a ballista and fires it, which the party can take.
- A "running to an object" intent glyph, and the breach shown in the intent.
- Scale the wave by tier.
