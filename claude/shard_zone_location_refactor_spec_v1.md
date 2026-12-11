# Shard Zone / World-Location Refactor — Design Spec v1

Status: DRAFT for direction confirmation. No code written yet.
Author: Claude (Cowork), 2026-07-18
Context: user request — "I think I need to do a relatively large refactor of the
way that cities and outposts work, so the shard acquisition zones can be part of
that system."

---

## 1. Current architecture (verified against live tree, not RAG)

There are **three distinct "place" concepts** in the world model, not one:

### A. Settlement AREAS — `WorldSettlement` (WorldData.cs 143)
- A **contiguous run of tiles**, not a point. `SettlementTier { Town, City }`.
- Tiles back-reference via `WorldTile.SettlementIndex` (-1 = none).
- Grown in `Settlements.Generate` from each kingdom's archmage **seat** (primary
  City), + optional 2nd City if territory > `ExtraCityKingdomTiles/density`, +
  Towns scaled by size, + junction Towns at road convergences.
- A settlement is **just geography** — it grants nothing by itself. Staging and
  services come from POIs *studded into* its footprint by `ScatterPois`.

### B. POI POINTS — `WorldPoi` (WorldData.cs 112), kind = `PoiKind`
- Single-tile marker; `WorldTile.PoiIndex` back-ref.
- `PoiKind = { Combat, Rest, Narrative, Negotiation, Outpost, Seat, Settlement,
  Convergence, Prison, Companion }`.
- **Two families inside one enum:**
  - *Expedition-scale* (Combat/Rest/Narrative/Negotiation/Outpost) → map 1:1 to
    `OverworldHex.POIType`, resolved inside the window.
  - *World-scale* (Seat/Settlement/Convergence/Prison) → render on the strategic
    view and resolve to **bespoke interactions** inside a window (Prison = storm-
    the-gaol rescue combat; Seat = kingdom heart; Convergence = endgame).
- `GrantsStaging` per-POI flag. Outposts, non-seat City centres (Settlement POI),
  and archmage Seats set it true.

### C. Launch table — `StagingPoint` (WorldData.cs 165)
- Separate side-list of launch locations. `Source ∈ {Start, Outpost, Settlement,
  Secured}`. Seeded at worldgen (Home Camp + 2 guaranteed bootstrap outposts) and
  **appended at runtime** by `GrantStagingPointAtWorld` when a `GrantsStaging` POI
  is discovered/secured (also bumps kingdom `PlayerInfluence` +20 — the Reach
  ratchet).

**Precedent that matters:** `PoiKind.Prison` is already a world-scale POI that is
**sited at runtime** (`WorldGenerator.SiteRuntimePoi`, called by `CouncilTick`),
anchored near a kingdom seat, marked discovered, and hosts a bespoke combat. This
is 80% of what a shard zone needs.

### D. How shard acquisition works *today* (the thing to reconcile)
- **Not a place at all.** Fragments are **narrative encounter chains** in
  `Data/Encounters/fragment_arcs.json` (5 arcs: axiom/binding/deathless/moment/
  schema × 4 encounters = 20; + Primal in generic_encounters = 6 fragments total).
- Each arc is a **metaflag ladder**: rumor → `<f>_location_known` → trial →
  `LaunchGuardian` Boss combat → `<f>_trial_passed` → `fragment_<f>_collected`
  (permanent, on `EternalLedger.MetaNarrativeFlags`).
- Fires wherever a Narrative POI is triggered (or the debug N-rig). The chain is
  location-*agnostic*. There is no tile that IS the shard site.

---

## 2. Counter-position to the stated framing (confidence: high)

**Do not refactor Settlements to host shard zones.** Cities/outposts exist for
*logistics* (staging) and *services* (rest/heal/negotiate); their worldgen is
tuned for civic density and their footprint-growth logic is irrelevant to a
climactic setpiece. Folding shard zones into `WorldSettlement` would (a) inherit
staging/growth semantics you may not want, (b) chain the fragment arc to civic
worldgen RNG, and (c) create a ×6 reachability/softlock surface you'd then have to
guarantee — the same problem the bootstrap-outpost hack already exists to solve.

