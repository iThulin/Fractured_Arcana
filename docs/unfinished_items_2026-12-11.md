# Unfinished items in the live workstream (audit, 2026-12-11)

Read-only audit of `combat/c3-posts` at `fe68139` (2026-12-10, "Upgraded to godot 4.8.stable.mono"). No code was changed. Ordered by the build order in `docs/current_state.md`: C10 and C11, then procedural combat (PC1 and after), then place-first maps (the village place, village variety, advancing fights).

Method: each spec and its session log were read in full. Claims of "built" were checked against the code by file and symbol search, not by a line-by-line review, and nothing was run in Godot. Where a finding rests on a search that came back empty, it says so. Confidence levels are given where the evidence is thin.

## 0. Build check

`tools\build-check.cmd` is a Windows script and the audit ran in a Linux container, so its mirror `tools/build-check.sh` was run instead. Both run the same command: `dotnet build FracturedArcana.csproj -c Debug -v minimal --nologo`. The .NET 10 SDK (10.0.116) was installed for it.

Result: **BUILD OK. 0 warnings, 0 errors**, 25 seconds, on a clean checkout of `fe68139`.

What this does and does not prove:

- Every file committed to `combat/c3-posts` compiles, including C10, C11, PC1, PF1, village variety step 3, look and fill, and advancing fights. Several of those were logged "not compiled" when written. That line is now out of date for all of them.
- It is a compile only. It says nothing about whether any of it runs correctly in Godot.
- It sees only what is pushed. Work sitting uncommitted on the Windows or Mac checkout is not covered.
- The comments in both build scripts still ask for the .NET 8 SDK while the project targets `net10.0` (already listed as open in `current_state.md`).

## 1. Summary

| Stage | Code | Played and judged | Main gap |
|---|---|---|---|
| C10 Work intent | Built, committed (`8bc1cea`) | No record | 8-step verification list never recorded as run |
| C11 Destroy and seize | Built, debug launcher only | No record | In no real fight; carrier slow, carrier marker and enemy response not built |
| PC1 Director and templates | Built, runs (12-08) | Runs; gate not recorded | Blind-identification gate not recorded as passed |
| PC2 to PC6 | Not started | n/a | Whole stages; PC2 is what puts C11 into real fights |
| PF1 Village place | Built (`aca8dbc`) | Played (screenshots 12-10) | Its own "to verify" list and gate not recorded |
| PF2 Scenery | Mostly built, early, inside PF1 and look and fill | Partly | Low feature where an area edge crosses open ground |
| Village variety step 3 + look and fill | Built (`aca8dbc`, `7b91c30`) | Step 3 played; look and fill not | Look and fill "to verify" list; relief; camera |
| PF3 Advancing fights | Built (`7b91c30`) | No record | 9-step list; seal bypass risk; frame time not logged |
| PF4 Pass and siege as places | Not started | n/a | `tp_*.json` still in use |

The pattern from earlier audits holds: every stage after C9 compiles, and none of them has a recorded result against its own verification list or play gate. `current_state.md` says to work through those lists before building on top. That is the first item below, not the last.

## 2. C10: the Work intent

Spec: `docs/combat_c10_work_intent_v1.md`. No session log of its own.

**Requires.** A new intent kind, `IntentKind.Work`: green hammer glyph, no number, title "Works an object", tooltip from the planner's own sentence (`WorkNote`), the concerned tile marked, always revealed, cancelled by stagger. Four planners produce it: melee enemy with no route and a winch, melee enemy with no route and no winch (hammers the wall), the gate keeper, the Signal Fire runner. `PlanIntent` wraps every plan in `TelegraphBreach` so a blocked melee attack is shown as Work at planning time.

**Exists.** All of it, committed in `8bc1cea`:
- `CombatManager.WorkIntent.cs` (`TelegraphBreach`, `ExecuteWorkIntent`).
- `IntentKind.Work` in `CombatManager.EnemyIntents.cs`, always revealed (lines 263 and 1665), executed (line 1874).
- Gate keeper (`CombatManager.GateKeeper.cs:168`) and runner (`CombatManager.SignalFire.cs`) plan Work. TimeSight has the `light_signal` row.
- Nameplate colour, title, tooltip and no number (`UnitNameplate.Intent.cs`), "WORK" in `HealthBarRoot.cs`, `UITheme.IntentWork`.
- Advancing fights (`CombatManager.Stages.cs:223`) also treat a Work intent as revealed.

