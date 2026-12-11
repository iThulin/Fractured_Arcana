# Session log 2026-11-03: provinces slice PV2a (influence on provinces)

Follows claude/session_log_2026-11-03_provinces_pv1.md (the provinces spec, slice PV1, big ranges, and diplomacy as a source of influence, PR14 to PR21). Spec: docs/provinces_v1.md, section 7b (the slice) and section 17 (as built).

## 1. Asked

16:01, after the diplomacy proposal (spec section 7a): "Looks like a plan, lets go ahead and start implementing it." Read as approval of PR14 to PR21, and as the go for PV2 (influence and holding). PV2 was cut in three, and PV2a was built.

## 2. Done

- **Spec, section 7b.** The case against the cut comes first, then the three slices, the data, the bridge to the kingdom value, the lunation, the writers redirected, the readers, what is left out on purpose, the UI, the tuning, what the numbers mean in play, and Gate PV2a. Section 15's build order now lists PV2a, PV2b and PV2c. Section 16 marks PR14 to PR21 approved and adds PR22.
- **Slice PV2a, applied to the Mac checkout, uncommitted.**
  - Each province carries the guild's influence (0 to 100) and whether the guild holds it.
  - A kingdom's PlayerInfluence is derived from its provinces.
  - The lunation moves influence: presence, decay, held neighbours and the hold lines.
  - Today's writers land on provinces.
  - The Reach lens reads provinces, and the place card shows a province's influence.
  - The guild panel gains a report and a debug deed, and the asserts cover all of it.

## 3. Decisions

- **D239 Three slices.** PV2a is the influence core. PV2b adds deeds (a site cleared +10, a settlement contract +8, a lead resolved +5) and diplomacy (PR14 to PR21). PV2c adds held benefits, the province card, and opened land joining a province. PV2a changes how every existing influence number behaves, so it has to build and pass its asserts before more sources stack on it.
- **D240 The bridge.** KingdomState gains PlayerInfluenceDerived, the value ProvinceInfluence last derived into PlayerInfluence. ProvinceInfluence.Sync adds any difference between the two to every province of the kingdom: all of it to each, not a share, so the kingdom's mean moves by the difference, as the writer meant. Then it derives again.
  - The same rule is the migration: a legacy save has PlayerInfluenceDerived 0, so every province starts at its kingdom's value.
  - It also catches a writer PV2a missed, which deriving alone would overwrite.
  - Sync runs when a cycle opens, after a fresh world is generated, at the start of each lunation, and before any deed lands.
  - Rejected: turning PlayerInfluence into a property, which would change the save, and redirecting writers alone, which would silently lose any writer that was missed.
- **D241 The passive cap covers held neighbours.** The spec capped presence at 40. Held-neighbour gains get the same cap, because without it a castle parked beside a held province would creep its own province past 60 in about twenty lunations. That would break the gate: parking the castle without deeds never holds a province.
- **D242 Sovereign land does not slip.** Provinces of a kingdom the guild rules (ControllingFactionId "guild", after SeizeForGuild) do not decay. Without this, a seized kingdom would stop being held after about twenty-five lunations.
- **D243 Hold news.** A deed or a lunation that takes a province across 60, or below 50, adds a line of frontier news (CycleState.PendingSiegeReports); in the field it is also a toast. Falls, seizures and the sync when a cycle opens change the hold silently: a fall or a seizure reports itself, and a migration is not news.
- **D244 Writers redirected.**
  - Secured sites and shard vaults: +20 in the site's province.
  - Defend won: +15 in the defender's province at the front's focus. Seize won: +20 there.
  - A fall: every province of the kingdom to 0. A seizure: every province of the kingdom to 100, the whole kingdom until PV3 makes seizure per province.
  - StartInfluence is unchanged; Sync spreads it.
- **D245 Readers.**
  - FallToAggressor's "Your hold there is lost" also fires when the guild held any province of the fallen kingdom.
  - The front relief applies when the kingdom's value or the front's own province (at its focus) is 40 or more, so a Defend's +15, now in one province, still relieves that front.
  - Stability still reads the kingdom's value. In practice it no longer fires: proposed fix PR22.
