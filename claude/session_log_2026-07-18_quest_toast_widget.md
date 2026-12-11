# Session log — 2026-07-18 — Quest toast widget + per-progress notifications

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. Follows the quest-notifications pass. **UNCOMMITTED.**

## Scope
Two asks: (1) a proper toast **widget** (styled, stacking, auto-dismissing) instead of folding quest news into the single info line; (2) notify on **progress**, not only completion — including per-increment counter advances.

## Built
- **`Scripts/Systems/Overworld/Expedition/ToastManager.cs`** (new) — a `Control` on the HUD CanvasLayer. Bottom-right VBox stack (newest at the bottom), soft-capped at 5 (oldest removed immediately, not just QueueFree'd, so the cap loop terminates). Each toast is a `PanelContainer` with a `StyleBoxFlat` (dark bg, rounded, shadow, a 4px accent border) + a `Label`. Colour + glyph by kind: **Unlock** = purple `❖`, **Progress** = teal `◈`, **Complete** = gold `★` (and Complete holds ~5s vs 3.6s). Lifecycle via a per-toast `Tween`: fade in (0.18s) → hold → fade out (0.5s) → `QueueFree`. Mouse-transparent throughout.
- **`Scripts/Data/FeatureBuilders/QuestNotifier.cs`** (rewritten) — snapshot now carries **counter values**, not just booleans: `QuestSnapshot { HashSet<string> Events; Dictionary<string,int> Counters }`. `NotifyNew` returns `List<QuestToast>` (`Text` + `QuestToastKind`) and detects: quest **unlock** (one line, initial objectives implied), objective **tick**, **counter progress** (`have > before.have`, not yet done → "Quest: objective (have/need)"), and **completion** (suppresses the final objective line). New public types: `QuestToastKind`, `QuestToast`, `QuestSnapshot`.
- **`ExpeditionManager.cs`** — `_toasts` field; created in setup right after `_narrativePanel` (same `GetHudCanvas()` — guaranteed live); the two notify sites (`OnNarrativeCompleted`, `GrantStagingPointAtWorld`) now `ShowInfo` the plain resolution text and **push each quest toast to the widget** (`_toasts?.Push(qt.Text, qt.Kind)`) instead of `·`-appending to the info line.

## What the player sees
Distinct toasts stacking bottom-right, colour-coded:
- Secure a staging point → teal "◈ Extend the Guild's Reach: Hold three secured sites (1/3)" — and again at (2/3), (3/3→) completes gold.
- Take/deliver the letter → teal objective ticks, then gold "★ Quest complete: A Debt in Transit".
- Copy the vault inscription → purple "❖ New quest: The Primal Shard".
- Recover a fragment → gold "★ Quest complete: The Primal Shard" (sixth → "…Restore the Sixfold Seal").

## Verify
Static (no .NET SDK on mac-lan): ToastManager 10/10, QuestNotifier 15/15, ExpeditionManager 460/460; `_toasts` field (122) + creation (295) + two pushes (472, 1651). API surface is standard Godot 4 C# (`PanelContainer`/`StyleBoxFlat`, `CreateTween`/`TweenProperty("modulate:a")`/`TweenCallback(Callable.From(panel.QueueFree))`, anchor/`MouseFilterEnum`/`BoxContainer.AlignmentMode` enums). Confidence: high (additive; widget is self-contained; notifier is pure reads). In play: debug **N** the letter chain / fragment arcs and watch toasts stack + fade; secure outposts and watch the reach quest count up per site.

## NOT done / caveats
- **No compile run.** The tween/anchor layout is untestable here — bottom-right offsets (−400/−420) are a reasonable guess; may want a nudge once seen. If a `Tween`/`Callable.From` detail is off it would surface at first run, not compile.
- Toasts are **expedition-only** (mounted on the expedition HUD). Quest changes that would occur on the campus screen aren't toasted there — fragment/story advances happen in expeditions, so this covers the real cases; a campus toast host is a small follow-up.
- No **click-to-dismiss** / hover-pause; toasts are fire-and-forget on a timer.
- Counter progress toasts fire once per increment at the mutation site; a burst of increments in one resolution would each toast (rare).

## Parked
Campus toast host · click-to-dismiss / hover-pause · toast position tuning · Convergence event · fragment sub-regions + guardian combat · legendary-card rewards · move Primal arc into fragment_arcs.json · fragment-picker debug · discovery-loop polish (blight creep, reputation tooltip, beacon pulse, spell-drop guard, Companion PoiKind worldgen).
