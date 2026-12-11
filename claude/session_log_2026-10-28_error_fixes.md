# Session log, 2026-10-28: two runtime errors fixed before S1

**Asked:** you accepted every ruling of `docs/sundering_long_second_founding_v1.md` (Z1 to Z16, at their defaults) and pasted two errors from a play session to fix before the build.

**Where:** your Windows checkout (`D:\Development\Fractured Arcana`). Its HEAD, `0d90f42`, matches my last pass on every script and data file. Its only extra tracked files are twelve Godot `.uid` files. The working tree was clean.

## 1. "Attempting to make child window exclusive" (the prologue's skip dialogs)

**Cause** (high confidence; checked against Godot 4.6.2's `scene/gui/dialogs.cpp` and `scene/main/window.cpp`):
- `AcceptDialog._cancel_pressed` defers its hide and then emits `canceled`, so the dialog is still the root's exclusive child while a `canceled` handler runs. A confirmed dialog hides before it emits `confirmed`.
- `PrologueScreen.Ask` runs `onNo` from `Canceled`. Declining the full skip calls `OfferPartOneSkip`, which pops the part-one question at once, while the first dialog still holds the exclusive slot.
- Godot logs the error but makes the new dialog exclusive anyway, so it was log noise, not a broken dialog.

**Fix:** `Ask`'s `Canceled` handler hides the dialog before it goes on (`dialog.Hide()`), which frees the exclusive slot at once.

**Swept for the same pattern:** every other `Canceled` handler in `Scripts` only frees its dialog, clears state or writes the info line. The scry cards chain on dismiss, but the next card waits a timer. Nothing else pops a second dialog from a cancel.

## 2. "BUG, indexing did not unpair geometries from light" (leaving a hall fight)

**Cause** (moderate to high confidence; checked against Godot 4.6.2's `renderer_scene_cull.cpp`):
- `HealthBarRoot.Adopt` hides each unit's NameLabel, IntentIndicator and CoverMarker from the camera by setting the Label3D's `Layers` to 0 at run time.
- In 4.6.2, `instance_set_layer_mask` unpairs geometry first only when the renderer pairs lights per instance. Forward+ (this project's renderer) does not, and `_instance_unpair` returns early when the light's cull mask and the geometry's layers share no bit.
- So a label that was lit when adopted stayed in every nearby omni light's list. The ceremony hall's lamp-stand lights are omni lights. When the hall left the tree (`SceneTransition` parking on its hold scene), each light that still listed a label logged the error twice: once leaving the scenario, once when freed. Your paste fits three lights.
- Godot's master branch now unpairs geometry before any layer change, so this is an engine bug that a later release may fix. The workaround is still correct after that.

**Fix:** `Adopt` hides the label on the render server across the layer change (`RenderingServer.InstanceSetVisible(instance, false)`, then `Layers = 0`, then restore `IsVisibleInTree()`). Hiding unpairs it under its old layers; showing it again pairs it under the empty ones, which pairs nothing. The same approach was used for the same bug in an unrelated open-source project (Melon-Collie/mitts, PR 845).

**Swept:** `Adopt` is the only place in `Scripts` that changes a render layer after a node is in the tree. Every other `Layers` write in the expedition view's scry rig happens before the node enters the tree.

## Written to Windows

| File | Before | After |
|---|---|---|
| `Scripts/Systems/Prologue/PrologueScreen.cs` | `21d556c` | `1a80a25` |
| `Scripts/UI/HealthBarRoot.cs` | `3c9c2ca` | `e1922c9` |

- Each file matched its starting version byte for byte before the write, and each write had a modification-time guard.
- Both matched by hash afterwards, and neither em dash grep finds anything.
- Checks: the lexer on both files, and `VisualInstance3D.get_instance` in 4.6.2's class reference. No `dotnet` here.

**Also recorded:** the design doc's status and section 11 now say Z1 to Z16 are ruled at their defaults.

**Open:**
- **Your build and one replay:**
  - decline the full skip, so the part-one question opens
  - finish or yield one hall fight
  - neither error should appear
- **Then S1,** the Sundering rebuild.
- **Queued:** W5 and W6.
- **Housekeeping:** commit these two files. On the Mac, the empty `.claude_tmp` folder is still in the repo root.
- **Carried over:**
  - T3, T4, H1
  - the copy pass
  - slice 3 (C6), the Remembrancer's Hall anchoring, A1, RevealPois
  - the `TerrainNoiseAmplitude` cleanup
