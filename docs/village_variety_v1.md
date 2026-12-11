# Village variety v1

Follows `docs/place_first_maps_v1.md` and `claude/session_log_2026-12-09_pf1_village_place.md`.

## Rulings (2026-12-10, all at Claude's defaults)

- **VG-R1 Order.** Several fights from the one authored village first. A village generator after.
- **VG-R2 Same site, same village.** A generated village is seeded from its overworld site, so a return visit (and Millford) is the same place.
- **VG-R3 First generator plans.** Single street, crossroads, a green with streets off it. (Superseded by step 3.)
- **VG-R4 The authored village stays**, as the generator's fallback and as the pattern for story places.
- **VG-R5 Who picks the fight.** The objective picks from the fights that suit it. The map's seed picks among ties.

## Step 1: three fights from the authored village (built and played)

`street_to_square`, `up_the_lane`, `hold_the_square` in `Data/Places/village.json`. A fight carries `suits` (objective kinds) and its own `walls` and `props`. A recipe that names a place and no fight takes one that suits the objective (`HexGridManager.PlaceObjectiveKind`, set by `CombatManager`). Templates: `occupied_village` (reach) and `village_square` (hold for 6 rounds), weight 2 each. Recipe `village_authored` is the hand-drawn village by name.

## Step 2: first generator (built and played, replaced)

One skeleton: a street through a centre, a lane square across it, one landmark. Three plans (green, market, crossroads). Magos, 2026-12-10, from five screenshots: "They are distinct, but feel too similar. You can obviously tell they are a consistent generation pattern, every map has the main road and a side road coming in at 90 degrees, with one monument."

What stays from step 2: recipe `village_place` with `"place": "generated:village"`; `PlaceSiteSeed` (from `EncounterRouter.SavedCombatHexCoord`; 0 in the launcher, so every launch differs); `PlaceFightWorks`, the check run on coordinates before a fight is built; 6 attempts per seed, then the authored village.

## Step 3: streets meeting at a centre (2026-12-10, not compiled or run by Claude)

Applied directly to the checkout on `combat/c3-posts`, uncommitted. `VillageGenerator.cs` rewritten.

### Format changes

- **Strip areas.** `"strip": { "points": [...], "width": w }`: everything within half the width of a line of points. A street that bends or runs at an angle is one strip.
- **A fight's middle.** `"middle": [x, y]`: the ground between the two sides when it is not the point half way between them. `GetMidpoint` answers with it between the two layout anchors, so the `midpoint` token, a reach fight's enemy seat and a hold zone all sit on it. One patch in `HexGridManager.cs`.
- The layout axis of a place's fight is now worked out from where the two sides stand (`HexDirection.Pick`), not taken from `facing`.
- `PlaceFightWorks` also treats water as blocked and sets aside a fight whose far end is under 10 tiles' walk.

### What a village is made of

| Part | What is rolled |
|---|---|
| Plan | bend 3 in 10 (the street turns 60 degrees at the centre), fork 2 (three arms at 120), tee 2 (a third arm joins at 60 or 120), cross 2 (four arms, skewed), street 1 |
| Turn | the whole village is turned to one of six directions |
| Arms | street (5 m paved) or lane (4 m). An arm may bend once, 60 degrees, 14 to 21 m out, never toward another street. About 1 arm in 4 bends |
| Centre | a bare junction, or a round green or paved square of radius 8.5, 10.5 or 12.5 |
| Lots | cottages, houses, long houses, barns; ruins (6%, or 45% in a burnt village, 1 in 5); 2 in 5 set back behind a fenced yard, half of those a few degrees off square; a thin village (1 in 4) leaves gaps |
| Landmarks | none, one or two: church, inn, tower, ruined chapel, on the centre's rim in the widest gap between arms, or heading an arm |
| Stream | about 1 village in 4: water 3.4 m wide across one arm 5 to 9 m out from the centre, the street carried over it (a bridge 3 tiles wide) |
| Greenery | a pond or a great tree on some greens; 4 to 8 copses behind the houses |

Buildings are placed by trying a spot and refusing it when any of it is on a street, in the centre, on the stream or within 0.6 m of another building.

### Fights

- `armA_to_armB`: in by one arm, through the centre, out by another. Up to four per village, in a rolled order. Suits reach and annihilate. The middle is the centre. Arms the fight leaves out are barricaded at their mouths. Most turn a corner.
- `stand_A_B`: the centre and the mouth of every arm. The two sides start in the two arms that point most nearly opposite ways. Suits hold_zone, survive, slay, protect.

### Simulated, not measured in the game

A Python copy of the generator and of the checks, 200 seeds, every fight of every village: none failed a check. Boards run from 199 to 440 tiles; the walk to the far end from 12 (a stand) to 29. Up to 7 open tiles on a board can be cut off behind props; they are small pockets and no side is seated in one. The copy proves the layout rules, not the C# file.

### Known limits

- Flat ground still. Buildings are still the same blockout shapes and colours.
- Streets are straight between the centre and a bend, and every village still has one centre that every arm meets at. No village without a centre, no two centres.
- The camera does not turn with the fight, so a fight may run across or down the screen.
- A fence follows the front row and the centre's rim; where it crosses open ground at an angle it can have gaps.
- Water on the board comes only from the stream and a pond. Whether a narrow diagonal stream draws well is untested.
- Template history is by template id, so two village fights can follow each other.

### To verify in the game

1. Build. Launcher, both village templates, many launches. The log names the plan (`a village on a bend`, `at a fork`, `where a road joins`, `a crossroads village`, `on a street`) and the fight.
2. A village with a stream: the water draws, the bridge can be walked, nothing stands in the water.
3. A fight that turns a corner: the enemy in a reach fight starts at the centre, the barricade is at the far arm, arrivals come from behind the party.
4. Recipe `village_authored` still gives the hand-drawn village, all three of its fights.
5. From the overworld, the same tile gives the same village twice.
6. No `[Place] ... set aside` lines in normal play; if there are, send the seed.
