# Session log 2026-11-22: tutorial v2 rulings, and T1

Read with `docs/tutorial_v2_outline.md`. Mac checkout, branch `ui/daylight-glass`,
uncommitted over `bc42f2d`. No build run yet.

## Rulings (Magos, 2026-11-22: "defaults", plus one addition)

| # | Ruling |
|---|---|
| TU1 | Keep the Standing Orders story and re-point what it teaches. |
| TU2 | The field's rules are on from the first outing of the interval, with no rival plans, seep or weather until the founding. |
| TU3 | The Register teaches a Know spell (reveal the sites near you). |
| TU4 | The shard arc (Part C) is a short guided errand. |
| TU5 | The opening does not make the player send an envoy or attend a court. |
| TU6 | Build T1 now. T2 to T4 wait until the systems settle. |
| TU7 | **New: a tutorial for the envoy and court system is needed too, later in a player's run.** Add it as Part D: it opens when the court system first matters to the player, not in the opening. Its trigger and steps are not designed yet. |

## A correction to the outline and to `docs/field_p7_removals_plan.md`

Both say the interval plays a castle sortie. It does not. The interval already refuses the
castle's sortie (`Interval.CastleSortieLine`: the party goes out from the castle's camp), so
the interval's outings were already field runs. What they lacked was the field's rules:
about twenty sites in `ExpeditionManager` test `Interval.Walking` and fall back to the old
behaviour. Only First Moon's step still pointed at the castle's Sortie button.

## T1, built (`Claude outputs/tutorial_t1/apply_t1.py`)

In the interval, a field run now:

- opens its province on arrival (`OpenProvinceGround`);
- shows sites as unknown until the party is near (`SiteKnownWorld`);
- uses the rewritten spells (`SpellFieldRules`);
- may leave freely, since nothing hunts before the founding (`CanLeaveFreely`).

Still off in the interval, on purpose: site fill and guard posts (`ProvinceField.Fill`,
`PostGuards`), patrols, posture and seep, raids, the reach surcharge on spells, pay, days.

First Moon: the step "Sortie the castle" reads "Take the field with your party"
(`Data/Quests/first_lunation.json`, same counter `tutorial:sortie`, which a field dive
already ticks). Clicking the Next line picks the field party and says where its verb is
(`StrategicView.Tutorial.GoSortie`). It no longer opens the castle's sortie drawer.

## To watch when it is played (debug: Walk the Interval)

- The interval was designed to show only its errand, with the store Rumored until a camp
  sights it. An open province shows every place in it at once. The chapter may read
  differently, and held places will answer "out of order" more often.
- The bark `strategic.first_sortie` and the note about a sortie's days still speak of the
  castle's sortie. Copy pass.

## What this unblocks

Nothing in the opening asks for the castle's sortie now. Removals Tier C (the Sortie
button, `OnSortiePressed`, the castle run's deploy, `SortieThreats.cs`, the castle row on
the scrying table) can be planned. `Interval.cs` and `FirstLunation.cs` still read
`CycleState.CastleSortie` in four places, which Tier C must handle.
