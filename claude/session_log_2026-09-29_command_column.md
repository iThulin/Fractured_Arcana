# Session log 2026-09-29: the command column (world map polish, increment 27)

Asked by Magos, with screenshots:

- the campus should not show the dispatch window;
- the world map should look cohesive and polished.

Ruled: "Command column".

**Diagnosis:** the clutter was structural.

- The selected force's orders appeared twice (the right stack and the dispatch "here" row).
- The date was said three times (top bar, clock, gold calendar card).
- The left column was two fixed-height, mostly empty panels under a lens row of another width.
- Roster status lines clipped.
- Borders used mixed colours.

**Layout now.**

The left side is one transparent column, 320 wide (clicks pass through to the map). Its cards fit their content and share one style: `CardStyle()`, padding 12/10, gap 8.

1. **View:** four lenses sharing the width evenly.
2. **Forces:** the nav toggle and the roster. Status lines trim with an ellipsis and a tooltip. In the city, only the nav toggle remains.
3. **Orders:** the selected force's name, its state, the reason it can't act (amber), and every verb it has. The verbs were moved from the right stack; `RefreshPieceChrome` still owns their visibility.
4. **Destinations:** a heading with a count and a fold button. The list grows to 340 px before scrolling, and the card hides when empty.

The clock, top centre, uses the same card style:

- the date;
- a year line that absorbs the calendar card, turning red in a hardened year or within two lunations;
- a two-line "Pass N day(s) / until X" button;
- +1 day.

The calendar card's block was removed from BuildHud.

The right side keeps only the city verbs, Forces, help, and the news.

**Files:**
- `StrategicView.Dispatch.cs` (rewritten: the column, cards, clock);
- `StrategicView.cs`: the lens card, the Forces card, the row sizing, and the calendar block removed.

Static checks passed. In-engine confirm is owed.