- **D246 Deeds off the provinces.** A deed on land outside every province (Force Path's marsh) counts for the nearest province within 12 hexes, by a breadth-first walk in direction order. A front without a focus, or with no province of the defender within 12 hexes of it, counts for the defender's capital.
- **D247 No home-province floor.** I had proposed one before the spec was written. Dropped: the spec has none, and a start province held from the first day would hand out PV2c's benefits for nothing.
- **D248 Opened land stays outside the partition until PV2c.** Adopting Force Path's marsh into a province can fail Validate's island rule: a causeway to an island of the same kingdom makes the island's piece no longer a whole island. That needs a ruling, so it moves to PV2c.
- **D249 UI.**
  - The Reach lens reads provinces in the 3D atlas only. Each province fills toward its realm's standing colour by its influence, and a held province's edge tiles draw in gold. The 2D standalone map keeps the kingdom read.
  - The place card gains a line for the province's influence.
  - The guild panel's VERIFICATION section gains "Province Influence" and "Province Deed +20".
  - New text is ASCII, so the hold news has no star: the apply rules allow only ASCII and box drawing in added text.
- **D250 Phase 1 wording.** KingdomState's comments called a kingdom a "province". They are reworded, and so is KingdomTickSimulation's PlayerHoldingInfluence summary. That closes spec section 0, item 7, for those comments. The rest of KingdomTickSimulation's header still says "province" for a kingdom.

## 4. Files

All through `Claude outputs/provinces_pv2a/apply_provinces_pv2a.py`, dry-run first, then run, on the Mac checkout. The script checks every starting blob, finds every anchor exactly once, and writes each file at the blob it was validated at. A second run refuses (tested on a copy).

| File | Change | Blob |
|---|---|---|
| Scripts/Systems/Strategic/ProvinceInfluence.cs | new | 8941d5e |
| Scripts/Systems/Overworld/WorldGen/Province.cs | Influence, Held | 364870b to 25d3425 |
| Scripts/Systems/Verification/ProvinceSaveAssert.cs | influence fields, rules, no-province world, live invariants | b783f5d to ac13cb7 |
| Scripts/Systems/Strategic/KingdomState.cs | PlayerInfluenceDerived; Phase 1 wording | 4fcd2cc to 0c90e77 |
| Scripts/Systems/Strategic/KingdomTickSimulation.cs | fall, seizure, interventions, front relief, "yours" | 4e3973e to 143dd1b |
| Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs | secured sites and shard vaults | 91b1087 to 2ee0f8c |
| Scripts/Systems/Strategic/StrategicView.cs | the lunation tick, the place card line | 7c8fc36 to 13bb044 |
| Scripts/Systems/Campaign/CycleInitializer.cs | Sync on open and after generation | e673bf4 to ffe0dab |
| Scripts/Systems/Strategic/WorldAtlas3D.cs | the Reach lens per province | f053a59 to 7f1591f |
| Scripts/Systems/Campus/CampusGuildPanel.cs | Province Influence, Province Deed +20 | 08e21c8 to 4965395 |

Tools, beside the script: `tools/influence_port.py`, a line-for-line Python mirror of ProvinceInfluence, and `tools/test_influence.py`, the assert's influence steps on the scratch world. The mirror imports PV1's `province_port.py` from `Claude outputs/provinces_pv1`.

## 5. Verification

No compiler in either shell, as before.

- **Python mirror.** test_influence.py runs AssertInfluenceRules and AssertInfluenceWithoutProvinces step by step on the scratch partition (12 provinces). All of it passes, here and on the Mac. That fixed one expectation before it shipped: the first version's front-focus test used a tile whose nearest east province was also the east capital, so it could not tell "nearest" from "capital". It now uses (23,5), across from the east's North Fields.
- **Stand-in worlds (four).**
  - Sixty lunations with the castle parked at the start kingdom's seat held nothing.
  - One deed of 20 then took the castle's province to 60 and held it.
  - The start kingdom's value moved by 1 to 3, because a capital province was 5 to 14 percent of its kingdom's land. After those sixty lunations the start kingdom stood between 5 and 27. That is the basis for PR22.
  - The Python tick takes about 0.1 ms.
- **Structural lexer.** Passes all ten files.
- **Scope checker.** Passes all ten files, with one pre-existing flag in ExpeditionManager (line 9398 before, 9397 after): `var c = save.Companions.Find(c => ...)`. That is lambda shadowing, legal since C# 8, and untouched by this slice.
- **Name tracing.**
  - Every ProvinceInfluence member the patches use is defined: Active, Add, AddNear, SetKingdom, HoldsAny, InfluenceAt, Tick, Sync, StandingLine, Report, DebugDeed, the constants.
  - Warfront.FocusCol, FocusRow and DefenderKingdomId; `cycle` in AdvanceAndResolveWarfronts, FallToAggressor, SeizeForGuild and ApplyIntervention; `col` and `row` in GrantStagingPointAt; `z` in the shard vault path; `_toasts` with QuestToastKind.Complete; StanceColor, CouncilQueries.StanceFor and UITheme.Gold in the atlas.
  - New local names collide with nothing in their methods.
- **House style.** Both CLAUDE.md greps are empty after the patch. No en dash in added text.

## 6. How to test (Magos)

PV1 and PV2a build together if PV1 has not been built yet.

1. Build in Godot. Expect no errors. Any that appear are mine: paste them.
2. Guild panel, VERIFICATION, Assert Round-Trips. Under PROVINCES, expect:
   - `Influence fields: PASS`
   - `Influence rules (N provinces): PASS`
   - `Influence without provinces: PASS`
   - `Live world (N provinces, 0 kingdom(s) with influence still to spread): PASS`, once the strategic view has opened the cycle.
3. Province Influence: before any lunation, every province of a kingdom stands at that kingdom's old value (25 for the start kingdom on a fresh cycle, more where sites were secured). It also names the castle's province, and shows each kingdom's value equal to its provinces' mean.
4. STRATEGIC MAP & COURT, Owe +3 Lunations, then open the strategic map and the Reach lens.
   - Expected on a fresh cycle: the castle's province at 40, the provinces beside it at 34, and the rest of the start kingdom at 19.
   - The rule behind those numbers, for any save: the castle's province gains 8 a lunation and the provinces beside it 3, both stopping at 40, and every other province loses 2.
   - Province Influence confirms the numbers.
5. Back to the guild panel: Province Deed +20, then the map again. From 40 the castle's province is now held: its edge draws in gold, and Word from the frontier reads "The guild now holds <province>, <realm>."
6. Click a staging beacon. The place card's last line reads "Guild influence in <province>: N, held at 60." or "The guild holds <province>: ...".
7. Gate PV2a (spec section 7b) is these steps passing.

## 7. Known edges and follow-ups

- **Stability.** It reads the kingdom's value at 40, which a provincial guild never reaches, so the +4 a lunation is in practice gone. PR22 proposes that a kingdom where the guild holds a province gets it instead.
- **Decay.** The start kingdom's far provinces fall from 25 to 0 in thirteen lunations. Before PV2a nothing decayed.
- **Migration of a played save.** A kingdom that stood at 60 or more (several sites secured) opens with every province at that value, so every one is held from the first sync. Away from the castle each loses 2 a lunation, so from 70 it is lost on the eleventh lunation unless worked. That follows the spec's migration rule (each province starts at its kingdom's value), and it is silent at load.
- **Seizure.** It still takes the whole kingdom, until PV3.
- **Hold news timing.** News from the debug deed, or from an expedition, appears in Word from the frontier on the next map load.
- **Opened land.** Force Path's marsh is outside every province until PV2c. A deed there counts for the nearest province, and the lens draws the tile with the kingdom read.
- **Unconfirmed reading of an earlier ruling.** I took "yes to the defaults" (15:35) to cover PR6, PR10 and PR11, which I had asked about. It may also have meant PR1, PR2, PR5, PR7, PR8 and PR9, which are still open in section 16.

