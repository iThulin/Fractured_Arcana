# Session log 2026-11-13: daylight glass trial (combat screen, top bar, tooltip)

Branch `ui/daylight-glass`, cut from `main` at `5d9dc2e`. Everything here is in the working tree, uncommitted. Passes 1 to 4 were built and run by Magos (screenshots in the session). Passes 5 to 7 are unbuilt: run `tools/build-check.sh`.

## What this is

A trial of a new UI art direction, to be kept or thrown away. Mockups: the "Fractured Arcana combat HUD options" canvas, board E ("Daylight glass").

Direction as stated in the session:

- The world is painted, magic is glass. The 3D scene keeps its daylight painterly look. Saturated colour and glow are kept for magic (glyphs, spell effects, school and element colour, resource gauges).
- Chrome is quiet: black ink panels with one gold line and a dim inner hairline.
- School colours (`SchoolColors.cs`) and element colours (`ElementColors.cs`) are the fixed identity. Where a UI colour collides with a school colour, the UI colour moves.

## Rulings (Magos, 2026-11-13, from in-engine screenshots)

- **The black and gold menus are liked.** Keep them.
- **The jewels on the panel edges are rejected.** Removed. Do not bring them back.
- **Solid red on a card the player cannot afford is rejected.** Replaced by a dim (pass 5).
- **The card glow is kept, turned down** to size 10 and alpha 0.50 (pass 6).

## Changes

- `Scripts/UI/UITheme.cs`: new section "DAYLIGHT GLASS" above HELPERS (the `Glass*` tokens, `CardUnaffordable`, the `CardGlow*` tokens), and three helpers at the end: `GlassDisplayFont` (Caladea Bold, loaded once), `MakeGlassPanelStyle(quiet)`, `ApplyGlassButtonStyle(btn, isPrimary)`. Nothing existing was renamed or removed.
- `Scripts/UI/GlassPanel.cs` (new): a `PanelContainer` whose `_Draw` adds the inner hairline. Nothing else.
- `Scripts/UI/CombatUI.cs`:
  - Left unit panel, turn panel and enemy roster are `GlassPanel` with `MakeGlassPanelStyle()`. The stack panel and the consumable popup use the same style.
  - The left panel and the right column float `GlassEdgeMargin` (10 px) clear of the top bar and the screen edges, so the border and shadow show. This is the only layout change.
  - Log ticker uses `MakeGlassPanelStyle(quiet: true)`.
  - Unit name, phase line and the roster header use the display font. The header reads "Enemies" (was a dash-decorated all-caps label).
  - Every button on the screen uses `ApplyGlassButtonStyle`. The primary (gold fill with a glow) variant is on End Turn, Confirm Deployment, the stack's Pass button, and an armed unit action.
  - Party chips use ink fills, with the gold line on the selected unit. Their AP pips use `GlassTitle` when selected.
  - Dividers use `GlassLineDim`.
- `Scripts/Cards/CardUi.cs`:
  - The clip moved from the card root to `SplitView` and `FullCardView` (set in `_Ready`), so the glow can reach past the card edge. Content is clipped to the same rect as before. Side effect: a page plate (`SetPagePlate`) sits above the card rect and is no longer clipped by the root.
  - `ApplyGlow`, `HalfCastable`, `RefreshGlow`: a `Glow` panel behind both views, tinted to the school border colour. It shows only on hand cards in a fight (cards with a `DeckUiManager`) while at least one half is castable (affordable and not reaction-locked).
  - `HalfBaseColor`: an unaffordable half is `CardUnaffordable` (a dim), not `DangerDim`.
  - `ApplyManaPip`: a price the player cannot pay is `Danger`, ahead of the tax and discount tints.
- `Scripts/Systems/TooltipManager.cs`: the tooltip panel is solid ink with the gold line.
- `Scripts/Systems/HudManager.cs`: the global top bar and the Next strip are solid ink with the gold line, and the nav and screen-slot buttons use `ApplyGlassButtonStyle`. **This is shared by every screen**, so the strategic, city and field screens now have a black and gold top bar over their violet slate panels.

`Assets/UI/GameTheme.tres` is untouched.

## Not done yet

- One emissive ground glyph, to test glow against the real grass.
- Every screen other than combat still uses the slate style for its own panels.
- `UITheme.ApplyButtonStyle` and `MakePanelStyle` still have about 150 callers outside combat.

## To check in the next build

- Whether the red price on an unaffordable card is readable on the dark school gem.
- Whether the unaffordable dim reads differently from an unhovered half and a reaction-locked half.

## Open rulings

Four school colours sit close to UI colours and will be ambiguous once colour glows:

| School colour | Collides with |
|---|---|
| Tinker `#E09420` | `Gold` `#E0B833`, `Warning` `#E6991F` |
| Chronomancer `#5BAAEE` | `ArcaneBlue` `#478CEB` (Essence) |
| Druid `#6DBF45` | `HealthGreen`, `Success` |
| Necromancer `#2BA888` | Temporal element `#1ABC9C` |

Adept grey `#A8A6A0` cannot glow, so under this direction Adept reads as "no magic". Proposed: keep school colours, move the UI colours. Not ruled.

## To remove the trial

`git switch main`, then `git branch -D ui/daylight-glass`.
