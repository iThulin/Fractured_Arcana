# Session log, 2026-09-28: increment 23, road per tile, regrowing sites, supply line

Appended to `docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md` in the Mac tree. Mirrored here.

# Increment 23: the road per tile, regrowing sites, the supply line rework

**1. The road is watched a tile at a time.** The road roll ran once per new
moon for parties still walking; at 4 days a tile, any march that started and
ended between two moons was never rolled. `FieldThreats.RollForStep` now runs
from `FieldMarch.StepDay` as each tile is walked (never on the destination
tile), at most once a march (`FieldParty.InterceptedThisMarch`, reset on
`Order`, round-trip asserted). Stance is read from the tile walked, not the
journey's midpoint. Per-tile odds: 5%, hostile +7, unfriendly +3, friendly
-3, allied -4, escort -2 a member past the first (cap -4), floor 2, cap 40.
Closed-form check against the per-moon table's intent: 12 tiles neutral solo
54.0% clear (was 54.7), 3 tiles 85.7% (83.8), 12 hostile solo 21.6% (22.8),
12 hostile x3 36.8% (36.5). The patrol's delay was `+3 phases` onto tiles
remaining, which the day clock recomputes from distance every step, so it
had cost nothing; it is now 8 days off `TravelDayAccum`. An interception
posts a Sending and, through `WorldClock.StepDay`, stops the pass of time.

**2. Rest sites regrow.** `HarvestSites.cs`: rest sites are marked
harvestable (3 moons) at load, idempotently; `ConsumeWorldPoi` starts the
clock; the new moon restores what is due. Compared against the calendar, not
counted down. Combat, narrative, negotiation and outposts stay one-shot.

**4. The supply line, reworked for the party.** On a field dive the run's
own launch tile no longer counts as an anchor: only real anchors do (the
castle's camp, waystones, secured outposts, cities, the dock, bargained
anchors, active waystations). The party beyond supply pays in RATIONS (band
x1 per step), not Health; the castle keeps paying Hull. Roads still carry
supply. Extraction (`OnSupplyAnchor`) is untouched: a party can still leave
cleanly from where it took the field. Messages no longer say "castle" on a
field run.

**Known sharpness, for play:** a party that takes the field 20+ tiles from
any anchor starts at band 3, paying 4 rations a step off a 40 pack. That is
the rework's intent (the castle and the waystone are how far ground is
reached) and also the number most likely to need softening.

Static verification only; balance deltas unchanged against HEAD on the five
patched tracked files, `HarvestSites.cs` balances, em-dash gates clean.
**In-engine confirm owed:** order a three-tile march in hostile ground a few
times: some are waylaid mid-march, the pass of time stops, the desk has the
Sending. Work a rest site, pass three moons, dive again: it is back. Take the
field on bare ground far from anything: the fringe message fires at once and
rations fall faster; do it beside the parked castle: no drain.
