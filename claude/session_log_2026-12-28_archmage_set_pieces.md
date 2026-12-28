# Session log, 2026-12-28: archmage set pieces, Ondria first

Spec: `docs/archmage_set_pieces_v1.md`. Magos ruled AF-1 to AF-8 as recommended on
2026-12-28. This session built the shared parts and Ondria's fight, and stops there so
Magos can play it. The other six archmages keep the old overthrow fight.

## Built

- **The fight's shape.** `CombatManager.SetPieces.cs` runs three stages on one board, on
  top of the advancing fight's gates. A gate may now have no winch: it cannot be broken,
  and the stage's own rule opens it.
- **Recovery at each gate.** Everyone standing heals half their full health, the fallen
  stand up at half, and discard piles go back into the decks. A party member who falls in
  a set piece is kept until the next gate.
- **Starting again.** The fight is recorded at its first quiet moment and after each gate
  (`SceneMoments.Gate`, `slot_N_gate.json`). A defeat asks: start again from the gate, or
  leave. Starting again puts the save back too. A debug launch keeps the record in memory.
- **Ondria's rule.** `CombatManager.SetPieces.LongTable.cs`: named dead, three graves, five
  rounds, then the duel, where she raises a guest you did not settle every second round.
- **The panel, the marks and the objective line** for each stage. Key O goes to the winch,
  the graves, or Ondria.
- **Data.** `Data/SetPieces/conductor.json` (stages, words, numbers), `conductor_ondria`,
  the `long_table` fight in `ruined_abbey.json`, the template `ondria_table`.
- **The campus.** The Council panel's Overthrow opens it for Ondria: strength 1.0, or 1.3
  when she leads your own school. Losing or leaving a set piece spends no Anchor.

## Checked

Compiled, and run headless and on a software renderer. Not played by hand. The
checks below were run again after merging PR 36 (the last four cards).

- `tools/build-check.sh` ends in exit code 0.
- `--verify-saves` (round trip of `SetPieceState`, `SetPieceGuest` and the gate record),
  `--verify-maps` (walks the three stages and their marked tiles), `--verify-moments`
  (a restart after the save moved on, and no Anchor spent), `--verify-cards`,
  `--verify-cipher`, `--verify-enemy-field`, `verify_content.py`,
  `verify_negotiations.py`, `--verify-card-fit` and `verify_finale.py` all pass.
- The drill (`run.py set_piece`, drill `set_piece`): recovery, standing up, names, held
  gate, graves, defeat and restart, the marked seat, victory. Passes for two schools.
- Two fights closed and reopened after every action (`--moments reload`).
- Headless fights, starter deck, no gear. The player that clears the porch first was run
  before that merge only: it won all 15 finished fights, 7 of them at 1.3, in 9 to 14
  rounds (a 16th case hit the known engine error at shutdown). The player that runs for
  the winch won 6 of 6 with Brannoc and 1 of 6 with Kael at 1.0, and 4 of 12 at 1.3.
- The `circuit`, `arcane_time` and `moments` suites finish without errors; `circuit` still
  wins 12 of 12.
- `python3 -m unittest discover -s tools/combat_playtest` has 2 failures in
  `test_balance`. Both fail the same way on `30d5e4e`, before this work.
- Photographed: the opening panel in stages one and two, the graves, the objective line
  in all three stages, and the defeat choice.

## Not done

- The other six fights. No new models or music.
- Nobody has played it by hand.

## To verify in the game

1. Title screen, Battlefield Playtest, template `ondria_table`, Launch Combat.
2. Is each opening panel readable, and does the camera move to the new ground?
3. Are the three graves and the marked seat easy to find on the abbey floor?
4. Lose on purpose in stage two. "Start again from the gate" should bring back the board
   as it stood when the first gate opened.
5. Is the length right? The headless player took 9 to 14 rounds. The target was about 15.
6. Rushing the first winch leaves the porch troops alive behind you. The headless player
   lost most often that way. Does that feel fair?

## Rulings needed

- **Yearly escalation.** The old overthrow got stronger each year. AF-5 names only 1.0 and
  1.3, so set pieces do not. Chosen because the fight was measured at those numbers.
- **Forfeit.** Forfeiting a set piece from the pause menu costs no Anchor either. Chosen
  because AF-3 says leaving only starts the fight over.
- **Names from your own guild.** Ondria's dead take the names of your permanently dead
  companions first. Is that wanted, or too much?
