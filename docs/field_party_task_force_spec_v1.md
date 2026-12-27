# Field Party v1: the Task Force

**Spec, 2026-09-24.** Written against `main` at 19678d5 ("UI for separate party actions and castle actions") and the increment log `claude/session_log_2026-09-21_expedition_v2_step1_data_layer.md` through increment 12. Status: **design spec with rulings taken.** Numbers are starting values, tuned in play. Sections marked *[ruled here]* are decisions Claude took under the "resolve independently and log the rationale" delegation; section 12 lists the taste calls left to Magos.

Read first: the increment log above (increments 3, 4, 5, 10, 12), `docs/archive/expedition_bastion_pressure_test_2026-09-21.md` sections 9 to 11, `docs/espionage_veiled_concord_spec_v1.md` section 2a.

---

## 0. The counterargument this has to survive

**The party pool cannot staff what is being asked of it.** `MaxPartySize` is 2 at baseline and 4 at Grand Hall III. Five crew stations already want bodies. The Council wants envoys (companions on missions). Supply caches want overseers (companions). The Concord wants handlers (companions left at campus). Now the field party is to hold ground, garrison depots, sit in courts, survey shard zones and prop up warfronts, all at once, all with the same six to ten recruited companions. Every posting system built so far was built from the campus by fiat, precisely because nobody had to watch a companion walk to the job; putting them on the map makes the competition visible, and visible competition with four bodies reads as "I can do one thing".

Second, **standing orders recreate the micromanagement the redesign exists to remove**, one scale up. Three detachments with three timers is three things to check every lunation, and the pressure test (section 11) already warned that two actors with no shared constraint is a checklist.

Third, **the game already has three "post a companion somewhere for N lunations" systems** (envoy missions, cache overseers, informant handlers). A fourth is the parallel-machinery failure the ways-of-working file forbids.

The answer this spec gives, and the whole design turns on it:

1. **The field party is the delivery mechanism for postings that already exist**, not a new class of posting. A posting from the field is an `EnvoyMission`, an `OverseerCompanionId`, a warfront `Advance` contribution, a cache-siege `Advance` contribution, wired to the shipped tick. New machinery is limited to one struct (the detachment, which is a `FieldParty` with a parent) and one tick step (posting threats). Two-struct rule holds with room to spare.
2. **Postings are set-and-forget.** Every posting resolves on the lunation tick and reports through the desk (`ScryInbox`). Nothing requires the player to look at it until it ends or breaks. Attention cost is one line in the FORCES roster.
3. **Postings cost Supplies, not attention.** The guild's supply stock, fed by caches, is the fuel for holding ground. That is the shared constraint the pressure test asked for, and it is the first real sink on a currency the campus audit says never binds. Supply depot acquisition becomes the reason to hold depots.
4. The pool problem is real and is not solved here. It is priced: the spec states what a 2-body and a 4-body guild can hold simultaneously (section 5.4), and roster growth stays where it is (Grand Hall). If play shows the pool is the binding constraint, the fix is roster, not this spec.

Confidence: high on 1 to 3 as the right shape. Moderate on whether four bodies is enough to make splitting ever happen in the first two cycles.

---

## 1. Thesis

The castle scouts and plants nodes. **The field party is the kingdom's hand in the world.** It walks, it fights, it talks, it takes depots, it enters shard zones, and it can leave part of itself behind to keep doing a job while the rest moves on. Everything the world does to the guild's holdings, it does to the party that holds them.

Three sentences the build must honour:

- A place the guild has not walked to cannot be held, worked or sat in. (Contact by foot.)
- A posting resolves without being watched and reports when it ends or breaks.
- Nothing dies off-screen (increment 10). A detachment can be robbed, injured, arrested or driven off. It is never wiped.

---

## 2. The model

### 2.1 Forces, parties, detachments

| Term | What it is | Moves | Sorties | Counts against |
|---|---|---|---|---|
| Castle | The bastion. Unchanged. | March | Yes | n/a |
| Field party | A piece. `FieldParty` with `ParentId == ""`. | Walk, waystone | Yes | `MaxFieldParties` |
| Detachment | A `FieldParty` with `ParentId` set, `X/Y` fixed, `State == Working`. Created by splitting a party at a site. | No | No | Nothing |

