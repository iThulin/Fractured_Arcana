# Session log, 2026-12-30: the Eternal Academy, restoration and recovery

Spec: `docs/eternal_academy_v1.md` section 14. This session built work package 4, after
Magos asked to carry on with the campus.

## Built

- **Every restored landmark opens a service**: the Belfry's warning, the Infirmary's care,
  the Observatory's study of a faction, the Gatehouse's ward and the Library Wing's
  faster commission, beside the Refectory's meals.
- **The Academy Wakes**: one celebration when all six are restored, a table and lamps on
  the campus, names for the three empty chairs, and three saved doctrine layouts.
- **Recovery**: a guild that cannot pay for a ruin can fight at home, once a moon, to take
  40 materials off its price.
- **Emergency cleansing**: a guild that cannot pay to cleanse any overrun hall can fight
  at home, once a moon, to reopen one.
- Commissions wait, instead of being lost or carrying on, while the Library is damaged.

## An older fault found and fixed

A landmark restored in one timeline asked for its last scene again in the next one. For the
Refectory that also kept its meals out of reach.

## Faults of this session's own, found by its checks and fixed

- The recovery fights would have paid gold and a card like any other fight, and a loss
  would have spent an Anchor. They now do neither, and the button's text says so.
- The lamps bleached the roofs, and the table's sign read as the name of the hall behind.

## Checked

Compiled, and run headless. The screens were photographed. Not played by hand.

- `tools/build-check.sh` ends in exit code 0.
- `--verify-campus-projects` has a new part, `FA_PART=services`. It restores the landmarks
  in reverse order from the city, takes the celebration to the Grand Hall, names a chair,
  wins and loses the home fights from their buttons, and reads a studied faction's plans
  in a field fight.
- `--verify-saves` includes the new assertions (`CampusServicesAssert.cs`): the save
  round trip, each service's limits, the layouts, and both fights' offers.
- The other parts of the campus walk, `--verify-moments`, `--verify-cards`,
  `--verify-maps`, `--verify-cipher`, `--verify-enemy-field`, `--verify-card-fit`,
  `verify_content.py`, `verify_negotiations.py` and `verify_finale.py` all pass.
- Playtest suites `smoke`, `campus`, `expedition`, `quests` and `moments` pass. In `guild`,
  case 1 of 4 stopped at the 40 round limit, as it did before this session.

## Not run in their real scenes

The home fights were ended by the test, not fought turn by turn. The doctrine layouts are
asserted but no layout was used from the card. The Belfry's alert and the Gatehouse's ward
were asserted without a real portal strike.

## Not done

Work packages 5 (school seats), 6 (appointments, grounds, links, keepsakes) and 7 (art and
tuning). No balance pass.

## To verify in the game

1. Can a weakened guild win the home fights? The mason and the cleanser each have to
   live for four rounds.
2. Does seeing one faction's round 1 plans feel worth the choice?
3. Is the table easy to find on a crowded campus?

## Rulings needed

Each is built as described. They stand unless Magos says otherwise.

1. The Observatory studies a **faction**, because the game keeps no record of single
   enemy types.
2. **Losing** a home fight uses that moon's try and spends no Anchor.
3. A recovery win is always worth **40 materials**. The document says "up to 40".
4. A doctrine layout **leaves out** a hall that cannot hold its doctrine, and says so,
   instead of refusing the whole layout.
