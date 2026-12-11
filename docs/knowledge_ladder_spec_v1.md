# Knowledge ladder v1: Rumored, Sighted, Known

**Spec, 2026-10-30.** Written against `main` at fb7e96e plus the exploration information slice 1 applied to the Windows tree the same night (`claude/session_log_2026-10-30_exploration_info_slice1.md`). Diagnosis it answers: `claude/exploration_information_gap_2026-10-30.md`. Numbers are starting values. Sections marked *[ruled]* carry Magos's 2026-10-30 rulings; sections marked *[ruled here]* are Claude's under the "resolve and log the rationale" delegation; section 12 lists the taste calls left open.

**Build status.** L1 (data and asserts) written 2026-11-01 (`claude/session_log_2026-11-01_standing_orders_design.md`). L2 (camp sighting, desk note, unvisited ring) and W1 written 2026-11-02 (`claude/session_log_2026-11-02_ladder_l2_camp_sight.md`). L3 (sighted places stand as beacons in the field) and L4a (scripted leads, the Rumored ring, the note when a lead holds true) written 2026-11-02, before the arc's chapter II (D140); section 13 has their decisions, D175 to D186, and `claude/session_log_2026-11-02_l3_l4a_beacons_and_leads.md` the build. L4b1 (city talk, false rumors and their search, each kingdom's record, the field's ring) written 2026-11-03; section 14 has its decisions, D212 to D222, and `claude/session_log_2026-11-03_l4b1_talk_and_false_rumors.md` the build. Every ruling in section 12 is now made: W1, K1 and S1 as recommended (2026-11-02), C1 and R1 as recommended (D131), and F1 the other way: some rumors are false, with a tell (section 4.6).

---

## 0. The counterargument this has to survive

**The ladder can only reveal what is there, and the wild holds almost nothing.** `WorldGenerator` scatters `WildPoiPerKingdom = 5` places per kingdom outside settlements (the comment says it was thinned from 12), drawn from `{Combat, Combat, Combat, Outpost, Rest}`. Narrative and Negotiation places exist only as settlement studs (`cityKinds`, `townKinds`); the one wild exception is the K3 companion rescue site (at most one per kingdom, 35%). On a typical world (158×96, about half land, nine scatter kingdoms) that is roughly 48 wild places, about one per 135 wild tiles, 60% of them fights. A radius 12 sortie window holds about two. Confidence: high on the generator facts, low to moderate on the per-tile figure (land share varies by continent style from 34% to 60%).

Information about nothing is still nothing. A ladder built on this world would make the player well informed about a few fights. Section 9 (W1) is therefore part of this spec, not an aside.

Second, **free sighting can turn exploration into marker clearing.** The answer: Sighted shows a kind, never contents; Known costs a visit or the Scrying Chambers; leads are fuzzy areas, not pins.

Third, **another layer of UI is more commands.** The answer: no new screen. The rail's Destinations card becomes the Leads card (ruled), and every lead is a reason to go somewhere, not another order to issue.

---

## 1. Thesis

A place passes through stages of knowledge, each bought by a different verb. The player always knows enough to want something and never enough to skip going. The strategic map stops being a blank canvas with destinations and becomes a map of reasons.

---

## 2. The ladder *[ruled: three layers]*

