# Mountain Pass and Siege Battery (2026-12-14)

Replaced the two place kit layouts with two authored fights each. The
existing template weights, ids, objectives and pressure stay in use.
The road and its side trails cut into raised stone. Two river crossings
lead to separate openings in a curtain wall. The second opening stays
usable with the main gate closed. The signal fire belongs on the
defended bank even where the river bends back towards the enemy.
See `docs/pass_and_siege_places_v1.md`.

Compiled and ran in Godot headless. The map verifier covers the two
choices with normal and larger rosters, both routes, isolated tiles,
cliff blocking, hold space, the gate and both work objects. A temporary
launcher probe reached the first turn on both templates with seeds 1
and 2. With extra soldiers both siege fights assigned a runner.

* Mountain Pass 1 is Quarry Turn (16 hold tiles), 2 is Toll Saddle
  (18 hold tiles). Triggering round 3 and 5 events placed two reachable
  arrivals each time in each fight.
* Siege Battery 1 is Mill Sluice and 2 is Customs Ford. Working the winch
  closed both gate tiles. The walk between layout anchors went from 17
  to 20 steps and from 16 to 22 respectively. Opening the gate restored
  each original distance.

Left for playtesting on the Mac are the camera view past the rock faces,
the shapes of the banks, route balance against different rosters and
the timing over a full fight. The structures use the existing blockout art.
No campaign or save changes. No changes to the separate city siege system.

## Rulings needed

None.
