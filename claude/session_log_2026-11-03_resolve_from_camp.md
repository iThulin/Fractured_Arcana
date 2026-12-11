# Session log 2026-11-03: the castle's role, the Resolve from Camp A/B, and provinces

**Asked (Magos), in three messages:**
1. A doubt that most players will like exploration. It reads like a Civ or Stellaris scout made into the main mechanic, and those games automate their scouts. It is too central to remove, and the moving castle fighting over territory is the part he loves.
2. After the review (X1 to X7 below): "I think the identity of the castle is the main problem. I wanted to build out a modular castle that lets you decide how to use the castle, but in the process it lost its bastion identity."
3. At 13:56:
   - He likes the font idea.
   - Movement must stay visible: "otherwise the whole game starts to feel like a spread sheet."
   - He wants the overworld chunked into discrete zones whose holding is tied to influence, like Age of Wonders 4, so warfronts can stand on any contested zone.
   - He worries that customization lives in the wizard party and not the regular troops. Troop options were planned for the DLC but may belong in this system now.

**Decided under the delegation:** D223 to D229 (section 3). Next free number: D230.

---

## 1. The review, in short

- **4X games automate scouts because a scout's choices are obvious, not because exploration is unfun.** Games built on exploration (Heroes of Might and Magic, FTL, HighFleet, Against the Storm) make movement scarce, the map contested, and waiting expensive.
- **The current loop is a scout loop.**
  - The wild is about 5 to 10 times emptier than run_structure_v2's regions: about one place per 85 to 135 wild tiles, against one per 10 to 20.
  - The 2026-09-21 ruling made the castle the scout: march, camp, sight a radius, plant waystones. The castle works no encounter place.
  - The territorial play he loves is automated: postings on the tick, and dice for castle threats.
- **Information and travel are substitutes.** Once a camp marks everything within 8 tiles, the walk to a marked place carries no decision. The 2026-10-30 report missed this.
- **Nothing has fixed what is at stake when the castle moves.** July fixed content, September fixed scale, October fixed information.

## 2. Rulings

| # | Question | Ruled (2026-11-03) |
|---|---|---|
| X1 | The castle's job | **A territorial piece and a mobile font of magic for overworld spellcasting.** The modular castle lost its bastion identity. |
| X2 | The 3D window | **The wrong tool for exploring the large map.** It suits small-scale exploration: cities, dungeons, strongholds, warfronts and the like. |
| X3 | One Keeper hunter on the strategic map, driven by the blank's signal and tied to the Conjunction | **Yes.** |
| X4 | The castle in fights | **Sieges and assaults only.** |
| X5 | Freeze Standing Orders O4 to O6 and the knowledge ladder's L4b2, L5 and L6 | **Yes.** |
| X6 | The tests before the spec | **"Let's build it":** test 2, the Resolve from Camp switch, built below. |
| X7 | Orders as a drawn hand | **The font is a grimoire** ("I like the font idea"). No player deck on the map is the recommendation he has not overruled. The Keepers' revealed intent deck is still a recommendation (section 6). |
| M1 | Movement | **Movement stays visible** (13:56): without it the game reads as a spreadsheet. |
| Z1 | The map's unit | **Discrete zones whose holding is tied to influence, with warfronts on contested zones** (13:56). The shape is proposed in section 7, with its rulings. |
| T1 | Troops | **Open** (13:56): customization lives in the wizard party, not the regular troops. Recommendation in section 7. |

## 3. Built: the Resolve from Camp A/B switch

**What it does, after revision 1.** With the switch on, a field party's march walks briskly to its end. That is about twice the normal pace (about nine tiles a second against four), with no pause between steps and no stop for a sighting.
- Every step is the same real move: rations, Hull, weather, patrols, ambushes, and every trouble halt (the Hull at a quarter, too few rations for the next tile, no way onward, the bearing lost).
- The 3D pawn's glide is matched to the brisk hop, so the walk reads as one continuous movement.
- When the march lands on a place on the way, it stops, because that place's encounter has just opened.
- Clicking a marked place therefore takes you there in about a second and opens its encounter. Clicking the castle brings you back to extract.

**What it leaves alone.** The castle's own sorties, road-follow forks, the Classic Exploration switch, and everything on the strategic map.

**Decisions:**
- **D223. The walk is compressed, not skipped.** The party token's hop animates faster (`OverworldPartyToken.SpeedScale`), and the march schedules its next beat as soon as the hop lands.
  - The move, its cost and its signals fire exactly as before, and in the same order.
  - A teleport that charged the route's cost would have dropped the per-step patrol, weather and ambush rolls, so the two arms would differ in risk as well as in time.
- **D224. No sighting halt under the switch, but a stop on a place on the way.**
  - The march re-plans every step, so it routes around places it newly sees (the POI path weight).
  - If it still lands on an encounter place, the place's panel has opened, and the party must not walk on from under it.
