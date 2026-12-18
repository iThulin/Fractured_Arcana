# Enemy combat, 18 December 2026

## Built

Integrated the enemy combat ZIP on `combat/c3-posts` at `70c425d`. Used the
ZIP and the Enemy Combat Playbook as the approved references for this pass.
See `docs/enemy_field_actions_v1.md`. The Mac checkout started clean.
No commit, branch change, save data change or campaign roster change.

* Added the seven regional changes, three charge variants, the Ward,
  Sentry and Spitter, retreats, pulls, guard swaps, repair and targeting
  changes. Special actions announce their targets and check the actual
  path, target or landing when they resolve. A spent or expired beam
  clears its warning even if the reload is delayed.
* Added field actions for individual story actors and the Foregone
  Conclusion's two marks. One mark disappears before the response turn.
  The remaining bolt stays on its tile. Retained the existing death spawns.
  Left the finale and scripted hall rules alone.
* Applied caster spells to opening enemies as well as reinforcements.
  Named casters close to casting range before committing. A stationary
  party exposed repeated out of range releases in the original logic.
  Kept the authored specialist damage because it already prices the
  charged hit. Ordinary wizards keep their existing bonus.
* Updated enemy descriptions, nameplates and intent details. Repeated
  hits in a preview spend a Veil block or a guard interception only within
  that preview. Opening Chitin affects the preview and the real hit.

## Compiled and run

The Mac build passed via `bash tools/build-check.sh`. The last line of
`build.log` was `=== exit code: 0 ===`. The separate ExportRelease build
also passed. Both builds had zero compiler warnings and zero errors.

Ran Godot 4.8 Mono headless. The new Debug check `--verify-enemy-field`
passed. All 126 map cases passed with `--verify-maps`. Checked the 104
unit IDs, the ZIP's seven rules and eleven additional descriptions, the
eleven roster definitions and the preservation of unrelated unit fields.

Ran an isolated game copy with scripted inputs and a temporary test
harness. All 11 opening rosters on `quarry_clear` with shuffle 11,
Elementalist and Brannoc finished in victories in 2 to 6 rounds. The
stationary duel finished in 8 rounds after reaching the previous limit
of 16 without contact. These runs exercise one layout and party. They
cannot establish balance on each roster's intended map.

All 82 assertions in the temporary controlled fights passed. They covered
six directions, blocked runs and retreats, terrain overwrite and expiry,
beam entry and delayed reload, rotation, rubble, swapping, armor, bleed,
stun protection, caster approach and release, dodging the remaining
prediction and Ember splash. Only the defensive verifier and debug roster
switch are part of the checkout.

The separate card verifier failed with 25 errors across 13 cards. A fresh
build of `70c425d` produced the same 25 diagnostics for the speed names
`Sorcery` and `Instant` and the element selectors `all` and `highest`.
No card definitions or verifier rules changed. Headless runs also logged
a macOS certificate lookup error, missing canopy meshes on the quarry,
and visibility and cover warnings for two maps.

## Remaining work and in-game verification

Check nameplate width, beam visibility, prediction timing and overlapping
routes in a rendered fight. Verify different schools, difficulty levels
and story encounters. The finale was excluded from this pass. Dedicated
seal and lectern positions, faction formations, reinforcement previews,
siege routing, wildlife changes and a safe route check remain open.
The Annotator currently creates rough ground for one turn.

## Rulings needed

* Should Advance and Defer affect special field attacks? They currently
  use Work timing so a delayed action cannot split a move from its hit.
* Should fixed special damage scale with difficulty? The prototype keeps
  the supplied numbers so a first balance pass can compare them directly.