*[ruled here]* A detachment is the same struct as a party, not a new type. `ReconcilePostings` already routes companions by `FieldPartyId` to any party in `cycle.FieldParties`, so a detachment is reachable by every roster call the moment its id exists. The FORCES roster, `SetPieces`, `PruneDeadSorties` and the save assert all iterate that list already. A `Detachment` class would mean a second list and a second set of readers.

*[ruled here]* Detachments do not move and do not count against `MaxFieldParties`. Splitting is therefore available at baseline. A detachment that can walk is a second party, and that is the campus upgrade (ruling 5, 2026-09-21). Recovery is by a party standing on the tile ("Collect") or, if the detachment stands on a waystone tile, by "Recall through the waystone" for free (reuses `FieldMarch.IsWaystone`). Most postings are at cities, caches, zones and fronts, so most recoveries are a walk. That is the leash on splitting, stated rather than hidden.

*[ruled here]* A party cannot detach its last member. A party that wants to post everyone posts itself (`State = Working` on the party, which `FieldWork.Begin` already does). Membership per party is capped at `MaxPartySize`; the current picker has no cap and gets one.

### 2.2 Postings

A posting is `FieldWork` given teeth. One record per working force:

| Field | Exists | Meaning |
|---|---|---|
| `WorkKind` | yes | one of the five kinds in section 3 |
| `WorkZoneId` | yes | the site key: `poi:{index}`, `warfront:{id}`, `shard:{key}`, `court:{kingdomId}` |
| `WorkLunationsLeft` / `Total` | yes | duration. Garrison and Hold the line are open-ended (`Total = 0`, never completes; ended by Stop work) |
| `WorkStalled` | new | true when Supplies could not be paid this lunation |
| `WorkProgress` | new | integer accumulator for postings that need one (survey stages) |

`FieldWork.Tick` gains, per working force, in order: pay Supplies (section 5) or stall; roll posting threats (section 6); apply the per-lunation effect (section 3); decrement; `OnComplete` at zero. The `default` case in `OnComplete` stays as the safety net.

### 2.3 What a lunation buys (unchanged)

One castle move plus K dives (K = 3). **Postings are free of the dive budget.** Beginning a posting, splitting, collecting and recalling spend no dive and turn no moon. "Seek audience" (section 3.3) is the one field verb that spends a dive, because it opens a scene.

---

## 3. The five postings

Each is wired to something that ships. Site requirement is checked by `CanBegin` against the party's tile. All numbers are starting values.

### 3.1 Garrison (hold ground)

**Site:** a `StagingPoint` with `Source == "Secured"`, or a `SupplyCache` POI the guild controls (`ControllerOf(p) == "guild"`).
**Duration:** open-ended. **Supplies:** 2 per lunation.

Effect while posted:

- At a guild cache: the first able member is written to `OverseerCompanionId` via `SupplyCacheSystem.AssignOverseer`. The cache yields 9 instead of 6 and the recapture siege gets `OverseerDefenseRelief`. Collecting the detachment calls `RecallOverseer`. Campus-side overseer assignment is **retired**: an overseer must be walked to the cache. This is the one campus verb this spec removes, because it is exactly "post by fiat" and the cache is the clearest case of ground that should be held in person.
- At a Secured staging point: the point cannot be overrun (section 6.2). Without a garrison, a Secured point in a Hostile kingdom can be lost.

Net for the economy: a garrisoned guild cache pays 9 and costs 2, so holding depots is profitable and holding empty outposts is a choice you pay for.

### 3.2 Survey (shard fragment exploration)

**Site:** any footprint tile of a discovered `ShardZone` with `ShardCollected == false`.
**Duration:** 3 lunations. **Supplies:** 3 per lunation.

*[ruled here]* **Shard zones are field-only.** `TryHandleShardZone` currently runs before the castle-charting rule, so the castle can trigger the guardian. It gains the `!_fieldRun` guard: the castle charts the zone and the lens says to send the party. The user's brief names shard exploration as the party's job; this is the one-line change that makes it true.

