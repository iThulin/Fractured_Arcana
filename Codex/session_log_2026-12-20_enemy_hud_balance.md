# Enemy HUD and combat balance, 20 December 2026

Continues `Codex/session_log_2026-12-18_enemy_combat_followup.md` on
`combat/c3-posts`. The decisions are in `docs/enemy_field_actions_v1.md`.

## Built and verified

* Arrange nameplates after camera projection and before hover detection.
  Keep the party strip and top bar clear. Show attack timing, damage and
  available death spawns separately. Distinguish charge paths, impact,
  beam arming, live beams, arrivals and extra movement cost on the board.
* Show both split shots. The Foregone Conclusion's facing arrow used to
  disclose its choice. Show both candidates equally until it commits.
  A second test caught missing arcs beside the caster. Keep short arcs
  for these attacks through commitment.
* Honor both launcher and scenario difficulty in Debug roster overrides.
  Verified combined multipliers of 1.5, 0.6375 and 1.5 from three input
  pairs. Checked HP, attack damage, field damage scale and fixed armor.
* Stop the turn handoff after a construct or troop ends combat. In 11 of
  157 initial fights a Tinker win emitted two completion events. Replayed
  all 157 with one event each. Outcomes, reasons, last player rounds, HP,
  kills, enemies left, breaches and capture counts matched. No reward
  payout test was performed.

## Rendered HUD

Ran Godot 4.8 Mono with Metal Forward+ on an Apple M2. An isolated copy
used scripted inputs and camera positions. Captured 19 views each at
1280×720 and 1440×900, including four rotations, a crowded formation,
hover text, a spent beam and near and far prediction targets. Across 153
visible nameplate rectangles, none overlapped another plate, the top bar
or the party strip, and none extended outside the viewport. Confirmed two
prediction arcs and one committed arc at both distances and resolutions.

## Scripted combat

All 243 unique fights produced one result each in 1 to 11 player rounds.
There were 207 victories, 35 defeats and one withdrawal at the harbour.
The last adjustment after this sample affected only adjacent aim drawing.

| Probe | Wins | Conditions |
| --- | ---: | --- |
| Quarry difficulty | 40/40 | Elementalist and Brannoc, 20 rosters each at 0.85× and 1.4× |
| Quarry schools | 30/30 | Five schools and Brannoc against six rosters at 1× |
| Close starts | 119/140 | 20 rosters across seven party and difficulty combinations |
| Hold and capture | 13/24 | Two maps, two rosters each, two approaches and three shuffles |
| Other missions | 5/9 | Chronomancer and Miro at 1.2×, one run per map |

The close starts used legal quarry tiles with short charge lanes and
replanned intents. At 1.4× with shuffle 23, Tinker won 19/20 with Brannoc
and 13/20 with Miro. Chronomancer won 20/20 and 8/20 respectively. Three
Tinker wins came after both heroes fell while turrets survived. Kept the
existing survivor rule. The forced spacing favors a melee defender.

Against the standard village roster, the party won 3/3 by intercepting
enemies ahead of the zone and 0/3 by holding the zone directly. Against
Wenna, it won 2/3 and 1/3 respectively. It won all six standard forest runs.
The party won 1/6 against Hess, only when pushing into the zone. Wenna
and Hess were Debug substitutions. Kept stats, campaign rosters and
deadlines unchanged because positioning, scripted card choices and
passing reactions limit what can be inferred about human play.

## Build and remaining checks

Ran `bash tools/build-check.sh` and read `build.log` through
`=== exit code: 0 ===`. Project Debug and ExportRelease compiled with
zero warnings and errors. Ran the game rendered and headless. All 185
controlled assertions passed in the temporary harness. The project
checks `--verify-enemy-field` and `--verify-maps` passed, including 126
map cases. Added persistent checks for prediction state and spawn text.

`--verify-cards` still reports 25 errors across 13 cards. Sorted errors
match the clean `70c425d` baseline for `Sorcery`, `Instant`, `all` and
`highest`. Also saw the existing macOS certificate, quarry canopy, map
visibility and cover diagnostics. The temporary copy reported NU1900
when NuGet vulnerability data was unavailable.

Check Miro at normal deployment distances and forest capture with human
card choices and reactions. Other display sizes, controller input and a
full campaign remain untested. No finale playtest or finale rule changes.
No changes to player saves, branches or commits.

## Rulings needed

None.
