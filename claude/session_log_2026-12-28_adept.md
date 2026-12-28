# Session log 2026-12-28: the Adept

Branch `claude/project-thread-5afxxm`, into `combat/c3-posts`. Magos ruled the
plan ("Build it as recommended"). The spec is `docs/class_identity_adept_v1.md`,
section 9.

Compiled with `tools/build-check.sh`: exit code 0. Run headless only, plus
pictures of the draft screen and the row of symbols. Nobody has played it yet.

## Built

- **Ten Adept cards** with 50 upgrade steps. Appraise and Invigilation have full
  ladders.
- **Two pools**, `fundamentals` and `adept`. Other schools are offered only the
  fundamentals.
- **Breadth**: the number of schools the party has played from this turn, with a
  row of school symbols under the Adept's name.
- **The off-school draft slot**, its filter and the "Needs" line.
- **The construct limit** for a party without a Tinker is 2. The Tinker redesign
  brought the same rule, so its version is the one kept.
- **Test suite** `adept` in the headless player: two staged fights that cast
  every half at every tier, one with an arcane companion and one with a martial,
  and two ordinary fights.

## Found on the way and fixed

- "Once per fight" never locked a card. The lock was set only in a cast path
  that no player cast went through. It affects every card marked Once, not only
  the Adept's: the second cast is now refused, as the tooltip says.
- A construct card cast at the construct limit was paid for and did nothing. It
  is now refused.

## Not done

- The Register's two lines for the Adept.
- No balance pass. The numbers are estimates.

## To verify in the game

- Win a fight as an Adept with an arcane companion and look at the third card.
- Play cards from three schools in one turn and watch the symbols light up.
- Read the ten cards at every tier in the library.
- Cast Private Tuition on a companion of each school you have.
- Cast a Once card twice.

## Rulings needed

1. Whether the working choices in section 9d suit you.
2. Whether the Arcanist's 5 cards are enough for its slot, or the filter should
   let through cards that only gain Charge.
