# Provinces v1: the strategic layer rebuilt around provinces

Status: spec, 2026-11-03. Slice PV1 built the same day, with big ranges as provinces of their own added at 15:35 (section 17). Slice PV2a (influence on provinces) specified and built the same afternoon, after Magos approved PV2 at 16:01 (sections 7b and 17); its province readout followed that evening (sections 7c and 17). Section 7d, provinces on every lens, was proposed at 21:50, ruled at 22:29 and built that night (docs/provinces_v1_7d_lenses.md). Section 7e (the map after 7d) followed after midnight (docs/provinces_v1_7e_map_polish.md). Section 7f (the desk, the frame, a sharp map, a lighter HUD) was proposed at 03:45 on 2026-11-04 and built that afternoon (docs/provinces_v1_7f_desk_and_hud.md); section 7c moved to a doc of its own the same day. Slice PV2b-1, deeds and the courts (section 7g), was specified and built after it (docs/provinces_v1_7g_deeds_and_courts.md). On 2026-11-05 the map fixes shelved after 7f were built as section 7h (docs/provinces_v1_7h_map_fixes.md), and favors as deeds as slice PV2b-2 (PR44; the 7g doc's section 17). Sections 7a and 7b moved to docs/provinces_v1_7ab_courts_and_pv2a.md the same night. Slice PV2c, what holding a province gives, was ruled (PR45 to PR50) and built on the afternoon of 2026-11-05 as section 7i (docs/provinces_v1_7i_held_benefits.md), and passed its gate at 14:46. Slice PV3, fronts per province, was specified at 14:56 (docs/provinces_v1_8_fronts_per_province.md); its rulings PR51 to PR60 were ruled on their defaults at 15:05, and slice PV3a was built and applied the same afternoon, uncommitted, and passed its gate at 16:01. Slice PV3b, the annexation of land no one rules (PR11, its numbers PR61 to PR66 built on their defaults), followed at once (that doc's section 13). At 16:53 Magos asked for the rest of the layer to be built on Claude's defaults, with no ruling pass or gate between slices, to test it all together: slice PV4, the Bastion (docs/provinces_v1_9_bastion.md, PR67 to PR73), slice PV6, the Keeper (docs/provinces_v1_10_keeper.md, PR74 to PR79), slice PV5, the party working from the castle's province (docs/provinces_v1_11_small_places.md, PR80 to PR85), and slice PV7, troops (docs/provinces_v1_12_troops.md, PR86 to PR95), were built and applied that evening, uncommitted. PV8 was re-specced the same evening (docs/provinces_v1_13_orders_and_leads.md, PR96 to PR105), and its first part, rumors on provinces (PV8a-1), built and applied. Rulings P1 to P7 (2026-11-03, 14:24) are folded in, and so are PR3, PR4, PR6, PR10, PR11 and PR13 (15:26 and 15:35) and PR14 to PR21 (16:01). Earlier rulings from the castle-role review (claude/session_log_2026-11-03_resolve_from_camp.md): X1 to X7, M1, Z1, T1.

Supersedes, slice by slice: the whole-kingdom fall in warfronts (PV3), the staging-point network as the unit of reach (PV2 and PV4), and the castle's march to arbitrary tiles (PV4). Freezes still in force: Standing Orders O4 to O6 and knowledge ladder L4b2, L5 and L6 (X5) until PV8.

---

## 0. The case against, first

The strongest argument against this rework is not that provinces are a bad idea. It is that provinces are an economy's map, and this game has no economy for them to carry.

1. **AoW4's regions work because cities grow into them.** In Age of Wonders 4 a province is annexed by a city, improved by a building, and taxed for a resource. That loop is the strategic game. Fractured Arcana has no city growth and no province improvement. Without an engine, a province layer is a coloring book: the map gets borders, and nothing the player does is different. Confidence that this risk is real: high. Confidence that the influence-plus-deeds engine in PV2 is enough to answer it: moderate-low until the PV2 gate.
2. **Influence plus a castle invites an idle loop.** If the castle's presence raises influence, the optimal play is to park, wait, and hop. That is the scout problem again, in slower motion. Section 7 caps presence below the hold line, so holding requires deeds, but the deeds have to be dense enough. That is the same sparse-wild problem the review found (the wild is sparse and information makes the walk pointless).
3. **Sixty provinces are more state than one person can care about.** Ten kingdoms at about six each means about sixty provinces, each with influence, a controller and maybe a front. The player can attend to perhaps five to ten at once. The design has to keep most of the map quiet, and the simulation's output (reports, fronts) has to be about the provinces near the castle.
4. **Per-province fronts multiply the simulation.** The current warfront is one bar per pair of kingdoms. A front that walks province to province needs movement rules, siting rules and more reports, all of it AI-driven, and AI events the player cannot touch are noise.
5. **Troops now (P5) is the largest scope in the plan.** Provinces are mostly the strategic layer. Troops reach into the combat engine: unit types, intents on both sides, deploy and order cards, balance against the wizard party. It is the most expensive slice and the one most likely to stall the rest.
6. **Sunk cost.** Staging points, the stride, field postings, rumor rings and three Standing Orders chapters were built for tile-scale exploration. Provinces retire or rescope much of it. Expect six to eight slices before the new layer is playable end to end.
7. **"Province" already means something in the code.** KingdomState's Phase 1 comments call a kingdom a province ("Province identity: for Phase 1, a province's id EQUALS its..."), and KingdomTickSimulation's PlayerHoldingInfluence summary says "losing a province". From PV1 on, the word means this spec's unit. Those comments should be reworded when those files are next touched.

