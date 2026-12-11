# Provinces: the test plan for PV3b to PV8a-1

Written 2026-11-05 at about 21:15, for Magos. It covers everything built since PV3a: PV3b (annexation of land no one rules), PV4 (the Bastion), PV5 (small places), PV6 (the Keeper), PV7 (troops) and PV8a-1 (rumors on provinces). Each slice doc keeps its own gate section as the reference; this runbook strings the gates together in an order that shares setup and keeps the levers from stepping on each other. Every quoted line below was checked against the code on the checkout; names and numbers in angle brackets vary with your save.

Each step has an id (C4, E7). Report by id: "E7 FAIL: ..." is all the context needed.

**Updated 2026-11-07 for the 7j fixes** (docs/provinces_v1_7j_test_fixes.md, which has its own short re-check, Gate 7j, to run first): arming March no longer opens a notice (its rules go to the hint line at the foot of the screen); Maneuvers and Army now sit in the castle's orders card under Sortie and March castle; with Reveal Strategic Map on, the castle may march onto unseen ground. Steps A4, C1, C3, C11 and E4 below say so. Section 2 passed on the first run (the provinces block ended "RESULT: ALL PASSED").

## 0. Before you start

**The build is done.** Godot rebuilt the C# at 20:57 and it compiled. `.godot/mono/temp/bin/Debug/FracturedArcana.dll` is newer than every script in the checkout, and the new code is in it: every name checked for was found (ProvinceLeads, TroopLines, ArmyMuster, TroopOrderEffect, KeeperHunt, CastleReach, CastleManeuvers, CastleHops, the annexation lever, FieldGarrison, RunTroopPhase, SettleProvince, the new asserts). A C# build writes no assembly when any file fails, so all of it compiled. No compile fixes are owed, and the plan starts at the asserts.

**The case against this plan.** Most of it runs on levers: Owe +1 Lunation, Push Front, Muster the Army, Wake the Keeper, Province Deed +20. Levers prove that the code runs and says the right words. They skip the pacing, which is the part you said you cannot judge yet. A front pushed 40 at a time, an army mustered from nothing and a Keeper woken two hops off tell you nothing about whether 8 fuel a hop, a refit of 20 a moon or a Keeper walking a province a lunation are right. Section 8 (three lunations of plain play, no lever touched) is the part that answers your question. Sections 2 to 7 only make sure nothing is broken before you spend real play on it. If you are short of time, run sections 2 and 5 and then section 8.

**Confidence**

- The C# compiles: high (see above).
- Every new assert line passes on the first run: moderate. The arithmetic was mirrored in Python before the build, but none of it has run inside Godot until now. An engine call that behaves unlike its declaration fails here first; the likeliest is the Orders card built outside the card database (the "Army battle" line).
- The strategic-map parts (march, maneuvers, the Keeper, rumors, annexation) work with no visible fault: moderate.
- The garrison in the castle defence works with no visible fault: low to moderate. It spawns units into a live fight, plans and acts between the constructs and the enemies, and deals a card built outside the database. It is the piece most likely to need a fix.
- The numbers feel right: unknown. That is section 8's question.

## 1. Setup

**A1. Back up the saves.** With the game closed, copy `%APPDATA%\Godot\app_userdata\Fractured Arcana\saves` somewhere safe. Every lever below writes the active save, and some of what they do (a fallen realm, a disbanded line, a spent lunation) cannot be undone in the game. To restore: close the game and copy the folder back.

**A2. Pick the save.** It needs a world with provinces (any world from PV1 on), the castle parked on the strategic map with its resupply finished, and the Standing Orders interval behind it: while the moon is held, Owe +1 Lunation is dropped and the log says "[Interval] ... owed lunation(s) dropped: the moon is held." Early in its cycle is better. A cycle has 12 lunations and the whole plan spends about 10:

| Section | Lunations spent |
|---|---|
| 3. The castle (PV4, PV5) | 0, unless Pass time crosses a new moon |
| 4. Rumors (PV8a-1) | 0 or 1 |
| 5. Troops (PV7) | 1 |
| 6. The Keeper (PV6) | 3 or 4 |
| 7. Annexation and the war at the camp (PV3b, PV4) | 4 or 5 |

