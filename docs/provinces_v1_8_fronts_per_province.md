# Provinces 8: slice PV3, fronts per province

Status: proposed 2026-11-05 at 14:56 (an earlier copy said 15:30, a slip). Rulings PR51 to PR60 ruled on their defaults at 15:05 (section 10). Slice PV3a built and applied the same afternoon, uncommitted; Gate PV3a passed at 16:01 (section 12). Slice PV3b, the annexation of land no one rules (PR11), built on the defaults PR61 to PR66 and applied at 16:20, uncommitted; Gate PV3b pending (section 13). Section 8 of docs/provinces_v1.md, which ruled the direction (P3, PR6, PR10, PR11); this doc is the slice: what the code does today, the rules in full, the data, the cut into PV3a and PV3b, and the gate.

## 0. Asked

Magos, 14:46, after Gate PV2c: "Everything passed the tests. Go ahead and continue." The build order (main spec, section 15) has PV3 next: fronts per province.

Magos, 15:05: "Defaults and continue." PR51 to PR60 ruled on their defaults, and PV3a built (section 12).

Magos, 16:01, after Gate PV3a: "ok it works, let go ahead and continue building out this path." PV3b built on the defaults PR61 to PR66 (section 13).

## 1. The case against, first

- **The PV2 feel gate has not been played.** PV2c's gate was mechanical. Whether holding a province is a decision a turn (the main spec's Gate PV2) is still unknown, and PV3 changes the strategic layer under it again: provinces change hands, influence drops to 0 where an aggressor takes one, new ground opens. If PV2 feels like waiting, PV3 will hide why. Mitigation: PV3a touches no influence rule except a change of hands, and the PV2 gate can be played on PV3a's build with the debug levers. Confidence that building on an unplayed PV2 is acceptable: moderate.
- **Wars get slower, and kingdoms may stop falling.** A cycle is 12 lunations. Today a front opens at 15 and gains about 16 a lunation (base 6, plus 10 for each step the aggressor leads on corruption), so a whole kingdom falls in six lunations, four when the aggressor leads by two steps. Walking province by province, a capital one province behind the border falls after two provinces and one two behind after three. With the next province starting at 60 (PR52) that is nine and twelve lunations at 16 a lunation, six and eight at 26: wars half again to twice as long, and a war that opens late in a cycle will not reach a capital two provinces in. That is partly the point (the player gets time to stand where it matters), but the collapse rule may fire once a cycle or not at all, and the gate has to watch it. Confidence in the pacing: low until the gate.
- **"Who rules here" has many readers.** The tile's home kingdom (`WorldTile.KingdomId`) answers it in at least fifteen places: four threat rolls, the readout, the card, the place card, every lens, the realm ink, caches, postings, the 3D expedition's patrols and encounter pools. Every reader left on the home realm after PV3 is a quiet bug: an occupier's patrols rolled with the old court's stance. PR57 draws the line: the strategic layer reads the ruler; the 3D expedition keeps the home realm until PV5.
- **The guild gains land that nobody contests.** A Seize, a collapse and a neutral claim make provinces the guild's own, and no kingdom opens a front against the guild in PV3 (the player starts the player's wars, as today's cache siege guard already says). Guild land is then a safe bank of held benefits. Mitigation: sovereignty is rare (each route costs a war, a Hostile court or a 60-influence campaign in a vacuum), and wars against the guild's land belong with the Keeper (PV6) or a slice of their own.
- **Legacy saves keep the old model.** A kingdom that fell whole before PV3 keeps ticking under its new faction, as it does today; a fall after PV3 collapses. A save that straddles the change reads two ways. Mitigation: open fronts migrate (section 7), and a fresh cycle is consistent from the start.
- **More news.** Every province taken is a line. Mitigation: one front per defender and one province at a time, so a war is one line a few lunations apart.

Why proceed anyway: P3 is ruled, and today a fall is invisible on the map (section 2): the Political lens draws home kingdoms, so a conquest changes no colour. The gate the main spec set for PV3 ("a war reads as a line moving across named provinces, and the player can see where to stand to stop it") cannot pass on the whole-kingdom bar, and PV4's castle hops need provinces that change hands to mean anything.

## 2. Today

**The kingdom tick** (`KingdomTickSimulation.Tick`, each new moon, after `ProvinceInfluence.Tick`):

