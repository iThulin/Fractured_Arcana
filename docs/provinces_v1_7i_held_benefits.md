# Provinces 7i: slice PV2c, what holding a province gives

Status: proposed 2026-11-05, 14:00; rulings PR45 to PR50 ruled the same afternoon ("lets go ahead and build it with the defaults", 13:53); built and applied by 14:30 through `Claude outputs/provinces_pv2c/apply_provinces_pv2c.py`, uncommitted (section 11). Section 7i of docs/provinces_v1.md. PV2c closes PV2: after it, the PV2 gate (the main spec's section 7) is the next thing to play.

## 0. Asked

Magos, 12:47: "After this change we can continue with the provinces buildout." The change (the Guild screen's retirement) was applied by 13:45. The build order (main spec, section 15) has PV2c next: held benefits, the Patron's estate held (PR17), the province card, and land opened in play joining a province.

## 1. The case against, first

- **Half the promised benefits do nothing in today's game as written.** The main spec (section 7) was written before Field Party v1 and the reset-on-deploy Essence pool shipped. "Stage anywhere in the province" is already true: a field party takes the field from whatever tile it stands on (`StrategicView.OnPartyTakeTheField`). "The font regains Essence while the castle stands in a held province" is worthless as worded: `GrimoireState.BeginExpedition` refills the pool to full on every fresh deploy, so a regen between sorties is overwritten by the next one. Sections 3.1 and 3.2 replace both with the nearest benefit that does something. That is a reinterpretation, and it is flagged as one (PR45, PR46).
- **Benefits feed a snowball.** Holding pays supplies and cheaper spells, which fund the postings and sorties that hold more. Against that: held provinces still fade away from the castle (decay 2 a lunation), the numbers are small (three held provinces yield what one supply cache does), and the PV2 gate is where they get tuned. Confidence in every number: low until the gate.
- **The province card competes with the map's verbs.** A click on open ground did nothing, which is why it can open the card, but the hover readout (7c) already shows the name, the influence and the forecast. The card earns its place only with what the readout cannot show: estates, places, the front, what holding it gives. If playtest shows nobody opens it, drop it before PV3 adds its controller line.
- **Opened land is rare.** Only Force Path turns water into marsh. Joining it to a province costs a rule change in `ProvinceBuilder.Validate` (section 7) for a few tiles a cycle. The alternative, leaving it outside every province for good, costs nothing and is already safe (a deed there counts for the nearest province, D246).
- **Troops recruiting in held provinces is PV7,** and the staging-point network's retirement is PV4. PV2c does neither.

Why proceed anyway: PV2's whole point is that holding a province is a decision (Gate PV2), and before PV2c holding gave nothing but a gold edge on the lens and +4 stability for its realm (PR22). Without benefits the gate cannot pass, whatever the deed density.

## 2. What the spec promised, and what today's game makes of it

| Promised (main spec, section 7) | Before PV2c | PV2c (built) |
|---|---|---|
| Stage anywhere in the province | Already true: a field party takes the field where it stands | Nothing to add for staging. The province's half of it is resupply (3.1) |
| Resupply anywhere in the province | A party banks its hold, and refills wands (Scribe's Tower II), only at a staging anchor (`FieldMarch.BankHere`); an exposed camp is rolled against day by day (`CastleThreats`) | A party banks and refits anywhere in a held province; the castle's camp there takes an ally's land's threat modifier (3.1, PR45) |
| The font regains Essence | The pool refills on every fresh deploy; regen exists only inside a sortie (Rest +3, Outpost full, Arcane Ground +1 a step, Ley Tap) | Casting from a tile of a held province costs 1 Essence less, never below 1: the mirror of corrupted ground's surcharge (3.2, PR46) |
| Its sites show as Sighted | Places become Sighted (`WorldPoi.Discovered`) by camp sight and by what parties see in the field | Every undiscovered place in a held province is Sighted at the new moon (3.3, PR47) |
| A supply yield | Supplies come from caches (6 a lunation, 9 overseen) and carried holds; postings cost 1 to 4 a moon | +2 Supplies a lunation for each held province; the Economic favor's deed doubles its estate's next yield (3.4, PR48) |
| Troop lines recruit there | No troops | PV7 |

## 3. The benefits

All of them read one question, asked by one function, `ProvinceBenefits.HeldForBenefits(cycle, province)`: the province is held (`Province.Held`), or it is the estate of a courtier who is the guild's Patron (section 4). "Held" below means held for its benefits.

### 3.1 Resupply (PR45)

- **Banking and refitting.** `FieldMarch.BankHere` runs when a party arrives or steps through a waystone. It banked a party's hold only at a staging anchor. It now also banks on any tile of a held province, and refills wands there under the Scribe's Tower rule (tier II): the guild's people keep a counting house there. The report reads "The hold is banked in North Weald: ...". At a staging anchor it reads as before.
- **The castle's camp.** `CastleThreats` gives an exposed camp a 25 percent chance a lunation, rolled day by day, moved by the realm's attitude to the guild (Hostile +25, Unfriendly +10, Friendly -15, Allied -25). A camp on a tile of a held province adds the Allied -25 on top, floored at 0: the locals warn the crews. Scripted threats (`ForceThreat`) are unchanged, and so are the roads' and the postings' own rolls (`FieldThreats`, `PostingThreats`, `SortieThreats`).
- **Rejected: a held province's seat as a waystone.** `FieldMarch.IsWaystone` keeps teleports to the castle, built waypoints and the dock on purpose ("if every anchor were a teleport target the map would have no distance in it"), and the Teleport Sigil already widens that network as a building's reward. Making held seats waystones would undo both.

### 3.2 The font (PR46)

`OverworldSpellManager.CastCostOf` is the spell's cost plus the off-caster tax plus corrupted ground's surcharge (casting from a tile of corruption tier T costs T more). It gains a fourth term, `HeldGroundDiscount`: casting from a tile of a held province costs 1 less, and the discount never takes a cost below 1. Emulate's recast takes it too. The Grimoire shows it where it shows the surcharge: a row reads "3+1-1" and the card "-1 held ground". Alternatives not taken: +1 Essence for each stride step in a held province, as Arcane Ground gives (too strong: a pool of 10 becomes bottomless at home); or a sortie that sets out from a held province starts 3 over its pool (one-off, and invisible after the first cast).

### 3.3 Sighted (PR47)

At each new moon, every undiscovered place in a held province becomes Sighted through camp sight's own write (`WorldPoi.Discovered`, the tile charted, never downgraded), under its rules: sighting never grants staging, a Veiled Concord node is never sighted, and nothing is sighted under the Classic Exploration debug switch. A lead on a place now Sighted resolves (`LeadService.Prune`). One line of frontier news per province: "Word comes in from North Weald, Veyra: 3 new places there are marked on the map." The proposal's "known" became "marked on the map", because Known is the knowledge ladder's word for a place visited (D349). A province held mid-lunation is sighted at the next new moon, not at once: one hook, in the lunation, and the news arrives with the rest of the moon's.

### 3.4 Supply yield (PR48)

At each new moon, after the influence tick, every held province adds 2 Supplies to the treasury (`CycleState.Supplies`), in one line of news with the total ("The 3 held provinces send 6 supplies."). The Economic favor spent as its deed (PV2b-2) also doubles its estate's yield at the next new moon, if the estate is held then: `Province.YieldDoubledLunation` (new, additive, round-trip asserted) records the lunation it applies to, and the first new moon that reaches it spends it, held or not. This is PR44's deferred half. The favor's preview, its general line and its report say so.

## 4. The Patron's estate (PR17)

Approved 2026-11-03 with PR14 to PR21: "While a courtier is the guild's Patron, their estate is held for its benefits whatever its influence." Built in `HeldForBenefits`, and only there:

- It counts for sections 3.1 to 3.4.
- It is not Held. It gives no hold news, no held neighbour's +1, no PR22 stability, no gold edge on the Reach lens, and it does not count toward a collapse's guild provinces (PR6).
- The readout and the card say "Held for its benefits: the Patron's estate" (`ProvinceBenefits.PatronNote`), and the card names the Patron.
- It reads each court's Patron list as the council screen does (`CourtState.IsPatron`). Patron slots are unchanged (`CouncilTick`: Embassy-gated, one more under the Patronage doctrine).

## 5. The province card (PR49)

- **Opening it.** A click on the world map that hits nothing else opens the card of the clicked tile's province. "Nothing else" is the order in `OnAtlas3DTilePicked`, unchanged: city view, march mode, the deploy drawer, a supply cache on the exact tile, a front within 1, a staging beacon within the snap tolerance. The card is the new last step, where a click did nothing. A click on another province swaps the card; a click on water or on ground not yet on the map, Escape, or the card's Close shuts it. The lens key now says "Point at a province for its numbers; click it for its card."
- **What it shows.**
  - Name, ground and realm (the readout's line); the seat (the settlement's name once its tile is on the map, "a settlement not yet on the map" before, or "No settlement") and the size in tiles.
  - The realm's stance (the readout's line, in its colour).
  - The guild's influence: the readout's bar with the 40 and 60 marks, the hold line or the loss line (with the Patron's note), and the next lunation's forecast with its reason.
  - "Controller: it follows its realm." until PV3 gives provinces their own.
  - A front whose focus lies in the province: its two realms and its Advance.
  - Estates: the readout's court line (the courtiers estated there, with their Regard once the court knows the guild, the floor, ill will, the court's weight), and the guild's Patron among them by name.
  - Places in the wild (the kinds a party visits in person): known, sighted and not yet seen, counted, never named.
  - What holding it gives: five lines in the rules' own numbers, lit when it is held for its benefits and dim when not, under the reason ("Held", "Held for its benefits: the Patron's estate", or "Not held. The guild has these here at 60 influence.").
- **Where it sits.** Top right under the HUD bar, 400 wide, as tall as its lines, so the map stays live beside it and the lens card in the bottom right stays in view. The proposal said the building cards' width and offsets; a full-height card 680 wide would have covered the lens card and a third of the map for twelve short lines (D350). It draws over the frontier news and under the readout. It gives way to city view, to every panel or march that takes the map, and to the map's own drawers (deploy, front, cache), which dock where it does. It re-reads its province twice a second.

## 6. Data

| Field | Where | Why |
|---|---|---|
| `YieldDoubledLunation` (int, default -1) | Province | The Economic favor's doubled yield (3.4). Additive; ProvinceSaveAssert round-trips it and checks its default on sparse JSON |

Everything else is derived: held for its benefits, the discount, the yields, the card. No version bump.

## 7. Opened land joins a province (PR50)

- **When.** `ExpeditionManager.SpellForcePath` turns a water tile into marsh. In the same step, the new land joins a province (`ProvinceBenefits.JoinOpenedLand`): the nearest tile of a province, by the breadth-first walk in direction order that deeds off the provinces already use (D246, `ProvinceInfluence.NearestProvince`, 12 hexes). `ProvinceBuilder.AdoptTile` gives `ProvinceMap` its index, grows `TileCount` by one, and adds every province across one of its edges to both neighbour lists, kept ascending. The tile keeps its empty KingdomId (PV1's rule: opened land is nobody's kingdom).
- **Validate.** PV1's island rule says a province is one body plus, at most, whole islands of its realm. A causeway to an island broke that: the island's piece was no longer a whole island. So Validate now reads both a province's pieces and its realm's islands on the land as built: land no kingdom owns in a kingdom's province is left out, and generation leaves no such land (`AdoptOwnerless`), so that is exactly the land opened in play. Every other check is unchanged. On the Python port, opening each of the 50 sea tiles around the assert's two islands one at a time broke the old rule 6 times and the new one never.
- **Land opened before PV2c** keeps what it had: opened before the build, it joined a province at the build; opened after the build, it stays in none, and a deed there still counts for the nearest province.
- **The lens and the readout** draw the tile as its province's.
- **Alternative not taken: never.** Keep opened land outside every province for good.

## 8. Build, checks and the gate

**One slice,** one apply script, `apply_provinces_pv2c.py`, with two new files beside it. Section 11 has the blobs.

| File | Change |
|---|---|
| Scripts/Systems/Strategic/ProvinceBenefits.cs | New: HeldForBenefits, EstatePatron, PatronNote, the new moon (sighting, yields), DoubleNextYield, the tile reads, JoinOpenedLand |
| Scripts/Systems/Strategic/StrategicView.ProvinceCard.cs | New partial: the card |
| Scripts/Systems/Strategic/StrategicView.cs | The new moon calls the benefits after ProvinceInfluence.Tick; the click's last step opens the card; Escape shuts it; _Process ticks it |
| Scripts/Systems/Strategic/StrategicView.ProvinceHover.cs | The Patron's note in the readout; the stance line shared with the card (FillProvinceStance); the lens key names the card |
| Scripts/Systems/Strategic/FieldMarch.cs | BankHere on held ground, wands included |
| Scripts/Systems/Strategic/CastleThreats.cs | The held province's modifier |
| Scripts/Systems/Overworld/Spells/OverworldSpellManager.cs | HeldGroundDiscount in CastCostOf and Emulate |
| Scripts/Systems/Overworld/Spells/GrimoirePanel.cs | The discount in the rows and the card |
| Scripts/Systems/Strategic/FavorDeeds.cs | The Economic deed marks its estate's doubled yield, and says so |
| Scripts/Systems/Overworld/WorldGen/Province.cs | YieldDoubledLunation |
| Scripts/Systems/Overworld/WorldGen/WorldData.cs | ProvinceIndexAt's summary (comment only) |
| Scripts/Systems/Strategic/ProvinceInfluence.cs | NearestProvince |
| Scripts/Systems/Overworld/WorldGen/ProvinceBuilder.cs | AdoptTile; Validate judges islands on built land |
| Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs | Force Path's marsh joins a province |
| Scripts/Systems/Verification/ProvinceSaveAssert.cs | The field and its default; "Held benefits"; opened land joining, and a causeway |

**Tuning (ProvinceBenefits).**

| Constant | Value | Meaning |
|---|---|---|
| HeldYield | 2 | Supplies a lunation per held province |
| HeldCastDiscount | 1 | Essence off a cast from a held province, never below 1 |
| HeldCampModifier | -25 | Percent on the camp's threat roll, floored at 0 |

**Gate PV2c (Magos, mechanical):**

1. Assert Round-Trips passes, "Opened land: PASS" and "Held benefits: PASS" among the province checks.
2. Hold the castle's province (Province Deed +20 from 40), then Owe +1 Lunation: Supplies +2 and the line "The held province sends 2 supplies."; every unseen place in the province Sighted, with a "Word comes in from ..." line.
3. A field party carrying a hold walks into the held province: "The hold is banked in <province>: ...".
4. With the castle's sortie in a held province, the Grimoire's rows read one less ("-1"), and the card says "-1 held ground".
5. A click on open ground opens the province card; another province swaps it; water closes it; so does Escape.
6. A Patron's estate, not held, reads "Held for its benefits" in the readout and on the card, and yields at the new moon; its realm gains no stability from it.
7. Force Path turns water to marsh: back on the map, the readout names its province, and Province Report says "Checks: all hold".

Then the PV2 gate (main spec, section 7): across a lunation's play, a decision a turn about which province to work, and parking without deeds never holds a province.

## 9. Rulings

Ruled 2026-11-05, 13:53: the defaults ("lets go ahead and build it with the defaults").

| Id | Question | Ruled | Other ways |
|---|---|---|---|
| PR45 | "Stage and resupply anywhere in the province", now that staging already is | Bank and refit anywhere in a held province; the castle's camp there at -25 on its threat roll | Held seats as waystones (undoes the waystone design and the Teleport Sigil); or nothing (staging is done) |
| PR46 | "The font regains Essence", now that the pool refills on every deploy | Casting from a held province costs 1 less, never below 1 | +1 Essence a stride step in a held province; or +3 over the pool for a sortie that sets out from one |
| PR47 | Sighted | Every undiscovered place in a held province, at the new moon, under camp sight's rules | At once when the province is held (a second hook, in every deed) |
| PR48 | Supply yield | +2 a lunation per province held for benefits; the Economic favor doubles its estate's next one | +1, or +1 and +1 more for a settled seat |
| PR49 | The province card | Opens on a click that hits nothing else, on the world map | A key or a right-click; or no card (the readout is enough) |
| PR50 | Opened land | Joins the nearest province when it opens; Validate judges islands on built land | Never joins (costs nothing; deeds there already count for the nearest province) |

PR17 was approved on 2026-11-03 and is built as section 4, with no ruling needed: held for its benefits only.

## 10. Not in PV2c

- Troops recruiting in held provinces (PV7).
- Retiring the staging-point network (PV4).
- A province's own controller and per-province fronts (PV3); the card's controller line waits for them.
- Real province names (PR1).
- The Economic favor's full-health gate (an open bug from PV2b-2, separate from its yield).
- Held ground on the roads' and the postings' threat rolls: only the castle's camp changes. A candidate for the PV2 gate if parties in held provinces still feel unsafe.

## 11. As built (2026-11-05)

Decisions D349 to D356 are in claude/session_log_2026-11-05_provinces_pv2c.md.

**Files and blobs.** `apply_provinces_pv2c.py` checks every starting blob, refuses if either new file exists, and writes each file at the blob it was validated at:

| File | Before | After |
|---|---|---|
| ProvinceBenefits.cs | new | 9626f11 |
| StrategicView.ProvinceCard.cs | new | fed6c16 |
| Province.cs | 25d3425 | a8a53c5 |
| WorldData.cs | 6f2bc2e | 4da0fae |
| ProvinceBuilder.cs | e2dc2a6 | 50ee6b6 |
| ProvinceInfluence.cs | 2b44505 | ff4112f |
| StrategicView.cs | 3d01c77 | 657b659 |
| StrategicView.ProvinceHover.cs | f7c9d17 | 916b0fc |
| FieldMarch.cs | 29966db | 0a462ce |
| CastleThreats.cs | 9fcc93b | d05ce5a |
| OverworldSpellManager.cs | 7a69d92 | dd0fbda |
| GrimoirePanel.cs | 2c25db0 | 0c63415 |
| FavorDeeds.cs | 0b1af8f | 3f1dc20 |
| ExpeditionManager.cs | 472d2fd | 1b241a2 |
| ProvinceSaveAssert.cs | ae8d5e1 | 082ebbb |

StrategicView.cs starts from the blob the Guild screen's part B left (3d01c77), so this applies on top of the uncommitted Guild work. On the device: the dry run, the run (all fifteen files verified) and a second run that refuses; both em dash greps empty.

**Checked here.** No C# compiler is available. The structural lexer and the scope checker pass all fifteen files (ExpeditionManager.cs keeps its one known false positive, a lambda's `c` at its party pool, unchanged); no new member collides in StrategicView's partials or the edited classes; both em dash greps are empty on every file. The script ran on a fake checkout: the dry run, the run (every file verified against its expected blob) and a second run that refuses. PR50 ran on the Python port of ProvinceBuilder (`tools/test_pr50.py`, with the port and the assert's scratch world beside it in `tools/`, run here and on the device): the assert's opened tile at (32,6) joins the nearest province and every rule holds; the assert's causeway at (3,30), south of the small island, joins the mainland province below it rather than the island's own, which broke the old island rule and keeps the new one. The first real proof is Godot's build plus Assert Round-Trips.

**What the assertions add.** Province: the new field round-trips, and sparse JSON loads it as -1. Opened land: the tile opened after the build joins the nearest province once, which counts it, and every rule holds; a causeway to an island joins a province and every rule holds. Held benefits: the constants; held, a Patron's estate and neither; the Patron's estate not Held; the readout's note only there; the tile reads; the yield (2 each, in one line), the mark waiting for the next new moon, paying twice once and spent on a province not held, then the plain yield; sighting at the new moon (a place in each held province Sighted and its tile charted, one line each beside the yield's; a Concord node and a place in a province not held left alone; nothing under Classic Exploration).

**Not verified.** The card's look and layout on screen, and the C# build itself. A click on a piece (the castle, a party) never reaches the card: `WorldAtlas3D`'s click goes to `TryDispatchScreenPick` first, which raises PiecePicked and returns. Confidence that the slice compiles and the assertions pass on the first build: moderate-high.
