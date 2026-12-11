# Session log, 2026-11-05: provinces slice PV3 specified, PV3a built and passed, PV3b built

Continues claude/session_log_2026-11-05_provinces_pv2c.md, whose last decision was D356.

**Gate PV2c passed.** Magos, 14:46: "Everything passed the tests. Go ahead and continue." PV2c stays applied and uncommitted with the Guild screen's parts A and B.

**Asked:** continue the provinces buildout. The build order (main spec, section 15) has PV3 next: fronts per province. Spec: docs/provinces_v1_8_fronts_per_province.md (section 8 of the main spec), proposed at 14:56 with rulings PR51 to PR60. (The first copies of this log and both specs said 15:30, a slip: the ruling came at 15:05.)

**Ruled:** Magos, 15:05: "Defaults and continue." PR51 to PR60 on their defaults; PV3a built and applied at 15:45 (section 4). Gate PV3a passed at 16:01, and PV3b (annexation) was built on the defaults PR61 to PR66 and applied at 16:20 (sections 5 and 6).

## 1. What the code does today (read for the spec)

- One open front per defender (`KingdomTickSimulation.HasOpenWarfrontFor`), not one per pair as the main spec's section 8 says. It opens at 15 from the neighbour pressing hardest once pressure reaches 60, and gains about 16 a lunation at a one-step corruption lead.
- The focus is the first defender tile touching the aggressor in row order, so it always sits on the northernmost stretch of the border.
- At 100 the whole kingdom changes faction and keeps ticking; at 0 a Seize bid hands the whole kingdom to the guild without touching its court.
- The Political lens, the realm ink and the province ink all draw the home kingdom (`WorldTile.KingdomId`): a conquest changes no colour and no border on the map. The readout names a realm by its ruling faction, so after a fall a fallen kingdom's provinces read as the victor's.
- Four threat rolls (the camp, the road, postings, a frozen sortie) read the tile's home kingdom for the stance.
- Cache controllers are kingdom ids or "guild"; the Hold the line posting finds its front by id each moon.

## 2. Decisions

