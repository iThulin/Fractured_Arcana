# The province field v1: the 3D map as dense, guarded ground (proposed 2026-11-10)

Status: proposal. No code is changed by it. It replaces docs/place_resolution_carve_v1.md, which proposed deleting the 3D map and was rejected the same night. Rulings needed are in section 9.

**Asked (Magos, 02:00 to 02:17):** the vision is closer to Path of Exile 2's endgame. The strategic map is the macro layer; the 3D map is the specific maneuvering in the world to reach the fights, or map equivalents, that exist on it. Not a node graph: "every game uses a node graph for traversal", and he has been pushing the game away from one on purpose. Agreed direction: free movement over dense, guarded terrain, with no drawn nodes or lines. Moving patrols stay: they make the world feel alive and make the other factions feel like they are playing the same game. One province per outing to start.

This amends C3 (2026-11-10, "retire the wide-map stride"): what retires is stepping tile by tile through empty fog, not the 3D map.

---

## 0. The case against, first

1. **A graph's job still has to be done.** Node graphs are everywhere because every move on one is a choice between known things. Open ground only matches that if the ground is dense, the goals are visible, and the land forces routes. If any of the three is missing, this is the old stride again with nicer words.
2. **Fights are long.** A Path of Exile map takes five minutes and players run hundreds. A fight here is a tactical card battle several times longer. A province can hold about twenty sites and an outing about five fights. Most sites must therefore not be fights.
3. **Density is content.** Twenty sites in each of sixty provinces is 1,200 sites. They have to be generated from pools that already exist, or this never ships.
4. **Patrols that feel alive are AI work,** and AI the player cannot read is noise. Each patrol needs a visible intent.

Confidence that the direction fits the game better than a drawn graph: moderate. It rests on moving threats mattering, which Magos confirmed.

---

## 1. Thesis

An outing is one province, chosen on the strategic map. The Wizard's Party walks its real ground in the 3D map. The province is laid open on arrival, thick with sites. You click where to go and the party walks there. Fights guard the passes, fords, bridges and gates, so the land decides the routes without a line being drawn. Patrols move over the same ground with their intentions showing. The castle stands in or beside the province as a tower and a font: it reveals, and its spells change what the sites are.

## 2. Rules

| # | Rule |
|---|---|
| F1 | **One province per outing.** Leaving its border, or returning to the castle's camp, ends the outing and banks what the party carries. |
| F2 | **Move by destination.** Click a site or a tile; the party walks the path, animated, without stopping to ask. The cost is days, by distance and ground. No fuel or rations per tile. |
| F3 | **No creeping fog.** The province's terrain is visible on arrival. Sites are Rumored, Sighted or Known. A vantage (high ground, a tower, the castle's camp) raises every site in its view to Sighted at once. |
| F4 | **A Sighted site shows everything that matters before you commit:** its kind, its strength against yours, its modifiers, and what it pays. |
| F5 | **Dense:** about 18 to 22 sites in a province. Roughly a third are fights. The rest resolve in a click or a short panel: caches, shrines, vantages, harvest, refuges, talk, a parley. |
| F6 | **Guards hold the chokepoints.** A guard is a fight standing on a pass, ford, bridge or gate. The path will not go through it. Beat it, or take the longer way if there is one. |
| F7 | **Goals show from far off.** Each province has one or two landmarks visible from arrival: its seat, a shard zone, a stronghold, a companion's place. Guards stand between you and them. |
| F8 | **Modifiers.** A site can carry one or two (the waystone affixes that exist: Haunted, Warlords, Ley-Crossed, Fog-Bound, Far-Flung, plus local corruption as enemy strength). Harder pays more. |
| F9 | **Patrols move when you do,** a day at a time, and each shows where it is going and why: hunting you, marching to a front, raiding a site, going home. They take sites, fight each other's guards, and can be dodged, baited or met. |
| F10 | **The castle does not walk the field.** Within its reach it reveals sites and its spells act on them: open a path past a guard, strip a modifier, hold a patrol, mend the party. |
| F11 | **Pressure** is days toward the new moon, the party's carried health, and Anchors. |