Per lunation: the footprint gains one ring of `Explored` (radius 1, 2, 3 from the party's tile), plus `ArcaneSplinters` +6 (the zone is arcane ground; splinters are the existing currency for it).
On completion: every footprint tile `Explored`; `ShardZone.Surveyed = true` (new bool); a desk Note names the three guardian archetypes (`BuildGuardianEncounter` composition, read without building the fight); and the guardian fight opens with its scout report available, the same `OpenScoutReport` a Combat POI gets. A surveyed zone is not easier, it is known.

Deliberately not built: the shard acquisition spec's path matrix (Commune, Sanctioned, Reclamation) and blight clock. Survey is the seam they attach to (`Surveyed` is where Commune's Fluency check would read), and building them here would be scope the party does not need in order to be the shard force.

Also fixed in passing: the fallback at `ExpeditionManager` L4348 to L4359 stamps `<key>_trial_passed` without setting `GuardianCleared`, so a zone with no buildable guardian never opens its sanctum. Sync the flag.

### 3.3 Envoy (diplomacy and infiltration)

**Site:** a City-tier settlement that is a kingdom seat (`WorldSettlement.IsSeat`), or any City where the court has `HasContact`.
**Duration:** the mission's own. **Supplies:** 0 (the court feeds them). **Gold:** the mission's `GoldCost`, halved (no retinue to hire; they are already there).

The detachment's first member is dispatched on a `CouncilMissions` mission (`attend_court`, `present_gifts`, `gather_intelligence`, `petition_minor`, `court_courtier`, `spread_rumor`) through the existing `ConfirmDispatch` path, with `EnvoyMission.FromField = true` (new bool) so the return lands the companion back in the detachment at the seat rather than at campus. Envoy cap (`1 + Embassy tier`) applies as today. Campus dispatch is unchanged; the field is the cheaper road and the one that leaves a body in reach.

Infiltration is this posting in an Unfriendly or Hostile court. Exposure, Scandal, Expulsion and Imprisonment all run as shipped. **What the field adds:** an imprisoned envoy already becomes a `Prison` POI at stable `PrisonX/PrisonY`, and a Prison POI is a fight the field party can walk to. Rescue on foot is therefore free of new code and is the first "the party goes in after their own" beat the game has.

**Seek audience** (verb, not a posting): a party standing in a seat or contacted City opens a negotiation drawn from that region's pool (`NegotiationEncounterLoader.PickForTerrain` with the region already resolves `{regionId}_{archetype}`), `OriginKingdomId` set so the court's standing and Regard settlement apply. Costs one dive. Once per kingdom per lunation. This is how the diplomacy game is reached from the map without a Negotiation POI happening to sit nearby.

*[ruled here]* Concord nodes become reachable: a field party arriving on a `PoiKind.Concord` tile sets `ConcordContacted = true` and opens nothing else. `WorldWindowBuilder` maps Concord to `POIType.None` today, so the entire E1 to E6 espionage layer is debug-only in the shipped build. Contact by foot is the rule the Concord spec itself states ("mirrors court first contact"). The Concord verbs stay on the campus panel where they are.

### 3.4 Hold the line (aid an ally, or press an enemy)

**Site:** a `Warfront` focus tile (`FocusCol/Row`) with `Closed == false`.
**Duration:** open-ended. **Supplies:** 4 per lunation.

Per lunation, before `AdvanceAndResolveWarfronts`: `Advance` shifts by 3 per able member, capped at 9, in the direction chosen at posting (Defend or Aid the attacker; Seize requires `PlayerSeizing`, which only an intervention sets). Base warfront drift is +6 per lunation, so a detachment of two holds a front still and a full party of three or four pushes it back. That is what "holding ground for an ally" means in the numbers the sim already runs. The kingdom whose side is held gets an echo (`settlement_defended`, positive, minor) every third lunation held, so holding a line is how a court comes to like you without a table.

*[ruled here]* **Warfront intervention moves to the party.** Today `CommitWarfrontIntervention` deploys the castle from a synthetic Warfront staging point and costs a lunation. The party standing on the focus tile gets "Intervene" (Defend / Seize / Aid), sets the same three pending fields and runs `OnPartyTakeTheField` with the stronghold stamped. Same fight, same `ApplyIntervention`, a dive instead of a moon. The castle no longer fights sieges for other people; it never should have, given the ruling that it works no encounter POIs.

### 3.5 Lay siege (supply depot acquisition)

