# Session log 2026-10-02: drag crash and freeze, traced to the Register's slips

## Symptom
In combat, after a few rounds, starting a card drag either froze the game (no log output, process unresponsive) or crashed it. The crash came with a macOS report:
- `EXC_BAD_ACCESS (SIGBUS)` inside `Viewport::_propagate_drag_notification`, four levels deep from the root.
- The faulting load was a virtual call through a garbage vtable (`0x700000006`), meaning a deleted node was still listed as a child somewhere in the tree.
- The freeze is the same fault when the dangling memory happens to loop instead of faulting.

## How it was found
- A temporary `HangWatchdog` was used. It logged per-frame breadcrumbs from a background stall detector to `res://hang_watchdog.log`. It showed the freeze happened before any game code ran for the drag, which points into Godot's own drag-begin tree walk.
- **The crash report** confirmed the deleted-child mechanism.
- **Bisect:** with Register Commentary and Explanations turned off, the crash stopped (Magos). No engine error was printed in the Output panel.

## Cause (moderate confidence on the exact path)
`RegisterManager` v1 built a new `PanelContainer` slip per note and freed it with `QueueFree` from several routes:
- the Noted button;
- the slip's own `GuiInput`;
- a `SceneTreeTimer` lambda;
- a tween callback created on the slip itself.

One of those left a freed node listed in the tree. The exact route wasn't proven, because Godot logged nothing.

## Fix
`RegisterManager` was rewritten with a **node lifetime rule**:
- Every node it owns is built once in `_Ready` and is only shown, hidden or retexted after that.
- Nothing is created per note and nothing is freed.

In detail:
- **Slip:** one persistent panel (title, line, rule, note, "N more waiting", Noted). Explain and remark styleboxes are swapped. Remarks expire on a timestamp checked in `_Process`. The fade tween is owned by the autoload, never by the slip, and its callback only hides.
- **Margin notes:** one persistent panel holding a single scrolling `RichTextLabel` (BBCode, titles tinted), which is rewritten on open.
- **Reaction chart** dialog is parented to the autoload, not the layer.
- **Behaviour is unchanged.**

**Verified:** Magos replayed with the Register on, past round 2 with notes showing and card drags over imbued tiles. No hang, no crash.

## Cleanup
- `HangWatchdog.cs`, its `.uid` and every breadcrumb were removed. The reverted files were checked byte-identical to the slice 5 state.
- `.gitignore` gained `hang_watchdog*.log`. The logs in the repo root are ignored and can be deleted.
- Cumulative uncommitted diff (slice 5 plus this fix): `Claude outputs/register_crashfix_2026-10-02.patch`.
- Untracked new files: `Scripts/UI/ReactionChart.cs` and `Scripts/Systems/Combat/Core/CombatManager.BoardForecast.cs`.

## Lesson for future UI
For an autoload or long-lived overlay that shows transient content, prefer persistent nodes that are shown and hidden over per-message create and `QueueFree`. Don't bind tweens or timers to nodes that are about to be freed.
