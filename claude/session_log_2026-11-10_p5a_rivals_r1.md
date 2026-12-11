# Session log 2026-11-10: P5a (more patrols) and rival archmages R1 (plans)

P5 confirmed working by Magos. Both slices below are applied to the Mac checkout over
`923f96c` plus P4, P5 (uncommitted). Not compiled on Claude's side.

## Rulings (Magos, 12:21), `docs/rival_archmages_v1.md` section 6

- RA1: a rival can take a shard. It can always be taken back by a fight at its seat.
- RA2: a rival is knocked out for the timeline only by the fall of its capital, as now.
- RA3: rivals act against provinces the guild holds through fronts, as now. They hunt the
  guild only when the court is Hostile.
- RA4: order of work is R1 and R2, then the field's P6 and P7, then R3 and R4.

## P5a (`Claude outputs/field_p5/apply_p5a.py`)

`OverworldFactionManager.ExtraPatrols`, set to 2 on a field run before `Initialize`. Archmage
land adds 2 to its count. The wilds spawn 3 patrols where they spawned 1, kept 4 tiles apart.

## R1 (`Claude outputs/rivals_r1/apply_r1.py`)

- New `Scripts/Systems/Strategic/KingdomTickSimulation.Plans.cs`: `RivalPlanKind`, `RivalPlan`,
  `ChoosePlans`, `PlanText`, `PlanCardLine`.
- `KingdomState.Plan` (saved, additive).
- `StrategicView` calls `ChoosePlans` right after `KingdomTickSimulation.Tick` at the moon.
- The province card shows "Ruler's plan this moon. ..." for a province a realm rules.
- The chooser takes the first that is true: aggressor in a front (Expand), leading a bid to
  annex (Expand), court Hostile to the guild (Hunt), defender in a front (Fortify), works a
  supply cache (Gather), else none. A plan that turns to Expand or Hunt adds one report line.
- R1 has no effect on play. It names what the tick already does. Seek and Court exist in the
  enum and are not chosen until R3.

## Known limits

- Plans are chosen at the moon, so a save shows none until its next moon turns.
- Hunt is only a label until R2 sends hunters into the field.

## Next

R2: field patrols spawned from the plans of the province's ruler and its neighbours.