| Stage | What the player knows | Data (today's names) | Drawn as |
|---|---|---|---|
| Unknown | nothing | `!Discovered`, no lead | nothing |
| **Rumored** | an area (centre and radius) and a line of flavour | a `Lead` pointing at the place; `!Discovered` | a soft ring on the canvas with the line as a label |
| **Sighted** | exact tile and kind; contents unknown | `Discovered` (unchanged meaning) | today's dab, plus a thin ring while unvisited |
| **Known** | contents: danger, who holds it, what it pays in | `Discovered && Known` | dab plus a danger pip and a reward glyph |

*[ruled here]* `WorldPoi.Discovered` keeps its exact meaning, which is Sighted. Every existing reveal path (envoy intelligence in `CouncilTick`, `ShadowTick.RevealPois`, `SupplyCacheSystem.RevealCachesInKingdom`, `FieldPostings` survey reveals, `WriteVisibleToWorld`) keeps working untouched. No migration, no save version bump.

---

## 3. Data (additive)

- `WorldPoi.Known` (bool, default false).
- New struct `Lead` on `CycleState.Leads` (`List<Lead>`, like `ScryInbox`):

| Field | Meaning |
|---|---|
| `Id` | stable id (source plus POI index) |
| `PoiIndex` | the place the rumour is about |
| `CenterX`, `CenterY` | ring centre: the place offset deterministically (world seed, POI index) by up to `Radius - 1`, so the ring contains it without centring on it |
| `Radius` | 3 for city rumours, 4 for companion leads (starting values) |
| `Line` | the words (a signal, prefixed by source flavour) |
| `Source` | `city:<id>`, `companion:<id>`, `encounter`, `register` |
| `CreatedDay` | `AbsoluteDay` |

One new struct and one field: inside the two-struct rule. A lead is removed when its place becomes Sighted, and the desk says the rumour was true.

*F1 adds to this in L4 (section 4.6):* a hidden `Lead.False` field and a per-source record, and a false lead must outlive `LeadService.Prune`, which today drops any lead without a standing place.

*Built (L4a, section 13):* `LeadService.AddScripted` hears a lead from a script (the arc's, and a debug lever's): its id is the source plus the place's index, its ring is centred by `LeadService.RingCenter`, and a place already Sighted gets none. `Lead` is unchanged; F1's `False` and the per-source record come with L4b.

Round-trip asserts before anything renders (ways of working): a `Lead` with every field set; a place both rumoured and sighted (the lead must be gone after load); `Known` true on a sighted place.

---

## 4. Sources

### 4.1 Camp sighting *[ruled: yes]*

Hook: `ExpeditionAnchors.ParkCastleAt`, the one write path for every camp (march arrival, sortie end, banked furnace).

- Radius `CampSightRadius` = 8, plus the camp tile's high-ground bonus (the same `FogOfWarManager.HillsSightBonus` and `MountainSightBonus`), plus 1 with a crewed Lens Room.
- Every undiscovered place in the radius becomes Sighted, and its tile is charted (the `SupplyCacheSystem.Discover` pattern: never downgrade).
- Excluded: `Concord` nodes (contact by foot is the espionage spine). Settlements sighted from camp do **not** grant staging; staging stays contact by foot.
- One desk note per camp listing what was sighted, nearest first. Leads pointing at sighted places resolve.
- Log `[CampSight] radius R sighted N` on every camp so the radius is tuned from data. Target: 2 to 3 per inland camp. With today's wild density radius 8 sights about one; with W1 about two to three (low confidence on both, which is why it logs).

*Built 2026-11-02 (L2), with these calls (session log D132 to D139):* the report also posts one line to the map's frontier news, because the desk lives in the expedition scene; places inside a settlement are reported once, as the settlement, and only when it is new to the map; the settlement staging grant in `WriteVisibleToWorld` now fires on every revealed settlement tile, so a camp-sighted town still grants on foot contact; a crewed Lens Room means the sortie's scry test (a matched, non-Wary hand).

Interaction with Scrying Chambers (pressure-test finding 3 still holds): free discovery would make the building's sortie reveal look small. The building's job moves up the ladder (6.2).

### 4.2 City rumours

Hook: the `on_settlement_enter` raise from `WorldAtlas3D.EnterCityView` (an NPC city, not the guild home).

- Once per city per lunation: one rumour about the nearest undiscovered place within 15 tiles. Courier Station T2 adds a second.
- Line: the place's `PoiSignal` signal for the terrain (functional kinds get a short phrase table instead of the kind name), prefixed with the city: "Talk in Vaelmoor: carrion birds circling, somewhere south of the river."

### 4.3 Companion leads

Hook: `CompanionRoster.TryRecruit`. Each companion JSON gains an optional `lead` block: `kind`, `terrain` list, `line`. On recruitment, the nearest undiscovered place matching kind and terrain becomes a Rumored lead with the companion's line. No match, no lead. 21 companion files exist; authoring a line each is the content cost.

### 4.4 RevealPois outside a sortie

Today only the expedition host applies `EncounterChoice.RevealPois` (the 2026-08-13 caveat; `ChronicleScheduler.Grants` counts it but nothing applies it). Outside a sortie, it writes N rumours about the nearest undiscovered places to the guild's nearest force. Closes the carried-over RevealPois item.

### 4.5 Unchanged

Envoy intelligence, informants, cache news, negotiation chart and reveal clauses, the Fog-bound affix and sortie `RevealPois` already write Sighted or sortie beacons. They stay.

### 4.6 False rumors *[ruled F1, 2026-11-02: some false, with a tell]*

A proposal, to be finished in L4's design pass with its own rulings:

- **What a false rumor is.** An empty ring: no place of the named kind lies inside it. Running one down costs days, never an ambush. A rumor that names a refuge and hides a fight is the lie the player cannot detect, so v1 has none.
- **The tell is the source.** Every lead says where it came from. The Register and companions' memories are always true. A city's talk has a reliability for the reading: sound, mixed or idle (starting values: none, one in three and one in two false). Encounters set their own.
- **Learning it.** The desk keeps each source's record as its rumors resolve ("Talk in Vaelmoor: two of three held true"), and the Leads card shows that record beside every lead from the source. Whether a visible hint comes before any record (a city whose kingdom regards the guild well leans sound) is for L4.
- **Resolving a false rumor.** When a camp's sight covers the whole ring, or a party stands at its center, and nothing of the kind is there, the lead resolves false and the desk says so.
- **Data.** `Lead.False` (hidden) and a per-source record (one small struct). `LeadService.Prune` keeps a false lead until it is searched.
- **Standing Orders.** The arc's leads (the Register's, Brannoc's memory, chapter III's city talk) are scripted true.

