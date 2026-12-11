# Provinces 10: slice PV6, the Keeper who hunts the castle

Status: built 2026-11-05 on its defaults (PR74 to PR79) and applied at 17:25, uncommitted, on top of PV4. Built without a ruling pass or a gate, as Magos asked at 16:53 ("build out all of the features so i can test it all under the working conditions"). Section 11 of docs/provinces_v1.md ruled the direction (X3: one Keeper hunter; X7: the Keeper gets an intent deck).

## 1. The case against, first

- **A hunter the player cannot fight on the map.** The Keeper only moves and strikes; the player's answers are to move, to veil, to ward, and to win the castle defence it forces. If that reads as a tax rather than a duel, the Keeper needs a counter (a trap, a decoy, an ambush) that this slice does not give.
- **Six cards may be too few.** A fixed deck repeats every six lunations, so a player learns it within a cycle. That is the point of a revealed deck (determinism over draws), but the hunt may feel scripted.
- **The strike reuses a kingdom's assault.** The castle defence it forces draws the Keeper's realm's soldiers (the Convergence's realm, or the realm it woke in), not a Keeper's own force; there is no Keeper encounter yet.
- **Untested balance.** It wakes in lunation 3 and walks a hop a lunation; on a world about eight hops across it reaches a castle that never moves in four to six lunations, which is half a cycle. Confidence in the pace: low.

## 2. The hunt (PR74 to PR78)

- **Waking (PR74).** At the first new moon from lunation 3, the Keeper wakes in the capital province of the Convergence's realm, or, without one, in the province farthest from the castle on the province graph (the lower index on a tie). It knows where the castle stands.
- **The deck (PR75).** Six cards played in order and again from the top: Hunt, Hunt, Cut Supply, Hunt, Rouse a Front, Lurk. The next card is always shown, on the map and in the news.
- **The cards (PR76).** Hunt: a hop toward where it believes the castle is (the shortest way, the lower index on a tie); with no trail it waits and watches as it would lurking. Cut Supply: a hop into its province or one beside it costs 3 more fuel until the next new moon. Rouse a Front: the open front nearest it gains 20. Lurk: it stays and watches two hops off.
- **What it knows (PR77).** A march or a leap tells it where the castle went, unless veiled (Veil; Retrace leaves no trail either). A cast is loud: it hears where the castle stands when a maneuver is cast (Veil is quiet). It sees the castle a hop off, two when it lurks.
- **The strike (PR78).** Standing in the castle's province at the new moon, it falls on the camp as a kingdom's assault does: the resupply set back 10 days, stores burned, a castle defence owed against the Convergence's realm or the realm it woke in. Then it draws back a hop toward where it woke and loses the trail. A warded camp (Campward) turns it aside; it never strikes while an assault is still owed or the castle is out on a sortie.

## 3. Tuning

| Constant | Value |
|---|---|
| WakeLunation | 3 |
| CutSupplyCost | 3 fuel a hop |
| RouseAdvance | 20 |
| Sight, LurkSight | 1 hop, 2 hops |

## 4. Data

`KeeperState` on `CycleState.Keeper`: Awake, ProvinceId, HomeProvinceId, KnownCastleProvinceId, DeckIndex, SupplyCutProvinceId, StruckLunation. Provinces by Id (the stable-id rule). Additive: a save from before PV6 reads as a Keeper asleep.

## 5. What the player sees (PR79)

- **The map:** a violet orb over the seat of the Keeper's province, labelled with its next card ("The Keeper: Hunt").
- **The readout:** on its province, "The Keeper stands here. Its next move: Hunt toward Crownland."; on a province of fouled roads, what a hop into it costs more. The march confirm names the fouled roads in a hop's cost.
- **The news, each new moon:** what it did and its next move; its waking; its strike.
- **Debug:** Wake the Keeper (STRATEGIC MAP & COURT) wakes it two hops from the castle; each Owe +1 Lunation plays its next card.

## 6. As built

Applied through `Claude outputs/provinces_pv6/apply_provinces_pv6.py` (dry run, run, a second run refused; both em dash greps empty).

| New file | Blob | What it carries |
|---|---|---|
| Scripts/Data/SaveState/KeeperState.cs | 604bb1e | The state |
| Scripts/Systems/Strategic/KeeperHunt.cs | 0d16ac0 | The hunt: waking, the deck, learning, the strike, the debug wake |
| Scripts/Systems/Strategic/StrategicView.Keeper.cs | f853d1b | The mark's hand-over and the readout's note |
| Scripts/Systems/Strategic/WorldAtlas3D.Keeper.cs | a38e0b1 | The mark |
| Scripts/Systems/Verification/ProvinceSaveAssert.Keeper.cs | 4d50007 | The asserts |

| Edited | Blobs | Change |
|---|---|---|
| CycleState.cs | 25f76b1, f020340 | Keeper |
| CastleHops.cs | 29f9794, 86c9ba5 | Fouled roads cost more, and the confirm says why |
| CastleManeuvers.cs | 610d8b1, 74cf756 | A move and a cast tell the Keeper; Retrace leaves no trail |
| StrategicView.cs | 6efc65f, 744df6b | The Keeper's new moon after the font's; its mark with the warfronts |
| StrategicView.ProvinceHover.cs | d54b209, d24abba | The Keeper's note on the readout |
| WorldAtlas3D.cs | ea9ad24, 6bd5f82 | The mark drawn with the warfront beacons |
| StrategicDebug.cs, DebugToolsPanel.cs | 6cdbdc3, fff5fc0; 1fd3c91, c0d3272 | Wake the Keeper |
| ProvinceSaveAssert.cs | 276147e, 78997b3 | AssertAll runs the Keeper asserts |

**The asserts** (four lines) on the scratch world with the castle at the west capital: **Keeper fields** (round trip; asleep on legacy JSON); **Keeper hunt** (it wakes in Northeast Weald, the farthest province; Hunt, Hunt take it to East Crownland and Northeast Fields; Cut Supply makes a hop into Southeast Fields 11, not 8; Hunt brings it into the west capital, where it falls on the castle for the east, draws back to Northeast Fields and loses the trail); **Keeper trail** (a veiled march leaves none and casting the Veil is quiet; a cast is heard; an unveiled march is read); **Keeper cards** (Rouse a Front pushes the war 20; Lurk sees two hops and not three; a warded camp turns it aside).

## 7. Gate PV6 (whenever Magos tests)

1. Assert Round-Trips: the four Keeper lines PASS.
2. Wake the Keeper: its violet mark stands two hops from the castle, labelled "Hunt"; its readout names its next move.
3. Owe +1 Lunation a few times: it hunts a hop at a time; Cut Supply raises the cost the march readout shows nearby; in the castle's province it falls on the camp and a defence is owed.
4. Veil a march away: it loses the trail and waits. Cast anything else: it learns where the castle stands.

By eye: the hunter is legible a move ahead, and dodging it is a decision, not a chore (the main spec's Gate PV6: it forces at least one march every few lunations).
