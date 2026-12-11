# Session log 2026-11-11: party loadouts, Shardfall H5 (groves)

Uncommitted on the Windows checkout, with H3 and H4
(`claude/session_log_2026-11-11_shardfall_h3_h4.md`). No build has been run on any of it.

## Party loadouts (debug tool)

Ruled by Magos: snapshots of real runs, not invented decks.

- `Scripts/Dev/PartyLoadouts.cs` (new): `PartyLoadouts.Snapshot(save, name)` and
  `Apply(save, slug)`. A loadout holds `PlayerDeck`, `Armory`, `Companions`, `Grimoire`,
  `SignaturePool` and `MaxPartySize` of a timeline.
- Files: `res://Data/Debug/Loadouts/<name>.json` in the editor (committed, shared by both
  machines), `user://loadouts` in an exported debug build.
- Applied only to a guild of the same school.
- UI: two rows at the top of PROGRESSION in the debug tools (Settings): a name box with
  "Snapshot Party As Loadout", a list with "Apply Loadout".
- Not carried: ledger state (declared schools, Regalia, facets), buildings, gold.

## H5: groves (`Claude outputs/shardfall_h5/apply_h5.py`)

Rulings (Magos, 2026-11-11):

| # | Ruling |
|---|---|
| GR1 | Any school may raise a grove. Groves count toward the Druid's top end whoever raised them. |
| GR2 | Five moons posted on the vault's ground, 4 supplies a moon. |
| GR3 | A calm seep keeps its stronger fights and its better pay. Only the hunting stops. |

Built:

- Posting kind `FieldPostings.Grove`, offered on a live vault's ground with no grove.
- `EternalLedger.GroveKeys`: permanent. `Shardfall.HasGrove`, `GroveAwake`, `GroveCount`,
  `RaiseGrove`. At three groves the flag `druid_groves_complete` is written (H6 reads it).
- An awake grove: the seep does not set the Hunter posture (`ExpeditionManager`), and
  `SeekTarget` skips the vault (no realm can garrison it).
- `Shardfall.Dig` puts an awake grove to sleep (`ShardZone.GroveAsleep`, this timeline
  only), with a report.
- The Survey posting no longer waits on `zone.Discovered` (SH13).

Claude's reading, not ruled: a sleeping grove gives no calm and no ward. A garrison already
on a vault when its grove is raised stays there.

## Next

H6: the rewards audit, G1 to G4, the pinnacles, the seal, ascension, the ending gate, the
Adept in shares, and the Druid's top end from the groves flag.