## 8. Next

1. Magos builds PV1 and PV2a, runs Assert Round-Trips, and walks Gate PV2a.
2. Rulings: PR22, and PR1, PR2, PR5, PR7, PR8 and PR9 if "yes to the defaults" covered them.
3. PV2b: the deeds (a site cleared, a settlement contract, a lead resolved) and diplomacy, PR14 to PR21. CourtierState gains EstateProvinceId, assigned at court generation and backfilled for legacy courts. Then the Regard floors, favors as deeds, the Patron's estate held, the standing multipliers, and the betrayal and conquest rules.

## 9. The province readout (18:48)

Magos built PV1 and PV2a and committed them as f5195ea, "Strategic holdings part 1". Every file's blob matched what was validated here. He then found no way to see the reach in the game itself, only in the debug printout, and asked for a tooltip on hover, or another way, because the player needs this stat. Spec: docs/provinces_v1.md, section 7c, with the counterargument first.

- **D251 The readout.** Pointing at painted land shows, beside the pointer, the province's name; "A woodland province of <realm>" (", its capital." for a capital), with the realm named as the place card names it; a meter of the guild's influence, marked at 40 and 60, gold while held; the influence line; and the next lunation's change, with its reason and, for a held province that is slipping, the lunations until it is lost. It shows on every lens.
- **D252 When it hides.** It hides over unpainted ground (unless the debug reveal is on), over water, over land outside every province, in city view, while the map takes no input (a panel has it), and while a mouse button is held for a drag or an orbit. It re-reads its province four times a second.
- **D253 One forecast.** ProvinceInfluence.NextLunation is Tick's arithmetic, read without changing anything, with a Drift reason: Still, CastleHere, CastleBeside, Capped, Sovereign, HeldNeighbors, Fading. AssertForecast checks the forecast against the lunation in four situations. On the mirror: 68,100 province-lunations, all seven reasons, no mismatch.
- **D254 Its own panel, in TooltipManager's look.** TooltipManager is a global autoload on canvas layer 100, level with the pause menu, and it rebuilds its content on every show. The readout sits on layer 2, under the strategic view's dialogs, and updates its labels in place.
- **D255 The hover pick.** WorldAtlas3D.Hover.cs repeats PickTile's ground-plane pick (TryTileAt) instead of refactoring PickTile, which keeps the live edit to one input branch. Hover and click land on the same tile.
- **D256 The Reach key.** A line under the lens buttons while the Reach lens is on. The lens card's row is now wrapped in a VBox to hold it.
- **D257 Delivered as a git patch.** This session's device bridge has no folder connected (it is the Windows desktop now, with no checkout attached), and the repository is public, so the work was done on a clone of f5195ea. `git apply --check` passes on that commit's files. .gitattributes forces LF, so the patch applies on Windows too.
- **Left open:** numbers drawn on the Reach lens (PR23).
- **Files:** StrategicView.ProvinceHover.cs (new, 7106b00), WorldAtlas3D.Hover.cs (new, df33bf4), ProvinceInfluence.cs (8941d5e to f0c5a8f), ProvinceSaveAssert.cs (ac13cb7 to a44eca9), StrategicView.cs (13bb044 to db22b78), WorldAtlas3D.cs (7f1591f to 6da524d).
- **Checks:** the lexer and the scope checker pass all six files; no new member collides with another across the partial classes; no non-ASCII in added text; the em-dash greps are empty.
- **To test:**
  1. `git apply province_readout_7c.patch`, then build.
  2. Assert Round-Trips: expect `Forecast: PASS`.
  3. On the strategic map, point at a province: the readout appears beside the pointer. Point at water, at unpainted ground or at a panel: it goes.
  4. Switch to the Reach lens: the key appears under the lens buttons.
  5. Owe a lunation: the numbers the readout forecast are the ones the lunation gives.

### Applied (21:11)

Magos connected D:\Development\Fractured Arcana, the Windows checkout, at f5195ea. Every target file was at its committed blob, with LF line endings, and the two new files did not exist yet. The work went through `Claude outputs/provinces_readout_7c/apply_province_readout_7c.py`, with the four Claude files beside it: a dry run, then the run. All six blobs were verified after writing, with no CR and with both CLAUDE.md greps empty. Nothing is committed. Git was used read-only (GIT_OPTIONAL_LOCKS=0), so no lock file was left in .git.

- **D258 Banned dashes in apply scripts.** The readout's script builds the dashes it checks for from code points, chr(0x2014) and chr(0x2013), so the script itself carries none. The PV1 and PV2a apply scripts carry them literally in their checks. CLAUDE.md's greps do not cover Claude outputs/, but its rule says anywhere, so those two can be fixed the same way on request.
- **No real compile.** The container's proxy denies api.nuget.org (403, policy) and the Windows VM has no network at all, so Godot.NET.Sdk and GodotSharp cannot be restored here. Godot's build is still the first proof.

## 10. The dashes in the older apply scripts (21:27 to 21:45)

Magos, 21:27: "Go ahead and fix it", taking up D258's offer.

- A scan of every file under Claude outputs/ found banned dashes in five apply scripts of mine and in four .patch files.
- **D259 Dashes built from code points.** Each script now defines EM_DASH = chr(0x2014), EN_DASH = chr(0x2013) and ESCAPED_EM_DASH = "\\" + "u2014" after its imports, and its checks use them.
  - Two of the PV2a script's anchors quote KingdomState.cs as it stood before PV2a, whose ranges 1 to 3 and 0 to 100 were written with en dashes. Those anchors now splice EN_DASH between raw strings, so their values are unchanged.
  - Equivalence was checked three ways before anything was written. Each script's syntax tree equals the old one once the constants are substituted and folded. Its tables (PAIRS, NEW_FILES, EDITS, DROP_INS, TARGETS) are equal as imported values. Its text checks pass and refuse the same samples: plain text, each dash, the escaped form, box drawing, other non-ASCII.
  - The two resolve_from_camp_ab scripts were not in D258's list. They had the same check line, so they got the same fix.

