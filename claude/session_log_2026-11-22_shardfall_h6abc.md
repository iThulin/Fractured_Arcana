# Session log 2026-11-22: Shardfall H6a to H6c

Mac checkout, branch `ui/daylight-glass`, uncommitted over `81b4f8c`. No build run yet.
Audit: `docs/shardfall_h6_rewards_audit.md`.

## Rulings (Magos, 2026-11-22)

| # | Ruling |
|---|---|
| R1 | Rewards fire when the shard is picked up. Seating it in the hall stays the ceremony. |
| R2 | "The top of the class features" is a new capstone per school that only its shard opens. Seven to design. |
| R3 | Each ascension level is tied to the shard that raised the ceiling. |
| R4 | The final mission needs all six shards and every archmage seat resolved. **See the conflict below before building.** |
| R5 | The Pattern Foundry enlarges the founding purse (its first boon could not work: buildings do not reset between timelines). |

## Built (`Claude outputs/shardfall_h6/apply_h6abc.py`, `Scripts/Data/FeatureBuilders/Pinnacles.cs`)

- **H6a.** The third Anchor no longer comes at three shards. The Ossuary gives it.
- **H6b.** A shard grants every Legendary its school has, not one (`ProgressionSweep`).
- **H6c.** `Pinnacles`: names, boons, `Has(save, key)`. All six boons wired:

| Pinnacle | Shard | Boon | Hook |
|---|---|---|---|
| The Athenaeum Restored | axiom | One more card in every card reward | `CardRewardScreen` |
| The Oathhall | binding | Every court +6 standing (one band) for the timeline | `CourtState.PinnacleStanding`, set in `CycleInitializer` |
| The Ossuary of Names | deathless | One more Anchor | `TimelineAnchors.Max` |
| The Stilled Hour | moment | One more moon | `CalendarState.LunationsPerCycle` on a fresh calendar, in `BeginNewCycle` and `ContinueCampaign` |
| The Pattern Foundry | schema | A new timeline opens with gold and materials x1.5 | `SaveManager.BeginNewCycle`, `Pinnacles.FoundingAmount` |
| The Hearth of Storms | primal | A party on foot: health x1.25, no terrain or weather harm | `ExpeditionManager` |

Taking a shard toasts and posts what its pinnacle gives.

## The conflict in R4 (found 2026-11-22, not built)

`docs/convergence_finale_spec_v1.md` already defines the ending. The Convergence opens in
any timeline once every archmage seat is resolved, it can be won in any timeline, and a
win is committed to one of three paths: Restoration, Harness or Synthesis
(`ConvergenceState`, `LoopRecord.ResolutionPath`). Restoration is the path that uses the
six fragments ("six fragment-activation lines", "the seal-anchor scene"). Only the
placeholder fight (I1) is built. Paths come in I2 and later.

Gating the whole Convergence on six shards would make no timeline winnable before the
sixth shard, which is at least six timelines. Claude's proposal: the Convergence stays
open on seats alone, and the **Restoration path** needs all six shards. Waits on Magos.

## Open

- Pinnacles are not drawn on the campus. They are ledger facts with boons.
- The Hearth does not stop corruption's harm, only terrain and weather.
- A fourth card in the reward screen has not been seen on screen.
- H6d (ascension: draft with Magos), H6e (capstones, Adept shares, Druid from groves),
  H6f (the ending gate, after the conflict is ruled).