**Site:** a discovered `SupplyCache` POI not controlled by the guild.
**Duration:** open-ended until the siege resolves. **Supplies:** 4 per lunation.

Beginning the posting calls `SupplyCacheSystem.OpenPlayerSiege` (Advance 50, `PlayerSeizing`), which today is launched from the strategic map with a castle deploy. Per lunation the detachment adds 4 per able member to the cache siege's `Advance` (cap 12), so a party of three closes a fresh siege in roughly four moons unaided. "Storm the depot" (verb, on the party at the cache) is the existing `CommitCacheSiege` fight through `OnPartyTakeTheField`, spending a dive, with `ApplyCacheIntervention` flipping the cache on a win. Cache discovery stays on foot (it already is: the castle only marks caches Discovered and never refuels). Once flipped, the same detachment can be re-posted as a Garrison without moving.

*[ruled here]* The strategic-map cache siege button is retired along with the castle warfront deploy. Both were the castle doing the party's job before the party existed.

---

## 4. Map interaction and UI

### 4.1 Verbs on the selected party

Shown in the chrome under the FORCES roster, visibility owned by `RefreshPieceChrome` (increment 5a rule: one writer per control).

| Verb | Visible when | Does |
|---|---|---|
| Move party | party selected, not city view | unchanged (`TryMovePartyTo`) |
| Take the field (N) | AtAnchor, sited | unchanged |
| **Post here ▸** | AtAnchor, sited, and at least one posting is valid on this tile | opens the posting sheet (4.2) |
| **Collect** | a detachment of this party stands on this tile | merges the detachment back; overseer recalled if a Garrison |
| **Recall through the waystone** | a detachment stands on a waystone tile | same, from range |
| Stop work | party or selected detachment is Working | `FieldWork.Cancel` (a Garrison ends cleanly; a siege posting ends the contribution, not the siege) |
| **Seek audience** | in a seat or contacted City, dive available | negotiation (3.3) |
| **Intervene** | on an open warfront focus tile, dive available | 3.4 |
| **Storm the depot** | on a besieged cache, dive available | 3.5 |

Hidden, not greyed, on tiles where a verb is irrelevant (the Raise Waypoint rule). Disabled with the refusal as tooltip when relevant but refused.

### 4.2 The posting sheet

One dialog. Left: the postings valid here, each as a row: name, one line of what it does, Supplies per lunation, duration. Only valid rows appear; a tile at a guild cache shows Garrison, a tile at an enemy cache shows Lay siege, a seat shows Envoy with the mission list as a second column. Right: the member picker, every member of the selected party checked by default, minimum one left unchecked unless the whole party is posting. Bottom: the confirm names the result in words: "Elara and Rook stay to garrison the Ashfeld depot. The rest of the party carries on. 2 Supplies a moon." Nothing about the sheet is a form; every row is a sentence.

### 4.3 The FORCES roster

Detachments sit indented under their parent party:

    ▲  Field Party      (66,48)  ·  2 afoot  ·  awaiting orders
       ▸ Ashfeld depot  garrison  ·  Elara, Rook  ·  since moon 4
       ▸ Vaelmoor seat  envoy: present gifts  ·  Sable  ·  1 moon left

A detachment row is selectable; selecting it offers Stop work and, when its parent stands with it, Collect. Status lines lead with what blocks an order (the increment 5 rule): "stalled: no supplies", "injured", "arrested".

### 4.4 On the map

A detachment is a **banner**: a short pin with a small pennant in the school colour and a posting glyph (shield for garrison, eye for survey, seal for envoy, crossed lines for hold, ram for siege). Not a piece token; it must not read as something you can move. Drawn in `RebuildMarkers` after places and before pieces. Inside an expedition window, a detachment on a visible tile draws the same banner as a friendly marker; it is scenery, not a unit, and the run cannot interact with it beyond walking over it (which offers Collect on return to the strategic map).

### 4.5 The desk and the moon

