# Session log 2026-11-03: knowledge ladder L4b1, talk and false rumors

**Asked:** "ok everything passes the test. we can continue", after O3b and O3c played clean. Next in the build order (D140): L4b, before the arc's chapter III.

**Decided** under the standing delegation: D212 to D222. The design is section 14 of `docs/knowledge_ladder_spec_v1.md`.

---

## What happened

- **Read:** the ladder spec (4.2, 4.6, 5, 10), `LeadService`, `Lead`, `CampSight`, `ExpeditionAnchors.ParkCastleAt`, `WorldAtlas3D` (the city view's entry, `AddLeadRings`), `CityServicesHost`, `ExpeditionManager` (the arrival, the Seat and Settlement case, the 3D view's feed) and `ExpeditionWindow3D` (markers and lure columns).
- **Found:** a settlement's view opens from anywhere on the world map, so "once per city per lunation" on opening it would be one free rumor per known settlement per lunation. Talk is heard where the guild is instead: a camp beside a settlement, or a party walking into one (D213).
- **Found:** settlements have no names yet, so a record per settlement could not be read ("Dustreach Town" twice). Reliability and the record are the kingdom's (D215, D218).
- **Split L4b in two** (D212). L4b1, written now: city talk, false rumors and their search, the record, and the field's ring. L4b2, next: companions' leads with each companion's line, and `RevealPois` outside a sortie.
- **A name clash, caught before writing:** the spec's per-source record would have been a class named `LeadSource`, which `IntervalStore` already uses as a string constant. It is `LeadRecord`.
- **Written** to the Mac over O3b and O3c, still uncommitted.

---

## Written to the Mac (uncommitted)

The files and blobs are in spec section 14.4: ten changed files and one new one (`LeadRecord.cs`). With O3b and O3c, 18 paths are now uncommitted over `00f7cbb`.

Checks:
- applied by a blob-checked script to the staged Mac copies, identical with the scratch results;
- written from a fresh output path, and every file hash-verified on the Mac;
- both em dash greps empty there; LF only; no git locks;
- the C# lexer passes on all eleven C# files;
- added lines are ASCII apart from the codebase's box-drawing section rules, with no banned words.

Not checked: a compile (no .NET here). The calls the new code makes were read in the tree first: `CouncilQueries.BuildingTier`, `CityExploreService.CityId`, `TerrainClass.IsWater`, `WorldData.Disc` and `Settlements`, `KingdomState.DisplayName` (a class), `ScryInbox.Post`, `ExpeditionWindow3D.TileOrigin` and `TileHeight`, and `Label3D`'s wrap settings (as the atlas uses them).

---

## Rulings

- D212. L4b comes in two passes; L4b1 now, L4b2 (companions, RevealPois) next.
- D213. Talk is heard where the guild is: a camp within 3 tiles of a settlement's center, or a party walking onto it. Towns talk; the home never does.
- D214. Once per settlement per lunation, twice with a Courier Station at tier 2, about the nearest undiscovered wild place within 15 tiles.
- D215. Reliability is the kingdom's, for the reading: sound half the time, mixed three in ten (false one in three), idle one in five (false one in two). About one rumor in five is false. No hint before the record in v1.
- D216. A false rumor is an empty ring, named in a true rumor's words, on unexplored wild land 3 to 15 tiles out. `Lead.IsFalse`.
- D217. Running a rumor down: stop on its center in the field, or camp where the whole ring is in sight.
- D218. The record is the kingdom's (`LeadRecord` on `CycleState.LeadRecords`), shown with every rumor from it.
- D219. The notes: "Talk in {kingdom}" when heard; "A lead came to nothing" when searched empty; the record in both and in "A lead held true".
- D220. The field's ring, in 3D: a faint ring, a mark at its center, the words over it. Not in 2D yet.
- D221. Debug: Hear the Nearest Talk, Hear a False Rumor.
- D222. Placeholder copy for the copy pass.

Next free number: D223.

---

## Next

1. Build and play L4b1 on the Mac (the test is in the report), then commit O3b, O3c and L4b1 together, with `IntervalStore.cs.uid` and `LeadRecord.cs.uid` when Godot makes them.
2. L4b2: companions' leads and `RevealPois` outside a sortie.
3. O4.
