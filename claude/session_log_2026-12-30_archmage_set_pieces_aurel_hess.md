# Session log, 2026-12-30: archmage set pieces, Aurel and Hess

Spec: `docs/archmage_set_pieces_v1.md`, sections 3.3 and 3.5. These are the last two of
the seven fights. Every archmage now has a set piece.

## Built

- **Aurel Pendry, the Fractured Observatory.** Cross the star gate, then break three
  lenses within 5 rounds. While they stand your cards cost 1 more mana, deal 2 less
  damage a hit, and reach 1 tile less. Aurel keeps the note of every lens left, and marks
  one card in the wizard's hand each turn, which costs 1 more until it is cast.
  `CombatManager.SetPieces.Notes.cs`, `Data/SetPieces/aurel.json`.
- **Hess, the Oldgrowth Forest.** Four of the Watching Pack hunt you on the road. Then
  three heart-roots spread living ground 1 tile further each round, and enemies on it
  heal 2. Destroying a root kills its ground, and fire burns it. Hess does nothing until
  she is damaged, and each root left heals her 2 a round.
  `CombatManager.SetPieces.HeartRoots.cs`, `Data/SetPieces/hess.json`.
- **Shared.** `SetPieceState` gained `Noted`, `Ring` and `Awake`. No new saved types. A
  task that stands on the board carries its own name, so the three roots can be told
  apart, and a destroyed task is no longer listed among the honored dead.
- **Cards.** One card can now cost more (`GameState.AddCardSurcharge`), through the same
  record as a discount on one card. Every range check asks `ReachBonus`. A card's hit is
  reduced in `Unit.ApplyDamage`, so the damage preview shows it.
- **Growth.** `GrowthManager` keeps a heart-root's ground as Saplings, and `Wither`
  clears what one unit owns. Druid growth is unchanged.
- **Ground.** New fights `three_lenses` in `fractured_observatory.json` and `heart_roots`
  in `oldgrowth_forest.json`. Existing fights in both places are unchanged.

## Checked

Compiled, run headless, and photographed on a software renderer. Not played by hand.

- `tools/build-check.sh` ends in exit code 0.
- `--verify-saves`, `--verify-maps` (walks all seven set pieces), `--verify-moments`,
  `--verify-cards`, `--verify-cipher`, `--verify-enemy-field` and `--verify-card-fit` pass.
- Drills: 30 checks for Aurel and 22 for Hess, each with two schools, all passing.
- `run.py set_piece`: 127 of 128 cases completed. The other is the Ondria drill that the
  engine sometimes ends with leaked resources, after its checks have passed.
- Both fights saved and reopened after every action (`--moments reload`) end exactly as
  they do without reopening.
- Headless fights, starter deck, no gear, strengths 1.0 and 1.3:
  - Aurel: 14 of 16 won, in 10 to 15 rounds.
  - Hess: 16 of 16 won, in 10 to 18 rounds. Probably too easy for a geared party.
- The `circuit`, `moments`, `druid` and `adept` suites finish without errors.

## Not done

- Nobody has played either fight by hand. No new models or music.
- The marked card has no mark of its own in the hand. Its price is higher, and the log
  and the objective line name it.

## To verify in the game

1. Title screen, Battlefield Playtest, template `aurel_lenses` or `hess_heart_roots`.
2. Aurel: do you notice which card is marked, and does it change what you cast?
3. Aurel: are three weaker cards at once interesting, or only slow? Force is the harshest
   with a starter deck.
4. Hess: is the outlined living ground easy to see on the grass?
5. Hess: do you use the wait to set up, or does it feel like an empty round?
6. Frame rate in the forest valley (about 330 tiles).

## Rulings needed

Chosen here, easy to change:

- The notes begin in stage two, not from the first round as Cael's wards do.
- A card that already costs the wizard's full mana cannot be marked, because its price
  could not rise.
- Marks stay on cards for the whole fight, so a long duel gets dearer.
- Heart-roots heal on their own ground too, so chipping at one from far away is slow.
- Burned ground does not grow back in that fight.
- Hess waits for ever. The 2 units with her do not.