Why proceed anyway: X1 ruled the castle a territorial piece, and a territorial piece needs territory at a scale between a tile and a kingdom. Tiles are too small to matter and kingdoms too big to contest. Z1 asked for exactly this. Of the alternatives, none gives fronts a place to stand, holding a threshold to cross, or the castle a board to move on. Confidence that a mid-scale unit is required by X1: high. Confidence that about six per kingdom is the right grain: moderate (PV1's gate tests it by eye). Confidence that the whole layer will be fun: unknown until PV2 and PV4 have shipped.

---

## 1. Thesis

The overworld is a map of about sixty provinces. The castle stands in one province at a time and moves between them along the province graph, animated across the land (M1). Where the castle stands, it is a font: overworld spells are cast from it into its province and the provinces beside it (X1, X7). The guild's grip on a province is its influence there: at 60 the province is held, which brings benefits but no change of sovereignty; a won Seize brings sovereignty and makes the province's kingdom hostile (P2). Kingdoms fight over provinces one at a time, and a kingdom falls when its seat province falls (P3). The 3D window is for small places: cities, dungeons, strongholds and front battlefields (X2). Troops fight beside the wizard party in sieges, assaults and fronts only (P5, P6, X4).

---

## 2. Rulings

| Id | Ruling | Where |
|---|---|---|
| P1 | About 6 provinces per kingdom, seeded on settlements, bounded by rivers and ridges. | Section 4 (built) |
| P2 | Influence of 60 or more means held: benefits, no change of sovereignty. A won Seize gives sovereignty and turns that kingdom hostile. | Section 7 |
| P3 | Fronts per province replace the whole-kingdom fall; a kingdom falls with its seat province. | Section 8 |
| P4 | The castle moves province to province, animated along the route; overworld spells allow more complex castle maneuvers. | Section 9 |
| P5 | The troop system and about six lines now; more lines in the DLC. | Section 12 |
| P6 | Troops in battle through deploy and order cards plus their own intents, in sieges, assaults and fronts only. | Section 12 |
| P7 | The player-facing name is "Province". | Throughout |
| X1 | The castle is a territorial piece and a mobile font of magic for overworld spellcasting. | Sections 7, 9 |
| X2 | The 3D window is for small-scale exploration: cities, dungeons, strongholds, fronts. | Section 10 |
| X3 | One Keeper hunter. | Section 11 |
| X4 | The castle fights in sieges and assaults only. | Section 9 |
| X5 | O4 to O6 and L4b2, L5, L6 frozen. | Section 13 |
| X7 | The font is the grimoire; no player deck for the castle; the Keeper gets an intent deck. | Sections 9, 11 |
| M1 | Movement stays animated, or the game reads as a spreadsheet. | Section 9 |
| Z1 | Chunk the overworld into zones whose holding follows influence; fronts on any contested chunk. | The whole spec |
| T1 | Troop customization belongs in the base game. | Section 12 |

---

## 3. Data (PV1, built)

**Province** (Scripts/Systems/Overworld/WorldGen/Province.cs), one per province, in `WorldData.Provinces`:

| Field | Meaning |
|---|---|
| Index | Position in WorldData.Provinces; the value ProvinceMap stores. -1 until built. |
| Id | Stable id: `province:<kingdom id>:<n>`, the capital being 0; `wild` stands in for the kingdom only in a world where no land has a kingdom. |
| Name | Placeholder name (4.7). |
| KingdomId | The kingdom whose land it is. Fixed at the build. Who rules the province is ControllerId (PV3a: docs/provinces_v1_8_fronts_per_province.md). |
| SeatX, SeatY | The seat: the chief settlement's centre, or the middle of its land when it has none. |
| SeatSettlementIndex | WorldData.Settlements index of the settlement at the seat, or -1. |
| IsCapital | Holds its kingdom's seat city. |
| TileCount | Tiles in the province. |
| Character | ProvinceCharacter: Lowland, Woodland, Highland, Mountain, Wetland, Arid, Volcanic, Frozen, Arcane, Ruined. Saved as a number, so append only. |
| Settlements | Settlement indices whose centre lies in it. |
| Neighbors | Province indices sharing a border, across kingdom lines too. Water is no border. |
| Tone | 0 to 3, the map tone (4.7). |

**WorldData** gains `List<Province> Provinces` (empty by default), `byte[] ProvinceMap` (null by default; one byte per tile, row-major like Tiles), `const byte NoProvince = 255`, and three methods: `HasProvinces()`, `ProvinceIndexAt(x, y)`, `ProvinceAt(x, y)`. They are methods, not properties, so the serializer never writes them.

**Why a byte map.** The save writes WorldData through System.Text.Json with IncludeFields and indentation. A new int field on WorldTile would add a line to each of the 15,168 tiles (about 270 KB of indented JSON). A byte array serializes as one base64 string: 15,168 bytes become about 20 KB. The cost is a hard ceiling of 255 provinces (indices 0 to 254). A generated world holds about sixty.

**References.** The list is frozen once built: never reordered, never shortened. Inside WorldData, indices are the house convention (PoiIndex, SettlementIndex, ShardZoneIndex), so ProvinceMap and Neighbors use them. Save data outside WorldData (fronts, the castle, troops) names a province by Id, never by index, per the two-struct budget's stable-id rule.

**Two-struct budget.** PV1 adds one save-adjacent struct, Province, with its round-trip assertion (ProvinceSaveAssert). WorldData's new fields are additive with lazy backfill (section 5). No version bump.

---

## 4. Generation (PV1, built)

ProvinceBuilder (Scripts/Systems/Overworld/WorldGen/ProvinceBuilder.cs) runs as WorldGenerator step 5i, after road-junction towns and before the corruption gradient. It draws no RNG, so every later step's output is unchanged. It reads only what generation fixed: each tile's kingdom, elevation, river edges and land or water, and the settlements. So a world saved before provinces gets the partition a fresh generation of it would have made.

### 4.1 Groups

One group per kingdom (WorldTile.KingdomId). AssignTerritories gives every land tile a kingdom, so a generated world has no unowned land. Play can make some: ExpeditionManager opens water into marsh, and that tile keeps an empty KingdomId. Such land joins the kingdom of the nearest owned land: a breadth-first walk out from every owned tile at once, in tile order, over land and water alike. A wild group exists only in a world where no land has a kingdom (a hand-built scratch world).

Kingdoms can hold islands: AssignTerritories gives unreachable land to the nearest capital. The build finds each group's connected pieces of land.

### 4.2 Targets and size limits

A kingdom's target is `clamp(round(6 x its land / the mean kingdom's land), 3, 9)`: an average kingdom gets six (P1), a large one up to nine, a small one at least three, and never more than its tiles. The mean province size A is all land over the sum of targets. A province under `max(20, 0.35 x A)` is too small (the minimum). One over `max(2 x minimum, 2.2 x A)` is too large.

### 4.3 Seeds

Per kingdom, in this order:

1. Settlements in seeding order: the seat city, then cities, then towns; larger footprints first; then by index. Each becomes a seed if it stands at least 7 hexes from every seed so far, until the target is met. A town too close to a seed stays inside that seed's province.
2. **Big ranges (PR13, ruled 2026-11-03).** A range is a connected run of the kingdom's land at or above the mountain line (MountainShaper.MountainFloor, 0.82). It is big when at least 8 of its tiles are core tiles, with all six neighbours on the same run. A thin ridge has no core and stays a border between provinces. Each big range seeds a province of its own, whatever the target, largest core first, unless a settlement seed already stands on it (a mountain town). Its seed is the core tile nearest the core's middle, but the whole run floods as its source (4.4).
3. Each piece of the kingdom's land that no seed stands on and that is at least the minimum size, largest first. It is seeded on its chief settlement, or on its middle tile (the tile nearest its centroid as drawn). A kingdom with no seed at all seeds its largest piece whatever its size.
4. While the target is unmet: the land floods from every seed (4.4), and the tile it reaches at the greatest cost becomes a seed, unless that tile stands within 7 hexes of a seed.

### 4.4 Growth

Each kingdom's seeds flood its land together, and a tile joins the seed that reaches it cheapest. The cost to step into a tile is

`1 + 12 x max(0, elevation - 0.50) + (8 if the edge crossed carries a river)`

The shape is AssignTerritories' own, so province borders fall where kingdom borders do: on ridgelines, rivers and coasts. The river weight is 8 against the territories' 5, so a province border holds to a river more firmly than a kingdom border does. Ties go to the earlier relaxation, so the flood is deterministic.

**A range province** floods from its whole run at once, so it owns its mountains. Below the hills line (MountainShaper.HillsFloor, 0.62) it pays 40 more per tile, so it keeps to its mountains and hills. It can still take a pocket of low land that no other seed reaches except across the range. A hard wall here left 62 tiles in no province on a stand-in world (D238). The range seed never moves in the relax rounds, and both halves of a cut range stay range provinces.

**Mountain ranges** enter through elevation, not as objects. MountainShaper raises ridged uplift (up to +0.55 at a ridge's centre, in a few orogenic belts) into Elevation before territories are drawn, and ClassifyHighlands stamps Hills from 0.62 and Mountain from 0.82. So a lowland tile costs 1 to enter, a Hills tile at least 2.4, a Mountain tile at least 4.8 and a peak up to 7. Crossing a range is worth roughly one to two river crossings, depending on its width. Where seeds stand on both sides, the floods meet near the crest, on the flank of the side whose seed is farther away. Ranges are split between the provinces on either side by default. A province takes the Mountain character ("Peaks") only when it is mostly mountain, as in a big massif or a seed in a highland valley. A big range is now a province of its own (step 2 of 4.3), which closes the old gap of a province straddling a range. Ranges too thin to have a core still act only as costly ground, and a province can still straddle one of those. If the gate shows that, PR12 has the remedy.

The farthest-tile rule (4.3, step 4) puts seeds at the tips of peninsulas. So seeds standing on no settlement then move to the middle of the land their province won, and the kingdom floods again, for two rounds. Settlement seeds stay put.

Land no seed reaches is an island under the minimum size. It joins, whole, the province of the nearest tile of its kingdom that has one. That province then has a detached piece across water.

### 4.5 Balance

1. **Split.** The largest province over the size limit is cut in two. Two seeds go half a standard deviation either side of the middle of its body (the land its own seed reaches), along the body's long axis. Each moves to the middle of its half, for up to four rounds. The half holding the province's own seed keeps the province; the other becomes a new one. A cut that leaves either half under the minimum is refused. The pass repeats until no province is over the limit.
2. **Merge.** The smallest province under the minimum folds into the neighbour of its kingdom it shares the most border with (then the smaller, then the lower number). A province with no such neighbour, an island, joins the nearest province of its kingdom. A kingdom's capital province is never folded away.
3. **Split again**, for any province the merges made too large.

An early version split from the province's seed and the tile farthest from it. On a stand-in world it left a 500-tile province whole, because the far tile sat at a peninsula's tip and every cut it offered was refused. The long-axis cut and the relaxed seeds (4.4) fixed it (D232, D233).

### 4.6 Tuning

| Constant | Value | Meaning |
|---|---|---|
| TargetPerKingdom | 6 | Provinces in an average kingdom (P1) |
| MinPerKingdom, MaxPerKingdom | 3, 9 | The target's range |
| MinSeedSpacing | 7 | Hexes between settlement seeds |
| ElevationWeight, LowlandLevel | 12, 0.50 | The flood's climb cost (as AssignTerritories) |
| RiverWeight | 8 | The flood's river cost (territories use 5) |
| RelaxRounds | 2 | Rounds wild seeds move to their province's middle |
| RangeCoreMin | 8 | Core tiles that make a range big |
| RangeDescentPenalty | 40 | A range's extra cost per tile below the hills line |
| MountainShaper.MountainFloor, HillsFloor | 0.82, 0.62 | The mountain line and the hills line, read from MountainShaper |
| SplitFactor, SplitRounds | 2.2, 4 | The size limit and a cut's settling rounds |
| MergeFactor, MergeFloor | 0.35, 20 | The minimum size |
| MaxProvinces | 255 | What a byte map can hold |
| ToneCount | 4 | Map tones |

### 4.7 Description

- **Seat.** The kingdom's seat city for the capital province. Otherwise the chief settlement on the province's main land (the piece its seed grew over), by seeding order. Otherwise the middle tile of that land.
- **Character.** Each tile counts as a ground: Forest is Woodland; Hills, Highland; Mountain, Mountain; Swamp and Marsh, Wetland; Desert, Arid; Volcanic, Volcanic; Tundra and Snow, Frozen; ArcaneGround, Arcane; Ruins, Ruined; anything else (grass, road, coast), Lowland. A province is Lowland when half or more of it is; otherwise it is the most common of the other grounds. A range province reads as its high ground: Mountain, or Frozen or Volcanic where more of it is snow or volcanic rock than mountain. So it is named "Peaks", "Rime" or "Ashlands". Corruption is left out on purpose: it changes in play, and a character is fixed at the build.
- **Neighbours.** Provinces with tiles sharing an edge, across kingdom lines too.
- **Tone.** Greedy, in index order: the lowest of four tones that no lower-numbered neighbour of the same kingdom has; if all four are taken, the one fewest of them have.
- **Placeholder names.** The capital's province is "Crownland". Every other province is named by the compass point of its seat as seen from the capital's seat (8 points, as drawn, rows growing southward), plus a word for its ground: Fields (Lowland), Weald (Woodland), Downs (Highland), Peaks (Mountain), Fens (Wetland), Wastes (Arid), Ashlands (Volcanic), Rime (Frozen), Leylands (Arcane), Barrows (Ruined). So "North Weald", "Southeast Downs". When a kingdom would use one name twice, the province nearer the capital keeps it and the farther ones become "Far", then "Outer", then are numbered. The UI pairs the name with the realm: "North Weald, Veyra". Real names are an open ruling (PR1).

### 4.8 Checks

`ProvinceBuilder.Validate(world)` returns every broken rule and changes nothing:

- A kingdom's land is in a province of that kingdom; water is in none; land no kingdom owns may be in a province of any kingdom or in none.
- Every province: Index matches its position; TileCount matches the map; Id unique; Name present and unique in its kingdom; seat inside it; seat settlement (if any) at the seat; tone in range; settlements centred inside it; neighbours ascending and equal to the borders the map draws.
- Capitals: at most one per kingdom, each on a seat city; every seat city stands in a capital province.
- Pieces: a province is one body plus, at most, whole islands of its realm, read on the land as built: land opened in play is left out (PR50, section 7i).

---

## 5. Legacy worlds and land opened in play

`CycleInitializer.EnsureCycleWorld` returns early when the cycle already has a world. Before that return it now calls `ProvinceBuilder.EnsureBuilt(cycle.World)`, which builds only when the world has no provinces. When it builds, the save is marked dirty and saved at once, so the build happens once. StrategicView calls EnsureCycleWorld in _Ready before the atlas receives the world, so the first frame of the map already has provinces.

Two edges:

- **A fallen kingdom in a legacy save.** FallToAggressor changes the kingdom's ControllingFactionId, never its tiles' KingdomId. So a legacy world with fallen kingdoms gets the same partition as a fresh one. Who controls which province is PV3's concern.
- **Water opened into marsh after the build.** Since PV2c (section 7i, PR50) it joins the nearest province as it opens (`ProvinceBenefits.JoinOpenedLand`, by the walk that deeds off the provinces use), and Validate reads the island rule on the land as built. Land opened between the build and PV2c keeps no province: ProvinceAt returns null there, the lens draws it as unowned land, Validate allows it, and a deed there counts for the nearest province (section 7b).

---

## 6. What PV1 shows, and its gate

- **Political lens.** Each province takes one of four tones inside its kingdom's color, and the tile on one side of a border inside a kingdom is drawn 30% darker, so each border reads as one line of tiles. Kingdom borders keep their change of hue. The Terrain, Corruption and Reach lenses are unchanged. There is no fifth lens button: the command column is 320 px wide and holds four.
- **Place card.** A staging point's card reads `(x,y) · Terrain · North Weald, <realm>`.
- **Guild panel, VERIFICATION.** "Assert Round-Trips" now also runs ProvinceSaveAssert. "Province Report" prints the partition: sizes, seats, how often borders follow rivers and high ground against the land as a whole, island pieces, grounds, each kingdom's provinces, and the checks.
- **Not shown.** The 2D strategic MultiMesh (StrategicView.TileColor) is untouched; the 3D atlas is the map.

**Gate PV1 (Magos, by eye, three or more worlds):** with Reveal Strategic Map on and the Political lens, provinces read as places, not as noise; borders visibly prefer rivers and ridges; no kingdom looks over- or under-cut; the Province Report shows province borders following rivers and high ground more often than the land does on average, and "Checks: all hold". If six per kingdom reads too fine or too coarse, change TargetPerKingdom, and nothing else, first.

---

## 7. PV2: influence and holding (P2)

**Today.** KingdomState.PlayerInfluence (0 to 100) is per kingdom. KingdomTickSimulation reads it at InfluenceStabilizeThreshold (stability) and at PlayerHoldingInfluence 40 (a fallen kingdom reads as "yours"). An intervention adds 15 or 20, SeizeForGuild sets 100 and FallToAggressor sets 0. The Reach lens draws it.

**Proposed.**

- Province gains `Influence` (0 to 100) and `Held` (stored, for hysteresis). Held at 60 or more (P2), lost below 50 (PR3, ruled yes 2026-11-03).
- A kingdom's PlayerInfluence becomes derived (PR4, ruled yes 2026-11-03): the tile-weighted mean of its provinces' influence. Every reader keeps working; every writer (interventions, seize, fall) redirects to the provinces involved. Migration: each province starts at its kingdom's current value.
- **Sources, per lunation.** The castle's presence: +8 in its province, +3 in each neighbour, and presence alone stops at 40, below the hold line. Holding takes deeds, which is the answer to the idle loop in section 0. Deeds in the province: a site cleared (+10), a settlement contract (+8), a lead resolved (+5), a front defended (+15 or +20, today's intervention numbers). A held neighbour: +1 each.
- **Decay.** -2 per lunation toward 0 unless the castle stands in or beside the province. A hostile kingdom's provinces gain at half rate.
- **Held benefits, no sovereignty:** stage and resupply anywhere in the province (this replaces the staging-point network); the font regains Essence while the castle stands in a held province; troop lines recruit there (PV7); its sites show as Sighted; a supply yield. PV2c built them (section 7i), with staging read as resupply and the font as a cast discount (PR45, PR46), and the Patron's estate held for them (PR17).
- **Seize (P2).** An assault on the province's seat (a stronghold battle in the 3D window) won: the province's controller becomes the guild, and its kingdom turns hostile to the guild, with today's -12 archmage sentiment from SeizeForGuild.
- **UI.** The Reach lens draws province influence, with held provinces outlined. A province card (click a province) shows name, realm, ground, seat, influence, held, controller, front. Built in PV2c (section 7i, PR49).

### 7a. Diplomacy as a source of influence (proposed, 2026-11-03 15:35)

In its own doc since 2026-11-05, docs/provinces_v1_7ab_courts_and_pv2a.md, section 7a: every courtier's estate, Regard floors and ill will, favors as deeds, the Patron's estate, the court's weight on deeds, no envoy pump, betrayal, conquest closing the door (rulings PR14 to PR21, approved 2026-11-03 at 16:01). PV2b-1 and PV2b-2 built them (docs/provinces_v1_7g_deeds_and_courts.md), PV2c built PR17 (section 7i), and PV3a built PR20's second half (PR55, docs/provinces_v1_8_fronts_per_province.md).

**Gate PV2:** across a lunation's play, the player has at least one decision a turn about which province to work, and parking the castle without deeds never holds a province. If holding feels like waiting, the deed sources are too thin; add deeds before adding numbers.

### 7b. Slice PV2a: influence on provinces (specified 2026-11-03, 16:01)

In the same doc, section 7b: the three-slice cut of PV2, the province's influence and the derived kingdom value, the lunation tick, today's writers redirected, the numbers and Gate PV2a. Built the same afternoon (section 17).

### 7c. The province readout (2026-11-03, 18:48, built the same evening)

In its own doc since 2026-11-04, docs/provinces_v1_7c_readout.md, with its as-built record: the readout beside the pointer (name, realm, the influence bar marked at 40 and 60, the hold line, the next lunation's forecast), the Reach key, and PR23 (numbers on the map), later replaced by PR28.

### 7d. Provinces on every lens (proposed, 2026-11-03, 21:50)

In its own doc, docs/provinces_v1_7d_lenses.md, because this one has outgrown a single read. Province ink on every lens, with a least width on screen for both inks; the Political lens without its darker border tile; province names when zoomed in; the Reach lens in bands over a quiet map, with numbers under the names; a rim on the readout's province; a key per lens. Rulings PR24 to PR29 (section 16), the defaults, at 22:29; built and applied the same night, uncommitted.

### 7e. The map after 7d (2026-11-04)

In its own doc, docs/provinces_v1_7e_map_polish.md. Rulings PR30 to PR35 (section 16), the defaults, at 00:10; built that night, uncommitted.

### 7f. The desk, the frame, a sharp map, a lighter HUD (2026-11-04)

In its own doc, docs/provinces_v1_7f_desk_and_hud.md. The water panes were the sky band after all (7e had blamed shadows); the map renders at the window's own pixels; a wooden desk and frame replace 7e's paper; the command column becomes the corners; the Register gets the bar's slot and a region of its own. Rulings PR36 to PR43 (section 16), the defaults, at 12:53; built and applied the same afternoon, uncommitted.

### 7g. Slices PV2b-1 and PV2b-2: deeds, the courts and favors (2026-11-04 and 2026-11-05)

In its own doc, docs/provinces_v1_7g_deeds_and_courts.md. Three deeds (a site cleared +10, a settlement contract +8, a lead resolved +5); every courtier's estate (PR14); a friend's estate fades no lower than 10 per point of Regard, and ill will halves deeds there, once the court knows the guild (PR15); the court's band weighs every deed in its realm (PR18); aiding an invader against a welcoming court costs Regard (PR20, its first half); a Hostile court or a realm the guild bids to seize gives no floor (PR21); stability reads the holds (PR22, ruled: keep). Favors as deeds (PR16, PR44): one call-in, two uses, the field effect or the favor spent as its deed (PV2b-2, built 2026-11-05, the doc's section 17). The Patron's estate (PR17) moves to PV2c, PR20's second half to PV3. Built and applied, uncommitted.

### 7h. The map fixes shelved after 7f (2026-11-05)

In its own doc, docs/provinces_v1_7h_map_fixes.md. The Register's margin notes fit their region; the sea's glints off; a seat's name kept inside the frame on screen, the camera's turn included; seat names at the pieces' size and without "Seat"; the pieces' names hidden at the whole-world view; the selection panel names a force's place by province and realm; folded Destinations as a chip in the roster's row. With them, the dialogs whose buttons had run off the screen ("Take the field" among them). Built and applied the same night, uncommitted.

### 7i. Slice PV2c: what holding a province gives (2026-11-05)

In its own doc, docs/provinces_v1_7i_held_benefits.md. One question for every benefit: the province is held, or it is the estate of the guild's Patron (PR17). There a party banks and refits on any tile and the castle's camp takes an ally's odds (PR45); a spell cast from it costs 1 Essence less, never below 1 (PR46); at each new moon its unseen places are Sighted (PR47) and it sends 2 supplies, doubled once by the Economic favor's deed (PR48). A click on the map that hits nothing else opens the province card (PR49). Water opened into marsh joins the nearest province, and the island rule is read on the land as built (PR50). Rulings PR45 to PR50, the defaults, at 13:53; built and applied the same afternoon, uncommitted.

---

## 8. PV3: fronts per province (P3)

**Today.** A Warfront is a directed pair of kingdoms with an Advance bar (0 to 100), a focus and a stronghold tile, a seize flag (PlayerSeizing), a target POI and a cache-siege flag. At 100, FallToAggressor flips the whole defending kingdom's ControllingFactionId; SeizeForGuild gives the guild the whole kingdom.

**Proposed.**

- Province gains `ControllerFactionId`, empty meaning it follows its kingdom's controller. KingdomId stays the home kingdom.
- Warfront gains `ProvinceId`: the contested province, a defender province bordering one the aggressor holds. Advance at 100 passes that province to the aggressor's faction. The front then moves to the next defender province bordering the aggressor's holdings, preferring the one on the shortest province path to the defender's capital (ties: the longer shared border).
- A kingdom falls with its seat province (P3). What happens to its other provinces is the collapse rule (PR6, ruled 2026-11-03). When the capital province falls, FallToAggressor runs for the kingdom as a whole, and then:
  1. The aggressor keeps every province it has taken, the capital among them.
  2. The guild gains sovereignty over each of the fallen kingdom's provinces it holds (influence 60 or more). No Seize is needed, so the fallen kingdom has no hostility to give. The aggressor's attitude to the guild drops, because it wanted those provinces.
  3. Every other province becomes neutral: no controller and no kingdom tick, open to claim (PR10, PR11).
- **Neutral provinces (PR10, PR11, ruled 2026-11-03).** The guild claims one by holding it: in a province with no sovereign, the hold line means sovereignty, with no Seize and no hostility (PR10). Each neighbouring kingdom pushes an annexation bar each lunation, and the first to fill it takes the province (PR11). A collapse becomes a race for the vacuum. The guild can see it coming and position the castle and its influence before the capital falls.
- The guild's seize works per province: a won seize on a front takes that province only.
- Focus and stronghold sit in the contested province: the stronghold at its seat, the focus on its border with the aggressor.
- Cache sieges stay sites inside provinces. A cache's controller follows its province's controller when the province changes hands.
- At most one active front per pair of kingdoms (today's rule), so a war moves one province at a time and the reports stay readable.

**Gate PV3:** a war across a lunation reads as a line moving across named provinces, and the player can see where to stand to stop it.

**The slice** is in its own doc, docs/provinces_v1_8_fronts_per_province.md (proposed 2026-11-05, 14:56; PR51 to PR60 ruled on their defaults at 15:05; PV3a built and applied the same afternoon, its section 12, and passed its gate at 16:01; PV3b built after it, its section 13): what the front code does today, the rules in full, the data, the cut into PV3a and PV3b, and rulings PR51 to PR60. Two corrections to the list above: the ruler is a kingdom, not a faction (PR51), and today's rule is one front per defender, not per pair, which the slice keeps.

---

## 9. PV4: the Bastion, the castle on the province graph (P4, X1, X4, M1)

**Today.** CastleMarch is the castle's strategic move: a flat fuel cost per tile to a staging point, ending parked, with a one-lunation camp at the far end that CastleThreats can strike. The stride is the tactile mode: per-edge terrain cost, momentum, weather, patrols and fog revealed tile by tile.

**Proposed.**

- The castle stands in a province: CycleState gains `CastleProvinceId`, set from CastleX/CastleY on first load.
- A march is a chain of hops along the province graph. Each hop is animated across the land along a tile route from seat to seat, at march pace (M1). One order may chain several hops; the camp comes once, at the end.
- **Cost per hop:** a base fuel cost; a river-border surcharge (none where a road bridges the river: WorldTile.BridgeEdges); a ridge-border surcharge; dearer entry into Mountain, Frozen and Wetland provinces. The chassis signatures in CastleTypeDef carry over: CheapTerrains and TerrainDiscount apply to the target's ground; WaiveFord (Enchanter) waives river surcharges; ExtraRoadDiscount (Tinker) cheapens road-linked hops; ChronoFlatMoves (Chronomancer) makes the first hops of a march flat; BonusMaxFuel (Adept); RestRefuelMultiplier (Druid) refuels in held provinces; WeatherHullImmune (Elementalist); AmbushChanceMultiplier (Enchanter) for the camp.
- **Maneuvers (P4).** Overworld spells cast from the castle allow more complex moves. Proposed homes in the existing book (Data/OverworldSpells), each a rescope to rule on:

| Spell (id) | School | Proposed castle maneuver |
|---|---|---|
| Force Path (force_path) | Elementalist | The next hop crosses a river or ridge border with no surcharge. |
| Verdant Passage (verdant_passage) | Druid | Hops into Woodland and Wetland provinces cost as Lowland for a lunation. |
| Veil (veil) | Enchanter | The march leaves no trail: the Keeper loses the castle's province, and crossing a kingdom's province costs no influence there. |
| Retrace (retrace) | Chronomancer | Undo the last march at no fuel, once per lunation. |
| Deploy Waystation (deploy_waystation), Clockwork Skimmer (clockwork_skimmer) | Tinker | A forward camp in a neighbouring province: the party stages there, and the font reaches one province farther. |
| Ley Tap (ley_tap), becoming Ley Leap | Arcanist | Jump to a held province within three hops with no route walked; the one move that skips the walk, drawn as a flash. |
| Campward (campward) | General | The camp after a march is warded: no exposed lunation. |
| Wayfarer's Beacon (wayfarers_beacon) | General | Mark a destination: the march shows its route and cost, and ends with no camp in a held province. |
| Thornwall (thornwall) | Druid | Freeze a front's Advance in the castle's province for a lunation. |
| Stasis Snare (stasis_snare) | Chronomancer | Freeze a front's Advance in a neighbouring province for a lunation. |

- **The font (X1, X7).** Spells are cast from the castle into its province and its neighbours (one more with a forward camp). The grimoire is the font's book; there is no castle deck.
- **Fighting (X4).** The castle fights only in sieges and assaults: a front reaching the castle's province, or a kingdom's assault on it (PendingCastleAssaultKingdomId exists today).

**Gate PV4:** a march across three provinces feels like moving a fortress, not filling in a form: the route is visible and the cost and the crossing choice are legible before the order.

**The slice** is in its own doc, docs/provinces_v1_9_bastion.md (built 2026-11-05 on its defaults, PR67 to PR73). Corrections to the proposal above: the maneuvers are each spell's second use at the castle, cast from the font's own Essence (full at each new moon), and the spells keep their stride effects; Ley Tap becomes Ley Leap only at the castle; the castle's province is read from its tile, so CycleState gains no CastleProvinceId; and a front contesting the castle's province assaults its camp (PR72).

---

## 10. PV5: small places in the 3D window (X2)

The 3D window becomes the tool for small places: city districts (CityExploreService), dungeons and ruins, strongholds (seize and assault), front battlefields, and shard vaults (ShardZone). Exploring the wide map tile by tile retires, pending the Resolve-from-Camp A/B result (claude/session_log_2026-11-03_resolve_from_camp.md). The party works from the castle's province and a forward camp: sites there and in the neighbouring provinces are in reach. The knowledge ladder moves to province scale: a province is Charted when the castle stands in or beside it, and its sites become Sighted through rumor, scouting or holding.

**The slice** is in its own doc, docs/provinces_v1_11_small_places.md (built 2026-11-05 on its defaults, PR80 to PR85): the castle surveys its province and the ones beside it wherever it stands and at each new moon, a party walks a tile a day within the font's reach, and the forward camp is a waystone. The stride stays (PR84): its retirement waits for the A/B.

---

## 11. PV6: the Keeper hunter (X3)

One Keeper moves on the province graph toward the castle's last known province, one hop a lunation, driven by its intent deck (X7). Proposed intents: Hunt (close in), Lurk (wait on a road province), Cut Supply (raise the castle's hop costs nearby), Rouse a Front (push a front's Advance). It learns the castle's province whenever the castle marches, unless the march was Veiled. Reaching the castle's province opens a castle assault (X4).

**The slice** is in its own doc, docs/provinces_v1_10_keeper.md (built 2026-11-05 on its defaults, PR74 to PR79): a fixed, revealed deck of six cards; casting is loud; it strikes, draws back and loses the trail.

---

## 12. PV7: troops (P5, P6, T1)

**Lines (six, proposed), recruited from held provinces by ground:**

| Line | Recruited in | Role |
|---|---|---|
| Pikes | Lowland | Hold the line; break charges |
| Longbows | Woodland | Volleys at range |
| Outriders | Lowland, Arid | Flank and pursue |
| Hillguard | Highland, Mountain | Shieldwall; slow and hard to move |
| Sappers | Ruined, or a held city | Breach walls, mine, crew siege engines |
| Ward-adepts | Arcane | Wards for the line; counter enemy spells |

**Customization (T1):** each line takes one of two or three doctrines and earns three ranks of veterancy. The DLC adds lines and doctrines.

**In battle (P6):** troops act on their own telegraphed intents, as enemies do. The party's deck gains deploy cards (one per line in the army) and order cards (Charge, Hold, Volley, Fall Back, Breach), shuffled into the existing deck. No second deck: that answers X7's worry about competing decks. Troops appear in sieges, assaults and fronts only.

**Army size:** capacity from held provinces; upkeep in supply.

**Gate PV7:** one line in one siege, before six lines anywhere.

**The slice** is in its own doc, docs/provinces_v1_12_troops.md (built 2026-11-05 on its defaults, PR86 to PR95). All six lines are raised, kept and ranked on the strategic map, with two doctrines each; in battle they fight in one siege only, the castle defence, where they stand garrison on the deck, show their intents and act after the player's turn, and one Orders card (Charge! or Hold Fast) commands them all. Sieges, assaults, fronts and the deploy cards are PV7c.

---

## 13. PV8: Standing Orders and the knowledge ladder on provinces (X5)

O4 to O6 and L4b2, L5 and L6 stay frozen until PV4 and PV5 have shipped. Then they are re-specced on provinces: orders become province-scale (work this province, hold that one), and rumors point to provinces and sites instead of rings of tiles.

**The re-spec** is its own doc, docs/provinces_v1_13_orders_and_leads.md (2026-11-05, PR96 to PR105 on their defaults). PV8a is the ladder on provinces: a rumor points to a province, the castle's survey runs it down, and the card counts it (PV8a-1, built); companions' leads, the Leads card, and Known with the Scrying Chambers (PV8a-2, specified). PV8b is chapters III to V of Standing Orders on provinces, among them the seat as the guild's first held province (PR104); specified, waiting for its rulings and the copy pass.

---

## 14. What provinces replace

| Today | Becomes | Slice |
|---|---|---|
| Staging points as the unit of reach (StagingPoint, Available, Source) | Held provinces stage and resupply; the castle's province and a forward camp are the party's base | PV2, PV4 |
| Field-party overruns (PostingThreats.RollOverruns) | Influence lost in a province | PV2 |
| KingdomState.PlayerInfluence | Derived from province influence | PV2 |
| Whole-kingdom warfronts (FallToAggressor, SeizeForGuild) | Fronts per province; a kingdom falls with its capital | PV3 |
| Supply-cache sieges (SupplyCacheSystem.OpenPlayerSiege) | Kept, as sites inside provinces | PV3 |
| CastleMarch to any tile | Hops on the province graph | PV4 |
| The stride across the wide map | Sites in the 3D window; the wide map is crossed by marching | PV5 |
| Rumor rings (Lead CenterX/CenterY/Radius) | Rumors of provinces and sites | PV8 |

---

## 15. Build order

| Slice | Scope | Gate |
|---|---|---|
| PV1 | Provinces as data, generation, legacy build, Political lens, place card, report, assert | Section 6 (by eye, three worlds) |
| PV2a | Influence on provinces: the derived kingdom value, the lunation tick, today's writers redirected, Reach per province | Gate PV2a (mechanical; section 7b, now docs/provinces_v1_7ab_courts_and_pv2a.md) |
| 7d | Provinces on every lens (built; docs/provinces_v1_7d_lenses.md) | Gate 7d (by eye) |
| 7e | The map after 7d (built; docs/provinces_v1_7e_map_polish.md) | Gate 7e (by eye) |
| 7f | The desk, the frame, a sharp map, a lighter HUD (built; docs/provinces_v1_7f_desk_and_hud.md) | Gate 7f-a and the doc's section 8 steps (by eye) |
| PV2b-1 | Deeds and the courts: three deeds, estates, floors, the court's weight, betrayal, conquest, PR22 (built; docs/provinces_v1_7g_deeds_and_courts.md) | Gate PV2b-1 (mechanical) |
| 7h | The map fixes shelved after 7f, and dialogs that keep their buttons (built; docs/provinces_v1_7h_map_fixes.md) | Gate 7h (by eye) |
| PV2b-2 | Favors as deeds (PR16, PR44): one call-in, two uses (built; docs/provinces_v1_7g_deeds_and_courts.md, section 17) | Gate PV2b-2 (mechanical) |
| PV2c | Held benefits; the Patron's estate held (PR17); the province card; opened land joins a province (built; docs/provinces_v1_7i_held_benefits.md) | Gate PV2c (passed 2026-11-05, 14:46), then section 7 (the PV2 gate) |
| PV3a | Fronts per province: rulers on provinces, fronts that walk, the collapse rule, Seize per province, the neutral claim, the map (built 2026-11-05; docs/provinces_v1_8_fronts_per_province.md, section 12) | Gate PV3a (passed 2026-11-05, 16:01), then section 8 |
| PV3b | Annexation of neutral provinces (PR11, PR61 to PR66; built 2026-11-05; docs/provinces_v1_8_fronts_per_province.md, section 13) | Gate PV3b (mechanical; that doc's section 13.7), then section 8 |
| PV4 | The Bastion: hops, costs, maneuvers, the font's reach, the castle in a war (built 2026-11-05 on its defaults; docs/provinces_v1_9_bastion.md) | Gate PV4 (that doc's section 9), then section 9 |
| PV5 | Small places: the castle's survey and roads, the forward camp a waystone (built 2026-11-05 on its defaults; docs/provinces_v1_11_small_places.md). The stride's retirement waits for the A/B | Gate PV5 (that doc's section 4); then the A/B result and a site loop that pays |
| PV6 | The Keeper hunter (built 2026-11-05 on its defaults; docs/provinces_v1_10_keeper.md) | Gate PV6 (that doc's section 7); it forces at least one march a few lunations |
| PV7 | Troops: six lines raised from held provinces, upkeep, ranks and doctrines; the garrison in the castle defence and the Orders card (built 2026-11-05 on its defaults; docs/provinces_v1_12_troops.md) | Gate PV7 (that doc's section 8): one line, one siege |
| PV7c | Troops in sieges, assaults and fronts; deploy cards; more orders | After Gate PV7 |
| PV8 | Standing Orders and the knowledge ladder re-specced (re-spec written 2026-11-05: docs/provinces_v1_13_orders_and_leads.md) | Re-spec first (done) |
| PV8a | The ladder on provinces: rumors on provinces (PV8a-1, built 2026-11-05); companions' leads, the Leads card, Known and Scrying (PV8a-2) | Gate PV8a (that doc's section 6) |
| PV8b | Standing Orders chapters III to V on provinces | PR102 to PR105 ruled, and the copy pass |

Each slice gets its own spec section update and session log, as usual.

---

## 16. Open rulings

| Id | Question | Recommendation |
|---|---|---|
| PR1 | Real province names, and when | Keep the placeholders through PV2; then a name list per kingdom template, chosen by a hash of the province id so it stays deterministic. Names on the map (PR26) would show how often the placeholders repeat, so before PV3 at the latest. |
| PR2 | Unowned land in hand-built worlds as a wild realm: keep? | Keep (scratch worlds only; generation never makes it). |
| PR3 | The hold line's hysteresis | **Ruled yes (2026-11-03):** held at 60, lost below 50. |
| PR4 | A kingdom's PlayerInfluence | **Ruled yes (2026-11-03):** derived, the tile-weighted mean. |
| PR5 | A march's camp | One camp at the end of the whole march; none when it ends in a held province with Wayfarer's Beacon. |
| PR6 | When the capital falls, what happens to the rest? | **Ruled yes (2026-11-03), the collapse rule:** the aggressor keeps what it took, the guild gains what it holds (60 or more), the rest go neutral (section 8). |
| PR7 | The six troop lines | As section 12. |
| PR8 | Islands under the minimum joining the nearest province across water | Keep; they read as that province's isles. |
| PR9 | TargetPerKingdom after the PV1 gate | 6 unless the gate says otherwise. |
| PR10 | Can the guild claim a neutral province by influence alone? | **Ruled yes (2026-11-03):** the hold line (60) means sovereignty where there is no sovereign, with no Seize and no hostility. |
| PR11 | How do kingdoms take neutral provinces? | **Ruled yes (2026-11-03):** an annexation bar per neutral province; each neighbouring kingdom adds to it each lunation, and the first to fill it takes the province. In PV3's scope; built in PV3b (2026-11-05) with its numbers PR61 to PR66. |
| PR12 | If the PV1 gate shows provinces straddling ridges too thin to be a big range | Add a climb term to the flood (a cost per unit of elevation gained from one tile to the next), so borders sit on crests and watersheds. That is one constant and one line, and it leaves the rest of the partition's logic alone. Raising ElevationWeight is the blunter alternative: it makes every high plateau expensive, not just the ridges. |
| PR13 | Big mountain ranges as provinces of their own | **Ruled yes (2026-11-03) and built:** section 4.3, step 2. |
| PR14 to PR21 | Diplomacy as a source of influence: estates, Regard floors, favors as deeds, the Patron's estate, standing multipliers, no envoy pump, betrayal costs, conquest closing the door | **Approved (2026-11-03, 16:01, "Looks like a plan"):** as section 7a. PV2b-1 built PR14, PR15, PR18, PR19, PR20 (its first half) and PR21 (2026-11-04); PV2b-2 built PR16 (2026-11-05, as PR44 was ruled); PV2c built PR17 (2026-11-05, section 7i); PR20's second half moved to PV3 and was built in PV3a (PR55). |
| PR22 | Stability once influence is per province (section 7b) | A kingdom where the guild holds at least one province gains the +4 stability a lunation, in place of the kingdom value at 40, which a provincial guild never reaches. One reader, one line. **Ruled: keep (2026-11-04, 23:54), as built in PV2b-1.** |
| PR23 | Numbers on the Reach lens (section 7c) | Build them when a gamepad or a playtest asks: the readout covers the mouse, and labels for about sixty provinces clutter the whole-world view. **Replaced by PR28 (built).** |
| PR24 to PR29 | Provinces on every lens: province ink and the inks' least widths, the Political lens without the darker tile, names when zoomed in, the Reach bands with the stance in the readout, numbers under the names, the rim | **Ruled yes (2026-11-03, 22:29, the defaults) and built:** docs/provinces_v1_7d_lenses.md. |
| PR30 to PR35 | The map after 7d: the water, the frame and its paper, settlement marks, the names' halo, the clock in the bar | **Ruled yes (2026-11-04, 00:10, the defaults) and built:** docs/provinces_v1_7e_map_polish.md. |
| PR36 to PR43 | The desk, the frame, a sharp map, a lighter HUD: the sea's sky band and glints, the atlas at the window's pixels, the names' font and halo, the desk and frame, the corners, the bar's buttons and view toggle, the Register's slot and regions, the hint | **Ruled yes (2026-11-04, 12:53, the defaults) and built:** docs/provinces_v1_7f_desk_and_hud.md. |
| PR44 | Favors as deeds (PR16): a favor called in already has a field effect for each type. How do the deeds meet them? | One call-in, two uses where a deed applies: the field effect, or the favor spent as its deed, in the province the party stands in (Political, Intelligence) or the courtier's estate (Military, Economic). Arcane and Passage wait for PV4, the Economic yield for PV2c. docs/provinces_v1_7g_deeds_and_courts.md, section 14. **Ruled: the default (2026-11-04, 23:54, "do the one call in with two choices") and built as PV2b-2 (2026-11-05): that doc's section 17.** The Economic yield followed in PV2c (section 7i, PR48). |
| PR45 to PR50 | What holding gives (section 7i): resupply anywhere in a held province and the camp at an ally's odds; the font as a cast discount; Sighted at the new moon; the supply yield and the Economic favor's double; the province card; opened land joining a province | **Ruled yes (2026-11-05, 13:53, the defaults) and built:** docs/provinces_v1_7i_held_benefits.md. |
| PR51 to PR60 | Fronts per province (section 8): the ruler as a kingdom, how a front walks and where, influence on a change of hands, the collapse as built with PR20's second half, Seize per province, who rules where you stand, caches, the map, the cut | **Ruled yes (2026-11-05, 15:05, the defaults) and PV3a built:** docs/provinces_v1_8_fronts_per_province.md, sections 10 and 12. PR20's second half is PR55. |
| PR61 to PR66 | Annexation's numbers (PV3b): the pace, the guild's say, the race, what an annexation does, what the player sees, the gate's lever | **Built on their defaults (2026-11-05, after Gate PV3a; Magos: "continue building out this path"), not yet ruled:** docs/provinces_v1_8_fronts_per_province.md, section 13. |
| PR67 to PR73 | The Bastion (PV4): hop costs, crossings, the chassis, the maneuvers, the font, the castle in a war, what the player sees | **Built on their defaults (2026-11-05; Magos, 16:53: build it all on the defaults and test later), not yet ruled:** docs/provinces_v1_9_bastion.md. |
| PR74 to PR79 | The Keeper (PV6): waking, the deck, the cards, what it knows, the strike, what the player sees | **Built on their defaults (2026-11-05, as PR67 to PR73), not yet ruled:** docs/provinces_v1_10_keeper.md. |
| PR80 to PR85 | Small places (PV5): the survey and its timing, the castle's roads, the forward camp as a waystone, the stride kept, what the player sees | **Built on their defaults (2026-11-05, as PR67 to PR73), not yet ruled:** docs/provinces_v1_11_small_places.md. |
| PR86 to PR95 | Troops (PV7): the six lines and their grounds, raising and capacity, upkeep, ranks and doctrines, the garrison, the intents, the Orders card, the record of a battle, what the player sees, what waits for PV7c | **Built on their defaults (2026-11-05, as PR67 to PR73), not yet ruled:** docs/provinces_v1_12_troops.md. PR7 (the six lines) is built as section 12 proposed. |
| PR96 to PR105 | PV8: a rumor's province, the castle running rumors down, what the player sees (PV8a-1); companions' leads, the Leads card, Known and Scrying (PV8a-2); chapters III to V on provinces and the seat as the first held province (PV8b) | **PR96 to PR98 built on their defaults (2026-11-05), not yet ruled; PR99 to PR105 specified, not built:** docs/provinces_v1_13_orders_and_leads.md. |

---

## 17. PV1, PV2a and the province readout as built (2026-11-03)

Ranges (15:35, D237 to D238): ProvinceBuilder.cs and ProvinceSaveAssert.cs were replaced whole by their range versions through `Claude outputs/provinces_pv1/ranges/apply_ranges.py`. The assertion adds a range world: one kingdom with a nine-by-nine block of mountain ringed by hills; the mountains and hills become one 121-tile Mountain province.

Files: Province.cs, ProvinceBuilder.cs and ProvinceSaveAssert.cs (new); WorldData.cs, WorldGenerator.cs, CycleInitializer.cs, WorldAtlas3D.cs, StrategicView.cs and CampusGuildPanel.cs (surgical, via `Claude outputs/provinces_pv1/apply_provinces_pv1.py`). Decisions D230 to D236 and the verification record are in claude/session_log_2026-11-03_provinces_pv1.md.

No C# compiler was available in either shell, so the build was checked four ways: a line-for-line Python mirror of ProvinceBuilder run on the assert's scratch world and on nine stand-in worlds (no rule broken; build well under a second); a C# structural lexer; a scope checker for CS0136 and CS0128 (proven on planted errors first); and name tracing of every member the patches touch. The first real proof is Godot's build plus "Assert Round-Trips".

### PV2a as built (2026-11-03, after 16:01)

Decisions D239 to D250 and the verification record are in claude/session_log_2026-11-03_provinces_pv2a.md. ProvinceInfluence.cs is new; Province.cs and ProvinceSaveAssert.cs were replaced whole; KingdomState.cs, KingdomTickSimulation.cs, ExpeditionManager.cs, StrategicView.cs, CycleInitializer.cs, WorldAtlas3D.cs and CampusGuildPanel.cs were edited surgically. All of it went through `Claude outputs/provinces_pv2a/apply_provinces_pv2a.py`, which checks every starting blob and writes each file at the blob it was validated at.

The rules were checked on a line-for-line Python mirror of ProvinceInfluence (`Claude outputs/provinces_pv2a/tools/influence_port.py`). `tools/test_influence.py` runs the assert's influence steps on the scratch world, and all of them pass. On four stand-in worlds, sixty lunations with the castle parked held nothing; one deed of 20 then held the castle's province; and the kingdom's value moved by 1 to 3. The structural lexer and the scope checker pass all ten files. As with PV1, the first real proof is Godot's build plus "Assert Round-Trips".

### The province readout as built (2026-11-03, evening)

Moved with section 7c to docs/provinces_v1_7c_readout.md (2026-11-04). Decisions D251 to D257 are in claude/session_log_2026-11-03_provinces_pv2a.md, section 9.
