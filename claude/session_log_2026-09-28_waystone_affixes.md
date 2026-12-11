# Session log 2026-09-28: waystone affixes (field party increment 24)

Mirror of increment 24 in docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md.

Ruled by Magos: "read, then temper". A raised waystone reads its site: one affix, or two on corrupted (20+) or Hostile ground. Each affix is a danger paired with a reward.

| Letter | Affix | Danger | Reward |
|---|---|---|---|
| H | Haunted ground | every fight x1.25 | a won fight pays x1.5 splinters |
| W | Warlords' country | every fight x1.25 | a won fight pays x1.5 gold |
| L | Ley-crossed | every fight x1.25 | +2 Essence per fight won |
| F | Fog-bound | 6 fewer rations at the start | the 3 nearest hidden places marked |
| R | Far-flung | supply-line drain x2 | 10 more rations at the start |

Weights come from the site:

- corruption leans Haunted;
- Unfriendly-or-worse ground leans Warlords;
- forest, swamp and marsh lean Fog-bound;
- more than 12 tiles from any other staging point leans Far-flung;
- Ley-crossed is always possible.

The roll is deterministic (world seed, tile, lunation).

Place card:

- Temper [X] (40 materials) strips an affix, and its reward goes with it.
- Deepen (60 materials) reads one more from the site. You don't choose which, and a stone holds at most 3.

The letters appear on the staging point's name and as an atlas label above the beacon.

Expedition:

- `_affixes` is read on every _Ready from the launching stone, for any force.
- `DifficultyMultAt` = `KingdomDifficultyMultAt` x `AffixFightMult`.
- The bounty is added after the router's reward, with its own line on the spoils card.
- Fog-bound and Far-flung apply at a fresh deploy, and a card names the ground.
- Far-flung multiplies both leash branches.

Save: `Waypoint.Affixes` (additive), with a round-trip assert.

Files:

- new: `Scripts/Data/FeatureBuilders/WaystoneAffixes.cs`;
- patched: `FieldExpeditionState.cs`, `ExpeditionAnchors.cs`, `StrategicView.cs` (`ShowPlaceCard`), `WorldAtlas3D.cs` (staging beacons), `ExpeditionManager.cs`, `FieldExpeditionSaveAssert.cs`.

Verification: static only. Balance deltas vs HEAD are unchanged and the em-dash gates are clean. In-engine confirm is owed.
