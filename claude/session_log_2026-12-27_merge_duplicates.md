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

- The list as it stands now is at the end of part 3.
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

- Fixed afterwards in its own pull request: on the upgrade screen the chosen
  row was dark text on a dark row. Its violet is now mixed into the parchment of
  the other rows. Built, and checked in one picture.

## Part 3: combat and negotiation

Built after exact saves inside fights (PR 20) were merged. No rule changed.

- **Spawning** (COMBAT-A-34): `CombatManager.Spawning.cs`. `FieldUnit` makes a
  unit, wires its events and places it. `ApplyDefinition` gives it what its
  registry entry says. The party, the first roster, reinforcements, summons,
  troop lines and map objects use them. Map objects still answer only their own
  death. Putting a saved fight back stays apart, since it restores fields whole.
- **Mouse** (COMBAT-A-31): `ColliderUnderMouse` and `UnderMouse<T>` replace seven
  copies of the same ray.
- **Board drawings** (COMBAT-A-44): `BoardOverlay` is the node behind the aim
  arcs, the facing arrows and the guard tethers.
- **Enemy plans** (COMBAT-B-30): `EnemyIntent.AtTile` replaces ten hand-built plans
  against one tile.
- **Health after a fight** (ARCH-17): a win, a withdrawal and a single unit that
  leaves all go through `CarryHealthOut`.
- **Objective kinds** (COMBAT-B-34): `IsKnownKind` is the one list.
- **Negotiation** (NEGOT-45): `FabricatedDevice` makes Tinker's clause for the
  card and for the school move.
- **Rest of earlier items**: the in-battle card choice uses `CardUi.AddPreview`
  (UI-35), the enemy action log uses `CsvSink` (INFRA-30), the Sundering drops
  its return through `EncounterRouter.DropReturn`, and perk text comes from
  `CompanionPerks.Describe`, beside the numbers it quotes (UI-36).
- One thing a player can see: the Forces screen lists a companion's stances by
  name, as the companion dossier does. It used to show the internal ids.
- COMBAT-B-31 needed nothing: the second flood loop was already gone.

### Checks

- Build clean. All seven `--verify-*` runs, `--verify-moments` and
  `--verify-finale` among them,
  `verify_content.py` and `verify_negotiations.py` pass.
- Headless, old and new code side by side: 52 fights (moments, circuit,
  necromancer and regional suites) and 10 campaigns (campaign, relief and
  recovery). Results, damage, cards, decisions and events are identical.
- `moments --moments reload`, which reopens the fight after every action on
  eleven maps, ends exactly as `--moments record` does.
- On the real board with a display: the vertices and colours of the three
  overlays and 38 mouse picks are the same on both. The in-battle card choice is
  the same picture, pixel for pixel.
- Those runs were made on b96b56e. After merging 3e02f90 the build, the game
  checks, and the moments and campaign suites were run again, old against new.
- Not checked: dragging units and clicking in deployment by hand, the Forces
  screen in a picture, and the Fabricate card in a played negotiation.

## Part 4: cards, hex maths, expeditions, panels, strikes

No rule changed.

- **Card effects** (CARDS-45): one mana gain effect, one `scry`, and Dispel uses
  the same `Strip` as the other cards.
- **Hex maths** (ARCH-21): `HexDirection.All`, `HexCoord.Distance`, and two
  roundings that stay apart on purpose. `Round` is for a point, `RoundOnLine` for
  a line of sight. They settle ties differently on about 1 tile in 150, so one
  rounding for both would change who can be hit. The conduit lines keep their own
  for the same reason.
- **Board** (TERRAIN-30): exit and objective borders share
  `MovementZoneRenderer.TileBorder.cs`, and both reach searches share
  `AddReachableTiles`. Outcrop and mountain rocks are placed by `ApplyObstacle`
  like every other rock.
- **Mana** (COMBAT-A-41): `GameState.SyncMana` replaces the hand-written copies.
- **End of an expedition** (EXPED-46, EXPED-47): `CloseExpedition`, `TakeStash`,
  `SecureStaging` and `WorldData.AddStagingPoint`.
- **Panels** (STRAT-UI-34): `ModalPanel` is the frame of the map's dialogs and
  story panels. `DialogFit.PopupOnce` shows a dialog and frees it when it closes.
