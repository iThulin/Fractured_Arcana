# Session log, 2026-11-05: retiring the Guild screen, part A

Continues claude/session_log_2026-11-05_provinces_7h_pv2b2.md, whose last decision was D326.

**Asked (12:47):** "if you go to the guild tab first before launching the game, in this case to access the debugger options, then there is no way to get back to the main game or titel screen to launch the missions from. I feel like the guild tab is starting to become irrelevant to the way the game is played. Mayeb we can find a better home for the peices in this screen than the old system. I'm not sure that the save slots are a main feature many prople will use, but it is nice to have. All of the other information is unlock statuses or the debugger, which th eplayer should never see. Maybe we move the debugger into the settings menu and have it hiddden behind the debug tag when the gam eis launched. After this change we can continue with the provinces buildout"

**Where:** the Windows checkout (`D:\Development\Fractured Arcana`), HEAD b996469 (Magos committed the cleanup), working tree clean before this pass. Every starting blob matched before anything was written.

## 1. Rulings recorded

| Question | Ruling |
|---|---|
| What hides the debugger | Debug builds only (`OS.IsDebugBuild()`, the "debug" feature tag), the recommended option |
| Where the save slots go | The title screen's Load Game, Continue kept as the main verb, Return to Title in the Menu, the recommended option |
| The rest of the Guild screen | Split them up (Disciplines to the New Game screen, Charters to the buildings, the card buttons to the pause menu), with a short spec first |

## 2. Part A (12:50 to 13:25)

docs/guild_screen_retirement_v1.md section 3 has the table and the blobs. The choices behind it:

- **D327. The debugger goes to Settings, whole.** New `Scripts/Dev/DebugToolsPanel.cs` carries Debug Mode and the eight sections verbatim, with a small stand-in for the campus context (the active save, the host node, a refresh that repaints the HUD's readouts). New `Scripts/UI/SettingsMenu.Developer.cs` adds a Developer header, duplicated from the scene's Audio header as the Register rows are, and a "Developer tools" button that opens the tools over Settings with a Back button. Both return early unless `OS.IsDebugBuild()`.
- **D328. Load Game on the title; the Guild Hall door retires.** New `Scripts/UI/SaveSlotsPanel.cs`, an overlay on the title, ports the Guild tab's slot cards. Load goes into the city as Continue does (load, the session's school, `StartInCityOnOpen`, the strategic scene); the strategic map's own `_Ready` seeds the save and builds its world. New Game founds in the first empty slot; with none, the list opens with a note. Continue's load failure opens the list too (it went to the campus).
- **D329. Delete asks first.** "Delete this guild?", with Delete and Keep it. The Guild tab deleted on the first click.
- **D330. Return to Title in the Menu.** Above Quit, duplicated from it before any signal is wired. Shown on the strategic map and the MainMenu-context screens (the campus, the card screens, the New Game screen); hidden in a fight, mid-expedition and on the title. It saves, clears the campus overlay's leave handler and flag, closes the Menu and changes scene.
- **D331. A scene change closes the Menu.** `PauseManager` listens to `SceneTree.scene_changed` (emitted in the 4.6.2 source, scene_tree.cpp, after the new scene is in). The Menu lives on the root, so a developer tool that changed scene from the Menu's Settings left the new scene paused under it.
- **D332. The global bar hides over the standalone campus.** This was the trap: the campus draws its own bar (To the World Map, Begin the Next Reading, Quit), and `HudManager` drew the global bar over it, because it knew the campus only as an overlay.
- **D333. Every road that ended in the campus as the slot picker now ends at the title.** The New Game screen's Back, and the strategic map booted with no save. A save whose world could not be built still goes to the campus.
- **D334. The developer tools load the last guild when none is loaded,** as the campus did when it hosted them, and say which guild they act on ("Use a scratch slot").
- **D335. A reading that ended does not carry into another guild.** Found while checking Return to Title against the statics it keeps: `PlayerSession.CycleEndedByConjunction` survived into the next guild loaded, whose Gatehouse (`BeginDeployFlow`) would then open the new reading's picker, and beginning a reading there archives that guild's own. Loading another slot, founding a guild or deleting the guild in play now drops it. Applied by `apply_guild_screen_a2.py`, with the panel's empty-state line, which still pointed at the slots.
- **D336. Part B specced, not built.** docs/guild_screen_retirement_v1.md sections 5 to 8: the card buttons into the Menu inline, each building's doctrines into its own tier strip with the hall's seat count as the overview, the disciplines' founding view onto the New Game screen with the declaring kept in the Grand Hall, identity as a line atop the Menu, the last expedition as a city toast. Four rulings open (GB1 to GB4).

