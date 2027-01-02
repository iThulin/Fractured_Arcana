# Saving, loading and quitting (spec v1, 2026-12-27)

What the game keeps, when it writes it, and what a player gets back after
closing the game, a crash or a damaged file. As built.

## 1. The rule for the player

Closing the game never loses progress and never gets the party out of anything.
You come back to where you were. Pressing Quit, closing the window and Alt+F4
all do the same thing.

| You close the game | You come back to |
|---|---|
| On the strategic map or the campus | The same moment |
| On the field map | The same tile, with what the party carried, the patrols and the weather where they stood |
| With a site's page open and no choice made | The same page |
| During a fight or a negotiation | The same point in it, after the last finished action |
| On the card reward screen | The card reward screen |
| After a loss, before the map comes up | The loss, already counted |

A fight or a negotiation has its own file beside the pair: see
`scene_moment_v1.md`. Only when that file cannot be used (it was written by another
version of the game) does the fight start again from the beginning, and the player
is told.

## 2. Files

Each slot is a pair, `slot_N_ledger.json` (kept across timelines) and
`slot_N_cycle.json` (this timeline). `slot_N_info.json` is a small copy of what
the slot list shows, and is ignored unless it matches the pair.

- Both files carry the same `saveSerial`, one higher on every write. A pair with
  different serials was not written together.
- A write puts both new files down as `.tmp`, reads them back, then swaps them in
  one at a time, keeping the old files as `.bak`. Stopped at any point, one
  matching pair is whole.
- A read takes the main pair. If that does not read or does not match, it takes
  the newest matching pair among the main, `.tmp` and `.bak` files. If none
  matches, it takes the newest cycle and ledger that read at all.
- The first save of a new moon first copies the pair to `.moon`.

A slot is one of four things (`SlotCondition`): empty, ok, damaged, or from
another version. Only an empty slot can be founded over. A damaged slot offers
Restore when its moon backup reads. The damaged files are kept as `.damaged`
until the slot is deleted.

## 3. Versions and migration

`SaveManager.CURRENT_VERSION` stays 102. A new field with a safe default needs no
new version. Raise it only when old data must be rewritten, and add the step to
`SaveMigrations.Steps` in the same change: it edits the JSON, one version at a
time, before anything is built from it. `--verify-saves` fails if a readable
version has no step.

Saves from before 102 stay unreadable (ruled 2026-08-06).

## 4. An open expedition

- `CycleState.PlayingPartyId` names the party being played. The strategic map
  sends a load back to it (`SortieResume.Route`).
- `SortieState` already held the position and the spoils. `SortieDetail` adds the
  wizard's health, patrols, weather, spell effects, warded sites, pinned
  negotiations, the marked far places, Auspice marks and the caravan. The field map writes it with every save, through
  `SaveManager.Saving`.
- `SortieDetail.PendingKind` records a fight or negotiation the party was drawn
  into (a patrol, a broken table, an overthrow). A load starts it again. A site
  needs no record, because the party is standing on it.
- `SortieReturn` holds a finished fight's result until the field map has paid it.
- Every way into a fight or a negotiation goes through `LeaveForEncounter`.
- Setting out, coming back from a fight and reopening are told apart once, at the
  top of `ExpeditionManager._Ready`. Only setting out refills Essence, clears
  wards, seeds weather and reveals the distant sites.

Not kept: the composition shown by Identify, which is rolled again after a
restart.

## 5. Between guilds

Return to Title keeps the process alive. `SessionReset.Run` clears everything
static that describes a guild or its outing. Load, New Game, Delete and the title
screen call it. A new static of that kind is added there.

Progress that used to live in statics is now in the save: corruption's fractions
and delays (`CorruptionPressure`, `CorruptionDelays`) and castle modules. Echo
names are rebuilt on load.

## 6. Quitting

`GameExit` is the only way out. It saves what the scene allows and, if the write
fails, says so and asks before leaving.

The Menu's old "Return to Campus (forfeit run)" is gone. On the field map the
Menu has Leave the Field, which is the map's own button, with the same rules and
price.

## 7. Checks

`godot --headless -- --verify-saves` runs every save assertion and exits 1 on a
failure. `SaveFileAssert` covers this document.

## 8. Rulings needed

- INFRA-10: ruled by Magos on 2026-12-27. A fight closed part way goes on from the
  last finished action, with the same dice (`scene_moment_v1.md`).

## Field idle writes (2027-01-01)

During travel, both idle triggers share one checkpoint. At a safe stop the main thread captures the sortie, progression and a pair of immutable UTF8 buffers. A single worker writes separate .travel files and deserializes both from disk. It cannot inspect live game objects or publish a slot. The field polls for completion and the main thread promotes verified files through the existing .tmp and backup swaps. The live serial changes at publication. Explicit writes, slot changes and moon restoration take precedence. A newer dirty mark stays owed. A staging failure leaves the previous pair readable and the save dirty. An arrival checkpoint captures the unspent narrative site before opening its page, or the completed outpost after awarding its resources. It starts staging immediately. Closing the field waits for outstanding work. Rehearsal and scene moments retain the normal save path. No file format changes.
