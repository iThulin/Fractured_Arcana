# Session log — 2026-08-08 — World Atlas 3D prototype tab + convergence Step 1

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana` (cloud session via device bridge). Working tree was clean at `74c3279`. **UNCOMMITTED.**

## Context
Expedition-menu visual redesign exploration (this session, earlier): two HTML mockups (painterly map-table vs Civ-style 3D hex terrain); user chose the 3D direction and asked for the existing worldgen/overworld systems translated into a real in-engine 3D world map, as a new Campus tab for side-by-side comparison with the 2D strategic view. Art-direction north star (user, via GoT title-sequence reference): the world as a **crafted clockwork model under a lamp**. Explicit user constraint: **terrain types must stay visually distinguishable** — sepia "Model lens" REJECTED; hues stay, harmonize gently only.

## Built (atlas)
- **`Scripts/Systems/Strategic/WorldAtlas3D.cs`** (new) — `Node3D` renderer for the SAME `WorldData` StrategicView paints. Hex prisms via MultiMeshes, rivers/roads as edge-box MultiMeshes (bits 0–2 ownership), markers + `Label3D` names, flat-top odd-q layout matching `HexCoord`, fixed-yaw camera (drag-pan, wheel-zoom, pitch easing), ray-pick tile inspect. All four lenses; discovery law respected (Unseen = flat void slab; Charted = full height dimmed).
- **`Scripts/Systems/Campus/CampusAtlasPanel.cs`** (new) — `CampusPanel`: lens buttons, Reveal + Filmic toggles, tile readout, SubViewport with `OwnWorld3D = true` (load-bearing) + `Msaa3D 4x`. World: `ActiveSave.Cycle.World` else standalone seed 12345 (= StrategicView.StandaloneSeed). Lazy + statically cached.
- **`CampusScreen.cs`** — "Atlas" tab wiring (index 9). **`CampusLocationRegistry.cs`** — `CampusPanelId.Atlas = 9`.

## CONFIRMED WORKING (user screenshots ×3)
158×96 cycle world renders; pass-2 screenshot shows the crafted-model look landing (tilt-shift + raking light + ocean dissolve all working). User: "ok we're getting somewhere."

## Visual passes
**Pass 1:** shadows on, land/water MultiMesh split (water seamless, ocean dissolves toward WorldDeep at depth/14 ×0.65), terraced heights (5 steps, ×2.6, terrain bumps), grade+jitter (`TileColor(t,col,row)`).
**Pass 1b** (fix "land very dark" — three darkening knobs had multiplied): ambient fill (0.44,0.43,0.54)@0.55, sun 1.4 + ShadowBlur 1, Grade = sat×1.12/val×1.02. Lesson: lighting owns brightness, grading owns richness.
**Pass 2** (crafted model): post shader on SubViewportContainer (`PostShaderCode` — tilt-shift 9-tap bands, vignette, gentle warm grade mix 0.45, subtle CA; Compatibility has NO CameraAttributes DoF, container canvas shader is the route; Filmic button A/Bs by attach/detach), raking amber sun `RotationDegrees(-27,-35,0)` @1.8, land satin 0.65 / water lacquer 0.15 / metallic settlements & staging beacons, close pitch 40°.
**Stage 1** (close-zoom explorability): `CamDistMin 6`, `ZoomChanged` → panel lerps `blur_strength` 0.5–3.2 / `focus_width` 0.42–0.16, decoration MultiMeshes (trees 2–3/Forest tile, cap-stones Mountain/Volcanic 40%, snow spires 40%) — deterministic hash placement, **Explored-only**.
**Window preview** (stage-2 seed): click a staging point → radius-12 violet ring, window tiles lifted +0.18, **walkable ghost party token** (tween hop inside; click outside dismisses). Pure WorldData.

## Expedition convergence
Subagent audit of ExpeditionManager (212KB) + grid/fog/tokens/router/window-builder → **`docs/atlas_expedition_convergence_v1.md`** (the living plan; read it before touching this seam). Verdict **(B) moderate**; extraction order FogModel → OverlayModel → WorldData queries → token models → `IExpeditionWindowView`.

## Convergence Step 1 — ExpeditionFogModel (DONE this session)
- **`Scripts/Systems/Overworld/Expedition/ExpeditionFogModel.cs`** (new) — plain dict coord→FogState; absent = Hidden (same answer the old TryGetValue-miss gave). Scope = the loaded window.
- **`FogOfWarManager.cs`** (rewritten around the model) — `FogAt`/`SetFog` (model-first, node mirror + redraw; no-op on unloaded, matching all old guards), `SyncFromWindow()` (node→model re-mirror; lossless because every mid-run write is model-first), `EffectiveFog` node-fallback (a missed sync degrades to old behaviour, never to false-Hidden). UpdateVision/RevealLandmarks/RevealSecondaryLandmarks route through the model; landmark loop sets `IsLandmark` BEFORE SetFog so the redraw catches the beacon styling.
- **`ExpeditionManager.cs`** (7 edits) — `WriteVisibleToWorld` iterates `_fog.Model.All` (**the flip: world Discovery now derives from data, the render-state scrape is gone**); `RevealShardZone`, both hover-tooltip gates, `VisiblePatrolCoords`, `RevealAllFog`, `RefreshWindowSilhouettes` all via `_fog.FogAt`/`SetFog`; `SyncFromWindow()` called after window Build (post-AddChild) and after every `StreamTo` in `RecenterWindow`. **Zero `.Fog` references remain in ExpeditionManager.**
- Deliberately NOT migrated: `PatrolToken:229` and `RoamerToken:90` fog-visibility switches (display reading the display mirror — Step 4), `OverworldHex.RefreshVisuals`, `WorldWindowBuilder.FogFromDiscovery` node seeding (sync picks it up). Repo-wide grep confirms these are the ONLY remaining `.Fog` readers (plus unrelated combat-atmosphere fog).
- Behavior contract: identical. Verification protocol is in the convergence doc (deploy/slide/combat-return/hover/spell-chart/reveal-all/shard-sighting).

## Deliberate choices
- Color logic = MARKED COPY of StrategicView's lens methods; extract to shared `TileColors` if adopted (Grade/Jitter/dissolve/post are 3D-only).
- Read-only tab: no deploy; StrategicView stays functional.
- No sepia lens; warmth lives only in amber light + low-mix post grade (Filmic-off removes it).

## Verify
Static only (no .NET SDK reachable). Balances: WorldAtlas3D 141/141 · 522/522; CampusAtlasPanel 20/20 · 81/81 (shader 3/3 · 41/41); ExpeditionManager 416/416 · 1746/1746; FogOfWarManager 18/18 · 78/78; ExpeditionFogModel 1/1 · 8/8. Device copies verified byte-identical to edit base before commit (mtime + size). Earlier passes proven in-engine by user runs; Stage 1 + preview + Step 1 not yet compile-run.

## Next candidates
Play a full expedition against the Step-1 verification protocol (convergence doc) → then Step 2 (`WindowOverlayModel`). Atlas pass 3 content: cities as mechanisms (tower clusters + brass gear discs; Convergence as rotating astrolabe), rivers recessed, kingdom-border ink.

## NOT done / caveats
- Stage 1 + preview + Step 1 not compile-run — errors panel first. Filmic toggle isolates the post shader if Compatibility rejects it.
- Shadow speckle fallback: `ShadowNormalBias = 3f`.
- `.cs.uid` siblings generate on project open — commit alongside (three new .cs files now: WorldAtlas3D, CampusAtlasPanel, ExpeditionFogModel).
- **Device-bridge git quirk**: git via bridge leaves undeletable `.git/index.lock`; zero-byte locks moved to `_to_delete/` — trash it; run git from a normal terminal.
