# Session log 2026-10-04: threat-reticle crash + debug launcher round trip (slice 9b)

Magos reported that all slice 9 spells functioned. Two remaining issues: a crash, and the debug workflow loop.

Cumulative patch vs 9d6d1ef: `Claude outputs/slice6_9b_cumulative_2026-10-04.patch`. The device md5 matches the mirror on the 5 touched files. Not compiled here.

## Crash
- **Signature:** EXC_BAD_ACCESS (SIGBUS) in `StringName::StringName` ← `Node::add_child` ← `Object::callp` ← `CallQueue::flush` ← `Main::iteration`. A deferred `add_child` ran on a freed node.
- **Cause:** `RefreshThreatTiles` QueueFree'd every threat reticle Label3D and re-created new ones with `view.CallDeferred("add_child", marker)`. When two refreshes run in one frame, a marker created by the first refresh is freed by the second while its deferred add is still queued. Any multi-enemy Defer/Advance triggers this, because each `DeferAttack`/`AdvanceAttack` refreshes: Grand Design, The Hour Comes Due, Midnight, Gathering Hour, Undertow T3+. It was the only create/free-per-refresh deferred-add pattern in the combat code (audited all `CallDeferred("add_child")` sites).
- **Fix:** reticles are pooled per tile. They are created once, then hidden and shown with a new Modulate, and never freed during the fight. This is the same lifetime rule as RegisterManager and AimLines.

## Launcher round trip
- **Form snapshot.** The launcher snapshots its form (every OptionButton / SpinBox / CheckBox under the form, in build order) on Launch and when it opens a sub-screen.
- **Sub-screens.** The Deck Editor, Card Upgrade screen and Card Library Back buttons check `CombatDebugLauncher.TryReturnToLauncher(tree)`.
  - When `ReturnPending` is set, they go back to the campus.
  - `ReopenWhenCampusReady` polls frames until the campus scene is current and ready, then reopens the launcher, and `RestoreForm()` refills the settings. The pattern-region dropdown also rebuilds the pattern list.
- **Deck editor.** When opened from the launcher, its Back reads "← Launcher" and it gets a "Launch Fight ▶" button. That button returns to the launcher with `_autoLaunch` set, and the launcher fires OnLaunch as soon as it is rebuilt.
- **After a fight.** `ReturnToCampus` (the end of a debug fight, or Forfeit) also reopens the launcher with the saved settings.
