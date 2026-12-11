# Supply Caches — spec (as built; v1 2026-08-05, v1.1 fog addendum same day)

The strategic resource node the factions war over. User rulings (AskUserQuestion):
Supplies are a **full treasury currency**; kingdom supply does **all four** power
effects (war muscle, stability, patrols, supply-hunger wars); sieges **reuse the
Warfront machinery**; overseers are **at risk** when a cache falls.
**v1.1 rulings:** caches are hidden until DISCOVERED (exploration, news,
spymaster, negotiation), and they have a real presence on the expedition map.

## 1. The resource

- **Guild:** `CycleState.Supplies` (GuildSaveData shim `Supplies`), 5th top-bar
  readout (green, after Materials) with the red `+N` at-risk delta.
- **Kingdoms:** `KingdomState.SupplyStock` 0–100, upkeep −2/lunation (armies eat).

## 2. The POI

`PoiKind.SupplyCache` (appended last for int-serialization stability).
`WorldPoi.SupplyControllerId` ("guild" or kingdom id; empty = host kingdom for
pre-feature saves — always read via `SupplyCacheSystem.ControllerOf`), and
`WorldPoi.OverseerCompanionId`.

**Seeding:** `SupplyCacheSystem.EnsureSeeded` — idempotent, runs from
StrategicView `_Ready` and both tick halves. 2 caches per non-convergence
kingdom, wilderness tiles 3–10 hexes from the seat, spaced ≥4, seeded
**UNDISCOVERED** (v1.1) with tiles untouched. Deterministic RNG off `WorldSeed`.
Covers old saves and new worlds through the same path; no WorldGenerator change.

**v1→v1.1 fog migration** (`MigrateFog`, one-shot via
`CycleState.SupplyCacheFogApplied`): v1 seeded everything Discovered — re-hides
any cache that isn't guild-controlled and isn't on a tile the player actually
EXPLORED (you don't forget a depot you've walked past).

## 2b. Discovery channels (v1.1 — knowledge is earned, never free)

1. **Exploration:** the expedition discovery sweep flips any world POI on a
   revealed hex — walk near a cache and it's on the strategic map for good.
   Supply caches are EXCLUDED from FogOfWarManager's frontier-lure force
   reveals (a free reveal at window-open would leak them).
2. **News:** any frontier report that NAMES a cache (AI siege opened, cache
   fell/flipped) discovers it and charts its tile — hearing about it IS intel
   (`SupplyCacheSystem.Discover`, the one shared write path).
3. **Spymaster chart packet** reveals caches like any POI ("supply cache" in
   its reveal naming).
4. **Negotiation:** dynamically injected `supply_lines_intel` term (40% chance
   at kingdom-aligned tables while the kingdom still holds undiscovered caches;
   `DealTerm.RevealsSupplyCaches`, authored Weight 2). Signed and not fully
   conceded → `NegotiationContext.RevealSupplyCaches` →
   `RevealCachesInKingdom(origin)` on return (+ window silhouette refresh).
   Receipt note: "supply lines marked ✓" / "lost — fully theirs".

## 2c. Expedition-map presence (v1.1)

`WorldWindowBuilder.MapPoiKind`: SupplyCache → `OverworldHex.POIType.SupplyCache`
(appended — ForceNextEncounterType int-casts). Renders as a **green square
crate** (same silhouette as the strategic marker) via OverworldHex.RefreshVisuals;
scanner label "Supply Cache"; arcane-literacy rumor category "provisions".
**Arriving is reconnaissance, not an encounter** (ExpeditionManager.OnPartyArrived,
kind-guarded against debug forcing): discovers the cache, toasts controller +
yield + "sieges are laid from the strategic map", logs `supply_cache`. Never
consumed — the crate stays a landmark of the window.

## 3. Harvest (SupplyCacheSystem.Tick — runs AFTER KingdomTickSimulation.Tick)

+6/lunation per cache to its controller (guild → treasury, banked immediately —
strategic income is never expedition-carried; kingdom → stock, capped 100).
Overseer: +3 (=+50%). Guild income reports one "Supply lines: +N…" line to
Word-from-the-frontier. Harvest runs post-kingdom-tick so a province that just
fell pays its new master. AI kingdoms harvest their caches whether or not the
player has discovered them — fog gates PLAYER knowledge, not the simulation.

## 4. Kingdom power (all four knobs)

- **War muscle:** province warfront advance ±`SupplyStock/25` (aggressor adds,
  defender subtracts) — KingdomTickSimulation.AdvanceAndResolveWarfronts.
- **Stability:** stock ≥40 → +3 stability/lunation; stock 0 → −3 (starvation).
  Cutting caches is legitimate pre-war softening.
- **Patrols:** stock ≥60 → +1 patrol in that region (OverworldFactionManager).
- **Supply-hunger wars:** `TickPressure` (runs BEFORE the kingdom tick): a
  neighbour with ≥2 fewer caches accrues +18 BorderPressure/lunation against the
  richer one (> the 12 calm-border relief, so envy alone eventually boils over
  into the standard warfront machinery). Guild-held provinces never turn envy
  aggressor on their own.

## 5. Cache sieges (Warfront reuse)

`Warfront.TargetPoiIndex ≥ 0` = cache siege (`IsCacheSiege`, JsonIgnore).
Same markers/dialog/deploy/round-trip; DefenderKingdomId = host province (keeps
lookups valid); resolution flips the CACHE controller only. KingdomTickSimulation
skips them (advance + boundary rules live in SupplyCacheSystem); ApplyIntervention
delegates to `ApplyCacheIntervention`; HasOpenWarfrontFor ignores them.

