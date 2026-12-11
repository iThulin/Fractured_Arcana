# Session Log — 2026-07-15 (2) — Sliding expedition window (W-track, implemented + verified in-game)

Spec: `claude/expedition_window_sliding_v1.md`. All code on the working tree on desktop-2e3anmt (device_commit_files, mtime guards, zero rejections) — **built and playtested by user, VERIFIED WORKING; not yet git-committed** (user committing after the return-aware-build pass below). Verification checklist: `docs/w_track_verification.md` on disk.

## W0 audit findings (the load-bearing facts)

- Phase 1c window is keyed in a **local axial frame = worldAxial − stagingAxial** — a FIXED translation of world space, set once per expedition. Nothing needed rekeying; sliding = extending the same frame.
- The wall was purely implicit: tiles beyond the disc absent from `grid.Hexes`; `TryMoveTo` requires the neighbor to exist. Streaming hexes in IS removing the wall.
- Patrols freeze outside loaded tiles FOR FREE — `IsPassable`/`UpdateFogVisibility`/`StepToward` all fail closed on missing hexes. W2 (sim LOD) collapsed into W1.
- Combat return rebuilds the window around STAGING then places the party at its saved local coord — with sliding, the party can be outside the base disc. Fixed: `RestoreFromCombat` recenters to the saved coord before `_party.Initialize` (and see the return-aware Build below).
- Pre-existing bug fixed in passing: `OverworldFactionManager.BuildCandidateList` iterated `0..GridWidth` — only the southeast quadrant of a window-mode grid (local coords span ±R around (0,0)). Now iterates live hexes + deterministic sort.

## What shipped (5 files + 1 doc)