## 3. Verification

- Brace balance, scopes and duplicate members across partials (SettingsMenu's two files) on every changed file: pass. One duplicate (two StartNewGame overloads in SaveSlotsPanel) was removed before delivery.
- Fake checkout for both scripts: dry run, run, second run refuses. The same on the device. Both CLAUDE.md em dash greps stay empty.
- Every member the new files call was checked on the device (UITheme, PlayerSession, SaveManager, SlotInfo, CampusUi.MakeVBox, HudManager.RefreshReadouts, PauseManager.ClosePauseMenu, CampusScreen.OverlayLeaveHandler, GuildSaveData.GuildName). The project targets net8.0.
- Not run: the Godot build (no compiler here). Confidence it compiles first time: moderate to high.

## 4. Gate A and the part B rulings (13:25)

**Asked (13:25):** "looks good. everythign works as intended lets use the defaults". Gate A passed, and part B is ruled on its defaults: GB1 the Grand Hall opens Disciplines alone, GB2 the Menu's card screens show where Return to Title shows, GB3 the last expedition is one line on the map, GB4 the guild's line atop the Menu.

## 5. Part B (13:25 to 13:45)

docs/guild_screen_retirement_v1.md section 9 has the table, the blobs and Gate B. The choices behind it:

- **D337. One script for all of part B.** The spec planned four; the four rulings came at once. `Claude outputs/guild_screen_b/apply_guild_screen_b.py`: one new file, nine live files.
- **D338. B1, inline like the Card Library.** Manage Deck and Upgrade Cards are duplicated from the Card Library button, under Reaction Chart, and open over the Menu; the deck editor and the upgrade screen close on Back when opened with the inline sentinel. Shown under Return to Title's rule, with a guild loaded, not on the New Game screen, not in the prologue and not over the same screen. The upgrade screen keeps its Scriptorum gate.
- **D339. B2, the charters split.** `CharterSection.FillFor` (one building: Charter and Unseat at its doctrine tier, a line naming the doctrines while one tier short) and `FillSummary` (the Grand Hall: seats held, the next fill's cost, which doctrine each building holds) replace `Fill`. `HomeBuildingPanelHost` draws them under the tier strip and redraws them after an upgrade, a repair or a cleanse.
- **D340. B2 needed the door buildings to have cards.** Found while placing the doctrines: the Arcane Library and the Scriptorum (screen doors) and the Embassy (the full campus overlay) went straight through when clicked in the city, so nothing in the city could charter their doctrines, nor raise them past their first tier (a gap older than this work). A door building with tiers to buy or doctrines to charter now opens its card first, with Enter as its door. The Sanctum (one tier, no doctrines) still goes straight to the deck; the Gatehouse is unchanged (its click is the deploy order).
- **D341. B3 and B6, the hall is Disciplines.** `CampusGuildPanel` keeps its class and `CampusPanelId.Guild`, so routing and saves are untouched, and now builds Disciplines alone (302 lines lighter). The New Game screen needed no change: its detail panel has said what declaring takes since R7e. The picker's pointer reads "Declare it in the Grand Hall first." A school that turns declarable is said once on the map, by a ledger flag per school (`declarable_noted_<school>`), since the hall is no longer a screen a guild lands on.
- **D342. B4, the guild's line.** Under "Paused": name, "Reading N", home city and realm (the old seat line, without the campus dock). It wraps inside the panel's column instead of widening it.
- **D343. B5, the last expedition on the map, and the scratchpad cleared there.** The line is read from `RunResultData` before the warfront resolution and the scratchpad is cleared after it. Only the Guild panel used to clear it, so a guild that never opened the hall kept an old result, and a pending warfront intervention reopened without a sortie could have resolved on it.

Verification: brace balance, scopes and duplicate members on every changed file (the one hit, `ShowCampusOverlay`, is an existing overload pair); every type and member the edits call checked on the device or in the files read (`UITheme.GoldDim`, `CycleState.CycleNumber`, `CycleState.Charters`, the scene roots of DeckEditor.tscn and CardUpgradeScreen.tscn); the fake checkout and the device run (dry run, run, second run refuses); CardUpgradeScreen.cs keeps its byte order mark; both CLAUDE.md em dash greps empty. Not compiled. Confidence it builds first time: moderate to high.

## 6. Open

- Gate B (spec section 9), then a commit: part A and part B together, 18 files changed, 4 of them new.
- Carried: the Assert Round-Trips report with "Favor deeds: PASS", Gate PV2b-2, the 7f frame rate, the realm naming, the Economic favor's full-health gate bug, the 7f doc's section 9 in the project.
- Next: provinces, the PV2c spec.

The next decision number is D344.