| File (under Claude outputs/) | Blob |
|---|---|
| provinces_pv1/apply_provinces_pv1.py | 17865bd to 9b1bc74 |
| provinces_pv1/ranges/apply_ranges.py | 9eb5147 to 1cdc768 |
| provinces_pv2a/apply_provinces_pv2a.py | 9c9fde6 to 125b401 |
| resolve_from_camp_ab/apply_brisk_walk.py | 21d6572 to 1d952f1 |
| resolve_from_camp_ab/apply_resolve_from_camp_ab.py | 084bfc0 to f957c7d |

- **D260 The patches keep theirs.** device_state.patch, glyph_light_2026-10-04.patch, glyph_text_cumulative_2026-10-04.patch and loadouts_full.patch carry dashes only in removed and context lines, which quote code and data as they were. Rewriting those lines would stop the patches applying, and they add no new text. They are left as they are, and can be deleted if they are no longer wanted.
- Both CLAUDE.md greps are still empty. Nothing is committed.

## 11. Provinces on every lens, proposed (21:50)

Magos, 21:27, with screenshots of the Reach lens (mostly black, a faint grey near the seat) and the Political lens (pastel realms, province tones barely there): provinces show only on the Political lens, and not clearly there. How should the lenses change?

- **Spec section 7d, in its own doc:** docs/provinces_v1_7d_lenses.md. With 7d inside it the main spec reached 71 KB, past what the project tool can read in one pass, and a doc it cannot read whole it cannot write back from a file. The diagnosis with its numbers, the case against first, seven changes, the tuning, the cost and Gate 7d. The main spec gains a pointer at 7d, a row in section 15, PR24 to PR29 in section 16, and amended PR1 and PR23.
- **The mock.** A flat render of a stand-in world (seed 23) through the atlas's own colour formulas compares today's Political and Reach lenses with the proposal, then shows the proposal zoomed in with names and numbers. Shared in chat as lens_mock_7d.png. It flatters today's Political lens: on flat hexes the darker border tiles read as heavy bands.
- **Found on the way.** The realm ink (A7) is 0.37 px wide at the whole-world view on a 1080-pixel screen, so realm borders there read only by their change of hue. And the placeholder names repeat badly once they are on the map, which pulls PR1 forward.
- **Rulings asked:** PR24 to PR29. No decision numbers are spent until the slice is built.

## 12. Provinces on every lens, built (22:29 to 22:50)

Magos, 22:29: "lets go with the defaults for now and then tweak from there." PR24 to PR29 ruled as recommended, one slice. Spec: docs/provinces_v1_7d_lenses.md ("As built").

