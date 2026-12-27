# Session log, 2026-12-27: merging duplicated systems, part 1

Works through the Replace and Simplify lists of the 2026-12-27 audit, on top of
`combat/c3-posts` at 252825f. Campaign, campus and expedition code only.

## Built

- **One way into a fight, one way back** (ARCH-16, STRAT-UI-27, part of
  UI-39). `EncounterRouter.BeginFight` clears whatever the last fight left and
  sets the next one up; `EnterFight` saves and changes scene; `TakeReturn` and
  `PayInto` handle the way back. Every launcher outside the combat classes uses
  them.
- **One narrative outcome applier** (STORY-08, CAMPUS-45).
  `NarrativeOutcome.ApplyToGuild` serves the field, the campus and the city.
- **One building lookup** (CAMPUS-43). `CampusBuildings.WorkingTier` and
  `BuiltTier`. Shared panel text helpers in `CampusUi` (part of CAMPUS-42).
- **One of each on the map** (STRAT-UI-28, part of STRAT-UI-29, STRAT-SIM-42,
  part of ARCH-22). `CycleState.AddNews`, the province label, the capital
  lookup, realm borders, and the count of able members in `FieldPostings`.
- **Small ones.** Envoys sent from the council and from the field go through
  `CouncilMissions.Dispatch` (NEGOT-46); the field's half price is kept, since
  it is deliberate. Card upgrades use the JSON the loader already read
  (CAMPUS-46). Shards are counted in one place (CAMPUS-51). Three spell
  descriptions lost their design notes (EXPED-25).
- **A new save check**, `FightLaunchAssert`: it dirties every field on the
  router and checks that a new fight starts with none of it.

## One more change a player can meet

A campus event choice that promises a spell, a card or a map reveal now gives
it. The campus copy of the applier used to drop those three.

## Checked

- Compiled with no errors or warnings.
- `--verify-saves` (10 groups), `--verify-cards`, `--verify-maps`,
  `--verify-cipher`, `--verify-enemy-field`, `verify_content.py` and
  `verify_negotiations.py` pass.
- Headless suites with no errors, limits or timeouts: campaign, campus, guild,
  recruitment, expedition and quests, all with every change in.

## Still to verify in the game

Not played by hand. Worth a look: a district fight, a posting fight, a castle
defence and a portal strike from the map, each ending back where it started. Also click the
Armory and the Dormitory in the city and press Enter: the Forces screen and the
card were checked in screenshots, the click itself was not.

## Rulings by Magos, 2026-12-27, and what was built for them

- **The Armory and Dormitory panels are replaced by the Forces screen**
  (CAMPUS-41, part of UI-36). Forces has a first row for the wizard, names the
  armory items that fit someone else, and names the people not in the guild
  yet. The two buildings keep their card and get Enter: the Armory opens Forces
  on the wizard, the Dormitory on the campus bench. The first moon's equip step
  goes to Forces.
- **Campus choices lose the HP cost they never took**: the belfry, the
  observatory and the library.
- **A realm goes by its own name everywhere**: `ProvinceControl.RulerName`. The
  callback that carried faction names through the war, annexation and supply
  cache code is gone. War news, the province readout, the place card and the
  court names changed.

## Known, and older than this work

About one headless campus case in ten ends with leaked Godot objects while the
engine closes, after its expedition has finished. 252825f does the same: 3 of
32 extra cases there. The cause is not known.

## Left for later

- Duplicates inside the combat classes (ARCH-17 and the combat items) wait for
  exact saves inside fights. `CombatManager.Sundering.cs` still clears its
  return by hand for that reason.
- NEGOT-45 waits for exact saves inside negotiations.
- The rest of UI-36. See part 2 below for what is left of its items.
- EXPED-51 needs nothing: the save fixes already left one capture of the run.
- Winning a castle defence pays no gold, unlike a posting fight, but it hands
  back the resupply days the assault cost. Left as it is.

## Part 2: travel, threats, map drawing, cards, logs and loaders

Nothing here is meant to change how the game plays or looks. No save field changed.

- **Threats** (STRAT-SIM-39): `ThreatRules` holds the stance shift, the
  reduction for company, a raid's share, injuries and the seeded roll. The four
  threat modules keep their own numbers and pass them in. Seeds are the same,
  so a saved game rolls the same threats.
- **Travel** (STRAT-SIM-40): `WorldRoutes` holds the hops between provinces,
  the cost of every tile to one destination, the straight line between two
  tiles and the charted corridor. `FieldMarch`, `CastleMarch`, `CastleHops`,
  `KeeperHunt`, the war fronts, the atlas and the strategic view use it. In
  `OverworldMovementCost` the edge test is written once. The three
  cost models stay: a party on foot, the castle and an expedition step pay
  different things.
- **Map drawing** (STRAT-UI-30, STRAT-UI-31): `HexField3D` holds what
  `WorldAtlas3D` and `ExpeditionWindow3D` both drew from their own copies.
  Water and fog heights, the window's gentler relief and each view's brightness
  noise stay apart on purpose. In the atlas a click and a hover now share one
  pick (`TryTileAt`), and both kinds of city share framing and grounds.
- **Cards** (UI-35): `CardUi.AddPreview` replaces seven hand-built previews.
  The card is in place on its first frame, where a timer used to put it there up
  to 0.05 seconds later. `CardRowHelpers.AddCardColumns` is the row of the deck
  editor, its stash and the upgrade screen.
- **Logs** (INFRA-30): `CsvSink` writes the combat, run and negotiation
  telemetry. Column names are the same.
- **Loaders** (ARCH-24): `JsonData.Read` and `JsonData.Files` read the authored
  JSON in 26 files. A file that cannot be parsed is always an error in the
  log that names the loader and the file. What is cached stays with each loader.
- **Campus panels** (CAMPUS-42): `CampusUi.AddPanelLayout` opens the Workshop,
  Scribe, Undercroft and Seat panels.

### Checks

- Build clean. All five `--verify-*` runs, `verify_content.py` and
  `verify_negotiations.py` pass.
- Pictures before and after, pixel for pixel the same: nine of the atlas and
  the expedition window (overview, fog edge, home, home city, another city),
  six of the card library, upgrade, deck, reward and pile screens, and two of
  the card rows (a chosen card, a finished card, a stash). The atlas's own lead
  ring was not in any picture. The window's was.
- Everything the loaders hold, written out and compared before and after: the
  same.
- Headless, 41 cases in 11 suites: no errors, limits or timeouts. The campaign,
  guild, quests and recruitment suites (20 cases) were also run on
  combat/c3-posts at c3b2dd0: trips, decisions, events and battles are identical.
- The pictures and the loader comparison were made before PRs 13 and 14 came in
  from combat/c3-posts. Every other check was run after.
- Not compared in pictures: the four campus panels. Nothing was played by hand.

### Left

- `CombatManager.CardChoice` builds its own preview and
  `CombatManager.EnemyActions` its own CSV line. Both are combat code and go
  with part 3.
- Fixed afterwards in its own pull request: on the upgrade screen the chosen
  row was dark text on a dark row. Its violet is now mixed into the parchment of
  the other rows. Built, and checked in one picture.
