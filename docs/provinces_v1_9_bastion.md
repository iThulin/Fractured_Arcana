# Provinces 9: slice PV4, the Bastion (the castle on the province graph)

Status: built 2026-11-05 on its defaults (PR67 to PR73) and applied at 17:17, uncommitted, on top of PV3b. Magos, 16:53: "I'd like to just build out all of the features so i can test it all under the working conditions. I'll assume your selections are a reasonable starting place." So no ruling pass and no gate before the next slice; every number below is a default, written down to be tuned in play. Section 9 of docs/provinces_v1.md ruled the direction (P4, X1, X4, X7, M1).

## 1. The case against, first

- **Nothing here has been played, and nothing has been compiled.** PV4 sits on PV3a and PV3b, which have not been played either, and there is no C# compiler on Claude's side. A compile error anywhere blocks testing everything. Mitigation: open Godot and let it build after each slice lands; paste any error.
- **The march may now be too cheap or too dear.** The old march cost 1 fuel a tile. A province's seats lie about 10 to 12 tiles apart, so the old cost of a province-sized move was about 11; a hop now costs 8 to 14. Small provinces got dearer and big ones cheaper. The tank still refills only when a camp's resupply ends, so a single march still reaches about four or five provinces. Confidence in the numbers: low.
- **The same spell names do two things.** Force Path, Veil, Retrace and the rest keep their stride effects in the 3D window and gain a castle effect on the strategic map, cast from the font's own Essence. That is the spec's X7 ("the font is the grimoire"), but a player may expect one effect.
- **The war comes to the camp often.** Any aggressor whose court is not Friendly or Allied assaults a camp in the province it contests, every new moon the castle stays (one at a time). That makes a warzone dangerous to camp in, which is the point, but it may feel punishing.
- **No route is drawn on the map.** The readout gives each province's cost while March is armed, and the confirm lists the route hop by hop. A drawn route line is the first thing to add if the gate finds the cost hard to read.

## 2. Today (before PV4)

`CastleMarch` moved the castle to any seen land tile for 1 fuel a tile of straight-line distance, charted a corridor two tiles wide, and parked it with a four-day camp; the tank refills when the camp's resupply ends. The march animated as a straight walk. The overworld spells (Data/OverworldSpells) were cast only by a party in the 3D window, from the expedition's Essence pool. `CastleThreats` rolled each exposed camp day; a kingdom assault owed a castle defence (`PendingCastleAssaultKingdomId`). Wars never touched the castle.

## 3. The march on the province graph (PR67, PR68)

Where the world has provinces, a march to a tile in another province goes hop by hop along the cheapest route of provinces. Ties go to fewer hops, then to the lower province indices in order, so a world always marches the same way. The castle is seen to walk seat to seat; the route is charted leg by leg, as the old corridor was.

- **A hop** costs `HopBase` 8, plus the entered province's ground (PR67): Lowland and Arcane 0; Woodland, Highland, Arid and Ruined 1; Wetland and Volcanic 2; Mountain and Frozen 3.
- **The crossing** (PR68) is the cheapest kind of edge the two provinces share: 3 more where the edge fords a river with no bridge (a road over a river is a bridge), 3 more where either side of it stands at the hills line (0.62) or higher, 1 less where a road crosses it. So a border with one dry, low edge has a pass, and only a border that is all river or all ridge costs more.
- **Within the castle's own province** a march costs 2.
- A world without provinces, or ground outside every province, keeps the old flat march. A destination no land route reaches is refused ("the castle does not swim").
- The camp at the end is unchanged: four days, exposed, the tank refilled when it ends.

## 4. The chassis (PR69)

| Chassis | On the march |
|---|---|
| The Verdant Ark (Druid), the Cinderhold (Elementalist), the Ossuary Ambulant (Necromancer), the Orrery Bastille (Arcanist) | Their cheap ground (woodland and wetland; arid and volcanic; ruined; highland and mountain) costs no ground surcharge and 1 less |
| The Lantern Keep (Enchanter) | Fords cost nothing; its camp is found 20 percent less often (AmbushChanceMultiplier, in CastleThreats) |
| The Gearspire (Tinker) | A road across a border saves 2 |
| The Hourglass Redoubt (Chronomancer) | The first hop of each march costs a flat 8 |
| The Bastion Errant (Adept) | Its deeper tank, as before |