- Every posting start, completion, stall, injury and loss posts to `ScryInbox`. Completion and stall are Notes. Loss of ground, an arrest and a driven-off detachment are Sendings, because those are the ones that change what the player does next.
- "Let the moon turn" lists postings in `WhatResolvesLine`: "Ashfeld garrison holds (2 Supplies). Vaelmoor envoy returns. The line at Hollow Ford is held (−6)." A stalled posting is named as stalled with the shortfall, so a player who is about to run dry learns it before the moon turns, not after.
- ELSEWHERE (expedition HUD) lists detachments as "posted" with the same status line.

---

## 5. Economy: Supplies are the fuel of holding ground

### 5.1 The sink

Postings pay `cycle.Supplies` on the tick, before their effect. This is the first sink on Supplies that runs every lunation. Sources today: guild caches (6 each, 9 with overseer), negotiation clauses, rest and cache POIs on foot.

### 5.2 Stall, not collapse

If the treasury cannot pay, the posting **stalls** for that lunation: no effect, no progress, `WorkStalled = true`, threat chance +10 for the roll (hungry people are careless), a Note on the desk. It does not end. A stalled garrison still counts as a garrison for the overrun check (they are there; they are just hungry). Ending postings for want of coin would make one bad lunation cascade into three lost sites, and cascades are what "nothing dies off-screen" forbids.

### 5.3 Delivery fiction

Supplies reach a detachment the way the castle's resupply does: the quartermaster's teleport. The player never moves a wagon. This is stated so nobody later builds a convoy.

### 5.4 What a guild can hold

With base income of one guild cache (6) and no other source:

| Guild | Bodies | Sustainable postings |
|---|---|---|
| Baseline, 2-party | 2 field + 5 crew wanted | one garrison (2) or nothing else; a survey (3) runs the treasury down |
| Grand Hall III, 4-party | 4 field | one garrisoned cache (9 in, 2 out) funds one hold-the-line (4) with 3 to spare |
| Two caches garrisoned | 4 field, both posted | 18 in, 4 out: funds a siege (4) and a survey (3) with change |

The shape: **the first depot pays for the second.** That is the acquisition loop the brief asks for, and it means a baseline guild that has not taken a cache can post almost nothing, which is correct.

---

## 6. Threats

### 6.1 Posting threats (new tick step, `PostingThreats.RollForLunation`)

Rolled per working force, in `RunLunationTick` immediately after `FieldThreats` and before `FieldMarch.Tick`. Same shape as `SortieThreats`, deliberately:

- chance = 8 base, Hostile +22, Unfriendly +10, Friendly −8, Allied −20, stalled +10, −5 per able member past the first (cap −20), floored at 3, capped at 90
- stance from the detachment's own tile (`CouncilQueries.StanceFor`)
- deterministic per world seed, lunation, tile, kind and force id

Outcome by kind:

| Kind | On a hit |
|---|---|
| Garrison, Survey, Hold, Siege | one able member `InjuredLunationsRemaining = 2`; the posting loses this lunation's effect |
| Hold the line, Hostile ground only, 30% sub-roll | **driven off**: the detachment is dissolved to AtAnchor on its tile, posting cleared, Sending |
| Envoy | no roll here; the court's Exposure ladder is the threat and already runs |

### 6.2 Overrun (the reason garrisons exist)

New, one roll per lunation per `Secured` staging point standing in a **Hostile** kingdom with no garrison: 10% the point is overrun. `Available = false`, `Source` stays, the marker dims, a Sending names the place. Walking a party onto it re-secures it (sets Available). Not Unfriendly (unreachable in v1 per `CouncilTick` L234) and not Neutral: the world does not take outposts from people it is indifferent to. The castle's park and waystones are exempt; the crew and the waystone rules already cover them.

This is small on purpose. It exists so that "hold ground" has a verb with a consequence, not to simulate a war. If play wants more, the next step is a fight at the outpost through the `PendingCityFight` round-trip, and this spec says so rather than building it.

### 6.3 What is not threatened

A detachment is never wiped, never loses more than one member's availability per lunation, and never loses banked treasury. Carried spoils are the travelling party's risk (FieldThreats), not the detachment's; a detachment carries nothing.

---

## 7. Integration map: what changes in shipped code

