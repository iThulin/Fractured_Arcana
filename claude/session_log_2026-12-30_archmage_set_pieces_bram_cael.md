# Session log, 2026-12-30: archmage set pieces, Bram and Cael

Spec: `docs/archmage_set_pieces_v1.md`, sections 3.2 and 3.4. Magos asked to carry on
with the archmage fights after the campus work. This session built the next two in the
spec's order. Aurel, Hess, Joren and Wenna keep the old overthrow fight.

## Built

- **Bram Korro, the Open Pit Quarry.** Break past the weighbridge, destroy the frame, the
  barrel and the boiler of the Grand Turret within 5 rounds, then face Bram beside
  whatever was finished. Every second round the turret nearest your party misfires.
  `CombatManager.SetPieces.Workshop.cs`, `Data/SetPieces/engineer.json`.
- **Cael Morn, the River Wall.** Three wards charge you for moving, for casting 3 or more
  cards in a turn, and for adjacent attacks, from the first round. Break them in stage
  two. Cael keeps the ones you leave. `CombatManager.SetPieces.Layers.cs`,
  `Data/SetPieces/namer.json`.
- **Shared.** Stage two's tasks are now guests, parts or wards: `SetPieceGuest` became
  `SetPieceTask`, and `SetPieceState` gained `MarkedDevice`. No new saved types.
- **Ground.** New fights `proving_ground` in `open_pit_quarry.json` and `seven_layers` in
  `siege_lines.json`. Existing fights in both places are unchanged.
- **The campus.** The Council panel's Overthrow opens both through the same path as
  Ondria's.

## Fixed on the way

- A set piece never ended when the party was down, the ground was clear and only summons
  were left, because summons cannot open a gate. It is now a defeat. Ondria's fight had
  the same fault.
- The fight stopped with an error when a unit fell to damage from its own attack.

## Checked

Compiled, run headless, and photographed on a software renderer. Not played by hand.

- `tools/build-check.sh` ends in exit code 0.
- `--verify-saves`, `--verify-maps` (now walks all three set pieces), `--verify-moments`,
  `--verify-cards`, `--verify-cipher`, `--verify-enemy-field`, `--verify-card-fit`,
  `verify_finale.py`, `verify_content.py` and `verify_negotiations.py` all pass.
- Drills (`run.py set_piece`): 35 checks each for two Ondria cases, 18 for Bram, 17 for
  Cael, all passing. One Ondria case is reported as an error because the engine leaked an
  object while closing, after its checks had passed.
- Both new fights saved and reopened after every action (`--moments reload`) end exactly
  as they do without reopening.
- Headless fights, starter deck, no gear, strengths 1.0 and 1.3:
  - Bram: 16 of 16 won, 12 to 18 rounds. Possibly too easy.
  - Cael: 7 of 16 won, wins in 9 to 13 rounds. With Brannoc 5 of 8, and 4 of 4 when the
    first stage was cleared before going on. With Kael 2 of 8. The headless player does
    not know the wards' rules, so it pays for every one of them.
  - Ondria: 13 of 24 won, running for the winch.
- The `circuit` (12 of 12 won) and `moments` suites finish without errors.
- `python3 -m unittest discover -s tools/combat_playtest` still has the two
  `test_balance` failures the last log recorded.
- Photographed: every stage of both fights, the panels, the marked parts and wards, and a
  marked turret about to misfire.

## Not done

- Aurel, Hess, Joren and Wenna. No new models or music.
- Nobody has played either fight by hand.

## To verify in the game

1. Title screen, Battlefield Playtest, template `bram_proving_ground` or `cael_layers`.
2. Bram: are the parts and the misfire tiles easy to see? Does destroying a part feel
   worth it against going straight for the exit?
3. Cael: is it clear why a unit loses health when it moves or attacks? Does the count of
   cards cast this turn help?
4. Cael: tall buildings can hide units on the square. Is that a nuisance?
5. Cael against a fragile melee companion such as Kael: hard, or unfair?

## Rulings needed

Chosen here, easy to change:

- The device nearest your party misfires, so you can steer it. The spec said only "one
  marked device".
- Motion charges each move action once, however far the unit goes.
- Touch charges once for each action, however many enemies it hits.
- The "strongest" enemy is the one with the most damage, then the most health.

Still open from Ondria's fight: no yearly escalation, forfeiting costs no Anchor, and her
dead take the names of your own dead companions first.