- Stability drifts (corruption erodes it; a realm where the guild holds a province steadies, PR22; supplies steady or starve it).
- Border pressure builds against a kingdom from each neighbour that leads it on corruption (18 a step, 14 more when the target is below 30 stability), and from supply envy (`SupplyCacheSystem.TickPressure`). Neighbours are kingdoms whose tiles touch.
- At 60 pressure a front opens from the neighbour pressing hardest, if the defender has no open front: one front per defender, not per pair (`HasOpenWarfrontFor`). It opens at 15.
- **The front's place** (`FindFrontAndStronghold`): the first defender tile, scanning the map row by row, that touches the aggressor (the focus, where a party deploys), and a stronghold 2 to 3 hexes into the aggressor's land, reachable on foot (the objective). Row order means the focus sits on the northernmost stretch of the border, whatever the war is about.
- **Each lunation** the front gains 6, plus 10 for each corruption step the aggressor leads by, plus 8 if the defender is below 30 stability, less 8 where the guild's influence at the focus (or the kingdom's) is 40 or more, less 10 if the aggressor no longer leads, plus the aggressor's supplies over 25, less the defender's.
- **At 100 the whole kingdom falls** (`FallToAggressor`): its ControllingFactionId becomes the aggressor's faction, its stability 20, the guild's influence in every province of it 0, and its archmage's sentiment -15. The kingdom keeps ticking as before, ruled by its new faction, and can be invaded again.
- **At 0** the invasion is repelled (stability +10, sentiment +8), or, if the guild won a Seize there (`PlayerSeizing`), **the whole kingdom passes to the guild** (`SeizeForGuild`): faction "guild", influence 100 in every province, sentiment -12. Its court is untouched.
- **Interventions** (`ApplyIntervention`, on a party's return): Defend and Seize swing the front 45 their way on a win, 20 against on a loss; Aid the reverse, and Aid costs Regard at a welcoming court (PR20's first half).
- **Cache sieges** reuse the Warfront record for one supply cache and resolve in `SupplyCacheSystem`; a cache's controller is a kingdom id or "guild".
- **Who else touches a front:** the Hold the line posting (`FieldPostings`, finds its front by id each moon), the Military favor's push (`FavorDeeds`), espionage sabotage (`ShadowTick`), the Concordat (`Statecraft`), the 3D intervention (the focus and the stronghold), and the debug lever Prime Warfront.

**What the map shows.** The Political lens and both inks draw the home kingdom (`WorldTile.KingdomId`): a conquest changes no colour and no border. The readout names a province's realm by its kingdom's ruling faction, so after a fall every province of the fallen kingdom reads as the victor's. A front is a red marker at its focus with its Advance.

## 3. The rules

### 3.1 Who rules a province (PR51)

A province has a ruler: its own kingdom by default, another kingdom after a conquest, the guild, or no one. The ruler is a kingdom, not a faction, because everything a war touches is a kingdom's (stability, supplies, corruption, its court, its stance toward the guild); a faction is read through the ruling kingdom, as today. The ruler decides:

- which kingdom's border a front crosses, and which provinces it takes next;
- which court's stance applies where the castle camps, a party walks or a posting stands (PR57);
- who harvests the province's caches (PR58);
- the colour and the borders the Political lens draws (PR59);
- whether influence decays there (the guild's own land does not, as a guild-ruled kingdom's does not today).

A kingdom's home provinces are still its own for everything else: its court, its estates, the influence derived for it, PR22's stability.

### 3.2 A front walks (PR52, PR53)

- **Opening** is today's rule: pressure 60, one front per defender, opening at 15. The front contests one province: the defender's province bordering one the aggressor rules that lies nearest the defender's capital on the province graph; ties go to the longer shared border, then to the lower index (PR53). Neighbours for pressure are now kingdoms whose ruled provinces touch, so a conqueror borders what it conquered.
- **Its place:** the focus is the contested province's tile on that shared border nearest the province's seat; the stronghold is sited from it as today, in the aggressor's ground. The marker, the intervention dialog and the 3D window keep working off the focus and the stronghold.
- **Each lunation** the Advance moves by today's arithmetic, with the influence relief read in the contested province.
- **At 100 the province is taken:** its ruler becomes the aggressor, the guild's influence there drops to 0 and its hold with it (PR54; "Your hold there is lost." when it was held), and caches its old ruler held pass to the new one (PR58). If it was the defender's capital, the kingdom falls (3.3). Otherwise the front moves on to the next province by the same rule, at Advance 60: an army that has just won carries its momentum (PR52). With no province left to reach (the rest are islands), the war ends with what was taken.
- **At 0** the invasion is thrown back and the war ends. The aggressor keeps what it took (PR52). A later war can run the other way and take it back by the same rules.
- **Interventions** are today's, on the contested province. A party that returns after its front has moved on to another province finds "the front has moved on", as one that finds its front already closed does today, and the swing is not applied.

### 3.3 A kingdom falls with its capital (P3, PR6, PR55)

When the capital province is taken, the collapse rule, as ruled on 2026-11-03:

1. The aggressor keeps every province it took, the capital among them.
2. The guild rules each remaining province of the fallen kingdom that it holds (60 or more): no Seize, so no hostility from the fallen kingdom.
3. Every other remaining province goes to no one.
4. The fallen kingdom stops ticking: no stability, no pressure, no front as a defender or an aggressor. Its ControllingFactionId becomes the aggressor's faction, as today, so older readers see the victor. Its court and its courtiers stay (a court re-spec is not PV3's).
5. **PR20's second half:** when the guild gains provinces this way, the aggressor's court and every court whose realm borders a province the guild gained lose one standing step (3 points of StandingPenalty), once each per collapse.
6. The archmage's sentiment -15, as today's fall; one line of news names what went where.

A front whose aggressor falls in another war closes ("the invasion collapses with its realm").

### 3.4 The guild's Seize, per province (P2, PR56)

