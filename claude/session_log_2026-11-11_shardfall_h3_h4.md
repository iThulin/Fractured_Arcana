# Session log 2026-11-11: Shardfall H3 and H4

Uncommitted over `bfe8aae` on the Windows checkout. No build has been run on any of it.
H3 is described in `docs/shardfall_v1_addendum.md`. The authored fights that will fill the
H3 frame are outlined in `docs/shard_descents_v1.md` (not to be built yet).

## H4 (`Claude outputs/shardfall_h4/apply_h4.py`)

| Rule | Built |
|---|---|
| S5, the clock | `ShardZone.HeldMoons` rises each new moon a garrison stands on a live vault (`KingdomTickSimulation.TickVaultClaims`, called at the top of `ChoosePlans`). A report each moon says how many moons are left. |
| S5, the claim | At `Shardfall.ClaimMoons = 3` the realm claims: `ShardZone.ClaimedByKingdomId` is set, `Shardfall.Sealed` is true for it, the gate and the province card say so. The world is new each timeline, so the shard is back in the next. |
| S5, beating it | `ReleaseVault` clears `HeldMoons`. A new garrison starts its clock at 0. |
| S6, what carries | `Shardfall.StoreCarry` in `SaveManager.BeginNewCycle` writes the best excavation's key and half its value to `EternalLedger.CarriedDigKey` and `CarriedDig`, unless the guild took a shard. `Shardfall.ApplyCarry` in `CycleInitializer.EnsureCycleWorld` gives the new world's vault that head start. |
| The year's turn | `SaveManager.ContinueCampaign` clears `CastleBusyUntilDay` and every party's `BusyUntilDay` when the calendar restarts. The two-moon safety net in `WorldClock` stays. |

## Claude's call, not ruled

`Shardfall.MaxRivalVaults = 2`: realms hold or have claimed at most two vaults at once. In
the 2026-11-10 log all six realms garrisoned all six vaults in the same moon. With a
three-moon claim that would seal every vault by about moon 8 of every timeline.

## Not done in H4

- Other day-stamped values across a year's turn (a lead's "heard on day") are not audited.
- The province card says "a rival realm" on a claimed vault, not the realm's name.
- The strategic map marker for a claimed vault is the same grey as a sealed one.

## Next

H5 (groves), H6 (rewards audit, pinnacles, ascension, the ending gate). Then the tutorial
outline with the Register as the conduit to the shards.
