# Session log 2026-11-10: the field, P5 (patrols with intents)

Spec: `docs/province_field_v1.md`, rule F9. P4 confirmed working by Magos. P5 applied to the
Mac checkout by `Claude outputs/field_p5/apply_p5.py`, over `923f96c` plus P4 (uncommitted).
Not compiled on Claude's side.

Noted by Magos: the pale dots on the province edge are hard to see. Acceptable for now. He
plans one large visual pass on the whole field after the systems work, as its own task.

## What changed

- `PatrolToken`: `PatrolIntent` (Patrolling, Hunting, Raiding, GoingHome, Recovering, Held),
  `Intent`, `IntentTarget`, set every tick. Under `FieldRules`:
  - a hunt lasts `HuntStamina` 12 steps, then the patrol ignores the party for `GiveUpRest` 6;
  - an idle patrol with a `RaidTarget` walks to it and takes it after `RaidTicks` 2 ticks on
    the tile. It gives the target up if it cannot get closer for 4 ticks.
- `OverworldFactionManager`: `FieldRules`, `RaidTargetPicker`, event `PatrolRaidedSite`,
  `GetPatrolIntents()` with the plain words (Hunting you, Raiding a site, Going home,
  Regrouping, Held, On patrol).
- `ExpeditionManager`: `PickRaidTarget` (nearest stash, shrine or refuge within 10, in view,
  not held by a guard, not under the party), `OnPatrolRaidedSite` (the site is consumed, with
  a notice). Field runs only, never in the interval. Castle runs play as before.
- `ExpeditionWindow3D.SetIntents`: a dotted line from each patrol to its target and the word
  over the patrol. Red when it hunts the party.

## Known limits

- Intents do not come from the strategic layer yet (fronts, Hostile courts, the Keeper).
- Patrols do not fight guards or each other, and do not take fights or story sites.
- Speed is still one tile per party step. Tiles per day is not built.
- Patrol count is unchanged: the region's archmage patrols, or one wilds patrol.
- A raid target is not kept across a fight. It is picked again on return.

## Next

P6: the castle as tower and font.
