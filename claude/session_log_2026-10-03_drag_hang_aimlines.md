# Session log 2026-10-03: drag hang returns with aim arcs (slice 7c)

After slice 7b, Magos hit the old drag hang again while dragging a card, and suspected the new intent arcs. Patch: `Claude outputs/slice6_7c_cumulative_2026-10-03.patch` (device md5 matches the mirror on all three touched files). Not yet confirmed fixed.

## What was wrong (moderate confidence)
`CombatManager.AimLines.cs` (7b) did three risky things:
- It created its MeshInstance3D lazily from `_Process`.
- It keyed its redraw signature on the enemy's animated `GlobalPosition`. Idle motion or presenter offsets change that position, so the mesh was rebuilt nearly every frame, including through the whole drag.
- It never checked whether a drag was in progress.

The 2026-10-02 hang and crash were scene edits during a drag (`Viewport::_propagate_drag_notification`). This is the same family.

## Fix
- The arc node is built once in `_Ready` (`EnsureAimLines()` beside `InstallAnchorHooks()`), never from `_Process`.
- The signature uses the enemy's tile, and both arc endpoints are tile positions, so the arcs redraw only when a plan, tile or visibility actually changes.
- `RefreshAimLines` and `RefreshAlmanacView` return early while `DragPayloadManager.IsDragging || GetViewport().GuiIsDragging()`. They catch up after the drop.

## Rule (extends the RegisterManager lifetime rule)
Per-frame presentation code must not create, free, reparent or rebuild scene content during a drag, and should key its change detection on game state (tiles, plans), never on animated transforms.

## If it still hangs
Comment out `RefreshAimLines();` in `_Process`. If the hang persists, the cause is elsewhere. `RefreshThreatTiles` still frees and recreates its reticle Label3Ds on every call; it is the next candidate to convert to a persistent pool.
