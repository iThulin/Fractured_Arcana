# Unfinished items in the live workstream (audit, 2026-12-11, revised)

Read-only audit of `combat/c3-posts` at `fe68139` (2026-12-10, "Upgraded to godot 4.8.stable.mono"). No code was changed. Ordered by the build order in `docs/current_state.md`: C10 and C11, then procedural combat (PC1 and after), then place-first maps (the village place, village variety, advancing fights).

Method: each spec and its session log were read in full. Claims of "built" were checked against the code by file and symbol search, not by a line-by-line review. Where a finding rests on a search that came back empty, it says so.

**Revision, same day.** The first version listed about 52 in-game verification steps and play gates as "not recorded". Magos confirmed on 2026-12-11 that all of them were played and passed, and that the notes were not carried into the repo. They are marked passed below on that word. This report is now the only record of those results in the repo. What remains open is code that is not built, known limits the specs list as unbuilt, and code-reading checks that a play test does not settle.

## 0. Build check

`tools\build-check.cmd` is a Windows script and the audit ran in a Linux container, so its mirror `tools/build-check.sh` was run instead. Both run `dotnet build FracturedArcana.csproj -c Debug -v minimal --nologo`. The .NET 10 SDK (10.0.116) was installed for it.

Result: **BUILD OK. 0 warnings, 0 errors**, on a clean checkout of `fe68139`. This covers only what is pushed; uncommitted work on the Windows or Mac checkout is not included. The comments in both build scripts still ask for the .NET 8 SDK while the project targets `net10.0` (already open in `current_state.md`).

## 1. Summary

| Stage | Code | Verification and gate | Open code gaps |
|---|---|---|---|
| C10 Work intent | Built (`8bc1cea`) | Passed (Magos) | 3D label glyph, ranged behind a gate, intent-reading cards, unmarked target on breach fallback |
| C11 Destroy and seize | Built, debug launcher only | Passed (Magos) | In no real fight; carrier slow, carrier marker, enemy response, guards |
| PC1 Director and templates | Built | Passed, including the blind gate (Magos) | Two "check before building" items unread |
| PC2 to PC6 | Not started | n/a | Whole stages. The PC1 gate passing means they are cleared to be specced |
| PF1 Village place | Built (`aca8dbc`) | Passed (Magos) | Frame time not logged; no relief; vista depth limit |
| PF2 Scenery | Mostly built inside PF1 and look and fill | Passed (Magos) | Low feature where an area edge crosses open ground |
| Village variety step 3 + look and fill | Built (`aca8dbc`, `7b91c30`) | Passed (Magos) | Relief, camera, single centre, draw calls, placeholder trees |
| PF3 Advancing fights | Built (`7b91c30`) | Passed (Magos) | Frame time not logged; exit outline and tile outlines on sealed ground |
| PF4 Pass and siege as places | Not started | n/a | `tp_*.json` still in use |

## 2. C10: the Work intent

Spec: `docs/combat_c10_work_intent_v1.md`.

**Exists.** `CombatManager.WorkIntent.cs` (`TelegraphBreach`, `ExecuteWorkIntent`); `IntentKind.Work` in `CombatManager.EnemyIntents.cs`, always revealed and executed; gate keeper and Signal Fire runner plan Work; TimeSight row; nameplate colour, title, tooltip and no number; `UITheme.IntentWork`.

**Verification (spec section 5, 8 steps):** passed (Magos, 2026-12-11).

**Open code gaps (spec section 4, still unbuilt).**
- The 3D label shows a plain dot for Work (`EnemyIntents.cs:219`: `IntentKind.Work => "●"`), not the hammer. Font coverage was never checked.
- Cards and effects that read an intent's kind were not reviewed for Work. There are attack-only branches in `CombatManager.IntentTime.cs` (lines 144, 230, 305), `CombatManager.Maneuvers.cs` (897, 989) and `CombatManager.Annotator.cs` (43), so an enemy busy hammering is ignored by them. Whether that is right is a call per card. Confidence that these are the relevant branches: moderate.
- Ranged enemies behind a closed gate are not handled (no ranged branch in `WorkIntent.cs`).
- A breach intent that turns back into an attack at execution hits a unit whose tile was not marked. The tooltip warns of it.

## 3. C11: destroy and seize

Spec: `docs/combat_c11_destroy_seize_v1.md`.

**Exists.** `CombatManager.Missions.cs`, `KindDestroy` and `KindSeize`, Supply Stores and Cache in `MapObjectCatalog.cs`, hooks across Outcome, Objectives, Obstructions, Posts, Reach and WorkObjects, two launcher boxes.