| System | Today | After | Confidence |
|---|---|---|---|
| Shard zones | castle can trigger the guardian | field-only; Survey posting; `Surveyed` flag; guardian-cleared fallback fixed | high |
| Warfront intervention | castle deploys from a synthetic staging point, costs a moon | party at the focus tile, costs a dive; Hold the line posting shifts `Advance` | high |
| Cache sieges | laid and fought from the strategic map by the castle | laid by a party at the cache (Lay siege), stormed by a dive; Garrison = overseer | high |
| Overseers | assigned from campus | walked to the cache; campus assignment retired | high on the shape, moderate on removing the campus verb (section 12) |
| Council envoys | dispatched from campus at full gold | also dispatched from the field at a seat, half gold, returns to the detachment; `FromField` flag | high |
| Negotiation | Negotiation POIs and patrol parley | plus Seek audience at a seat or contacted City, region pool, one dive | high |
| Concord | unreachable outside debug | contact by walking to a Concord node | high |
| Supplies | no recurring sink | postings pay per lunation; stall on shortfall | high |
| Staging points | never lost | Secured points in Hostile kingdoms can be overrun when ungarrisoned | moderate |
| Party picker | no size cap | capped at `MaxPartySize` per party | high |
| `MaxFieldParties` | nothing writes it | Grand Hall III grants +1 via a `fieldPartyBonus` tier field summed in `ApplyCampusEffects`; no new building (campus audit 5A) | high |

Not touched: castle movement, waypoints, the palantir, the desk, `FieldMarch`, combat, the negotiation table itself, the espionage tick.

---

## 8. Data (additive, no save version bump)

- `FieldParty`: `ParentId = ""`, `WorkStalled = false`, `WorkProgress = 0`, `WorkSide = 0` (warfront side for Hold the line, as `WarfrontSide` int).
- `ShardZone`: `Surveyed = false`.
- `EnvoyMission`: `FromField = false`, `FieldPartyId = ""`.
- `StagingPoint`: none. Overrun is `Available = false`, which the deploy drawer, the leash and `ExpeditionAnchors` already honour.
- `BuildingTierDefinition`: `fieldPartyBonus` (int, default 0). `grand_hall.json` tier 3 sets 1.
- No new top-level struct. The detachment is a `FieldParty`. `FieldExpeditionSaveAssert` gains round-trips for the four `FieldParty` fields and a detachment-with-parent case, because a detachment that deserialises with an empty `ParentId` becomes a phantom party the roster will offer to march.

Round-trip assertions before anything renders (ways-of-working, save-adjacent rule).

---

## 9. Tick order (`RunLunationTick`)

    1. CastleThreats
    2. TickCastleRepair
    3. SortieThreats
    4. FieldThreats            (travelling parties)
    5. PostingThreats          NEW (working forces, incl. detachments)
    6. FieldMarch.Tick
    7. FieldWork.Tick          pays Supplies, applies effects, completes
    8. OverrunRoll             NEW (ungarrisoned Secured points in Hostile ground)
    9. CouncilTick             envoy missions resolve here, incl. FromField ones
   10. CorruptionSpread
   11. SupplyCacheSystem.TickPressure
   12. KingdomTickSimulation   warfronts advance AFTER Hold the line has shifted them
   13. SupplyCacheSystem.Tick  cache sieges advance AFTER Lay siege has contributed
   14. CompanionInjurySystem.TickRecovery
   15. ArchmageRelics, CardCommissionService

7 before 12 and 13 is the point: a posting's contribution lands in the same lunation it is paid for, so "Let the moon turn" can say what the line will read after the turn and be right.

---

## 10. Build order and gates

1. **Data + assert.** Section 8. Round-trip. Half a session.
2. **Detachments.** Split in the posting sheet with `WorkKind = "garrison"` at a Secured point only; Collect; Recall through the waystone; roster rows; banners; `MaxPartySize` cap on the picker. **Gate:** split a party of three at an outpost, march the rest away, turn the moon twice, walk back, collect. Roster and map agree throughout.
3. **Supplies sink + stall + PostingThreats.** Garrison now costs and can be hit. Overrun roll. **Gate:** an ungarrisoned outpost in Hostile ground is lost within a handful of moons in a forced test; a garrisoned one is not; a treasury at zero stalls the garrison and the desk says so.
4. **Lay siege + Garrison-as-overseer.** Retire the campus overseer verb and the strategic cache-siege button. **Gate:** take a cache from the field, hold it, watch Supplies climb.
5. **Hold the line + Intervene from the field.** Retire the castle warfront deploy. **Gate:** a two-body detachment holds a front's Advance flat for three moons.
6. **Survey + field-only zones + guardian fallback fix.**
7. **Envoy from the field + Seek audience + Concord contact.**
8. `MaxFieldParties` from Grand Hall III; second party in the roster and picker (the id plumbing already exists; this is the first time it is exercised with two).

