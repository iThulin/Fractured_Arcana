# Session log 2026-10-02: slice 5, reference chart and board forecasts

**Gates:**
- Slice 4 (the Register) compiled with 0 errors and is committed as `582d96f`.
- The notes feature was confirmed working in game (Magos).
- Slice 5 is applied on the Mac checkout and is **not compiled yet**.

**Files:**
- Diff: `Claude outputs/forecasts_slice5_2026-10-02.patch`.
- New files, untracked: `Scripts/UI/ReactionChart.cs` and `Scripts/Systems/Combat/Core/CombatManager.BoardForecast.cs`.
- Applier: `Claude outputs/apply_slice5_forecasts.py`. It has already been run; don't run it again.
- Cloud mirror and device were checked identical by combined md5.

This closes the shared-foundation items from the build plan except **board-state defaults for non-owners**. Those moved to the Adept slice, because only the Adept draft and signature grants put off-school board cards in a non-owner's hands (`class_identity_adept_v1` §3c).

## 1. Reaction reference chart (`class_identity_elementalist_v1` §2a item 4)
- **`ReactionChart`** (static) builds:
  - a 4×4 grid (Fire / Frost / Storm / Earth) from `ElementReactions.Resolve`, with reaction names in `ElementColors.Reaction` and each cell's tooltip set to `Describe`;
  - a key with each reaction's rule text;
  - the tie-order line.
- Because every cell comes from the rules code, the chart can't drift from it.
- It opens as an `AcceptDialog` with `ProcessMode.Always`, so it works while paused.
- **Entry points:**
  - **Pause menu:** a "Reaction Chart" button, duplicated from the Card Library button before any signals are wired.
  - **Card Library:** a top-bar button.
  - **Register margin notes:** a header button.
- **Deviation:** the doc placed the chart "in `StatusCatalog`". `StatusCatalog` is a status-text data class, not a screen, so the chart is its own builder instead.

## 2. Enemy intent reaction (§2a item 7)
- `PredictIntentReaction`: the first telegraphed tile of an imbue intent whose current element reacts with the intent's element (a standing glacier is skipped). It is a pure read.
- `UpdateIntentDisplay` adds a line, "FORMS STEAM" and so on, under the intent glyph. The font drops to 30 when that line is present.
- `RefreshThreatTiles` (run after board-changing actions) now repaints every imbue-intent nameplate, so the prediction follows the board as the player changes it.
- It shows only when the intent kind is shown, the same gate as the glyph.
- **Limit:** only `Imbue` intents are covered. Imbue riders on caster releases and on-hit imbues aren't predicted.

## 3. Growth next-tick preview (`class_identity_druid_v1` §2a)
- **`GrowthManager.PreviewNextTick(sprouts, advances)`** is a pure mirror of `TickEndOfEnemyTurn`:
  - default affinity advances by age threshold;
  - Cold clamps and regresses;
  - Hostile never spreads;
  - spread uses the projected stage, including Saplings at Stirring;
  - it reuses `CollectSpread` with a scratch claimed-list, so it matches the tick tile for tile.
- **`HexTile.SetGrowthPreview(mode)`:** a faint hollow "○" where a Sapling will seed, and a faint "+" above the pip where living ground will grow a stage. Both use the growth green at 45% alpha.
- **When it repaints:** on any growth stage change (coalesced to one repaint per frame through `CallDeferred`) and on every `RefreshThreatTiles`.
- **Register:** `druid.growth_preview` is an explain note shown the first time a forecast appears. It was added to `barks.json`, which is the doc's "first growth tick preview" trigger.

## Static checks
- C#-aware brace and paren balance passes on all 9 touched or new `.cs` files.
- `barks.json` parses.
- The em-dash greps are clean.

## Build gate
Run `tools/build-check.sh`, then check in engine:
1. Pause → Reaction Chart: the grid and key show while paused.
2. The Card Library button and the Register margin-notes button both open the chart.
3. A fight with an enemy imbue caster: put Fire on a tile it telegraphs Frost onto, and its nameplate reads "FORMS STEAM".
4. A Druid fight: faint sprouts appear beside Thickets and match where growth actually seeds after the enemy turn; the first time, a Register note explains them.

## Next
Per-class engines, starting with the Chronomancer: Defer/Advance queue, Overdrawn bank, Matured schedules, lookahead and the round snapshot.
