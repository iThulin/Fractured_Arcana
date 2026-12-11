# Session log — 2026-08-09 — Phase 1 gap fixes + Phase 2 foundation

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana` via device
bridge. **UNCOMMITTED** (git from a normal terminal). Continues
`claude/session_log_2026-08-09_founding_scenarios_phase1_m1.md`.

## Phase 1 gap fixes (committed)
- **Reinforcement enemy scaling** — `CombatManager.SpawnRegistryUnit` now applies
  `ScenarioEnemyMult()` only when `teamId != 0`, so enemy reinforcement waves take
  the founding difficulty while PLAYER summons (Necromancer risen, etc.) do not.
- **Boss scaling** — NO change needed: bosses are `EncounterTier.Boss` built as
  `EncounterDefinition`s and spawn through `QueueEncounterFromContext`, which is
  already scaled by `ScenarioEnemyMult()`. Verified via the encounter architecture.
- **Base founding gold** — `SaveManager.NewGame` seeds `Cycle.Gold = 200`. The
  scenario `StartingGold` delta (applied in NewGameScreen, floored at 0) now bites:
  Gentle 400 / Standard 200 / Harsh 100 / Brutal 0. Value is tunable.

## Phase 2 foundation — campus as a real place in the world (committed)
The data substrate for "the campus is an actual region the guild is located at."
Additive; no behaviour change until a renderer/UI reads it.
- **`WorldData.HomeX/HomeY`** (−1 until set) — the guild's home tile this cycle =
  the start capital (`capitals[0]`). Eternal campus, per-cycle binding (world
  reseeds each timeline).
- **`WorldSettlement.IsGuildHome`** — flags the seat city that hosts the campus.
- **`WorldGenerator.SeedStaging`** sets `HomeX/HomeY` and flags the home settlement
  (`SettlementAt(start)`), which is the seat City grown from `capitals[0]`.
- **`CampusScreen.EnsureCycleWorld`** resolves the long-dead `CampusMapSaveData
  .EntryDockType` ONCE from the home tile's terrain (coast/adjacent-water → "Dock",
  else "Skydock"). Eternal property; never recomputed.

Verify (static): brace/paren 0 on all five files; presence-greps pass. Not
compile-run.

## Phase 2 — remaining pieces (NOT yet built)
1. **Home marker on the world views** — a distinct marker + label (guild name) at
   `HomeX/HomeY` in `WorldAtlas3D` (3D) and `StrategicView` (2D). Low-moderate
   risk; makes "the guild is located here" visible. Planned next.
2. **Location readout in the campus** — the guild identity panel shows "Seat of
   <Guild>, in <region>" + dock type. Low risk. Planned next.
3. **Enter-the-campus-by-zoom** — the big fork (see below). The campus is its own
   scene (`CampusScene.tscn`) today, reached by a hard scene change.

## Stage 1 — the home is a visible place (DONE, committed)
Per `docs/phase2_campus_world_merge_spec_v1.md`. Both directions now show where
the guild sits, no behaviour change to either scene.
- **`WorldAtlas3D.RebuildMarkers`** — the `IsGuildHome` settlement ALWAYS renders
  (bypasses the discovery gate) as a distinct taller glowing **violet** block
  labelled `"<GuildName> — your seat"` (guild name from
  `SaveManager.ActiveSave.Ledger`), vs the gold seat / arcane-blue settlement
  markers. Reuses `AddMarker` / `MakeLabel` / `MarkerPos`.
- **`CampusGuildPanel.RefreshGuildIdentityPanel`** — a full-width **SEAT** line
  under the stats: `SeatDescription(save)` = home city + region (from
  `Kingdoms[homeKid].DisplayName`) + resolved dock; before the cycle's world
  exists it falls back to the founding realm name (`FoundingScenario.DisplayName`
  `(unentered)`). Full-width line, not a stat column, so it can't crowd the row.

Verify (static): brace/paren 0 on both files; presence-greps pass. Not compile-run.

Caveat: `IsGuildHome` / `HomeX` are per-cycle GEN data, so a save whose world was
generated BEFORE this session won't show the home marker until its next world gen
(new cycle). New guilds show it immediately. Graceful — no error, just absent.

## Stage 2 — descend/ascend zoom transitions (DONE, committed)
The transition veneer from `docs/phase2_campus_world_merge_spec_v1.md` — the
campus↔world scene changes now read as one continuous zoom. Deliberately does NOT
change any click semantics (home-tile deploy is untouched); only the existing
transitions gained the swoop.
- **Ascend (2a, campus→world):** `PlayerSession.ZoomFromHomeOnOpen` (one-shot) set
  by `CampusScreen.EnterStrategicMap`; `StrategicView` (after atlas setup) calls
  `WorldAtlas3D.SnapToTileClose(Home)` then `FlyToOverview()` — start framed on the
  home city, swoop out to the world. New `SnapToTileClose(col,row)` on the atlas
  (instant camera set at `CamDistMin`).
- **Descend (2b, world→campus):** `HudManager`'s Return-to-Campus button now calls
  `ReturnToCampus()` → if `CurrentScene is StrategicView`, `TryDescendToCampus()`
  (new) `FlyToTile(Home, 8f)`, locks input, and after a 0.85 s SceneTreeTimer
  `ChangeSceneToFile(CampusScene)`. Non-strategic screens fall back to the plain
  warp unchanged.

Verify (static): brace/paren 0 on all six Stage-2 files across the two commits;
presence-greps pass. Not compile-run.

Watch on compile: `SceneTreeTimer.Timeout += () => ...` (Godot 4 C# signal-event
form) and `GetTree().CurrentScene is StrategicView` (the strategic scene's root
must carry the StrategicView script) — both standard, but confirm in-engine.

Next: Stage 3 — the true single-scene merge (campus grounds as the home tile's
closest LOD inside the atlas). Largest + riskiest; its own focused effort.

## The fork (needs a design call)
How ambitious is "entering the campus" from its world location?
- **A. Marked-scene only** — keep the campus scene; just mark + label the home on
  the atlas and show the location in the campus. Cheapest; communicates "located
  at" without a literal zoom. (≈ pieces 1+2 only.)
- **B. Zoom transition veneer** — keep the campus scene, but frame enter/leave as a
  camera zoom into/out of the home city on the atlas (animate, then swap scenes).
  Medium; preserves all campus functionality, adds the "descend into your city"
  feel. RECOMMENDED as the next real step.
- **C. Full merge** — campus becomes the highest LOD of the home tile inside
  `WorldAtlas3D`; no separate scene. Largest + riskiest; closest to the "one
  continuous world" ideal but reworks the campus shell.
