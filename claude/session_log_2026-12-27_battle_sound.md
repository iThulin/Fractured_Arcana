# Session log, 2026-12-27: battle sound

Spec: `docs/battle_sound_v1.md`. Based on `combat/c3-posts` at 26f6c86.

## Built

- `SoundManager`, 30 sounds in 58 files, and the script that makes them.
- Sounds for drawing, picking up, playing and refusing cards; walking, shoving
  and teleporting; swings, shots, hits, armor, shield and death; ten kinds of
  spell; healing and guarding; both turns, victory and defeat.
- An Effects Volume slider in Settings, next to Master Volume.

## Checked

- Compiled with no errors.
- Fights played by the headless player with a display on, recording the game's
  own audio: the expected sounds play, the mix peaks near -4 dB and nothing clips.
- The smoke suite gives the same results as before the change.
- `--verify-saves`, `--verify-cards`, `--verify-cipher` and `--verify-moments` pass.
- The 11 `moments` fights end the same when closed and reopened after every action
  as when played straight through.

## Not checked

- Nobody has listened to it. Magos plays a fight and says what sounds wrong.
- Quitting while a sound plays makes Godot print a few "resources still in use"
  lines. That is the engine closing before its sound thread lets go. It is
  harmless.

## Rulings needed

- Which sounds to keep, change or replace with recordings.
- Whether every footstep should be heard, or only the first and last of a walk.
