# Retiring the Guild screen

Status: built. Part A applied on the Windows checkout on 2026-11-05 between 12:50 and 13:25, and passed its gate ("everything works as intended", 13:25). Part B ruled on its defaults at 13:25 ("lets use the defaults") and applied between 13:25 and 13:45 (section 9). Both uncommitted. Decisions D327 to D343 are in claude/session_log_2026-11-05_guild_screen.md.

## 0. Asked

Magos, 2026-11-05, 12:47: "if you go to the guild tab first before launching the game, in this case to access the debugger options, then there is no way to get back to the main game or titel screen to launch the missions from. I feel like the guild tab is starting to become irrelevant to the way the game is played. Mayeb we can find a better home for the peices in this screen than the old system. I'm not sure that the save slots are a main feature many prople will use, but it is nice to have. All of the other information is unlock statuses or the debugger, which th eplayer should never see. Maybe we move the debugger into the settings menu and have it hiddden behind the debug tag when the gam eis launched. After this change we can continue with the provinces buildout"

His three rulings, each the recommended option:

| Question | Ruling |
|---|---|
| What hides the debugger | Debug builds only: Godot's "debug" feature tag (`OS.IsDebugBuild()`), true when run from the editor or exported as a debug build |
| Where the save slots go | The title screen: Continue stays the main verb, Load Game lists the slots, and the in-game Menu gains Return to Title |
| The rest of the Guild screen | Split them up: Disciplines to the New Game screen, Charters to the buildings, the card buttons to the pause menu, with a short spec first (part B, this document) |

## 1. The trap, and why it happened

The title screen's "Guild Hall" button opened the standalone campus scene (`Scenes/Campus/CampusScene.tscn`). That scene draws its own title bar with To the World Map, Begin the Next Reading and Quit. The global HUD bar (`HudManager`) also showed there, because its hidden-scene list knew the campus only as an overlay (`PlayerSession.CampusOverlayOpen`), and it sat on top of the campus's bar. The only ways on were hidden under it. The in-game Menu had no way to the title. So a player who opened the Guild tab for the debugger could only leave by quitting the game from the Menu.

## 2. The case against, first