A won Seize still sets the bid (`PlayerSeizing`). When that front is driven to 0, the guild rules the contested province (influence 100, held), the war ends, the archmage's sentiment -12 as today, and the defender's court turns Hostile (its StandingPenalty raised until its score is -6), which P2 asks for ("turns that kingdom hostile") and today's code never did. A seized capital fells the kingdom, by the collapse rule with the guild as the taker.

### 3.5 Neutral provinces and the guild's claim (PR10, PR60)

A province that goes to no one has no court's stance, no kingdom tick and no front against it. Its influence keeps the usual rules (presence, deeds, decay). **The guild claims it by holding it** (PR10, ruled 2026-11-03): reaching 60 there makes it the guild's, with no Seize and no hostility. Annexation by neighbouring kingdoms (PR11) is PV3b (section 13).

### 3.6 Where the ruler is read (PR57, PR58, PR59)

| Reader | Reads today | PV3a |
|---|---|---|
| CastleThreats (the camp) | the tile's home kingdom | the ruler; neutral ground with no stance modifier; the guild's own land as Allied |
| FieldThreats, PostingThreats, SortieThreats | the tile's home kingdom | the same |
| The readout and the card | the home kingdom's faction, its stance | a ruler line ("Taken by Veyra in lunation 7", "The guild rules it", "No one rules it since Ostmark fell"); the stance of the ruler; the card's front line already reads the contested province's front |
| The place card | the tile's kingdom's faction | the province and its ruler |
| The Political lens, the realm ink, the province ink | the home kingdom | the ruler: an occupier's colour, the guild's gold, neutral grey; the realm ink between different rulers, the province ink inside one ruler's land |
| Caches | their own controller | a cache its province's old ruler held passes to the new one; to no one in a neutral province; caches of the guild or a third realm stay theirs |
| The Hold the line posting | the front by id | it stands down when the front moves on from its tile |
| The 3D expedition (patrols, encounter pools, the stride's realm, the warfront overlay) | the home kingdom | unchanged until PV5 |
| Influence: derivation, PR22, estates, the court's weight | the home kingdom | unchanged |

## 4. Data

| Field | Where | Why |
|---|---|---|
| `ControllerId` (string, "") | Province | Its ruler: "" for its own kingdom, a kingdom id, "guild" or "neutral". Additive |
| `ControlSinceLunation` (int, -1) | Province | When it last changed hands, for the readout and the card. Additive |
| `ProvinceId` (string, "") | Warfront | The contested province, by Id (the stable-id rule). "" for a cache siege. Additive |
| `PendingWarfrontProvinceId` (string, "") | CycleState | The province a party deployed to defend or take, so a front that moved on is not swung |

All additive, round-trip asserted, no version bump. A province's ruler is read through one helper (ProvinceControl), which also answers for legacy realms (section 7).

## 5. On the map

- **Political lens:** each province in its ruler's colour (the conqueror's kingdom colour, the guild's gold, neutral grey). A war reads as one colour moving into another, a province at a time.
- **Inks:** the heavy realm ink follows rulers, so a border moves when a province is taken; the dashed province ink stays inside one ruler's land.
- **The readout and the card:** the ruler line; the card's front line (built in PV2c) names the contested province's front; the warfront dialog adds the province ("Front: North Weald, Ostmark").
- **News:** "War breaks out: Veyra presses into North Weald, Ostmark." "Veyra takes North Weald from Ostmark. The front moves on to Crownland." "Ostmark falls with Crownland. Veyra keeps 3 provinces; the guild rules West Fields, which it held; 2 go to no one." "★ The guild takes North Weald from the war; Ostmark's court turns Hostile." "★ No one ruled East Fens; the guild's hold makes it the guild's."
- **Reports:** Province Influence adds each province's ruler and each open front's province.
- **Debug:** a "Push Front +40" lever beside Prime Warfront, so the gate need not wait out lunations.

## 6. Constants

| Constant | Value | Meaning |
|---|---|---|
| FrontMomentumAdvance | 60 | Where the front starts on the next province after taking one (PR52) |
| CollapseStandingStep | 3 | StandingPenalty a court takes when the guild gains provinces from a collapse (PR55) |
| HostileScore | -6 | The score a Seize leaves the defender's court at (PR56) |

Today's front numbers (open at 15, base 6, 10 a corruption step, swings 45 and 20) are unchanged.

## 7. Legacy saves

- **Open fronts** get their province on the first tick: the defender's province at the focus if there is one, else by PR53. The focus and the stronghold stay where they are until the front next moves.
- **Kingdoms that fell whole before PV3** keep today's model: their provinces read "" (their own kingdom, now ruled by the victor's faction) and they keep ticking. PV3's rules apply to falls from now on.
- **Kingdoms the guild seized whole** read as the guild's on every province (the helper treats a "" province of a guild-ruled kingdom as the guild's), so nothing changes for them.

## 8. The cut

| Slice | Scope |
|---|---|
| PV3a (this build) | Rulers on provinces; fronts that walk; the capital's fall and the collapse rule with PR20's second half; Seize per province; the guild's claim of a neutral province (PR10); the readers of section 3.6; the map, the news, the report and the debug lever; asserts |
| PV3b | Annexation of neutral provinces by neighbouring kingdoms (PR11), and whatever the PV3a gate shows (built: section 13) |
| Later | Wars against the guild's own provinces (with the Keeper, PV6, or a slice of their own); the fallen kingdom's court |

