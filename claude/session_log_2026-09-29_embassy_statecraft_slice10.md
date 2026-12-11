# Session log 2026-09-29: Embassy statecraft (building slice 10)

Continuing "close the gaps preventing the other building options". Magos confirmed slice 9 works.

## Built (patch `embassy_statecraft_slice10_2026-09-29.patch`, applied on device, md5 match)

- `CouncilState`: `PatronCourtierIds` list with IJsonOnDeserialized migration from `PatronCourtierId`; `IsPatron`, `AddPatron`, `RemovePatron`, `PatronCount`; `CompactBrokered`.
- `Statecraft.cs` (new): Embassy doctrine ids, patron seats, Compact numbers, Concordat courts and advance, seat archmage lookup.
- `CouncilTick`: `broker_compact` mission def, `ExtraRefusal`, `PatronSlots` (1/2/3, +1 Patronage), `PatronSeatsPerCourt`, courtship honours seats, `ResolveCompact` (treaty, Unite within the corruption limit).
- Read sites moved to the list: CouncilScreen (badge, status line, targets), CouncilLedger (major favors), ShadowTick (assassination), FieldPostings (targets).
- Negotiation: one token card per seated patron (List<LeverageToken> through NegotiationState and ParleyDeckBuilder).
- FieldPostings: Concordat soldiers on Hold the Line; option text; stale envoy comment fixed.
- `embassy.json`: doctrines, dead text removed.
- `CouncilSaveAssert`: list, compact, legacy migration.

## Review (subagent)

No compile issues found. Fixed: patron cards capped at the seats in force (a lapsed Patronage keeps the second patron sworn but out of parleys). Logged as design notes: Compact Unite skips sentiment (intended); slot overflow after a lapse.

Tooling note: `scratchpad/bal.py` reads stdin (`python3 bal.py < file`); earlier runs passing the path as an argument printed zeros and checked nothing. Slices 9 and 10 re-checked properly: only pre-existing heuristic mismatches, identical to the pre-change files.

Design doc §17 written. Next: slice 11 (stance finishers), then slice 12 (the Administrator, remote casting, The Hand, Sally Port).