The abstraction actually worth extracting is **not "settlement"**. It is the
latent **"world-scale location that is discoverable, named, hosts a bespoke
interaction, and may grant staging"** — which Seat/Settlement/Convergence/Prison
*already are*, informally. Promote that into an explicit first-class concept and
make **ShardZone one kind of it**. Leave `WorldSettlement` (the tile-area) alone.

This delivers exactly the user's goal ("shard zones as first-class map locations
in the same system as the civic places") at a fraction of the risk of a
Settlements rewrite.

---

## 3. Proposed design — `PoiKind.ShardZone` + explicit location routing

1. **Add `PoiKind.ShardZone`** (append last, after Companion — preserves int
   serialization). World-scale kind.
2. **Placement (worldgen):** site 6 shard zones, one per fragment, via a
   guaranteed-reachable pass modeled on `SeedBootstrapOutpost` — distance-ringed
   from start, deep-wilderness / high-corruption bias, one per non-convergence
   kingdom where possible, each tagged with its `fragmentKey` (axiom/…/primal).
   Undiscovered at start; revealed by exploration like any POI.
3. **Interaction routing:** generalize the existing world-scale-POI dispatch so a
   ShardZone, when entered, launches its fragment arc's **trial + guardian** in
   place (reusing `LaunchGuardian` + `BuildGuardianEncounter`). The zone IS the
   `<f>_location_known` step — discovering the tile replaces the "seek" encounter;
   the rumor step can stay as an off-site breadcrumb that reveals the zone.
4. **On clear:** stamp `fragment_<f>_collected` (as today) + optionally grant
   staging (`GrantsStaging`) so a cleared vault becomes a forward base.
5. **Rendering:** distinct strategic-view icon + landmark beacon (reuse the
   `IsLandmark` halo/ring already built for secondary landmarks).
6. **Content:** `fragment_arcs.json` stays; the arc becomes *location-hosted*
   rather than free-firing. Debug N-rig still summons for testing.

Retained-but-optional: turning the zone into a multi-tile **sub-region** with its
own fog/step rules (the deferred "fragment sub-region") — this is the one part
that touches the sliding-window model and carries real risk. See fork Q1.

---

## 4. Open forks (need user direction)

- **Q1 — Point vs sub-region.** Single dramatic tile (Prison-pattern, low risk) vs
  dedicated multi-tile footprint with bespoke fog/approach (high fidelity, touches
  `WorldWindowBuilder`/window model, high risk). Recommendation: **point first**,
  earn the sub-region later.
- **Q2 — Placement + reward.** One-per-kingdom near seats (political, "the archmage
  guards the shard") vs deep-wilderness guaranteed-reachable (exploratory). And:
  does clearing a zone grant staging, or only the shard?
- **Q3 — Rumor step.** Keep the off-site rumor breadcrumb that reveals the zone, or
  make zones discoverable cold by walking into them?

---

## 5. Files this touches (point-first scope)

- `Scripts/Systems/Overworld/Expedition/PoiKind.cs` — add ShardZone.
- `Scripts/Systems/Overworld/WorldGen/WorldGenerator.cs` — `SeedShardZones` pass
  (sibling of SeedBootstrapOutpost); ScatterPois hook.
- `Scripts/Systems/Overworld/WorldGen/WorldWindowBuilder.cs` — POIType map.
- `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` — ShardZone entry →
  arc/guardian dispatch; on-clear staging grant + collected stamp.
- `Scripts/Systems/Strategic/StrategicView.cs` — icon/beacon for ShardZone.
- `Data/Encounters/fragment_arcs.json` — bind each arc to a `fragmentKey`/zone.
- `WorldData.WorldPoi` — optional `FragmentKey` string field.

No `WorldSettlement` changes in the recommended path.
