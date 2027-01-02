# Combat C7: work objects (spec v1, 2026-11-25)

Status: BUILT in the Windows checkout (`D:\Development\Fractured Arcana`, branch `combat/c3-posts`), uncommitted, on top of the uncommitted C5 and C6 work. Not compiled, not played.

Owner (2026-11-25): "In general I think we need to add a lot more interactive elements and build in more map elements that obstruct the player's actions." Order ruled: work objects, then obstructions, then enemy-side interactions.

## 0. What was already there

Claude said on 2026-11-25 that the game had no "work" action. That was wrong. `CombatManager.Actions.cs` (2026-09-08) has an Interact action on the unit's action bar. It costs one melee action's AP, needs the unit beside the target, and does two things: works a lever, and hammers a breakable obstacle tile. A lever is tied to a scheduled map event (pull, hold or delay). Eight battlefield recipes place one.

So the verb exists. What was missing is an object that carries its own effect and can be placed on any map with no map event behind it. That is all this stage adds.

## 1. Rule

A **work object** is a map object that answers to Interact. Same price and gates as a lever: stand beside it, be able to act, pay the melee action cost. A plain click on one works it, as with a lever. Nothing is spent when the object has nothing to do. Any party unit can work one, caster or martial.

A work object still has health and can be broken like any map object. Breaking it does not trigger its effect.

## 2. Kinds in this stage

| Kind | Label | Health | Worked | Placed by |
|---|---|---|---|---|
| `gate_winch` | Gate Winch | 8 | Opens every gate piece it is tied to. The pieces are removed with no rubble. One use. | The reach barricade |
| `barricade_gate` | Barricade Gate | 16 | Not worked. A barricade piece the winch opens. Does not block sight. | The reach barricade |
| `supply_crate` | Field Supplies | 4, can be shoved | The unit regains up to 5 health. Used up. Cannot be opened at full health. | Since 2027-01-02, 6 times in 10, off the flank of these recipes: `courtyard`, `causeway`, `ford`, `warren`, `terraces`, `overgrown_ruins`. Also the debug launcher's object list |

## 3. The reach barricade with a gate

The ring round the far exit (C6) now has a gate: the ring tile nearest the middle of the board and the next tile round the ring are Barricade Gate pieces. A Gate Winch stands one step outside them, on the party's side, where the picket also stands.

Three ways through, each with a price:
- Work the winch: 1 melee action, no damage needed, but the unit has to stand in the picket's reach.
- Break a Powder Cask: 3 health, and it bursts for 6 on anything next to it.
- Hammer a Cracked Pillar: 8 health, leaves rubble that costs 2 to cross.

If no tile is free for the winch, the gate has to be broken (16 health per piece). The log line at the start says which case applies.

## 4. Player-facing text (instruction)

- Action bar tooltip: "Adjacent: work the Gate Winch: opens the gate in the barricade. Click the object or the wall. A plain click on a lever, winch or supplies also works."
- "[name] works the Gate Winch. The gate in the barricade is open."
- "The Gate Winch has nothing left to open."
- "[name] opens the Field Supplies and regains 4 health. The supplies are used up."
- "[name] is at full health. The Field Supplies are left where they are."
- "[name] must stand beside the Gate Winch." / "[name] needs 2 AP to work the Gate Winch."
- Fight start: "A barricade stands in front of the far exit. Stand beside the Gate Winch and use Interact to open the gate, or break a piece. A Powder Cask breaks easily and bursts on anything next to it."

## 5. Files

| File | Change |
|---|---|
| `Scripts/Systems/Combat/Core/CombatManager.WorkObjects.cs` | new: `IsWorkObject`, `WorkText`, `TryWorkObject`, `RemoveFieldObjectQuietly`, the gate list |
| `CombatManager.Actions.cs` | Interact lists work objects, a plain click works one, the Interact case routes to `TryWorkObject` |
| `MapObjectCatalog.cs` | three specs |
| `CombatManager.Reach.cs` | the gate and the winch in `SpawnReachBarricade` |
| `CombatManager.Posts.cs` | the start line |
| `CombatDebugLauncher.Patterns.cs` | Field Supplies in the object list |

To add a kind: a spec in the catalog, a line in `IsWorkObject` and `WorkText`, a case in `TryWorkObject`.

## 6. Known gaps

- A plain click on a winch or supplies now works it. A martial unit that wants to strike one has to arm Strike first.
- Work objects use the placeholder body every map object uses. No models.
- Enemies ignore work objects. They neither guard the winch on purpose nor use it.
- The gate cannot be closed again.
- The object's tile tooltip does not say what working it does. Only the action bar does, and only when a unit is beside it.

## 7. Verification owed (Magos)

1. Debug launcher, reach ticked: the ring has two Barricade Gate pieces facing the middle and a Gate Winch just outside them. The start line mentions the winch.
2. A caster beside the winch: the action bar shows Interact, and its tooltip says what the winch opens. A plain click on the winch works it. Both gate pieces vanish, their tiles are walkable, no rubble.
3. Work the winch again: "nothing left to open", no AP spent.
4. Break the winch before working it: the gate stays shut and can still be broken.
5. Debug launcher, one Field Supplies: a hurt unit beside it opens it, regains health, the crate is gone. A unit at full health cannot, and spends nothing.
6. A lever on a recipe that has one (the Ford or the Kiln) still works as before.

## 8. Next (ruled order)

**Obstructions.** Walls, rivers and gates authored into the map recipes, so every fight type meets them, not only reach. The winch and gate are ready to be placed by a recipe. Needs: a recipe feature for "a wall across the axis with one gate", and a look at what the recipes' existing breakable obstacles and placed features already do.

**Enemy-side interactions.** A signal fire an enemy runs to and lights to call a wave, which a party unit can put out by working it. A ballista an enemy crews. Needs one behaviour that walks to a named object, which the post-holding code (C3) is close to.