## 3. What already exists and is reused

- The 3D window, its terrain, rivers, roads and props; the hex grid underneath it as the pathing layer.
- Path planning and the brisk walk built for the Resolve from Camp switch.
- Movement cost by terrain, roads, fords and bridges.
- Patrols that hunt or wander, and the non-hostile roamer.
- Rumored, Sighted and Known, and the camp's sight.
- The waystone affixes, as site modifiers.
- Every site kind's resolution and aftermath in `ExpeditionManager`, untouched.
- Region encounter pools, map recipes and battlefield rotation, as the source of generated fights.
- Provinces, whose borders already follow rivers and ridges, which is where the chokepoints are.

## 4. What goes

Stepping tile by tile and its prompts; stride orders and road-follow choices; halts for sightings; fuel and rations per tile; the creeping fog; castle sorties; the 2D map toggle; the two A/B switches. Smaller than the rejected carve, and none of the fight or reward code moves.

## 5. Generation

Per province, once, deterministic from the world seed:

1. **Chokepoints** from the terrain: bridges and fords on its rivers, passes through its high ground, and the crossings on its border.
2. **Landmarks:** the seat, plus whichever authored places fall inside it.
3. **Guards** on the chokepoints that lie between the arrival side and a landmark.
4. **Fill** to the target count on roads, junctions, high ground and odd corners, with a minimum spacing, weighted by the province's ground.
5. **Modifiers** rolled by corruption and by distance from the province's safest edge.

The assert checks that every landmark can be reached, and that no province is one unavoidable chain of fights.

## 6. Patrols

Each patrol belongs to a kingdom or faction and holds one intent at a time, shown on the map as a line to its target and a word. Intents come from the strategic layer: a front in the province draws its sides' patrols to it, a Hostile court sends hunters, the Keeper's presence adds its own. Speed is in tiles per day against the party's, so a chase can be read before it is run.

## 7. Stages

| Stage | Work | Gate (by play) |
|---|---|---|
| P1 | Move by destination, days as the cost, no per-tile fuel or rations in the field, no sighting halts | Crossing a province takes three or four clicks and feels like travel |
| P2 | The province open on arrival; sites by knowledge state; vantages; the site card with strength, modifiers and pay | You can plan a route before taking a step |
| P3 | Density: generated sites and the click-to-resolve kinds | A province has more to do than an outing has days |
| P4 | Chokepoints and guards | There are two ways to a landmark and they are not equal |
| P5 | Patrols with intents, moving by the day | A patrol is dodged once and baited once in a moon of play |
| P6 | The castle as tower and font: reveal, and spells aimed at sites | Two spells change a route |
| P7 | Remove what section 4 lists; then the wording pass on what is left | Godot builds; no reference survives |

P1 is the cheapest and shows the feel first. Each stage is playable on its own.

## 8. Risks

- **Twenty sites with five fights may still be too many fights** for one sitting. The mix is a number; P3's gate tunes it.
- **Chokepoints depend on the terrain.** A flat, riverless province has none. Such provinces need a rule (gates on roads, or more patrols).
- **The opening** (First Moon, Standing Orders I and II) is built on dives and must follow P1.

## 9. Rulings needed

| # | Question | Default |
|---|---|---|
| FR1 | Sites per province, and the share that are fights | 20; a third |
| FR2 | Rations | Cut. Days and health are the limit. |
| FR3 | Can a guard always be bypassed? | No. About half the landmarks have a second way; the rest must be fought for. |
| FR4 | What ends an outing | Crossing the border or returning to the castle's camp. Spoils bank then. |
| FR5 | Do patrols act while you are not in the province? | Only through the strategic tick (fronts, annexation). They are placed fresh from it when you arrive. |
| FR6 | Castle sorties | Cut (X4). |
| FR7 | Name of the layer in the interface | "The field" |
