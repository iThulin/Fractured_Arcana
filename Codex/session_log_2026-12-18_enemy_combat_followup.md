# Enemy combat follow-up, 18 December 2026

Continues `Codex/session_log_2026-12-18_enemy_combat.md` on
`combat/c3-posts`. The approved references were the ZIP and the Enemy
Combat Playbook. See `docs/enemy_field_actions_v1.md` for the rules.

## Rulings made

* Advance and Defer move direct attacks on locked tiles, including both
  shots of split fire. This matches Chronomancer timing and keeps a dodge
  possible. Movement, trails, arming, reactive beams and support keep their
  original timing. A charge spends its recovery once.
* Scale direct field damage and beam damage once with the enemy's spawn
  multiplier. This keeps them in proportion to normal attacks. Keep armor,
  healing, stack bonuses, reactions and displacement fixed so the same
  counters still work. The field guide gives base values. The intent
  shows the amount for the current fight.

## Built

* Added formation and approach choices for the story groups. Reuse the
  mission zone or the unit under protection when the map supplies one.
  Added reinforcement previews using the spawn code's legal tiles.
  A Shop Frame braces beside its turret without taking hits for it.
  Wake-Keeper spends only the bonus announced for the shot.
* Added the Annotator's first voluntary step cost, removable Root Warden
  patches and a route check for planned Pyre and Rime terrain. The check
  preserves existing ground access to a mission zone, ignoring movable
  units. Added hostile wildlife actions and updated enemy descriptions.
* The Veil Warper commits to one destination. The Fracture Keeper pursues
  its ward unless a defender blocks the approach. Retained mission rules,
  campaign rosters, player summons, scripted hall and finale rules.
* Reproduced a Practice Dummy taking damage after separation. Recompute
  the existing Bodyguard aura when the dummy or rack arrives or moves.
  Kept exam fitting, objectives and ward rules. Added persistent checks
  for the rack, Frost Plate and Proving Coil.

## Compiled and run

Ran `bash tools/build-check.sh` and read `build.log` through
`=== exit code: 0 ===`. Debug and ExportRelease compiled with zero warnings
and zero errors. Ran Godot 4.8 Mono headless. The Debug checks
`--verify-enemy-field` and `--verify-maps` passed, including all 126 map
cases. Checked 104 unit IDs, 7 ZIP rules, 11 supplied descriptions and 20
debug rosters. The separate card check reported the same 25 errors across
13 cards as a clean build of `70c425d`. The sorted diagnostics matched for
`Sorcery`, `Instant`, `all` and `highest`. No card files changed.

Used an isolated game copy with simulated inputs. All 169 controlled
assertions passed. The 20 opening rosters all finished in victories on
`quarry_clear` in 2 to 10 rounds with shuffle 11, Elementalist and Brannoc.
The stationary duel ended in 8 rounds. Of six additional mission runs,
the party won the observatory, battery, abbey and ferry. The village
defense exceeded its allowance of 2 breaches. The forest capture missed
the 6 round deadline. No victory conditions were adjusted.

## Remaining verification

The controlled fight harness was temporary. The Debug verifier and
`FA_FIELD_TEST` rosters are in the project. Check marker overlap, beam
visibility, intent text and timing in a rendered fight. Exercise more
decks, map layouts and difficulties before drawing balance conclusions.
The headless logs also showed a macOS certificate lookup error, missing
canopy meshes in the quarry and existing visibility and cover warnings.
No full campaign or finale playtest. No save changes, branch changes or
commits.

## Rulings needed

None.
