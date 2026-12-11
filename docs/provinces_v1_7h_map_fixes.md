# Provinces 7h: the map fixes shelved after 7f

Status: built and applied on the Windows checkout on 2026-11-05 between 00:05 and 00:25, uncommitted. Section 7h of docs/provinces_v1.md. The list is section 9 of docs/provinces_v1_7f_desk_and_hud.md, items 1 to 8, built on their defaults ("Ill go with the defaults for your decisions", 2026-11-04, 23:54). Items 9 and 10 stay shelved. Decisions D306 to D314 are in claude/session_log_2026-11-05_provinces_7h_pv2b2.md.

## 0. Asked

Magos sent a screenshot of the "Take the field" dialog with no Go button on the screen and wrote: "i dont know how to send out a field party to actually test a combat encounter. I want to do the map fixes as well." The dialog came first (section 2), because nothing else could be tested without it.

## 1. The case against, first

- **These are polish, and the strategic loop is still untested.** No fight has been played on the new map, and the province loop (deeds, courts, favors) has only been checked by asserts. Eight fixes to the map's looks could wait for a playtest that says which matter. Answer: they were already chosen on screenshots (7f section 9), each is small, and fix 1 is a bug. Confidence that this was the right order: moderate.
- **Fix 3 moves a name off its seat.** Kept inside the frame, a seat near the map's edge has its name pushed onto or past its own mark. The other way is to flip the name below the seat, which keeps it beside the mark but breaks the rule that a seat's name stands above it. The push was built because it is one rule for every edge and every turn of the camera.
- **Fix 3 runs a projection per seat name on every camera move.** About seven projections and a few dot products per name, for the dozen or so seats on a map. Not measurable next to the atlas's draw, but it is per frame while the camera moves.
- **Fix 7 names the realm by its seat's map name, while the province readout names its ruling faction.** The panel and the readout now disagree on what a realm is called. The map's name was chosen because the panel answers "where is my piece" and the map is where the player looks. Unifying the two is a ruling for later (it touches every realm line).

## 2. First: dialogs that kept their buttons

