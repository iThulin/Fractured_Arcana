# Field visual vocabulary: one channel per kind of thing (2026-11-11)

Accepted by Magos on 2026-11-11. The rule for every mark added from here on, placeholder or
final. Read with `docs/field_visual_pass_notes.md`.

**Why:** every new system had reached for a colour tint (seep wash, weather hexes, province
dots, castle aim), so six things competed in one channel and none read.

| What it is | Channel | Examples |
|---|---|---|
| A boundary you can cross | A line or wall | Province edge, seep edge, storm edge |
| An area with a rule | A pattern on the ground, not a colour | Seep, weather, held ground |
| A place | A shape or icon | Fight, stash, shrine, guard, vault |
| A state that is changing | Motion | Hunting, digging, a front drifting |
| Whose it is | Colour, and only this | Realm, guild, wilds |

## Built as placeholders (WG1, WG2, `ExpeditionWindow3D.cs`, untested at the time of writing)

- **Seep edge:** a whole wall, 2.2 high, along the border of the seeped province: a bright
  foot and a faint curtain (`RefreshSeepWall`, `SeepTile`).
- **Seep state:** motes rising from every tile inside it (`_seepMotes`).
- **Weather edge:** a low broken wall (half-width pieces, 0.9 high) in the weather's colour.
- **Weather area:** a pale hex on each tile inside, and one label per kind of weather with
  its cost (`RefreshWeatherGround`, `WeatherAtTile`).
- The old cloud plane is hidden.

## Known debts

- Weather still uses colour for "harmful or not" (red, blue). Under the rule that should be
  a pattern. The pale hex wash is also a tint.
- Site kinds are still colour only. Icons need drawn symbols and wait for the visual pass.
- The rain emitters and the old cloud planes are placed in the window's local coordinates,
  and the table is in world coordinates, so they have never appeared over the table.
- Strategic map: the seep is still a violet wash, and weather has no mark there.
- The province edge is still pale dots. It should become a thin wall of the same family.
