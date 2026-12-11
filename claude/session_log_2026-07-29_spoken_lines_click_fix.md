# Session log — 2026-07-29: Spoken-lines mode click fix (negotiation)

## Bug report
Player actions could not be played in the negotiation table's **"Spoken lines"** mode (the Module D voiced/dialogue skin, on by default via the CheckButton toggle). The debug "chips" mode worked. User wanted spoken mode usable since it carries the flavor.

## Root cause
`NegotiationTokenChip._Ready()` (Scripts/Systems/Negotiation/NegotiationDragDrop.cs) wraps the chip art in a bare `Control` ("holder") that fills the chip's entire rect. A bare `Control` defaults to `MOUSE_FILTER_STOP`, so the holder was the deepest hit-test target over the whole chip: it consumed every mouse press and stopped propagation. The chip's own `_GuiInput` (→ `Clicked` → `NegotiationManager.OnTokenClicked`) and `_GetDragData` never fired. All inner nodes (TextureRect, fallback disc, ×N tag) already set `MouseFilter.Ignore` — only the holder wrapper was missed.

Why only spoken mode broke: `BuildSpokenRows()` uses clickable `NegotiationTokenChip`s; `BuildChipRows()` (debug mode) uses plain `Button`s, which handle their own input. Term/clause cards were unaffected (explicit `MouseFilter = Stop` + `GuiInput` on the card, with pass-through containers between).

## Fix (NegotiationDragDrop.cs, ~14 lines)
1. `holder.MouseFilter = MouseFilterEnum.Ignore` — clicks now fall through to the chip itself.
2. Interactive chips explicitly set `MouseFilter = MouseFilterEnum.Stop` (PanelContainer inherits Container's PASS default; Stop makes the chip the definitive click target, matching the term-card pattern).

Display-only chips (NPC pool, drag previews, `Interactive = false`) unchanged: they keep tooltips and never handled clicks anyway.

## Verification
- Diff reviewed; brace/paren balance identical to original; all APIs used (`MouseFilterEnum`, initializer style) already appear verbatim elsewhere in the same class. No C# toolchain in the sandbox (apt/pip fetch 403), so no compile run — expect Godot 4.6 build to confirm.
- Committed to the Mac at `Scripts/Systems/Negotiation/NegotiationDragDrop.cs` (git diff on device confirms 14+/1−).

## Manual test checklist (user)
1. Open a negotiation with "Spoken lines" ON: hovering a token chip should show the pointing-hand cursor (it previously stayed an arrow — the tell that the holder was eating input).
2. Click Charm/Persuade/etc. → spends toward the selected clause, spoken line appears in the log, turn advances.
3. Insight with a face-down clause selected → flips it; Patience → freezes the timer.
4. Toggle spoken mode off/on mid-table → both modes work.
5. NPC pool chips (small, 44px) remain non-interactive but still show tooltips.

## Notes / follow-ups
- Drag-and-drop plumbing on chips (`_GetDragData`) was equally blocked and is now unblocked for the planned future drag pass.
- Not addressed (pre-existing, minor): mouse-wheel over a chip/button won't scroll the actions ScrollContainer (standard Godot STOP-control behavior, consistent with the rest of the UI).
