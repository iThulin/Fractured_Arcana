# Session log, 2026-09-29: campus doctrines slice 2 (facets, school seats, Crucible of Storms)

Spec: `docs/campus_building_upgrades_design_v1.md` §8-§9. Slice 1 confirmed working in-engine by Magos before this slice. Applied uncommitted to the Mac tree on top of slice 1; patch copy `Claude outputs/campus_seats_slice2_2026-09-29.patch`. 21 files, +1093/-20. **Not compiled.**

## Built

- **Facets** (`Facets.cs`). Eternal flags `facet_<school>_<source>` on `MetaNarrativeFlags` (no new save struct). Sources per fragment school: survey (`ShardZone.Surveyed`), gate (guardian cleared or gate opened; also implied by a claimed fragment), sanctum (claimed, this or any earlier timeline), seat (the school's archmage Allied/Coerced/Overthrown), blight (retrieved). The first four come from `Facets.Sweep`, run inside `ProgressionSweep.Run` on every save; each grant posts a scrying-desk note. Druid: seat only for now (green facets wait on story work). Adept: counts every facet held.
- **Blight facet site.** Lunation tick (`StrategicView`, after the wand refill): when a zone's kingdom first has corruption ≥ 1, a Narrative POI is sited on the nearest free wild tile ≥ 3 from the zone centre (`WorldGenerator.SiteRuntimePoiNear`, new), `ShardZone.FacetSitePoiIndex` records it, and a Messenger goes to the desk. A dive stepping onto it takes the facet before any encounter fires (`ExpeditionManager.TryRetrieveFacet`) and spends the POI. First-draft retrieval lines for all six fragments; story work owed.
- **School seats.** `Building.IsSchoolSeat`, `BuildingTier.RequiredFacets`. `CampusConstruction.SeatGateReason`: T1 needs the school declared (not facets, protecting DeclarationService §7a); later tiers need that many facets. `TryBuildOrUpgrade` now gates through `CannotBuildReason`, and the campus build button reads the same gate with the reason as tooltip. `Charters.IsFreeSeat`: the seat of the timeline's school takes no Grand Hall slot and its first fill is free.
- **The Crucible of Storms** (`crucible_of_storms.json`, `SchoolSeats.cs`, `ElementalAttunement`). T1 Fronts: `CycleState.CrucibleFront`, set on the new School Seats tab; every Elementalist opens a fight with 1 attunement in it. T2 Standing Weather (3 facets): on victory each Elementalist's charges halve (round down) into a carry the next fight of the expedition opens with; the carry is spent by the fight that uses it, and cleared at a fresh expedition and at sortie end. T3 (5 facets) doctrines: Monoelement (`BurstAt` 3, charging an element empties the others) or The Confluence (the third different element cast in a turn adds a free burst of that element, charges kept, once per turn; resets in `Decay`, the per-turn call). Hooks: `SchoolSeats.ApplyCombatStart` after attunements initialise, `SchoolSeats.RecordVictory` in `DeclareVictory`.
- **School Seats panel** (`CampusSeatPanel`, tab 11, door `seats`, floatable in the city view): per seat, tier, facets held and a hint for each missing one, the next tier's gate text, the doctrine in force, and the Crucible's front picker.
- **Debug:** Guild panel, PROGRESSION: "Grant Elementalist Facets" (all five).
- **Asserts:** `CharterSaveAssert` now also covers `CycleState.CrucibleFront` and `ShardZone.FacetSitePoiIndex` (and their legacy defaults).

## Rulings made in-session

1. Coerced archmagi yield the seat facet without a Corrupted mark; the design's "Corrupted-flagged like an extorted shard" has no facet-side consumer yet.
2. The weather carry is runtime state (like the combat round-trip); a quit mid-expedition drops it.
3. Fronts apply to every fight an Elementalist is in (castle and posting defense too), not only field-party fights. Simpler and still one element a timeline.

## Known sharpness

- Under Monoelement, a front plus a carry can leave an element sitting at 3 without bursting; it bursts on the next cast of that element. The attunement UI may still show pips to 4.
- An existing save's first sweep may post several facet notes at once (retroactive grants).

## Owed

- `dotnet build`; `.uid` files for Facets.cs, SchoolSeats.cs, CampusSeatPanel.cs.
- Assert Round-Trips: CHARTER section ALL PASSED (now includes the seat fields).
- In-engine: declare Elementalist; build and site the Crucible (T2 refuses with "Needs 3 Elementalist facets"); set a front on the Seats tab; start a fight: the Elementalist opens with 1 in it. Debug-grant facets; raise T2; win a fight with charges up, next fight opens at half. Raise T3; the Grand Hall shows the Crucible as your school's free seat; charter Monoelement (bursts at 3, casting another element empties the first) or Confluence (fire, ice, storm in one turn: the storm cast adds a free burst).
- Blight site: needs a kingdom at corruption ≥ 1; pass a moon, the desk gets a Messenger, dive to the site, the facet is taken.
- Story work for all facet sources (Magos).
