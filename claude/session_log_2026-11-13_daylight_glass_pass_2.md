# Session log 2026-11-13: daylight glass, pass 2 (neutral black, stock controls, moon)

Continues `claude/session_log_2026-11-13_daylight_glass_adoption.md`. Branch `ui/daylight-glass`, on top of `923d2b5`, worked on the Windows checkout (`D:\Development\Fractured Arcana`). Everything here is in the working tree, uncommitted and unbuilt (no dotnet on the session's side of the folder link). Run the build check, then click through.

## Rulings (Magos, 2026-11-13, from screenshots of the converted game)

- Stock engine controls may be restyled, and the project-wide theme may be worked on.
- **Tabs:** the selected tab inverts its background; unselected tabs are standard.
- **Informational colours stay** (threat red, difficulty colours, which force is selected). The style of every menu is unified around them.
- **"Lunation" becomes "moon"** in what the player reads.
- The Load Game panel sitting in the top-left corner over the title screen is a bug, not the old behaviour.

## Changes

### Black, corrected
- The first ink ramp had a blue-violet cast that showed on raised panels as slate. `BgDeep`, `BgBase`, `BgRaised`, `BgCard`, `ButtonSecondary`, `GlassInk`, `GlassInkSolid`, `GlassInkRaised`, `OverworldHudBg` are now a neutral warm black (`#100F0E`, `#171514`, `#23201E`, `#2E2B27`). `WorldDeep` and `WorldBase` lost their purple too, because the title, Load Game and settings overlays use them as a backdrop.
- `NewGameScreen.cs`: 28 inline slate colour literals replaced with `UITheme` tokens.
- Scene files: the backdrop `ColorRect` in `CardLibrary.tscn` and `SettingsMenu.tscn`, and the panel fill and border in `PauseMenu.tscn`.

### One shape for every menu
- `UITheme.BorderWidth` is 1 (was 2) and `UITheme.CornerRadius` is 2 (was 5). The roughly 80 inline style boxes that read them now match the glass panels.
- New `UITheme.CardFaceCornerRadius` (5) for the parchment fill under a card's rounded frame texture. `CardUi.cs` uses it in place of `CornerRadius`.

### Stock engine controls: `Scripts/UI/ProjectThemeInstaller.cs` (new)
- `ProjectThemeInstaller.Install()` writes the ink and gold look into the project theme (`ThemeDB.GetProjectTheme()`, which is `GameTheme.tres`) at run time. `GameBootstrap._Ready` calls it first, before any scene builds.
- Covers: default `Label` and `RichTextLabel` colour, `Button`, `OptionButton`, `MenuButton`, `CheckBox`, `CheckButton`, `LineEdit`, `TextEdit`, `PopupMenu`, `PopupPanel`, `TooltipPanel`, sliders, scroll bars, `TabContainer` and `TabBar` (selected tab inverted), `ItemList`, `Tree`, default `Panel` and `PanelContainer`, separators, `ProgressBar`, and embedded dialog windows.
- Done in code so the values come from `UITheme`. `GameTheme.tres` itself is unchanged (fonts only). The editor preview does not show the result.

### Fewer gold buttons, and stragglers
- `StrategicView.cs`: the per-row Build buttons in "Raise a Building" are no longer primary.
- `StrategicView.UpdateLensButtons`: the selected map lens tab is the gold (inverted) button, the others are standard at full strength (they were dimmed to 55 percent).
- `SaveSlotsPanel.cs`: only a loadable save gets the gold button. The school label is neutral text, not violet.
- `ScoutReportPanel.MakeButton`: Retreat and Engage use the standard button style and keep their accent text colour.
- `CombatUI.cs`: the deployment roster's sub-header reads "Known before the fight" (was a dash-decorated "ENEMY INTEL").

### Load Game layout
- `SaveSlotsPanel._Ready` sets the panel, its backdrop and its centring container with `SetAnchorsAndOffsetsPreset(FullRect)`. With `SetAnchorsPreset` alone the panel sat at its minimum size in the top-left corner. **Cause not found.** Nothing in the restyle touches this file's layout, and the Windows editor is on Godot 4.6.2 where the docs name 4.6.1, so an engine difference is possible. Other overlays built the same way may show the same fault.

### Lunation to moon
- Every string literal in `Scripts` (38 files) had the word "lunation" replaced with "moon", by a script that edits string literals only: identifiers, comments, interpolation holes, save keys, quest ids and Register trigger keys are untouched. The verification asserts that compare against these strings were converted with them.
- `CouncilScreen`: the herald line prefix `L{n}` is `Moon {n}`.
- `ExpeditionManager`: "One full moon passes" would have read as the lunar phase, so it is "One whole moon passes".
- `Data/Buildings/arcane_library.json`: three descriptions.
- **Not changed:** `Data/Encounters/companion_missions.json` and the story files (`Data/Story`, companion arcs, Register barks) still say "lunation", including two choice labels in `companion_missions.json` that state a cost ("one lunation's detour", "cannot spare a lunation"). Story keeps its voice under `docs/voice_and_terms_v1.md`, but those two labels are a cost the player reads. Needs a ruling.
- Log tags such as `[First Lunation Assert]` and class names such as `FirstLunation` keep the old word.

## To check in the next build

- Load Game fills the screen again.
- Found a Guild: text fields, panels and muted labels.
- Settings: sliders, dropdowns, check boxes.
- Any confirmation dialog (the "Skip the first moon?" prompt): title bar and border.
- Screens with tab rows, and the map lens tabs.
- Separators everywhere are now a dim gold hairline. `CombatUI.MakeDivider` and others pass a `separator_color` override that the engine never read, so their colour argument still does nothing.
