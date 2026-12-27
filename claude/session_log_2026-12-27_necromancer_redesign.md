# Session log 2026-12-27: the Necromancer redesign

Spec: `docs/class_identity_necromancer_v1.md`. Section 6 is the as-built record.
Branch `claude/project-thread-bmjrq7`, from `combat/c3-posts` at 252825f.
Compiled with `tools/build-check.sh`: exit code 0. Run headless only. Nobody has
played it with a mouse yet.

## Rulings by Magos this session

- Build the redesign now.
- Grief tiers: at 1, spirits you raise get +2 HP. At 2, your spirits also deal +1
  damage. At 3, cards that heal by spending the dead heal 2 more. The Flood at 4
  stays.

## Built

- **Grief** comes from loss: deaths, fallen spirits, consumed memorials and cards
  exiled from the discard pile. The tiers give what was ruled.
- **The Tally**: a fallen enemy rises for you with its own attack and intents,
  shows its plan, and acts by itself after your turn.
- **13 new cards** with upgrades. The pool is 36.
- **Eight rewordings** with the upgrades that repeated the old text.
- **Register lines** for the first Grief and the first risen enemy.
- **Test suite** `necromancer` in the headless player: one staged case that casts
  every new half, and six ordinary fights.

## Found by the staged fight and fixed

- An enemy that rose no longer counted as having died, so Mark It Paid paid
  nothing after He Still Owes Me.
- A risen enemy that fell was saved to the Honored Dead as one of your own.

## Not done

- No marker on the board for Pour One Out's tile.
- A risen enemy shows its plan over its head. The tiles it aims at are not
  painted.
- The cards listed at the end of the spec's section 6 still push, root, heal or
  give Grief against the class identity. They were not in the ruled list.
- No balance pass. The headless player uses only the starter deck's cards after
  its staged case.
- The lore fix for the ally ability that calls her Ondria.

## To verify in the game

- Read the cards at every tier in the library.
- Raise an enemy with He Still Owes Me and watch its tint, name, plan and turn.
- Raise a caster and an archer, not only a soldier.
- Cast On My Tab before the enemy's turn and take a killing blow.
- Hover the Grief bar at each tier.

## Rulings needed

1. Whether to bring the cards at the end of the spec's section 6 into line.
2. Whether the upgrade steps of the 13 new cards suit you.
3. Whether risen enemies should keep any of their abilities.
