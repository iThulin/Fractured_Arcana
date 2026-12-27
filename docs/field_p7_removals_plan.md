# The field, P7: what to remove, and in what order (proposed 2026-11-10)

Status: done. Tiers A to D are out of the code as of 2026-12-27 (see
`claude/session_log_2026-12-27_cuts_round_2.md`). The text below is the plan as proposed.

Stage P7 of `docs/province_field_v1.md`. Read from
the code at `0c02f47` plus C1 and C2.

## Finding

The removals cannot be done in one cut. Three things still stand on the old exploration:

1. **The opening.** First Moon has a step "Sortie the castle" (`Data/Quests/first_lunation.json`,
   counter `tutorial:sortie`), routed by `StrategicView.Tutorial.GoSortie` to
   `OnSortiePressed`. `Interval.cs` and `FirstLunation.cs` read `CycleState.CastleSortie`.
   Every field stage since P2 skips its new rules while the interval walks, so the opening
   still plays the old game: creeping fog, tile steps, no site fill.
2. **`ExpeditionRunKind.Castle` is not only a sortie.** It is also the resting value that
   means "the home party" for fights off the expedition map (prologue, portal strike, the
   return to the strategic map). The enum value stays.
3. **The scrying table** switches the view between the castle's sortie and a party's.

Size: `ExpeditionManager.cs` is 10,275 lines. `_fieldRun` is tested 70 times, Hull is named
94 times, fuel (`MaxFuel`, `StepsRemaining`) about 100, road-follow 38.

## Order

| Tier | What goes | Blocked by | Risk |
|---|---|---|---|
| A | The 2D toggle on a field run. The road-follow and road-pick controls on a field run. The castle's language in the field's left panel (fuel, Hull, scry, supply range) and the castle's fuel in "Elsewhere". The dead `DebugResolveFromCamp` checkbox. | Nothing | Low |
| B | The opening re-pointed: "Sortie the castle" becomes "Take the field", and the interval plays by the field's rules (open province, sites, days). | A ruling on what the opening should teach now | Medium |
| C | The castle's sortie: the Sortie button, `OnSortiePressed`, the castle run's deploy, `SortieThreats.cs`, the castle row on the scrying table. | B | Medium |
| D | Inside `ExpeditionManager`: the castle-run branches (Hull, crew, fuel, weather on the hull), the creeping fog, the single-step prompts, sighting halts, `DebugClassicExploration`, the 2D view itself, the old spell effects kept for castle runs. | C | High: a large cut in one file, uncompiled |

Tier D is where the line count drops. It should be done in several builds, one concern at a
time, each confirmed before the next.

## Not removed

- The castle's march, camp, maneuvers, reach and influence. That is the castle's job now.
- `ExpeditionRunKind.Castle` as the home-party value.
- The 2D hex grid under the 3D window. It is the pathing layer.

## Rulings needed

| # | Question | Default |
|---|---|---|
| PR1 | Start with Tier A now? | Yes |
| PR2 | The opening: re-point its castle sortie step to taking the field, with the field's rules on from the first outing? | Yes. One outing in the home province, sites unknown, no guards and no patrols until the founding |
| PR3 | Do R3 (the new rival verbs) before Tier D, since D is long and changes nothing the player sees? | Yes |
