# Standing Orders O3: chapter II, the first heading

**Status, 2026-11-02:** decided under the standing delegation (D187 to D197); no new rulings needed. Written to the Windows checkout at about 23:00 your time, over `62a17c0` plus O1b, O2, L3 and L4a (all uncommitted); see `claude/session_log_2026-11-02_o3_chapter_two.md`. Grounded in a read of `Interval.cs`, `StandingOrders.cs`, `CastleMarch`, the hub's deploy and quiet-moment code, `ExpeditionManager` (the scout report, the fight's return, the spoils card, the lure label), `NarrativeEncounterPanel`, `PrologueDirector`'s panels, `EncounterDefinition`, the generic units, `campus_restoration.json` and `barks.json`. You played it and confirmed it works; it is committed, with O1b, O2, L3 and L4a, as `00f7cbb`.

Chapter II as designed is section 4.2 of `docs/standing_orders_first_reading_v1.md`. This doc says how it is built and where it differs.

---

## 0. The counterargument

O3 puts one scripted place into five general systems: the route's placement, the scout report, the fight's return, the camp's report and the field's lure label. Each special case is a place the real game can break, for a stretch played once.

The answer:
- every special case is a no-op unless the interval walks and the place is the store, and one class (`IntervalStore`) holds every one of those tests;
- the chapter uses the real machinery rather than a scene of its own: a real place, the real lead and ring, the real march and camp sighting, the real field dive, the real scout report, fight and spoils card;
- a quit at any point loses nothing (D193).

---

## 1. What the reading found

- **The store is a tile, not a place.** O1a's placement recorded `StoreX` and `StoreY` on a free tile. Leads, camp sighting and field beacons all work on `WorldPoi`, so the store has to become one.
- **The first march is short.** A march may only end on charted ground, and the start charts 3 tiles around the castle. The store is 5 to 6 tiles from the start and a camp sees 8, so any march toward the ring sights it.
- **The party at the start is the wizard and Brannoc.** The helmsman is seeded into the active party (`CompanionRoster.EnsureStartingDriver`). A field dive carries 40 rations, ample for the store and back.
- **A combat place opens a scout report, then a fight.** The fight is drawn from the archmage's or the region's pool, unless a spell has pinned it (`_identifiedEncounters`). A pin by place is the way in for a scripted fight.
- **A lost fight consumes its place.** The defeat branch of the fight's return spends the place, which in the interval would lose the store for good, against U16 ("the place can be tried again").
- **The spoils card takes a closing callback** (`CombatSummaryPanel.Show(host, lines, onClosed)`), so a story page can follow it. Legible already shows a prologue panel in the field the same way (`ShowPrologueLegible`).
- **The map shows panels at quiet moments** (`PollChronicle`, then `ShowFloatedPanelNarrative`), and the Register's explanations come through `RegisterManager.Fire`, once per profile.
- **The kitchen-master's order is a flag:** `kitchen_ledger_recovered`, Relight the Refectory's second objective. A generic road encounter sets it today too.
- **The roster has no brigands.** The generic soldier (20 health, 5 damage), ranger (15, 4 at range 3) and brute (40, 8) are the human fighters.

---

## 2. Decisions

- **D187. The store is a real place.**
  - When the route is placed, the store's tile gets a place of kind Combat (the looters hold it), not yet sighted, owned by the tile's kingdom.
  - Its index is recorded on the interval's state (`IntervalState.StorePoiIndex`, a new field on the existing struct, round-trip asserted), so the store is known by identity, not by coordinates.
  - A walk placed before O3 gets its store at the next map load.
- **D188. A walk begun again reuses its store.** `Interval.Begin` detaches the old store: its tile is freed, the place left inert, and the Register's lead on it removed. The placement then puts it back on the new route, unsighted and untaken. One store per save, however often the debug panel walks the interval.
- **D189. Chapter II opens with the itinerary on the map.**
  - At the first quiet moment, while the store is the current step and the itinerary is unread, the Register's itinerary plays as a panel over the map: `interval_itinerary`, in `prologue.json` beside chapter I's panels.
  - Its choice, "Make for the store.", hears the Register's lead: a ring of 3 around the store (`LeadService.AddScripted`, source `register`), drawn at once.
  - The camera swings to the ring, and the Register explains the furnace (`interval.first_furnace`, new).
- **D190. The Next line points at the ring while the lead stands** (D160 amended), and at the store once it is Sighted: "The Register's itinerary puts the field store inside the ring: 5 tiles to the northeast of the castle."
- **D191. The store reads as itself.** The camp's report and the "held true" note name it "the Academy's field store" (`CampSight.PlacePhrase`), and so does its beacon in the field. Its tooltip and the atlas's dab stay a fight's, because the looters are what the party will meet.
- **D192. The looters.** While the interval walks and the store is not yet provisioned, the store's scout report pins the looters: two soldiers and a ranger from the generic roster, at 0.8, a Battle.
  - The design's "three brigands" do not exist in the roster, and the brute is too much for a first fight of two.
  - No archmage draw, so no dossier.
  - Starting values, to be tuned in play.
