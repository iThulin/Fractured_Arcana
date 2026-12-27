# Session log, 2026-12-27: saving a fight or a negotiation where it stops

Asked for by Magos, with a one-time exception to the limit of two new save types a
session. Spec: `docs/scene_moment_v1.md`.

## Built

- A fight is saved after every finished action, and at End Turn. A load comes back to
  it with the same dice, so the enemy turn plays out the same way.
- A negotiation is saved after every play, up to and including its receipt.
- The save is a third file per slot, about 170 KB, written in 10 to 30 ms. The pair of
  save files is untouched by it.
- `StateGraph` records the live objects themselves, private fields included, so a new
  field is saved without anyone listing it. `[NotSaved]` marks what is only drawn.
- The result of a fight that was not on an expedition is kept until it is paid.
- The card reward offers the same cards after a reload.
- Outside fights, what changed is written half a second after the last click, so a power
  cut costs at most the last thing done.
- When a new version of the game cannot open a saved fight, the player is told and goes
  back to the last full save, from before the fight.

Changed on the way: draws that only decide looks no longer use the rules' random stream,
a map that a launcher builds in memory is kept with the fight, two lambdas became named listeners so they can be saved, and the count of siege roles
given out is a number of its own.

## Checked

Compiled: yes. Run: yes, headless.

- `tools/combat_playtest/run.py moments`, eleven maps with every school, played once
  straight and once closed and reopened after every action. All eleven end the same,
  action for action. In `village_push` one enemy carried another number in its name
  (Ranger, Ranger2) and nothing else differed. Two ordinary Necromancer fights and one
  smoke fight end the same too. The scripted Necromancer drill cannot be reopened half
  way, since the script itself is not part of the fight.
- `--verify-moments`: four negotiations closed after every play, a won field fight and its
  card reward, a fight from the strategic map, a step on the field map, and a castle
  defence, an exam and a Convergence fight in deployment. All pass.
- `--verify-saves` passes with the new `SceneMomentAssert`.
- A fight and a negotiation were killed without a save in one process and opened in
  another, and looked at in screenshots before and after.
- `--verify-cards`, `--verify-maps`, `--verify-cipher`, `--verify-enemy-field` and
  `tools/verify_finale.py` pass, the smoke, campaign and expedition suites complete, and
  the release configuration compiles.
- One reopened run of `village_square` won its fight and then crashed inside Godot while
  the process was closing, after 41 reopenings in it. A repeat did not crash. The game
  reopens a fight once per start.


## Not done

- The Sundering's staged fight starts again from its beginning.
- A page with an open choice on the field map is still reopened, not saved half way.
- A remark of the Register's that was open when the game closed is not shown again.

## Still to verify in the game

- Quit from the Menu, and pull the plug, in a fight on Windows and on the Mac.
- Whether the write after a click can be felt. It is 10 to 30 ms in a fight and about
  100 ms on the maps, measured on a slow machine without a graphics card.
- A castle defence, a declaration exam and a Convergence fight closed in a later round.
  They were reopened in deployment only.

## Rulings needed

- Reloading cannot reroll the dice, but a player can still quit, reload and play the
  same moment differently. That is not possible past End Turn. Left as it is.
