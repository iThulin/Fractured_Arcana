# Session log — 2026-07-18 — Quest-advance notifications

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. Follows the six fragment arcs (committed). **UNCOMMITTED.**

## Scope
Make the quest/fragment system announce itself in play (it was previously only visible in the tab), plus fire permanent quest rewards on run-return without opening Quests.

## Design — diff a live snapshot around each mutation
Quest status is a live projection (QuestTracker), so "what just happened" is detected by diffing a cheap **before/after snapshot** taken around the two places quests actually advance during an expedition — no persisted notification state.
- **`QuestNotifier.Snapshot(save)`** → a `HashSet<string>` of currently-true events (`unlock:<id>`, `obj:<id>:<i>`, `done:<id>`).
- **`QuestNotifier.NotifyNew(before, save)`** → stamps permanent completions (`SyncCompletions`), then returns player-facing lines for everything newly true. Semantics: a just-unlocked quest → one **"New quest: X"** (initial objectives implied); an objective ticking on an already-open quest → **"X: <objective> ✓"**; a completion → **"Quest complete: X!"** (its final objective line suppressed).

## Wiring
- **`Scripts/Data/FeatureBuilders/QuestNotifier.cs`** (new).
- **`ExpeditionManager.cs`** — snapshot at the top of `OnNarrativeCompleted` and `GrantStagingPointAtWorld`; at each tail, `NotifyNew` and **fold the messages into the existing `ShowInfo` toast** (ShowInfo overwrites a single label, so appending — `"  ·  "` separated — keeps both the resolution text and the quest news visible). Covers encounter-driven advances (flags/lore/meta) and outpost-secured (the reach quest).
- **`CampusScreen.cs`** — `QuestTracker.SyncCompletions` now runs at the top of `RefreshAll` (campus load / run-return / any refresh), a safety net so permanent completions stamp + reward even if the completing moment wasn't an encounter. (Also still runs in `RefreshQuestsTab`.)

## What the player sees
- Take the sealed letter → "…  ·  A Debt in Transit: Take the stranger's sealed letter ✓". Deliver it → "…  ·  Quest complete: A Debt in Transit!"
- Copy the vault inscription → "…  ·  New quest: The Primal Shard" (its lore unlocks it) and Chronicle-the-Unknown ticks.
- Recover a fragment → "…  ·  Quest complete: The Primal Shard!" (collect the sixth → "Quest complete: Restore the Sixfold Seal!").
- Secure a staging point → "New staging point secured…  ·  Extend the Guild's Reach: Secure your first staging point ✓".

## Verify
Static (no .NET SDK on mac-lan): QuestNotifier braces 8/8; ExpeditionManager 459/459; two snapshot sites (435, 1534) + two notify sites (467, 1647) in separate method scopes (no `questBefore` collision); `SyncCompletions` in RefreshAll (1858) + RefreshQuestsTab (2724). Confidence: high (additive; the notifier is pure reads over the tracker; messages fold into existing toasts). In play: debug **N** through the letter chain / fragment arcs and watch the quest lines append to each resolution toast; check the Quests tab reflects the same.

## NOT done / caveats
- **No compile run.** Toasts ride the single-line `_infoLabel` (ShowInfo) — no dedicated notification widget, no queue, no animation; multiple quest lines in one resolution are `·`-joined into that one line. A proper toast stack (styled, timed, stacking) is a UX follow-up.
- **Counter-progress isn't toasted per increment** — the snapshot records objective *done/not-done*, so "Sixfold Seal 1/6 → 2/6" doesn't toast; only the objective completing (6/6) does. Fine; the tab shows counts. Per-increment toasts would need value tracking.
- Advances that happen **outside** OnNarrativeCompleted / GrantStagingPointAtWorld (e.g., a lore/flag set by some other future system) won't toast until one of those sites runs or the tab opens. The two sites cover all current quest triggers.
- Fatal encounter choices (HP→0 → FailExpedition) return before the notify — no toast on a lethal outcome. Acceptable.

## Parked
Styled/stacked toast widget · per-increment counter toasts · Convergence event · fragment sub-regions + guardian combat · legendary-card rewards · move Primal arc into fragment_arcs.json · fragment-picker debug · discovery-loop polish (blight creep, reputation tooltip, beacon pulse, spell-drop guard, Companion PoiKind worldgen).
