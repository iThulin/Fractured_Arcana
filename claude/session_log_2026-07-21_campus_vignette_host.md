# Session log — 2026-07-21 — Step 2: Campus vignette host

Model claude-opus-4-6. Continues the 9-step quest system build. Step 1 (quest event shim) was completed and committed in a prior session. This session completes Step 2.

## Scope

Step 2: add authored landmark markers to the campus hex grid and host narrative encounter panels from the campus screen. The campus tab in `CampusScreen.cs` already has a spatial hex grid (`CampusHexGrid`) inside a 560×560 SubViewport. This step layers landmarks onto that grid and wires the narrative encounter flow.

## Built (3 files)

### `Scripts/Systems/Campus/CampusLandmarkData.cs` (new)
- `CampusLandmarkData` class: Id, DisplayName, HexLabel, Q/R axial coords, Beats list, RestoredFlag
- `LandmarkState` enum: Ruined / Active / Restored — derived from flags via `State(hasFlag)`
- `LandmarkBeat` class: GateFlag (prerequisite), CompletionFlag (set on resolve), Encounter (NarrativeEncounterData)
- `GetEncounter(hasFlag)` returns the current beat's encounter, or null if fully restored
- `CampusLandmarkRegistry` static class: 6 authored landmarks matching quest hooks compendium §1:
  - **Belfry** (0,-4): warding bell restoration arc (2 beats)
  - **Refectory** (3,-4): communal hearth / feastmaster arc (2 beats)
  - **Infirmary** (-3,1): collapsed ward / healer's garden arc (2 beats)
  - **Observatory** (3,1): shattered telescope / star-lens arc (2 beats)
  - **Gatehouse** (0,4): barricaded gate / warden arc (2 beats)
  - **Uncatalogued Wing** (-3,-1): sealed stacks / curator arc (2 beats)
- Flag conventions: `campus_<name>_b<N>` for beat completion, `campus_<name>_restored` for full restoration
- Each choice sets timeline flags via SetFlags; some set SetMetaFlags for permanent progression

### `Scripts/Systems/Campus/CampusHexGrid.cs` (modified)
- New `LandmarkClicked` event (Action<string, Vector2I>)
- `LoadLandmarks(Func<string,bool> hasFlag)`: stamps landmark state onto matching hex tiles from `CampusLandmarkRegistry.All`; skips hexes occupied by buildings
- CampusHex extended: `LandmarkId`, `LandmarkState` fields
- Landmark palette: Ruined = plum-grey, Active = soft violet, Restored = calm teal
- Input priority: landmarks > buildings > empty tiles (outside build mode)
- Landmarks excluded from build-mode placement targets
- Small diamond glyph marker for active landmarks

### `Scripts/Systems/Campus/CampusScreen.cs` (modified)
- New fields: `_campusNarrativePanel` (NarrativeEncounterPanel), `_campusToasts` (ToastManager), `_activeLandmarkId`
- `BuildCampusTab`: wires `LandmarkClicked += OnLandmarkClicked`, creates the narrative panel (overlays whole tab) and a campus-local ToastManager
- `LoadCampusHexGrid`: calls `_campusHexGrid.LoadLandmarks(save.HasFlag)` after LoadFromSave
- `OnLandmarkClicked`: looks up landmark from registry, gets current encounter via `GetEncounter(save.HasFlag)`, shows NarrativeEncounterPanel with full gating context (hasFlag, activeSchool, currentGold)
- `OnCampusNarrativeCompleted`: full Snapshot-Mutate-Diff-Toast pattern:
  - QuestNotifier.Snapshot before mutation
  - Apply GoldDelta, SetFlags (→ WorldFlags), SetMetaFlags (→ EternalLedger.MetaNarrativeFlags)
  - Tranche 2 reward verbs: ItemReward, CompanionUnlock, Reputation, LoreId
  - SaveManager.Save()
  - QuestNotifier.NotifyNew → push toasts to _campusToasts
  - Refresh hex grid (landmark visuals update), building list, gold label

## Key design decisions

- **Campus ToastManager**: expedition toast host doesn't exist on campus. Added a separate `_campusToasts` instance on CampusScreen (same ToastManager class). This closes the "campus toast host" item parked from the 2026-07-18 toast session.
- **No HP/StepDelta on campus**: campus encounters don't modify expedition HP or steps (those are expedition-only state). GoldDelta still applies since gold is persistent.
- **No SpellReward/LaunchGuardian on campus v1**: combat routing from campus isn't wired (EncounterRouter return-path dodge). Spell acquisition and guardian launches are expedition-only for now. Campus beats are authored as narrative choices with costs, not real combat.
- **Landmark vs Building separation**: landmarks are fixed authored locations; they don't participate in build/place/upgrade flow. The hex grid routes clicks to the right handler based on what occupies the tile.
- **Restored landmarks**: once all beats are completed (RestoredFlag set), clicking shows "fully restored" status text instead of an encounter. The hex renders in calm teal.

## Verify

Static (no Godot SDK in sandbox): brace balance verified on all three files (CampusScreen 2949 lines, CampusHexGrid 494 lines, CampusLandmarkData 688 lines). API surface cross-checked:
- CampusScreen wires `LandmarkClicked` (event exists in CampusHexGrid ✓)
- CampusScreen calls `LoadLandmarks(save.HasFlag)` (method exists in CampusHexGrid ✓)
- CampusScreen calls `CampusLandmarkRegistry.Get(id)` and `.GetEncounter(hasFlag)` (both exist ✓)
- CampusScreen calls `NarrativeEncounterPanel.ShowEncounter(encounter, hasFlag, activeSchool, currentGold)` (signature matches ✓)
- CampusScreen calls `_campusToasts.Push(qt.Text, qt.Kind)` (ToastManager API ✓)
- CampusScreen calls `save.HasFlag`, `save.SetFlag`, `save.Gold`, `SaveManager.Save/MarkDirty` (all confirmed in GuildSaveData ✓)
- Snapshot-Mutate-Diff-Toast pattern matches ExpeditionManager.OnNarrativeCompleted ✓

Confidence: high (additive changes; narrative panel is reused from expedition; ToastManager is the same class; flag-setting follows established patterns).

## NOT done / caveats

- **No compile run.** All verification is static. Layout positioning (narrative panel overlay, toast placement) may need tuning once seen in-game.
- **Device not connected** at session end. Files delivered via SendUserFile; user needs to place them in `Scripts/Systems/Campus/` and commit.
- **SpellReward and LaunchGuardian** are not handled in campus encounters — expedition-only until EncounterRouter supports campus return paths.
- **No HP/StepDelta** on campus (no expedition context). If a campus beat ever needs HP effects, that's a future extension.
- **Campus encounter Id tracking**: encounters are not added to `CompletedEvents` (that's expedition-specific for preventing re-triggering). Campus beat gating uses flag progression instead — once a beat's CompletionFlag is set, `GetEncounter` advances to the next beat automatically.

## File placement

All three files go in `Scripts/Systems/Campus/`:
- `CampusLandmarkData.cs` — new file
- `CampusHexGrid.cs` — replaces existing
- `CampusScreen.cs` — replaces existing

## Parked

EncounterRouter campus return path · SpellReward on campus · campus HP effects · multi-hex landmark footprints · landmark sprite/model art · click-to-dismiss toasts · Step 3 (quest tracker + conditions)