---

## 5. Inside a sortie

- Already built (slice 1 and fix 1): lures draw as light columns with their signal in 3D; a stride stops when a wild place comes into view (`IsSighting`: not a settlement's or seat's own marker, and outside every settlement footprint); high ground widens sight (Hills +1, Mountain +2; base stays one tile *[ruled]*). Debug A/B switch: Classic Exploration.
- *[ruled here]* **Sighted places in the window draw as lures even under fog.** Today the window's fog comes only from tile discovery (`WorldWindowBuilder.FogFromDiscovery`), so a place known on the world map (sighted by an envoy, say, on a merely charted tile) opens as Silhouette and its marker is hidden. Fix: at window build and on every `StreamTo`, a loaded tile holding a Discovered, unconsumed place gets `Landmark = true` and is revealed (the stronghold stamp's pattern). Known on the map means visible on the ground.
- Rumored areas inside the window: a faint ground ring. Walking into it is how a rumour is run down. *Built in L4b1 (D220): a ring with a mark at its center, where a party stops to search it (D217).*
- *Noted while building L2:* the reveal above must leave settlement tiles out, or a camp-sighted town would grant staging at window build without foot contact (D134). And the in-window signal is keyed on window-local coordinates today, so it should move to world coordinates to match the camp's desk note.
- *Built (L3, section 13):* `ExpeditionManager.StampSighted` marks and reveals every loaded tile that holds a place `CampSight.FieldBeacon` passes (Sighted, not resolved, in the wild, of a kind a party goes to in person), at window build and when tiles stream in. Settlement tiles and caches are left out (D176). The window's signals are keyed on world tiles (D179).

---

## 6. Known

### 6.1 What Known shows *[ruled here: derived facts only in v1]*

Facts the game can state without pre-rolling an encounter: Combat shows its tier and the holding faction; Negotiation shows the faction at the table; Narrative shows its signal plus a reward category; SupplyCache shows its holder. Pre-rolled encounter identity (the exact fight or story) is ruling K1.

Becomes Known by: entering or resolving the place, a scout report (combat), Scrying Chambers (6.2), and later the school overworld spells (Arcanist Identify, Necromancer Speak with the Fallen).

*Built with L2:* resolving a place (`ExpeditionManager.ConsumeWorldPoi`) sets `Known`. Entering without resolving does not yet.

### 6.2 Scrying Chambers *[ruled here, flagged as S1]*

