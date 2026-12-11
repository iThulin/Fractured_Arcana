# Shardfall H6: rewards audit (2026-11-11)

What a shard gives in the code today, against what `docs/shardfall_v1.md` section 3 says a
seated shard should give (G1 to G4). Read at commit `5d9dc2e`. Nothing here is built.

## What a shard gives today

Everything keys off the permanent flag `fragment_<key>_collected`, written when the shard
is picked up in the sanctum. `<key>_trial_passed` is written when the guardian falls.

| # | Reward | Where | Keep, change or drop |
|---|---|---|---|
| 1 | +20 mastery in the shard's school | `ProgressionSweep.SweepFragments`, `SchoolMasteryService.PointsFragmentClaimed` | Keep |
| 2 | One Legendary (Regalia) of the school | `ProgressionSweep`, `RegaliaService.PickLegendaryForSchool` | Change: G2 says full Regalia |
| 3 | Regalia carry slots: one more per two shards (1, 2, 3, 4 at 0, 2, 4, 6 shards) | `RegaliaService.MaxCarry`, `ShardsPerExtraSlot = 2` | Keep |
| 4 | Two of the school's five facets (gate, sanctum) | `Facets.Sweep` | Keep |
| 5 | A third Anchor at three shards | `TimelineAnchors.ShardsForAnchor = 3` | Drop: the Ossuary pinnacle replaces it |
| 6 | A staging point at the vault's centre for the rest of the timeline | `ExpeditionManager.CollectShard` | Keep |
| 7 | Counts toward companion unlocks, echo seeds, and the `fragments_collected` quest objective | `CompanionUnlocks`, `EchoSeeder`, `QuestTracker` | Keep |
| 8 | Chronicle beats seat the shard in the hall: `fragment_<key>_placed` | `Data/Story/*.json` set it, `HallStage` and `ChronicleScheduler` read it | Keep. This is "seated" |

## What G1 to G4 need that does not exist

| Reward | Finding |
|---|---|
| G1, the top of the school's class features | There is no single "class features" system. The nearest things are school mastery (`FluencyThreshold = 60`) and the school seats: campus buildings with `schoolAffinity`, tiers 2 and 3 gated by facets. Only three seats exist (Crucible of Storms for the Elementalist, Dissolution Chamber for the Arcanist, Enchanter's Workshop), and only the Crucible has `requiredFacets` in its data. Necromancer, Chronomancer, Tinker, Druid and Adept have no seat. |
| G2, full Regalia | Legendaries per school in `Data/Cards`: Elementalist 4, Arcanist 3, Chronomancer 3, Enchanter 3, Necromancer 3, Tinker 3, Druid 2, Adept 0. A shard grants one. |
| G3, a pinnacle building | None of the six exists. Building effects are data-driven per tier (`BuildingDefinition`, `BuildingEffectApplier`), so a pinnacle is a new building file plus one new effect each. Four of the six boons touch systems with a clear hook (card rewards, court standing, Anchors, calendar length). Two need care (building tiers at timeline start, party health and terrain harm). |
| G4, ascension | Nothing exists. `CampaignEscalation` hardens the world per year within a timeline and is the closest hook. |
| The ending gate | The Convergence opens when every archmage seat is resolved. Nothing ties it to six seated shards. |
| The Adept in shares, the Druid from groves | The groves flag `druid_groves_complete` is written (H5). Nothing reads it. The Adept has no Legendaries to share out. |

## "Collected" and "seated"

The spec says a seated shard gives the rewards. Today every reward fires on collected.
Seating is a story beat that sets `_placed`. A shard collected in a timeline that then ends
badly is still collected.

## Proposed stages

| Stage | Work |
|---|---|
| H6a | The trigger (collected or seated) and one place that answers "does the guild have shard X": `Shardfall.Seated`. Drop the three-shard Anchor. |
| H6b | G2: full Regalia on seating. |
| H6c | G3: the six pinnacle buildings and their boons. |
| H6d | G4: the ascension ceiling, the choice at timeline start, the floor, and the rule each level turns on. |
| H6e | G1, with the Adept and the Druid, once it is ruled what "class features" are. |
| H6f | The ending gate. |