About eighteen files: a new ProvinceControl.cs and KingdomTickSimulation's front lifecycle carry the rules; Province, Warfront and CycleState the fields; ProvinceInfluence the claim, the per-province sovereignty and a silent per-province setter; the four threat rolls, the readout, the card, the place card and the warfront dialog the ruler; WorldAtlas3D and its provinces partial the lens and the inks; SupplyCacheSystem the caches; FieldPostings the posting; StrategicDebug and the debug panel the lever; ProvinceSaveAssert (or a FrontsSaveAssert beside it) the checks.

## 9. Gate PV3a (Magos)

Mechanical:

1. Assert Round-Trips passes, with the fronts checks: the fields; the next province; a province taken moves the front at 60; a capital taken runs the collapse (the aggressor keeps its takings, the guild rules what it held, the rest go to no one, the standing steps); a repelled front keeps its takings; a Seize per province and the Hostile court; the neutral claim at 60; caches following; the threat rolls reading the ruler.
2. Prime Warfront, Owe +1 Lunation: a front opens on a named province nearest the capital; its card shows the front.
3. Push Front +40 until the province is taken: the news line, the Political lens draws it in the aggressor's colour, the realm ink moves, and the front's marker stands on the next province.
4. Push through the capital: the collapse line; the rest of the realm turns grey, and a province the guild held turns gold.
5. Work a neutral province to 60: the guild rules it.

