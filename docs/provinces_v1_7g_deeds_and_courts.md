# Provinces v1, section 7g: slices PV2b-1 and PV2b-2, deeds, the courts and favors

Status: PV2b-1 specified 2026-11-04, 14:46, built and applied on the Windows checkout by 15:12, uncommitted (section 16, as built). PV2b-2 (favors as deeds) built and applied on 2026-11-05 by 00:31, uncommitted (section 17). Follows docs/provinces_v1_7f_desk_and_hud.md. The design is section 7a of docs/provinces_v1.md, rulings PR14 to PR21, approved 2026-11-03 at 16:01. PR22 was ruled on 2026-11-04 at 23:54: keep, as built. PR44 was ruled at the same time: the default. Decisions are in claude/session_log_2026-11-03_provinces_pv2a.md, section 17, and claude/session_log_2026-11-05_provinces_7h_pv2b2.md (D315 to D322).

## 0. Asked

Magos, 14:46, after the 7f screenshots and the list of map follow-ups: "lets go ahead an continue with the provinces work then". Read as: shelve the map follow-ups (kept in the 7f doc, section 9) and build PV2b, the deeds and the diplomacy of section 7a.

## 1. The case against, first

- **PV2b as specified is two slices, not one.** The deeds and the court rules are mechanical and every one has a hook in today's code. Favors as deeds (PR16) do not: a favor called in already has a field effect for each type (a patrol stood down, fuel, a chart packet, safe conduct, an ill word buried, the Court Wizard as retainer), and section 7a never said how its deeds meet them. Building PR16 now means guessing that ruling. So this slice is PV2b-1, and PR16 waits for PR44 (section 14). Confidence: high.
- **The court's standing reaches the land here, which section 7a said diplomacy must not do.** PR18 is the one place it does, and only as a multiplier: no deed, no influence. A Trusted court makes a cleared site worth 15 instead of 10; it never moves a province on its own. Confidence: high that the multiplier stays within 7a's rule.
- **Deeds now feed each other.** A cleared site pays gold, loot and an echo already. The echo raises Regard, Regard raises the court's band and an estate's floor, and the band raises the next deed. The loop is bounded (a band at most x1.5, a floor at most 30, still under the presence cap of 40) and it runs one lunation behind, because echoes land a lunation late. Confidence: moderate that it reads as reward and not as a runaway; the PV2 gate will tell.
- **The lead deed is cheap.** A lead goes when its place is Sighted, often by a camp's lookouts with no walk at all, so +5 can come for nothing more than standing near. It is the smallest deed, once per lead, and leads are scarce. Kept; tune at the gate.
- **Holding gets easier than PV2a's numbers.** From the castle's 40, a Received court needs a site, a contract and a lead (23), or two sites (20); a Trusted court a site and a lead (23). That is the point (section 7b's case against: PV2a alone made the guild weaker), and decay still takes a held province back in six to twenty-six lunations when the castle is away.
- **PR22 is built on its default without a ruling.** Without it, the +4 stability a lunation has not fired since PV2a. One condition, one line to revert (section 10).

## 2. The cut

| Slice | Scope |
|---|---|
| PV2b-1 (this) | Deeds: a site cleared, a settlement contract, a lead resolved. Estates (PR14). Regard floors and ill will (PR15). The court's weight on deeds (PR18). Envoys do not pump (PR19, nothing to build). Betrayal on an Aid intervention (PR20, its first half). Conquest removes the floors (PR21). Stability reads the holds (PR22, its default). |
| PV2b-2 | Favors as deeds (PR16), once PR44 is ruled. |
| PV2c | Held benefits, the province card, opened land joining a province, and now the Patron's estate held for its benefits (PR17), which only means something once benefits exist. |
| PV3 | PR20's second half (provinces gained from a collapse cost a standing step at neighbouring courts), with the collapse rule it depends on. |

## 3. Data

One field: `CourtierState.EstateProvinceId`, the Id of a province of the courtier's realm (a stable id, per the two-struct budget's rule for save data outside WorldData). Empty until assigned. Additive; round-trip asserted in CouncilSaveAssert. Everything else in this slice is derived: the floors, the multipliers, the conquest rule.

## 4. Estates (PR14)

