# Session log 2026-09-29: signature slots and Dissemination (building slice 9)

Request (Magos): close the gaps blocking the remaining building doctrines. Rulings: wizard absent from dives, but built last with remote casting; signature cards ADDED to a companion's starter deck; Broker the Compact automated now; one finisher per signature stance.

Plan: slice 9 signature slots + Dissemination; slice 10 patron list, Patronage, automated Broker the Compact, Concordat; slice 11 stance finishers (Proving Grounds' second half); slice 12 the Administrator (wizard absent from dives), remote casting, The Hand, Sally Port.

## Built (patch `signature_slots_slice9_2026-09-29.patch`, applied on device, md5 match)

- `SignatureService.cs` (new): grant, revoke, candidates (real collection, no Regalia), per-fight idle check (unowned or over budget stays home), `BuildCards` (printed, or best owned tiers under Dissemination), budget +3 under Dissemination.
- `ForcesScreen`: SIGNATURE SPELLS section for arcane companions (slots, points, Revoke, pick + Grant with the refusal reason as tooltip).
- `CombatManager.InitializeUnitDecks`: granted cards appended to the companion starter deck.
- `scriptorum.json`: Dissemination unblocked, texts rewritten.
- `LoreHalls.cs` and `SignaturePool.cs` headers updated (pool tiers reserved, unused).
- `CharterSaveAssert.AssertSignatureGrants`.

## Review (subagent) and fixes

- Grants were only checked at grant time: now re-checked each fight.
- Regalia were grantable: excluded.
- Debug deck leaked into candidates: reads `RealCards`.
- Services double-saved: now MarkDirty, the UI saves.
- Deferred to slice 12: the first arcane unit (not the wizard specifically) gets the player deck.

Design doc §16 written. Not yet compiled by Magos.