At each camp, the chambers make Sighted places in the camp radius Known: T1 one, T2 two, T3 all. The sortie-start beacons (`ApplyScryingReveals`) stay. The building becomes the one that tells you what a place is before you pay to reach it.

---

## 7. The Leads card *[ruled: list of leads]*

The command column's Destinations card becomes **Leads**.

- Rows: every lead and every Sighted, unvisited place, nearest to the selected force first.
- Each row: the line; the stage (Rumored, Sighted, Known); the source ("Bram's memory", "talk in Vaelmoor", "the castle's lens"); and how to get there, built from `DispatchTargets` and `FieldMarch`: "step through Ashfeld stone, then about 5 tiles afield" or "walk 4 days, then take the field". For the castle: "march 12 fuel; camp in sight of it".
- Pressing a row swings the camera there, lights its ring, and opens the order for the selected force.
- Anchors fold into an **Anchors** section under the leads, closed by default.
- Place card: adds "Known nearby" with the leads and sighted places within a day's walk.

Gate: if a lunation can be played well from the card without looking at the map, the card is too complete. The map must still carry the spatial reasons (a rumour beside a corruption bloom, a sighted fight on the only pass).

---

## 8. Rendering (greybox first)

- Rumored: a translucent ring of `Radius` tiles on the canvas or underpainting; the line through the atlas's scaled-label system; neutral tint (`UITheme.BeaconMark`). *Built (L4a):* `WorldAtlas3D.AddLeadRings` draws every lead `LeadService.Stands` passes, without pruning (D183).
- Sighted, unvisited: today's dab plus a thin ring in the kind's colour. *Built (L2):* `CampSight.SightedUnvisited` decides it: a place in the wild of a kind a party visits in person (Combat, Rest, Narrative, Negotiation, Outpost, Prison, Companion), Discovered, not Known, not resolved.
- Known: a danger pip (tier) and a reward glyph beside the dab.
- Art (mist step 6: three reveal states, height-aware mist, teasers that ignore the mist) follows this and draws the same states.

---

## 9. W1: the wild needs things worth hearing about *[ruled 2026-11-02: yes, as recommended; written the same day]*

Recommended for new worlds only: `WildPoiPerKingdom` 5 → 8, and `wildKinds` → `{Combat, Combat, Combat, Narrative, Narrative, Negotiation, Rest, Outpost}`. Two lines in `WorldGenerator`.

- Why: the July content work (38 generic and about 70 region-tagged narrative encounters, the assembler, signals) fires mostly in cities, because cities are the only place Narrative sites are generated. Lures, rumours and camp sightings all need anomalies in the wild to point at.
- Against: density invites farming, and fights in the wild drop from 60% to 37.5% of places. Settlement studs stay as they are, so easy access is unchanged.
- Old saves keep their worlds.

---

## 10. Build order and gates

1. **L1 Data and asserts** (section 3). Half a session. *Written 2026-11-01.*
2. **W1** if ruled, so the next steps have something to find.
3. **L2 Camp sighting** (4.1), desk note, unvisited ring on the atlas. Gate: march, camp, and see two or three new places listed. *Written 2026-11-02.*
4. **L3 Sighted lures in sorties** (5). Gate: a place sighted from camp shows as a beacon when you take the field near it. *Written 2026-11-02.*
5. **L4 Rumours**, in two parts (D140):
   - **L4a**, before the arc's chapter II: scripted leads, the atlas's rings, the note when a lead holds true. Gate: a scripted lead draws a ring, and sighting its place says it held true. *Written 2026-11-02.*
   - **L4b**, before chapter III: cities, companions, RevealPois outside a sortie, F1's false rumours, and the in-window ring. Gate: a rumour from a city leads you to sight the place. *L4b1 (talk, F1, the ring) written 2026-11-03; L4b2 (companions, RevealPois) next (D212).*
6. **L5 Leads card and place card** (7). Gate: you plan a lunation from the leads and the map together.
7. **L6 Known and Scrying** (6). Gate: Scrying tells you a place's danger before you go, and it changes whether you go.

The decision audit runs before L2 and after L5, with the Classic Exploration switch as the baseline.

---

## 11. Risks

