# Provinces 11: slice PV5, the party works from the castle's province

Status: built 2026-11-05 on its defaults (PR80 to PR85) and applied at 17:31, uncommitted, on top of PV6. Built without a ruling pass or a gate, as Magos asked at 16:53. Section 10 of docs/provinces_v1.md set the direction (X2: the 3D window is for small places).

## 1. The case against, first

- **The slice does not do what section 10 says first.** Section 10 retires exploring the wide map tile by tile, "pending the Resolve-from-Camp A/B result". That A/B has never run, so this slice keeps the stride (PR84) and builds only what does not depend on it: the castle as the party's base, and surveying at province scale. If the A/B says retire the stride, that is a later slice.
- **Province-scale survey may empty the exploration game.** Charting the castle's province and the ones beside it, and sighting every place in its own province, wherever it stands, gives away much of what striding used to find. That is the direction section 10 ruled ("a province is Charted when the castle stands in or beside it"), but it removes a reason to stride before the stride is retired.
- **Faster roads favour sitting near the castle.** A tile a day within the castle's reach against four beyond makes the castle's province the obvious place for the party to work. That is the intent (the party works from the castle's province), and the cost is that distant sites become relatively dearer.

## 2. The rules (PR80 to PR84)

- **The survey (PR80, PR81).** Wherever the castle comes to stand (a march, a leap, a retrace) and at each new moon, every unseen tile of its province and the provinces beside it is Charted, and every place of its own province not yet on the map is Sighted, as a held province's places are (PR47): never a Veiled Concord node, nothing under Classic Exploration. One line of news says what it found.
- **The castle's roads (PR82).** Within the castle's reach (its province, the ones beside it, and the ones beside a forward camp, the font's reach of PV4), a party on foot walks a tile a day instead of four. Each step goes at the pace of the tile it leaves; the move's confirm counts the days that way.
- **The forward camp is a waystone (PR83).** A party can step through to the forward camp (Deploy Waystation) as to the castle, the dock or a raised waystone.
- **The stride stays (PR84).** The 3D window's stride across the wide map is unchanged until the Resolve-from-Camp A/B is run and ruled.
- **What the player sees (PR85).** The party's move notice and confirm say a tile a day on the castle's roads; the frontier news reports each survey.

## 3. As built

Applied through `Claude outputs/provinces_pv5/apply_provinces_pv5.py` (dry run, run, a second run refused; both em dash greps empty).

| New file | Blob | What it carries |
|---|---|---|
| Scripts/Systems/Strategic/CastleReach.cs | 3f223bc | The reach, the roads' pace, the days along a walk, the forward camp, the survey |
| Scripts/Systems/Verification/ProvinceSaveAssert.Reach.cs | a777dec | The asserts |

| Edited | Blobs | Change |
|---|---|---|
| FieldMarch.cs | 0a462ce, 527408d | DaysTo and StepDay read the roads; the forward camp is a waystone; StepToward internal |
| CastleManeuvers.cs | 74cf756, 9b1ea3a | A move and the new moon survey |
| StrategicView.cs | 60d0296 (from 744df6b) | The party's notice and confirm |
| ProvinceSaveAssert.cs | 78997b3, 25772f3 | AssertAll runs the PV5 asserts |

**The asserts** (two lines): **Castle roads** (a tile a day in the castle's province and the ones beside it, four beyond; a walk within the castle's province takes a day a tile, one that leaves the reach longer but less than four a tile; the forward camp is a waystone a party at the castle can step through to); **Survey** (with the castle in Southeast Fields and the map unseen, that province and the ones beside it are charted and its places sighted while Northeast Weald stays unseen; a march into Southeast Fields surveys it).

## 4. Gate PV5 (whenever Magos tests)

1. Assert Round-Trips: the two PV5 lines PASS.
2. March the castle into unseen country: the news says the lens surveyed the province and the ones beside it, and they are charted.
3. Move a party within the castle's province: the confirm counts a day a tile. Deploy Waystation, then step a party through to the forward camp.

By eye: the party works from where the castle stands, and the castle's position decides what the party can reach this lunation.

## 5. Not in PV5

- Retiring the stride, and resolving sites from the map instead of the 3D window: after the Resolve-from-Camp A/B.
- Province-scale rumours (the knowledge ladder on provinces): PV8.