**Verification (spec section 4, 11 steps):** passed (Magos, 2026-12-11).

**Open code gaps.**
- **In no real fight.** The two kinds appear only in the launcher and combat code. `battlefield_rotation.json` has no entry for either, and none of the five templates uses one. Planned to close in PC2.
- **Carrier not slowed.** The overhaul doc asked for it. Nothing in `Missions.cs` changes a carrier's movement.
- **Carrier not marked on the board.** Only the banner counts carriers.
- **Enemies ignore carriers and dropped caches.** No enemy planner references a carrier.
- **Nothing guards the objects.** The spec expects this to be too easy in real fights. Planned to close in PC4 (`guard_object`).
- Guard approaches (C2b) offer neither mission.
- Defaults M1 to M11 were taken by Claude. Not recorded as confirmed or overruled. Destroy counting stores broken by enemy area damage is part of that.

## 4. Procedural combat

Specs: `docs/procedural_combat_integration_v1.md`, `docs/procedural_combat_pc1_templates_v1.md`, `docs/procedural_combat_addendum_n1_civilian_escort.md`. Session log: `claude/session_log_2026-12-08_pc1_director.md`.

### 4.1 PC1: the director and templates

**Exists.** `EncounterTemplate.cs`, `EncounterDirector.cs`, `Data/Encounters/encounter_templates.json`, now with five templates (`mountain_pass`, `occupied_village`, `village_push`, `village_square`, `siege_battery`), each restricted by a `terrains` list to purpose-built recipes.

**Verification (spec section 9, 7 steps) and the blind-identification gate (section 10):** passed (Magos, 2026-12-11). Per the spec, this clears PC2 to PC6 to proceed.

**Code-reading checks from spec section 8, status.**
- *Is `EncounterContextCarrier.Current` shared?* Answered by reading: `EncounterPoolLoader.Pick` and `PickFromArchmage` build a new `EncounterDefinition` each call, so a template's recipe does not leak into the pool. One exception: a scouted encounter is cached in `ExpeditionManager._identifiedEncounters` and reused on re-engage, so a retreat and return keeps the same recipe. Probably harmless. Confidence: moderate.
- Whether `repeat_every` arrivals draw fresh units each time: not read in code. The passing play test suggests arrivals work, not whether they are fresh draws.
- What `midpoint` resolves to on the kit recipes (`tp_*`): not read. Places answer it with `"middle"`. Moot once PF4 retires the kits.

**Known limits still in force (session log).** The template id rides on the encounter id as `+tpl:<id>` rather than a telemetry column. Debug arrivals can bring a second copy of a slay leader. A fight with no region id never gets a template. A composition with authored waves drops the template's pressure. Template history is by template id, so two village templates can follow each other.

### 4.2 PC2 to PC6: not started

Searches for `take`, `guard_object`, `protect_unit`, `tactical_role`, a budget, `topology` and `slots` in combat code and data find nothing relevant. No spec exists beyond the integration doc's table.

| Stage | Requires | Closes |
|---|---|---|
| PC2 | `take` kind and a disruption clock (a round limit that loses the fight); Broken Sanctum and Living Grove; destroy and seize enter real pools through templates; a Ritual Anchor and a Mana Well object | C11 "in no real fight" |
| PC3 | Slots and a `topology` tag on the ten `bf_` recipes, load-time checks | Partly moot for places; still applies to `bf_` recipes |
| PC4 | `tactical_role`, formations as data, orders `guard_object` and `protect_unit` | C11 "nothing guards the objects" |
| PC5 | Unit cost and a budget | |
| PC6 | Doctrines from the province ruler; faction ids for the 79 unassigned units | |

Blocking rulings: PG2 (skip `ICombatObjective`) and PG3 (skip utility AI) are open in `current_state.md`. The reasons are in the integration doc's section 3. The civilian escort addendum (N1) has no stage assigned.

## 5. Place-first maps

Spec: `docs/place_first_maps_v1.md`. Related: `docs/village_variety_v1.md`, `docs/advancing_fights_v1.md`. Session logs: `claude/session_log_2026-12-09_pf1_village_place.md`, `claude/session_log_2026-12-10_village_look_and_fill.md`. PF-R4 (commit PC1 and the kits first) is satisfied.

### 5.1 PF1: the village place

**Exists.** `Data/Places/village.json`, `PlaceLayout.cs` with `PlaceRegistry`, `HexGridManager.Places.cs`, reworked `HexGridManager.PlaceKits.cs`, `MapRecipe` fields `Place` and `Fight`, recipes `pl_village.json` and `pl_village_authored.json`.

**Verification (6 steps) and gate:** passed (Magos, 2026-12-11).