By eye: across a few lunations of play, a war reads as a line moving across named provinces, and it is clear where to stand to stop it (the main spec's Gate PV3).

## 10. Rulings (ruled 2026-11-05, 15:05: the defaults)

Each ruling is its Default column (Magos: "Defaults and continue").

| Id | Question | Default | Other ways |
|---|---|---|---|
| PR51 | Who rules a province: a faction (the main spec's ControllerFactionId) or a kingdom? | A kingdom, or the guild, or no one; the faction is read through the ruling kingdom | A faction id: wars between faction blocs, and the lens needs a faction palette |
| PR52 | How a front walks | One contested province at a time; taken at 100; the front moves on at 60; repelled at 0 ends the war, and the aggressor keeps what it took | The next province at 15 (a capital one province in falls after twelve lunations, not six); at 40 (ten); one province per war (falls almost never happen in a cycle); the defender takes the last province back when repelled |
| PR53 | Which province, and where on it | The defender's province bordering the aggressor's that is nearest the defender's capital; ties: the longer shared border, then the lower index. The focus on that border nearest the province's seat | The longest shared border (a broad front); the province the guild has least influence in |
| PR54 | The guild's influence when a province changes hands | To 0 when an aggressor takes it (as a fall does today, for that province only); 100 when the guild takes it | Influence survives conquest (the guild's standing is with the people), so a province can stay held under an occupier |
| PR55 | The collapse, as built | PR6 as ruled; the fallen kingdom stops ticking and keeps its court; PR20's second half: one standing step (3) at the aggressor's court and each court bordering a province the guild gained, once per collapse | A step per province gained; the fallen kingdom's court dissolves |
| PR56 | Seize, per province | The contested province to the guild at 0, the war ends, the defender's court turns Hostile (P2), sentiment -12; a seized capital fells the realm | Keep today's court (sentiment only); a Seize leaves the war running against the next province |
| PR57 | Who rules where you stand | The strategic layer reads the ruler (section 3.6); neutral ground has no stance; the guild's own land reads as Allied; the 3D expedition keeps the home realm until PV5 | The expedition too (patrols, encounter pools), now |
| PR58 | Caches when a province changes hands | Caches its old ruler held pass to the new one; to no one in a neutral province; the guild's and third realms' stay theirs | Caches never follow (only sieges move them, as today) |
| PR59 | The map | The Political lens and the realm ink draw rulers; the province ink stays inside one ruler's land | Keep the home realms on the Political lens and show rulers only on the readout and the card |
| PR60 | The cut | PV3a as section 8, with PR10's claim; annexation (PR11) in PV3b; wars against the guild later | Annexation in PV3a too (a larger first build, no lasting grey provinces between the slices) |

## 11. Not in PV3a

- Annexation of neutral provinces (PR11): PV3b, built (section 13).
- Fronts against the guild's own provinces.
- The 3D expedition reading the ruler (PR57): PV5.
- The fallen kingdom's court and archmage beyond today's sentiment.
- The castle on the province graph (PV4).
- A rim or hatching on contested provinces: the colours and the marker first; add it if the gate cannot read the war.

## 12. PV3a as built (2026-11-05)

Ruled 15:05 (Magos: "Defaults and continue"): PR51 to PR60 on their defaults. Built the same afternoon and applied on the Windows checkout at 15:45 through `Claude outputs/provinces_pv3a/apply_provinces_pv3a.py` (dry run, run, a second run refused; both em dash greps empty). Uncommitted, on top of the Guild screen's parts A and B and PV2c. Decisions D365 to D377 are in claude/session_log_2026-11-05_provinces_pv3.md.

**Gate PV3a passed** at 16:01 (Magos: "ok it works, let go ahead and continue building out this path"). The report did not itemize the steps.

### 12.1 Files

New, dropped in whole:

| File | Blob | What it carries |
|---|---|---|
| Scripts/Systems/Strategic/ProvinceControl.cs | 508afde | Who rules a province: RulerOf (ControllerId, else the home kingdom, else the guild for a realm it seized whole before PV3), KingdomAt and StanceAt for the threat rolls, KingdomFallen, SetRuler (stamps the lunation; the caches follow), ClaimNeutral (PR10), TurnHostile (PR56), StandingStep (PR55), the report's tag |
| Scripts/Systems/Strategic/KingdomTickSimulation.Fronts.cs | c723c43 | The fronts: realms border by the provinces they rule, the contested province and where it stands (PR53), legacy fronts, the relief in the contested province, a province taken and the front moving on (PR52, PR54), the collapse (PR6, PR55), Seize per province (PR56), a party finding the front moved on, the asserts' hooks, the debug push |
| Scripts/Systems/Strategic/StrategicView.Rulers.cs | 03c3420 | The ruler in the view's words: the readout's note, the card's ruler line, the place card's note, the warfront drawer's province and bar |
| Scripts/Systems/Strategic/WorldAtlas3D.Rulers.cs | 1f3035a | The map's rulers (PR59): read once a rebuild; a kingdom's colour, the guild's gold (UITheme.Gold darkened 18 percent), grey for no one (0.47, 0.46, 0.44) |
| Scripts/Systems/Verification/ProvinceSaveAssert.Fronts.cs | d2b3d10 | The fronts asserts (12.4) |

Edited surgically, blob before and after:

| File | Blobs | Change |
|---|---|---|
| Province.cs | a8a53c5, f79e4e5 | ControllerId, ControlSinceLunation |
| Warfront.cs | f6c1bff, 6198cc9 | ProvinceId; the resolutions "halted" and "collapsed" |
| CycleState.cs | a26ac43, 9105119 | PendingWarfrontProvinceId |
| KingdomTickSimulation.cs | b68b3bf, 4ab8be3 | Partial; the tick borders by rulers, skips fallen realms and never lets the guild's realm press; a new front contests a province; the relief reads it; ResolveWarfront hands province fronts to the partial; ApplyIntervention checks the province the party went to |
| ProvinceInfluence.cs | ff4112f, af0e534 | The guild's own province does not fade; a hold claims land no one rules; SetProvince; the report lists rulers and open fronts |
| SupplyCacheSystem.cs | 72f6636, f626d8e | FollowProvince (PR58); "no one" as a cache's holder; neighbours by rulers for envy; a fallen realm lays no sieges |
| FieldPostings.cs | 21107e0, 1a10b21 | Hold the line stands down when the front moves on from its tile |
| CastleThreats.cs, FieldThreats.cs, PostingThreats.cs, SortieThreats.cs | d05ce5a, c08c4e7; 34991a4, f1e20d9; f95dde0, 01d9d8c; becb5a5, d2a38c0 | The ruler's kingdom and stance (PR57); the wilds keep each roll's old odds |
| StrategicView.cs | 657b659, 2c94c1b | The pending province set and cleared; the drawer's Front and Advance lines; the place card's note |
| StrategicView.ProvinceHover.cs | 916b0fc, e009dc3 | The note on the kind line; the stance is the ruler's; a realm fallen with its capital named by its own name; the Political key |
| StrategicView.ProvinceCard.cs | fed6c16, 9464e59 | The ruler line in place of "Controller: it follows its realm." |
| WorldAtlas3D.cs, WorldAtlas3D.Provinces.cs | 50e139c, ea9ad24; 5f678ce, 24e5f6a | The lens colours by ruler; the realm ink between rulers; the province ink inside one ruler's land |
| StrategicDebug.cs, DebugToolsPanel.cs | e8c01bb, 926da72; 3f3466e, a920d88 | Push Front +40 beside Prime Warfront |
| ProvinceSaveAssert.cs | 082ebbb, c2219e9 | Partial; AssertAll runs the fronts asserts |

### 12.2 Where the build settled what the spec left open

- **A Seize's Hostile turn gives the court contact** (D366). A court that has never met the guild reads Unknown whatever its score, so raising the penalty alone would leave it Unknown, and stance Neutral. TurnHostile sets HasContact as well, so the band reads Hostile, as P2 asks.
- **A seized capital costs the archmage both lines** (D367): -12 for the Seize and -15 for the fall, each rule as written. If that reads too harsh in play, the fall's -15 can be dropped when the guild is the taker.
- **The war's aggressor loses PR55's step when the guild took the capital too** (D368): the guild still gained land from that war's collapse.
- **A realm the guild rules never presses as an aggressor** (D369). Today's tick let a realm under the guild's faction open fronts on its own, a path by which the guild could gain kingdoms with no player act. Ruled adjacency already keeps the guild's provinces out; the tick's guard covers worlds without provinces.
- **The relief reads only the contested province** (D370), not the kingdom's mean, per section 3.2. A front without a province keeps today's reading.
- **News order and words** (D371): a taking's line goes before the cache lines it causes; a cache that passes to no one "answers to no one now".
- **Two new ends** (D372): "halted" when nothing more of the defender lies within the aggressor's reach, and "collapsed" for a war whose realm on either side fell; a fallen realm's own cache sieges lift with it.
- **A legacy front whose focus is not on the defender's ground is sited afresh** (D373) on the province PR53 picks; one whose focus is keeps its focus and stronghold, as section 7 says.
- **The readout and the card** (D374): the ruler note ends the kind line ("A lowland province of House X. Taken by House Y in lunation 7."); the stance line is the ruler's, and reads "No court's stance here" on the guild's own land and on land no one rules; the card's ruler line replaces the PV2c placeholder; the place card adds the note; a realm fallen with its capital is named by its own name, since its faction is now the victor's.
- **The map's colours** (D375) as in 12.1. Rulers are read once a rebuild, so a taking shows when the map next loads; Push Front +40 reopens it (D376).

### 12.3 Pacing as built

Unchanged from section 1: open at 15, about 16 a lunation at a one-step corruption lead, the next province at 60. A war takes its first province in about six lunations and each next one in about three. A capital on the aggressor's border is contested at once (the scratch world's eastern Crownland is one), so such a realm can fall to one province's war. The gate watches whether that is too quick.

