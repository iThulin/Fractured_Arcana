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
- **A new save check**, `FightLaunchAssert`: it dirties every field on the
  router and checks that a new fight starts with none of it.

## One change a player can meet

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
defence and a portal strike from the map, each ending back where it started.

## Rulings needed

- Retire the Armory and Dormitory panels for the Forces screen (CAMPUS-41)?
  Forces does not list the wizard yet, so it would need that row first.
- Three campus landmark choices show an HP cost (`CampusLandmarkData.cs` 267,
  531 and 714) that is never taken at the campus. Take it, or drop the text?
- Some panels name a realm by its ruling faction, others by the realm's own
  name. Which one?
- Winning a castle defence pays nothing, unlike the other map fights. Intended?

## Left for later

- Duplicates inside the combat classes (ARCH-17 and the combat items) wait for
  exact saves inside fights. `CombatManager.Sundering.cs` still clears its
  return by hand for that reason.
- NEGOT-45, NEGOT-46, EXPED-51, CAMPUS-46, CAMPUS-51, UI-35, UI-36,
  STRAT-UI-30, STRAT-UI-31, ARCH-24, STRAT-SIM-39 and STRAT-SIM-40.
