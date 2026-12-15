# Six field locations (2026-12-14)

Extend the authored places, working gates and two object missions described
in `docs/place_first_maps_v1.md`, `docs/pass_and_siege_places_v1.md`,
`docs/advancing_fights_v1.md` and `docs/combat_c11_destroy_seize_v1.md`.

Each location shares one place file and one recipe. Three templates select
different fights by objective. Keep the global template chance, history,
ordinary terrain pools and existing scripts. A forced template in the debug
launcher uses the same place. The named areas describe ground at real scale.
Walkable space should split and rejoin, with a landmark to orient the player.

* Oldgrowth Forest has a shrine, hunters' camp and a road ambush. A forest
  surround grows solid trees along the first row and scenery behind them.
* Flooded Marsh has a hamlet, fishing shacks and a ferry. Water leaves sight
  open between the boardwalks. Use the ferry landing for the exit.
* Ruined Abbey has a procession through two gates, a ward and supply stores.
  Permanent masonry frames the open rooms. Rubble and broken walls provide
  lower cover. The cloister gives two ways round the nave.
* Open Pit Quarry has a flooded cut, working benches and graded roads. Areas
  may give a height in steps, with an optional end_height for straight ramps.
  Later elevations override earlier ones. The same values apply to scenery.
  Normal cliff and step rules decide where a unit can climb.
* Smuggler's Harbour has customs yards, piers and a route behind warehouses.
  Choose between extracting caches, breaking stores or reaching the jetty.
* Fractured Observatory has stone platforms over a lowered arcane basin.
  A rift surround has no playable tiles. In the crossing fight, using the
  winches opens the next spans through the existing stage system.

A fight may place its three mission objects at specific points in metres.
Reserve them during deployment and use the standard object, interaction,
withdrawal and victory rules. Fall back to ordinary placement for missing
sites. Two units must be able to carry caches, so a solo wizard cannot
roll a seize template.

At the playable edge, mark dry ground that continues out of play with
the place's low edge cover. Plank walks use the same line as their ground,
with a narrow strip of timber on the surface. Leave each hex perimeter
visible. All decoration uses existing blockout materials and batches.

Check both compact and large rosters at scene scale. Verify starts, usable
objectives, independent routes, working stage order, access beside objects
and reachable ground. Run the actual templates in the combat launcher.
