# Session log, 2026-11-05: the provinces layer built out on defaults (PV4 onward)

Continues claude/session_log_2026-11-05_provinces_pv3.md, whose last decision was D385.

**Asked:** Magos, 16:53, after PV3b was built: "Honestly i don't know how to feel about any of the numbers for this section of the game. I'd like to just build out all of the features so i can test it all under the working conditions. I'll assume your selections are a reasonable starting place."

**Plan, sent at once:** build the rest of the layer on Claude's defaults, with no ruling pass and no gate between slices, every number written down in each slice's doc to tune later. Order: PV4 (the Bastion), PV6 (the Keeper), PV5 (small places), PV7 (troops: one line in one siege first), PV8 (Standing Orders and rumours on provinces). The one ask of Magos: open Godot and let it build whenever at the machine, and paste any compile error, because there is still no C# compiler on Claude's side (both shells probed again at 16:55: no dotnet, and nuget.org, the dotnet installers and pypi all unreachable).

## 1. PV4, the Bastion (built and applied 17:17)

Spec and as-built record: docs/provinces_v1_9_bastion.md (rulings PR67 to PR73 on their defaults). Six new files and nine surgical edits through `Claude outputs/provinces_pv4/apply_provinces_pv4.py`; every starting blob checked against the device first; dry run, run, a second run refused; both em dash greps empty.

Verification: a Python mirror of the hop rules (`tools/hops_port.py`) on the assert's scratch world fixed the expectations before any C# existed (the west capital to the east's 16; to Northeast Weald 28, 26 for the Verdant Ark, 25 for the Lantern Keep or with Force Path, 27 with Verdant Passage; the east's capital to East Fields 11, 8 for the Lantern Keep or the Hourglass Redoubt, 7 bridged and 6 for the Gearspire). The structural lexer and the scope checker pass all fifteen files; the new names were checked against the whole tree on the device (the combat code's Martial Maneuvers types are ManeuverDefinition, ManeuverRegistry, ManeuverShape and ManeuverEffectDef, all distinct).

- **D386. The rest of the layer is built on defaults, without a ruling pass or a gate between slices** (Magos, 16:53). Each slice's doc carries its numbers as PR rows marked "built on their defaults, not yet ruled".
- **D387. A hop costs 8, plus the ground entered, plus the border's best crossing** (PR67, PR68): a ford 3 where every edge is an unbridged river, a ridge 3 where every edge touches the hills line, a road 1 less; 2 within the castle's province. A border with one dry, low edge has a pass. Worlds without provinces keep the old flat march.
- **D388. The chassis carry over** (PR69): cheap ground costs no surcharge and 1 less; the Lantern Keep waives fords and its camp is found 20 percent less often; the Gearspire's road saves 2; the Hourglass Redoubt's first hop is a flat 8.
- **D389. Each maneuver is a spell's second use, at the castle,** with its own Essence cost, cast from the font's own pool (10, full each new moon), apart from the expedition's grimoire pool so that neither drains the other (PR70, PR71). The spells keep their stride effects.
- **D390. The castle's province is read from its tile;** CycleState gains no CastleProvinceId, so the two can never disagree.
- **D391. A front contesting the castle's province assaults its camp at the new moon** unless the aggressor's court is Friendly or Allied, or Campward wards the camp (PR72).
- **D392. Routes are deterministic:** Dijkstra over the province graph with ties broken by fewer hops, then by the route's indices in order.
- **D393. No route line is drawn on the map;** the readout (in march mode) and the confirm carry the route and its cost. A drawn line is the first thing to add if Gate PV4 finds the cost hard to read.

## 2. PV6, the Keeper (built and applied 17:25)

Spec and as-built record: docs/provinces_v1_10_keeper.md (rulings PR74 to PR79 on their defaults). Five new files and nine surgical edits through `Claude outputs/provinces_pv6/apply_provinces_pv6.py`; same checks, same result. The hunt's expectations (it wakes in Northeast Weald, hunts by East Crownland and Northeast Fields, strikes in the west capital and draws back to Northeast Fields) were traced by hand on the scratch world's province graph.

- **D394. The Keeper wakes at the first new moon from lunation 3,** in the Convergence's capital province, or the province farthest from the castle (PR74).
- **D395. Its deck is fixed and revealed:** Hunt, Hunt, Cut Supply, Hunt, Rouse a Front, Lurk, the next card always shown (PR75). Determinism over draws, as the castle-role review recommended for the Keepers.
- **D396. Casting is loud** (PR77): any maneuver but Veil tells the Keeper where the castle stands; a veiled move and a Retrace leave no trail.
- **D397. The strike is a kingdom's assault** (PR78) for the Convergence's realm or the realm it woke in; then it draws back a hop and loses the trail. A warded camp turns it aside.
- **D398. Its mark is a violet orb labelled with its next card;** the strategic view hands it to the atlas with the warfronts, whose rebuild draws it.

## 3. PV5, small places (built and applied 17:31)

