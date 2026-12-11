# Session log 2026-11-10: rival archmages R2 (plans in the field)

R1 confirmed working by Magos (after one fix: `StanceFor` is on `CouncilQueries`, not
`CouncilTick`). R2 applied to the Mac checkout by `Claude outputs/rivals_r2/apply_r2.py`,
over `923f96c` plus P4, P5, P5a, R1 (uncommitted). Not compiled on Claude's side.

## What changed

- `PatrolToken.PatrolPosture` (Normal, Hunter, Raider, Sentry) and `Posture`. Hunter:
  detection 10, hunt 18 steps. Sentry: detection 6. Others: 8 and 12 as before.
- `OverworldFactionManager.Posture`, pushed to every patrol each tick on a field run. Only a
  Raider is given raid targets now. An idle Sentry reads "Standing guard".
- `ExpeditionManager.FieldPosture`: reads the realm ruling the deploy province and its plan.

| Ruler's plan | Posture | Patrol count |
|---|---|---|
| No realm rules | Raider | as P5a |
| Hunt | Hunter | +1 |
| Gather | Raider | same |
| Fortify | Sentry | same |
| Expand | Normal | -1 |
| None | Normal | same |

- Any other realm whose plan is Expand aimed at this province adds 1 patrol.
- On arrival (not on a return from a fight) one desk note, "Patrols in this province", says
  what the plan means here. The same line prints to the log as `[Field] ...`.

## Known limits

- Posture is read at deploy. A moon turning during an outing does not change it until the
  next deploy.
- An invading realm's extra patrol uses the province's own patrol kind and colour.
- Sentries do not yet stand on the guards' tiles. They stay near where they spawned.
- Seek and Court still do nothing (R3).

## Next (RA4)

The field's P6 (castle as tower and font) and P7 (removals), then R3 and R4.
