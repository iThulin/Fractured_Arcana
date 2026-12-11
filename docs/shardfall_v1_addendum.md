# Shardfall v1 addendum (2026-11-10 and 11)

Rulings and builds made after `docs/shardfall_v1.md` was written. Read with that doc.

## Rulings by Magos

| # | Ruling |
|---|---|
| SH12 | Settled. A grove wards its shard from rivals, never from the guild. Digging under a grove puts it to sleep for that timeline (the seep hunts again). It wakes the next timeline. |
| SH13 | The six vaults are known from the start of a timeline. Which shard to go for is the timeline's first decision. |
| SH14 | Story: the Register (the animated spell book) has a connection to the shards. The player uses him as a conduit to find the other shards on the map and to use them. The new tutorial introduces this. It explains SH13 in the fiction. |
| SH15 | The excavation is not written on the map. It is a bar on the province card. |

## Built

Committed in `bfe8aae`: H1, H2, the strategic map marks (H2b), the card's excavation bar
and "Show details" fold (H2c), patrol fights in a seep dig 8, the field march rework
(`docs/field_march_v2.md`), the deploy crash, the 292-day lockout.

Uncommitted over `bfe8aae`:

- H2d: a toast on leaving or entering the seep, "Outside the seep" in the left panel, a
  `[Shardfall]` log line for every dig.
- WG1, WG2: weather and seep marks on the field (`docs/field_visual_vocabulary.md`).
- A party on foot pays the weather's health toll once a day, not once a tile.
- **H3, the descent** (`apply_h3.py`). With the excavation at 100 the gate is three fights
  in one outing on carried health: the outer wards (ground strength x1.15), the inner guard
  (x1.35), then the guardian (x1.6, as before). `ShardZone.DescentStage` counts 0 to 2 and
  is set back to 0 when a fresh outing begins. After each won stage a dialog offers "Go
  deeper" or "Hold here". A won descent fight is recognised by where it was fought (the
  gate tile of a dug-out vault), so no new state crosses the scene change.
  Code: `ContinueDescent`, `DescentZoneAt`, `OfferDescent` in `ExpeditionManager.cs`;
  `OuterWardsMult`, `InnerGuardMult`, `DescentStages` in `Shardfall.cs`.

## Not yet seen working

- Any dig inside a seep (two tests were fought outside it by accident).
- H3. Debug key V on a field run moves the party to the vault and digs it out.

## Open

| # | Question |
|---|---|
| SH16 | A patrol that began hunting inside the seep and is beaten outside it: does it dig? Claude's pick: yes. |
| SH17 | Terrain and corruption tolls are per tile and sized for the castle's hull (6 a tile in corrupted tundra on a 29 health party). How hard should they hit a party on foot? |
| SH18 | In a seep everything hunts, so leaving is almost never free. Should a seep ever allow a free exit? |
| SH19 | Holding at the gate between descent fights needs the party to step off and back on to continue. A "Go deeper" button on the gate would be cleaner. |

## Consequences to carry

- `ShardZone.Discovered` no longer gates the map marker. Check what else reads it in H6.
- H4 should also settle what resets when a timeline turns (busy days, day-stamped values).
- Field wording misses: "The castle strides out" and "The castle docks to refuel" on a
  field run.
