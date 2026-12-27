# Session log, 2026-12-27: finale stage 2, Kassian

Spec: `docs/convergence_finale_v3_siege.md`, section 5. The build was compiled and passes.
The finale was run by `tools/verify_finale.py`, not played by hand.

## Built

- Kassian, as six units in `Data/Units/kassian_*.json`: a first form for each path, the
  titan, the breach and the unread form.
- He changes form on Restoration and Dominion at half health, on his next turn.
  `mode_shift` takes a new `healthPercent` value, so the point moves with difficulty.
- A form change now applies the fight's difficulty to the new form. It used to reset
  health and damage to the unscaled numbers. The enemy panel describes the new form.
- On Synthesis he is fought twice, with The Next Line between the fights. Party health
  carries over. This closes SPEC-STORY-06.
- Corrupted seats (CF3-5): a seat's elite joins the first fight if the front its column
  attacked was lost, at most 2. The panel for the lost front names them.
- The one boss in a fight is always the leader to kill. Before, a boss with an elite
  beside him would have been picked by health and given half as much again.
- `tools/verify_finale.py` runs its two halves side by side. The new half opens each of
  Kassian's battlefields, brings him to half health and plays the enemies' turn.
- The unit definition check (Assert Units in the debug tools) failed on the gate door, the
  building foundation and the castle heart, which have no routine by design. It accepts
  structures now, and the finale check runs it.

## Changed from the spec

- The spec gave the titan a burst on death. The fight ends when he falls, so that rule
  could never act. The titan takes 2 less damage from every hit instead.
- The smaller hand limit ends when he changes form. A unit can carry two abilities.

## Not done

- Stage 3 (the Thresholds) and stage 4 (the powers).
- The wrong answers on Synthesis do not raise the Reckoning's difficulty yet. That comes
  with the Synthesis Threshold in stage 3.

## To verify in the game

- Length: 108 health, then about 70 more on Restoration, with 2 less from every hit.
- Whether a wizard at 20 health can stand up to hits of 12 and 14.
- Synthesis: 108 health and then 93, with no healing between.

## Rulings needed

- The titan's rule above. It was chosen because the ruled one could not act.
