# Session log, 2026-09-25: increment 20, pass time plays the marches

Appended to `docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md` in the repo. Mirrored here.

---

# Increment 20: pass time plays the marches

Asked 2026-09-25: pass time should animate the tokens rather than jump.

**What was happening.** `PassTime` steps the days in a loop and then
`ReloadCurrentScene`, so a party that walked eight tiles was simply found
eight tiles on. The stepping was right; nothing recorded the walk.

**Built.** `PassTime` now records every party's tile before the first day
and after each day (`RecordTiles`, deduplicating days on which nobody moved,
so the record is one entry per tile stepped). After the days are done and
the save is written, `WorldAtlas3D.PlayMarches(paths, onDone)` walks each
party's piece along its record and only then reloads. Input is off for the
walk: the state is already advanced, and a click mid-walk would be an order
on a map about to be redrawn.

On the atlas, `BuildPieceMarkers` now remembers every node of each party
piece (body or banner parts, ring, figures) in `_partyPieceNodes`, keyed by
the new `PartyIds` list passed through `SetPieces`, so the playback finds a
piece by who it is and not by a list index. Labels are kept apart and hidden
for the walk: their position is re-derived on every camera move
(`ApplyLabelScale`), so tweening them would fight the camera. Each step's
target is the node's resting position plus the path's offset from its first
tile, so a piece fanned off the tile centre keeps its fan. Pace: the whole
pass fits in about two seconds, floored at a tenth of a second a tile.
`PlaceFigures` returns the figures it placed so they join the piece.

Not animated: the castle. Its march is instant by ruling (it relocates and
camps); nothing moves it during a pass of time. The HUD's day counter reads
the final day for the length of the walk, which is the day it is.

**In-engine confirm owed:** order a party eight tiles off, pass time: the
piece and its figures walk tile by tile over about two seconds, the label
reappears at the destination after the reload. Order two parties: both walk
at once, the shorter one stops first. Pass time with nobody moving: no
delay before the reload.
