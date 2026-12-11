# Standing Orders O3b: the held world (rails on the interval's dives)

**Status, 2026-11-03:** asked for ("I think we need to put some rails on the dives a player can do. If they just have infinite time or resources a smart player will abuse the mechanic and clear as much as possible before they progress the story"), and decided under the standing delegation (D198 to D207). It answers finding 1 of `docs/standing_orders_o3_chapter_two_v1.md`. Written to the Mac at about 00:30 your time, over `00f7cbb` (your commit of O1b to O3), in two passes: the first (D198 to D203) from the design read, the second (D204 to D206) from three routes the build's own read found before anything was played. Not yet built or played; see `claude/session_log_2026-11-03_o3b_held_world.md`.

**Status, later the same night:** you played it; the hold works, but "Not yet" felt hollow as a boundary. O3c (D208 to D211) gives the hold its reason in the fiction: until the guild first sits, the only business in order is founding it. It replaces D198's line with a line per kind of place, and renames D202's explanation to `interval.out_of_order`. See `docs/standing_orders_o3c_out_of_order_v1.md`.

---

## 0. The counterargument

**A held world is a museum.** It shows places the party cannot touch, which teaches that a sighted place can be passed by. The first real fights after the founding then come as a surprise.

The answer:
- the game already says the moon is held, and the arc's design says the world holds still while you learn; this makes the field agree with both, with one explanation the first time it matters (D202);
- it cannot strand the player, because the errand's own places are never held; a budget can, because the arc's own dives would draw on it;
- the reading's world stays whole: every place sighted in the interval is still there at the first new moon, and that knowledge is the interval's only head start (D207).

Confidence: high that it closes clearing and farming (every route a dive pays through was read, section 1, and the second pass closed the three the first read missed); moderate on how it feels, until played.

---

## 1. Every way a dive pays today (read in `ExpeditionManager`, `OverworldFactionManager`, `FogOfWarManager`, `OverworldSpellManager`, `CastMasteryTracker`, `CouncilEcho`, `CompanionInjurySystem`, `LoyaltyEvents`, `CompanionPerks`, `BuildingEffectApplier`, `Facets`, `ProgressionSweep`)

While the moon is held a dive costs no days, so each of these can be repeated without end:
1. **Places:** fights, refuges, story and meeting places, prisons and outposts pay gold, splinters, items and mastery, and spend the reading's places.
2. **Shard zones and facet sites:** a guardian's gate, a sanctum's fragment, a blight site's facet. These are permanent progress.
3. **Patrols and the caravan:** a patrol's ambush is a fight that pays, and the caravan trades.
4. **The dive itself:**
   - the buildings' run-start gold (`RunBonuses.BonusGold`);
   - the Finder's Fee at extraction (`CompanionPerks.ExtractionGold`);
   - loyalty for coming home (`LoyaltyEvents.OnExtraction`). Loyalty raises companion arcs, and an arc's stage 2 brings a school to the declaring threshold, so this one reaches the unlock system.
5. **Lures** (no pay, but they point at all of the above): the sighted beacons (L3), the window's three secondary lures, and the Scrying Chambers' charted sites.

Found by the build's read, and closed by the second pass:

6. **Staging on contact:** seeing a settlement on foot makes it a staging point (`GrantStagingPointAtWorld`). Each one also raises the guild's reach in that kingdom (20 influence, which the kingdom's ticks read) and counts toward Extend the Guild's Reach. A party that walked to every town in reach would start the reading with a network.
7. **Casts:**
   - an Overt warding cast near a settlement sends that kingdom's court a good deed (`SpellEmitWitnessEcho`); deeds wait in flight until a lunation lands them, so every cast made in the interval would land at once at the first new moon;
   - Speak with the Fallen has a one-in-five chance to teach an unknown working, which the grimoire keeps.
8. **A fight lost on purpose:** a fight lost in the interval costs nothing (D147) and leaves its place standing (D195), but every card cast in it still counted toward mastery (`CastMasteryTracker`). The field store was a practice dummy with no end.

Not railed, on purpose:
- towns' services and supply caches, because buying and looking clear nothing;
- a city's districts on the map, which are one-shot and finite, as in any reading;
- the castle's marches, which the furnace already bounds;
- the field's workings that only move the party (a pass opened by Force Path, a waystation set down): each is one tile or one charge, bounded by the dive's Essence, and pays nothing;
- sighting itself (D207).

---

## 2. Decisions

