# Session log 2026-11-10: rival archmages R3 (the new verbs)

Tier A and the top bar are committed as `4397684`. R3 is applied over it by
`Claude outputs/rivals_r3/apply_r3.py` plus one follow-up line. Not compiled on Claude's side.

## What a plan now does (`KingdomTickSimulation.Plans.cs`, `ApplyPlanYield`)

At each new moon a realm is paid for the plan it held through the moon just ended, then
chooses its next.

| Plan | Yield |
|---|---|
| Gather | +6 `SupplyStock` (`GatherYield`). In the field, each site one of its patrols takes adds +2 (`RaidYield`, `CreditRaid`). |
| Fortify | One more guard in the province it is holding (`ProvinceField.AddGuard`), up to `MaxGuards + 2`, with a report line. |
| Seek | +34 `KingdomState.SeekProgress` (`SeekStep`). At 100 it garrisons the shard vault in its own land (`ProvinceField.GarrisonVault`): a guard beside the gate, `WorldPoi.VaultKey`, `ShardZone.HeldByKingdomId`. Three moons from nothing. |

Seek is now chosen: after Expand, Hunt and Fortify, before Gather, by any realm with a vault
in its own land whose shard the guild has not taken and that no garrison holds
(`SeekTarget`).

## Departure from ruling RA1

RA1: a rival can take a shard, and it can be taken back by a fight at its seat. Built
instead: the rival garrisons the vault and the shard stays inside. The garrison is a guard
(P4), so the party cannot reach the gate until it is beaten in the field. Beating it clears
the hold (`ReleaseVault`, called from `ExpeditionManager.ConsumeWorldPoi`) and the realm
starts again from 0. Reason: the fragment arcs, trials and `fragment_<key>_collected` flags
are story-critical, and moving a shard off screen would touch all of them. Magos to confirm
or overrule.

## Other

- Sow Discord stops yield as well: the plan is cleared when it is cast.
- The field's desk note has a line for a realm that is seeking.
- A vault garrison's site card says what it is.
- Court is still not chosen and does nothing.

## Known limits

- A garrison fights at an ordinary guard's strength (x1.25).
- The province card does not say a vault is held. The moon's report and the field do.
- `AddGuard` needs a road on a bridge, in high ground or at the border. A province with none
  gets no guard from Fortify.

## Next

The tutorial outline (replaces Tier B), then R4 (temperament), then Tiers C and D.