- **Marker flood.** Bounded by radius and by the excluded kinds; Known stays rare by design. If the atlas crowds, unvisited rings drop first.
- **Desk spam.** One note per camp, one per resolved rumour.
- **False rumours.** F1 ruled that some are false. A lie the player cannot detect is a tax, not a decision, so a false rumor is always an empty ring and its source always carries a learnable record (4.6).
- **Stride halts with denser wilds.** W1 raises sightings per walk. If halts grate, exclude Rest in `IsSighting` first.

---

## 12. Rulings

| # | Question | Ruled |
|---|---|---|
| W1 | Wild scatter 8 per kingdom with Narrative ×2 and Negotiation ×1 (recommended), keep 5 and only add Narrative, or leave it? | **8 per kingdom, as recommended** (2026-11-02). Written. |
| K1 | Known in v1 shows derived facts only (recommended), or pre-roll each place's encounter at generation so Known can name it? | **Derived facts only** (2026-11-02). |
| S1 | Scrying Chambers makes sighted places Known at each camp, T1 one, T2 two, T3 all (recommended)? | **Yes, as recommended** (2026-11-02). |
| R1 | City rumours once per city per lunation, plus one at Courier Station T2 (recommended)? | **Taken as recommended** (D131). |
| C1 | Camp sight radius 8 plus high ground and Lens Room (recommended), tuned from the log? | **Taken as recommended** (D131). Written in L2. |
| F1 | No false rumours in v1 (recommended)? | **Some false, with a tell** (2026-11-02). Section 4.6. |

---

## 13. L3 and L4a as built *[ruled here, 2026-11-02: D175 to D186]*

Built before the arc's chapter II (D140). The store has to stand in the field once a camp has sighted it, and the Register's lead has to draw on the map and say so when it holds. Grounded in a read of `ExpeditionManager` (the window's build and slide, `StampStronghold`, `RevealNearestPois`, `WriteVisibleToWorld`, the stride's sighting halt, the four places a signal is drawn), `FogOfWarManager`'s lures, `OverworldHex`'s beacon, `ExpeditionWindow3D`'s lure columns, `WorldWindowBuilder`, `WorldAtlas3D.RebuildMarkers`, `CampSight`, `LeadService` and `CycleInitializer`.

### 13.1 The counterargument

**Beacons for every sighted place turn a sortie into a checklist.** Before L3 a window carried three chosen lures and the objective. Now every place a camp, an envoy or a survey put on the map stands in the field too.

The answer:
- Those places are already on the world map. Hiding them in the field would make the map lie (section 5: known on the map means visible on the ground).
- The count is bounded by the camp radius (8) and W1's density: about two or three a camp (low confidence).
- The stride never halts for them (D177).
- If the field crowds, Rest leaves the beacons first, as it would leave the stride's halts (section 11).

**A ring renderer before any real source is UI for nothing.** The answer: the arc is built on two Rumored leads (the store in chapter II, {home} in chapter IV), and O3 cannot be played without the ring and the moment it holds true. The scripted call is the one L4b's sources will use.

### 13.2 Decisions

