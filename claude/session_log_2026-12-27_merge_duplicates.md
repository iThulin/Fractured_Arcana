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
- UI-35, the rest of UI-36, STRAT-UI-30, STRAT-UI-31, ARCH-24, INFRA-30, STRAT-SIM-39 and
  STRAT-SIM-40.
- EXPED-51 needs nothing: the save fixes already left one capture of the run.
- Winning a castle defence pays no gold, unlike a posting fight, but it hands
  back the resupply days the assault cost. Left as it is.