- **Strikes** (COMBAT-A-37): the preview and the attack ask the same
  `MartialBlockReason`, and a castle weapon the same `StationBlockReason`. Seven
  places ask `HasClearShot` or `ShotBlockReason` about sight and full cover.
  `SpendMark` and `StrikeDelivery` serve the attack, the maneuver and the reaction.

### Checks

- Build clean. All seven `--verify-*` runs, `--verify-moments` and
  `--verify-finale` among them, `verify_content.py` and `verify_negotiations.py`
  pass.
- Headless, old and new code side by side (3e02f90 against this work): 52 fights
  (moments, circuit, necromancer and regional suites) and 7 runs (campaign and
  expedition suites) are identical. The relief and recovery suites were identical
  before the panel and strike changes and were not run again after them.
- `moments --moments reload` ends exactly as `--moments record` does. Compare it
  with `record`, not with a plain run, which plays differently.
- Necromancer case 1 often stops with an engine error at shutdown: 5 of 8 runs on
  the old code and 5 of 8 on the new. Every run that finishes gives the same
  result on both.
- Exit and objective borders, the reach of six units and the line of sight
  between every pair of tiles are the same on both.
- The map's panels have the same layout as before, apart from one level of
  nesting in the spoils panel that does not show.
- Not checked: any of this played by hand, a castle weapon that is refused a
  shot, and the first posting page of the finale in a picture.

## Part 5: two rulings, and what a card may target

Rulings by Magos, 2026-12-27:

- **Cleansing and stealing follow the status tooltips** (CARDS-46).
  `StatusCatalog.IsHarmful` is what a tooltip shows as a debuff, a mark or damage
  over time. Every cleanse goes through `Unit.Cleanse`. `StatusCatalog.IsHelpful`
  is what a tooltip shows as a buff. Stealing, stripping, Wither, longer buffs and
  "per buff" cards all read it through `Unit.HelpfulStatuses`. Traits, such as
  Anchored and Wildlife, are neither. A bound unit still cannot be cleansed.
  - New for players: Phoenix Protocol also lifts Bleed, marks, Vulnerable and
    Suppressed. Sap no longer steals marks, Bleed or an enemy's channelling marker.
  - Buffs that are not statuses (guarded, vigil, undying, invulnerable) are still
    neither stolen nor counted.
  - `StatusTiming` keeps its own list. It decides when a status loses a turn.
  - Lifting poison also clears its drain, so a weaker poison later is weaker.
- **The Satchel button is gone** (COMBAT-A-30). The unit a mission protects is
  offered the tablets on the wizard's belt as cards, free as before.
  - The belt cards were drawn behind the hand, so a wizard could only use items
    through the button. Beside a hand they now stand in a column above End Turn
    (`CombatUI.SetItemCards`). A martial's tray has not moved.
  - Kinds left at home in the launch drawer no longer show as cards. Only the
    Satchel used to respect that choice.
  - The stops, Withdraw and the reaction panel sit 54 pixels lower, in the
    button's old place.

Card targets (the rest of COMBAT-A-37): `SelectUnitTarget.BlockedAt` says whether
a spell reaches a tile, and `Wants` whether it is meant for a unit. The outline, the
item tiles, the headless player and the cast ask them. What can be cast has not
changed. The outline has, because it was wrong in two cases:

- It ignored the extra range of Extend and the Focus Stone.
- It ringed units that a card for constructs or spirits would refuse.

ARCH-27 (reward paths) was read. Gold, splinters, items and supplies come from
separate tables that do different jobs, so there is no duplicate to merge.

### Checks

- Build clean. The six `--verify-*` checks, `--verify-moments`, `verify_finale.py`,
  `verify_content.py` and `verify_negotiations.py` pass.
- Headless against 6b1214e: 52 fights and 7 campaign and expedition runs are
  identical. They do not cleanse or steal enough to show the new rule. In the last
  run Necromancer case 1 hit the known engine error at shutdown. It was identical
  in the run before, which lacked only the item column.
- In the real battle scene, driven by a script: what is cleansed, stolen and left,
  the outline with Extend, a tablet read over a protected unit, an item used from
  the column, and pictures of the column.
- The protected unit in that test was a companion marked as one, not a real
  protect mission.
- Not checked: any of this played by hand.
## Part 6: element colours, Escape on the map, the enemy list

