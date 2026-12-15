# Mountain Pass and Siege Battery (2026-12-14)

This extends the fixed fights in `docs/place_first_maps_v1.md` and the gate
in `docs/combat_c8_obstructions_v1.md`. Keep the two template and recipe
ids, objectives, pressure and deployment rules. The seed chooses one of
two fights in each place. The old board shapes are loader fallbacks.

## Ground

The named areas in a place describe the ground at road level. A fight
chooses the subset in play. Unselected areas show the road continuing or
the rest of the town outside the fight. A place can give the rest of the
landscape a `surround`. Leave other places unchanged.

* With `cliff`, build a one tile stone lip just outside the selected ground
  wherever no area continues. Give it the permanent cliff obstacle for
  movement and sight. Form the face from the ground mesh and raise the
  surrounding stone behind it. A road end can continue into scenery.
* With `water`, let water fill the ground outside all areas. It belongs to
  scenery. It stops movement and leaves sight open. The same shore outlines
  define both the visible dry ground and the paths through the fight.

## Fights

* Mountain Pass runs along an old toll road. Each stand has a compact hold
  area, a road, a second trail separated by rock and room for arrivals.
  Keep a route around the hold area and approaches to it from both ends.
* Siege Battery runs along two sections of a fortified riverbank. Each
  assault has a camp, two dry crossings and a yard behind the wall. The
  main crossing uses the ordinary two tile gate and winch. An optional
  `breach` point in the fight leaves one wall tile open on the other route.
  Keep the signal fire on the defended side. State that both sides can
  still cross when the gate is closed.

## Checks

Exercise both choices in the scene at its actual scale. Check every open
tile, the starts, room to hold the pass, the route around it, and access
to both siege objects. With both gate tiles occupied and both objects in
place the breach must still work. With both routes blocked neither bank
should be able to walk across. Check the camera, cliff visibility, shore
and relative value of the routes in play.