- **D261 The rulings.** The defaults of PR24 to PR29, built together. PR23 is replaced by PR28.
- **D262 Widths as shares of the view.** The inks' least widths are shares of the view's height (3/1080 realm, 2/1080 province, 3/1080 rim), the labels' own measure, so the look holds at any resolution. Each ink keeps its painted width when that is wider: 0.06 realm (A7's), 0.04 province, 0.06 rim.
- **D263 One ink shader.** Unshaded; it widens each stroke along its own width axis by a uniform that PlaceCamera sets beside the label scales. The province ink is the translucent variant (alpha 0.8); the realm ink and the rim are opaque. A7's lit material is overridden, so the realm ink no longer shades with the sun.
- **D264 Where the province ink goes.** Between painted land tiles of the same kingdom in different provinces (a tile in none counts as different), each edge once, at A7's height, dashed by a stroke 0.6 of the edge. Hidden in city view.
- **D265 The rim.** Painted tiles only, so it never outlines unexplored ground; coast and map edge included; strokes 1.04 of the edge so the corners close; rebuilt only when the pointed province changes.
- **D266 The label tile.** The region is the province's painted tiles, so a name sits in the middle of what the player has seen and hints at nothing unpainted. Settlement tiles are skipped while the region has others. Worked out once per rebuild of the world and reused by every later RebuildMarkers.
- **D267 Names and numbers.** A name (spaced capitals through a FontVariation with no base font, so it follows the project's font; dark ink on a parchment outline) one line above a number. Numbers show on the Reach lens only, coloured by band. Both fade between zoom01 0.45 and 0.34 and hide in city view. RecolorTiles refreshes them, which covers a lens change.
- **D268 The Reach colours.** ReachLensColor is now the quiet base (water keeps its Political colour), so the charted ring underpaints the same base; ProvinceReach lays the bands over it from BandOf. The atlas no longer draws the kingdom-level stance read; StrategicView's 2D map keeps its own.
- **D269 WorldAtlas3D.StanceColor removed.** Its two readers were the old Reach colours. The readout's stance line uses StrategicView's StanceColor.
- **D270 BandOf keys gold on Held.** Not on the number, so the lens never shows a hold the rules have not set; not held at 60 or more reads Ready.
- **D271 The lens key.** BuildReachKey and UpdateReachKey become BuildLensKey and UpdateLensKey (two lines in StrategicView.cs). The text comes from the rules' constants; Terrain and Corruption show none.
- **D272 The stance line.** "Stance of <realm> toward the guild: <stance>." in the stance colour; "The guild rules this realm." in gold after a seizure; hidden for land in no kingdom.

**Files.** Through `Claude outputs/provinces_lens_7d/apply_provinces_lens_7d.py`: a dry run, then the run, on the Windows checkout at the readout's blobs. All six verified after writing; LF; both CLAUDE.md greps empty; a second run refuses (tested on a copy). WorldAtlas3D.Provinces.cs new (838ff2c); WorldAtlas3D.cs 6da524d to 6429483; StrategicView.ProvinceHover.cs 7106b00 to 0d88ebd; StrategicView.cs db22b78 to 341dfab; ProvinceInfluence.cs f0c5a8f to d8a6941; ProvinceSaveAssert.cs a44eca9 to dc55e3c. Tools beside the script: `tools/test_label_tiles.py` (the label tile mirror), `tools/test_world.py` (the stand-in world) and `tools/lens_mock_7d.py` (the mock).

**Verification.** The label tile mirror passes 351 labels on the scratch world and four stand-in worlds, against an independent ring search. The lexer and the scope checker pass all six files; no member collides across the partials. Not compiled: FontVariation.SpacingGlyph is the one API new to the codebase (fallback: SetSpacing with TextServer.SpacingType.Glyph), and the ink shader compiles at run time.

**Nothing committed.** The readout (7c) and this slice sit uncommitted together, with Godot's .uid files for the three new scripts still to be generated and committed with them.

## 13. The map after 7d, proposed (23:30)

Magos, 23:01, with the four lenses on a revealed map at 3840 by 2160: the map is much improved. Open points: a fractal-like overlay on the water (he took it for the noise), the navy border (a map that always fills the screen tempts him, but the menus might cover too much), cities and towns all but gone, seat names hard to read, the lunation bar wanted in the top bar in place of the Next line. The tooltip and the placeholder trees stay as they are.

- **Spec section 7e, in its own doc:** docs/provinces_v1_7e_map_polish.md. The causes from the code and the screenshots, the case against first, six proposals with their alternatives, the cost and Gate 7e.
- **Found on the way.**
  - The water's panes are the sea shadowing itself: the water layer still casts the sun's shadow, which the canvas layer stopped doing for the same artifact. The swell's noise shapes the patches, which is why it looked like noise.
  - OverviewDist fits the world to the whole viewport without the panels or the camera's pitch (about 61 degrees there), so it sizes for about 14 percent more depth than the world shows on screen. A fit inside the panels, with the pitch counted, keeps today's size within 1 percent and covers nothing.
  - A town's block is the size of a point-of-interest pip at the whole-world view.
  - ContinentShaper rings every world in ocean, so a sea past the map's edge would be true to the world.
  - The Next steps point all over the game (buildings, the column, the bar), not mostly into one panel; the top centre stays their place.
- **Rulings asked:** PR30 to PR35, with defaults. No decision numbers are spent until the slice is built.

## 14. The map after 7d, built (2026-11-04, 00:10 to 00:45)

Magos, 00:10: "defaults". PR30 to PR35 ruled as recommended, one slice. Spec: docs/provinces_v1_7e_map_polish.md ("As built"); the main spec gains a 7e stub, a row in section 15 and PR30 to PR35 in section 16.

- **D273 The rulings.** The defaults of PR30 to PR35: paper for the void, the Next line in a strip under the bar.
- **D274 The water.** The atlas's water layer casts no shadow. ExpeditionWindow3D and the shared shader are untouched; the shader fallback waits for a pane that survives this.
- **D275 The fit.** OverviewDist calls FitWorldDist (WorldAtlas3D.Frame.cs). The world fits the screen the panels leave free, as shares of the screen, with the world's depth shortened by the sine of the pitch the camera will have. PitchDegFor is the one pitch rule, read by PlaceCamera and by the fit; six rounds settle it. StrategicView sends the insets (left 352, top 96, right 16, bottom 44, in UI pixels) before SetWorld, so the first framing has them, and again when the UI's size changes. On a 1920 by 1080 UI the default world fits at distance 116.4 (it was 115.3) and draws inside the free screen.
- **D276 The view centre.** PlaceCamera sets Camera3D's HOffset and VOffset so the target shows in the middle of the free screen at every zoom. Godot's camera transform carries them, so picking and UnprojectPosition follow. FlyToTile's drawer shift now centres a beacon between the column and the drawer.
- **D277 The paper.** One MultiMesh sheet of the canvas material (PainterlyPrism mode 2, UITheme.CanvasUnseen), 6000 units square at y -0.01, is rebuilt with the tile layers. The environment's background becomes PaperVoid, an estimate of the lit paper, for anything past the far plane.
- **D278 Marks printed on the ground.** A change from the proposal. A mark drawn over everything would have covered the castle standing on its own seat, so each mark lies flat on its settlement's centre tile, 0.12 above the top, depth-tested. The blocks stand down while the marks show in full (zoom01 0.30 and out) and come back as they fade (gone at 0.20). Sizes 6, 9 and 12 pixels at 1080. Fills: parchment for a town (the province names' halo colour), ArcaneBlue for a city, Gold for a seat, Violet for the guild's seat. Seats have a parchment rim outside the ink.
- **D279 Seat names above their marks.** Bottom-aligned at their anchor, and the label stack on that tile moves half a line up, so the pieces' names stacked after it clear it.
- **D280 Draw order.** The province ink at render priority -3, the marks at -2, the labels after (their outline at -1, their text at 0).
- **D281 The halo.** MakeLabel's outline is 30 percent of the font size (at least 4) in near-black at 0.9: 26 for a seat's name, 10 for a piece's. The province names keep their own.
- **D282 The clock.** The date lines, the moon button and +1 day sit on StrategicView's own canvas layer, 91, over the global bar's centre, without the card frame, at the bar buttons' height (52). The layer shows only while the bar does (TickTopBar polls HudManager.BarVisible) and is replaced when the HUD is rebuilt. The old guard kept a freed bar in that case.
- **D283 HudManager's centre.** ClaimCentre(owner) and ReleaseCentre(owner): the bar's own date hides, and the Next button moves into a 28-pixel strip hung under the bar's centre, then back to its slot in the bar. A claim made before the bar is built applies when it is. An owner that leaves the tree without releasing is released at the next visibility refresh. The Next line pulses once (a 0.9 second brightening) on each new step, wherever it sits.

**Files.** Through `Claude outputs/provinces_map_7e/apply_provinces_map_7e.py`: a dry run, then the run, on the Windows checkout. All seven verified after writing; LF; both CLAUDE.md greps empty; a second run refuses (tested on a copy first).

- New: WorldAtlas3D.Frame.cs (f278879) and WorldAtlas3D.Marks.cs (d9a5af3).
- Changed: WorldAtlas3D.cs 6429483 to 64166fb; WorldAtlas3D.Provinces.cs 838ff2c to f894b5f; HudManager.cs 5748ab8 to 91d92ff; StrategicView.cs 341dfab to dec72fc; StrategicView.Dispatch.cs a76c5ae to 2887f9e.
- Tool beside the script: `tools/test_frame_7e.py`, a mirror of the fit and the two fades.