- **Return to Title keeps the process alive.** Quit wipes every static; Return to Title does not. Run state, debug flags and caches survive into the next Continue or Load. Mitigations: `SaveManager.Load` reconciles a loaded save (pool, grandfathering, the progression sweep, commissions), the strategic map's `_Ready` seeds the save and builds its world again, and the old Guild tab already switched slots mid-process the same way. One leak was found and closed: a reading that ended (`PlayerSession.CycleEndedByConjunction`) carried into the next guild loaded, whose Gatehouse would then open the new reading's picker, and beginning a reading there archives that guild's own. Loading another slot, founding a guild or deleting the guild in play now drops it. The expedition statics are at rest when Return to Title can be pressed (it is hidden mid-expedition). Confidence that nothing else stale leaks into another guild: moderate. A leak would show as one guild's state on another guild's map; report it if seen.
- **A debug export shows the tools.** The gate is the build, not a flag. A playtest build exported as debug gives its players the developer tools. Export playtest builds as release.
- **New Game picks the slot.** It founds in the first empty slot, without asking. With all three full, Load Game opens with a note to delete one. A choice of slot is one click away (Load Game, an empty slot's New Game).
- **The global bar is gone from the standalone campus.** Its readouts with it. The campus's own bar shows gold, and the overlay campus already hid the bar for the same reason.
- **Part B moves verbs away from the hall that the fiction says owns them** ("Declaring takes a teacher, that school's mastery and the Grand Hall"). Section 6 keeps the declaring verb in the hall for that reason, and puts the founding view of the disciplines on the New Game screen, as ruled.

## 3. Part A as built

| Piece | Before | Now |
|---|---|---|
| Debug Mode and the debug sections | Foot of the Guild tab | Settings, under a Developer header, button "Developer tools", shown only in a debug build. The tools open over Settings with a Back button and a line naming the guild they act on. Opened from the title with no guild loaded, the last one loads first, as the campus did |
| Save slots | Guild tab | Title screen, Load Game. Load goes into the city, as Continue does. Delete asks first (the Guild tab deleted on the first click). An empty slot's New Game founds there |
| Founding | Title, Found a Guild or Guild Hall, then the campus, then a slot, then the New Game screen | Title, New Game (Found a Guild with no save), straight to the New Game screen in the first empty slot |
| The title's Guild Hall door | To the standalone campus, with no way back | Removed |
| Return to Title | None | In the Menu above Quit, on the strategic map and the screens around it (the campus, the card screens, the New Game screen). Not in a fight, not mid-expedition, not on the title. Saves first |
| The Menu across a scene change | Stayed up over the new scene with the tree paused | Closes when the scene changes (`SceneTree.scene_changed`, checked in the 4.6.2 source), so a developer tool that changes scenes from the Menu leaves the new scene running |
| The global bar over the standalone campus | Covered the campus's own bar | Hidden there |
| The New Game screen's Back | To the campus, which was the slot picker | To the title |
| The strategic map booted with no save | To the campus | To the title. A save whose world could not be built still goes to the campus |
| The Guild panel | Identity, last run, Disciplines, Charters, Cards, Save Slots, Debug | Identity, last run, Disciplines, Charters, Cards (686 lines lighter) |

Files (applied by `Claude outputs/guild_screen_a/apply_guild_screen_a.py`, then `apply_guild_screen_a2.py` for the leak above and the panel's empty-state line; every starting blob checked, a second run refuses):

| File | Blob before | Blob after |
|---|---|---|
| Scripts/Dev/DebugToolsPanel.cs | new | 3f3466e |
| Scripts/UI/SettingsMenu.Developer.cs | new | 84c41d3 |
| Scripts/UI/SaveSlotsPanel.cs | new | 29117ca |
| Scripts/Systems/Campus/CampusGuildPanel.cs | 4965395 | e2936f1 |
| Scripts/Systems/Campus/CampusScreen.cs | bfad7ea | feb0681 |
| Scripts/UI/SettingsMenu.cs | 0ec554e | 5bd9ef0 |
| Scripts/UI/PauseMenu.cs | 9fc48e5 | a5603b2 |
| Scripts/UI/TitleScreen.cs | 20c3aff | 35d5200 |
| Scripts/Systems/PauseManager.cs | b030324 | 1736f81 |
| Scripts/Systems/HudManager.cs | c03034f | 17443e0 |
| Scripts/UI/NewGameScreen.cs | 9acb7c9 | 0db6ef5 |
| Scripts/Systems/Strategic/StrategicView.cs | 2c2d1bf | 3048c17 |

Not changed: about fifteen comments elsewhere still say "the campus debug panel". They now mean the developer tools; nothing reads them.

## 4. Gate A (play it)

1. Title with saves: Continue, Load Game, New Game, Settings, Quit. With none: Found a Guild, Settings, Quit.
2. Settings, bottom: Developer, then Developer tools. The tools name the guild; Debug Mode reveals the sections as before; Back closes them.
3. Load Game: Load lands in the city; Delete asks "Delete this guild?" and only Delete erases; an empty slot's New Game opens the founding screen, whose Back returns to the title.
4. On the map, Esc: Return to Title above Quit. It saves and goes to the title; Continue resumes the same guild.
5. From the Menu: Settings, Developer tools, a tool that changes scene (for example Walk the Interval). The Menu closes and the new scene moves.
6. In a fight, Esc: no Return to Title.
7. A debug fight's return to the campus: the campus's own bar shows, and To the World Map works.

## 5. Part B: what is left in the Guild panel

| Piece | What it does | Reached today |
|---|---|---|
| Identity | Name and school, a stats row (gold, runs, and so on), the seat line (home city, region, campus dock) | The Grand Hall's door |
| Last expedition | The last run's result and spoils, from `RunResultData`, read once. The strategic map consumes it first only when a warfront intervention was pending | Same |
| Disciplines | The roll of the eight schools: the tally, the stated intention as the first goal, per school the teacher, mastery, Grand Hall and practical, Sit the practical, Declare, the conferral | Same. The new reading's school picker points here ("Declare it in the Guild tab's Disciplines section first") |
| Charters | Seats held against the hall's tiers (1, 2, 3), and for every building with a third-tier doctrine its two doctrines, Charter and Unseat | Same |
| Cards | Card Library, Manage Deck, Upgrade Cards | Same, and the buildings that host them (Arcane Library, Sanctum, Scriptorum). The Menu already has Card Library |

## 6. Part B: the homes (defaults)

**B1. The card buttons go to the Menu (ruled).** Manage Deck and Upgrade Cards join Card Library, opened inline over the Menu as Card Library is (`PauseMenu.InlineSentinel`). The deck editor and the upgrade screen learn the inline sentinel (today their Back changes scene). Card Library stays everywhere; the two new ones show where Return to Title shows (GB2). The building doors stay as the diegetic way in. Upgrade Cards keeps its own Scriptorum gate (the screen already checks the tier per stage).

**B2. Charters go to the buildings (ruled).** A building at its doctrine tier shows its two doctrines with Charter and Unseat in its own tier strip: the city's floating card (`HomeBuildingPanelHost.RefreshUpgradeStrip`) and its row in the campus. The Grand Hall's strip keeps the overview: "Charters held: 2 / 3", with the buildings that hold them. `CharterSection` splits into the one-building block and the summary; the rules (`Charters`) do not change.

**B3. Disciplines go to the New Game screen (ruled) for what they are; the declaring stays in the Grand Hall.** The New Game screen already reads the eight schools with locks and takes the stated intention. Its detail panel gains one line per school: what declaring it takes (a teacher, that school's mastery, the Grand Hall, its practical). The verbs cannot move there: a guild declares mid-play, once it has a teacher and the mastery, and the conferral is a story beat the campus plays. Default (GB1): the Grand Hall's door opens Disciplines alone, retitled "Disciplines"; the panel id stays 0 (`CampusPanelId.Guild`) so routing and saves are untouched. When a school first turns declarable, the city says so once ("A discipline can be declared in the Grand Hall"). The new reading's picker points to the Grand Hall.

**B4. Identity goes to the Menu (GB4).** One line at the top of the Menu: the guild's name, the reading, the home city. The stats row goes (gold is on the HUD; runs and gold are on the Load Game card), and the panel's empty-state line with it.

**B5. The last expedition goes to the map (GB3).** On return to the strategic map, one line in the city's toasts: success or failure, the gold, splinters and fights. Read before the warfront resolution clears it. The hall stops reading it.

**B6. What the Grand Hall becomes.** The Disciplines room, with the charter overview in its tier strip. The standalone campus still opens on panel 0, so a reading's end lands on Disciplines with Begin the Next Reading beside it, which is what its tooltip asks ("Declare what you can in the Disciplines section first").

## 7. Rulings (ruled 13:25: the defaults)

| # | Question | Default | Other ways |
|---|---|---|---|
| GB1 | Where a guild declares and sits practicals in play | The Grand Hall's door, which opens Disciplines alone | A Disciplines page in the Menu (anywhere, but the conferral and the practical then launch from a paused overlay); or both, the Menu read-only |
| GB2 | Where Manage Deck and Upgrade Cards show in the Menu | Where Return to Title shows: the map and the screens around it, never in a fight or mid-expedition | Everywhere but a fight (the deck changes between an expedition's fights) |
| GB3 | The last expedition's result | One line in the city's toasts on return | Dropped |
| GB4 | The guild's identity | One line at the top of the Menu | Dropped; or on the Load Game card only |

## 8. Build order and checks

1. B1 (PauseMenu.cs, DeckEditorUi.cs, CardUpgradeScreen.cs).
2. B2 (CharterSection.cs, HomeBuildingPanelHost.cs, the campus's building row).
3. B3 and B6 (CampusGuildPanel.cs to Disciplines only, NewGameScreen.cs, CampusExpeditionPanel.cs's pointer, the eligibility line).
4. B4 and B5 (PauseMenu.cs, StrategicView.cs).

Each step is one blob-checked apply script. Both CLAUDE.md em dash greps stay empty. Gate B: every piece in section 5 is reachable from its new home, and nothing in the game routes to a Guild tab.

## 9. Part B as built

One apply script instead of four, since all four rulings came at once: `Claude outputs/guild_screen_b/apply_guild_screen_b.py`.

| Piece | As built |
|---|---|
| B1 Menu card screens | Manage Deck and Upgrade Cards, duplicated from the Card Library button just below Reaction Chart, open inline over the Menu. `DeckEditorUi` and `CardUpgradeScreen` close on Back when opened with `PauseMenu.InlineSentinel`. Shown where Return to Title shows, with a guild loaded, but not on the New Game screen, not in the prologue (`RegisterManager.PrologueMode`), and not over the same screen |
| B2 Charters | `CharterSection.FillFor` draws one building's doctrines in its card under the tier strip: Charter and Unseat at the doctrine tier, one line naming what that tier offers while the building is one tier short, nothing otherwise. `FillSummary` gives the Grand Hall's card the seats held and which doctrine each building holds. The old `Fill` (the whole list) is gone. The rules in `Charters` did not change |
| B2, door buildings | Not in the spec, needed for B2: the Arcane Library and the Scriptorum (their door is a screen) and the Embassy (its door is the full campus overlay) went straight through when clicked in the city, so the city could neither charter their doctrines nor raise them past their first tier. They now open their card first, with an Enter button that opens the door. A door building with no tiers to buy and no doctrines (the Sanctum) still goes straight through. The Gatehouse is unchanged (its click is the deploy order, and it has one tier) |
| B3 and B6 Disciplines | The Grand Hall opens Disciplines alone. The class and its id stay (`CampusGuildPanel`, `CampusPanelId.Guild`); the hidden tab is named Disciplines. The New Game screen needed nothing: its detail panel already says, since R7e, "Declare it in the Grand Hall with a teacher, N mastery and its practical". The new reading's picker now says "Declare it in the Grand Hall first." A school that turns declarable is said once on the map ("X can be declared now, in the Grand Hall."), once per school per guild, by a ledger flag `declarable_noted_<school>` |
| B4 The guild's line | Under "Paused": the guild's name, "Reading N" and the home city with its realm, wrapped inside the panel's column. Not on the title or the New Game screen |
| B5 The last expedition | One line on the map when it comes up after an expedition ("The expedition is home with 120 gold and 3 splinters (2 fights won)." or "The expedition failed: ... lost (...). Its discoveries are kept."). `RunResultData` is read before the warfront resolution and cleared after it, so a pending intervention can no longer resolve on an older expedition's result |

New file `Scripts/Systems/Strategic/StrategicView.GuildScreen.cs` (f906ed4) holds B5's line, B3's note and the door rule. Blobs after: PauseMenu.cs 4b504bc, DeckEditorUi.cs 6f0d363, CardUpgradeScreen.cs b48224b, CharterSection.cs a46968b, HomeBuildingPanelHost.cs 3beb247, StrategicView.cs 3d01c77, CampusGuildPanel.cs b7c3bc0, CampusScreen.cs 3e22949, CampusExpeditionPanel.cs 73671c8.

Not changed: the campus scene's own building list (`CampusScreen.RefreshBuildingList`) is not reached in play since the city became the hub, so it got only its wording ("charter one from the building's card in the city").

### Gate B (play it)

1. Esc on the map: "Paused", then the guild's line; Manage Deck and Upgrade Cards under Reaction Chart. Each opens over the Menu, and Back returns to it. In a fight, mid-expedition or on the title they are not there.
2. In the city, the Grand Hall: its tier strip, then "Charters held" and the chartered list, then Disciplines and nothing else.
3. A building with doctrines at tier 2 (the Training Grounds, say): the line naming its tier 3 doctrines. At tier 3: the doctrine card; Charter one, see the toast, and see it listed in the Grand Hall.
4. The Arcane Library, the Scriptorum and the Embassy: their card with its tier strip and Enter, and Enter opens the Card Library, the upgrade screen and the Council. The Sanctum still opens straight onto the deck.
5. Back from an expedition: one line on the map with its result.
6. When a school turns declarable: one line on the map, once.
7. The new reading's picker: an eligible school's tooltip says to declare it in the Grand Hall.
