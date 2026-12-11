# Session log — 2026-08-05: two-step targeting was a dead card

## Symptom (playtest report)

Adept starter card **Force Push** (top half) asks for a second click to aim the shove.
Every adjacent tile answers `[TwoStep] Cast cancelled — (q, r) is not a legal choice.`
Never castable, in any fight. Bottom half **Repulse** (a Reflex, single-step) casts fine.

## Root cause

`CardDropHandler._Process` (`Scripts/Cards/CardDropHandler.cs:73-77`) detects drag end as
`!isDragging && _wasDragging` and emits `CardDragEnded` — commented "without a drop —
i.e. cancelled". **That comment is false.** `TryDropCardOnTile()` (line ~110) sets
`DragPayloadManager.IsDragging = false` itself before emitting `CardDroppedOnTile`, so
the detector fires on the very next `_Process` frame after *every* drag, dropped or not.
It cannot distinguish the two cases.

Consequence for two-step cards:

| frame | what happens |
|---|---|
| n | `TryDropCardOnTile` → `IsDragging = false`, emits `CardDroppedOnTile` |
| n | `OnCardDroppedOnTile` → cast path → `BeginTwoStep` paints the 6 legal aim tiles into `_targetHighlightTiles` |
| n+1 | `_Process` sees `!isDragging && _wasDragging` → emits `CardDragEnded` |
| n+1 | `CombatManager.OnCardDragEnded` → **`ClearTargetHighlight()`** → `_targetHighlightTiles.Clear()` |
| later | `TryHandleTwoStepClick` checks `_targetHighlightTiles.Contains(td.Axial)` against an **empty set** → always "not a legal choice" |

Deterministic, not a race — the clear always lands between arming and the second click.
Second, independent clobber: `OnCardHalfHovered` repaints `_targetHighlightTiles` with
the half's ordinary target set as soon as the mouse re-enters the card (which is back in
hand, under the cursor).

The neighbour math was never at fault — `HexGrid.GetNeighbors` uses the standard axial
direction table and filters to existing tiles; `(3,-2)` is correctly a neighbour of
`(2,-2)`.

**The real defect:** `_targetHighlightTiles` was doing two unrelated jobs — *cosmetic*
drag feedback owned by the card UI, and the *authoritative* legality set for the second
pick. That overload is what let a UI teardown silently delete rules state.

## Fix, pass 1 — three guards (stopgap)

`OnCardDragEnded` skipped clearing while `TwoStepPending`; `OnCardHalfHovered` early-returned;
`OnCardDragStarted` cancelled a pending pick. Verified in playtest: card casts, aim tiles
visible. Left the shared-set design intact, so any future highlight-clearing path would
have reintroduced the bug.

## Fix, pass 2 — the sets are now separate (landed)

- New `_twoStepLegalTiles` (`CombatManager.cs:128`) is the authoritative set. Owned
  start-to-end by `BeginTwoStep` / `ClearTwoStepHighlight`. Nothing in the highlight
  system references it.
- `TryHandleTwoStepClick` validates against `_twoStepLegalTiles`.
- New `ClearTwoStepHighlight()` unpaints and forgets the aim set; `ClearTwoStep()` calls
  it, and the replay calls it directly the moment the choice is captured.
- `OnCardDragEnded` clears `ClearTargetHighlight()` unconditionally again — the guard
  dropped to a hint-text choice. Cosmetic, not load-bearing.
- `OnCardHalfHovered` guard kept, now justified by *display* correctness: without it the
  aim tiles repaint as the half's ordinary target set, showing the player a set that is
  not the one their click is judged against.
- `OnCardDragStarted` still calls `CancelTwoStep("started another card")` — genuine
  behaviour, not a workaround.

Post-refactor, `_targetHighlightTiles` appears only inside the highlight system
(`CombatManager.cs:6049-6247`) plus its declaration. Zero references in the two-step region.

**Residual coupling, accepted:** both systems drive the same `HexTile.SetTargetHighlight`
boolean. A cosmetic clear can still visually unpaint a tile that is also a legal aim tile
(only when they overlap — e.g. a unit standing on a neighbour hex). Legality is unaffected;
the hover guard covers the reachable path. A per-tile highlight *reason* (or a second
visual channel) would close it properly if it ever shows up in play.

Neither pass was compiled or run-verified in-session; pass 1 was confirmed by playtest.

## Checked, not affected

`BeginChooseOne` arms a pending pick the same way but resolves through the
`CardChoiceRequest` modal, not tile highlights — immune to this class of clobber.

## Blast radius of the original bug

Everything routed through `SelectTwoStepTarget`: `SelectUnitThenDirectionTarget`
(Force Push / push-aimed) and `SelectUnitThenTileTarget` (`MoveToTile`). Both were dead
in the same way, on every card that uses them, for every school — not just the Adept.
Any balance read on those cards predates them working.

## Still open

Fix the false comment at `CardDropHandler.cs:73`, or give `TryDropCardOnTile` a distinct
`CardDropped` signal so "ended" and "cancelled" stop being the same event. That
conflation is still live and will mislead the next reader.
