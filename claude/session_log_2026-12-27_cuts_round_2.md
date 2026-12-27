# Session log, 2026-12-27: cutting unused code, round two

Finishes the Cut list of the 2026-12-27 audit: the larger leftovers that waited
for the bug-fix pull requests. On top of `combat/c3-posts` with pull requests 3
to 12 merged.

## Built

- **Castle sortie.** The last code of the old castle expedition is gone: its
  move, camp and repair rules, its attack branches and its story outcomes. An
  old save that was frozen in the middle of one still closes it on load.
- **Expeditions.** Road following, sighting halts, the classic exploration
  switch and the spell rules from before the field are gone. The hidden 2D hex
  map no longer draws anything. Its grid stays, because it is the pathing layer.
- **Strategic map.** The hidden 2D map under the 3D atlas is gone: layers,
  camera, colours and tokens.
- **Campus.** The campus map tab, the tab bar, the building list, the Expedition
  panel and the guardian fight are gone. `CampusScreen` shows one panel at a
  time, opened from the city.
- **Wars.** The rules that fought over a whole kingdom at once are gone. Every
  front contests a province. An old save's front with no province to contest is
  closed with a line in the news.
- **Cards and combat.** 17 effect names, 6 conditions, 2 targeting names and 5
  summon kinds that no card, item, unit or glyph uses. The old priority system
  and the "redirect all" rules. Their entries in the card schema and the card
  checker went with them.
- **Saves.** `OwnedCard.Grafts` and `GrimoireState.ActiveBeacons` are gone.
  Nothing wrote to either. Old saves that hold them still load.
- **Small members.** 29 `Reload` and `ClearCache` methods nobody called, and
  the helpers and theme colours that only the code above used.

One visible fix came along: a city's name now stays in the expedition's tile
readout. A second copy of that code used to overwrite it every frame.

## The audit was wrong about

- **COMBAT-A-26.** 13 of its 19 "unused" summon kinds are in use. The cards
  spell them with capitals (`Spirit_Wall`, `Revenant`), and the audit searched
  in lower case.

## Kept on purpose

- The Waystone code. Only the castle could raise a Waystone, so nothing starts
  one now, but its castle modules are planned.
- `and` and `not` as card conditions: no card uses them yet, new ones may.
- Cast counts on cards (CAMPUS-40): the upgrade screen still reads them.
- The unread castle quirks in `CastleTypeDef` and the crew stations: planned.
- The legacy combat map generator and `CharacterStagingPreview`, and the
  standalone preview of `ExpeditionWindow3D.tscn` (see the ruling below).

## Missing features found on the way

- Two map attunements show the player nothing. Chronomancer's Foreboding and
  Enchanter's True Names only drew patrol arrows and names on the hidden 2D map.
  They need drawing in the 3D view.
- A Waystone cannot be raised by any means the player has.
- The city's building card does not say what the current or next tier gives, or
  what a blighted building does. Only the unreachable campus tab did.
  `BlightedForms.Describe` still holds the text.

## Rulings needed

- Are `CharacterStagingPreview` and the standalone preview of
  `ExpeditionWindow3D.tscn` still used? Both only run when opened alone in the
  editor. They are kept until answered.
- How should a party raise a Waystone now that the castle does not sortie?

## Checked

Compiled, and run headless only. The pull request lists the results. Nobody has
looked at it on a screen.

## Still to verify in the game

- The strategic map: borders, routes, fronts, the lenses, sending a party out,
  and the end of a year.
- An expedition: hover text, moving, patrols, roamers, spells and their target
  highlights.
- The city: each building opens its panel, and closing returns to the map.
- A battle against ranged enemies, and one Enchanter and one Chronomancer hand.