- **WorldWindowBuilder.cs** (rewritten): `StreamTo(grid, centerCol, centerRow)` diffs loaded set vs disc — load R=12, unload R=15 (hysteresis). `LocalOf`/`WorldOf`/`TryLocalToWorld` are now pure formulas (total over the world); the per-tile lookup dictionaries are gone. Pooling from the spec **deferred**: diff instantiation is ≤ the existing 469-tile deploy build; pool only if profiling says so.
- **ExpeditionManager.cs**: recenter when party drifts ≥3 from window center (`RecenterThreshold`); `HardWindowMode` export = old fixed window for A/B. Soft leash: `SupplyRange` 12 from nearest anchor (staging tile + all Available StagingPoints — outposts secured mid-run extend the line), bands of 3 hexes at +1/+2/+3 HP/step (cap 3), NOT ward-reducible. HUD supply readout replaces the explored-ratio line; deploy readout prints leash terms. Extraction RULED per spec: free only ON an anchor; button becomes "Emergency Extract" elsewhere → ConfirmationDialog → §5b `ApplyWipe` at tier 2 (15% death, Sworn −10, survivors injured 1–2 lunations; AMENDS K2.5's "no death outside losing fights") + `Cycle.PendingStraggleLunations += 1`; spoils kept. Silhouette⇒Charted write-back in `WriteVisibleToWorld` — expeditions leave a persistent Charted corridor (resolves v2 §9 "Charted state source").
- **StrategicView.cs**: lunation tick extracted to `RunLunationTick` (council → corruption → infirmary, canonical order); `ProcessPendingStraggle` in `_Ready` pays the straggle debt with full ticks before anything renders; conjunction can land from a straggle.
- **CycleState.cs**: `PendingStraggleLunations` (serialized — quit can't dodge the time cost).
- **OverworldFactionManager.cs**: candidate-list quadrant fix.

## VERIFIED IN-GAME (user playtest logs, 2026-07-15 evening)

- **Wall gone / streaming**: party pushed 40+ hexes cross-kingdom (Dustreach → Cogwork Reach → Boreal March), slides logged every ~3 steps at +~75/−~78 tiles; **live count bounded 391–583** (< disc(15)=721; dips to 391 at world edge = clipped disc, correct). Prediction P1 holds. No hitches reported, incl. a one-shot +417/−363 restore recenter.
- **Leash**: bands 1→2 charged exactly per table (+1 at 13–15, +2 at 16–18); death by leash routes through FailExpedition → tier-2 wipe rolls → discoveries retained. Band-crossing + drain messages correct.
- **Check #7 (the crash candidate)**: patrol combat at local (9,−21) — far outside the base disc — round-tripped clean: rebuild, slide to party, patrols restored + routed. Negotiation round-trip mid-slide also clean.
- **Emergency extraction end-to-end**: tier-2 wipe rolls fire, spoils banked, and on return to the strategic map the straggle lunation advanced WITH the full tick (Herald echoes delivered, corruption spread, L2→L3). `ProcessPendingStraggle` works.
- **Anchors accumulate**: settlement discovery + outpost secured mid-run → next deploy launched FROM 'Settlement' (70,54). The anchor loop closes.
- **Patrol pursuit across the slide**: committed patrol chased and captured 21 hexes out — pursuit works over streamed ground.
- NOT yet explicitly checked: HardWindowMode A/B parity, Charted-corridor visual on the strategic map, patrol freeze/resume (#9), leash P3 exact-sum (long trek ran with UnlimitedSteps, which correctly skips all drains incl. leash).

## Post-playtest pass: return-aware Build (APPLIED, same session)

The +391/−469 double-build on far-afield returns is fixed on the tree (3 files re-committed):

- `WorldWindowBuilder.Build(grid, Vector2I? centerLocal = null)` — builds the initial disc around an arbitrary local coord (falls back to staging if off-world). Log line now tags `[staging]` vs `[return]`.
- `ExpeditionManager._Ready` — when `router.HasPendingReturn && !HardWindowMode`, builds directly around `SavedPartyCoord`; `RestoreFromCombat`'s recenter remains as an idempotent safety net (adds/frees 0 when Build did its job).
- **Regression closed in the same pass**: with a return-centered window far from staging, `SpawnWildsPatrol`'s 5–9 ring around the entry is unloaded → no token → `RestorePatrolPositions` had nothing to restore and the wilds patrol silently vanished for the rest of the expedition (archmage-less kingdoms only). Fallback added: if the ring yields no candidates, any passable loaded tile qualifies (spawn spot is irrelevant on returns — restore teleports it). Archmage patrols were never at risk: count comes from `BasePatrolCount` and positions are overwritten on restore.
- Retest hint: repeat check #7 in an archmage-less kingdom (Amber Downs / Ashfeld Crossing) and confirm `[WindowBuilder] Built window @ (…) [return]` plus the wilds patrol surviving the round-trip.

## Post-playtest observations / small follow-ups

1. ~~Wasteful double-build on far-afield returns~~ — **FIXED** (see pass above).
2. **Leash is tuned for a companioned pool**: solo wizard (pool 20) dies in ~10 band-2 steps. Probably correct (deep pushes aren't solo work) — revisit only if solo probing should be viable.
3. **Band-crossing toast is overwritten** by the same-step drain message (single info label). Cosmetic; needs a toast queue if it should land.
4. Content gap surfaced: `res://Data/Negotiations/dustreach_commander.json` missing (falls back to generic_merchant) — pre-existing.

## Found, NOT fixed (flagged for user)

**Vista-bias neighbor capture off-by-one on odd columns** — `ExpeditionManager.CommitCombat` treats the grid-local AXIAL combat coord as OFFSET (`OffsetToAxial` → step → `AxialToOffset`); for odd local q the ±q neighbors land one row off, so the vista world-adjacency bias reads the wrong overworld tile there. One-line fix (`_grid.Hexes[hexCoord + new Vector2I(dq, dr)]`), left out to keep the delta pure W-track.

## Deviations from the spec (all noted inline in code)

- Node pooling deferred. W2 folded into W1 (freeze is implicit).
- Waystation-as-anchor: N/A — overworld spell system not built yet; revisit when it lands.
- "Tier-15 band" implemented as territoryTier 2 in `ApplyWipe` (that IS the 15% band).
- Straggle debt lives on CycleState (serialized), not PlayerSession, to close the save-quit exploit.

## Next / standing

- **User: git-commit the W-track** (6 files + the 3-file return-aware pass, incl. docs/w_track_verification.md). Working tree also carries the earlier uncommitted rendering-overhaul surface — keep the commits separate.
- W4 remainder: strategic-view reach-estimate on staging select; overworld fringe/vista ring; spell text passes — cosmetic, unblocked.
- Design watch: patrol coverage of newly streamed ground (deep pushes are unpatrolled once staging patrols freeze behind — candidate ruling: spawn on first entry into a new kingdom's territory). Also observation #2 above (leash vs solo pool).
- Leash/extraction numbers are starting values; tune {OperatingRange 40, SupplyRange 12, bands} as one set after a non-debug playtest.
