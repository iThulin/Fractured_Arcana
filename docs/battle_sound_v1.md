# Battle sound v1

Date: 2026-12-27
Status: built. Measured from recordings of real fights, not yet judged by ear.
Magos is the ear: nobody else on this can hear the result.

Scope: sound effects for one battle, a volume slider for them, and a way to swap
any sound for a better one. Menus, the map, weather and music come later.

## 1. How it works

- `SoundManager` (autoload, `Scripts/Systems/Audio/`) is the only thing that
  plays effects. Callers name what happened: `SoundManager.Play(SoundCue.Hit)`.
  It is a new manager because no existing one outlives a scene change and owns
  sound: a fight's last sound has to carry on while the fight's scene closes.
- Most calls are in `CombatPresenter`, which already replays casts, hits, deaths
  and moves in order. A sound is therefore heard when its picture is seen, not
  when the rules resolved.
- Healing and new shield or armor have no event of their own. `Unit` compares
  what its health bar is about to show with what it last showed, so every
  present and future source is covered.
- A spell's sound is chosen in the same order as its colour (`VfxLibrary`):
  the card's style, its element, its school, then plain.
- `default_bus_layout.tres` holds two buses, Master and Effects. Effects has a
  limiter, so a crowded moment cannot distort. The sliders are in Settings
  under Audio, and moving one plays a hit at the new level.

## 2. Rules it keeps

- Sound never changes a fight. It uses its own random numbers, plays nothing
  during a card preview (`CombatSim`), and does nothing in a headless run.
- Nothing about sound is saved with a fight. The two fields on `Unit` are
  `[NotSaved]`.
- The same cue twice within 45 ms plays once.
- Healing and guarding are silent for 0.4 seconds after a turn begins. Armor and
  shield run out and come back in that instant, which would open every turn with
  the same sound.
- A hit is heavy from 30% of the victim's full health.

## 3. The files

`Assets/Audio/Battle/<cue>_<take>.wav` or `.ogg`, takes counted from 1, at most 8.
The cue is the `SoundCue` name in snake case. To replace a sound, put the new
file there under the same name. To add a take, use the next number.

Every file is made by `tools/generate_battle_sounds.py`, from maths alone, so
none has a licence. It also sets each sound's loudness. **A sound from anywhere else must be
listed here, with its author, licence and address**, and its cue added to
`RECORDED` in the script so that it is not overwritten.

| Sound | Source | Licence |
|---|---|---|
| all 58 files | made by the script | ours |

## 4. Changing how things sound

- Too loud or too quiet: the last number on the cue's line in `CUES`, in dB. Three
  is a clear step.
- Wrong character: the function named on that line.
- Then run the script and let Godot import the files.

## 5. Open

- Which sounds to keep. A recorded sound will probably beat a made one for cards,
  footsteps and steel. Kenney's packs (kenney.nl, public domain) are the first
  place to look.
- Glyphs, statuses, element reactions, summons and map events have no sound of
  their own yet.
- The negotiation portrait's voice still plays on Master.