- **AI opens:** each lunation, 40% chance a kingdom moves to retake a
  foreign-held cache in its own territory (one open cache siege per kingdom;
  friendly/allied courts tolerate guild holdings). Since guild caches are
  seized ground, this is also how the enemy besieges the player. Opening a
  siege discovers the cache (news travels).
- **AI advance:** +10 base +aggStock/25, minus defence (guild: overseer 12 /
  bare 4; kingdom controller: stock/25). Opens at 15; ≥100 flips (+ overseer
  injury 1–2 lunations if guild's), ≤0 breaks.
- **Player intervenes** via the cache dialog → standard 3-side warfront dialog.
  Cache fights resolve FAST: Defend+win → siege broken outright; Seize+win →
  cache flips to guild on the spot (host archmage −8 sentiment); failures swing
  the bar (+25 defend-fail / +12 seize-fail, Aid ±25/−12).
- **Player lays siege** ("Lay siege (1 lunation)" on any non-guild cache):
  `OpenPlayerSiege` (guild aggressor, Advance 50, PlayerSeizing) + immediate
  deploy at the cache tile, side Seize. One successful expedition takes the
  cache; failure throws the siege back. Unattended guild sieges wane −15/lunation
  and disperse. Siege camp (stronghold objective) sited 2–3 hexes out; if none
  fits, the expedition's no-stronghold fallback applies.

## 6. Map indication ("who is harvesting")

`BuildSupplyMarkers` (StrategicView): square crate marker in the CONTROLLER's
color (guild green, else controlling faction color) + `+yield` tag — overseer
boost visibly raises the number. Markers render only for DISCOVERED caches
(v1.1). Besieged caches additionally show the red ⚔ marker with the advance %
(label lifted to −4.4 tiles; the warfront marker's click area is SUPPRESSED for
cache sieges — the cache dialog owns the click and routes via "Go to the
siege"). Cache dialog shows controller, yield, controller stock, overseer,
siege state.

## 7. Overseers

Assign from the cache dialog (guild caches only). Eligibility: recruited, alive,
healthy, not in party, not envoy/imprisoned, not already posted. Posted
companions are excluded from party add (CompanionRoster.TryAddToParty) and envoy
dispatch (CouncilScreen), derived from `WorldPoi.OverseerCompanionId` — never a
flag on Companion. +3 yield, siege relief 12 (vs 4 bare). Cache falls → injured
1–2 lunations, reported.

## 8. Diplomacy (Path A — supplies as a term payload)

`DealTerm.SuppliesDelta` (JSON `"suppliesDelta"`, parses with no loader change).
Weighted in DeriveWeight at |Δ|/10 (heavier than gold's /15 — war material, and
never fine print to the Rework AI). `ProjectSupplies`/`GetSuppliesOutcome` — NO
zone multiplier (physical goods). Receipt is now 5 columns (clause | gold |
supplies | rep | note); preview + squeeze modal show supplies when nonzero.
`NegotiationContext.SuppliesDelta` → on return: gains ride as at-risk
`SuppliesEarned` (banked on extraction, forfeited on failure); costs deduct from
the treasury immediately, floored at 0 — and unaffordable supply-cost terms are
STRIPPED at table-open so an empty larder can't sell phantom crates for real
gold. `DealRecord.Supplies` + telemetry column (appended last for old-CSV
alignment). Authored terms: generic_merchant `provision_contract` (−15 sup /
+45g), frontier_wilds_commander `quartermasters_stores` (+20 sup). Plus the
injected `supply_lines_intel` reveal term (§2b.4).

## 9. Tick order (StrategicView.RunLunationTick)

Council → Corruption → **SupplyCacheSystem.TickPressure** (envy feeds the same
boil-over) → KingdomTickSimulation.Tick (province wars, supply-muscled) →
**SupplyCacheSystem.Tick** (harvest post-flip, AI cache sieges, cache-siege
advance/resolve) → infirmary.

## 10. Naming note

"Supply" already names the expedition-positional band mechanic (distance from
supply anchors). Ruled acceptable: caches are the SOURCES the strategic layer
fights over; anchors/bands measure reach. Revisit if playtesting shows confusion.

## Tuning knobs (all consts in SupplyCacheSystem / KingdomTickSimulation)

CachesPerKingdom 2 · BaseYield 6 · OverseerYieldBonus 3 · KingdomUpkeep 2 ·
EnvyCacheLead 2 · EnvyPressure 18 · RecaptureChancePct 40 · CacheSiegeBase 10 ·
MusclePerAdvance 25 · OverseerDefenseRelief 12 · PlayerSiegeWane 15 ·
PatrolStockThreshold 60 · SupplyStabilityThreshold 40 (+3/−3) · supply-lines
intel offer chance 0.4.

## Not done / v2 candidates

- Kingdoms don't yet SPEND stock on anything visible beyond formulas (no
  building/army spawning); no cross-border AI cache grabs (recapture-only);
  no supply lens on the strategic map; CampusRecordsPanel doesn't show the
  DealRecord.Supplies column; RunResultData/campus banner omit supplies;
  player has no supply SINK besides negotiation pledges — building costs or
  expedition provisioning are the obvious v2 sinks. Council/envoy missions as
  a further discovery channel (Gather Intelligence already reveals via the
  chart packet path).
