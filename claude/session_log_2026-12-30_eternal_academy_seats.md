# Session log, 2026-12-30: the Eternal Academy, school seats

Spec: `docs/eternal_academy_v1.md` section 15. This session built work package 5.

## Built

- **Seven new seats**: the Grand Manufactory, Resonance House, Sacred Grove, House of
  Communion, Hall of Hours, Theorem Hall and Collegium. With the Crucible, every school now
  has one. Each has three tiers and two doctrines.
- **Tiers as campus projects**: all eight seats are paid for by deposits and need their
  school's facets. The Druid and the Adept have proofs of their own.
- **The School Seats room** holds every choice made at home. Seats that stand come first.
- **A seat button in the fight** for what is chosen there.

## Changed for everyone

A Riot now skips an Old Growth with no open tile beside it. Before, a boxed-in Old Growth
used up one of the beasts and nothing appeared.

## Faults of this session's own, found by its checks and fixed

- Precision Engine did not count a construct built that moment.
- Precedent looked for its card before it reached the discard pile.
- A finished or unproven seat offered a pin that led nowhere.

## Checked

Compiled, and run headless. The screens were photographed. Not played by hand.

- `tools/build-check.sh` ends in exit code 0.
- The new playtest suite `seats` sets off every seat effect in a staged fight for six
  schools, then plays an ordinary fight with each. All 6 cases pass. The Collegium
  works before a fight, so the campus walk checks it instead.
- `--verify-campus-projects` has a new part, `FA_PART=seats`. It pays into a seat, sets
  the choices in the room, sets out, and finds the lent card, the lent stance and the seat
  in the fight.
- `--verify-saves` includes the new assertions (`SchoolSeatAssert.cs`): the save round
  trip, proofs, tiers, doctrines, blight and loans.
- The other parts of the campus walk, `--verify-moments`, `--verify-cards`,
  `--verify-maps`, `--verify-cipher`, `--verify-enemy-field`, `--verify-card-fit`,
  `verify_content.py`, `verify_negotiations.py` and `verify_finale.py` all pass.
- Playtest suites `smoke`, `campus`, `expedition`, `quests`, `moments`, `tinker`, `druid`,
  `adept`, `arcane_time` and `elementalist` pass. In `necromancer`, the engine failed to
  start for case 1 of 7, which passed when run again. In `guild`, case 1 of 4 stopped at
  the 40 round limit, as it did before this session.

## Not done

The Crucible of Storms (Elementalist) is older. Its new tier costs are checked, but its
effects have no staged fight.

Work packages 6 (appointments, grounds, links, keepsakes) and 7 (art and tuning). The new
seats use the stand-in model. No balance pass: tier costs are the document's.

## To verify in the game

1. Are the seat effects noticed in a fight, or do they need a clearer message?
2. Is one button for each seat choice enough with a full action bar?
3. Does the Collegium's swap feel worth setting before each expedition?

## Rulings needed

Each is built as described. They stand unless Magos says otherwise.

1. **Procession**: the first two spirits raised act twice on the turn they rise, because
   every raised spirit can already act at once.
2. **Phase Echo**: a turn that ends with a full bank may go back to the hex where it began,
   because Foresight no longer bursts and resets.
3. **Precedent**: once per fight, the first spell of a turn goes to an open page of the
   Register's leaf, because only two cards still copy the last spell.
4. **Theorem Hall, tier 2**: the first Charge overflow still draws cards, and 1 of it comes
   back after the next Charge payment, because overflow is no longer wasted.