- **D357. PV3 is cut in two.** PV3a: rulers on provinces, fronts that walk, the capital's fall and the collapse rule (PR6) with PR20's second half, Seize per province, the guild's claim of a neutral province (PR10), every strategic reader of "who rules here", the map, the news, a debug lever and asserts. PV3b: annexation of neutral provinces (PR11). Wars against the guild's own provinces come later, with the Keeper or a slice of their own.
- **D358. The ruler is a kingdom, not a faction** (PR51, against the main spec's ControllerFactionId): everything a war touches is a kingdom's. One helper reads it, and also answers for legacy realms: a kingdom that fell whole before PV3 keeps the old model, and a realm the guild seized whole reads as the guild's on every province.
- **D359. One front per defender stays,** as the code has it. The main spec's "per pair" was never built.
- **D360. The next province starts at 60** (PR52). At 16 a lunation a capital one province behind the border falls in nine lunations (six today) and one two behind in twelve, a whole cycle; the gate watches whether kingdoms still fall.
- **D361. The strategic layer reads the ruler; the 3D expedition keeps the home realm until PV5** (PR57). Neutral ground rolls with no stance modifier; the guild's own land reads as Allied.
- **D362. The map draws rulers** (PR59), because today it never shows a conquest at all, and the gate ("a war reads as a line moving across named provinces") needs it.
- **D363. A won Seize turns the defender's court Hostile** (PR56), which P2 asked for and the code never did.
- **D364. PV3 is specified before the PV2 feel gate is played.** The case against says so first; a "Push Front +40" lever beside Prime Warfront lets both gates run without waiting out lunations.

## 3. The build (15:05 to 15:45)

Read every patch site fresh from the device (27 files, blobs checked), then wrote five new files and edited nineteen live files surgically through one generator. The spec doc's section 12 has the file list with blobs, the code map and the gate's steps.

Verification, with no C# compiler in either shell:

- A Python mirror of the front rules (`Claude outputs/provinces_pv3a/tools/fronts_port.py`) on the assert's scratch world fixed the asserts' expectations before any C# existed: the east's war on the west contests Southeast Fields (distance 1 from the capital, as Northeast Fields is; 33 border edges to 30), focus (23,22), stronghold (24,20); taken, the front moves to Crownland at (12,16), (15,15); with South Fields a third realm's the next war contests the capital at once; a war of the west on the east contests the east's Crownland at once.
- The structural lexer and the scope checker pass all 24 files. New member names checked against every partial of StrategicView and WorldAtlas3D on the device, and the class name ProvinceControl against the whole tree: no collision.
- The apply script ran on a fake checkout (dry run, run, second run refused), then on the device: dry run, run ("WRITTEN: all 24 files verified"), a second run refused; both em dash greps empty.

## 4. Decisions in the build

- **D365. PR51 to PR60 ruled on their defaults** (Magos, 15:05: "Defaults and continue").
- **D366. A Seize's Hostile turn gives the court contact.** A court with no contact reads Unknown at any score, so the penalty alone would leave it Unknown and its stance Neutral. TurnHostile sets HasContact too.
- **D367. A seized capital costs the archmage -12 and -15:** the Seize's line and the fall's line, each as written. Drop the -15 when the guild is the taker if play finds it harsh.
- **D368. The war's aggressor takes PR55's step even when the guild took the capital:** the guild still gained land from that war's collapse.
- **D369. A realm the guild rules never presses as an aggressor.** The old tick let one open fronts on its own, a path by which the guild gained kingdoms with no player act. Ruled adjacency already keeps the guild's provinces out; the guard covers worlds without provinces.
- **D370. The relief reads only the contested province,** as the spec's 3.2 says, not the kingdom's mean. A front without a province keeps the old reading.
- **D371. A taking's line goes before the cache lines it causes;** a cache that passes to no one "answers to no one now".
- **D372. Two new ends:** "halted" (nothing more of the defender within reach) and "collapsed" (a realm on either side fell). A fallen realm's own cache sieges lift with it; sieges of caches on its land go on.
- **D373. A legacy front whose focus is not on the defender's ground is sited afresh** on the province PR53 picks; one whose focus is keeps its focus and stronghold.
- **D374. The readout and the card:** the ruler note ends the kind line; the stance line is the ruler's ("No court's stance here" on the guild's own land and on land no one rules); the card's ruler line replaces "Controller: it follows its realm."; the place card adds the note; the warfront drawer names the province and what each end of the bar does; a realm fallen with its capital is named by its own name in the readout, since its faction is now the victor's.
- **D375. The map's colours:** the guild's own land in UITheme.Gold darkened 18 percent, land no one rules in a warm grey (0.47, 0.46, 0.44), a kingdom in its own colour; read once a rebuild.
- **D376. Push Front +40 opens the map afresh** after the push, as the interval levers do, so the gate sees each taking at once.
- **D377. The asserts are a partial of ProvinceSaveAssert** (ProvinceSaveAssert.Fronts.cs), so they reuse its scratch world and helpers with no change of visibility; KingdomTickSimulation gives them internal hooks (OpenFront, Settle, MigrateLegacyFronts, ContestedProvince).

## 5. Gate PV3a passed, and PV3b built (16:01 to 16:20)

**Gate PV3a passed.** Magos, 16:01: "ok it works, let go ahead and continue building out this path." The report did not itemize the steps; it is recorded as the gate passing. PV3a stays applied and uncommitted.

**Built:** PV3b, the annexation of land no one rules (PR11). Its numbers had never been ruled, so they are PR61 to PR66 in the fronts doc's section 13, built on their defaults and open to change at the gate. Two new files (KingdomTickSimulation.Annex.cs, ProvinceSaveAssert.Annex.cs) and seven surgical edits (Province.cs, KingdomTickSimulation.cs, ProvinceControl.cs, StrategicView.Rulers.cs, StrategicDebug.cs, DebugToolsPanel.cs, ProvinceSaveAssert.cs), every starting blob checked against the device first.

Verification, with no C# compiler in either shell:

- The Python mirror gained the annexation rules (`Claude outputs/provinces_pv3b/tools/fronts_port.py`), and `annex_scenario.py` ran the asserts' scenario on the scratch world before any C# existed: after the west's fall the east bids 35 a lunation for Northeast Fields (four borders) and 25 for Far South Fields, Lostmere 20; Northeast Fields goes to the east in the third lunation and Far South Fields in the fourth; bars at 80 and 90 go to Lostmere, at 75 and 80 to the east; a realm cut off loses its bar; three pushes of 40 annex Northeast Fields.
- The structural lexer and the scope checker pass all nine files. New member names checked against every partial of KingdomTickSimulation, ProvinceControl, StrategicView and ProvinceSaveAssert on the device: no collision (the only `Beats` elsewhere are fields of other classes).
- The apply script ran on a fake checkout (dry run, run, second run refused), then on the device: dry run, run ("WRITTEN: all 9 files verified"), a second run refused; both em dash greps 0 lines.

## 6. Decisions in PV3b

- **D378. PR61 to PR66 built on their defaults without a ruling pass.** Magos asked to continue down the path, and PR11 itself was ruled on 2026-11-03. Every number is a constant in KingdomTickSimulation.Annex.cs, so the gate can change any of them in a line.
- **D379. A lunation's bids are simultaneous:** every bid is read before any is settled, so an annexation does not speed a neighbouring bid in the same lunation.
- **D380. Annexation runs in the kingdom tick, before the fronts advance,** after the influence tick's hold claim. Land a fall leaves to no one is first bid for the lunation after the fall, and the guild's claim always comes first.
- **D381. Who may annex:** a kingdom with a state in the cycle that has not fallen. The guild claims by holding, never by a bar. A "wild" province (land no kingdom owns) is never annexed. The Convergence's realm annexes like any other, and since no war opens on it, what it annexes it keeps: watch it at the gate.
- **D382. Bars follow the border:** rebuilt each lunation from the realms that border now, so a realm cut off loses its bar at once; SetRuler clears every bar on any change of hands.
- **D383. The news:** "X moves to annex P, which no one rules." on a bid's first lunation (again if a realm lost its bar and comes back); "X annexes P, which no one ruled." before the cache lines it causes; X named by its ruling faction, as the war's news names an aggressor.
- **D384. The forecast is the lunation's rule run forward** (AnnexForecast), shared by the readout and the asserts, worded "in about N lunations" because a war, the guild's influence or a new bidder can change it. A grey province no realm borders says so.
- **D385. The asserts are a partial of ProvinceSaveAssert** (ProvinceSaveAssert.Annex.cs), reusing FrontCycle and AddCache; the first lunation runs through the whole Tick, so the wiring is asserted too.

## 7. Open

- **Gate PV3b** (the fronts doc's section 13.7): Assert Round-Trips (five new Annexation lines), then a collapse, Owe +1 Lunation for the bids, Push Annex +40 to an annexation, and the guild's influence slowing a race and claiming a province.
- **PV4, the Bastion** (main spec, section 9), is next on the build order. It needs a spec with rulings before any build: the hop costs, the maneuver spells and the font's reach are all open questions.
- The PV2 feel gate (main spec, section 7).
- Gate B (docs/guild_screen_retirement_v1.md, section 9), then a commit of the Guild screen's parts A and B, PV2c, PV3a and PV3b when Magos asks: all uncommitted, on top of b996469.
- Carried: the Assert Round-Trips report with "Favor deeds: PASS", Gate PV2b-2, the 7f frame rate, the realm naming (the readout names realms by faction and the news names aggressors and annexers by faction, while a fallen realm is named by its own name), the Economic favor's full-health gate bug, the 7f doc's section 9 in the project, the 7i doc's status line (its gate line, not yet written to the project).

The next decision number is D386.