- **D175. L3 stamps sighted places as beacons in the field** (`ExpeditionManager.StampSighted`). At window build, and whenever tiles stream in, every loaded tile holding a place `CampSight.FieldBeacon` passes is marked a landmark first and revealed second (the stronghold stamp's order, so the redraw catches the beacon). `FieldBeacon`: Sighted, not resolved, a wild place. Known places count, because knowing more about a place is no reason to hide it. Off under Classic Exploration, the A/B baseline.
- **D176. Settlement tiles and caches are left out.** A revealed settlement tile grants staging when the sortie writes its fog back, and staging is contact by foot (D134). A cache has a face in the window but nothing to resolve there, so its beacon would never go out (D136's reason). "A wild place" is now one predicate, `CampSight.WildPlace`, shared by the atlas's unvisited ring, the beacons and the debug lever.
- **D177. The beacons never halt a stride.** They are revealed from the window's first frame, so the stride's record of what it could already see holds them. A halt is for news.
- **D178. A beacon's tile is written back as explored** when the sortie writes its fog to the world, as the stronghold's and the scry reveal's tiles already are. Accepted: the place was on the map already, and explored terrain says nothing about what the place holds.
- **D179. The window's signals are keyed on world tiles** (L2's finding 2), through `ExpeditionManager.SignalKey`: the tooltip (two sites), the stride's halt note and the 3D lure's label. A story place now reads the same in every window and in the camp's desk note.
- **D180. Scripted leads** (`LeadService.AddScripted(cycle, poiIndex, source, line, radius)`).
  - The id is `source:poiIndex`; hearing it again returns the lead already standing.
  - A place already Sighted, or no such place, gets no lead.
  - It changes only the cycle; the caller saves.
  - Ring radii keep the spec's starting values: `CityRadius` 3, `CompanionRadius` 4. The arc's Register lead takes its radius in O3.
- **D181. The ring's centre** (`LeadService.RingCenter`) is one of the in-bounds tiles 1 to radius - 1 from the place. It is picked by the reading's world seed (`CycleState.WorldSeed`) and the place's index through a fixed integer hash, never string hashing, which .NET randomizes per process. The same lead draws the same ring in every session, and the ring always holds the place and never centres on it.
- **D182. A true lead announces itself where it resolves** (`LeadService.Prune`): one desk note ("A lead held true") and one line of frontier news per lead, in the order heard. A lead whose place is gone goes silently. Every reveal path announces without knowing leads exist, so D130 holds. Because the prune now posts, the open-time prune saves at once when a lead goes, so a note is never posted twice.
- **D183. The atlas draws each standing lead** as a translucent ring of its radius in tiles, in `UITheme.BeaconMark`, flattened onto the map and drawn through the terrain, with its line as a wrapped label in the scaled-label system. Drawing never prunes: it reads `LeadService.Stands`, which is pure.
- **D184. The in-window Rumored ring waits for L4b**, where it pairs with F1's search rule (a false lead resolves when a party stands at its centre). The arc's leads are true, and camp sighting runs them down.
- **D185. Debug: Rumor the Nearest Place** (STRATEGIC MAP & COURT). It hears a lead from the source `debug` on the nearest undiscovered wild place to the castle that has no lead yet, and saves. Each press rumours the next.
- **D186. Placeholder copy for the copy pass:** "A lead held true"; "It held true. The place is on your map: ..."; "A lead held true. On your map now: ..."; the debug line "Word (debug): ..., somewhere to the ...".

### 13.3 Asserts (Assert Round-Trips, the knowledge ladder block)

1. **Scripted lead:**
   - the id, source, line and radius are kept;
   - the ring holds the place at 1 to radius - 1;
   - hearing it again adds nothing;
   - the same seed draws the same ring;
   - a ring at the world's edge stays in bounds;
   - no lead on a sighted or missing place.
2. **Held true:**
   - `Stands` is pure;
   - the prune takes the sighted place's lead and the missing place's;
   - it posts one desk note titled "A lead held true" and one line of frontier news;
   - a second prune posts nothing.
3. **Field beacons:** a sighted wild place and a Known one are beacons. An unseen place, a resolved one, a cache and a place on a settlement's tile are not.

No new save struct: `Lead` is unchanged.

### 13.4 Files

| File | What |
|---|---|
| `Scripts/Systems/Strategic/LeadService.cs` | `AddScripted`, `RingCenter`, the radii; `Stands` public; `Prune` announces |
| `Scripts/Systems/Strategic/CampSight.cs` | `WildPlace`, `FieldBeacon`; `PlacePhrase` public |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | `StampSighted` at build and on a slide; `SignalKey` at four sites |
| `Scripts/Systems/Strategic/WorldAtlas3D.cs` | `AddLeadRings` |
| `Scripts/Systems/Campaign/CycleInitializer.cs` | saves at once when the open-time prune takes a lead |
| `Scripts/Dev/StrategicDebug.cs` | `RumorNearestPlace` |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | the Rumor the Nearest Place button |
| `Scripts/Systems/Verification/LeadsSaveAssert.cs` | the three checks above |

---

## 14. L4b: talk, false rumors and the field's ring *[ruled here, 2026-11-03: D212 to D222]*

Designed and built before the arc's chapter III (D140); the struct the spec calls a per-source record is `LeadRecord`, so as not to shadow `IntervalStore.LeadSource`. Grounded in a read of `LeadService`, `Lead`, `CampSight`, `ExpeditionAnchors.ParkCastleAt`, `WorldAtlas3D` (the city view's entry and `AddLeadRings`), `CityServicesHost`, `ExpeditionManager` (the arrival, the Seat and Settlement case, the 3D view's feed) and `ExpeditionWindow3D` (its markers and lure columns).

### 14.1 The counterargument

**False rumors are a tax.** A player who walks four days to an empty ring has lost four days to a coin flip, and the cheapest answer is to ignore every rumor, which kills the feature that F1 was meant to sharpen.

The answer:
- Most talk is true: overall about one rumor in five is false (D215), and the Register's, companions' and the arc's leads never are.
- The lie is learnable: every rumor names its kingdom, and every note and ring label carries that kingdom's record for the reading (D218). By the third rumor from a kingdom, a player knows whether to trust it.
- A false ring is cheap to settle: stand at its center, or camp where the whole ring is in sight (D217). A camp near the ring settles it on the way.
- Confidence: moderate that the rate is right, until played. The rate is two numbers.

**Talk on opening a city's view would flood the map.** A city's view opens from anywhere on the map (`WorldAtlas3D.EnterCityView`), so "once per city per lunation" would be one click per known settlement per lunation. Talk is heard where the guild is instead (D213).

### 14.2 Decisions

- **D212. L4b comes in two passes.** L4b1 (this pass): city talk, F1 (false rumors, their search and the record) and the field's ring. L4b2 (next): companions' leads, with each companion's line, and `RevealPois` outside a sortie. The gate (a city's talk leads you to sight the place) is L4b1's.
- **D213. Talk is heard where the guild is.** A settlement's talk reaches the guild when:
  - the castle makes camp within 3 tiles (`LeadService.TalkReach`) of a settlement's center: the nearest such settlement, one per camp (`CampSight.Sight`);
  - a party in the field walks onto a settlement's center (the Seat and Settlement arrival).
  - Towns talk as cities do. The guild's own home never does. Postings on the strategic map do not hear talk yet.