**Missing or stubbed (from the spec's section 4, all confirmed still open).**
- The 3D label uses a plain dot for Work (`EnemyIntents.cs:219`: `IntentKind.Work => "●"`), not the hammer. Font coverage was never checked.
- Cards and effects that read an intent's kind were never checked against Work. The search shows attack-only branches in `CombatManager.IntentTime.cs` (lines 144, 230, 305), `CombatManager.Maneuvers.cs` (897, 989) and `CombatManager.Annotator.cs` (43). An enemy that is hammering a gate is ignored by these. Whether that is right is a design call per card. Confidence that these are the relevant branches: moderate.
- Ranged enemies behind a closed gate: no handling found (no ranged branch in `WorkIntent.cs`).
- A breach intent that turns back into an attack at execution hits an unmarked unit. Tooltip warns; tile not marked.
- The per-enemy route flood fill on long-wall maps has not been measured. The `[Measure]` line added by advancing fights now times enemy planning in every fight, so this can be read off the log.

**To verify (spec section 5, owed by Magos, no result recorded anywhere).** 8 steps: gate open shows attack; close the gate and the hammer appears with the gate piece marked; they hammer, or attack if reopened; keeper "mans the Gate Winch" when the party is far; gateway tiles marked within 4 tiles; stagger stops the gate; runner shows the hammer on the fire; an ordinary fight shows no hammer. Ruling PG6 and PD4 both said to run this list before PC1. The PC1 session log says it was not done by Claude, and nothing records Magos running it.

## 3. C11: destroy and seize

Spec: `docs/combat_c11_destroy_seize_v1.md`. No session log of its own.

**Requires.** Two objective kinds. Destroy: 3 Supply Stores near the enemy start, win at 2 broken. Seize: 3 Caches, picked up with Interact, carried out by Withdraw at the deployment tiles, win at 2 out, one per carrier, dropped on death, 30 health. Defaults M1 to M11 taken by Claude and open to overrule.

**Exists.** Committed in `8bc1cea`: `CombatManager.Missions.cs` (344 lines), `KindDestroy` and `KindSeize` in `CombatObjectiveDef.cs`, the two objects in `MapObjectCatalog.cs`, hooks in Outcome, Objectives, Obstructions, Posts, Reach, WorkObjects, and two boxes in `CombatDebugLauncher.cs`.

**Missing or stubbed.**
- **In no real fight.** `KindDestroy` and `KindSeize` appear only in the launcher, the objective def, Objectives, Obstructions and Missions. `battlefield_rotation.json` has no destroy or seize entry, and none of the five templates uses either (they are hold_zone, reach, reach, hold_zone, slay). `current_state.md` describes C11 as debug-only "when its spec was written"; it is still debug-only now.
- **Carrier not slowed.** Asked for by the overhaul doc. No slow or move-range change in `Missions.cs`.
- **Carrier not marked on the board.** No marker in `Missions.cs`; only the banner counts.
- **Enemies ignore carriers and dropped caches.** No reference to a carrier in the enemy planners.
- **Probably too easy.** Nothing guards the objects. The planned fix is PC4 (`guard_object` orders), which is not started.
- Guard approaches (C2b) do not offer either mission.
- Destroy counts stores broken by enemy area damage. Not ruled whether that is intended.
- Defaults M1 to M11 are not recorded as confirmed by Magos.

**To verify (spec section 4, no result recorded).** 11 steps: destroy count and win with enemies alive; annihilate still wins; seize pick-up, refusal of a second cache, drop on death, carry out, win with the half-health penalty, non-carrier withdraw counts nothing; both objects behind the palisade on a barrier roll.

## 4. Procedural combat

Specs: `docs/procedural_combat_integration_v1.md` (stages and rulings PG1 to PG8), `docs/procedural_combat_pc1_templates_v1.md` (PC1, rulings PD1 to PD4), `docs/procedural_combat_addendum_n1_civilian_escort.md`. Session log: `claude/session_log_2026-12-08_pc1_director.md`.

### 4.1 PC1: the director and templates

**Requires.** `EncounterDirector` picks one template per field fight and writes objective, recipe, deployment, obstruction and pressure into the fields the three old rolls write. Stands down for scripted fights, exams, city sieges, interiors, the castle deck and debug fights without a named template. `TemplateChance` 0.34, history window 2. Three templates: Mountain Pass, Occupied Village, Siege Battery. Template id on `CombatOutcome` and telemetry. A Template dropdown in the launcher.

**Exists.** `EncounterTemplate.cs`, `EncounterDirector.cs` (static, reads `template_chance` at line 364), `Data/Encounters/encounter_templates.json`. `current_state.md` records PC1 as building and running on 2026-12-08. The file has since grown to five templates: `mountain_pass`, `occupied_village`, `village_push`, `village_square`, `siege_battery`, each now restricted by a `terrains` list to purpose-built recipes (`tp_*.json` and `pl_*.json`).

Departures recorded in the session log and still in force: the template rides on the encounter id as `+tpl:<id>` rather than a telemetry column; inline pressure uses pool key names (`repeat_every`); debug arrivals draw from the fight's own roster and can bring a second copy of a slay leader; a fight with no region id never gets a template; a template named in the launcher skips tier, terrain, roster and history checks.

**Spec section 8, "check before building", status now.**
- *Is `EncounterContextCarrier.Current` a shared copy?* Answered by reading: `EncounterPoolLoader.Pick` and `PickFromArchmage` build a new `EncounterDefinition` each call, so a template's recipe does not leak into the pool. One exception: a scouted encounter is cached in `ExpeditionManager._identifiedEncounters` and reused on re-engage, so a retreat and return would keep the same template's recipe. The director clones nothing. Confidence: moderate.
- Whether `repeat_every` arrivals draw fresh units: not checked.
- What `midpoint` resolves to on Spine and Terraces: not checked. (Places now answer it with `"middle"`; the kit recipes do not.)
- Whether a forced barrier posts the slay leader behind the palisade: not checked.
- Which recipes carry skins for which terrains: superseded by the `terrains` list.

**Known consequences, still open.** Occupied Village on Warren got no pursuit (now moot, Warren is no longer in its list). A composition with authored waves drops the template's pressure. Template history is by template id, so two village templates can follow each other.

**To verify (spec section 9).** 7 steps: each of the three original templates from the launcher; (none) rolls as before; a field outing of about nine fights uses roughly three templates with no repeat within two; a pinned guard objective matches the template's kind; no `[Director]` line in prologue, exam or city siege. "Building and running" is recorded; the individual steps are not.

**Gate (spec section 10), not recorded as passed.** Play each template twice without the log and name it blind; the cards that mattered must differ. The spec says that if this fails, PC2 to PC6 are not built. Since templates have been added since, the gate now applies to five.

### 4.2 PC2 to PC6: not started

Searches for `take`, `guard_object`, `protect_unit`, `tactical_role`, a threat budget, `topology` and `slots` in combat code and data return nothing relevant. All five stages are unbuilt and unspecced beyond the integration doc's table.

| Stage | Requires | Note |
|---|---|---|
| PC2 | `take` kind and a disruption clock (a round limit that loses the fight); Broken Sanctum and Living Grove templates; destroy and seize enter real pools through templates | Closes the C11 "in no real fight" gap. A Ritual Anchor and a Mana Well object |
| PC3 | Slots (`crossing`, `high_ground`, `cache`, `exit`, `back_door`) and a `topology` tag on the ten `bf_` recipes, load-time checks | Place-first maps may make this partly moot for places; it still applies to the `bf_` recipes |
| PC4 | `tactical_role`, formations as data, orders `guard_object` and `protect_unit`, guards on stores and caches | Closes the C11 "too easy" gap |
| PC5 | Unit cost and a budget | |
| PC6 | Doctrines from the province ruler; faction ids for the 79 unassigned units | |

Open rulings that bear on these: PG2 (skip `ICombatObjective`) and PG3 (skip utility AI) are listed as not ruled in `current_state.md`; Magos wants the reasons before ruling. The integration doc gives them in its section 3. The civilian escort addendum (N1) is a recorded narrative requirement for this track with no stage assigned.

## 5. Place-first maps

Spec: `docs/place_first_maps_v1.md` (stages PF1 to PF4, rulings PF-R1 to PF-R4). Related: `docs/place_kits_blockout_v1.md`, `docs/village_variety_v1.md`, `docs/advancing_fights_v1.md`. Session logs: `claude/session_log_2026-12-09_pf1_village_place.md`, `claude/session_log_2026-12-10_village_look_and_fill.md`.

PF-R4 (commit PC1 and the place kits first) is satisfied: everything is in `52cfbf5`, `aca8dbc` and `7b91c30`.

### 5.1 PF1: the village place

**Requires.** A place file in metres and its loader; a `layout` board where `Tiles` is the union of a fight's areas; structures, paths and walls from metres; the village with one fixed fight in street and square. Gate: the street is as wide as a street, and nothing about the layout is explained by a board edge.

**Exists.** `Data/Places/village.json` (21 buildings; areas `west_street`, `west_approach`, `west_mouth`, `square`, `east_mouth`, `east_street`, `south_lane`; fights including `street_to_square`), `PlaceLayout.cs` with `PlaceRegistry`, `HexGridManager.Places.cs` (`PlaceBoardCoords`, `ApplyPlaceAnchors`, `PaintActivePlace`, `PaintPlaceScenery`), `HexGridManager.PlaceKits.cs` reworked, `MapRecipe.cs` fields `Place` and `Fight`, recipes `pl_village.json` and `pl_village_authored.json`.

**Missing or open.**
- **Spec section 6, "still to verify before PF1 is built", never recorded as checked:** what assumes the board is one connected, roughly convex blob (spawn zones, `EnsureConnectivityBetweenSpawns`, camera framing, the barrier run-off, vista height relaxation at the seam); how the ground and surround meshes join; what in enemy planning scales with board size. These matter more now that boards bend round corners (village step 3).
- The west and east ends of the street are open board edges.
- A reach fight logs "board grown by 3", which does nothing on a place.
- No relief: every place is flat. No authoring for it exists.
- Spec section 7 measuring: tile counts are logged; enemy planning time is now logged (`[Measure]`, from advancing fights); **frame time at round 1 is not logged anywhere** (search for frame time in combat code finds only the `[Measure]` planning line).
- Vista ground reaches at most 24 rings. A village wider than about 40 m past the board has no ground under its outer scenery.

**To verify (session log, 6 steps; no result recorded).** `[Place] Loaded` and size lines with no warning; buildings on the blocked tiles and none floating; enemy in the square, exit and barricade at the east end, pursuit behind; pass and siege templates unchanged; the PF1 gate. Village step 3 records that the generated villages "build and run", which implies PF1 loads. The gate itself is not recorded.

### 5.2 PF2: scenery (partly built inside PF1 and look and fill)

**Requires.** The rest of the place drawn on `VistaTiles`, and a low feature (hedge, fence, ditch) placed where an area's outline crosses open ground. Gate: the village visibly continues past the edge of play in every direction.

**Exists.** Buildings drawn off the board and streets painted on out-of-bounds ground (PF1); fences, walls and props past the board as MultiMesh batches (`SpawnPlaceScenery`); placeholder trees (`SpawnPlaceTrees`); paddocks and back lots in generated villages.

**Missing.** The low feature closing an edge across open ground: no code found for it in `HexGridManager.Places.cs`. The step 3 notes say fences along an angled edge can have gaps. The PF2 gate is not recorded. Confidence that the edge feature is absent: moderate (search by name and keyword only).

### 5.3 Village variety (step 1 to step 3, and look and fill)

Spec: `docs/village_variety_v1.md` (rulings VG-R1 to VG-R5, taken at Claude's defaults).

**Exists.**
- Step 1, three fights from the authored village, built and played.
- Step 2 generator, built, played, replaced.
- Step 3, `VillageGenerator.cs` rewritten (plans bend, fork, tee, cross, street; arms; centres; lots; landmarks; stream and bridge; greenery). `PlaceSiteSeed` and `PlaceFightWorks` present. Magos played it from five screenshots on 12-10 and the stream drew and bridged.
- Look and fill: palettes, two-storey houses, `shed`, back yards, `LayBackLots`, `LayPaddocks`, tall-landmark ordering, placeholder trees.

**Missing or open.**
- Ground relief.
- The camera does not turn with the fight, so a fight may run across or down the screen.
- Every village has exactly one centre. No village without a centre or with two.
- Buildings are one node each with their own materials: about 50 extra draw calls per village, against a MacBook performance target. Not measured.
- Placeholder trees exist because no scene assigns `CanopyMeshes` (`HexGridManager.Canopy.cs:52`). They are meant to be deleted when canopy meshes are assigned; that work is art track S3 and not scheduled.
- The Python copy of the generator was not updated for look and fill, so the 200-seed check covers step 3 only.
- Template history is by template id, so two village fights can follow each other.
- VG-R1 to VG-R5 are all Claude's defaults. VG-R3 is marked superseded.

**To verify.** Step 3 list (6 steps): log names the plan and fight; stream and bridge; a corner-turning fight seats the enemy at the centre, barricade at the far arm, arrivals behind; `village_authored` still gives all three hand-drawn fights; the same overworld tile gives the same village twice (VG-R2); no `[Place] ... set aside` lines. Only the stream step has a recorded result. Look and fill list (5 steps): colours, storeys, sheds, back cottages, paddocks, copses; fences past the board along every street; no tall landmark between camera and board in most reach fights; frame time against the last build on the MacBook; pass and siege maps unchanged apart from house shade. None recorded.

### 5.4 PF3: advancing fights

Spec: `docs/advancing_fights_v1.md` (rulings AF-R1 to AF-R6). Committed in `7b91c30`.

**Requires (as ruled).** AF-R1 replaced the place-first spec's PF3 model: every stage's ground is on the board from the start and sealed, nothing is created mid-fight. A gate opens by working its winch, by breaking a piece, or when no enemy is left on open ground. Defenders placed on opening. Template `village_push`. Gate from the place-first spec: a reach fight played as a push through three areas, and the enemy's turn does not slow as areas open.

**Exists.** `PlanPlaceStages`, `SealPlaceStages`, `OpenPlaceStage`, `ReassertPlaceSeals`, `PlaceSealedNote` in `HexGridManager.Places.cs`; `CombatManager.Stages.cs` (`InitPlaceStages`, `CheckPlaceStages`, `PlanAllEnemyIntentsTimed`); tooltip patch; `push_west_to_east` in the hand-drawn village and `push_armA_to_armB` in generated ones; recipe `pl_village_push.json`; template `village_push` at weight 2.

**Missing or at risk (spec section 4, none since resolved).**
- **Seal bypass.** Not checked whether every card that moves or places a unit goes through `CanEnter`. Anything that sets a unit's tile directly gets past a seal. This is the highest-risk open item in the stage, because a teleport past a gate breaks the fight.
- Enemy posts (C3) and guard approaches (C2b) placing an enemy on sealed ground at the start: should fall back, unseen.
- First defenders seated round `middle`, about 4 tiles short of the first gate: some may be refused a tile.
- New defenders arrive in the player's turn and act in the following enemy turn on a plan made on arrival.
- Sealed ground may still show a tile outline (AF-R6 asked for none).
- The exit's gold outline shows on sealed ground from round 1.
- Frame time at round 1 is not logged (AF0 delivered the planning time only), so the "turn does not slow" half of the gate can be read; a frame-rate half cannot.

**To verify (spec section 5, 9 steps; no result recorded).** Gates explained on turn one; sealed hover text; no card can cross a closed gate (every move and teleport); winch opens gate and seats defenders; clearing opens the gate unaided; breaking a piece opens it; win at the exit behind the second gate; `village_authored` with reach is still fixed and a bad seed falls back to the hand-drawn push; `[Measure]` lines on a fixed fight and a push, on the MacBook.

### 5.5 PF4: the pass and the siege lines as places (not started)

**Requires.** Rebuild Mountain Pass and Siege Battery as places; retire the three `tp_*.json` kit recipes. Gate: all three templates pass PF1's gate.

**Exists.** Nothing. `Data/Places/` holds only `village.json`. `tp_pass_ruins.json`, `tp_siege_lines.json` and `tp_village.json` are still in `Data/Maps/`. `tp_village.json` is unused by any template and waits on PF4 to be deleted.

## 6. What to do next, in order

1. **Play the owed lists before building anything new**, in build order: C10 (8 steps), C11 (11 steps), PC1 section 9 (7 steps) and its blind gate, PF1 (6), village step 3 (6), look and fill (5), advancing fights (9). That is about 52 checks, most of them a launcher fight each. Record the results in the spec or a playtest note so the next audit can see them. This is what `current_state.md` already asks for.
2. **Test the seal against every move and teleport card** as its own pass. It is the one open item most likely to break a fight outright.
3. **Add frame time at round 1 to the `[Measure]` line.** Both the place-first measuring section and the advancing fights gate need it, and the MacBook target cannot be judged without it.
4. **Rule PG2 and PG3**, then spec PC2. PC2 is the stage that puts destroy and seize into real fights, so C11's open gaps (carrier slow, marker, enemy response, guards) belong in that spec rather than as loose fixes.
5. **PF4** after PF1's gate is recorded as passed, since PF4's gate is "pass PF1's gate".

Confidence in the "not recorded" findings: high for the session logs and specs in this branch; it is possible results were recorded somewhere outside the repo (chat, notes on the Mac), which this audit cannot see.
