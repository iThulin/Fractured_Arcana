# Session log, 2026-11-05: provinces slice PV2c, specified and built

Continues claude/session_log_2026-11-05_guild_screen.md, whose last decision was D343.

**Asked (12:47):** "After this change we can continue with the provinces buildout." With part B of the Guild screen's retirement applied (13:45) and Gate B handed over, PV2c was specified while Magos tests. Spec: docs/provinces_v1_7i_held_benefits.md (section 7i).

**Ruled (13:53):** "sounds good. lets go ahead and build it with the defaults". PR45 to PR50 as the spec's defaults. Built and applied by 14:30, uncommitted; the main spec got its 7i stub, its build-order row and PR45 to PR50 then.

## 1. Decisions

- **D344. PV2c is one slice:** held benefits, the Patron's estate held for them (PR17), the province card, and opened land joining a province. About twelve files, two of them new.
- **D345. Two of the main spec's benefits are reinterpreted, because as written they do nothing.** Staging anywhere is already true: a field party takes the field where it stands (Field Party v1). So the province's staging half becomes resupply: a party banks and refits anywhere in a held province, and the castle's camp there takes an ally's land's -25 on its threat roll. The font's Essence regen is overwritten by the pool's refill on every fresh deploy (`GrimoireState.BeginExpedition`), so it becomes a cast discount, the mirror of corrupted ground's surcharge. Both are rulings (PR45, PR46).
- **D346. One question for every benefit,** `ProvinceBenefits.HeldForBenefits`: held, or the estate of a courtier who is the guild's Patron. The Patron's estate counts for the benefits only: no hold news, no held neighbour's +1, no PR22 stability, no gold edge, no share of a collapse.
- **D347. The province card is the click's new last step,** after every verb `OnAtlas3DTilePicked` already has, where a click on open ground did nothing. It shows what the hover readout cannot: estates, places, the front, what holding it gives.
- **D348. Opened land joins the nearest province when Force Path opens it,** and Validate's island rule is judged on the land as built, which is what D248 left for a ruling (PR50). The alternative, never joining, costs nothing and is safe.
- **D349. The sighting line says places are "marked on the map", not "known".** Known is the knowledge ladder's word for a place visited, and these places are only Sighted: "Word comes in from North Weald, Veyra: 3 new places there are marked on the map."
- **D350. The card docks top right, 400 wide and as tall as its lines,** over the frontier news and under the readout, not as a full-height building card: one 680 wide would have covered the lens card and a third of the map for twelve short lines. It gives way to city view, to any panel or march that takes the map, and to the map's own drawers (deploy, front, cache), which dock where it does. Escape shuts it before anything else; it re-reads its province twice a second.
- **D351. The Grimoire shows the discount where it shows the surcharge:** "3+1-1" on a row, "-1 held ground" on the card. `CastCostOf` stays the one cost every cast pays, and Emulate's recast takes the discount too.
- **D352. Banking on held ground names the province** ("The hold is banked in North Weald: ..."), and wands refill there under the Scribe's Tower rule, unchanged. Only the castle's camp takes the -25: the roads', the postings' and a frozen sortie's rolls are untouched, a candidate for the PV2 gate if parties in held provinces still feel unsafe.
- **D353. Validate leaves land opened in play out of both the pieces and the islands.** Land no kingdom owns in a kingdom's province is exactly that land, because generation leaves none (`AdoptOwnerless`). On the Python port, opening each of the 50 sea tiles around the scratch world's islands one at a time broke the old rule 6 times and the new one never. The assert's causeway sits at (3,30), south of the small island, where the old rule failed. Land opened after the build and before PV2c stays in no province.
- **D354. ProvinceBenefits writes nothing to disk.** The lunation tick, the favor's spend and Force Path already mark the save dirty after it, so the assertions can run it on scratch cycles without dirtying the live save.
- **D355. The card never tells more than the map knows:** the seat is named once its tile is on the map (or under the debug reveal), and the places are counts of the kinds a party visits in person (`CampSight.WildPlace`), never names. The Patron is named among the estate holders.
- **D356. Beyond the spec's file table,** the card and the readout share one stance method (`FillProvinceStance`), GrimoirePanel.cs shows the discount (D351), and WorldData.ProvinceIndexAt's summary says which opened land is in no province.

## 2. Built

Two new files (ProvinceBenefits.cs, StrategicView.ProvinceCard.cs) and thirteen surgical edits through `Claude outputs/provinces_pv2c/apply_provinces_pv2c.py`, every blob in the 7i doc's section 11. On the device: the dry run, the run (all fifteen files verified at their expected blobs), a second run that refuses, and both em dash greps empty. Checked here: the structural lexer and the scope checker pass all fifteen files (ExpeditionManager.cs keeps its known false positive), no member name collides, and a fake checkout matched the after tree. `tools/test_pr50.py` runs the join and the island rule on the Python port, here and on the device: all pass.

Not checked: the C# build (no compiler here) and the card on screen. The first real proof is Godot's build, Assert Round-Trips ("Opened land: PASS", "Held benefits: PASS") and Gate PV2c (the 7i doc's section 8).

## 3. Open

- Gate PV2c, then the PV2 gate (main spec, section 7).
- Gate B (docs/guild_screen_retirement_v1.md, section 9), then a commit of the Guild screen's parts A and B and of PV2c when Magos asks: all of it is uncommitted, on top of b996469.
- Carried: the Assert Round-Trips report with "Favor deeds: PASS", Gate PV2b-2, the 7f frame rate, the realm naming, the Economic favor's full-health gate bug, the 7f doc's section 9 in the project.

The next decision number is D357.