- **D214. Once per settlement per lunation (R1), twice with a Courier Station at tier 2.** The talk is about the nearest undiscovered place in the wild within 15 tiles of the settlement (`TalkRange`) with no lead standing. A settlement with nothing true to say and no lie to tell says nothing.
- **D215. Reliability is the kingdom's, for the reading.** Settlements have no names yet ("Dustreach Town" twice over), so a record kept per settlement could not be read. Each kingdom's talk is sound, mixed or idle for the reading, drawn from the world seed and the kingdom's id through a fixed hash:
  - sound half the time, mixed three times in ten, idle one time in five (starting values);
  - a sound kingdom's talk is never false, a mixed one's is false one time in three, an idle one's one time in two;
  - overall about one rumor in five is false;
  - the Register's leads, companions' memories and every scripted lead are always true (spec 4.6). No hint comes before the record in v1 (the kingdom's regard as a lean stays open).
- **D216. A false rumor is an empty ring.**
  - It names a kind of place in the words a true one would use: a story place's signal for the terrain, or the kind's phrase ("a hostile encampment", "a refuge").
  - Its kind is drawn from the wild's mix (W1), and its ring is drawn where nothing of that kind lies within it.
  - Its center is a land tile in the wild, 3 to 15 tiles from the settlement, on ground the guild has not explored, and clear of every standing ring.
  - It never hides a fight behind a refuge's name (spec 4.6).
  - Data: `Lead.IsFalse` (hidden; the spec's `Lead.False`, renamed because `lead.False` reads as a value), with no place (`PoiIndex` -1).
- **D217. Running a rumor down.**
  - A party that stops on a lead's center in the field searches the ring. A true lead's place is Sighted and stands as a beacon at once; a false lead comes to nothing.
  - A camp whose sight covers a whole ring (the distance to its center plus its radius within the camp's sight) settles a false lead the same way. A true lead's place lies inside its ring, so the camp sights it as before.
  - A false lead stands until it is searched: `LeadService.Prune` keeps it.
- **D218. The record is kept per kingdom, and shown with every rumor from it.** One new struct, `LeadRecord` on `CycleState.LeadRecords`, for the reading: `Key`, `Heard`, `HeldTrue`, `CameToNothing`, `LastLunation`.
  - The key `talk:<kingdom>` keeps the record; the key `city:<settlement>` keeps the once-a-lunation rule.
  - The record reads "Talk in Dustreach: 2 of 3 held true." (or "none run down yet").
  - It is shown on the atlas's ring label, on the field's ring label, and in every note a rumor from that kingdom leaves.
- **D219. The notes.**
  - A rumor heard: one desk note, titled "Talk in {kingdom}", and one line of frontier news.
  - A rumor that came to nothing: one desk note, "A lead came to nothing", with the rumor's words and the record, and one line of frontier news.
  - A true lead keeps L4a's note, with the record added when it came from talk.
- **D220. The field's ring.** Every standing lead whose center is loaded in the 3D field draws as a faint ring of its radius, flattened and drawn through the terrain in the beacon tint, with a mark at its center and the rumor's words over it. The 2D map does not draw it yet.
- **D221. Debug levers** (STRATEGIC MAP & COURT): **Hear the Nearest Talk** (the settlement nearest the castle talks now, ignoring the lunation rule, with its kingdom's reliability) and **Hear a False Rumor** (a false rumor from that settlement, whatever its kingdom's reliability). Both save.
- **D222. Placeholder copy** for the copy pass: the talk's words ("Talk in {kingdom}: {what}, somewhere to the {bearing}."), "A lead came to nothing", "It came to nothing: nothing of the kind is in that ring.", the record's line, the search's lines in the field, and the center's mark.

### 14.3 Asserts (Assert Round-Trips, the knowledge ladder block)

1. **Round trips:** a `LeadRecord` with every field set; a false lead (`IsFalse`, no place); on legacy JSON, `LeadRecords` is empty (not null) and a lead is not false.
2. **Reliability:** the same seed and kingdom give the same answer, and all three answers occur.
3. **Talk:** a settlement talks once a lunation, and again the next; the talk is about the nearest undiscovered wild place within range; a lie is an empty ring of the kind it names.
4. **The search:**
   - a false lead stands through the prune;
   - searching its center settles it with one note and one line of news, and adds one to the kingdom's record of rumors that came to nothing;
   - searching a true lead's center sights its place, and the prune then notes it held true and adds one to the record;
   - a camp that sees the whole ring settles a false lead, and one that does not, does not.

### 14.4 Files (L4b1)

| File | Before | After | What |
|---|---|---|---|
| `Scripts/Data/SaveState/LeadRecord.cs` | new | `1c037b7` | the record (D218) |
| `Scripts/Data/SaveState/Lead.cs` | `4882693` | `5a410b1` | `IsFalse`; American spelling |
| `Scripts/Data/SaveState/CycleState.cs` | `e431b53` | `a26ac43` | `LeadRecords` |
| `Scripts/Systems/Strategic/LeadService.cs` | `08c3fb4` | `c45e9a4` | talk, reliability, false rumors, the searches, the record, the notes |
| `Scripts/Systems/Strategic/CampSight.cs` | `f58b3c4` | `5558f79` | the camp searches and hears talk; `KindPhrase` by kind |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | `7654387` | `0df6433` | the search on arrival, talk on foot, the field's rings |
| `Scripts/Systems/Overworld/Expedition/ExpeditionWindow3D.cs` | `60219be` | `59c5c83` | `LeadRings`, `AddLeadRings` |
| `Scripts/Systems/Strategic/WorldAtlas3D.cs` | `0f87250` | `9168e39` | the ring's label carries the record |
| `Scripts/Dev/StrategicDebug.cs` | `f4894a6` | `e8c01bb` | `HearNearestTalk` |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `d7b94b6` | `9ecb1a9` | the two buttons |
| `Scripts/Systems/Verification/LeadsSaveAssert.cs` | `e4970ce` | `4fe887a` | the checks in 14.3 |

One new save struct (`LeadRecord`) and one new field (`Lead.IsFalse`), both round-trip asserted.
