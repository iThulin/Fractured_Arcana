# Fractured Arcana — Handoff (quest system COMPLETE through Step 9)

**Status update 2026-07-22:** All 9 steps of the quest-system architecture
(`docs/quest_hooks_compendium_v1.md` §7) are implemented and committed to the
Windows repo (`D:\Development\Fractured Arcana`, commits `df899d8` + `a4c2630`).
Read `claude/session_log_2026-07-22_step9_campus_combat_roundtrip.md` for Step 9
details and the in-Godot verification checklist.

**IMPORTANT — no compile has ever run.** All verification has been static
(multi-agent cross-reference audits). Two compile-breakers from Steps 5–8 were
found and fixed this session (stale duplicate `ExpeditionManager.cs` in
FeatureBuilders; nonexistent `UITheme.HealthRed`). The user must build in Godot;
treat the first build's errors, if any, as the top priority of the next session.

## What exists now (Steps 1–9)

- **Steps 1–4**: QuestEvents shim (`qe_*` flags), campus vignette data layer +
  hex-grid landmarks, cycle sweep + Eternal/Timeline/Unfinished-Business quest log,
  `deed:`/`flags:` counter families.
- **Step 5**: encounter-level `RequiredFlag` gating + ripples.json pool.
- **Step 6**: EchoSeeder (8 echo sources) + two-pass token templating.
- **Step 7**: CompanionArcTracker/Loader/Data (flag-projection arcs).
- **Step 8**: sentiment pipeline (`Sentiments`, `ShiftSentiment` w/ SwayResistance,
  `ResolutionOptions`), `CouncilOverviewPanel`, 9 wired ShiftSentiment call sites.
- **Step 9**: campus↔combat round trip (`EncounterRouter.ReturnSceneOverride`,
  `LaunchCampusCombat`/`ConsumeCampusCombatReturn`); resolution audiences
  (`ResolutionEncounterBuilder`, `ArchmageId`/`ResolutionKind` on encounters/choices,
  panel gating with reasons); Council tab (overview + audiences + `CampusMentorPanel`)
  + strategic-map council strip; COMPANION MISSIONS quest-log section; campus
  landmark wiring completed (LandmarkClicked + LoadLandmarks after LoadFromSave).

## Key patterns (unchanged)
- Two-layer flags (`CycleState.WorldFlags` timeline / `EternalLedger.MetaNarrativeFlags`
  permanent; `GuildSaveData.HasFlag` checks both); three-tier save schema; live
  projection (QuestTracker / CompanionArcTracker); Snapshot-Mutate-Diff-Toast;
  sentiment (continuous) alongside disposition (discrete, final).
- Round-trip pattern: launcher sets router attribution AFTER the commit call
  (patrol pattern); `ReturnSceneOverride` set by campus launches only, consumed and
  cleared by `CampusScreen.ConsumeCampusCombatReturn`; expedition `_Ready` restore
  guard requires an empty override.

## Next work (in rough priority)
1. **Build in Godot** — fix whatever the first real compile surfaces.
2. Runtime-verify the Step 9 checklist (session log §How to verify).
3. Author companion arc JSONs (`Data/Companions/Arcs/<id>.json`) — schema in
   `CompanionArcData.cs`; the quest-log section and tracker are live and waiting.
4. Per-archmage `SwayResistance` + `MaxCorruptionForUnite/Coerce` tuning in
   `Data/Archmagi/*.json` (hooks compendium §2 personalities; Hess ≈ 0.7, Bram ≈ 0.1).
5. Raise `QuestEvents.NegotiationDeal`/`NegotiationWalkaway` (defined, unraised).
6. Optional: authored per-archmage resolution encounters (JSON with `ArchmageId` +
   `ResolutionKind` choices) replacing the code-built audience; then walkable campus.

## Housekeeping
- `_to_delete/` in the repo root: stale ExpeditionManager copy, git lock debris,
  transfer payloads — delete wholesale on the machine (the session VM cannot).
- `QuestLogView.cs` formatting change (user's editor) rode along in `a4c2630`.
