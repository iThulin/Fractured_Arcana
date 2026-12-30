# Session log, 2026-12-30: the Eternal Academy, looks and tuning

Spec: `docs/eternal_academy_v1.md` section 17. This session built work package 7.

## Built

- **A model for every building and landmark**, in simple shapes, with a look for each tier.
  All of them shared one model before. `tools/generate_campus_buildings.py` writes them.
- **Project states on the map**: stakes, scaffolding, the finished shell without its crown,
  and the ruin of a destroyed building with its name.
- **Names at the foot of their own building.** They used to float above it and were read as
  the name of the building behind.
- **A `purse` playtest** that measures what a guild earns. The numbers are in section 17.

## Checked

Compiled, and run headless. The screens were photographed. Not played by hand.

- `bash tools/build-check.sh` ends in exit code 0.
- `--verify-campus-projects` has a new part, `FA_PART=looks`. It checks that every building
  and landmark has a model for each tier, that no tier repeats another, that none reaches
  past its ground, and that the stakes, planks and ruin appear. All its parts pass.
- `--verify-saves`, `--verify-moments`, `--verify-cards`, `--verify-maps`, `--verify-cipher`,
  `--verify-enemy-field`, `--verify-card-fit`, `verify_content.py`, `verify_negotiations.py`
  and `verify_finale.py` pass.
- Playtest suites `smoke`, `campus`, `expedition` and `moments` pass. `guild` case 1 of 4
  stops at the 40 round limit, as before.
- In `quests`, the engine crashed while closing in one case of 4. It happened to a different
  case in the run before. The same suite then ran 20 times over without it. The cause is not
  known.
- Two of the playtest runner's own 31 unit tests fail (`test_balance.py`). They fail the same
  way on `combat/c3-posts` without this work: the archived reference lacks the `drill` option.

## Not done

- Sound: Magos put it off on 2026-12-27.
- Finished models. A finished one can replace any scene (section 17).
- The short campus introduction after the first return (section 12).

## To verify in the game

1. Can you tell the buildings apart from the usual city view, without reading the names?
2. Does the frame rate in the city hold on the Mac? It cannot be measured in the cloud.
3. Are the names easier to match to their buildings now?

## Rulings needed

1. **Materials without fighting.** A guild that avoids fights brought home none, so it cannot
   build. Nothing was changed. Magos has been asked.
2. **Roof colours by kind of building**: red for the guild's own halls, blue for study, green
   for the outside world, school colours for the seats. Chosen because the city camera looks
   down on roofs more than walls.
