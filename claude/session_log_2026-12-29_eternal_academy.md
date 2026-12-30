# Session log, 2026-12-29: the Eternal Academy, first playable version

Spec: `docs/eternal_academy_v1.md`, from Magos's design document of the same day.
This session built its work packages 1 and 2.

## Built

- **The founding purse.** The first timeline's grant builds, later grants do not.
- **Projects.** Deposits that outlive the timeline, one proof, one free finish.
  Expanded Stacks, Drilling Yard and Relight the Refectory run on them.
- **The field.** A marked site for the pinned project, a guarded original, a copy, a
  scholar in a settlement, and cargo that is lost with a failed expedition.
- **The relief drill**, a two-round practice fight from the Training Grounds.
- **The Refectory's meals.**
- **Ruins** keep their tier and are rebuilt in place.
- **Scaffolding** on the map, the project card, the Grand Hall's list, and the end of
  timeline page.
- Fixed on the way: slot prices and the disenchant bonus grew with every recount of
  the buildings.

## Checked

Compiled, and run headless and on a software renderer. Not played by hand.

- `tools/build-check.sh` ends in exit code 0.
- `--verify-campus-projects`: pays for the Library, pins it, walks to the marked site,
  wins the original, loses it on a failed expedition, wins it again, carries it home and
  finishes the tier. Fails and passes the relief drill on its real board. Finds the
  kitchen ledger and carries a meal. Closes and reopens the game on the way.
- `--verify-saves`, `--verify-moments`, `--verify-cards`, `--verify-maps`,
  `--verify-cipher`, `--verify-enemy-field`, `--verify-card-fit`, `verify_content.py`,
  `verify_negotiations.py` and `verify_finale.py` all pass.
- Playtest suites `smoke`, `campus`, `expedition`, `guild`, `quests` and `moments` finish
  without errors. The `campus` results are identical to the branch before this work.
- Not run: the talk with the scholar, the end of timeline page and the rebuild button in
  their real scenes. The rules behind the scholar's fee and the rebuild are asserted.
- Photographed: the project cards, the Grand Hall list, the marked site, its page, the
  drill, the meal page and the scaffolding. That found two faults, both fixed: the marked
  site had no name in the field, and the scaffolding was too tall.

## Not done

See the spec, section 12. No balance pass. Nobody has played it by hand.

## To verify in the game

1. Is the project card clear without reading the spec? It is on the Library's card.
2. Does the marked site stand out on the field map?
3. Relief drill: are two rounds enough with your own martials, and does the banner say
   what to do?
4. End a timeline with a half-paid project and start the next one. Is the deposit
   there, and is it clear why the new grant does not build?
5. Does the scaffolding read at the distance you pick buildings from?

## Rulings needed

The spec, section 11: what the meals heal, rebuilding out of the restricted grant,
and districts from the restricted grant.
