# Session log, 2026-12-30: archmage set pieces, Wenna and Joren

Spec: `docs/archmage_set_pieces_v1.md`, sections 3.6 and 3.7. These are the fourth and
fifth of the seven fights. Aurel and Hess keep the old overthrow fight.

## Built

- **Wenna Aldric, the Old Wall.** Break past her invigilators, then sit three papers
  within 5 rounds: defeat an enemy with a card, end a turn with 2 units on marked tiles,
  cast 2 different cards in one turn. In the viva she repeats three attacks in order, and
  each own-school card you cast raises her damage by 1. The limit is 2, and 1 more for
  each failed paper. `CombatManager.SetPieces.Practical.cs`, `Data/SetPieces/wenna.json`.
- **Joren Kall, the Flooded Marsh.** Cross the levee while lightning strikes a marked
  patch each round. Then the ground turns to fire, frost, lightning and earth in order.
  Work a standing stone to quiet its voice. When Joren falls, each voice still speaking
  rises there, and everyone must be defeated. `CombatManager.SetPieces.Argument.cs`,
  `Data/SetPieces/joren.json`.
- **Shared.** Stage two's tasks can now be papers or stones. `SetPieceState` gained
  fields for both fights. No new saved types.
- **Map object.** `voice_stone`, worked with Interact like a winch.
- **Ground.** New fights `the_practical` in `pass_ruins.json` and `the_argument` in
  `flooded_marsh.json`. Existing fights in both places are unchanged.

## Checked

Compiled, run headless, and photographed on a software renderer. Not played by hand.

- `tools/build-check.sh` ends in exit code 0.
- `--verify-saves`, `--verify-maps` (now walks all five set pieces), `--verify-moments`,
  `--verify-cards`, `--verify-cipher`, `--verify-enemy-field` and `--verify-card-fit` pass.
- Drills (`run.py set_piece`): 21 checks for Wenna, 21 for Joren, all passing. The other
  drills still pass. One Ondria case is reported as an error because the engine leaked
  resources while closing, after its checks had passed.
- Both fights saved and reopened after every action (`--moments reload`) end as they do
  without reopening. The only difference is the number at the end of one enemy's name.
- Headless fights, starter deck, no gear, strengths 1.0 and 1.3:
  - Wenna: 14 of 16 won, in 12 to 17 rounds.
  - Joren: 15 of 16 won, in 10 to 22 rounds.
  - Both lost only with Kael. Like Bram's (16 of 16), they may be too easy for a party
    with real gear.
- The `circuit` and `moments` suites finish without errors.

## Not done

- Aurel and Hess. No new models or music.
- Nobody has played either fight by hand.

## To verify in the game

1. Title screen, Battlefield Playtest, template `wenna_practical` or `joren_argument`.
2. Wenna: is it clear which papers are passed and which are open?
3. Wenna: do you notice her damage rising, and does it change which cards you cast?
4. Joren: can you see the lightning's tiles and the changed ground on sand and grass?
5. Joren: is it a surprise, or a fair one, when the voices rise?
6. Frame rate on the marsh while about 60 tiles change at once.

## Rulings needed

Chosen here, easy to change:

- Paper 1 says "with a card", so a card from any unit counts and a plain strike does not.
- Paper 3 is easy: most turns already cast two cards. Raise it to 3 if it feels free.
- A tile with a unit on it does not change, so nobody burns where they stood.
- Joren's fight is won when everyone is down, even with all three stones quiet.
- The voices rise at full health.