**Verification.** The screenshots, read at full resolution, showed the panes as straight-edged diagonals at several sizes with speckled edges. The canvas layer's comment names the same artifact. The lexer and the scope checker pass all seven files. No new name collides across the four partials or in HudManager. The mirror puts the default world inside the free screen at 16:9, 16:10, 21:9 and 4:3. Not compiled. Label3D's bottom alignment and Camera3D's offsets are read from Godot's source; the mark shader compiles at run time.

**Not done.** The two buttons at the top right still sit over the world's north-east corner at the whole-world view (the proposal's "if that bothers you").

**Nothing committed.** The readout (7c), 7d and 7e sit uncommitted together. Godot has already made the .uid files for 7c's and 7d's new scripts. It makes those for WorldAtlas3D.Frame.cs and WorldAtlas3D.Marks.cs at the next editor scan.

**The main spec is at its limit.** docs/provinces_v1.md is 59,850 bytes, just under what the project tool can read in one pass (about 60,500). The next section should first move 7c into a doc of its own.

The next decision number is D284.

## 15. The desk, the frame, a sharp map, a lighter HUD, proposed (2026-11-04, 03:45)

Magos, 03:08, after building 7e, with five screenshots at 3840 by 2160: keep the top bar and the Next tab. The map looks unfinished on the tan paper; a border, with a wall or a wooden desk behind it, would be better. Forces and "How this works" feel out of place. The left panel takes a lot of the screen; a persistent lower-left bar for the selection, as in many games, is cleaner, though he is not yet convinced. The Register's popup covers a menu or the battlefield and should have a region of its own. The map text is better but pixelated at the edges, and its transparency does not help.

- **Spec section 7f, in its own doc:** docs/provinces_v1_7f_desk_and_hud.md. Two corrections first, the case against first, PR36 to PR43 with alternatives, the numbers, the mockups, three build slices, the risks and Gate 7f-a.
- **Correction: the water.** 7e's shadow diagnosis was wrong: with PR30 built the panes are unchanged. The panes are the sky band (value noise on two turned lattices, sharpened by its smoothstep) and the speckle is the glint's hard-edged dabs, found along the bottom of the screen. His first guess, the noise, was right. The 7e doc carries the correction.
- **Correction: the text.** The halo could not fix the edges: the atlas renders 1920 by 1080 (the stretched SubViewportContainer counts design units), drawn at twice the size on his screen. Measured: UI text edges ramp over 1 pixel, map text over 3 to 5. The project font also has no mipmaps for minified 3D text.
- **Found on the way.**
  - At 16:9 the column costs the whole-world view nothing: the fit is height-bound, 6.19 pixels a unit with or without it. The case for the corner layout is where the HUD sits, not how much of the screen it takes (column 8.8 percent, corners 5.2, a compact column 3.7). The corners gain 10 percent at 16:10 and 17 percent at 4:3.
  - The bar's "Return to Campus" and the column's "To the home city" do the same thing on the strategic map; one view toggle can replace both.
  - Combat holds every corner (left panel, right column, the party chips over the log, End Turn), so the Register's combat region is proposed above the log block, provisional until a combat screenshot of this build.
  - Text naming today's controls: the hint line, two help card lines and one Register note ("pick one in FORCES").
