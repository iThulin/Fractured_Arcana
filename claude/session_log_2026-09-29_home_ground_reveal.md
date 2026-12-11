# Session log 2026-09-29: home ground revealed at founding

Asked by Magos: when a save is founded and the city view opens for the first time, an area around the city should be revealed, enough that the landing screen is always explored.

Worldgen only ever marked the start tile Explored. The new `WorldGenerator.RevealHomeGround` runs at the end of `SeedStaging`:

- **Explored radius** = max(8, 2 × home city radius + 4). The city view frames the whole city, and at its pitch on a 16:9 screen the visible ground reaches a little under twice the city's radius each way.
- **Charted ring** 8 tiles beyond that, so zooming out fades into the unknown.
- **Tiles only.** POI discovery keeps its own rule (`PreDiscoveredPois`), so the home country still has things to find. Concord nodes are generated after this and stay hidden.
- **Never downgrades a tile.** A GD.Print line logs the radii.
- **New saves only.** Existing saves keep their fog.

Static checks: balance unchanged vs HEAD, em-dash gate clean. In-engine confirm is owed: found a new save, and the city view lands on lit country with a dim charted fringe.