## 5. The font's maneuvers (PR70, PR71)

The castle is the font (X1, X7). The spells the guild knows (learned, or its school's innates) that have a castle maneuver are cast from the castle on the strategic map, through the Maneuvers button beside March and Sortie. The font has its own Essence: 10, full at each new moon (PR71). A castle in a province held for its benefits casts for 1 less, never below 1 (PR46). The font's reach is the castle's province and the provinces beside it, and the provinces beside a forward camp.

| Maneuver (spell) | Essence | Effect |
|---|---|---|
| Force Path | 4 | The next march fords rivers and climbs ridges at no extra cost |
| Verdant Passage | 3 | Until the new moon, hops into woodland and wetland cost as lowland |
| Veil | 3 | The next move leaves no trail (the Keeper, PV6, loses the castle) |
| Retrace | 4 | Undo this lunation's last march: back where it began, the fuel returned, no camp. Once a lunation |
| Deploy Waystation | 5 | A forward camp in a province beside the castle's: a staging point there, and the font's reach one province beyond it, until the castle next moves |
| Clockwork Skimmer | 3 | Chart every tile of a province within the font's reach |
| Ley Leap (Ley Tap) | 6 | Leap to a province the guild holds (or rules) within three hops: no fuel, no road; the camp as after a march |
| Campward | 2 | Ward the castle's camp, this one or the next: no threat strikes it, and a war's soldiers do not reach it |
| Wayfarer's Beacon | 1 | The next march (or leap) that ends in a province the guild holds makes no camp: no unpacking, no exposure, no refuel |
| Thornwall | 3 | The front contesting the castle's province stands still at the next new moon |
| Stasis Snare | 3 | A front contesting a province within the font's reach stands still at the next new moon |

## 6. The war comes to the castle (PR72, X4)

At each new moon, after the fronts advance, a front contesting the province the castle stands in comes for its camp: the aggressor's soldiers assault it as CastleThreats' kingdom assault does (the resupply set back 10 days, stores burned, a castle defence owed). It does not when the aggressor's court is Friendly or Allied to the guild, when Campward wards the camp, or while an assault is still owed. Thornwall holds the front still but not its army.

## 7. What the player sees (PR73)

- **March armed:** the notice explains the hop costs and lists what is armed (Force Path, Veil...). The province readout adds "March: 3 hop(s), 27 fuel of 45." (or "Too far on this tank.", or "no land route reaches it").
- **The confirm** lists the route hop by hop with what each costs and why ("Northeast Weald: 12 (woodland +1, a ford +3)"), the fuel, what is armed, and the camp.
- **The Maneuvers button** reads the font's Essence; its dialog picks a maneuver, says what it does and why it cannot be cast now, and aims it at a province or a front where it needs aiming. A leap, a retrace, a forward camp or a skimmer's charting reopens the map.
- **The news:** a front held still, the war at the camp, the warded camp holding.
- **Debug:** Learn Maneuvers (STRATEGIC MAP & COURT): the guild knows every maneuver's spell and the font fills.

## 8. As built

Applied through `Claude outputs/provinces_pv4/apply_provinces_pv4.py` (dry run, run, a second run refused; both em dash greps empty).

New, dropped in whole:

| File | Blob | What it carries |
|---|---|---|
| Scripts/Data/SaveState/CastleManeuverState.cs | 36a82ab | The font's Essence, what is armed, the last march, fronts held still, the forward camp |
| Scripts/Systems/Strategic/CastleHops.cs | 29f9794 | Hop costs, border crossings (cached per world), the chassis, routes, waypoints, the camp tile, the route in words |
| Scripts/Systems/Strategic/CastleManeuvers.cs | 610d8b1 | The eleven maneuvers: what the guild knows, costs, reach, targets, casting, the march's hooks, the new moon |
| Scripts/Systems/Strategic/KingdomTickSimulation.Castle.cs | 29b8874 | The war at the camp (PR72) |
| Scripts/Systems/Strategic/StrategicView.Bastion.cs | a880687 | The march's words, the animated route, the Maneuvers button and dialog |
| Scripts/Systems/Verification/ProvinceSaveAssert.Bastion.cs | 23ad726 | The asserts |

Edited surgically, blob before and after:

| File | Blobs | Change |
|---|---|---|
| CycleState.cs | 9105119, 25f76b1 | Maneuvers |
| CastleMarch.cs | 9102977, e6c3f32 | CostTo, CanMarchTo and Execute go hop by hop where provinces exist; the camp reads the beacon and the ward; the march is recorded; ChartCorridor internal |
| CastleThreats.cs | c08c4e7, 2c4fa39 | A warded camp takes no threat; the Lantern Keep's multiplier |
| KingdomTickSimulation.cs | 5735a20, 6c88844 | A front held still; the war at the camp after the fronts advance |
| StrategicView.cs | 2c94c1b, 6efc65f | The march notice and confirm, the route animation, the Maneuvers button, the font at the new moon |
| StrategicView.ProvinceHover.cs | e009dc3, d54b209 | The march line on the readout |
| StrategicDebug.cs, DebugToolsPanel.cs | 164b334, 6cdbdc3; 149432a, 1fd3c91 | Learn Maneuvers |
| ProvinceSaveAssert.cs | a5e4849, 276147e | AssertAll runs the Bastion asserts |

**The asserts** (five lines), with the hop expectations fixed first by a Python mirror on the scratch world (`tools/hops_port.py`):

- **Bastion fields:** the state round-trips; legacy JSON reads a full font and nothing armed.
- **Hops:** the west capital to the east's in two hops of 8 by Northeast Fields; to Northeast Weald in 28 (its last hop 12: woodland +1, a ford +3); 26 for the Verdant Ark, 25 for the Lantern Keep, 25 with Force Path, 27 with Verdant Passage this lunation and 28 the next; the east's capital to East Fields 11 (the ford), 8 for the Lantern Keep and the Hourglass Redoubt; a bridge makes it 7, 6 for the Gearspire; the island refused; 2 within a province.
- **March and Retrace:** the march charges 16 and camps four days and is recorded; Retrace brings the castle back with its fuel and no camp for 4 Essence, and not twice in a lunation.
- **Maneuvers:** the beacon spares the camp in a held province; a warded camp takes no threat; Force Path is used up by the march it eases (25) and the Veil hides that move; a forward camp stands in Southeast Fields, widens the reach to the east's South Fields and is struck when the castle moves; the Skimmer charts Far South Fields; Ley Leap reaches East Fields three hops off with no fuel; a castle in a held province casts for 1 less; an unknown spell and an empty font refuse; the new moon fills the font.
- **The castle in the war:** Thornwall holds the east's front on Southeast Fields at 15 while one not held moves; the east's soldiers fall on the castle camped there and a defence is owed; a Friendly east passes by; a warded camp holds; Stasis Snare reaches the front from the west capital.

## 9. Gate PV4 (whenever Magos tests)

1. Assert Round-Trips: the five Bastion lines PASS, with every line before them.
2. Select the castle, arm March, and point at provinces: the readout gives each one's hops and fuel. Click ground two or three provinces off: the confirm lists the route hop by hop. March: the castle walks seat to seat and camps.
3. STRATEGIC MAP & COURT, Learn Maneuvers. The Maneuvers button reads 10 Essence. Cast Force Path and march across a river border: the confirm shows no ford. Cast Retrace: the castle is back, the fuel returned.
4. Hold a province (deeds), light the Wayfarer's Beacon, march into it: no camp. Cast Campward before a march: the camp is warded.
5. Deploy Waystation into a neighbour: a staging point stands there. Ley Leap to a held province within three hops.
6. Prime Warfront, Owe +1 Lunation, march the castle into the contested province, cast Thornwall, Owe +1 Lunation: the front stands still, and unless the aggressor's court is Friendly, its soldiers fall on the camp.

By eye: a march across three provinces feels like moving a fortress, not filling in a form, and the route and its cost are legible before the order (the main spec's Gate PV4).

## 10. Not in PV4

- The Keeper reading the castle's trail: PV6 (Veil already records it).
- The stride's retirement and the party working from the castle's province: PV5.
- A drawn route line on the map; a march that stops where the fuel runs out.
- The chassis's stride-only quirks (the Verdant Ark's rest refuel, the Cinderhold's weather immunity) have no march effect.
