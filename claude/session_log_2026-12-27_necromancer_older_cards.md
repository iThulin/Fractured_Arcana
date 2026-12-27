# Session log 2026-12-27: older Necromancer cards brought into line

Follows `claude/session_log_2026-12-27_necromancer_redesign.md`. The full table of
changes is section 7 of `docs/class_identity_necromancer_v1.md`. Compiled with
`tools/build-check.sh`: exit code 0. Run headless only. Nobody has played it with
a mouse yet.

## Rulings by Magos this session

- Bring the older Necromancer cards into line with the class identity.
- Risen enemies keep only their attacks.

## Built

- 13 older cards no longer push, root, heal for free or give Grief without a loss.
- One new effect, `spend_memorial_to_heal`. The effects `push_all_from_memorial`
  and `grief_per_damage` had no card left and are gone, with the push and root
  settings of the Necromancer's other effects.
- The staged fight now casts every half of all 36 cards at tiers 1 to 4.

## Not done

- No balance pass. Communion and Necrotic Surge are weaker with no memorial near.
  Haunted is on more cards, and an enemy that dies Haunted leaves a Strong
  memorial.

## To verify in the game

- Read the 13 cards at every tier in the library.
- Hover an enemy with Communion: the damage preview should show.
- Cast Mass Grave and see that the enemy cannot walk away from the dead.

## Rulings needed

1. Whether the cards that create memorials for free should change. They are
   listed at the end of the spec's section 7. Claude recommends leaving them: the
   class needs memorials before anything has died.
