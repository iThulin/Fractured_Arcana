# Session log — 2026-08-05 (part 2) — Supply caches implemented (+ v1.1 fog pass)

Cloud session, device-bridged to **desktop-2e3anmt**, `D:\Development\Fractured Arcana`.
Base **98a7253**. **All files WRITTEN to the user's working tree via
device_commit_files; UNCOMMITTED there** (cloud clone has commits d114728 + f51b5d6;
push blocked — repo not in the session's authorized source set). Spec:
`docs/supply_cache_spec_v1.md` (as-built, v1.1 addendum folded in).

## v1 — the feature (user confirmed working in-engine)

1. `PoiKind.SupplyCache` + `WorldPoi.SupplyControllerId`/`OverseerCompanionId`;
   2 caches/kingdom seeded idempotently (`SupplyCacheSystem.EnsureSeeded`).
2. NEW `Scripts/Systems/Strategic/SupplyCacheSystem.cs`: harvest (+6/lun,
   guild→CycleState.Supplies, kingdom→SupplyStock cap 100, upkeep −2), envy
   pressure (+18 vs richer neighbour at ≥2-cache lead), AI recapture sieges
   (40%/lun, own territory, stance-gated vs guild), cache-siege advance,
   overseer assign/recall/injury, patrol bonus, save asserts.
3. `Warfront.TargetPoiIndex` — cache sieges reuse the warfront pipeline;
   player "Lay siege" = guild-aggressor warfront @50 + immediate Seize deploy.
4. KingdomTickSimulation: supply muscle ±stock/25, stability ±3 from stock.
5. StrategicView: crate markers, cache dialog, overseer picker, CommitCacheSiege;
   tick order Council → Corruption → TickPressure → KingdomTick → SupplyTick →
   infirmary.
6. HudManager 5th readout; SuppliesEarned at-risk channel + banking; negotiation
   Path A end-to-end (5-column receipt, DealRecord.Supplies, telemetry);
   overseer availability gates; review fixes (double-modal, phantom-supply
   exploit strip, guild-envy guard, run-end accounting).

## v1.1 — fog-of-war + expedition presence (user request after playtest)

User: caches shouldn't be free map knowledge (v1 seeded them Discovered), and
need a real presence on the expedition map (was POIType.None — an anonymous
revealed hex).

- **Seeding now Discovered=false**, tiles untouched. One-shot migration
  (`CycleState.SupplyCacheFogApplied`, `MigrateFog`) re-hides v1's caches
  EXCEPT guild-controlled ones and ones on player-Explored tiles.
- **Discovery channels:** exploration sweep (already POI-kind-blind — free);
  siege news / cache flips call the shared `Discover()` (reveal + chart tile);
  Spymaster chart packet ("supply cache" naming); NEW injected negotiation term
  `supply_lines_intel` (40% at kingdom tables with undiscovered caches;
  `DealTerm.RevealsSupplyCaches` → `NegotiationContext.RevealSupplyCaches` →
  `RevealCachesInKingdom` on return + `RefreshWindowSilhouettes`). Caches
  EXCLUDED from FogOfWarManager frontier-lure force reveals.
- **Expedition window:** `OverworldHex.POIType.SupplyCache` (append-only enum),
  green square crate marker (matches strategic silhouette), scanner label
  "Supply Cache", rumor category "provisions". Arrival = reconnaissance case in
  OnPartyArrived (kind-guarded vs debug forcing): discover + controller/yield
  toast + LogRun("supply_cache"); never consumed.

## Verify

Static (no .NET SDK): braces/parens balanced everywhere; two adversarial review
subagents (full v1 diff, then the v1.1 delta) traced every symbol/signature/
call-site — no compile errors either pass. v1 findings (4) and v1.1 findings (5,
all nice-to-have: lure leak, window refresh, news charting, enum-text tooltip,
debug kind guard) ALL fixed. **In-engine confirm owed for v1.1:** new game →
strategic map shows NO caches; walk near one on expedition → green crate
appears in window + strategic marker after; sign supply-lines intel → N caches
appear; frontier siege news reveals the named cache; existing save → only
explored-region + guild caches remain visible after migration.

## Caveats

- Existing save: the migration hides caches in UNexplored regions only — the
  user's already-explored territory keeps its markers by design.
- git via device_bash strands index.lock (moved into _to_delete/ twice this
  session) — don't run git on the mount; commit from the user's side.