Steps 2 to 4 are the playtest gate. If holding a depot with a detachment is not fun, stop before 5 and rethink what a posting is; 5 to 7 are the same mechanic pointed at other systems and will not rescue it.

---

## 11. Risks, stated

- **Bodies.** Section 0. If a baseline guild never splits because two bodies cannot spare one, the feature is invisible until Grand Hall II. That may be fine (it is what "upgrade path" means) or it may mean the first two cycles teach the player the party is a single blob. Watch it.
- **Retiring campus verbs.** Overseer assignment and the strategic siege button are shipped and working. Taking them out is a regression in convenience in exchange for coherence. Confidence moderate that coherence wins; section 12 asks.
- **The Supplies number.** 6 per cache per lunation was tuned for a currency nothing spent. It will be wrong in one direction or the other. The stall rule is what makes being wrong survivable.
- **Overrun is a coin flip on a timer.** Deterministic seeding keeps it from being save-scummed, but a 10% roll is still a roll. If it reads as arbitrary, the fix is the outpost fight, not a bigger number.
- **Detachment inside a sortie window.** The party's own run can walk over its detachment's tile. Nothing happens. That is correct and will look like a bug once; the banner tooltip should say "posted; collect from the map".

---

## 12. Rulings needed (taste calls only; everything else is ruled above)

1. **Retire the campus overseer verb and the strategic cache-siege button?** Recommended yes (contact by foot is the spine). Alternative: keep them at a gold surcharge, as with envoys. One line either way.
2. **Overrun in Hostile ground only, or also Neutral at a lower rate?** Recommended Hostile only for v1. Unfriendly cannot occur yet.
3. **Envoy gold from the field: half, free, or full?** Recommended half. Free makes the campus council screen pointless for contacted courts; full makes walking there pointless.
4. **Should a Hold the line detachment earn the ally's echo every third moon, or only on a repelled front?** Recommended every third moon; a front that takes ten moons to repel should be felt before the end.
5. **Second party at Grand Hall III, or a Grand Hall II stopgap?** Recommended III. II already grants party size; stacking both on II front-loads the roster.

Answer with numbers and the build starts at step 1.

---

## 13. Build status (2026-09-24)

Increments 14 and 15 in `claude/session_log_2026-09-21_expedition_v2_step1_data_layer.md` (mirrored as `claude/session_log_2026-09-24_field_party_v1_postings.md` and `claude/session_log_2026-09-24_field_party_v1_increment15.md`). Built against the day clock (increment 13), which arrived after this spec was written: durations are days, costs and effects fire at the new moon, "costs a dive" is "costs the days the dive eats".

| Spec section | Status |
| --- | --- |
| 2 Detachments | built |
| 3.1 Garrison | built (overseer by garrison; campus and map overseer verbs retired) |
| 3.2 Survey | built (rings, splinters, `Surveyed`; guardian roster note simplified to gate and sanctum) |
| 3.3 Envoy, Seek audience, Concord contact | built (increment 15): envoy offers the two untargeted missions only; audience is a field dive whose table opens before the first step |
| 3.4 Hold the line, Intervene from the party | built |
| 3.5 Lay siege, Storm the depot | built |
| 4 UI | verbs, sheet, roster, pass-time lines built; detachment banners built as placeholder art (pole, pennant, letter) |
| 5 Supplies sink and stall | built |
| 6.1 Posting threats | built |
| 6.2 Overrun and re-secure | built |
| 7 `MaxFieldParties` from Grand Hall III | built (increment 15): `fieldPartyBonus` on the tier, "Second Party" raised at load |
| 8 Data | built; `EnvoyMission.FromField` turned out unnecessary (the envoy stays posted in the detachment); `CycleState.LastAudienceLunation` added for the audience gate |

Unverified by a compiler. In-engine confirms are listed at the end of the increment.