- **D225. Field parties only.** The castle's scouting sortie is the role X1 retires, so testing it would measure nothing.
- **D226. The test lives inside the window, not on the strategic map.** A map-side "send the party to that place" would have cost a deploy and an extract for every place. That overhead belongs to neither arm of the question, and it would make the map-side version feel worse than the real one will. The map-side verb is X2's, in the spec.
- **D227. The switch sits in the Guild panel's EXPEDITION grid, after the "Force next POI" dropdown.** That keeps the caption and the dropdown on one row of the three-column grid.
- **D228. The arm is written in the run journal.** A dive with the switch on logs `ab_resolve_camp` at deploy, so the two arms can be told apart in `user://run_logs` afterwards.
- **D229. Revision 1: brisk, not instant** (M1, 13:56).
  - An instant walk would have mixed two questions: whether the walk holds a decision, and whether the player misses seeing movement.
  - The brisk walk keeps the movement and drops only the decisions, so the test now asks the first question alone.
  - The pace: the 2D hop at twice speed (`BriskWalkSpeedScale` 2), the 3D glide at 0.1 s per tile (`ExpeditionWindow3D.PawnHopSeconds`, normally 0.18), and the next beat on the next frame.
  - `InstantWalk` is renamed `BriskWalk`.

**Files, written to the Mac** (`~/Development/Fractured_Arcana`, over `00f7cbb` plus the uncommitted O3b, O3c and L4b1):

| File | Before | After the switch | After revision 1 | What |
|---|---|---|---|---|
| `Scripts/Data/SaveState/PlayerSession.cs` | `adfb255` | `48f1e2a` | `b9b7e8c` | `DebugResolveFromCamp` (session only, not saved) |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `9ecb1a9` | `0d0b622` | `cd8b7c9` | the checkbox |
| `Scripts/Systems/Overworld/Expedition/OverworldPartyToken.cs` | `d5c31fd` | `6efaddb` | `2709b42` | `SpeedScale` on the hop |
| `Scripts/Systems/Overworld/Expedition/ExpeditionWindow3D.cs` | `59c5c83` | | `6c502b3` | `PawnHopSeconds` on the pawn's glide |
| `Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs` | `0df6433` | `f9bac2a` | `91b1087` | `BriskWalk`, the pace, the sighting skip, the stop on the way, the resets in `EndStride`, the journal line |
| `Claude outputs/resolve_from_camp_ab/` | new | | | `apply_resolve_from_camp_ab.py`, then `apply_brisk_walk.py` |

**Checks run, on both scripts:**
- Each script checked every file's starting blob and that every anchor matched exactly once. It wrote only after all edits succeeded, and verified each written blob. A second run refuses.
- Each edit is balanced in () [] {}, ASCII only, and free of the banned dashes. A C#-aware structural pass (strings, chars and comments skipped) passes on all five files.
- No `InstantWalk` reference survives.
- Both em dash greps from CLAUDE.md are empty, and no git lock files were left.
- Every name the new code uses was traced to its declaration: `_fieldRun`, `_strideHasMoved`, `_overlay.OverlayAt` (`TileOverlay.Poi`, `.Consumed`), `IsEncounterPoi`, `HaltTone.Choice`, `EndStride`, `LogRun`, `ScheduleStrideTick`, `_window3D`, and the panel's local `Check`.
- `CombatPresenter.SpeedScale` is a different class, and the token's property follows its convention.

**Not checked:** a compile. There is no .NET SDK in either shell.

## 4. Your steps

1. Build: `tools/build-check.sh`, or the editor.
2. Turn on Debug Mode. In the Guild panel's EXPEDITION section, tick **Resolve from Camp (A/B: a brisk walk that never stops to look)**. It is session only and is read live.
3. Play two lunations with it on and two with it off, from the same kind of start: march, camp, take the field, and work what the camp marked.
4. Note:
   - every moment you miss the walk: a sighting you would have turned aside for, a patrol you would have stepped around, a route you would have chosen;
   - minutes on the map against minutes in fights and tables. The run journal timestamps every event, and switch-on dives carry `ab_resolve_camp`;
   - whether you cast any overworld spells. If the castle is to be a font, they have to matter.
5. Commit O3b, O3c, L4b1 and this switch together: 19 modified files, `LeadRecord.cs`, the two new `.uid` files and `Claude outputs/resolve_from_camp_ab/`.

**What the result decides.** If you do not miss the walk, the wild stride goes in the spec, and wild places resolve from the map with one travel check and a visible, brisk traverse. Whatever you do miss is named, and it becomes part of that check.

**Known edges:**
- The roaming caravan's panel does not stop a march. This is pre-existing, and more visible at speed.
- Window streaming can hitch on a long brisk march.
- The camera's leash still eases over 0.18 s, so it trails the pawn slightly at the brisk pace.
- The arrival halt still says "the castle".

## 5. Found while reading

The eight castle modules sort by the role each serves:

