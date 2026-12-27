# Session log, 2026-12-27: campaign, campus, expedition, negotiation and interface bugs

**Asked:** fix the bugs from the codebase audit of 2026-12-27, and stop for a ruling where one is needed. This session took the bugs outside combat and saving. Branch `claude/project-thread-tb3tcj`, from `combat/c3-posts` at 958e980.

**Ruled by Magos in this session:** corruption can take an archmage in any realm before you reach them. It spreads outward from fallen realms (`CorruptionSpread.FallenNeighbourCreep`, 0.15 a moon). In a simulation at the normal rate, the rings around the Convergence fall at about moons 7, 15 and 23.

## What changed

- **Campaign and story:** a new year now rebases every saved moon stamp in one place (`YearTurn.cs`). The finale resets correctly. City event outcomes apply. A fight started from the campus returns to where it started (`CampusFightReturn.cs`). Findings STORY-01 to 03, 05 to 07, 10, 14 to 16, 33 to 35, 39, SPEC-STORY-20, ARCH-08.
- **Campus, items, companions:** learned overworld spells can be prepared, provisions can be chosen, the Armory equips every companion, authored companions keep their stances, rubble can be cleared, owned buildings can be placed, and Fenna Boltwright and Harl Denner can be unlocked. Findings CAMPUS-01 to 10, 12 to 14, 16, 20, 25, 30.
- **Strategic map:** STRAT-UI-01 to 09, 11 to 14, 17 and STRAT-SIM-01, 03 to 06, 08 to 14.
- **Expeditions:** EXPED-01, 04 to 07, 11, 13 to 21. Archmage groups now take the ground's strength modifiers. The enemy card shows the group's own strength and the ground's.
- **Negotiation and court:** NEGOT-01 to 11 and 13 to 17. Standing with a primary faction now reads its real 0 to 100 scale (`FactionStanding.cs`).
- **Interface:** UI-05 to 08, 10 to 16 and 47 to 51.
  - A full deck no longer takes your gold. Refusals show on the screen.
  - The window stays on the monitor it was left on. "Borderless fullscreen" is now borderless.
  - One set of upgrade stage names: Base, Inscribed, Refined, Attuned, Transcendent (`CardTierNames.cs`).
  - A greyed button shows its reason under it (`ButtonReason.cs`).
  - "Charter", "practical", "declare", "reading" and "cycle" are gone from instruction text.
  - Every enemy behaviour and tag in the data now has a description. Twelve had none, and the inspect panel showed developer text for them.

## How it was checked

- Compiled: `tools/build-check.sh` ends in exit code 0.
- `tools/verify_content.py`: 0 errors, 0 warnings. Both em dash greps are empty.
- Save round trips: every assertion behind the "Assert Round-Trips" button was run headless and passed, including the one new saved field, `WorldPoi.CacheDrawn`.
- Headless player: smoke 3 of 3 won. Quests 4 of 4 and recruitment 8 of 8 finished their plans. Expedition 2 of 3 and campaign 3 of 4 completed (one of those campaigns lost its timeline). In each of those two suites, one fight hit the 40-round limit (see below). No errors in any run.
- Screens opened on a founded guild and photographed: deck editor, card library, card upgrades, settings, new game, campus. The deck editor's refusals and the library's selection were driven by a script.
- Not played by hand.

## Not done

- STORY-22, STORY-17 and SPEC-STORY-06 wait for finale stages that are not built, or for the missing specs.
- STORY-13 and the other merges of duplicated systems belong to the next round.
- `silenced`, `cursed`, `hexed`, `burning` and `vigil` have a status label but no rule reads them. That is combat work, so their descriptions are unchanged.
- PR 5 (saves) merged first and its conflicts are resolved here. An open outing now also saves the far places marked at the start and the ground the last Auspice marked (`SortieDetail.LureTiles` and `AuspiceTiles`), so both survive closing the game.
- PR 6 (unused code cuts) also merged first. Its cuts are kept, except `CompanionRoster.GetRecruited`, which the armory now uses.

## Fights that cannot end

Expedition case 1 of the headless suite, second fight, `hollow_mire`: the marsh floods the low ground and leaves the party and one Mire Lurker on ground neither side leaves. The Lurker heals every turn and the fight runs to the round limit. On the old code the same case drew different fights and finished, so this is a stalemate the terrain can cause, not a proven regression. Campaign case 3 ended the same way on `wetlands` against rust constructs: one enemy left, nobody moving. Both need a look from the combat side.

## To verify in the game

1. End a year and start the next one. Envoys, promises, contracts and corruption delays keep their remaining moons.
2. Start a campus fight and return: you land in the overlay you left.
3. Learn an overworld spell, prepare it, and use it on an expedition.
4. Finish a parley at a final warning: the counterpart answers.
5. Settings on a second monitor: change each window mode, quit, relaunch.
6. The campus building cards with little gold: the reasons under the buttons fit their cards.
7. Tab through a menu with the keyboard: the focus ring shows.

## Rulings needed

1. Corruption's pace (0.15) and what losing most seats does to the finale. Needs a balance pass.
2. Region tiers now follow distance from home, which moves loot, contracts and difficulty. Keep, or flatten?
3. No archmage group sets its own strength, so all start at 1.0. Should they be stronger?
4. Faction standing thresholds: 10 and 25 points give one and two steps on the outcome table.
5. Where the `convergence_finale` v2 and v3 specs are.
