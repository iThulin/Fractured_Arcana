# Building spec close-out audit (2026-09-29)

Read-only audit of all 17 Data/Buildings JSON files against the code, after slice 12b. Every tier and doctrine claim was traced to the code that reads it. No `blocked` doctrine remains; every §4 doctrine is wired through `Charters.IsActive`. What remains is dead or wrong text and a few tier effects that are wired incompletely.

## Wrong or dead promises (visible to the player)

1. **Dissolution Chamber T3 numbers.** JSON `slotCostReduction` 10/20 and `disenchantSplinterBonus` 5/10 were authored as running totals, but `BuildingEffectApplier` sums every built tier. T3 slotting costs 0 (text says 10) and disenchant pays +15 (text says +10). Verified.
2. **Training Grounds T1 and T2 stance slots.** Slots = tier, and every authored martial but one starts with 2 stances (`availableStanceIds`), so "learn a first stance" and "a second stance slot" unlock nothing until T3. Verified.
3. **Arcane Library T1 "Unlocks the Card Library browser".** The browser opens from the Grand Hall and the pause menu without the Library; the `card_library` flag and `UnlocksCardLibrary` are never read.
4. **Undercroft T1 caps.** T1 gives 2 informants and 1 contract, the same as no Undercroft (`ShadowState` caps).
5. **Blight label.** Every building at blight 2 says "it works in the blight's way", but only Scribe's Tower, Enchanter's Workshop, Crucible, Teleport Sigil and Grand Hall have blighted forms. Foundational buildings have no doctrine either.

## Wired incompletely

6. **Overrun buildings keep working** for Embassy, Undercroft and Courier: `CouncilQueries.BuildingTier`, `NegotiationManager` and `ParleyDeck` read raw tier, not the functional tier (envoy cap, patron slots, petitions and the Compact gate, informant and contract caps, echo delay, opening hand, Connections and Insight cards). Doctrines are fine.
7. **Grand Hall blighted form** (one fewer charter) only blocks new charters; a full hall keeps every charter in force.
8. **Scribe's Tower T2** wand recharge at an anchor happens only when a party arrives there (`FieldMarch.BankHere`), not while it sits there between dives.
9. **Scrying Chambers T2** objective chart does nothing on open explorations (no objective hex).
10. **Teleport Sigil waystones** (allied cities, caches) are reachable by clicking the map but are not in the dispatch rail's list.

## Cosmetic and stale

- Chancery text promises a sweeping card; Elementalist and Chronomancer get their first school card.
- spellglass item text says "at printed values" (the Glasswright casts upgraded halves).
- Teleport refusal text ignores the Sigil's anchors (`FieldMarch`).
- Stale comments: `TeleportSigil.cs` says Sally Port is blocked; `CycleState.MaxFieldParties` says nothing writes it.
- Dead field: `RunBonuses.NegotiationTokenCount/Type`.
- Scrying description mentions charting patrols (nothing does). Scriptorum T2 says "branch" (it is halves). Dissemination text "each may carry more" means points, not slots. Undercroft description implies assassination comes with the tier (it needs the Silent Floor).
- Undocumented effects: Courier T1 instant echoes and parley dossier; Scriptorum's Hall of Records cover for informants.

## Latent

- `DeckManager.InitializeFromSave` (uncalled) would swap an under-floor deck for the starter deck if ever wired; combat hydrates the deck directly.

## Not bugs (known interim seams)

- Broker the Compact and assassination commissions are automated; interactive versions are later.
- Blighted forms for the other buildings, the other school seats and deeds are content work (design §11e, §8d, §2c).
