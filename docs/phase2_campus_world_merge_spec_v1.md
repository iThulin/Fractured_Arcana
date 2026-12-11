# Phase 2 — Campus ↔ World Full Merge — Architecture Spec v1

Status: DRAFT for direction confirmation. Verified against the live tree.
Author: Claude (Cowork), 2026-08-09.
Decision taken (user, 2026-08-09): **Full merge** — the campus becomes the
closest zoom level of the home tile inside the world atlas; no separate campus
scene, long-term.

## The counterargument you should hear first
A single-commit merge of the two 3D systems is the riskiest change in this entire
effort, and the one most likely to leave the build broken for a long stretch —
especially with no compiler reachable here (static verification only). The full
merge is the destination; it must be **reached in stages that each keep the game
playable and are independently verifiable**. "Full merge" ≠ "one big-bang
rewrite." Everything below is built around that. (High confidence.)

## Ground truth (live tree)
Two separate 3D systems, two scenes:
- **StrategicScene** → `WorldAtlas3D` — the whole `WorldData` in 3D (hex prisms
  via MultiMesh, POI/settlement/staging markers, settlement Label3Ds). Where
  expeditions launch. Read-only renderer + camera: pan, wheel-zoom
  (`_camDist` 6–150), `FocusTile(col,row)`, `ZoomChanged(zoom01)`,
  `RebuildMarkers()`, `SetWorld(...)`.
- **CampusScene** → `CampusScreen` — the guild GROUNDS as its own 3D hex grid
  (`CampusGridManager` in a `SubViewport`) + buildings + landmarks, under a tab
  bar and nine panels.

The shell is **already built for this merge**:
- `CampusScreen.Show(CampusPanelId)` is THE single entry a system is opened by;
  the tab bar and campus-building clicks both call it (via
  `CampusLocationRegistry`, keyed off `Building.HostsSystem` in JSON).
- The tab-extraction plan's Phase 3 is exactly "the campus map replaces the tab
  bar; both are selectors calling `Show`." The bar is deletable, not
  replaceable.

Home-siting data (built this session, committed): `WorldData.HomeX/HomeY`,
`WorldSettlement.IsGuildHome`, `CampusMapSaveData.EntryDockType` resolved from the
home tile.

## Target experience
One continuous 3D world. Zoomed out: the atlas (pick expeditions, read the war).
Zoom into your home city: descend into the campus grounds at the closest LOD,
campus panels as overlays reached by clicking buildings. No "campus vs strategic"
scene split in the player's head.

## Staged build order (each stage ships playable)

**Stage 0 — Home siting data. DONE (committed this session.)**

**Stage 1 — The home is a visible place. (Low risk; do first.)**
- `WorldAtlas3D.RebuildMarkers`: a distinct **home marker** + guild-name
  `Label3D` at `HomeX/HomeY`.
- Campus Guild panel: a **location readout** — "Seat of <Guild>, in <region>" +
  dock type. (`CampusGuildPanel`, text only.)
Result: the guild is visibly located in the world, both directions. No behaviour
change to either scene.

**Stage 2 — "Descend into your city." (Medium; the pragmatic 80% of the feel.)**
- On the atlas, clicking the home city (or a Home affordance) triggers a
  zoom-in: `FocusTile(HomeX,HomeY)` + animate `_camDist → CamDistMin`, then
  `ChangeSceneToFile(CampusScene)` at the bottom of the zoom.
- Leaving the campus reverses: return to the atlas framed on the home tile,
  zooming back out.
This is the **transition veneer** — still two scenes, but the matched
zoom-in/zoom-out dissolve reads as one continuous descent. Preserves 100% of
campus + strategic functionality. This alone delivers most of what "the campus is
a place in the world" feels like.

**Stage 3 — Single-scene merge. (Largest + riskiest; the true full merge.)**
- Bring the campus grounds (`CampusGridManager`) into the atlas scene as the
  closest LOD of the home tile: below some `_camDist`, over the home city, the
  world-tile render yields to the campus-grounds render; campus panels become
  overlays (the `Show(panelId)` machinery already works from building clicks).
- Reconcile the two camera rigs + input controllers into one (the biggest single
  risk). Keep the expedition-launch flow (staging points, deploy window,
  warfronts) reachable from the merged view.
- Move world-gen trigger + campus seeding into ONE ordered startup (today
  `EnsureCycleWorld` fires on the `EnterStrategicMap` scene change; a single
  scene needs the tab-extraction §6 "one ordered startup: seed save, build
  panels, wire input, refresh").
- Delete the CampusScene/StrategicScene split.

**Stage 4 — Dissolve the tab bar (tab-extraction Phase 3).**
Campus buildings on the grounds map become the only selectors; remove the tab
bar. Independent of Stage 3; completes the diegetic-campus vision.

## Why this ordering
Stages 1–2 are visible, safe, and deliver ~80% of the felt result while the game
stays shippable at every commit. They also de-risk Stage 3: the home marker, the
data binding, and the zoom transition all get proven in-engine before the
irreversible single-scene surgery. Stage 3 is then a focused effort against
proven pieces, not a leap.

Bonus: Stage 3 creates the **Locale/SiteMap** generalization (a world tile that
renders a built interior at closest zoom) that the original vision's **large-city
zones** (services + siege + explore) also need — so Stage 3 is the shared gateway
to Phase 3 of the whole project. Doing it carefully pays twice.

## Recommendation
Build **Stage 1 now**, then Stage 2; prove both in-engine; then commit to Stage 3
as its own effort. Start Stage 1 immediately (atlas home marker + campus location
readout).