**Cause (high confidence, checked against the Godot 4.6.2 source: `scene/gui/label.cpp`, `scene/main/window.cpp`, `scene/gui/dialogs.cpp`, `scene/gui/control.cpp`).** A Label that wraps reports a minimum width of 1 pixel. A dialog sizes itself from its contents (`Window.wrap_controls`, on for every dialog) and only ever grows. While the dialog still had its default size, its labels were laid out narrow and measured many lines tall. The dialog grew to fit, kept its top edge, and never shrank once the labels had their real width. Its bottom edge ran off the screen, and the buttons sit on that edge (`AcceptDialog._update_child_rects` places them from the window's size).

**Fix.** A new helper, `Scripts/UI/DialogFit.cs`, with two remedies:

- `DialogFit.Wrap(label, width)` turns wrapping on and gives the label a minimum width (500, or 360 beside a button), so it is never measured narrower than that. This is enough for a dialog that should still fit its height to its text.
- `DialogFit.PopupFixed(host, dialog, size)` turns `WrapControls` off and pops the dialog up at a fixed size, shrunk to the visible screen less a margin. The buttons then sit on a known bottom edge whatever the contents claim, and a list inside a ScrollContainer scrolls.

| Dialog | File | Remedy |
|---|---|---|
| Take the field | StrategicView.cs | Both: the two notes wrap at 500; fixed at 560 by 520, the companion list scrolls |
| Post here | StrategicView.cs | Both: the three notes wrap at 500; fixed at 560 by 640 |
| Aim the scrying table | ExpeditionManager.cs | Wrap: the intro at 500, each row's status at 360; it still fits its height |
| A messenger says (the scry desk's card) | ExpeditionManager.ScryDesk.cs | Wrap: title and body at 500; it still fits its message |

A sweep of every `AcceptDialog` and `ConfirmationDialog` in Scripts, helpers included, found no other dialog with a wrapping label.

## 3. The fixes

| # | Fix | As built |
|---|---|---|
| 1 | The Register's margin notes ran past their region (a bug): 579 design pixels in a 520 region | The notes' list is sized every frame to what the area leaves after the panel's header, footer and padding: at most 520 (and half the screen), at least 120. Without a region the area is the left edge's, so the list stays 520 there as before. RegisterManager.FitHistoryTo |
| 2 | Glints close in were hard-edged blotches | SeaGlintStrength 0. The zoom ramp is kept, so a softer glint can come back by raising one number |
| 3 | Seat names crossed the frame | Each seat's name is moved on screen by the least amount that puts its box, halo included, inside the frame's inner edge (projected at the frame's top) with a margin of 0.6 percent of the screen's height. The edge is projected as it stands, so a turned camera gives a turned quadrilateral and the rule still holds. Names only; the pieces' names are not framed |
| 4 | Seat names were too big (2.8 percent) | 2.0 percent of the screen's height, the pieces' size, from a 64 pixel font (was 88). The stack above a seat starts half a line higher, as before |
| 5 | Every capital read "<realm> Seat" | On the map an unnamed seat carries its realm's name alone. SettlementDisplayName keeps the kind everywhere else (the chronicle, the city view) |
| 6 | The pieces' names collided at the whole-world view | Hidden while the camera stands at 0.8 of the whole-world distance or more (the whole-world view and one wheel notch in); back from the second notch. Only names this rule hid are shown again, so a march's own hiding is left alone |
| 7 | The selection panel showed grid coordinates | A line of its own under the force's name: "Crownland, The Boreal March" (province, then the realm as its seat is named on the map; "at sea"; the coordinates in a world without provinces). Its tooltip adds "Tile (x,y)". The status line says only what the force is doing; a party on the road reads "→ Crownland · 3 tile(s) to go". The roster chips' tooltips lead with the place. The status line's tooltip, which never showed (a Label ignores the mouse by default), now does |
| 8 | Folded Destinations was a full-width band | Folded, the card leaves the corner and a chip "Destinations · n" sits in the roster's row beside Muster. The chip opens the card; the card's own button folds it back. Nowhere to go: neither shows |

## 4. Files

| File | Change | Blobs |
|---|---|---|
| Scripts/UI/DialogFit.cs | new | cfd9c21 |
| Scripts/Systems/Strategic/StrategicView.cs | the two dialogs (DialogFit); then fixes 7 and 8: the status lines without the place, the chips' tooltips, the Destinations chip in the row | 707a338 to b9e051f to 2c2d1bf |
| Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs | the scrying table's labels (DialogFit) | 2b18da4 to d3d5fcf |
| Scripts/Systems/Overworld/Expedition/ExpeditionManager.ScryDesk.cs | the scry card's labels (DialogFit) | 583badd to 40a0845 |
| Scripts/Systems/Strategic/WorldAtlas3D.Names.cs | new: fixes 3, 5 and 6 | ecf16d6 |
| Scripts/Systems/Strategic/StrategicView.Places.cs | new: fixes 7 and 8 | aab3573 |
| Scripts/Systems/Strategic/WorldAtlas3D.cs | fixes 3 to 6 wired: the seat label's size and name, FrameLabel, the clamp in ApplyLabelScale, the piece names' rule in PlaceCamera and after the pieces are built | afebf38 to 50e139c |
| Scripts/Systems/Strategic/WorldAtlas3D.Clarity.cs | fix 2 | 3fbb7e9 to 3950ddd |
| Scripts/Systems/Register/RegisterManager.cs | fix 1 | f03867d to a30187d |
| Scripts/Systems/Strategic/StrategicView.Dispatch.cs | fixes 7 and 8: the place line, the status line's tooltip, the card or its chip | f2bbcdb to afa9a7b |

Applied by `Claude outputs/dialog_fit/apply_dialog_fit.py` and `Claude outputs/provinces_map_7h/apply_provinces_map_7h.py`, each blob-checked: a dry run, the run, and a second run that refused. Both em dash checks stay empty.

**Not compiled.** No C# compiler reaches either shell (api.nuget.org is refused). Each changed file passed the bracket and string lexer, the scope check (one known flag in ExpeditionManager, a lambda's `c`, older than this work) and the duplicate member check across every partial of its class; every API used was checked against the Godot 4.6.2 source or the project's own uses. Confidence that it builds: moderate to high. That the layout matches the numbers above by eye: moderate, untested on screen.

## 5. Gate 7h (Magos, by eye)

1. Take the field and Post here open with their buttons on the screen; the scrying table and a messenger's card fit their text.
2. On the strategic map the Register's margin notes end inside their region; in a fight, above the log.
3. Close in, the sea has no glints.
4. At the whole-world view every seat's name sits inside the frame, at the pieces' size, reading the realm's name alone, also with the camera turned (middle mouse); Castle and Field Party show no names until the second wheel notch in.
5. Select the castle, then a party: the line under the name names the province and the realm, and hovering it shows the tile. A chip's tooltip leads with the place.
6. With Destinations folded, a chip "Destinations · n" sits beside Muster; it opens the list, and the list's own button folds it back.

## 6. Still shelved

9 (the sea still reads as tiles; a smooth sea needs a depth texture) and 10 (realm names at the whole-world view, city names closer in, once real names exist, PR1), as 7f section 9 has them.
