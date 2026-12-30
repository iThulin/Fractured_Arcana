# Session log, 2026-12-30: the Eternal Academy, the shared catalogue

Spec: `docs/eternal_academy_v1.md` section 13. This session built work package 3, which
Magos chose to have before playing the first version.

## Built

- **22 new projects**: tiers 2 and 3 of every shared building, at the document's prices.
  Tier 1 prices and the Crucible of Storms follow the document's table too.
- **Deeds** (`CampusMilestones.cs`): a project can be proved by ordinary play, such as
  casting both halves of a card or keeping a supply cache through a new moon.
- **Protection fights** at a marked site: keep a delegate alive, or hold a breach, for
  four rounds.
- **Conditions**: a companion in the party, a friendly court, endorsements from two
  courts, a dispatch to carry.
- **Districts** cost 120, 180, then 250 gold, and the dialog says what one adds.
- The Grand Hall's card shows its own project in full above a list of the others.

## Faults of this session's own, found by its checks and fixed

- Coming out of a won fight wrote the wizard into the field party's saved member list.
  The `quests` playtest found it. The campus walk now checks the list.
- The Grand Hall's own tiers had no way to be paid for, because its card showed only the
  list. The campus walk now pays into it from the card.

## Checked

Compiled, and run headless. The building cards were photographed. Not played by hand.

- `tools/build-check.sh` ends in exit code 0.
- `--verify-campus-projects`: both protection fights at their sites, and a fight in which
  an enchant fires, both halves of a card and a Stage 2 half are cast, two spellglasses
  break and two maneuvers are used. The five projects those prove are proved at home.
- `--verify-saves`, `--verify-moments`, `--verify-cards`, `--verify-maps`,
  `--verify-cipher`, `--verify-enemy-field`, `--verify-card-fit`, `verify_content.py`,
  `verify_negotiations.py` and `verify_finale.py` all pass.
- Playtest suites `smoke`, `campus`, `expedition`, `guild`, `quests` and `moments` run
  without errors. The outcomes of `campus`, `guild` and `moments` match the branch before
  this session.

## Not run in their real scenes

The cast through the scrying lens, the scribed tablet, the step through the Sigil, the
dispatch, the travel enchants, and the deeds of the council, the undercroft and the
supply caches. Each is one call beside code that already worked, and the rules behind the
calls are asserted.

## Not done

See the spec, section 12. No balance pass.

## To verify in the game

1. Can you tell from a card what proves a project, without the spec?
2. Are four rounds right for the delegate (24 health, 1 armor) and for the breach?
3. Do the deeds land too easily? Several can be proved by one won fight.

## After Magos played it

Magos found the prices right for what expeditions pay, but the starting materials bought
any large building before the first expedition. A new guild now starts with 60 materials
instead of 150. Later timelines keep 150, which cannot build. Magos also ruled on the
three open questions as built (the spec, section 11).

- An assert now holds every building's price above the starting materials.
- All checks were run again and pass, except one of the four `guild` playtests: on its
  third expedition the test player's wizard and an enemy wizard stood out of each
  other's reach until the 40 round limit. The combat code is unchanged. The run got
  there because the guild no longer owns the Training Grounds by then.
- In the `guild` playtests, which win about one fight per expedition, one run of four
  bought its first building after one expedition, one after two, and two had none after
  three trips (one of those is the run that stopped early).
- Not played by hand with the new amount. To verify: does the first building come after
  one good expedition, and does that feel right?

## Rulings needed

None.