**Open.**
- **Frame time at round 1 is not logged** (spec section 7). Tile counts and enemy planning time (`[Measure]`) are. The spec says a tile limit is set from these numbers after MacBook play, so this is the missing input.
- No ground relief, and no authoring format for it.
- Vista ground reaches at most 24 rings (about 40 m). Scenery further out than that has no ground under it.
- A reach fight on a place still logs "board grown by 3", which does nothing there. Cosmetic.
- Spec section 6 lists code-reading checks (what assumes a convex board, the mesh seam, what in enemy planning scales with board size). Play passed, so none is a known bug. They are worth reading before PF4 adds more place shapes.

### 5.2 PF2: scenery

**Exists.** Buildings drawn off the board, streets on out-of-bounds ground, fences, walls and props past the board (`SpawnPlaceScenery`), placeholder trees (`SpawnPlaceTrees`), paddocks and back lots.

**Gate:** passed (Magos).

**Open.** The low feature (hedge, fence or ditch) placed where an area's outline crosses open ground is not built. No code for it was found in `HexGridManager.Places.cs`. The step 3 notes say an angled fence can leave gaps. Confidence that it is absent: moderate (searched by name and keyword).

### 5.3 Village variety

Spec: `docs/village_variety_v1.md` (VG-R1 to VG-R5, all Claude's defaults).

**Exists.** Step 1 (three authored fights), step 3 generator (`VillageGenerator.cs`: plans, arms, centres, lots, landmarks, stream and bridge, greenery, `PlaceSiteSeed`, `PlaceFightWorks`), look and fill (palettes, storeys, sheds, back lots, paddocks, landmark ordering, placeholder trees).

**Verification (step 3, 6 steps; look and fill, 5 steps):** passed (Magos, 2026-12-11).

**Open (known limits in the spec and log, still unbuilt).**
- Ground relief.
- The camera does not turn with the fight.
- Every village has exactly one centre.
- Buildings are one node each with their own materials, about 50 extra draw calls per village. Worth batching if MacBook frame time is tight.
- Placeholder trees stand in because no scene assigns `CanopyMeshes` (`HexGridManager.Canopy.cs:52`). Delete them when the canopy art lands.
- The Python mirror of the generator was not updated for look and fill.

### 5.4 PF3: advancing fights

Spec: `docs/advancing_fights_v1.md` (AF-R1 replaced the place-first spec's "vista becomes tiles" with sealed ground on the board from the start).

**Exists.** Sealing and stage code in `HexGridManager.Places.cs` and `CombatManager.Stages.cs`, the sealed tooltip, `push_west_to_east`, `push_armA_to_armB`, recipe `pl_village_push.json`, template `village_push`.

**Verification (9 steps, including "no card can cross a closed gate") and the PF3 gate:** passed (Magos, 2026-12-11).

**Open.**
- Frame time at round 1 is not logged (AF0 added planning time only).
- The exit's gold outline shows on sealed ground from round 1, and sealed ground may still draw a tile outline (AF-R6 asked for none). Both listed in the spec as unresolved.
- New defenders act on a plan made on arrival, in the enemy turn after they appear. As designed, noted for tuning.

### 5.5 PF4: the pass and the siege lines as places (not started)

Requires Mountain Pass and Siege Battery rebuilt as places and the three `tp_*.json` kit recipes retired. `Data/Places/` holds only `village.json`. `tp_pass_ruins.json`, `tp_siege_lines.json` and `tp_village.json` are still in `Data/Maps/`; `tp_village.json` is used by no template.

## 6. What to do next, in order

1. **Record the passed results.** A dated note in `claude/` (or a line in each spec) so the next audit does not list them as owed again.
2. **Rule PG2 and PG3, then spec PC2.** The PC1 gate has passed, so PC2 is the next stage in the build order. It is also where C11's real-fight gap closes; fold the carrier slow, carrier marker and enemy response into that spec.
3. **Add frame time at round 1 to the `[Measure]` line.** PF1's measuring section and the advancing-fight gate both want it, and the MacBook target needs it.
4. **Small C10 items:** the hammer glyph on the 3D label, and a ruling on whether the attack-only branches in `IntentTime.cs`, `Maneuvers.cs` and `Annotator.cs` should treat Work as a target.
5. **PF2's open-ground edge feature, then PF4.**

## 7. Rulings needed

- PG2 and PG3 (open since 2026-12-01).
- C11 defaults M1 to M11: confirm, or name the ones to change.
- C10: should intent-reading cards act on an enemy whose intent is Work?
- Whether the C11 carrier slow and enemy response belong in PC2 or PC4.