### 12.4 The asserts (Assert Round-Trips, provinces report)

Six lines, with expectations fixed before the build by a Python mirror of the rules on the scratch world (`Claude outputs/provinces_pv3a/tools/fronts_port.py`):

- **Front fields:** the four fields round-trip and default on legacy JSON.
- **Rulers:** the home court's stance; the taker's Hostile court; the guild's own land Allied with no kingdom; land no one rules Neutral; water as the caller's wilds; a realm the guild seized whole reads as the guild's, standing; neighbours by ruled provinces.
- **Walking front:** a legacy front contests the province at its focus and keeps it; the east's war opens on Southeast Fields at 15 (as near the west capital as Northeast Fields, 33 border edges to 30), focus (23,22), stronghold (24,20); at 100 the east takes it in lunation 5, the guild's hold there goes with the news, the west's cache passes to the east while the guild's and a third realm's stay, and the front moves on to Crownland at 60 with the bid cleared, focus (12,16), stronghold (15,15); a party that went to Southeast Fields finds it moved on, one that went to Crownland swings it 45; at 0 it is thrown back at Crownland and the east keeps its taking; the report names the ruler.
- **Collapse and claim:** with Southeast Fields the east's and South Fields a third realm's, the next war contests the capital; taking it fells the west: the east keeps two provinces, the guild rules North Fields and Far South Fields, Northeast Fields goes to no one, the third realm keeps its own; the west's faction is the east's; one step at the east's court and the third realm's, none at the fallen court; the west's own war closes; caches follow; the fallen west borders no one and a lunation passes it by; land no one rules fades, a deed that holds it makes it the guild's, which does not fade, and its cache comes too.
- **Seize:** a won bid on Southeast Fields driven to 0 makes it the guild's at 100, ends the war, turns the west's court from Favored to Hostile at -6 with a Herald's line, and the rest of the west stands.
- **Seized capital:** a war of the west on the east contests the east's Crownland at once; a won Seize there fells the east with the guild as taker: East Fields, which the guild held, is the guild's, the other four go to no one, the east's faction is the guild's and its court Hostile, and the west's court loses one step.

No C# compiler was available, so the build was checked by the structural lexer and the scope checker on all 24 files, by member names traced against every partial on the device, and by the apply script on a fake checkout. The first real proof is Godot's build plus Assert Round-Trips.

### 12.5 Running Gate PV3a

