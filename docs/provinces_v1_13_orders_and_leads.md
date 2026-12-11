# Provinces 13: slice PV8, Standing Orders and the knowledge ladder on provinces

Status: re-spec written 2026-11-05 on defaults (PR96 to PR105), as section 13 of docs/provinces_v1.md asks before any of PV8 is built. PV8a-1, rumors on provinces (PR96 to PR98), built the same evening and applied at 18:18, uncommitted, on top of PV7. The rest of PV8 (PV8a-2 and PV8b) is specified here and not built. Magos asked at 16:53 for the layer to be built on defaults; this doc says why the build stops where it does (section 1).

## 1. The case against, first

- **PV8b is the onboarding story, not the province layer.** Chapters III to V of Standing Orders (O4 to O6) are authored narrative: a city's news, Wren at the hiring hall, a road patrol, a Keeper picket, the founding moved, the standing orders read into the minutes. Their designs were ruled (U1 to U19, docs/standing_orders_first_reading_v1.md); the copy is placeholder throughout and waits for a copy pass that is Magos's. Building them on Claude's defaults would build story, not rules. A new guild still walks the First Lunation (the interval stays behind its debug switch, D143), so none of PV4 to PV7 needs them to be tested.
- **Nothing since PV3a has been compiled.** PV3b, PV4, PV6, PV5 and PV7 are about forty files and edits, with no build behind them. Each further slice adds to the surface the first build has to clear. PV8a-1 is small for that reason.
- **Rumors on provinces can make the ring pointless.** If a rumor names its province, the ring is a second, finer clue, and a player can ignore it and march the castle in. That is the intent (the castle's survey runs rumors down, PR97), but it trades the field's search (D217) for the castle's presence. Confidence that it reads better: moderate, until played.
- **A true rumor names its place's province, a false one its ring's.** Near a border a true rumor's ring can cross into the next province. The label always names where the place is, so the label never lies; the ring may. Accepted: the label is the rule, the ring is the flavour.

## 2. What X5 froze, and what changed

X5 froze Standing Orders O4 to O6 and the knowledge ladder's L4b2, L5 and L6 until the castle moved on provinces (PV4) and the party worked from the castle's province (PV5). Both are built. What changes for them:

- The castle crosses the map in hops, not tiles (PV4), so a chapter's march is a route of provinces with a fuel cost, and a patrol stands in a province on the route rather than on a tile of a road.
- The castle surveys its province and the ones beside it wherever it stands (PV5), so "the camp sights the place" becomes "the castle stands in its province".
- Held provinces give benefits (PV2c), and lines are raised in them (PV7), so the guild's seat can be its first held province.

## 3. PV8a: the knowledge ladder on provinces

### 3.1 Rumors on provinces (PR96 to PR98; built as PV8a-1)

- **PR96. A rumor points to a province.** Its place's province when it is true; the province its ring's center lies in when it is false (the province the lie claims). It keeps its ring. Read from the lead as it stands: no new save field (ProvinceLeads.ProvinceOf).
- **PR97. The castle runs rumors down.** Wherever the castle comes to stand, and at each new moon, its survey (PV5) sights every place of its own province, so a true rumor pointing there holds true at the next prune (with L4a's note); and every false rumor pointing there is searched at its center and comes to nothing (L4b1's search, D217, with its note and its kingdom's record). The field's search and the camp's whole-ring search stay as they were.
- **PR98. What the player sees.** The ring's label ends "In Northeast Fields." (LeadService.LabelFor, so the atlas's ring and the field's both say it). The province card, under the places in the wild, says how many rumors point into the province, quotes the first two in their own words with their source's record, and says the castle standing there runs them down.

### 3.2 Still to build (PV8a-2), on defaults

- **PR99. L4b2 on provinces.** A companion's lead on recruitment (the companion's JSON gains an optional `lead` block: kind, terrain, line; with no block, a line from the companion's vocation) points at the nearest undiscovered wild place of that kind and names its province; and an encounter's RevealPois outside a sortie writes that many rumors about the nearest undiscovered places to the guild's nearest force. Both are true (spec 4.6).
- **PR100. L5, the Leads card.** The command corner's Destinations card becomes Leads: a row for each standing rumor and each sighted, unvisited place, grouped by province, nearest the selected force first. Each row: the words, the stage, the source and its record, and the way there in the province layer's own terms: for the castle, the route's hops and fuel (CastleHops); for a party, its days on foot and on the castle's roads (CastleReach). A row swings the camera to its province. Anchors fold under it, closed.
- **PR101. L6, Known and the Scrying Chambers on provinces.** At each survey, the Scrying Chambers make sighted places of the castle's province Known: tier 1 one, tier 2 two, tier 3 all (S1, unchanged in substance; the camp becomes the castle's province). Known shows K1's derived facts on the province card (a fight's tier and who holds it, a table's faction, a story's signal and reward) and as a danger pip on the atlas.

