# Playtest fixes after slice 12b (2026-10-04)

Applied directly on device; script in Claude outputs/playtest_fixes_12c/apply.py.

1. Swap did nothing (Phase Shift, First Layer unit swap). SwapUnitsEffect called a.PlaceOnTile(tb) while b still occupied tb; PlaceOnTile returns early on an occupied tile. Fix: ClearOccupant on both tiles first (same pattern as NecromancerEffects spirit swap).
2. Maze of Mirrors copies ignored on the summon turn. Intents lock at turn start. New GameState.OnIllusionsSummoned(owner), wired in Install/UninstallEnchanterHooks to CombatManager.ReplanIntentsAgainst: every enemy whose CurrentIntent.TargetUnit == owner runs PlanIntent again (MirrorPick inside FindNearestPlayerUnit can now pick a copy). Reveal state kept; AttackTiming untouched.
3. Trackpad zoom (combat CameraController): InputEventMagnifyGesture divides _zoomTarget by Factor; InputEventPanGesture (no Alt) zooms by Delta.Y * ZoomSpeed * TrackpadScrollZoom (export, 0.35; negate to flip).
4. Deck editor: library rows now CampusBodyFontSize (15, was 13), matching stash rows. RightColumnWidth 300 -> 580. Stash rows (BuildRow with isActive false) are compact: class label hidden, half blocks/labels ExpandFill with small minimums, so they no longer force the right column to ~950 px.
