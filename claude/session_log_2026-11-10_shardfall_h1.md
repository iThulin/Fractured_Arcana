# Session log 2026-11-10: Shardfall rulings closed, and H1 (the seal and the seep)

Working checkout is now the Windows machine (`D:\Development\Fractured Arcana`), at
`03a64f8 [feat] Shard acquisition framework`, clean and level with origin. That commit holds
rival verbs R3. H1 is applied over it by `Claude outputs/shardfall_h1/apply_h1.py`. Not
compiled on Claude's side.

## Rulings (Magos, 19:37 and 19:45). `docs/shardfall_v1.md` is the record

- The six pinnacles are accepted as drafted. Groves for the Druid are accepted.
- Spread excavation, one-sitting descent. Commune and Sanctioned skip the excavation only.
  A rival's garrison claims the shard for the timeline after a few moons.
- **SH12 ruled:** a grove wards the shard from rivals, never from the guild. (Proposed with
  it, not yet confirmed: digging under a grove puts it to sleep for that timeline.)

## H1

- New `Scripts/Systems/Overworld/Expedition/Shardfall.cs`: `TakenThisTimeline`, `Empty`
  (the ledger holds the shard from an earlier timeline), `Sealed` (another was taken this
  timeline), `Live`, `GateShut`, `SeepOfProvince`, `SeepAt`, `CardLine`. `SeepFightMult` 1.3,
  `SeepPayMult` 1.5.
- The gate (`TryHandleShardZone`) refuses an empty or sealed vault with a plain line.
  Collecting a shard says the others seal.
- The seep, on a field run into the province holding a live vault's gate: patrols take the
  Hunter posture and hunt whatever the court thinks; `DifficultyMultAt` x1.3 on its tiles;
  fights pay x1.5 gold (`EncounterRouter.SavedGoldMult`); stashes pay x1.5; the site card
  shows the scaled pay and says the site is seeped; the arrival note says so first.
- A realm seeks only a live vault (`SeekTarget`).
- The province card says a province is seeped, sealed, empty, or where the shard was taken.

## Known limits

- Before H1 a vault's world state reset each timeline, so a shard already held could be
  taken again. Now it stands empty.
- Seep rewards are gold only. Rewards of the shard's school come with H6.
- The seep is the one province holding the gate. It does not spread to neighbours.
- A stash's card still reads "12 to 24 gold" in a seep.

## Next

H2: the excavation track, its three sources, and the shut gate.
