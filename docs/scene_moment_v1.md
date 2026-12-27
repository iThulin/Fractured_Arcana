# Saving a fight or a negotiation where it stops (spec v1, 2026-12-27)

Ruled by Magos on 2026-12-27: quitting or losing power returns the player to the
point they were at, inside a fight and inside a negotiation, with the dice saved.
This replaces "a fight is not saved half way" in `save_and_session_v1.md`. The
ruling includes a one-time exception to the limit of two new save types a session.

## 1. The rule for the player

- The game saves after every action you finish, in a fight and in a negotiation.
- A load puts you back in that fight or negotiation: same health, statuses, ground,
  glyphs, decks, hands, enemy plans, round and objective.
- Quitting while the enemy acts returns you to the moment you pressed End Turn. The
  enemy turn then plays out the same way, because the dice are saved too.
- Quitting before you confirm where the party stands returns you to deployment, with
  the party where you put it.
- Once a fight is over, its result is kept until the screen that pays it has saved.

## 2. What is written

One new file per slot, `slot_N_moment.json`, holding a `SceneMoment`. It is four lines
of text: the fields below, the `Launch` record, the `State` record, and the word `end`,
which shows that the file is whole.

| Field | What it is |
|---|---|
| `SaveSerial` | The serial of the pair it belongs to. A moment with another serial is ignored |
| `Kind` | `fight`, `table`, or `return` (the fight is over, its result is not paid yet) |
| `Scene`, `Build` | The scene to open, and the build that wrote it |
| `LaunchDice`, `Dice` | The dice seed the scene opened with, and the one from here on |
| `UnitScenes`, `UnitNames`, `UnitsHidden` | A fight's units in order, so a load can make them again |
| `Routed` | Whether an `EncounterRouter` existed, which the records then hold |
| `Launch` | The statics as they were when the scene opened |
| `State` | The save without its world map, the same statics now, and the scene's own objects |

It is its own file because the cycle file is 3.8 million characters, nearly all of
it the world map, and takes about 100 ms to write. No fight changes the map. The
moment is written after each action and leaves the pair alone.

Writing: `.tmp`, then the old moment becomes `.bak`, then the new one takes its
place. Reading: the newest of the three that parses and carries the pair's serial.

A full save raises the serial, so it makes any older moment stale by itself. A full
save made inside a fight writes the moment again at once.

## 3. How the state is recorded: `StateGraph`

A fight is about 600 fields on `CombatManager`, 200 on `Unit`, and the classes they
reach. A hand-written copy of that would miss a field on the day someone adds one,
so the record is made by walking the objects:

- Every field of every object reached from the roots is written, private ones too.
- An object is written once and pointed at afterwards, so two things that share one
  object still share it after a load.
- Units, tiles, card halves and definitions are written as names, not as copies: a
  unit by its number, a tile by its coordinates, a half by card, side and tier.
- A Godot node other than a unit or a tile is not state. The field keeps whatever the
  freshly opened scene put there.
- A stored callback is written as its object and its method's name.
- `[NotSaved]` marks a field that only describes what is drawn. A new field is saved
  unless it says otherwise, which is the safe way round.

- What cannot be recorded (a stream, a thread, an unknown library class) throws. The
  scene then keeps its last record, and the log says which field is at fault.

The roots of a fight are the save, `CombatManager`, the deck, the grid, every unit and
every tile. The root of a negotiation is `NegotiationManager`. Beside them stand two
lists of statics: `SceneMoments.Session` holds what a scene is handed and hands on, and
`CombatManager.FightStatics` holds what only a fight keeps.

**A new mutable static that a fight or a launcher changes must be added to one of them.**

## 4. When it is written

Only at a quiet moment: the player's turn or deployment, nothing on the stack, no
trigger waiting, no card choice or second target half picked, no preview running and
nothing moving. Every action a player takes begins with a click or a key, so an input
marks the fight as possibly changed, and the next quiet moment records it and writes
it when it differs from the last one.

End Turn records first, so the enemy turn always starts from a saved moment.

## 5. Dice

Godot's own random stream cannot be read back, so it is not saved. Each record draws a
new seed, seeds every stream the scene uses with it, and stores that seed. A load seeds
the same streams the same way. A record that finds nothing changed puts the same seed
back, so waiting or clicking about does not change the dice.

Godot's shared stream belongs to rules. A draw that only decides what something looks
like (a camera shake, a spark, a blink) uses `System.Random.Shared`.

## 6. Loading

1. Read the pair as before. Read the moment and check that this build knows every
   type, field and method in it (`SceneMoments.Find`).
2. The strategic map sees that a moment is waiting and routes to it before anything
   else: the `Launch` statics go in place, the dice are seeded as they were when the
   scene opened, and `Scene` is opened. The map or the table builds itself as it did then.
3. When the scene is ready, `State` is laid over it, a fight's units are made again, and
   everything is drawn from the state (`RedrawFight`, `RedrawTable`).

The scene after the fight reads the same statics as it always did, so this works for
every way into a fight without a list of them.

## 7. When it cannot be put back

A moment from another build that names something this build no longer has is not
used. The guild then loads from the pair, which is where the fight began, and the
player is told: the fight starts again from the beginning.

## 8. The end of a scene

- A fight on an expedition keeps its result in the save already (`SortieResume`), so its
  moment is dropped.
- Any other fight writes a `return` moment: the scene that pays, and the router with the
  result in it. It is dropped by the first full save after the result was taken.
- The card reward draws its offer from the fight's own numbers, so a reload offers the
  same cards. Once a card is taken or skipped, a load goes on to the next scene.
- A finished negotiation is recorded with its receipt open. The field map pays it and
  saves, which makes the record stale.

## 9. Outside fights and negotiations

`GameExit.KeepUp` writes the ordinary save half a second after the last click or key,
when something changed and the scene can be written. On the field map it waits until the
party stands still, because the full save takes about 100 ms. A power cut then costs at
most the last thing done. An open choice on the field map is still not written: the save
made as the party arrived stands.

## 10. Not covered

- The Sundering, the opening's staged fight: it is a timed scene and starts again.
- Debug fights and debug negotiations: they belong to no save.
- A card that is being aimed, or a choice that is open, when the game closes: the load
  comes back to the moment before it.
- A remark of the Register's that was still open on the screen is not shown again.

## 11. The checks

- `godot --headless -- --verify-saves` (seconds): `SceneMomentAssert` puts a small graph
  with shared objects, cycles, callbacks and every container through `StateGraph`, and
  breaks a moment file at each step of a write.
- `python3 tools/combat_playtest/run.py moments --moments reload` (about 15 minutes):
  saves, leaves and reopens a fight after every action, on eleven maps with every
  school. Every reopened fight is recorded again and must match its record exactly. Run
  it with `--moments record` as well: both runs must end the same way.
- `godot --headless --fixed-fps 60 -- --verify-moments` (about 1 minute, in an empty user
  folder): closes the game inside a real outing. Four negotiations after every play, a
  won fight, its card reward, a fight from the strategic map, a castle defence, an exam, a
  fight of the Convergence, and a step on the field map.

Run the second after a change to what a fight keeps, and the third after a change to a
negotiation or to a way into or out of a scene.
