# Battlefield Playtest Alpha, 15 December 2026

## Built

* The debug title screen opens the combat launcher without a campaign save.
  The launcher returns to its starting screen and preserves the test setup.
  Play 1/12 starts the circuit. The launcher reports the previous outcome,
  deployment, round, moves, losses and progress. See
  `docs/battlefield_playtest_alpha_v1.md` for keys and paired tests.
* Six new templates bring the total to 29. Three cover capture, two cover
  ritual disruption, and one clears the quarry. The director still attempts
  templates at 34%. Explicit clearing keeps its mission in a field fight.
* The Abbey and Observatory have four authored ward sites. Capture has a
  centre guard where a suitable unit is present. The ritual has three
  breakable anchors. Both new deadlines resolve before new arrivals.
* Double boundaries, uphill wedges, objective focus and four debug views
  reuse the existing tiles and renderer. No asset packs, new locations,
  escort system, save format changes or campaign frequency tuning.

## Verification

Compiled with tools/build-check.sh and ran Godot 4.8 Mono headless.
The 126 map checks passed. They include two seeds for each of the six
comparison pairs, covering ground, height, walkability and sight blockers.
The verifier still reports high visibility for the hand-authored fallback
village and low cover for the older ford. Headless runs also report empty
canopy meshes. The sandbox did not supply system certificates for NuGet
audit or Godot. Packages were already available.

A temporary launcher harness in a separate copy ran 50 cases, including
a scripted victory for every template, failure paths, larger rosters, gates
and replay. The harness moved units, ended rounds or damaged targets to
reach specific states. It also ran two ordinary enemy turns in 11 openings
and checked deadline resolution with no remaining defenders. The second
Abbey site left 17 of 30 HP after two idle turns with four soldiers, one
ranger and one wizard, compared with 8 before moving it. A fresh title
screen test pressed the playtest and circuit buttons, made a move, checked
the result on return and launched capture on the same village seed.
The harness is outside the game. Use Godot with `--headless -- --verify-maps`
to repeat the permanent map checks.

## Still to play by hand

Check sight and labels at the normal camera distance, the cost of the longer
routes, the first two rounds of protection and whether six rounds gives enough
time for a different route to the second anchor. No full campaign, manual
balance pass or rendered performance measurement was run.

## Rulings needed

None for this build. Deadlines and guard pressure are initial playtest values.