- Each court's courtiers are given the realm's provinces other than the capital, in index order, by their place in the court's list: courtier n gets province n, wrapping round when the court has more courtiers than the realm has provinces. A realm with only its capital puts them all there.
- Only a courtier with no estate, or one naming no province of their realm, is given one. An estate never moves.
- ProvinceInfluence.Sync assigns them, so a fresh cycle has them from its first sync and a legacy court gets them when its save next opens.
- The Seat's estate is the capital, by definition. It carries no floor: the Seat's disposition is CampaignState's sentiment, not a courtier's Regard.

## 5. Floors and ill will (PR15, PR21)

- **The floor.** In a courtier's estate the guild's influence does not fade below 10 for each point of their Regard (Regard +1 to +3: a floor of 10 to 30). With several courtiers in one province, the highest Regard sets it. In the lunation, after the castle's presence and the held neighbours, decay takes a province to `max(value - 2, min(value, floor))`: it stops at the floor, and a province already below its floor does not fade at all. The floor never lifts a province.
- **Ill will.** When a courtier estated in a province has negative Regard, a deed's gain there is halved (after the court's multiplier, rounded half up).
- **Only once the court knows the guild.** Both need contact (CourtState.HasContact). Before it, the council screen shows the courtiers as figures without names or Regard, and a floor would tell the player what the screen hides.
- **Conquest closes the door (PR21).** No floor in a realm whose court is Hostile, or while the guild bids to seize it (an open front against it with PlayerSeizing, after a won Seize intervention). Ill will still halves. Favors owed to the guild already survive an Overthrown Seat: the overthrow changes the archmage's disposition, and nothing takes a favor off the ledger before the cycle ends. Nothing to build there.

## 6. The court's weight on deeds (PR18)

Every positive deed in a realm is scaled by its court's band: Hostile x0.5, Unknown and Received x1, Welcome x1.1, Favored x1.25, Trusted x1.5. A realm with no court (the convergence) x1. Rounded half up: `(amount x percent + 50) / 100`. It applies to every deed through ProvinceInfluence: the three below, PV2a's secured sites and shard vaults, the fronts' Defend and Seize, and the debug deed. Never to the castle's presence, held neighbours, a fall, a seizure or a spread write. This replaces section 7's flat "hostile at half rate".

## 7. Deeds

| Deed | Gain | Where | Hook |
|---|---|---|---|
| A site cleared | +10 | The site's province | A fight won at a world site that the win consumes (ExpeditionManager's victory path; ConsumeWorldPoi now returns the site it consumed). A site that grants a staging point is left out: it counts as secured (+20, PV2a), so a won site is never paid twice. |
| A settlement contract | +8 | The board's city's province | CityContractService.TurnIn, at the city tile the board's id names. |
| A lead resolved | +5 | The place's province | LeadService.AnnounceHeld: a true lead whose place is Sighted, once, as the lead goes. A false lead gives nothing. |

All three go through ProvinceInfluence.Deed, which does nothing while the interval walks (Standing Orders O3b, D204 and D205: before the founding no court hears of the guild and no province moves). As in PV2a, a deed that takes a province across the hold line or the loss line is frontier news, and in the field a site's is also a toast.

## 8. Betrayal (PR20, its first half)

