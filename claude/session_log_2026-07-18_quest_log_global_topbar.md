# Session log — 2026-07-18 — Global quest-log overlay (top bar) + toast fix

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Model claude-opus-4-8. Follows the toast widget. **UNCOMMITTED.**

## Toast fix (confirmed working by user)
Toasts weren't rendering. Root cause: the toast container was anchored to the ToastManager Control's bottom-right corner, but `SetAnchorsPreset(FullRect)` doesn't set offsets, so that control could stay zero-sized → the stack landed at negative (off-screen) coords. Fix: `SetAnchorsAndOffsetsPreset(FullRect)`, plus toasts now start at full opacity (no fade-in dependency) and dismiss via a `SceneTree` timer + short fade. Diagnostics were added to confirm, then **stripped** once the user confirmed toasts appear.

## Scope
"Add the quest log to all top-bar UI systems" → a **Quests button on the global top bar** (`HudManager`), which already hosts Council/Menu as toggle-overlays and shows across screens. One button → the quest log is reachable everywhere (expedition, strategic map, etc.), not just the Campus tab.

## Built
- **`Scripts/Data/FeatureBuilders/QuestLogView.cs`** (new) — the ONE quest-list renderer, static, pure UI over QuestLoader/QuestTracker: `BuildInto(VBoxContainer, save)` renders grouped Story/Expansion/Fragments cards (glyph + status colour + objective checklist with counter progress) and returns the summary line; `BuildLoreInto(VBoxContainer, save)` renders the lore codex. Shared so the tab and the overlay can never drift.
- **`Scripts/Systems/QuestLogScreen.cs`** (new) — a global overlay `CanvasLayer` (Layer 128) mirroring `CouncilScreen`'s toggle pattern: `Toggle(host)` / `Close()`, static `_instance`, `_ExitTree` cleanup, ESC-to-close, dim click-blocking backdrop + centred panel (title + Close, summary, scrollable quest list, Hall of Lore). Runs `SyncCompletions` on open. Renders through `QuestLogView`.
- **`Scripts/Systems/HudManager.cs`** — `AddNavButton(row, "Quests", () => QuestLogScreen.Toggle(GetTree().Root))`, between Council and Menu. Appears wherever the global top bar shows.
- **`Scripts/Systems/Campus/CampusScreen.cs`** — refactored `RefreshQuestsTab` to call `QuestLogView.BuildInto` (one line) and **deleted the now-duplicate `AddQuestCard`** method. The Campus tab and the overlay now share one rendering path.

## Verify
Static (no .NET SDK): QuestLogView 22/22, QuestLogScreen 22/22, ToastManager 11/11, CampusScreen 410/410 balanced; button wired (HudManager:123), `QuestLogView.BuildInto` used in CampusScreen (2727), no dangling `AddQuestCard`, `UITheme.ApplyButtonStyle`/`CampusTitleFontSize` confirmed. Confidence: high (overlay mirrors the proven CouncilScreen pattern; renderer is the same code the working tab used). In play: on any screen with the top bar, click **Quests** → the overlay opens with the same content as the Campus tab; ESC or Close dismisses; toasts still fire during expeditions.

## NOT done / caveats
- **No compile run.** QuestLogScreen layout (centred 700×660 panel, backdrop) is untestable here; offsets are reasonable but may want a nudge.
- The overlay shows wherever the **global top bar** is visible (`HudManager.RefreshVisibility` hides the bar in some contexts, e.g. combat). Where the bar is hidden, the button is too — matches Council/Menu behaviour. Campus still has its dedicated Quests tab regardless.
- No click-outside-to-close (backdrop blocks input but only ESC/Close dismiss) — parity with the simpler overlay pattern; easy to add.
- The Campus **lore** section still uses the tab's own `RefreshLoreSection` (works); the overlay uses `QuestLogView.BuildLoreInto`. Minor twin lore renderers — could unify `RefreshLoreSection` onto `BuildLoreInto` later.

## Parked
Unify RefreshLoreSection onto QuestLogView · click-outside-to-close · overlay layout polish · Convergence event · fragment sub-regions + guardian combat · legendary-card rewards · discovery-loop polish (blight creep, reputation tooltip, beacon pulse, spell-drop guard, Companion PoiKind worldgen).
