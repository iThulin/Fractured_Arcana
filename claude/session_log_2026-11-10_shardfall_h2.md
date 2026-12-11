# Session log 2026-11-10: Shardfall H2 (the excavation)

H1 confirmed built correctly by Magos (uncommitted on the Windows checkout over `03a64f8`).
H2 is applied on top by `Claude outputs/shardfall_h2/apply_h2.py`. Not compiled on Claude's side.

## Ruled (Magos, 19:51)

SH12 in full: a grove wards the shard from rivals, never from the guild. Digging under a
grove puts it to sleep for that timeline (the seep hunts the party again). It wakes the next
timeline and still counts for the Druid.

## H2 (rules S3 and S7 of `docs/shardfall_v1.md`)

- `ShardZone.Excavation`, 0 to 100, per timeline. The gate is shut below 100 with a plain
  line saying how to dig.
- `Shardfall.Dig`, `DigLine`, `DugOut`. Gains: a fight won in the seep 12, a guard beaten 18,
  any other site worked 6, a party posted on the vault 15 a moon (the existing Survey
  posting). Every gain x1.5 while the castle is in reach of the vault.
- The party's gains come through `ExpeditionManager.ConsumeWorldPoi(local, byParty)`. A
  patrol's raid passes `byParty: false` and digs nothing. Each gain shows as a toast.
- Commune and Sanctioned set the excavation to 100 and stop there. They no longer open the
  gate or skip the guardian. The gate must be entered again to fight it.
- The province card and the field's arrival note show the excavation.
- The debug jump to a vault (V) digs it out first, so it still tests the guardian.

## Known limits

- The posted source is the Survey posting, which runs three moons. A dedicated dig posting
  is not built.
- A quiet way in no longer stamps its provenance (communed, sanctioned). The guardian's
  fall stamps as before.
- The descent is still one guardian fight (H3).
- Nothing carries to the next timeline yet (H4), and groves are H5.

## Next

H3: the descent, three fights and the guardian in one outing.
