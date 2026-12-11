# Session log 2026-11-14: polish pass from the gameplay clip

Branch `ui/daylight-glass`, Windows working tree. Uncommitted and unbuilt at the time of writing (no dotnet on the assistant's side). Source: a one minute clip of title, load, city, world map, field, and the start of a fight.

## What changed

### 1. Scene changes fade
- `SceneTransition.Go` takes a new `settleSeconds` (default 0). The curtain stays down that long after the new scene is ready.
- New `SceneTransition.Quiet(tree, path, settleSeconds = 0.3f)`: a fade with no words on the curtain. Falls back to a direct swap if a transition is already running.
- Direct `ChangeSceneToFile` calls replaced with `Quiet`:
  - `TitleScreen` to strategic (0.9 s settle, const `StrategicSettleSeconds`)
  - `SaveSlotsPanel` to strategic (0.9 s)
  - `HudManager` to strategic (0.9 s)
  - `StrategicView` to expedition (both call sites, 0.3 s)
  - `ExpeditionManager` return button to strategic (0.9 s), and its expedition reload (0.3 s)
- The 0.9 s settle is there to hide the city camera placing itself and the ground building. It is a measured guess from the clip (about 2.5 s of ground build). If the build is still visible, raise it. The better fix is for the city to signal when it is ready.

### 2. Internal text removed from player view
- `ExpeditionManager.ReadableName`: an encounter whose display name is its id ("the_storm_answers") is shown spaced and capitalised.
- `ExpeditionManager.TileCount`: "1 tile", "7 tiles", replacing "tile(s)".
- Field panel: the piped line is now separate lines, `Ground:`, `Realm:`, `Seep:`.
- `StrategicView`: "They take the field at Home Camp." with no coordinates.
- `TooltipManager`: "You can cast here:" and "Cards that need a Fire tile" (and Ice, Storm, Stone, empty), replacing "Satisfies:" and "empty_tile cards".
- `CombatUI.AppendActionLog` strips a leading `[Tag] ` from every log line.

### 3. Combat panel
- `CombatUI.ShowSelectedUnit` keeps showing the last unit while nothing is selected, if that unit is alive. The panel no longer blanks to a dash on the enemy turn.
- Deck and Grave buttons start as "Deck" and "Grave" with no dash.

### 4. Cards
- New tokens `UITheme.CardDiscardPulse` and `UITheme.CardArtSlotTint`.
- Overflow discard flag pulses between the card's own colours and light amber. It was solid orange.
- Hover view art slot is near parchment with a school tint. The Enchanter keeps the dark ground its cipher is drawn for.

### 5. Weather label on the field
- The ground label shows the front's name only, at half the size (`PixelSize` 0.006). The cost stays on the field panel's Weather line. `WeatherGroundText` is now unused and can be deleted.

## Not changed, and why
- **Days left 10, 9.25, 10.** Not a bug as far as the code shows. `Refuel` runs on arriving at a rest site, outpost, supply cache, or home seat, and the party in the clip walked onto a Rest tile. The gap is that nothing tells the player. Needs a ruling on the wording of the arrival note.
- **City to world map cut and camera snap.** This is a view switch inside `StrategicScene`, not a scene change, so `SceneTransition` does not cover it. Needs its own fade in `StrategicView`.
- **Empty log box during deployment.** Untouched.

## To check after building
- Each fade, and whether 0.9 s hides the city build.
- A log line that legitimately begins with a bracket (the tag strip removes `[Letters] ` at the start only).
- The unit panel on the enemy turn, and after the shown unit dies.
- Hover on a card of each school, and the overflow discard pulse.
- The weather label size on the field at normal zoom.