1. Settings, Developer, VERIFICATION, Assert Round-Trips: the six lines of 12.4 PASS.
2. STRATEGIC MAP & COURT: Prime Warfront, then Owe +1 Lunation, then open the map. The news reads "War breaks out: X presses into <province>, <realm>." The red marker stands in that province; its card shows the front; the warfront drawer's Front line names the province.
3. Push Front +40 (the map reopens each time) until "X takes <province> from <realm>. The front moves on to <next>." The Political lens draws the province in X's colour, the heavy ink moves round it, the marker stands on the next province, and the readout says "Taken by X in lunation N."
4. Push through the capital: "<realm> falls with Crownland. ..." The rest of the realm turns grey, and a province the guild held turns gold.
5. Work a grey province to 60 (deeds, or the castle there and VERIFICATION's Province Deed +20): "No one ruled <province>; the guild's hold makes it the guild's." It turns gold.

The lever pushes the first open war in the list; with several open, its line in the log names it. By eye, over a few lunations of play: a war reads as a line moving across named provinces, and it is clear where to stand to stop it.

## 13. PV3b as built (2026-11-05): annexation of land no one rules

Asked: Magos, 16:01, after Gate PV3a: "ok it works, let go ahead and continue building out this path." PR11 (ruled 2026-11-03) says how kingdoms take land no one rules: an annexation bar per neutral province, each neighbouring kingdom adds to it each lunation, and the first to fill it takes the province. Its numbers had never been ruled. They are PR61 to PR66 below, built on their defaults without a ruling pass so the path could continue; change any at the gate. Every number is a constant in one file (KingdomTickSimulation.Annex.cs), so a change is one line.

Applied on the Windows checkout at 16:20 through `Claude outputs/provinces_pv3b/apply_provinces_pv3b.py` (dry run, run, a second run refused; both em dash greps empty). Uncommitted, on top of PV3a. Decisions D378 to D385 are in claude/session_log_2026-11-05_provinces_pv3.md.

### 13.1 The case against, first

- **The numbers were not ruled.** Building on defaults that nobody approved risks a gate spent arguing pace. Mitigation: the defaults sit in one file of constants, and the gate's lever (Push Annex +40) makes any pace testable in a minute. Confidence that the defaults are close: low until play.
- **The vacuum may close before the guild can move.** A realm bordering a grey province with two of its own fills the bar in four lunations, with four in three. The guild's claim needs 60 influence there, and the castle's presence alone stops at 40. So a player who did not prepare before the capital fell will usually lose the race. That is PR11's intent ("the guild can see it coming and position the castle and its influence before the capital falls"), but if play shows the race is never winnable, PR61's pace or PR62's relief is the lever.
- **The winners of wars get bigger again.** Annexation mostly rewards the conqueror, since it borders the fallen realm's grey land on every side it took. Snowballing realms are the risk; the gate watches whether one realm swallows a region within a cycle.

### 13.2 Rulings PR61 to PR66 (built on their defaults, not yet ruled)

| Id | Question | Default, as built | Other ways |
|---|---|---|---|
| PR61 | The pace | Each lunation every kingdom ruling a province that borders the grey province adds 20 to its own bar, and 5 more for each further province of its own that borders it; the bar is full at 100 | A flat 25 for any bidder; a pace scaled by the bidder's stability or supplies; one bar shared by all bidders |
| PR62 | The guild's say | Where the guild's influence in the province is 40 or more (where the castle's presence stops), every bar gains 10 less; the guild's claim at 60 (PR10) still comes first, since the influence tick runs before the kingdom tick | No relief; relief scaled with influence; a held province freezes the bars |
| PR63 | The race | The first full bar takes the province. When several fill in one lunation: the one that would go furthest, then the most borders, then the lower id. A kingdom that no longer borders the province loses its bar, and any change of hands clears every bar | A bidder that stops bordering keeps its bar and lets it fade; the province is split |
| PR64 | What an annexation does | The kingdom rules the province from that lunation; the caches no one held there pass to it (PR58); the guild's influence there is untouched (no force was used) and no court's standing moves. The news: "X moves to annex P, which no one rules." on a bid's first lunation, then "X annexes P, which no one ruled." | Influence halves; the annexer's court cools toward the guild by the guild's influence there |
| PR65 | What the player sees | The note on the readout, the card and the place card: "No one rules it since Ostmark fell in lunation 9. House Veyra will annex it in about 3 lunations unless the guild holds it first (bars of 100: House Veyra 25, Lostmere 20)."; it adds "The guild's influence here slows them." at 40 or more, and reads "No realm borders it to annex it." when none does. The Province Influence report tags the province ", annexing: Eastreach 25, Lostmere 20". No new mark on the map | A hatched rim on grey provinces in a race; a bar on the card |
| PR66 | The gate's lever | Push Annex +40 beside Push Front +40: of the provinces no one rules, the bid furthest along gains 40 and settles at once; the map reopens | A per-province lever on the card |

### 13.3 Files

New, dropped in whole:

| File | Blob | What it carries |
|---|---|---|
| Scripts/Systems/Strategic/KingdomTickSimulation.Annex.cs | a52a697 | The constants; AnnexBids (who bids, at what bar, with what gain); AnnexForecast (the lunation's rule run forward); TickAnnexation (one lunation, simultaneous); Annex; DebugAnnex |
| Scripts/Systems/Verification/ProvinceSaveAssert.Annex.cs | 6cc940b | The annexation asserts (13.6) |

Edited surgically, blob before and after:

| File | Blobs | Change |
|---|---|---|
| Province.cs | f79e4e5, 10a24ec | `Annexation` (kingdom id to bar, empty for every province someone rules) |
| KingdomTickSimulation.cs | 4ab8be3, 5735a20 | Tick runs TickAnnexation where fronts walk, before the fronts advance |
| ProvinceControl.cs | 508afde, 4bad6c8 | SetRuler clears the bars on a change of hands; the report's tag lists the bids |
| StrategicView.Rulers.cs | 03c3420, 09c6bd1 | AnnexNote on the neutral ruler note (readout, card, place card) |
| StrategicDebug.cs, DebugToolsPanel.cs | 926da72, 164b334; a920d88, 149432a | Push Annex +40 |
| ProvinceSaveAssert.cs | c2219e9, a5e4849 | AssertAll runs AssertAnnexation after the fronts asserts |

### 13.4 Where the build settled what the rulings left open

- **One lunation is simultaneous** (D379): every bid is read before any is settled, so a province annexed this lunation does not add a border to a bid on its neighbour until the next.
- **Order in the new moon** (D380): the guild's hold claim (ProvinceInfluence.Tick) runs first, then the kingdom tick, where annexation runs before the fronts advance. So land a fall leaves to no one is first bid for the lunation after the fall.
- **Who may annex** (D381): a kingdom with a state in the cycle that has not fallen with its capital. The guild claims by holding, never by a bar. Land no kingdom owns (a "wild" province) is not land no one rules and is never annexed. The Convergence's realm annexes like any other: it is the one realm no war opens on, so what it annexes it keeps. Watch it at the gate.
- **Bars follow the border** (D382): each lunation rebuilds the bars from the realms that border now, so a realm cut off loses its bar at once; SetRuler clears every bar on any change of hands.
- **The news** (D383): a bid's first lunation is news, and again if a realm lost its bar and comes back; the annexation's line goes before the cache lines it causes. The annexer is named as the war's news names an aggressor: its ruling faction.
- **The forecast** (D384) is the lunation's own rule run forward over the current bids, and says "about" because a war, the guild's influence or a new bidder can change it.

### 13.5 Pacing as built

| Its provinces bordering | Gain a lunation | Lunations to annex | Gain where the guild has 40 or more | Lunations then |
|---|---|---|---|---|
| 1 | 20 | 5 | 10 | 10 |
| 2 | 25 | 4 | 15 | 7 |
| 3 | 30 | 4 | 20 | 5 |
| 4 | 35 | 3 | 25 | 4 |

A collapse's grey provinces are bid for from the next lunation, and most are taken within three to five lunations unless the guild moves first. Parking the castle beside one buys time (the relief starts where presence stops), but the claim at 60 still takes deeds.

### 13.6 The asserts (Assert Round-Trips, provinces report)

Five lines, on the scratch world as the west's fall leaves it (the east rules the west capital and Southeast Fields, the guild North Fields, a third realm, Lostmere, South Fields; no one rules Northeast Fields and Far South Fields). The expectations were fixed before the build by the Python mirror (`Claude outputs/provinces_pv3b/tools/fronts_port.py` and `annex_scenario.py`):

- **Annexation fields:** the bars round-trip, and legacy JSON reads an empty table.
- **Annexation race:** a realm with no state in the cycle bids for nothing, so the east alone bids for Far South Fields (25 a lunation on two borders); given a state, Lostmere bids too (20 on one border), and the forecast still reads the east, in 4 lunations. A lunation run through the whole Tick starts three bids (the east on Northeast Fields at 35 on four borders; the east and Lostmere on Far South Fields at 25 and 20), each with its news; the report lists them; the forecast reads the east in 2 and 3 lunations; the guild's influence at 45 slows the gains to 15 and 10 (5 lunations), at 39 it does not. The second lunation reads 70, 50 and 40 with no news; in the third the east annexes Northeast Fields in this lunation, its cache follows with its line after the annexation's, and the guild's influence there stays at 20; Far South Fields stands at 75 and 60; in the fourth the east takes it and Lostmere's bar goes; a fifth changes nothing.
- **Annexation ties:** bars at 80 and 90 that fill together go to Lostmere (110 against 105); at 75 and 80 (100 each) to the east, on two borders to one.
- **Annexation ends:** with South Fields the guild's, Lostmere no longer borders Far South Fields and loses its bar while the east goes on to 50; a deed that holds the province claims it for the guild and ends every bid, and no realm bids for the guild's land; an island no realm borders draws no bid.
- **Annexation lever:** Push Annex's rule takes the east's bid on Northeast Fields to 40 and 80, and the third push annexes it.

No C# compiler was available: the structural lexer and the scope checker pass all nine files, new member names were checked against every partial on the device, and the apply script ran on a fake checkout first. The first real proof is Godot's build plus Assert Round-Trips.

### 13.7 Running Gate PV3b

1. Settings, Developer, VERIFICATION, Assert Round-Trips: the five Annexation lines PASS, with every line before them.
2. Make land no one rules: Prime Warfront, Owe +1 Lunation, then Push Front +40 until a capital falls. The collapse line says how many provinces go to no one, and they turn grey.
3. Owe +1 Lunation, then open the map. The news reads "X moves to annex <province>, which no one rules." for each bid. A grey province's readout ends "X will annex it in about N lunations unless the guild holds it first (bars of 100: ...)." The Province Influence report tags it ", annexing: ...".
4. Push Annex +40 (the map reopens each time) until "X annexes <province>, which no one ruled." The province takes X's colour on the Political lens, the heavy ink moves round it, and a cache there passes to X.
5. The guild's say: raise the guild's influence in another grey province (the castle in it or beside it, deeds, or VERIFICATION's Province Deed +20 where the castle stands). At 40 the readout adds "The guild's influence here slows them." and the forecast lengthens; at 60 "No one ruled <province>; the guild's hold makes it the guild's." and its bars are gone.

The lever pushes the bid furthest along anywhere on the map, not a chosen province; its line in the log names the province. By eye, over a few lunations of play after a collapse: the grey provinces read as a race the player can see coming and can enter.
