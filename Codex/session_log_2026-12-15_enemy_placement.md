# Enemy placement (2026-12-15)

Gave all 28 fixed layouts on the eight new and revised maps their own
approaches and lookouts. Villages derive them from the streets. The party
deploys as before. Enemy placement uses the finished ground, standing
objects and actual player positions. See `docs/place_defence_v1.md`.

* Mobile enemies use both approaches. Ranged units favour clear sight and
  elevation. Melee units follow walking distance around water and cliffs.
* Leaders start farther back. The siege runner still comes from the nearest
  eligible soldier. Ordinary melee starts farther from the fire to allow time
  to respond. Both test runners lit it on their second turn when left alone.
* On cache and supply missions the seed picks a site for a guard. The guard
  goes back to its own routine on the next plan after the object is gone.
* Each gate opens its own ground for the next group. A guard watches the
  next winch or the exit. The ordinary reach picket spreads around the exit.
  No changes to roster sizes, scheduled waves, saves or scripted encounters.

Compiled and ran Godot headless. All 80 map checks passed. The extra checks
exercise placement on compact and large rosters, including a late sentry,
seed repeatability, safe starts, intact approaches, leaders and stage access.
The launcher tests used four soldiers, one ranger and one wizard. They
included both layouts of the siege, reacting to the removal of guarded
objects and opening both gates in the advancing fights.

Try `quarry_foreman` seeds 1 and 2 for elevation, `harbour_raid` for split
objectives, `siege_battery` for the runner and `observatory_crossing` for
the two stages. Check the view of the sentries, difficulty with unusual
enemy groups and balance over full fights by hand. No full campaign or
manual playthrough was run.

## Rulings needed

None.