- **Mockups:** mock_7f_layout_B.png (the corners, the Register's slip open top left, the desk and the frame) and mock_7f_layout_A2.png (a slim column), composited from the Terrain screenshot. Shared in chat; the map's names in them are still today's render.
- **Rulings asked:** PR36 to PR43, with defaults; "defaults" builds 7f-a (the map) first, then 7f-b (the HUD) and 7f-c (the Register). No decision numbers spent. The next is still D284.
- **Nothing committed** still: 7c, 7d and 7e together.

## 16. The desk, the frame, a sharp map, a lighter HUD, built (2026-11-04, 12:53 to 13:25)

Magos, 12:53: "go ahead and use the defaults to build this out." PR36 to PR43 ruled as recommended, layout B. Spec: docs/provinces_v1_7f_desk_and_hud.md, section 8 ("As built").

- **D284 The rulings.** The defaults of PR36 to PR43, built as one slice. "Build this out" asked for all of it, so 7f-a, 7f-b and 7f-c went in together rather than 7f-a first.
- **D285 The sea.** On the atlas's own water material only: the sky band off (`sky_mix` 0); the glints by zoom (WorldAtlas3D.Clarity.cs), gone from zoom01 0.30 out and full (0.35) from 0.10 in; no per-tile wobble on water, charted or painted. PR30 stays.
- **D286 A sharp map.** The atlas renders at the window's own pixels.
  - The SubViewportContainer keeps Stretch on, is sized to the window in pixels and is scaled by the inverse of the UI's factor (0.5 on his screen). TickTopBar resizes it when the window or the UI changes size.
  - MSAA 4x below a factor of 1.5, 2x from 1.5.
  - WorldAtlas3D.RenderScale carries the factor to everything that counts pixels: the drag pan and its threshold, the orbit, FlyToTile's shift, and the screen pick's radii (WorldAtlas3D.Dispatch).
  - `AtlasNativeResolution` in StrategicView.Corners.cs, set to false, restores 7e's render.
- **D287 The names.** The halo is opaque (LabelHaloInk, alpha 1). The map's labels draw with their own copy of Carlito, mipmaps on (MapLabelFont); if the copy fails to load they keep the default font. Mipmaps, not MSDF: MSDF is the next step if the names look soft. Seats stay in Carlito. The province names take the copy too, as their FontVariation's base font. That FontVariation had none, so it fell back to the project's font without mipmaps; found while recording the build and closed by a follow-up script.
- **D288 The desk and the frame.** The paper sheet and PaperVoid go.
  - The desk: a plane 6000 units square at y -0.02, unshaded procedural walnut planks, with a contact shadow along the frame's outer edge and a vignette toward the screen's edges.
  - The frame: four bars, 3 units wide and 0.5 high, in a lit wood shader with the grain along each bar. The inner edge sits a quarter unit inside the line where the outer hexes' teeth end, so none shows. A gold fillet 0.32 wide, rising 0.05, runs along the inner edge and casts no shadow.
  - The environment's background is DeskVoid (0.09, 0.06, 0.045).
  - DeskTexturePath and FrameTexturePath are empty texture slots for painted art. The shaders are strings in WorldAtlas3D.Frame.cs, so there are no new asset files.
  - FitWorldDist fits the framed outer rectangle, centred on the world's centre: 5.94 pixels a world unit at the whole-world view (6.19 before).
- **D289 The corners.** The command column retires.
  - Bottom left, 440 wide, anchored to the bottom, growing up and transparent to the mouse, from the top: Destinations, folded to its header; the chips; the picked force's panel, which hides when nothing is picked. Destinations is a card first in the stack, not the proposal's drawer, which would have run under the hint line.
  - Bottom right, 392 wide: the lens card and its key.
  - The fit's left inset falls from 352 to 16 UI pixels.
- **D290 The chips.** The forces list becomes chips in a flow: the force's name, its status as the tooltip, 34 high, a 2-pixel accent border on the picked one. The FORCES heading and the panel's background go. Muster stands at the row's end, outside the chips' flow, so it stays in city view where the chips hide. It opens the Forces screen.
- **D291 The orders.** Two to a row (a two-column grid, 6 pixels apart). A verb too long for its cell ends in an ellipsis.
- **D292 The bar.**
  - HudManager gains screen buttons: SetScreenButton(owner, id, text, tooltip, action) and ReleaseScreenButtons(owner). They sit in a slot before Menu, hidden while empty. An owner that leaves the tree without releasing is released at the next visibility refresh.
  - The strategic map's "?" (How this works) is the first.
  - On the strategic map the bar's Return to Campus is the view toggle: "Home city" on the world, "World map" in a city, through OnViewTogglePressed, so the door rules hold. A shut door greys it and its line becomes the tooltip. HudManager refreshes it with the bar. The column's toggle is gone. Every other screen keeps Return to Campus.
- **D293 The Register.**
  - The book sits in a 44-pixel slot at the bar's left end (HudManager.TryGetRegisterSlot). It is still the Register's own node on its own layer, placed over the slot. With the bar hidden it keeps its old spot (left edge, 36 percent down), not the proposal's top-left corner, so a screen without the bar behaves as it did before 7f.
  - RegisterManager.ClaimRegion(owner, rectangle, grow up or down) and ReleaseRegion(owner). The slip and the margin notes open inside a live claim. With none they keep the left edge: at x 16 when the book is in the bar, beside the book when it is not.
  - The strategic map claims 440 by 520 at x 16, 16 under the bar, growing down. It releases the region while the campus overlay is up, claims it again when the overlay closes, and releases it on leaving the tree.
  - Combat claims above its log ticker: 420 wide from the ticker's left edge, from 8 under the top inset to 8 above the ticker, growing up, claimed again whenever the ticker's rectangle changes. The party chips moved to the top centre on 2026-10-26, so the block is the ticker alone.
- **D294 The hint.** 75 percent white with a dark outline (size 4): "Pick a force at the lower left to give it orders".
- **D295 The words.** The help card now says to press Home city in the top bar, and that the row at the lower left lists the castle and the parties (click one, or its piece on the map, to give it orders; Muster opens the Forces screen). Data/Register/barks.json, strategic.first_world's note: "pick one on the map, or in the row at the lower left, to give it orders."

**Files.** Through `Claude outputs/provinces_desk_7f/apply_provinces_desk_7f.py`: a dry run, then the run, on the Windows checkout. All twelve verified after writing; LF; both CLAUDE.md greps empty; a second run refuses (tested on a copy first).

- New: WorldAtlas3D.Clarity.cs (3fbb7e9) and StrategicView.Corners.cs (96a26d4).
- Replaced: WorldAtlas3D.Frame.cs f278879 to 53010d7; WorldAtlas3D.Marks.cs d9a5af3 to 0f862f4.
- Changed: WorldAtlas3D.cs 64166fb to afebf38; WorldAtlas3D.Dispatch.cs 195e745 to 7076137; StrategicView.cs dec72fc to 707a338; StrategicView.Dispatch.cs 2887f9e to f2bbcdb; HudManager.cs 91d92ff to c03034f; RegisterManager.cs 3216561 to f03867d; Scripts/UI/CombatUI.cs 8c0fc94 to b15d420; Data/Register/barks.json acc386f to f7f7767.
- Tool beside the script: `tools/test_frame_7f.py`, a mirror of the framed fit, the corner overlaps and the glints' fade.
- The follow-up, `apply_provinces_names_7f.py`, beside it: WorldAtlas3D.Provinces.cs f894b5f to 5f678ce. A dry run, then the run; verified; both greps empty; a second run refuses.

**Verification.** No compiler, as before. The structural lexer and the scope checker pass all twelve C# files, the follow-up's included. No new member collides across the partials of WorldAtlas3D (seven files) or StrategicView (seven). No removed member is referenced anywhere in Scripts, and every member the new code calls exists. The mirror: at 1920 by 1080 the framed world draws 1437 by 899 at x 237 to 1674 and y 114 to 1013, inside the free screen, and it also fits at 16:10, 21:9 and 4:3. At the whole-world view the bottom-left stack covers 219 by 219 pixels of the framed world's south-west corner (frame and sea), and the glints are off.

**Risks** (in full in the doc's section 8): the input path at full pixels is read from Godot's source, not tested; the cost of a 4K atlas is unmeasured, with the switch above as the fallback; the mipmapped font copy is untested, and falls back to the default font; the shaders compile at run time; combat's region is placed from code, not checked against a screenshot of a fight in this build.

**Nothing committed.** 7c, 7d, 7e and 7f sit uncommitted together. Godot makes the .uid files for WorldAtlas3D.Clarity.cs and StrategicView.Corners.cs at the next editor scan. ProvinceInfluence.cs.uid is untracked too: f5195ea committed ProvinceInfluence.cs without it, so it belongs in the same commit.

**The main spec has room again.** Section 7c moved into docs/provinces_v1_7c_readout.md with its as-built notes. The main spec keeps a stub for 7c, gains a stub for 7f, a row in section 15 and PR36 to PR43 in section 16, and is now 57,302 bytes.

The next decision number is D296.

## 17. Deeds and the courts, slice PV2b-1, built (2026-11-04, 14:46 to 15:12)

Magos, 13:42, with four screenshots of the 7f build: "Anything you'd change?" I listed eight follow-ups and two for later, with the case against more polish first: the provinces still had nothing to do. 14:46: "lets go ahead an continue with the provinces work then". The follow-ups are shelved in the 7f doc, section 9, and PV2b went ahead. Spec: docs/provinces_v1_7g_deeds_and_courts.md (section 7g). The main spec gains a 7g stub, rows in section 15, and notes on PR14 to PR22 and a new PR44 in section 16.

- **D296 The cut.** PV2b-1 is the deeds and the court rules, each with a hook in today's code: PR14, PR15, PR18, PR19 (nothing to build), PR20's first half, PR21, and PR22 on its default. PV2b-2 is favors as deeds (PR16), which wait for PR44: a favor called in already has a field effect for each type, and section 7a never said how the deeds meet them. PR17 (the Patron's estate held) moves to PV2c, with the benefits it would grant. PR20's second half (the provinces of a collapse) moves to PV3, with the collapse rule.
- **D297 Estates.** CourtierState.EstateProvinceId, a province Id. ProvinceInfluence.Sync gives each courtier without a valid estate one of the realm's provinces past the capital, in index order, by their place in the court's list, wrapping round; a realm with only a capital puts them there. An estate never moves. The Seat's estate is the capital by definition and carries no floor.
- **D298 Contact first.** Floors and ill will need CourtState.HasContact. Before contact the council screen hides courtiers' names and Regard, so the map must not reveal them through a floor; the readout names only the offices.
- **D299 The floor.** 10 per point of the highest positive Regard among a province's estate holders. Decay takes a province to max(value - 2, min(value, floor)): the floor stops the fade and never lifts. The forecast's new reason, EstateFloor, shows when the floor stops the fade and the province does not gain.
- **D300 The weight.** Every positive deed passes through ProvinceCourts.DeedGain in AddToProvince: the band's percent (Hostile 50, Unknown and Received 100, Welcome 110, Favored 125, Trusted 150), rounded half up, then halved for ill will. That covers PV2a's secured sites, shard vaults and fronts, and the debug deed. Never presence, held neighbours, a fall, a seizure or a spread.
- **D301 The deeds.**
  - A site cleared (+10): the victory path, where ConsumeWorldPoi now returns the site it consumed. A site that grants staging is left out, since it counts as secured.
  - A contract (+8): CityContractService.TurnIn, at the tile the board's id names (TryBoardCenter, public so the assert can check it without paying a contract into the live save).
  - A lead (+5): LeadService.AnnounceHeld, once per true lead.
  - All three go through ProvinceInfluence.Deed, which does nothing while the interval walks (D204, D205).
- **D302 Betrayal.** An Aid intervention, won or lost, against a realm whose court rates the guild Welcome or better: every courtier there loses 1 Regard (to no lower than -3), with a line in the Herald's Report. The band is read before the loss.
- **D303 Conquest.** No floor in a Hostile court's realm, or while an open front against the realm carries the guild's bid to seize it (Warfront.PlayerSeizing). Ill will still halves. Favors already survive an Overthrown Seat; nothing to build.
- **D304 PR22 on its default.** A realm where the guild holds a province gains the +4 stability a lunation. One condition in KingdomTickSimulation.Tick; still to be ruled, and one line to revert.
- **D305 UI.** The readout gains a court line (the estates there and what their Regard does, then the realm's weight when it is not x1), the forecast its EstateFloor line, and Province Influence each realm's band and weight and each province's estates.

**Files.** Through `Claude outputs/provinces_pv2b/apply_provinces_pv2b.py`: a dry run, then the run, on the Windows checkout. All ten verified after writing; LF; both CLAUDE.md greps empty; a second run refuses (tested on a copy first).

- New: ProvinceCourts.cs (b4d1467).
- Changed: ProvinceInfluence.cs d8a6941 to f024a89; CouncilState.cs 49209b6 to 3474f7d; CouncilSaveAssert.cs 6456180 to ea75f43; ProvinceSaveAssert.cs dc55e3c to d13e301; ExpeditionManager.cs 2ee0f8c to 2b18da4; CityContractService.cs 2f80868 to da6cb72; LeadService.cs c45e9a4 to 0812dbe; KingdomTickSimulation.cs 143dd1b to b68b3bf; StrategicView.ProvinceHover.cs 0d88ebd to f7c9d17.
- Tools beside the script: `tools/influence_port.py`, `tools/scratch_world.py`, `tools/test_pv2b.py`.

**Verification.** No compiler. The mirror runs the new asserts step by step, then 28,800 randomized province-lunations with courts in play: no forecast mismatch, all eight reasons seen. PV2a's influence test passes unchanged on the extended mirror, and test_pv2b.py passes on the checkout too. The lexer and the scope checker pass all ten files (ExpeditionManager keeps its one pre-existing flag, now at line 9411). No member collides, and every member the new code calls exists.

**Nothing committed.** 7c, 7d, 7e, 7f and PV2b-1 sit uncommitted together. Godot makes ProvinceCourts.cs.uid at the next scan. Every other new script has its .uid already, and ProvinceInfluence.cs.uid is still untracked from f5195ea.

**The main spec is near its limit again:** 59,082 bytes, against the about 60,500 the project tool reads in one pass. The next section should first move sections 7a and 7b into a doc of their own.

The next decision number is D306.