| Role | Modules |
|---|---|
| Fighting at the castle, already the X4 identity | Ballista Nest, Brazier Rack, Repair Winch and Ward Lantern (stations on the deck), and Waystone Focus (the wizard reaches a castle defense a round sooner) |
| Travel | Auxiliary Furnace (+8 fuel), Reinforced Keel (+25% Hull) |
| The waystone network, the scout role X1 retires | Waystone Conduit (+1 passage per raised waystone) |
| The font or the claim | none |

Also found: a warfront today decides a whole kingdom. `KingdomTickSimulation.FallToAggressor` flips the defender kingdom's `ControllingFactionId`, and `SeizeForGuild` hands the guild the whole kingdom. Influence (`KingdomState.PlayerInfluence`) is per kingdom too. The code's comments already call a kingdom's territory a "province".

## 6. X7

**Ruled:** the font is a grimoire, not a deck. The overworld spells are known and priced in Essence, and the castle holds the pool.
- The ground the castle stands on refills it, through the sources that already exist: arcane ground, corrupted tiles, rests and outposts. Under section 7, that becomes the province it stands in.
- Every cast is loud and feeds the Keepers' trail.
- Constraint comes from position and noise, not from draws.

**Still recommended, not ruled:**
- **No player deck on the map.** A third deck that the player builds competes with the combat deck for the deckbuilding attention that is the game's core. Drawing strategic verbs also breaks the project's rule that determinism beats probability for tactical players.
- **The Keepers act from a revealed intent deck.** Each week the hunter shows its next move, the way enemy intents work in combat. The player builds nothing, and the antagonist stays readable.

## 7. The province direction (Z1, T1), proposed

**Provinces.** Each kingdom is cut into about six provinces (about 65 in a world), using AoW4's word for the unit.
- Seeds sit on the settlements, plus wild seeds to fill the gaps.
- Borders grow along rivers and ridges, so provinces follow the land.
- One new struct (`Province`) and one tile field (`WorldTile.ProvinceIndex`). Places are scattered per province (two or three each) rather than per kingdom.

**Influence and holding.**
- The guild's influence is kept per province, 0 to 100, generalizing `PlayerInfluence`.
- The castle's presence, resolved places, the settlement's goodwill, font blessings and garrisons raise it. Absence, Keepers, hostile pressure and corruption lower it.
- At 60 or more with no hostile force present, the province is held.
- A won Seize at a warfront is sovereignty, and turns that kingdom hostile.

**Warfronts per province.** A contested province carries the existing Advance bar. Kingdom wars move province by province along borders. A kingdom falls when its seat province falls. This replaces the whole-kingdom flip.

**What provinces simplify.** Staging points (held provinces), overrun (a contested province lost undefended), cache sieges (a cache's province), the castle's claim radius (the province it stands in), and the ladder's rumor rings (a rumor names a province). L1 to L4b1 carry over.

**The castle.**
- It marches province to province, with the walk animated across the world map (M1).
- It claims the province it stands in, and is the font for that province.
- It fights in sieges and assaults with its stations (X4).

**The party.** It resolves the province's places from the map with a brisk animated traverse, and dives into delves in the 3D window.

**The Keepers.** Columns move on the province graph toward the strongest blank, with revealed intents.

**Troops (T1): the system now, a small catalog, more lines in the DLC.**
- Why now:
  - Provinces need holders.
  - The field-party spec's own section 0 found that named companions cannot staff garrisons and postings (the body pool), and left it unsolved.
  - A system added in a DLC is bolted on. Content added in a DLC is cheap.
- Lines come from the character of held provinces: woods, hills, a city, marsh, arcane ground and so on.
- Doctrine charters act as AoW4-style enchantments on troop lines, and the guild's school adds one trait to all of them.
- In battle, troops appear only in sieges, assaults and warfront battles. Each company adds a deploy card and an order card to the hand, and acts on its own visible intents otherwise. This is the raised-dead machinery, and it keeps the 2026-09-20 rule that the deck is the only control.
- Party fights and delves carry no troops.

**Specs, in order:**
1. Provinces: generation, data, borders on the atlas, the province card.
2. Influence and contest: holding, warfronts per province, kingdom AI.
3. The Bastion: the province march, the claim, the font, sieges and assaults.
4. Resolving from the map, and delves.
5. The Keepers.
6. Troops.
7. The Standing Orders rewrite.

**Rulings the provinces spec will ask:**

| # | Question | Default |
|---|---|---|
| P1 | How many provinces | About six per kingdom, settlement-seeded, bounded by rivers and ridges |
| P2 | What holding means | Influence 60 or more is held (benefits, no change of sovereignty). A won Seize is sovereignty. |
| P3 | Warfronts | Per province, replacing the whole-kingdom fall. A kingdom falls with its seat province. |
| P4 | The castle's movement | Province to province, the walk animated along the route |
| P5 | Troops in the base game | The system and about six lines now, more lines in the DLC |
| P6 | Troops in battle | Deploy and order cards plus their own intents, in sieges, assaults and warfronts only |
| P7 | The player-facing name | "Province" |
