# Combat C4: biome kits, Volcanic and Snow (spec v1, 2026-11-24)

Status: BUILT, not compiled, not played. Uncommitted in the Mac working copy on branch `combat/c3-posts`, on top of the still-uncommitted C3 work. Fourth stage of `docs/combat_overhaul_v1.md` (that doc numbered this C5; the order changed).

C3 (`docs/combat_c3_enemy_posts_v1.md`) was confirmed by Magos on 2026-11-24: "after testing all of the work good and the behavior is correct".

## 0. What reading the code changed

The overhaul doc said biomes were palettes only. That was half right.

- The fourteen wilderness recipes already carry a clock each. `volcanic_scar` spreads its fire every 2 rounds. `frozen_basin` and `frost_steppe` creep ice, and the steppe has a wind that shoves a band of units.
- The archetypes (Cauldron, Kiln, Spine, Ford, Causeway and the rest) carry their own events, tied to the map and not to the ground it is on.
- In battle and siege tier a Volcanic or Snow fight is mostly routed to an archetype (Volcanic battle: Cauldron 3, Kiln 2, the scar 1). There the biome arrives only as a skin: ground colour and light.
- Nothing tells the player what a biome does. The fire spreads and the ice creeps with one log line each time it happens.

So the gap is narrower than "biomes have no rules": the rules do not follow the terrain onto the archetypes, there is nothing to work, and the player is never told.

## 1. The case against, first

A kit adds events on top of a map that may already have its own, and on top of rolled pressure and overworld weather. Three clocks on one small board is noise. The dedupe rules in section 3 exist for that reason, and the first thing to watch in play is whether a fight has too much going on. Confidence that two kits improve the feel of those biomes: moderate. Confidence in the mechanism: high, it is plain data over systems that already run.

## 2. What a kit is

Keyed by overworld terrain, in `Data/Encounters/biome_kits.json`:

- **name**: shown as a heading in the log.
- **rules**: plain sentences, written to the log at the start of the fight.
- **events**: ordinary map events, in the same shape a recipe uses.
- **objects**: ordinary map objects, each with a coord token.

A kit applies to any fight on its terrain except scripted fights and sieges.

## 3. How it is applied

1. After the map generates and the pressure add-on is rolled, the kit's events are added to the grid's injected list.
2. **A kit event is left out when the fight already has an event of the same kind**, from the recipe, the pressure roll or the overworld weather. A snow-terrain fight under overworld snow gets one snow tick, not two.
3. **A kit event may also name kinds that block it** (`skip_if_recipe_has`). The Volcanic vents stand down on a map with `ring_closes` or `front_advances`: the Cauldron and the Kiln keep their own fire clock.
4. After the recipe's own objects are placed, each kit object is placed at its token, or on a neighbouring tile if that one is taken. It is skipped when an object of the same kind already stands within 2 tiles.
5. Kit events always warn one round ahead.

## 4. The two kits

### Volcanic

| Part | What |
|---|---|
| Ground (exists) | Fire ground burns anything that enters it or ends a turn on it. |
| Clock (new data) | Three vents: fire in radius 1 at `flank:2` on round 3, `flank:-2` on round 5, the midpoint on round 7. Each marked a round ahead. |
| Thing to work (exists) | Two ember braziers, at `axis:-2` and `axis:2`. Shove or break one and it spills fire. |

### Snow (also Tundra)

| Part | What |
|---|---|
| Ground (exists) | Ice slides: a unit that enters it keeps moving. |
| Clock (new data) | A whiteout: sight cut to 3 tiles for 1 round, on round 3 and every 3 rounds after. Also a snow tick every 3 rounds from round 2 on maps that have none. |
| Thing to work (new object) | Two ice spires at `flank:2` and `flank:-2`. 6 health, blocks sight. Broken, it turns its tile and the tiles around it to ice. |

The ice spire is the only new engine content: one catalog entry and one line in the object death switch.

## 5. What the player sees

At the start of the fight, in the log:

> Volcanic ground
> Fire ground burns anything that enters it or ends a turn on it.
> Vents open on rounds 3, 5 and 7, each marked one round ahead. A map with its own fire clock keeps that clock and opens no vents.
> A brazier spills fire onto the ground when it is shoved or broken.

Each vent and whiteout is announced and its tiles marked a round ahead, through the existing telegraph.

## 6. Files

| File | Change |
|---|---|
| `Data/Encounters/biome_kits.json` | new |
| `Scripts/Systems/Combat/Encounters/BiomeKits.cs` | new: loader and event builder |
| `Scripts/Systems/Combat/Core/CombatManager.Biomes.cs` | new partial |
| `CombatManager.cs` | three calls: apply before the recipe's objects, place kit objects after, log the rules once the UI is found |
| `MapObjectCatalog.cs` | `ice_spire` |
| `CombatManager.MapObjects.cs` | the spire's death effect |

No save-graph change. A terrain with no kit plays exactly as before.

## 7. Acceptance (by play)

1. Debug launcher, terrain Volcanic, the scar: the log opens with the Volcanic rules, two braziers stand near the axis, vents are marked on rounds 2, 4 and 6 and open on 3, 5 and 7, and the scar's own fire still spreads.
2. Terrain Volcanic on the Cauldron or the Kiln: no vents, the map's own clock runs, the rules still print.
3. The Cauldron keeps one brazier near `axis:1`, not two side by side.
4. Terrain Snow on the frozen basin: the whiteout is announced on round 2 and cuts sight on round 3, for both sides, then lifts.
5. Break an ice spire: its tile and the six around it turn to ice, and a unit walked onto it slides.
6. Terrain Snow on the Spine: the Spine's lightning runs and no snow tick is added.
7. Terrain Grassland: nothing new.
8. A fight with a vent, a rolled arrival and a slay or reach objective: judge whether it is readable or too much.

## 8. Not in this stage

- Forest. Its ground rule (undergrowth that hides units) is new engine work.
- The other eight biomes.
- A banner or panel for the rules. They go to the log only, which is easy to miss. If the kits are kept, the rules deserve a place on the deployment screen.
- Crust that gives way and cracking lake ice, both sketched in the overhaul doc and both new engine.

## 9. Starting values

Vent rounds 3, 5 and 7, radius 1. Whiteout sight 3 for 1 round every 3 rounds. Spire health 6.