The Owe lever's log line reads "now at L / 12". If L reaches 10, close the game, restore the backup and carry on from the section you were in. The Grand Conjunction ends the cycle after lunation 12.

**A3. Open the tools.** Run from the editor (a debug build). Settings, Developer, Developer tools, then tick Debug Mode. The panel's top line names the guild and the slot the tools act on.

**A4. Leave these off.**
- COMBAT DEBUG's launcher for the whole plan: a launcher fight never writes the army back, by design (and it switches Debug Mode off when it ends).
- EXPEDITION's "Classic Exploration (A/B baseline)": under it the castle's survey does nothing, so the Survey and Rumors on provinces asserts would fail and section 3's survey would never come.
- STRATEGIC MAP & COURT's "Reveal Strategic Map" until section 3 is done, so you can see unseen ground get charted. With it on, the castle may march onto unseen ground (a debug convenience since 7j), and C5's survey has nothing left to show.

**A5. Know the two clocks.**
- "Owe +1 Lunation" jumps the calendar to the next new moon and runs the lunation tick, but only when the strategic map next loads: leave the map and come back. It does not run the day clock, so a camp's resupply does not advance and the furnace does not refill.
- "☽ Pass time" lets the days pass to the next event: a camp's work finishing, a party arriving, the new moon. After a march the castle cannot march again until the crews finish ("The crews are still at work: N day(s) of resupply left."), and when they finish the furnace is full again. Use Pass time between marches.
- Fuel is real on the strategic map. EXPEDITION's "Unlimited Fuel" is for the 3D expedition only and does not touch the castle's march.
- The levers under STRATEGIC MAP & COURT take effect on the next map load. The ones that reopen the map by themselves: Push Front +40, Push Annex +40, Learn Maneuvers, Wake the Keeper, Muster the Army. For every other lever, leave the map and come back.

**A6. The Keeper may wake by itself.** From lunation 3, the first new moon wakes it, in the capital of the Convergence's realm or else the province farthest from the castle: "The Keeper wakes in <province>. It knows where the castle stands. Its first move: ...". That is PV6 working. It walks a province a lunation toward the castle, and its deck holds Rouse a Front (the nearest front gains 20) and Cut Supply (hops near it cost 3 more fuel). If it reaches the castle during another section, "The camp is attacked" comes up: take the fight (it exercises section 5) or Withdraw.

**A7. Where to look.**
- Godot's Output panel. Its filter box takes these tags: `[StrategicDebug]`, `[Debug]`, `[CastleMarch]`, `[CastleManeuvers]`, `[CastleReach]`, `[Leads]`, `[Keeper]`, `[Army]`, `[Troops]`.
- The map's news panel on the right ("word from the frontier"), filled as the map loads. Pass time clears it before it adds its own.
- The province readout (hover) and the province card (click ground that is not a piece, a ring or a city).

## 2. Assert Round-Trips (all six slices)

**B1.** Settings, Developer tools, VERIFICATION, Assert Round-Trips.

**B2. Expect:** every block passes as before (council, progression, armory, charters, the knowledge ladder, the interval). In the block headed "=== PROVINCES SAVE ROUND-TRIP ASSERTIONS ===", 22 lines are new. They come after "Seized capital: PASS", in this order:

- PV3b: "Annexation fields", "Annexation race", "Annexation ties", "Annexation ends", "Annexation lever"
- PV4: "Bastion fields", "Hops", "March and Retrace", "Maneuvers", "The castle in the war"
- PV6: "Keeper fields", "Keeper hunt", "Keeper trail", "Keeper cards"
- PV5: "Castle roads", "Survey"
- PV7: "Army fields", "Army raising", "Army upkeep", "Army lines", "Army battle"
- PV8a-1: "Rumors on provinces"

each as "  <name>: PASS", then the older Bands, Label tiles, Lens scales and Live world lines, and the block ends "RESULT: ALL PASSED. ...".

