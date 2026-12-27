# Session log, 2026-12-27: saving, loading and quitting

Work from the 2026-12-27 codebase audit. Spec: `docs/save_and_session_v1.md`.

## Built

- Save files: a pair written together, damage told apart from an empty slot, a
  moon backup with a Restore button, a migration chain (empty for now).
- An expedition is kept in the save and reopened where it stopped.
- Every quit saves, including the window's close button.
- The Menu decides by scene. Leave the Field replaces Return to Campus.
- One session reset for load, new game, delete and the title screen.
- Now saved: corruption's fractions and delays, castle modules, the outcome of a
  warfront outing. Echo names are rebuilt on load.
- Expedition: patrols keep their places after a negotiation, the caravan comes
  once, the home province stays the staging tile's, distant sites are revealed
  once, and aiming the table at another party no longer refills Essence.
- Threat rolls use a stable hash, so a restart does not reroll them.
- Stop settings for combat are kept in `settings.cfg`.
- Self-checks and the two CSV recorders run in debug builds only.

Audit findings covered: ARCH-01 to 07, 09, 13 and 15; INFRA-01 to 07, 09 to 14,
28, 29, 32 and 73; UI-01 to 04, 09 and 21; EXPED-03, 08 to 12 and 51; STORY-04;
NEGOT-12; STRAT-SIM-02 and 07. INFRA-10 is built one way and needs a ruling.
INFRA-14 has the moon backup and no export or manual save. INFRA-29 has no file
size cap for debug builds.

## Checked

Compiled: yes, debug and release. Run: yes, headless, in separate processes that
closed and reopened the game on the field map, inside a site fight, on the card
reward screen, at a negotiation, in an ambush, in a broken negotiation's fight,
and after a loss. `--verify-saves` passes. The Load Game list and the Menu were
looked at in screenshots. The headless campaign suite and the smoke fights ran
without errors, and 2 of 4 campaigns ended in a lost timeline (4 of 4 on the unchanged branch).

## Still to verify in the game

- Closing the window on Windows and on the Mac (Cmd+Q too).
- The message when a save cannot be written.
- An overthrow fight closed part way, and a warfront outing closed at its end.
- Aiming the scrying table between two parties in the field.
- Balance: corruption now advances for players who quit often. It lost its
  progress on every restart before, so it will feel faster.

## Rulings needed

- A fight closed part way starts again with nothing lost. Should it count as a
  loss instead?
