# Session log, 2026-12-30: the Eternal Academy, people and grounds

Spec: `docs/eternal_academy_v1.md` section 16. This session built work package 6.

## Built

- **Appointments**: one companion at a time helps a building project until the next new
  moon, and covers part of its price. The building's card remembers who helped.
- **Moving a hall**: free, from the hall's own card. The ground is checked first, so no hall
  can be put where it would cut another off. New buildings are checked the same way.
- **Six connections** between pairs of buildings, bought once and used once a moon from the
  Grand Hall. Two can be active at a time.
- **Plinths, tablets and honors**: a plinth for each shard, a tablet for each ended timeline,
  and honors the player can stand at a building. None of them changes a rule.

## Checked

Compiled, and run headless. The screens were photographed. Not played by hand.

- `bash tools/build-check.sh` ends in exit code 0. The script is not marked as executable, so
  calling it without `bash` fails and leaves the old `build.log` in place.
- `--verify-saves` includes the new assertions (`CampusLifeAssert.cs`): the save round trip,
  appointments, ground checks, every connection, and honors.
- `--verify-campus-projects` has a new part, `FA_PART=grounds`, that goes through the real
  buttons: ask a companion, pass a moon, be refused a move, move a hall, connect two places,
  use the connection and stand an honor.
- The other parts of the campus walk, `--verify-moments`, `--verify-cards`,
  `--verify-maps`, `--verify-cipher`, `--verify-enemy-field`, `--verify-card-fit`,
  `verify_content.py`, `verify_negotiations.py` and `verify_finale.py` all pass.
- Playtest suites `smoke`, `campus`, `expedition` and `moments` pass. In `quests`, case 1 of
  4 failed once with an engine error about a leaked timer and passed when run again. In
  `guild`, case 1 of 4 stopped at the 40 round limit, as it did before this session.
- The school seats part of the walk ran out of ground under the new placement rule, so it
  now annexes a district first. See ruling 1.

## Not done

Work package 7 (art and tuning). Plinths, tablets and honors are simple shapes. No balance
pass: the numbers are the document's.

## To verify in the game

1. Is the line drawn between two connected places helpful, or in the way?
2. Is moving a hall easy to find on its card?
3. Does the Grand Hall's card hold too much now? Connections, monuments and honors are all
   in one scrolling list.

## Rulings needed

Each is built as described. They stand unless Magos says otherwise.

1. **The path rule uses up ground.** The document asks for an open path from every hall to the
   Gatehouse Yard. With that rule the three founding districts fit 6 more halls at best, and
   the walk's careless placing fitted 4. Without it, keeping only the landmarks clear, there
   are 10 free hexes (the first count said 11: it missed the Ceremony Hall). Nothing in the game uses the path yet. RULED by Magos on 2026-12-30:
   only keep landmarks clear. The path rule and its messages are gone.
2. **The Observatory's connection names a faction**, because the game keeps no record of
   single enemies.
3. **Backgrounds come from class, school and vocation**, because companions already have
   those. The document asks for new tags.
4. **Halls must stay reachable from the Gatehouse Yard**: no longer so, see 1.
5. **An honor stands at a building**, one for each, instead of on separate sockets.
6. **A finished companion story gives a portrait at once**, and the player may change its
   kind later, so ending a timeline cannot lose it.

## Added later: only landmarks are kept clear

- Removed the path rule from `CampusGrounds.cs` and `CampusGridManager.PlacementRefusal`, with
  its two messages and its assertions.
- The `grounds` walk now fills every free hex wall to wall and checks that no hall stands on a
  landmark. The `seats` walk no longer annexes a district first.
- Compiled (exit code 0) and checked headless. Not played by hand.