**B3. If anything fails:** copy the whole provinces block, from its header to its RESULT line. A failing line is followed by "    FAIL: <what> did not hold." lines that name the exact check. A "FAIL (the scratch world's provinces are not where they were)" means the scratch world generated differently, not that the rule broke. If "Army battle" fails, also copy any line tagged `[Troops] The Orders card did not build: ...` from the Output.

## 3. The castle on the province map (PV4, PV5)

Gate docs: docs/provinces_v1_9_bastion.md section 9, docs/provinces_v1_11_small_places.md section 4. Start with the castle parked, its resupply finished, and some fuel in the furnace (20 or more makes this section comfortable).

**C1. The march's rules.** Select the castle and press "⚑ March castle". Expect no notice: the hint line at the foot of the screen reads "March: click charted ground · 8 fuel a hop, more for rough ground, fords and ridges · the readout gives each province's cost · press March castle to stand down." Press March castle again: the line goes back to the map's usual hint. (The costs in full: 8 a hop, the ground entered adds its own, 3 for a ford, 3 for a ridge, 1 less where a road crosses, 2 within the castle's own province.)

**C2. The readout.** With March armed, point at provinces without clicking. Expect each readout to end " March: <N> hop(s), <F> fuel of <T>." (with " Too far on this tank." when it cannot be paid), " March: within the castle's province, 2 fuel." on its own province, and " March: no land route reaches it." on an island.

**C3. The font.** Select the castle. Its orders card (bottom left) holds Sortie and March castle, and under them "✦ Maneuvers (none known)" and "⚔ Army (0 of <n>)". Press Maneuvers: a notice says the font casts the overworld spells the guild knows, that it knows none yet, where spells are learned, and (in a debug build) the lever. Now STRATEGIC MAP & COURT, Learn Maneuvers (the map reopens), and select the castle again. Expect "✦ Maneuvers (10 Essence)". Open it: a list of eleven, each with its cost; picking one shows what it does, an "Aim:" list when it needs a target, and "Not now: <why>" when it cannot be cast.

**C4. Force Path, and the first march.** Arm March and click charted ground two or three provinces off. Expect the confirm ("March the fortress"): "To <province>, (c,r), in <N> hop(s):", one line a hop such as "  <province>: 12 (woodland +1, a ford +3)", then "Fuel: <cost> of <T>." and "On arrival the crews make camp for <D> day(s), and the castle is exposed until they finish." Look for a hop with "a ford +3" or "a ridge +3" (pick another target until one shows; a castle whose chassis waives fords never shows a ford, so look for a ridge), then Cancel. Cast Force Path ("Force Path is laid: the next march fords and climbs at no extra cost."). Click the same ground again. Expect: the ford or ridge is gone from that hop, the fuel is 3 less for each one skipped, and the confirm reads "Armed: Force Path." March. Expect the castle to walk seat to seat and the news: "<castle> marches through <N> province(s) to <province>. Fuel <F>/<M>. The crews need <D> day(s) to unpack, and the camp is exposed until they do."

**C5. The survey (PV5).** If the castle ended beside ground not yet charted, expect a second news line: "The castle's lens surveys <province> and the provinces beside it: <N> tile(s) newly charted, <M> place(s) sighted in <province>." The map now shows that province and its neighbours charted, and the places of the castle's own province sighted. (No line when there was nothing new to see.)

**C6. Hold the new province.** VERIFICATION, Province Deed +20, pressed until the log says "The guild now holds <province>." (from 40, one press does it). Click the province's ground: its card shows what holding gives, and under "The army" the lines its ground raises.

**C7. Retrace.** Cast Retrace. Expect "Retrace: the march unwinds. <castle> stands where it began, <N> fuel back in the furnace, ..."; the castle is back in its first province with no camp. Open Maneuvers again and pick Retrace: "Not now: Retrace has been cast this lunation already."

