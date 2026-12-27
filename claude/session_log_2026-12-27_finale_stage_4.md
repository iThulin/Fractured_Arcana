# Session log, 2026-12-27: finale stage 4, the powers

Spec: `docs/convergence_finale_v3_siege.md`, section 6, which now has each power's exact
rule. The build was compiled and passes. `tools/verify_finale.py` used every archmage's
and every shard's power on Kassian's battlefield and read what each did. Nobody has
played them by hand, and every number is a first estimate.

## Built

- What You Carry In, a panel before the walls: each power, its source and its rule.
- The posting screen posts allied and coerced archmages, at most 2 to a place. A coerced
  one carries a warning that they may turn.
- The archmages' powers at the start of the player's turn.
- A Powers button in the finale's fights, with the shards' and overthrown archmages'
  one-use powers, the uses left and the rule of each.
- The path decides the shards from the Threshold on (CF3-8).
- A coerced traitor turns at the mirror: their power stops and 2 of their units join the
  Fracture. The panel says so.
- The Warden's Watch, in every fight of the finale.
- The rules on the archmages and shards are reworded with exact numbers.
- A fight saved half way keeps its powers. The record of who left a finale fight standing
  is now kept with the fight's result too: closing the game between a finale fight and the
  next panel would have forgotten the wounded and the fallen.

## Changed from the older texts

- The Schema Core no longer doubles "campus bonuses": the finale's walls have none.
- Wenna's card is of the wizard's own school, so the wizard can always use it.
- The `ledger_row` lines for morale, loyalty and the campus are gone, and there are new
  ones for Aurel's note, Cael's seventh layer and for carrying nothing.

## To verify in the game

- The Powers list on a small window: it opens above the End Turn button, 380 pixels high.
- Joren's and the Primal Shard's ground also burns or slows your own units.
- Aurel posted in the hall switches Kassian's abilities off every round. If that is too
  strong, let the power skip bosses.
- Cael's one-use power stops every enemy but Kassian for a round.

## Rulings needed

- None that block. The numbers wait for the balance pass.
