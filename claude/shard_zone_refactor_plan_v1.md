# Shard Zone Sub-Region — Build Plan v1

Companion to `claude/shard_zone_location_refactor_spec_v1.md`. Records the
confirmed direction and the phased build order.

## Decisions (user-confirmed 2026-07-18)
- **Form:** Dedicated **sub-region** — a multi-tile footprint with its own fog +
  step behavior, NOT a single POI. Parallel AREA type mirroring `WorldSettlement`
  (contiguous tiles + `WorldTile` back-ref), inside the existing sliding-window model.
- **Placement + reward:** One zone per non-convergence kingdom, near the archmage
  seat. Clearing stamps `fragment_<key>_collected` (permanent) AND converts the
  centre to a staging point. 6 fragments: axiom, binding, deathless, moment, schema,
  primal.
- **NOT touching `WorldSettlement`**; shard zones use **NO `WorldPoi`**.

## Phased build

**P1 — Data foundation. [DONE]** `ShardZone` record, `WorldData.ShardZones`,
`WorldTile.ShardZoneIndex` (init -1), `ShardZoneAt`.

**P2 — Worldgen siting. [DONE]** `ShardZones.cs`: 6 fragments round-robin over
non-convergence seats, ~7-tile footprint in the [3,7] ring, gate + sanctum tiles.
Verified in-engine: `Sited 6/6 shard sub-regions across 9 seat(s)`.

**P3 — Discovery + fog + beacon. [DONE]** `WriteVisibleToWorld` → `RevealShardZone`
charts the whole footprint on first sighting + "You have found {Name}."
`StrategicView.BuildShardZoneMarkers` violet beacon per discovered zone. Verified
in-engine: `You have found The Infinite Athenaeum`.

**P4 — Interaction. [DONE]**
- `OnPartyArrived` → `TryHandleShardZone` (runs before the POI early-return, since
  zones carry no POI). GATE tile + !GuardianCleared → `LaunchGuardianCombat(key)`.
  SANCTUM tile + GuardianCleared + !ShardCollected → `CollectShard`.
- Combat-win handler mirrors `<key>_trial_passed` onto the matching zone's
  `GuardianCleared`, opening the sanctum.
- `CollectShard`: `fragment_<key>_collected` (permanent) + staging point at the
  centre (inline, since a vault centre has no POI) + influence bump + toast/notify +
  `ShardCollected`.
- **Debug: `V` key** teleports to the nearest unfinished vault (gate, or sanctum
  once cleared) and triggers arrival — makes the loop testable without surviving the
  walk in (dustreach is lethal).

**P5 — Step economy inside. [DONE 2026-07-20 — Sanctuary interior]**
Inside a shard footprint the party is in a contained designed arena, not open
wilderness, so the three **wilderness tolls** are suppressed: terrain HP drain,
corruption drain, and the W3 supply leash. **Step cost and out-of-range exhaustion
(ExhaustionDamagePerStep) still apply** — those are sortie-budget mechanics, not
wilderness attrition. One-time entry toast on crossing into a footprint.
Implementation: `InsideShardZone(Vector2I local)` helper (maps local→world via
`_window.TryLocalToWorld`, tests `_world.ShardZoneAt(col,row) != null`) gates the
three drains in `ExpeditionManager.OnPartyMoved`; `_lastInVault` de-dupes the toast.
**Design intent preserved:** the lethal cost is the APPROACH to the gate (crossing
dustreach etc.) and the guardian fight — never gate→sanctum attrition. Static-verified
only (no .NET SDK in the edit environment); brace/paren balance OK, symbol refs
resolved. **Needs one in-engine walk-through** to confirm the toast + no-drain behavior.

**P6 — Content binding + debug. [NEXT]** Bind `fragment_arcs.json` arcs to zones via
FragmentKey; the zone IS the `location_known` step (retire free-firing seek); keep
rumor as an off-site breadcrumb. Optional: narrative trial encounter at the gate
BEFORE the guardian.

## Optional polish (deferred)
- Faint footprint tile-tint outline on the strategic map.
- Narrative trial encounter at the gate BEFORE the guardian (P6 content binding).
- Themed per-fragment interior hazard (the "replace, don't just relax" version of
  P5 — e.g. Primal Heart elemental storm, Deathless Reliquary necrotic aura). Was
  offered at P5 and deliberately deferred in favor of the clean Sanctuary interior.

## Status
- [x] P1 data foundation
- [x] P2 worldgen siting
- [x] P3 discovery + fog + beacon
- [x] P4 interaction
- [x] P5 step economy (Sanctuary interior — static-verified, needs in-engine confirm)
- [ ] P6 content + debug

## Step-budget check (2026-07-20) — is the sixfold seal genuinely multi-cycle?
Ran against real constants. **Cycle budget:** `LunationsPerCycle=12` ×
`PhasesPerLunation=8` = 96 phases; `PhasesPerDeploy=3` ⇒ **32 expeditions/cycle**,
hard Grand-Conjunction deadline. **Reach:** `OperatingRange=40` steps/sortie,
terrain-costed. **World:** 158×96, `KingdomCount=10`; 6 zones on 6 of 9
non-convergence seats, [3,7] from each seat, scattered map-wide. **Start:** 1 active
staging point + 2 bootstrap outposts within ~18 tiles; settlements grant staging on
DISCOVERY (leapfrog travel). **Constraints that bite (not tunable numbers):** deck
resets to the 10-card starter every cycle (`Cycle.PlayerDeck`, reseeded in
`BeginNewCycle`) so you must draft up first; one school per cycle (one aligned/bypass
fragment, five opposed); the corruption/Convergence campaign competes for the same 32
sorties. **Verdict (confidence moderate-high on direction, moderate on rate):** the
sixfold seal is a genuine multi-cycle object by a wide margin — ~1–3 shards/cycle
realistically, so a 2–5 cycle project. NOT a one-cycle sweep. **Real risk is the
opposite tail** (grind, if it drifts to 4–6 cycles) — `LunationsPerCycle` is the dial
to raise if so; do NOT nerf guardians. A first shard near the home kingdom IS
single-cycle-achievable once drafted, which is the intended shape with no tuning
needed.
