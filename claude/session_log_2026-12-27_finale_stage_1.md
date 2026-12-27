# Session log, 2026-12-27: Convergence finale, stage 1

Spec: `docs/convergence_finale_v3_siege.md`, written and ruled today.

## Built

- The council votes. Each companion speaks for their own path, and the tally reads
  unanimous, majority or split.
- Dissent. Companions who lean another way and are below Trusted are named, still
  fight, and leave after a victory.
- The seventh light on Restoration. The most loyal companion with a finished arc stays
  in the Seal, or the wizard does. With the wizard, the ending offers only End This
  Timeline and says why.
- The path choice says who would leave on each path before the player answers.
- Fates for every companion, and the minutes of every past timeline. A timeline that
  ended with the wizard's fall had no line, so one was written.
- Leaving the guild (`CompanionRoster.LeaveGuild`). Gear goes back to the stores, and
  the companion cannot be hired or found again in that timeline.
- The Anchor starts the Fracture at 20 of 30 health without Aurel's annotation.
- `tools/verify_finale.py`: an automated run of the finale on each path.
- `ConvergenceState.Morale` and `FrontAssignments` removed (CF3-10). Nothing read them.

Closes STORY-17 and STORY-22.

## Not done

- Stages 2 to 4: Kassian, the Thresholds, and the powers.
- The ledger lines for morale and loyalty stay in the data until stage 4 builds the
  What You Carry In screen.

## To verify in the game

- The council panel with a full roster: it scrolls, and may be too long to enjoy.
- Whether the plain cost lines under the path choice spoil the seventh light scene.
- An unannotated Fracture: is an Anchor at 20 health still a fair fight?

## Rulings needed

- None for stage 1.