Ruled by Magos, 2026-12-27: merge all three, although a player will notice.

- **One colour per element** (UI-41). `ElementColors.Get` takes a card tag or a tile's
  element and answers with the board's own tint. Card tags, the attunement bars, the
  tile tooltip and the reaction chart read it. The board has not changed colour.
  - New for players: Storm is violet everywhere (it was green on cards, yellow in the
    attunement bars). Arcane tags are pink, which keeps them apart from Storm.
  - Storm, lightning and arcane spell effects took the same hues in `VfxLibrary`.
  - Text on a coloured tag turns dark a little sooner (`GetTextColor`), because dark
    reads better on the new Fire, Storm and Earth.
  - The orange and blue of "Top Half" and "Bottom Half" were element colours by
    accident. They have names of their own now and look the same.
  - Rarity colours have one table. `RarityColor(string)` is for items.
- **Escape on the map** (STRAT-UI-35) closes one thing at a time: the panel on top, then
  the province card, then the city view. After that it opens the pause menu.
  `StrategicView.TopMapPanelClose` is the one list of panels, and `ChronicleQuiet` reads
  it too. An event, the Conjunction, an outcome and the finale need an answer, so
  Escape opens the pause menu over them. In the city it used to leave the city with
  the event or building panel still up.
- **The enemy list** opens an enemy through `InspectEnemy`, like a click on the board, so
  the name and health numbers over its head show too.

### Checks

- Build clean. `--verify-saves`, `--verify-cards`, `--verify-maps`,
  `--verify-enemy-field`, `--verify-moments`, `verify_finale.py` and
  `verify_content.py` pass.
- In the real map scene, driven by a script that sends the Escape key: supply cache,
  front, maneuvers, province card, help, building, construction, help over a building,
  an event, the city view and the pause menu each did what is written above. The
  visited capital's services panel was not opened by the script.
- In the real battle scene: pictures of the cards, the reaction chart, imbued tiles and
  an enemy picked from the list. Spell effects were not photographed.

### Still to verify in the game

- Storm and Arcane spell effects in their new colours.
- Necrotic tags are a violet close to Storm's, and Spirit tags a blue close to Ice's.
  They belong to other schools and the tags carry their names.

## Part 7: scatter, dialogs and notices

Magos, 2026-12-27: merge the last two as well.

- **Scatter** (TERRAIN-29). Grass, flowers, rocks and trees share
  `HexGridManager.Scatter.cs`: the density scale, the hex shape and clump field
  (`ScatterField`), one roll on a tile (`TryScatter`), the weighted pick, and the
  MultiMesh with its bounds (`AddScatterField`). Each file keeps its own settings and
  rules. Grass still rolls its own blades, because they cross into grassy neighbours.
  The order of the random draws is unchanged, and must stay so.
- **Dialogs** (ARCH-25). All open through `DialogFit` (`Popup`, `PopupOnce`,
  `PopupFixed`, or `Dress` for one that is built once and reused). The map's look is now
  the whole game's: gold title, raised title bar, the confirming button in gold.
  `StyleNewDialog` is gone.
- **Notices** (ARCH-25). Toasts and the field's halt card share `UITheme.MakeNoticeStyle`.
  Toasts have squarer corners than before, and the halt card a slightly thinner edge.

### Checks

- Build clean. `--verify-saves`, `--verify-cards`, `--verify-maps` and
  `--verify-moments` pass, as do `verify_canopy.gd`, `verify_terrain_paint.gd` and
  `verify_meadow.gd`.
- Eight maps built before and after (five themes, three densities, changed weights,
  single meshes): 1,056 scatter fields, every instance transform, custom value,
  colour, bound and material identical.
- Pictures of a dialog with three buttons, the reaction chart and three toasts. The halt
  card was not photographed.

### Duplicates on the audit's list that are still there

- Kept apart in ARCH-25: the Register's slips, which are its voice on parchment, the
  field's one-line hint (`ShowInfo`), and custom tooltips beside plain ones.
- Not duplicates after all: `damage_per_spell_cast` counts one Arcanist's own
  spells, `damage_per_spells_cast` the whole party's. `MapRecipe.ParseElement`
  differs from the card parser on purpose.
- Already gone when this part began: CARDS-47, most of STRAT-SIM-42 and several
  COMBAT-A-42 items.
