# Provinces v1, sections 7a and 7b: diplomacy as a source of influence, and slice PV2a

Moved out of docs/provinces_v1.md on 2026-11-05, word for word, because the spec had outgrown a single read. The sections keep their numbers, so "section 7a" and "section 7b" still name them, and every other section number in the text is the spec's. The PV2 gate stays in the spec's section 7. What was built from them: PV2a (the spec's section 17), then PV2b-1 and PV2b-2 (docs/provinces_v1_7g_deeds_and_courts.md). Two rulings have moved on since: PR22 (7b) was ruled keep on 2026-11-04 at 23:54, and PR16's favors became one call-in with two uses (PR44).

## 7a. Diplomacy as a source of influence (proposed, 2026-11-03 15:35)

Magos asked whether the diplomacy side of the game should generate influence, to widen the ways of holding land beyond parking the castle in a province.

**The case against.**

- It can turn the council screen into a remote holding machine. If envoys and court standing raise province influence, the guild holds land without the castle ever moving. That reverses X1, which made the castle the territorial piece, and recreates the 2026-10-30 complaint: sending commands rather than making choices.
- The Court & Council design warns against exactly this. Parallel dispatch systems rot into checkbox management, and an envoy that pumps influence is that rot.
- Courts are kingdom-scale and influence is province-scale. A kingdom-wide bonus lifts every province of a friendly kingdom together and erases the point of provinces.
- Stacking: court standing already gates Unite and Coerce, passage and negotiation tension. With the collapse rule, diplomatic holds plus someone else's war becomes the cheapest conquest in the game.

**Proposed: diplomacy reaches the land through named people and their places, never through the standing number.** The court layer's own principle holds ("the player never has a relationship with a kingdom; they have a relationship with the Marshal").

- **Estates (PR14).** Every courtier has a home province in their kingdom: the Seat's is the capital, and the others are spread over the kingdom's other provinces in a fixed order at court generation. CourtierState gains `EstateProvinceId`; a legacy court gets its estates when PV2 migrates. The province card names them: "Estate of the Marshal".
- **Regard protects (PR15).** In a courtier's estate, the guild's influence does not decay below 10 x their Regard (Regard runs -3 to +3, so a floor of up to 30). A courtier at negative Regard halves deed gains in their estate. Regard alone never reaches the hold line.
- **Favors are deeds (PR16).** Calling in a favor owed to the guild spends it as a deed in that court's kingdom, by type:

| Favor type | Deed |
|---|---|
| Political | A charter: +20 influence (major +35) in a province of the guild's choice |
| Military | +15 in the courtier's estate, and the front there moves 10 the guild's way |
| Economic | +10 in the estate, and its supply yield doubles for a lunation |
| Intelligence | Every site in a province of the guild's choice becomes Known |
| Arcane | The font regains Essence in that kingdom's provinces for a lunation |
| Passage | The castle marches through that kingdom without surcharges for a lunation |

- **The Patron's estate counts as held (PR17).** While a courtier is the guild's Patron, their estate is held for its benefits whatever its influence. The Patron Oath allows one Patron per court, and Embassy II adds one more across all courts.
- **Standing scales deeds (PR18).** Court standing multiplies deed gains in its kingdom's provinces: Hostile x0.5, Received x1, Welcome x1.1, Favored x1.25, Trusted x1.5. This replaces section 7's flat "hostile at half rate". Presence is not multiplied.
- **Envoys do not pump (PR19).** A resident envoy adds nothing to influence directly. Its worth stays the court game's own: Regard, favors, deflecting the Astrologer's agent.
- **Betrayal costs (PR20).** Aiding an aggressor's front against a kingdom whose court rates the guild Welcome or better costs Regard with every courtier there. Provinces gained from that kingdom's collapse (PR6) cost a standing step at each neighbouring court.
- **Conquest closes the door (PR21).** A Seize, or a court gone Hostile, removes the Regard floors in that kingdom. Favors owed to the guild survive an Overthrown Seat, because the court design has the new regime honor debts to the victor.
- Neutral provinces have no court, so only presence and deeds reach them (PR10).
- Espionage (the Veiled Concord) comes later: forging a charter, or slowing a rival's annexation bar on a neutral province (PR11), at Exposure risk.

**Why this shape.** The guild gains real ways to hold ground where the castle is not. Friends' estates do not slip, and a favor plants influence at a distance. Envoys do not become pumps, and the council screen does not become a holding machine. The castle stays the strongest local tool; diplomacy is long-range, scarce and personal, and every diplomatic gain spends something: a favor, a Patron slot, a companion's lunations at court. Confidence: high that diplomacy should feed influence, since deed density is PV2's main risk and the court layer already exists; moderate that estates and favors avoid the checkbox rot; low on every number until the PV2 gate.

## 7b. Slice PV2a: influence on provinces (specified 2026-11-03, 16:01)

Magos approved section 7a at 16:01 ("Looks like a plan, lets go ahead and start implementing it"). PV2 is cut in three slices:

| Slice | Scope |
|---|---|
| PV2a | Influence and Held on provinces; the kingdom value derived from them; the lunation tick (presence, decay, held neighbours, hysteresis); today's writers redirected to provinces; the Reach lens per province; a line on the place card; a report, a debug deed and asserts. |
| PV2b | Deeds (a site cleared +10, a settlement contract +8, a lead resolved +5) and diplomacy (PR14 to PR21: estates, Regard floors, favors as deeds, the Patron's estate, standing multipliers, betrayal and conquest). |
| PV2c | Held benefits (staging and resupply, Essence, Sighted sites, supply yield), the province card, and land opened in play joining a province. |

**The case against cutting it this way.** PV2a takes away more than it adds. Today a secured site lifts its whole kingdom by 20. After PV2a it lifts one province by 20, which moves the kingdom's mean by that province's share of the kingdom's land. On four stand-in worlds a capital province was 5 to 14 percent of its kingdom, so a site there moved the kingdom's value by 1 to 3. Whatever reads the kingdom's value at 40 (stability, +4 a lunation) is now out of reach in practice: after 60 lunations with the castle parked at the start kingdom's seat, that kingdom's value stood between 5 and 27 on those worlds. The guild's influence also fades where the castle is not. PR22 proposes a remedy. Played between PV2a and PV2b, the guild's actions will feel weaker, because the deeds that make holding a decision arrive in PV2b. Mitigations: PV2a's gate is mechanical, not the feel gate; PV2b follows straight on; and a front's influence relief now reads the front's own province, so defending a front is not weakened. Confidence that the cut is right anyway: moderate-high. PV2a changes how every existing influence number behaves, and that has to build and pass its asserts before more sources stack on it.

**Data.**

- Province gains `Influence` (0 to 100) and `Held` (stored, for the hysteresis).
- KingdomState gains `PlayerInfluenceDerived`: the value ProvinceInfluence last wrote into PlayerInfluence.

**The bridge (ProvinceInfluence.Sync).** KingdomState.PlayerInfluence stays a plain field, and every older reader still reads it. ProvinceInfluence keeps it equal to the tile-weighted mean of the kingdom's provinces, rounded half up, and records that value in PlayerInfluenceDerived. A difference between the two is a write made outside the province layer, or a save from before PV2a. Sync adds the whole difference to every province of the kingdom (all of it to each, not a share, so the kingdom's mean moves by the difference, as the writer meant), then derives again. The same rule is the migration: a legacy save has PlayerInfluenceDerived 0, so every province starts at its kingdom's value, as section 7 asks. It also catches a writer PV2a missed, where deriving alone would overwrite that writer's change at the next derive. Sync runs when a cycle opens (CycleInitializer), after a fresh world is generated, at the start of each lunation's tick, and before any deed lands in a kingdom.

**The lunation (ProvinceInfluence.Tick).** It runs in StrategicView.RunLunationTick after CorruptionSpread and before KingdomTickSimulation, so the kingdom tick reads this lunation's values:

1. Sync.
2. The castle's province (the one at CastleX, CastleY) gains 8, and each province beside it gains 3, across kingdom borders too. Each province also gains 1 for each neighbour held at the start of the tick. These passive gains never lift a province past 40 (PassiveCap), and a province already at 40 or more gains nothing from them.
3. A province neither under nor beside the castle loses 2, down to 0. The provinces of a kingdom the guild rules (ControllingFactionId "guild", after a Seize) do not decay: sovereign land does not slip.
4. Hold: a province reaching 60 becomes held, and a held province falling below 50 is lost. Each change is a line of frontier news.
5. Every kingdom's value is derived again.

The cap on held-neighbour gains is new here (D241). Without it, a castle parked beside a held province would creep its own province past 60 in about twenty lunations, which breaks the gate ("parking the castle without deeds never holds a province").

**Deeds and today's writers.**

| Writer | Before | PV2a |
|---|---|---|
| A staging point secured (ExpeditionManager) | its kingdom +20 | its province +20 |
| A shard vault taken (ExpeditionManager) | its kingdom +20 | its province +20 |
| Defend won (KingdomTickSimulation.ApplyIntervention) | the defender +15 | the defender's province at the front's focus +15 |
| Seize won (ApplyIntervention) | the defender +20 | the defender's province at the front's focus +20 |
| A kingdom falls (FallToAggressor) | 0 | every province of it 0 |
| The guild seizes a kingdom (SeizeForGuild) | 100 | every province of it 100: the whole kingdom, until PV3 makes seizure per province |
| World generation (StartInfluence) | the start kingdom 25 | unchanged; Sync spreads it, so each province of the start kingdom starts at 25 |

A deed on land outside every province (water that Force Path opened since the build) counts for the nearest province within 12 hexes. A front without a focus, or with no province of the defender within 12 hexes of it, counts for the defender's capital province. A deed that takes a province across the hold line or the loss line reports it as frontier news, and in the field it also shows as a toast. A fall or a seizure changes the hold silently, because its own report already says so.

**Readers.** Every reader of PlayerInfluence keeps working on the derived value. Two also read provinces:

- FallToAggressor's "Your hold there is lost" also fires when the guild held any province of the fallen kingdom.
- A front's influence relief (8 less advance a lunation) applies when the defender's value, or the influence in the front's own province (the one at its focus), is 40 or more. So a Defend's +15, which now lands in one province, still relieves that front.

Stability (+4 a lunation at 40) still reads the kingdom's value, and in practice it no longer fires, as the case against says. PR22 proposes that it read the guild's holds instead.

**Left out of PV2a, on purpose.**

- A home-province floor, proposed earlier in this session. The spec has none, and a start province held from the first day would hand out PV2c's benefits for nothing.
- Land opened in play joining the partition. It moves to PV2c: Validate's island rule fails on a causeway that Force Path builds to an island, and that needs a ruling first.
- The hostile half rate, which PR18's standing multipliers replace in PV2b.

**UI.**

- **Reach lens (the 3D atlas).** Each province fills from the void toward its realm's standing colour in proportion to the guild's influence there, so a province worked to 40 reads apart from the untouched ones around it. The edge tiles of a held province are drawn in gold. The 2D standalone map keeps the kingdom read.
- **Place card.** A last line: "Guild influence in North Weald: 34, held at 60." or "The guild holds North Weald: influence 72, lost below 50."
- **Guild panel, VERIFICATION.** "Province Influence" prints each kingdom's value and each province's influence, hold and nearness to the castle. "Province Deed +20" adds 20 in the castle's province, as a deed would, and saves. "Assert Round-Trips" also checks the influence fields and rules.

**Tuning (ProvinceInfluence).**

| Constant | Value | Meaning |
|---|---|---|
| HoldLine | 60 | Held at or above (P2) |
| LoseLine | 50 | Lost below (PR3) |
| PresenceGain | 8 | The castle's province, each lunation |
| PresenceNeighborGain | 3 | Each province beside it |
| HeldNeighborGain | 1 | Each held neighbour, each lunation |
| PassiveCap | 40 | Presence and held neighbours stop here |
| Decay | 2 | Each lunation, away from the castle |
| NearRadius | 12 | How far a deed off the provinces looks for one |

What the numbers mean in play: from the start kingdom's 25, the castle's province reaches 40 in two lunations and stays there, and a province beside it reaches 40 in five. One secured site (+20) then holds the castle's province. A held province left alone is lost on the sixth lunation from 60, the eleventh from 70 and the twenty-sixth from 100. A province of the start kingdom far from the castle falls from 25 to 0 in thirteen lunations.

**Gate PV2a (Magos, mechanical):** the build is clean; "Assert Round-Trips" passes with the influence checks; on a save, "Owe +3 Lunations" raises the castle's province by 8 a lunation to 40 and no further (from 25 to 40 on a fresh cycle), and the Reach lens draws it brighter than the provinces around it; "Province Deed +20" then holds it, and the lens draws its gold edge; "Province Influence" shows each kingdom's value equal to the tile-weighted mean of its provinces.
