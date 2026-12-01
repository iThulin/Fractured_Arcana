# Negotiation promises v1

*2026-12-01. Phase 1 and phase 2 of the political audit. Built on branch `combat/c3-posts`, uncommitted, not yet compiled.*

A promise is a clause that binds the guild after the table closes. It is signed like any other clause, then held for a number of moons, and it ends one of two ways: kept or broken. It replaces clauses whose story described a commitment while their data only moved gold.

## 1. What was wrong

- `no_dealings` in `amber_downs_commander.json` read "you will not treat with the Verrick charter factors" and cost 35 gold. Nothing stopped the guild from dealing with them.
- `ClauseKind.Obligation` and `ClauseKind.Favor` existed, and `CouncilLedger.TickObligationDecay` was live, but nothing ever put a guild-owed entry on the ledger.

## 2. The rule

A clause with `promiseKind` set is a promise. Two kinds ship:

| Kind | Clause fields | While it runs | When its moon comes |
| --- | --- | --- | --- |
| `exclusivity` | `promiseTarget` (a `factionId`), `promiseTargetName`, `promiseMoons` | A signed deal at any table of that faction breaks it | Kept |
| `delivery` | `promiseSupplies`, `promiseMoons` | Nothing | The supplies leave the stores and it is kept. If the stores are short, it is broken |

`promiseMoons` of 0 means 3.

**Who holds it.** The court of the kingdom the table stands in, through the court's voice at the table: the most influential courtier of the counterpart's archetype. A court with no such courtier holds the promise itself.

**Kept.** The holder gains 1 Regard. The moon's report says so.

**Broken.** The holder loses 2 Regard at once, and a minor `promise_broken` deed travels to the court, where it lands on the Chancellor or the Steward for 1 more.

**Where it is offered.** Only at a table with a court behind it. On ground with no court, and at debug tables, promise clauses come off the table before it opens.

**What the player is told.**
- The slip and the receipt read `promise: no deals with the Verrick charter factors for 3 moons`.
- On signing, the log states who holds it and what breaking and keeping are worth.
- A table that a live promise forbids opens with a warning line that names the promise and its cost.
- The Ledger screen lists each promise with who holds it and how long it has left.

## 3. Where it lives

No new save class. A promise is a `Favor` with `OwedToGuild = false` and five new fields (`PromiseKind`, `PromiseTarget`, `PromiseTargetName`, `PromiseAmount`, `PromiseEndsLunation`). Old saves load unchanged. `CouncilSaveAssert.AssertFavorPromise` covers the round trip.

| File | Change |
| --- | --- |
| `CouncilState.cs` | The five fields on `Favor` |
| `CouncilLedger.cs` | `MintPromise`, `ExclusivityAgainst`, `BreakPromise`, `TickPromises`, wording helpers. Promises are skipped by obligation decay |
| `CouncilEcho.cs` | The `promise_broken` deed, its routing and its description |
| `CouncilTick.cs` | `TickPromises` runs with obligation decay |
| `NpcArchetype.cs` | Promise fields on `Clause` |
| `NegotiationManager.cs` | Strip, warn, mint, break, slip text |
| `LedgerPanel.cs`, `ExpeditionManager.cs` | A promise shows as a promise and cannot be called in |

## 4. Settlement fixes shipped with it (phase 1)

1. **Attend Court** passes over courtiers already at Regard +3. If everyone receptive is at +3, the report says nothing changed.
2. **Gold costs are real.** Gold owed at a table is paid from the outing's takings, then the treasury. A gold-cost clause the two cannot cover together comes off the table, with the clause it rides on.
3. **A hard bargain no longer warms the court.** Regard at the table follows the deal's reputation only. The 4-star bonus is gone.
4. **The court's voice** is the most influential courtier of the archetype, not the first in list order.

## 5. Content changed

`amber_downs_commander.json` only:
- `no_dealings`: now an exclusivity promise against `cogwork_charter` for 3 moons. The 35 gold cost is gone.
- `provisions`: now a delivery promise, 12 supplies in 2 moons, in place of 12 supplies on the spot.

## 6. Known limits

- Gold affordability is tested clause by clause. Two gold costs that are each affordable can still be signed together for more than the guild has, and the shortfall is forgiven at zero. Supplies behave the same way today.
- An exclusivity promise only matters if the player can reach a table of the named faction. `cogwork_charter` tables are in Cogwork Reach.
- The opening goodwill carried from the last table still reads stars (`lastThisCycle.Stars >= 4`). It has the same flaw fix 3 removed from Regard.
- Mutual defense is not built. It needs the warfront and posting hooks and belongs with the kingdom diplomacy phase.
- Their-side privileges that last (safe passage for three moons, trade rights) are not built.

## 7. Test steps

1. Build. Run the council save assertions and look for `Favor (+promise fields): PASS`.
2. At the Levy Captain's table on kingdom ground, sign `exclusivity clause`. The log names who holds it. The Ledger screen shows it with 3 moons left.
3. Sign a deal with Factor Verrick inside those 3 moons. Her table opens with the warning. On signing, the holder loses 2 Regard and the promise leaves the ledger. Next moon the report shows the deed landing.
4. Repeat without visiting Verrick. After 3 moons the report says the promise was kept and the holder gains 1.
5. Sign `provisions` with fewer than 12 supplies in the stores two moons later: broken. With 12 or more: the stores drop by 12 and it is kept.
6. With no takings and an empty treasury, open a table that carries a gold cost. The clause is absent.
7. Send Attend Court to a court whose most influential courtier is at +3. The next courtier gains the Regard.

## 8. Rulings needed

- **PR1.** Broken costs 2 Regard plus a minor deed, kept earns 1. Default taken.
- **PR2.** A delivery pays itself on its moon with no reminder the moon before. Default taken. A reminder line is cheap to add.
- **PR3.** Convert the remaining commitment clauses across the other encounter files (for example `exclusive` in `generic_merchant.json`, `look_away`), or leave them until this one has been played. Default: wait.
- **PR4.** Next phase from the audit: the Compact as a played table (needs R-C6a to R-C6d), or courtier agendas.