- **D198. The held world.** While the interval walks, a dive can work only the errand's places (`Interval.ErrandAt`): the field store now, chapter IV's patrol and picket when O5 places them. Every other place is held: arriving says "Not yet. This waits for the first new moon, and the Register keeps the party to the errand.", and nothing else happens. Held places include shard zones' gates and sanctums and facet sites. A held place is not spent, so the reading finds it as it was.
- **D199. Nothing roams.** While the interval walks, a dive's window spawns no patrols and no caravan.
- **D200. A dive pays nothing on its own.** While the interval walks, there is no run-start gold from buildings, no Finder's Fee at extraction, and no loyalty for coming home. The interval's rewards are the arc's (the store's provisions, and later chapters' own).
- **D201. Only the errand lures.** While the interval walks:
  - a sighted place stands as a beacon only if it is the errand's; held ones still show, revealed, without the light column;
  - the window's secondary lures and the Scrying Chambers' charted sites are skipped.
- **D202. The rule is explained once**, at the first held arrival: `interval.held` ("Held"), an explanation in `barks.json`.
- **D203. Rejected:**
  - a dive budget or a larder of rations: the arc's own dives would draw on it, so a lost fight at the store with the budget spent strands the player, and it adds a meter to the first hour;
  - taking the rewards away and leaving the places open: the reading's places would still be spent, and reward paths are many;
  - letting days pass after all: it reverses U4.
- **D204. No staging in the interval.** While the interval walks, no place becomes a staging point. A settlement is still sighted, but it grants no staging, no reach and no count toward Extend the Guild's Reach. The first contact after the founding grants it as usual, because the check runs on every revealed settlement tile, not only on new ones. The interval's own castle staging (`Interval`) is untouched.
- **D205. A cast pays nothing either.** While the interval walks, a witnessed cast sends no deed to any court, and Speak with the Fallen teaches no working (its roll is skipped).
- **D206. Only a won fight teaches.** While the interval walks, the casts of a field fight are held back until it ends: a win records them all, a loss records none. With D147 and D195, a fight lost in the interval costs nothing and counts for nothing, and the explanation now says so.
- **D207. Sighting stays free.** Walking the field and seeing places is not railed: it clears nothing and pays nothing, and the places known before the reading are the interval's intended head start (section 0). If play shows players charting the whole world before the founding, the answer is a leash on how far the field reaches from the castle's camp in the interval, not a budget (D203).

---

## 3. Files

| File | What |
|---|---|
| `Scripts/Systems/Tutorial/Interval.cs` | `ErrandAt`, the held line, the explanation's key |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | the hold on arrival; no patrols, no caravan; no run-start gold, Finder's Fee or homecoming loyalty; beacons and the Scrying Chambers' sites for the errand only; no staging grant; no witnessed-cast deed; a won fight records the casts it held back, a lost one drops them |
| `Scripts/Systems/Overworld/Expedition/FogOfWarManager.cs` | no secondary lures |
| `Scripts/Systems/Overworld/Spells/OverworldSpellManager.cs` | Speak with the Fallen teaches nothing in the interval |
| `Scripts/Systems/Combat/Core/CastMasteryTracker.cs` | the held casts (`CommitInterval`, `DropInterval`) |
| `Scripts/Systems/Tutorial/IntervalStore.cs` | the assert: the store is the errand, its neighbor is not |
| `Data/Register/barks.json` | `interval.held` |

No save data changes. The held casts live in memory for one fight, so quitting mid-fight loses them, as quitting mid-dive always has.

---

## 4. Test

1. Walk the interval and take the field from the castle's camp:
   - no patrol and no caravan;
   - the store is the only light column;
   - other sighted places show as plain markers.
2. Walk onto any other place: "Not yet...", the "Held" explanation the first time, and the place is still there afterwards.
3. Walk within sight of a town: no "New staging point secured" line.
4. If the party knows a warding spell, cast it near a town: no "Word of this will reach the court" line.
5. Lose the store fight once: the output reads "[Mastery] N cast(s) from a fight lost in the interval are not recorded." Then win it: "[Mastery] N cast(s) from a fight won in the interval recorded.", and the store's page follows the spoils card as in O3.
6. Come back to the castle from a dive that did not take the store: no Finder's Fee, no loyalty change, and the purse unchanged.
7. End the interval (debug): the held places open, patrols return to the next dive, and the first town the party sees grants its staging point.

---

## 5. Open

- The held line, the "Held" explanation and its note are placeholder copy, for the copy pass with D139's, D186's and D197's.
- D207's watch: whether players chart the whole world in the interval.