Spec and as-built record: docs/provinces_v1_11_small_places.md (rulings PR80 to PR85 on their defaults). Two new files and four surgical edits through `Claude outputs/provinces_pv5/apply_provinces_pv5.py`; same checks, same result. One collision caught before apply: the assert helper was first named AddPlace, which LeadsSaveAssert already uses in another class; it was renamed AddUnseenPlace and the slice regenerated.

- **D399. The castle surveys where it stands** (PR80, PR81): on every move and at each new moon, the unseen tiles of its province and the provinces beside it are Charted, and the places of its own province are Sighted, never a Veiled Concord node and nothing under Classic Exploration.
- **D400. The castle's roads** (PR82): within the font's reach a party walks a tile a day, four beyond, each step at the pace of the tile it leaves.
- **D401. The forward camp is a waystone** (PR83).
- **D402. The stride stays** (PR84) until the Resolve-from-Camp A/B is run and ruled. Section 10's retirement of tile-by-tile exploration is not built.

## 4. PV7, troops (built and applied 18:11)

Spec and as-built record: docs/provinces_v1_12_troops.md (rulings PR86 to PR95 on their defaults). Seven new files and seven surgical edits through `Claude outputs/provinces_pv7/apply_provinces_pv7.py`; same checks, same result, plus a trace of every call into the combat engine to its declaration and a whole-tree check of every new name. The combat code was read first (the castle defence partial, the constructs' phase, the enemy intent system, the summon seam, the gate doors, the card loader) to keep the engine hooks to five lines in CombatManager.cs.

- **D403. All six lines exist on the strategic side; in battle they fight in one siege only, the castle defence.** Section 12's gate ("one line in one siege, before six lines anywhere") is kept where it costs: the engine. The six differ in battle only by numbers and one rule each.
- **D404. A line is raised in a province held for its benefits whose ground breeds it, one line for each such province, at most six** (PR86, PR87). The cap gates raising only: losing a province does not disband a line.
- **D405. Upkeep is paid in supplies at each new moon, oldest line first, after the held provinces' yield** (PR88): a paid line refits 20, an unpaid one loses 25 and at nothing melts away.
- **D406. Ranks come from battles lived through, won or lost (1, 3, 6), each adding 1 damage and 2 HP; two doctrines a line, free to switch** (PR89).
- **D407. On the board a line is a team-0 unit no hand commands, built as a gate door is** (not player-controlled, a structure to the controls). It garrisons the deck, plans as the player's turn begins and shows its intent as enemies do, and acts after the constructs and before the enemies; a strike goes to the nearest enemy in reach when it lands; a click never strikes it (PR90, PR91).
- **D408. One Orders card a fight, Charge! or Hold Fast, on the commander's deck,** compiled by the card loader from JSON but never entered in the card database, and with no blueprint id, so no draft offers it and no mastery counts it (PR92).
- **D409. After the fight a line's strength is its HP left as a share of its full HP** (unchanged when it lost none); the fallen are struck off; the living count the battle; a debug or simulated fight leaves the army as it was (PR93).

## 5. PV8, re-specced; PV8a-1 built (applied 18:18)

Section 13 of the main spec asks for a re-spec before PV8 is built. Written as docs/provinces_v1_13_orders_and_leads.md (PR96 to PR105 on their defaults), after reading the knowledge ladder spec, the Standing Orders design (chapters III to V) and LeadService. PV8a-1 (rumors on provinces) was built and applied through `Claude outputs/provinces_pv8a/apply_provinces_pv8a.py`: three new files and four surgical edits, same checks, same result.

- **D410. PV8 splits in two.** PV8a is the knowledge ladder on provinces (rumors on provinces; companions' leads and RevealPois; the Leads card; Known and the Scrying Chambers). PV8b is Standing Orders chapters III to V (O4 to O6) on provinces.
- **D411. A rumor points to a province: its place's when true, its ring center's when false** (PR96). It keeps its ring; the province is read from the lead as it stands, so no save field changes and the ladder's asserts keep their meaning.
- **D412. The castle runs rumors down** (PR97): its survey sights the places of its own province, so a true rumor there holds true, and a false rumor pointing there is searched at its center and comes to nothing, through L4b1's own search and notes.
- **D413. The ring's label names the province, and the province card counts and quotes the rumors that point into it** (PR98).
- **D414. The build stops at PV8a-1.** PV8a-2 (PR99 to PR101) and PV7c wait for the first Godot build and the gates, because nothing since PV3a has compiled. PV8b waits for its rulings (PR102 to PR105, among them PR104: the seat as the first held province) and for the copy pass, because it builds story, not rules.

## 6. The build, and the test plan (21:15)

**The build compiled.** Magos opened Godot at 20:57 and it built the C#; he did not report it, and it was found on the checkout when he asked for test instructions. `.godot/mono/temp/bin/Debug/FracturedArcana.dll` is newer than every script in the checkout and carries every new name looked for (ProvinceLeads, TroopLines, ArmyMuster, TroopOrderEffect, KeeperHunt, CastleReach, CastleManeuvers, CastleHops, DebugAnnex, FieldGarrison, RunTroopPhase, SettleProvince, AssertArmy, AssertProvinceLeads), and Godot wrote a .uid beside each new script. A failed C# build writes no assembly, so everything from PV3b to PV8a-1 compiles. No compile fixes were owed.

**Asked:** Magos, 21:07: "Can you give me a set if instructions to test these systems?" Written as docs/provinces_buildout_test_plan.md, checked line by line against the code on the checkout: setup (back up the saves, which save to use, the two clocks, the Keeper waking on its own), Assert Round-Trips with the 22 new lines in order, then the gates in an order that shares setup: the castle (PV4 and PV5 together), rumors (PV8a-1), troops (PV7, one line before six), the Keeper (PV6, whose strike gives the lines a second battle), and last the land no one rules with the war at the camp (PV3b, PV4), because it changes the political map for good. It ends with three lunations of play with no lever, because the levers skip the pacing Magos said he cannot judge yet.

Found while writing it (no code changed; each is in the plan's section 9 or noted for the next build):

- The Orders card is dealt after the first turn's draw, so it reaches the commander's hand at the next draw, not in the opening hand. Listed as expected; it can be dealt before the first draw if Magos wants it in the opening hand.
- Owe +1 Lunation runs the lunation tick but not the day clock, so it never finishes a camp or refills the furnace; Pass time does. The plan tells the tester to Pass time between marches.
- Force Castle Assault on land no realm rules (grey land, or the guild's own) writes an assault with an empty realm id: no "The camp is attacked" dialog comes, yet the resupply is set back. The same can happen in play in the wilds, where the day's roll reads a camp with no court as Hostile (CouncilQueries.StanceFor returns Hostile for no court) and sends an assault with no realm; that predates PV3a. Candidate fix for the next build: an assault needs a realm, else it is a raid.

## 7. 7j: fixes from the first play (2026-11-07, applied 14:20)

**Asserts:** Assert Round-Trips passed on the first run; the provinces block ended "RESULT: ALL PASSED" (Magos's screenshot, 13:52). One error sat in the Output before the asserts ran; its text is not known yet.

**Asked:** Magos, 13:52, with six screenshots: the capitals clipping, the hub's text hard to read, land tiles hard to tell apart close in, province lines broken at steps, clipping at the foot of the screen close in, roads clipping into the hexes, rivers small, the march popup off-style and offset, the reveal not letting the castle march, the font not found; the army not tested yet. Every report was traced to code and fixed as slice 7j (docs/provinces_v1_7j_test_fixes.md), applied through `Claude outputs/provinces_7j/apply_provinces_7j.py`: two new files and seven surgical edits, same checks, same result. The test plan's steps A4, C1, C3, C11 and E4 were updated to match.

- **D415. A map name is rasterized at the size it shows at and sampled without mipmaps.** The seats' names (drawn at 64, shown near 45) sampled the font copy's smaller mips, which bled neighbouring glyphs into them; the province names (drawn at 24, shown larger) were clean.
- **D416. The solid inks climb the relief:** the realm ink and the province rim get an upright post at each corner where their strokes meet at different heights. The dashed province ink keeps its gaps at the corners.
- **D417. Seams between land tiles of one height, close in only:** the border ink at 24 percent, from zoom01 0.30 to whole at 0.18, never on a border or in a city.
- **D418. Roads keep to their own tile's top and step at cliffs with a riser; rivers widen from 0.36 to 0.5,** their heights at steps unchanged.
- **D419. The orthographic camera stands at least 30 back,** so its near plane never cuts the tiles close in; the view is unchanged.
- **D420. Arming a move puts its rules on the hint line instead of a notice; every dialog the strategic screen opens takes the HUD's colours; notices wrap at 460 pixels.**
- **D421. Under the debug reveal the castle may march onto unseen ground;** without it, the refusal says the map grows from the edge of the charted ground.
- **D422. Maneuvers and Army join the castle's orders card, and Maneuvers stays live with nothing learned,** saying where spells are learned (and naming the lever in a debug build).
- **D423. A city's footprint carries no props.**

Not fixed, for a ruling or for more information: every realm's capital province is named "Crownland" (the realm-naming item; default proposed: the realm's short name in front); the Output's one error; river ribbons at steps; the 8.5 MB cycle save written whole on every save.

## 8. Open

- **Gate 7j** (docs/provinces_v1_7j_test_fixes.md section 5) after the next build, then the test plan from section 3 on; Magos reports by step id.
- Next, after the gates: fix what they find (and the empty-realm assault above), then PV8a-2 and PV7c on their defaults; PV8b once PR102 to PR105 are ruled.
- Carried from the PV3 log: the PV2 feel gate; Gate B; the commit of everything since b996469 when Magos asks; the realm naming (now visible: every capital is "Crownland"); the other carried items.

The next decision number is D424.