- **D193. Taking the store provisions the castle at once**, in the fight's return, before the spoils card:
  - the furnace is filled wherever the castle stands;
  - 60 gold from the store's cash box goes straight to the purse, not the dive's spoils, so a later loss in the same dive cannot take it;
  - the kitchen-master's order book sets `kitchen_ledger_recovered` (U10: Relight the Refectory's recover beat);
  - the store step is ticked.
  The spoils card lists the three, and a line of frontier news waits on the map. A quit after the fight loses nothing.
- **D194. The store's page plays after the spoils card:** the design's after-fight copy (`interval_field_store`), with one choice that only closes it.
- **D195. A lost fight in the interval unmakes nothing (U16).** The place stays, not consumed, to be tried again. This holds for every place while the interval walks.
- **D196. Debug:** Next Standing Order does the store as the chapter will: the store is marked resolved and the provisions applied. Walk the Interval forgets the itinerary too.
- **D197. Placeholder copy for the copy pass:** the itinerary's choice, the store's page and its choice, the furnace's explanation, the ring's line ("The Register: the Academy's field store, the first station on the summer road."), the spoils lines and the frontier line.

---

## 3. The flow

1. The map rises from the castle on the road ("The Summer Road", O2). The Next line reads the store.
2. **The itinerary.** "Make for the store." The ring appears around the store, the camera swings to it, and the furnace is explained.
3. **The first march.** Select the castle and march toward the ring, as far as charted ground allows. The camp sights the store: "From the walls, the lookouts mark the Academy's field store, 3 tiles to the north." Then "A lead held true. On your map now: the Academy's field store."
4. **The first dive.** The party (the wizard and Brannoc) takes the field from the camp. The store stands as a beacon (L3), named.
5. **The looters.** The store's scout report shows them; the fight is the first since the prologue.
6. **Taken.** The spoils card: the furnace full, 60 gold from the cash box, the kitchen-master's order book. Then the store's page.
7. The party comes back to the castle. The Next line moves to the quorum (chapter III, O4).

A lost fight: the party falls back to the castle (D147), and the store is still there.

---

## 4. Files

| File | What |
|---|---|
| `Scripts/Systems/Tutorial/IntervalStore.cs` | new: the store's place, the itinerary, the lead, the looters, the provisions, the debug path and the assert |
| `Scripts/Data/SaveState/IntervalState.cs` | `StorePoiIndex` |
| `Scripts/Systems/Tutorial/Interval.cs` | `Begin` detaches the old store; `EnsureStarted` places it |
| `Scripts/Systems/Tutorial/StandingOrders.cs` | `Tick(save, step)`; debug: the store as the chapter does it, the itinerary forgotten |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | the looters pinned; the provisions on the win; the store's page after the spoils card; no place lost in the interval; the store's name on its beacon |
| `Scripts/Systems/Strategic/CampSight.cs` | `PlacePhrase` names the store |
| `Scripts/Systems/Strategic/StrategicView.cs` | the itinerary at a quiet moment |
| `Scripts/Systems/Strategic/StrategicView.Tutorial.cs` | the itinerary read; the Next line's ring |
| `Scripts/Systems/Strategic/WorldAtlas3D.cs` | `RefreshMarkers` |
| `Scripts/Systems/Verification/IntervalSaveAssert.cs` | the new field; runs the store's checks |
| `Data/Encounters/prologue.json` | the itinerary and the store's page |
| `Data/Register/barks.json` | `interval.first_furnace` |

One new field on an existing struct; no new save struct.

---

## 5. The assert (`IntervalStore.AssertFailures`, in Assert Round-Trips)

1. Both panels are in `prologue.json`, each with one choice; the itinerary's choice sets its flag.
2. On scratch saves with a small world:
   - placing the store makes an unsighted combat place at the store's tile, and placing it again adds nothing;
   - a walk begun again reuses the same place, unsighted and untaken again;
   - the itinerary is due only while the store is the step and it is unread, and hearing it adds the Register's lead on the store once;
   - the looters are due only at the store, while the interval walks, before the provisions: three enemies at 0.8;
   - the provisions fill the furnace, pay the cash box, set the order book's flag and tick the step, after which the looters are not due.

---

## 6. Found while reading

1. **Dives in the interval cost nothing.** A field dive charges no days while the moon is held (O1a), so a party can work every place in reach before the founding. Places are one-shot, so the cost is a quieter reading I, not a loop that compounds. Worth a ruling before O6: accept it (the arc is the real game), or count dives against something. **Answered by O3b** (D198 to D207, `docs/standing_orders_o3b_held_world_v1.md`): while the interval walks the world holds still, and a dive pays nothing on its own. The places were not the only loop: staging, casts and mastery from a fight lost on purpose compounded too.
2. **The purse is not empty.** The design says the store "gives the guild its first coin", but `SaveManager.NewGame` already gave the founding gold. The store's coin adds to it.
3. **The generic encounter "An Order Never Delivered"** sets the same flag and excludes nothing, so it can still be drawn after the store has given the order book (it could before, too).