## 4. PV8b: Standing Orders chapters III to V on provinces (not built)

The chapters stay as ruled (U1 to U19); these are the changes provinces make, each a default to rule before the build.

- **PR102. Chapter III, a quorum (O4).** Brannoc's memory is a companion lead naming the province of the nearest city with a hiring hall. The castle marches there in hops on the interval's rules (the calendar held, no days charged, fuel the only limit); standing in or beside the city's province puts the city on the castle's roads (PV5) for the party. The city's talk adds a rumor on provinces (PR96). Wren, the stipend and the second hire as designed.
- **PR103. Chapter IV, the seat (O5).** The Register's lead names {home}'s province. The overland march is a route of hops; the Keeper patrol stands in one province on the cheapest route, shown in the march's confirm. Marching around it is choosing another route (a waypoint province first); taking it plays Borrowed Words. The castle in {home}'s province surveys it, and the field house's picket is a small place the party dives into (X2, PV5). "Set the door" as designed.
- **PR104. The seat is the first held province.** When the door is set, {home}'s province's influence is raised to the hold line (60): the guild's first held province, with its benefits from the first sitting and room for one troop line. The standing order "The guild keeps a seat" then reads true on the map. (The alternative, no head start, leaves a new guild with nothing held for its first lunations.)
- **PR105. Chapter V, the founding (O6), and every later reading's opening.** As designed. The new-reading minute names the province and realm the door opens onto. The first new moon is the first province tick: influence, held benefits, the army's upkeep. The Keeper sleeps through the interval, since the moon is held (PV6 wakes it at lunation 3).

## 5. As built (PV8a-1)

Applied through `Claude outputs/provinces_pv8a/apply_provinces_pv8a.py` (dry run, run, a second run refused; both em dash greps empty).

| New file | Blob | What it carries |
|---|---|---|
| Scripts/Systems/Strategic/ProvinceLeads.cs | 2d664a7 | A rumor's province, the rumors in a province, the survey's search, the card's line |
| Scripts/Systems/Strategic/StrategicView.Leads.cs | d352283 | The card's line |
| Scripts/Systems/Verification/ProvinceSaveAssert.Leads.cs | b36e763 | The asserts |

| Edited | Blobs | Change |
|---|---|---|
| LeadService.cs | 0812dbe, 56cdf41 | LabelFor ends with the province |
| CastleReach.cs | 3f223bc, e38fe48 | The survey runs the castle's province's rumors down |
| StrategicView.ProvinceCard.cs | a289e6f, a2e08b0 | The rumors line, built and filled |
| ProvinceSaveAssert.cs | a2dc49c, adfeadf | AssertAll runs the PV8a asserts |

**The asserts** (one line, **Rumors on provinces**): a true rumor points to its place's province and a false one to its ring center's; the label names the province; the card counts the rumors in a province and none elsewhere; with no false rumor in a province nothing is searched; the castle in Southeast Fields runs the false rumor down with its note; the survey in Northeast Fields sights the place and the true rumor holds true; a later survey runs down a false rumor heard since.

## 6. Gate PV8a (whenever Magos tests)

1. Assert Round-Trips: the Rumors on provinces line PASSES, and the knowledge ladder block still does.
2. Hear the Nearest Talk (or Rumor the Nearest Place): the ring's label names a province; that province's card says a rumor points there.
3. March the castle into that province: the rumor holds true, or comes to nothing, with its note.

By eye: a rumor is a reason to send the castle somewhere, and the province is the unit you decide in.

## 7. Build order from here

1. **The Godot build** of everything since PV3a, and Assert Round-Trips.
2. **The gates** PV3b, PV4, PV6, PV5, PV7 and PV8a, played together.
3. **PV8a-2** (PR99 to PR101) and **PV7c** (troops in sieges, assaults and fronts; deploy cards), on their defaults unless the gates say otherwise.
4. **PV8b** (PR102 to PR105) once its rulings are made and the copy pass has a direction.