**C8. The Wayfarer's Beacon.** The font is low now: press Learn Maneuvers again to refill it (it does that every time). Cast Wayfarer's Beacon, arm March and click ground in the province you hold. Expect the confirm to end "Armed: Wayfarer's Beacon." and "The Wayfarer's Beacon brings it in among friends: no camp to make, and no refuel." March. Expect the news to end "The beacon brings it in among friends: no camp to make, and no refuel." and the castle free to march again at once.

**C9. Casting from a held province.** Open Maneuvers. Expect every cost 1 less than in C3, never below 1 (Campward 1, Deploy Waystation 4, the Beacon still 1). Cast Campward: "Campward: the next camp will be warded."

**C10. Deploy Waystation.** Cast it, aimed at a neighbouring province. Expect "Deploy Waystation: a forward camp stands in <province>. A party can stage ...". The font's reach now runs one province beyond it (Clockwork Skimmer's Aim list grows).

**C11. The party works from the castle (PV5).** Needs a field party standing at the castle; skip it if you have none and say so. Select the party and press "⚑ Move party". Expect no notice: the hint line reads "Move: click charted ground · 4 days a tile, 1 on the castle's roads · click the castle, its forward camp or a waystone to step through · press Move party to stand down." (The castle's roads run through its own province and the ones beside it.)
- Click a tile five tiles off inside the castle's province. Expect the confirm "Move the field party": "5 tile(s) on foot, 5 day(s): ...". Cancel.
- Click a tile well beyond the reach. Expect more days than tiles, approaching 4 a tile for the stretch outside the reach. Cancel.
- Click the forward camp. Expect the "Through the waystone" notice and the party standing at the forward camp.

**C12. Leave the held province, warded.** Arm March and click a neighbouring province you do not hold. Expect the confirm's "Armed: Campward." and a camp of some days. March. The forward camp goes when the castle moves. Then press ☽ Pass time until the crews finish (the news says the castle is refuelled, restocked and whole).

**C13. Ley Leap.** Refill the font if needed (Learn Maneuvers). Cast Ley Leap aimed at the province you hold (it lists held provinces within three hops). Expect "Ley Leap: <castle> folds along the ley and stands in <province>. ..."; the furnace keeps its fuel and the crews make camp. While a camp is being made it refuses: "Not now: The castle cannot leap while its crews are at work or soldiers are in the camp."

**C14. Optional.** Clockwork Skimmer aimed at a province with unseen ground: "Clockwork Skimmer: the gadget comes home with <province> on paper, ..." and its ground is charted. Verdant Passage: hops into woodland and wetland provinces read as lowland in the C2 readout until the new moon.

**By eye (the main spec's Gate PV4 and PV5):** a march across three provinces feels like moving a fortress, not filling in a form; the route and its cost are legible before the order; and the castle's position decides what the party can reach this lunation.

## 4. Rumors on provinces (PV8a-1)

Gate doc: docs/provinces_v1_13_orders_and_leads.md section 6. Use the two levers whose truth is fixed: Rumor the Nearest Place is always true, Hear a False Rumor always false. (Hear the Nearest Talk rolls true or false by its kingdom's reliability.)

**D1. A true rumor.** STRATEGIC MAP & COURT, Rumor the Nearest Place, then leave the map and come back. Expect the log: "[StrategicDebug] Rumored <place> at (x,y), <N> tiles from the castle, as lead <id>: a ring of <R> around (cx,cy). ...", and a ring on the map whose label is "Word (debug): <place>, somewhere to the <bearing>." with a last line "In <province>."

**D2. The province card.** Click that province's ground. Expect, under the places in the wild: "Rumors point here: 1. Word (debug): <place>, somewhere to the <bearing>. Stand the castle here to run them down." A province the ring does not point into shows no such line.

**D3. A false rumor.** Hear a False Rumor, then leave the map and come back. Expect the log "[StrategicDebug] <words> (false; a <Sound|Mixed|Idle> kingdom, <N> tiles from the castle): a ring of <R> around (cx,cy).", a second ring labelled with the words, the kingdom's record and "In <province>.", and that province's card counting it, with the record in brackets after the words. If a ring has no "In ..." line, its center lies outside every province (sea or unclaimed land): say so and hear another.

**D4. Run down the true one.** March the castle into the province D1 named (Pass time first if the crews are at work). Expect the survey line, then the rumor gone from the map, a desk note titled "A lead held true" and a line of news. If D1 named the castle's own province, Owe +1 Lunation and reopen the map instead: the new moon's survey does the same.

**D5. Run down the false one.** March into the province D3 named. Expect the log "[Leads] The castle's survey ran down 1 rumor(s) in province <n>.", the ring gone, a desk note titled "A lead came to nothing", a line of news, and the kingdom's record counting one more that came to nothing. Same fallback as D4 if it named the castle's own province.

**D6.** Both provinces' cards no longer have a "Rumors point here" line.

**By eye:** a rumor is a reason to send the castle somewhere, and the province is the unit you decide in.

## 5. Troops (PV7)

Gate doc: docs/provinces_v1_12_troops.md section 8. The gate wants one line in one siege first, so E1 to E8 use a single line raised the real way, and E9 adds the stress test with all six.

**E1. Hold a province that raises something.** Stand the castle in a province you hold (section 3 left you one) or hold the castle's province now with Province Deed +20. Lowland ground raises Pikes and Outriders; Woodland, Longbows; Highland and Mountain, Hillguard; Ruined ground and any province with a city, Sappers; Arid, Outriders; Arcane, Ward-adepts. Wetland, Volcanic and Frozen ground raise nothing (the card says "No line is raised from <Character> ground."), except Sappers where the province holds a city.

**E2. The card.** Click the held province's ground. Expect under "The army": "Its <Character> ground raises <lines>. The army has 0 of <n> line(s); the treasury holds <S> supplies." and a button per line, such as "Raise Pikes  (6 supplies, upkeep 1)". A button that cannot be used is greyed and its tooltip says why. In a province you do not hold the line reads "... would raise <lines>, once the province is held." and there are no buttons.

**E3. Raise one line, Pikes if you can.** Expect the notice "A line is raised": "Pikes of <province> are raised for 6 supplies. Hold the line and break charges. Upkeep 1 at each new moon; the treasury holds <S>." The card now reads 1 of <n>, and with one held province the other button greys: "The army has 1 line(s), all that 1 held province(s) can keep." If the treasury is short, the button says so; Muster the Army (E9) adds 30 supplies, but also six lines, so use it only after the one-line fight.

**E4. The Army panel.** Select the castle. Expect "⚔ Army (1 of <n>)" in its orders card. Open it. Expect the line's row: "Pikes of <province>: strength 100, Raw (0 battle(s)), upkeep 1", its numbers ("Hold the line and break charges. HP 18 of 18, armour 1, damage 4, reach 1, move 2. Hedgehog: ..."), a Doctrine list and Disband.

**E5. The assault.** STRATEGIC MAP & COURT, Force Castle Assault, then leave the map and come back. Expect "The camp is attacked" with Hold the camp and Withdraw. Choose Hold the camp. If no dialog comes, read the lever's log line: "[StrategicDebug] KingdomAssault: Soldiers of <realm id> fell on the camp ...". With no realm id there, the castle stands on land no realm rules (grey land, or the guild's own after a Seize or a claim), and the lever has no one to send: move the castle into a realm's province and press again. If the log says the castle is not parked, finish its sortie first.

**E6. In the fight.** Expect:
- In the log, early: "── The army stands garrison: 1 line(s) on the deck. They act on what they show, after your turn and before the enemy's. ──"
- The line on a free deck tile near the gangway (melee) or near the Heart (Longbows, Ward-adepts), never on the gangway, the Heart or a station.
- Above it, as each of your turns begins, a label in the guild's pale blue with a glyph and a number, as the enemies show theirs, and one log line: "Your lines: Pikes of <province> brace for 4." The glyphs: ▲ strike, ► shot, » advance, ◆ brace, ✦ ward, ◈ mend.
- "Orders lie on top of <name>'s deck: Charge! or Hold Fast, for every line." The card is dealt after the first turn's draw, so it reaches that unit's hand at its next draw (turn 2, if it played a card on turn 1 and has room). That timing is expected, not a bug.
- After your turn and the constructs' phase, before the enemies move, the line acts: "Pikes of <province> strike <enemy> for 4." or the brace's line.
- A click on the line inspects it and never strikes it. It shows in the party bar. It has no hand and you cannot move it.
- Enemies attack it as they attack a door; enemy archers prefer living targets over it.

**E7. The Orders card.** When it is in hand, play the top half, Charge! (1 mana). Expect "Charge! Every line will advance and strike." and the label changing at once to » with the damage plus 1. On another turn play the bottom half, Hold Fast (1 mana): "Hold fast! Every line holds its ground." and ◆ with 2 more armour, plus ▲ or ► when an enemy is in reach. The order lapses once the lines have acted.

**Expected labels, lines at full strength, raw, first doctrine:**

| Line | HP | No order, nothing in reach | Enemy in reach | Charge! | Hold Fast |
|---|---|---|---|---|---|
| Pikes (Hedgehog) | 18 | ◆ 4 | ▲ 4 | » 5 | ◆ 6 |
| Longbows (Volley) | 12 | ◆ 1 | ► 4 (reach 4) | » 5 | ◆ 3 |
| Outriders (Harriers) | 14 | » 5 | ▲ 5 | » 6 | ◆ 3 |
| Hillguard (Shieldwall) | 22 | ◆ 3 | ▲ 3 | » 4 | ◆ 5 |
| Sappers (Engineers) | 14 | ◆ 1, or ◈ 6 beside a hurt Heart or door | ▲ 4 (◈ 6 first) | » 5 | ◆ 3 |
| Ward-adepts (Wardens) | 10 | ◆ 1, or ✦ 5 beside an ally | ► 3 (✦ 5 first) | » 4 | ◆ 3 |

Each rank adds 1 damage and 2 HP; a line below full strength starts with that share of its HP, rounded up.

**E8. After the fight.** Expect, at the end of the log and again in the map's news: "Pikes of <province> held the castle: strength <s>." (or "lived through the castle's breaking: ..." after a defeat, or "fell at the castle."), and after its first battle " They are Blooded now." The Army panel shows the new strength and "Blooded (1 battle(s))". A line that lost no HP keeps its strength.

**E9. All six (stress).** Muster the Army (the map reopens). Expect the news "The army musters in <province>: one line of each kind at full strength, and 30 supplies for their keep." and the Army button reading above its capacity, such as "(7 of 1)": the lever ignores capacity on purpose. Force Castle Assault again and take the fight. Check E6 to E8 with six or seven lines, against the table above. If the deck is full: "<N> line(s) found no room on the deck and wait below."

**E10. Doctrine.** In the Army panel, set the Pikes to their second doctrine (Push of Pike). In the next fight expect ▲ 6 against an enemy in reach (7 once Blooded) and ◆ 2 when bracing.

**E11. Upkeep and disbanding.** Owe +1 Lunation and reopen the map. Expect "The army is paid: <cost> supplies for <n> line(s); the treasury holds <S>." first among the army's news, and every paid line 20 stronger, up to 100. With too little in the treasury: "<line> go unpaid: strength <s>." and at 0 "<line> go unpaid once too often and melt away." In the panel, Disband one: "<line> are paid off and go home."

**By eye (the gate's own question):** one line in one siege. If a pike line at the gangway reads as a companion rather than a regiment, or makes the castle defence trivial, say so before lines go anywhere else (PV7c).

## 6. The Keeper (PV6)

Gate doc: docs/provinces_v1_10_keeper.md section 7. The Keeper's cards come in a fixed order from its waking: Hunt, Hunt, Cut Supply, Hunt, Rouse a Front, Lurk, then again from the top. Have the font full (Learn Maneuvers) and the castle's resupply finished. Do not cast Campward before F3, or the wards turn the strike aside (F3 says what that looks like).

**F1. Wake it.** Wake the Keeper (the map reopens). Expect the news "The Keeper wakes in <province>, two hops from the castle. Its first move: Hunt toward <castle's province>.", a violet orb over that province's seat labelled "The Keeper: Hunt", and on that province's readout "The Keeper stands here. Its next move: Hunt toward <castle's province>."

**F2. It hunts.** Owe +1 Lunation and reopen the map. Expect "The Keeper hunts: it moves to <province>." then "The Keeper's next move: Hunt toward <castle's province>.", and the orb one province closer.

**F3. It strikes.** Owe +1 Lunation and reopen the map. Expect "The Keeper hunts: it moves to <castle's province>.", then "The Keeper falls on the castle in <province>. The crews scatter: the resupply stands at <N> day(s), and the camp must be defended. The Keeper draws back to <province> and loses the castle's trail.", then "The camp is attacked". Take the fight (your lines garrison again: a second battle for E8's ranks) or Withdraw. With a warded camp instead: "The Keeper finds the castle in <province>, but the wards turn it aside."

**F4. Cut Supply.** Owe +1 Lunation and reopen the map. Expect "The Keeper fouls the roads around <province>: a hop into it or a province beside it costs 3 more fuel until the next new moon." On the readout of that province and of each province beside it: "The Keeper has fouled the roads: a hop into it costs 3 more fuel." If the castle can march (after F3's fight, Pass time until the crews finish; that stops before the new moon that clears the roads), arm March and point there: the readout's fuel is 3 higher than before, and a confirm through it shows "the Keeper's fouled roads +3" on that hop.

**F5. Read what it knows.** Hover the Keeper's province. Its next card is Hunt, so the readout says either "Its next move: Hunt toward <province>." (where it believes the castle stands) or "Its next move: Hunt (it has lost the trail)." Every unveiled march and every cast except Veil tells it where the castle stands; within a hop it sees the castle anyway.

**F6. The Veil.** Pass time until the crews finish. Cast Veil ("Veil: the next march leaves no trail."), then march the castle anywhere (two or more provinces from the Keeper if you then want to watch it lose you at the new moon, since within a hop it sees the castle anyway). Hover the Keeper's province again. Expect its next move unchanged: still the old province, or still lost. Then cast anything else (Campward is cheap). Expect its next move to name the castle's new province at once.

**F7. Optional, one lunation.** Owe +1 Lunation once more: it hunts toward the province F6's cast told it. Its next two cards, for later play: Rouse a Front ("The Keeper stirs the war at <province>: the front gains 20.", or "The Keeper looks for a war to stir from <province> and finds none.") and Lurk ("The Keeper lurks in <province>, watching the roads."; it sees two hops while it lurks).

**By eye (the main spec's Gate PV6):** the hunter is legible a move ahead, and dodging it is a decision, not a chore. It should force a march every few lunations.

## 7. Land no one rules, and the war at the camp (PV3b, PV4)

Gate docs: docs/provinces_v1_8_fronts_per_province.md section 13.7, docs/provinces_v1_9_bastion.md section 9 step 6. This section changes the political map for good, which is why it comes last. If the Owe line already reads 7 or more, restore the backup first; then press Learn Maneuvers again and have some fuel in the furnace.

**G1. Prime a war.** Prime Warfront. Expect "[StrategicDebug] Primed '<aggressor>' → '<defender>' at pressure <n> (was <m>). Owe a lunation and return to the map. ...". If it says "BorderPressure is empty", Owe +1 Lunation, reopen the map and prime again. If it says every kingdom already has an open front, a war is open already: go to G3.

**G2. Open it.** Owe +1 Lunation and reopen the map. Expect the war's ⚔ marker on its province.

**G3. The war at the camp (PV4's last gate step).** Take the castle beside the front's province (marches, with Pass time between them). Cast Stasis Snare aimed at the front: "Stasis Snare: the front at <province> will stand still at the next new moon." Owe +1 Lunation and reopen the map. Expect "The front at <province> stands still this lunation: the guild's spell holds it." and its bar where it was. Then march into the front's province and cast Thornwall (same line). Owe +1 Lunation and reopen. Expect the front to stand still again and, unless the aggressor's court is Friendly or Allied to the guild: "The war comes to the castle: <aggressor>'s soldiers fall on the camp in <province>. The crews scatter: ..." and "The camp is attacked". With Campward up: "The war reaches <province>, but the wards hold around the castle's camp." If the front is too far for the fuel and days you want to spend, skip G3 and say so.

**G4. Break a realm.** Push Front +40, again and again (the map reopens each time; the log names the province each push moves). At 100 a province is taken and the front moves on at 60. Expect, when the defender's capital is taken, the collapse line saying how many of its provinces go to no one, and those provinces grey on the Political lens.

**G5. The bids.** Owe +1 Lunation and reopen the map. Expect "<realm> moves to annex <province>, which no one rules." for each bid. A grey province's readout ends "<realm> will annex it in about <N> lunations unless the guild holds it first (bars of 100: ...)." VERIFICATION, Province Influence: that province's line carries ", annexing: ...".

**G6. An annexation.** Push Annex +40 (the map reopens each time; it pushes the bid furthest along anywhere, and the log names it) until "<realm> annexes <province>, which no one ruled." Expect the province in that realm's colour on the Political lens, the heavy border ink moved round it, and any supply cache there passing to the realm.

**G7. The guild's say.** March the castle into another grey province (Pass time between marches). Province Deed +20 until its log line reads 40 or more. Expect the readout to add "The guild's influence here slows them." and the forecast to lengthen. Once more, to 60 or more. Expect "No one ruled <province>; the guild's hold makes it the guild's." and its bars gone.

**By eye:** over a few lunations of play after a collapse, the grey provinces read as a race the player can see coming and can enter.

## 8. Under working conditions (no levers)

This is the part that tests the numbers.

**H1.** Close the game and restore the backup, so nothing a lever did skews the play. Untick Debug Mode.

**H2.** Play three lunations with ☽ Pass time and real orders only. March the castle where you want it, by the readout's costs. Raise a line if you hold a province and can pay. Let the Keeper wake (lunation 3) and come. Follow a rumor if the castle hears one.

**H3.** At each new moon, write one line on each of these:
- The march: did 8 fuel a hop and the camp's days make a move a decision, or a chore, or free?
- The Keeper: once awake, how close, and did it force your hand?
- The army: if you raised a line, can the treasury keep it, and did it matter in a fight?
- Rumors: did one point somewhere you then went?
- The war: any grey land, any bids, anything you could have entered?

**H4.** The numbers most likely to be wrong, to watch for: the hop cost against your castle's furnace; the Keeper's pace (a province a lunation, a strike on contact); the upkeep against your supplies income; and the annexation pace (20 a lunation from one border, 5 more for each border beyond, 10 less where the guild's influence is 40 or more).

## 9. Expected oddities (not bugs)

- The Orders card reaches the hand at the commander's second draw, not in the opening hand (it is dealt after the first turn's draw). If you want it in the opening hand, say so: it can be dealt before the first draw.
- Muster the Army ignores capacity, so "Army (6 of 0)" is expected after it.
- Force Castle Assault and Force Castle Raid ignore Campward. The wards stop the real threats: the day's roll, the Keeper and the war at the camp.
- Push Front pushes the first open war, and Push Annex the bid furthest along; neither lets you choose.
- A fight from COMBAT DEBUG's launcher never writes the army back.
- The lines show in the party bar, take no orders but the Orders card, and a click on one only inspects it.
- Owe +1 Lunation does not finish a camp or refill the furnace; Pass time does.

## 10. What to send back

1. Section 2: "all PASS", or the whole provinces block if anything failed.
2. Every step that failed, by id: what you did, what you saw, the Output lines under the step's tag, and a screenshot when it is visual.
3. Steps you skipped, and why (no field party, front too far, and so on).
4. The five "by eye" answers, a line each.
5. Section 8's notes, a line per system per lunation.

With that, the next build is: fix what the gates found, then PV8a-2 (PR99 to PR101) and PV7c (troops in sieges, assaults and fronts; the deploy cards) on their defaults, unless the gates say otherwise. PV8b still waits for its rulings.
