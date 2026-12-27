# Session log, 2026-12-27: cutting unused code, assets and docs

Works through the Cut list, the docs sheet and the broken tools from the
2026-12-27 audit, on top of `combat/c3-posts` at 958e980.

## Built

- **Art.** `Assets/` went from 139 MB to 14 MB. Source files (Blender, large
  originals) moved to `art_source/`, which Godot ignores. A fresh import now
  finishes in one pass without Blender installed. Git history is unchanged, so
  a full clone is the same size as before.
- **Tools.** `verify_content.py`, `verify_negotiations.py`, the glyph cipher
  check and its reference files work again. `verify_flags_and_quests.py` was
  broken and is gone; `verify_content.py` covers its checks.
- **Docs.** 15 spent docs deleted, 21 superseded ones moved to
  `docs/archive/`, links repointed.
- **Code and data.** About 400 unused members, plus: the standalone overworld
  region generator, legacy negotiation terms, the combat stance row and deck
  popups, hidden debug buttons, unused unit bars, the village terrain kit,
  debug units, path drawing for spells, castle movement modifiers on
  expeditions, and the hidden weather cloud planes.

## Rulings by Magos, 2026-12-27

- The Standing Orders tutorial stays and gets finished later.
- Espionage and the council stay in development. No freeze.
- The six wip cards stay as they are: repulsor_ring, undertow, backdraft,
  nettle_bed, cinder_cone, conductors_baton.
- Git history is not rewritten. The old textures stay in it.

## Rulings needed

- Are `CharacterStagingPreview` and the standalone preview of
  `ExpeditionWindow3D.tscn` still used? Both only run when opened alone in the
  editor. They are kept until answered.

## Left for later

- Cuts inside classes the three bug-fix branches are editing: the 2D strategic
  and hex views, the castle sortie, classic exploration, the spell rules from
  before the field, whole-kingdom wars, the campus map tab, grafts, cast
  mastery, the legacy combat map generator, crew stations, and the campus
  expedition panel and guardian fight.
- The unread castle quirks in `CastleTypeDef` stay: they name planned features.
- Code still cites `docs/enemy_combat_integration_v1.md` and the
  `convergence_finale` v2 and v3 specs, which are not in the repo.
- `.vscode/launch.json` points at an old Godot 4.4.1 path.

## Checked

Compiled, and run headless only. The pull request lists the results. Nobody
has looked at it on a screen.

## Still to verify in the game

- A battle: health bars, the hand, the draw and discard counts, terrain colours.
- An expedition: the party token, spell target highlights, weather fronts.
- The campus, a negotiation and the new game screen each open and close.