An Aid intervention (spearheading an aggressor's assault) against a realm whose court rates the guild Welcome or better costs 1 Regard with every courtier there, to no lower than -3, with a line in the Herald's Report. Won or lost: the guild marched with the invader either way. The band is read before the Regard falls.

## 9. Envoys (PR19)

Nothing to build: no envoy mission touches influence.

## 10. Stability (PR22, ruled: keep)

A realm where the guild holds at least one province gains the +4 stability a lunation, as one at 40 influence did. One condition in KingdomTickSimulation.Tick (`|| ProvinceInfluence.HoldsAny(world, kid)`). Ruled on 2026-11-04 at 23:54: keep it ("Lets keep the stabilit as built").

## 11. UI

- **The readout** gains one line, hidden when it has nothing to say. Once the court knows the guild: "Estate of Ilse Varn the Marshal (Regard +2). Influence here does not fade below 20."; or "... Deeds here count half." for ill will; or "... The court is Hostile, so no regard protects it." Before contact: "Estate of the Marshal." Then the court's weight, when it is not x1: "Deeds in this realm count x1.25: its court rates the guild Favored."
- **The forecast** gains a reason, EstateFloor: "Next lunation: no change. Ilse Varn the Marshal's regard keeps it from fading below 20.", or "Next lunation: -1, and no lower: ..." when it stops part way. NextLunation stays Tick's own arithmetic.
- **Province Influence** (the guild panel) lists each realm's court band and weight, and each province's estates, floor and ill will.

## 12. Tuning

| Constant | Value | Meaning |
|---|---|---|
| ProvinceInfluence.SiteClearedGain | 10 | A site cleared |
| ProvinceInfluence.ContractGain | 8 | A settlement contract |
| ProvinceInfluence.LeadGain | 5 | A lead resolved |
| ProvinceCourts.FloorPerRegard | 10 | The floor per point of Regard |
| ProvinceCourts.BetrayalRegardCost | 1 | Regard each courtier loses to a betrayal |
| ProvinceCourts.BandPercent | 50, 100, 110, 125, 150 | Hostile; Unknown and Received; Welcome; Favored; Trusted |

## 13. What the numbers mean in play

Each deed at each band, and halved for ill will:

| Deed | Hostile | Received | Welcome | Favored | Trusted |
|---|---|---|---|---|---|
| A site cleared (10) | 5 (3) | 10 (5) | 11 (6) | 13 (7) | 15 (8) |
| A contract (8) | 4 (2) | 8 (4) | 9 (5) | 10 (5) | 12 (6) |
| A lead (5) | 3 (2) | 5 (3) | 6 (3) | 6 (3) | 8 (4) |
| A site secured (20) | 10 (5) | 20 (10) | 22 (11) | 25 (13) | 30 (15) |
| Defend won (15) | 8 (4) | 15 (8) | 17 (9) | 19 (10) | 23 (12) |

- From the castle's 40, a hold takes 20 more: at a Received court two cleared sites, or a site, a contract and a lead; at a Favored court a site and a contract; at a Trusted court a site and a lead. At a Hostile court it takes four sites, or a secured site and two more.
- A friend's estate at Regard +3 stays at 30 when the castle is away. A held province there is still lost below 50; the floor only means it is not lost to nothing.
- The PV2a gate's debug deed of 20 from 40 still holds at any band but Hostile, which gives 10.

## 14. PR44, for PV2b-2 (ruled: the default)

| Id | Question | Recommendation |
|---|---|---|
| PR44 | Favors as deeds (PR16): a favor called in already has a field effect for each type. How do the deeds meet them? | One call-in, two uses where a deed applies: the field effect, or the favor spent as its deed. A Political charter (+20, major +35) and an Intelligence favor (every site Known) land in the province the party stands in, which is the "province of the guild's choice"; a Military favor (+15, the front 10) and an Economic one (+10) in the courtier's estate. Arcane and Passage wait for the font and the castle's hops (PV4); the Economic yield waits for PV2c. **Ruled: the default (2026-11-04, 23:54, "do the one call in with two choices"). Built as PV2b-2 (section 17).** |

## 15. Gate PV2b-1 (Magos, mechanical)

1. The build is clean. Assert Round-Trips passes, with the new province checks (Estates, Court rules, Deeds, Betrayal) and the courtier's estate in the council round-trip.
2. Province Influence lists each realm's court band and weight and every courtier's estate.
3. Clear a hostile site in the field: its province gains 10, at the court's weight, and the readout shows it.
4. Turn in a contract at a city's board: its province gains 8, at the court's weight.
5. Follow a rumor until its place is on the map: +5 there.
6. Point at a friend's estate (a courtier at positive Regard, the court in contact): the readout names them and the floor, and with the castle away the forecast stops there.

The PV2 gate (section 7) still stands: across a lunation's play, at least one decision a turn about which province to work, and parking the castle without deeds never holds a province.

## 16. As built (2026-11-04, 14:46 to 15:12)

Decisions D296 to D305 are in claude/session_log_2026-11-03_provinces_pv2a.md, section 17.

**Files.** Through `Claude outputs/provinces_pv2b/apply_provinces_pv2b.py`: a dry run, then the run, on the Windows checkout. All ten blobs were verified after writing, with LF endings and both CLAUDE.md greps empty; a second run refuses (tested on a copy first).

| File | Change | Blob |
|---|---|---|
| Scripts/Systems/Strategic/ProvinceCourts.cs | new: estates, floors, the court's weight, betrayal, the readout's court line, the report's tags | b4d1467 |
| Scripts/Systems/Strategic/ProvinceInfluence.cs | the three gains; Deed and its interval gate; Sync gives estates; deeds weighed; the floor in the lunation and the forecast; Drift.EstateFloor and its line; the report | d8a6941 to f024a89 |
| Scripts/Systems/Campaign/CouncilState.cs | CourtierState.EstateProvinceId | 49209b6 to 3474f7d |
| Scripts/Systems/Campaign/CouncilSaveAssert.cs | the estate in the courtier round-trip | 6456180 to ea75f43 |
| Scripts/Systems/Verification/ProvinceSaveAssert.cs | Estates, Court rules, Deeds, Betrayal; stray estates on the live world | dc55e3c to d13e301 |
| Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs | ConsumeWorldPoi returns the site it consumed; a site cleared | 2ee0f8c to 2b18da4 |
| Scripts/Systems/Strategic/CityContractService.cs | a contract's deed; TryBoardCenter | 2f80868 to da6cb72 |
| Scripts/Systems/Strategic/LeadService.cs | a lead's deed | c45e9a4 to 0812dbe |
| Scripts/Systems/Strategic/KingdomTickSimulation.cs | stability reads the holds (PR22); betrayal on Aid | 143dd1b to b68b3bf |
| Scripts/Systems/Strategic/StrategicView.ProvinceHover.cs | the readout's court line | 0d88ebd to f7c9d17 |

Beside the script: `tools/influence_port.py` (the mirror, now with ProvinceCourts), `tools/scratch_world.py` (the asserts' scratch world) and `tools/test_pv2b.py`, which runs on the checkout as well as here.

**Changed in the building.**

- **Floors and ill will need contact.** Section 7a did not say so. Before contact the council screen shows a court's people as figures without names or Regard, and a floor on the map would tell the player what the screen hides.
- **Estates are given in Sync, not in CourtGenerator.** Courts are generated with the world, but CourtGenerator never sees the provinces. One rule in Sync serves a fresh cycle and a legacy save alike.
- **The forecast's EstateFloor reason** shows only when the floor stops the fade and the province does not gain. A province below its floor that gains from held neighbours keeps the HeldNeighbors reason.
- **TryBoardCenter is public,** so the assert checks a board's tile without paying a contract into the live save (TurnIn pays its gold to SaveManager.ActiveSave).

**Verification.** No compiler, as before.

- **The mirror.** test_pv2b.py runs AssertEstates, AssertCourtRules and AssertBetrayal step by step, and the deeds' arithmetic. Then 300 randomized cycles: 28,800 province-lunations with courts, estates, Regard, contact, bands, a guild realm and seizing fronts in play, all eight reasons seen, no mismatch between the forecast and the lunation. PV2a's test_influence.py passes unchanged on the extended mirror. test_pv2b.py also passes on the checkout.
- **The lexer and the scope checker** pass all ten files. ExpeditionManager keeps its one pre-existing flag (the lambda's `c`, now at line 9411).
- **Names.** No member collides. Every member the new code calls exists: Interval.Walking, CouncilTick.CourtDisplayName and OfficeDisplay, CourtState.Band, HasContact and StandingScore, CalendarState.CurrentLunation, HeraldReport, Warfront.PlayerSeizing and Closed, LeadService.Prune, KingdomTickSimulation.ApplyIntervention.
- **The leads assert still holds.** A lead's +5 from a scratch value crosses no hold line, so its "one line of frontier news" stands.

**Risks.**

- Not compiled. Errors, if any, are mine.
- AssertDeeds and AssertBetrayal run real game code (LeadService.Prune, KingdomTickSimulation.ApplyIntervention) on scratch cycles. They read the live save only where the game does (the interval store's name) and write nothing to it.
- The weight reaches every deed, PV2a's too: at a Hostile court a secured site now gives 10 and a Defend 8.
- Before contact the multiplier is x1 and no floor applies, so a realm's courtiers matter only once the guild has met them.

**To test (Magos).**

1. Build. Expect no errors. Godot makes ProvinceCourts.cs.uid at the next scan.
2. Assert Round-Trips. Under PROVINCES expect `Estates: PASS`, `Court rules: PASS`, `Deeds: PASS` and `Betrayal: PASS`, and on the live world "every courtier's estate is a province of their realm (0 are not)". Under the council checks, `CourtierState.EstateProvinceId`.
3. Province Influence: each realm's line ends with its court's band and weight; a province that is an estate lists its courtiers, their Regard and its floor.
4. Then Gate PV2b-1, steps 3 to 6 (section 15).

## 17. PV2b-2 as built: favors as deeds (2026-11-05, 00:25 to 00:31)

**The rule (PR16 as PR44 settled it).** One call-in, two uses. Calling in a favor whose type has a deed opens a choice, "Call in the favor": **In the field**, the effect it always had, or **As a deed**, the favor spent in its court's realm. Each use says what it does now (the province by name, the gain after the court's weight) or why it cannot be had. Either use spends the one favor. The ledger's Call In button shows while either can be had; when neither can, the field effect's reason shows, with the deed's after it when they differ. A favor without a deed goes straight to its field effect, as before.

| Favor | As a deed | Where |
|---|---|---|
| Political | A charter: +20 influence, a major favor +35 | The province the party stands in, if it is the creditor's |
| Intelligence | Every unconsumed site there becomes Discovered and Known; the newly found are charted one tile around, and a settlement among them grants its staging point | The province the party stands in, if it is the creditor's; not when every site there is known already |
| Military | +15 influence, and the invasion of the realm falls back 10, never below an Advance of 1 | The courtier's estate (or the realm's capital province when the courtier has none); the open front with the realm as defender nearest to taking it |
| Economic | +10 influence (its supply yield waits for PV2c) | The courtier's estate, or the capital province |
| Arcane, Passage | None yet (the font and the castle's hops, PV4) | |

Every gain is a deed: the court's band weighs it (PR18), ill will in an estate halves it (PR15), and nothing moves while the interval walks or in a world without provinces. Both uses are had only inside the creditor's territory, the field effects' old rule kept for the deed (D316).

**The front is never decided by a favor (D317).** The earlier plan resolved the front through a new public helper in KingdomTickSimulation. A front resolved mid-expedition would run a repulse or a guild seizure outside the lunation tick while a run is open on the same world, so the push stops at an Advance of 1 instead, and only a fight at the front throws an invasion back.

**Files.**

| File | Change | Blobs |
|---|---|---|
| Scripts/Systems/Strategic/FavorDeeds.cs | new: the deeds (HasDeed, Ineligibility, Preview, Describe, Spend) | 0b1af8f |
| Scripts/Systems/Overworld/Expedition/ExpeditionManager.FavorDeeds.cs | new: the choice of use, the deed's eligibility, spending and charting | 3357996 |
| Scripts/Systems/Strategic/ProvinceInfluence.cs | DeedIn: a deed by province index | f024a89 to 2b44505 |
| Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs | the ledger's test reads either use; OnLedgerCallIn opens the choice, the old body is CallInFieldEffect | d3d5fcf to 472d2fd |
| Scripts/Systems/Verification/ProvinceSaveAssert.cs | AssertFavorDeeds | d13e301 to ae8d5e1 |

Applied by `Claude outputs/provinces_pv2b2/apply_provinces_pv2b2.py` (blob-checked; a dry run, the run, a second run that refused). Not compiled (no compiler reaches either shell); the files passed the lexer, the scope check and the duplicate member check across the class's partials. The assert runs in Godot only and has not been run.

**Gate PV2b-2 (Magos, mechanical).**

1. Build. Expect no errors.
2. Assert Round-Trips. Under PROVINCES expect `Favor deeds: PASS`.
3. In the field, inside the territory of a court that owes the guild a Political favor: open the Ledger, Call In. The choice shows both uses; As a deed names the province you stand in and the gain. Spend it, and the province readout shows the gain.
4. A Military favor, with an invasion of that realm open: the estate gains and, back on the strategic map, the front's bar has moved 10 toward its defenders.
5. An Arcane or a Passage favor goes straight to its field effect, with no choice.
