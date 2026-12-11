# Session log 2026-09-30: building cleanup, blighted forms, stance slots

Follows the building close-out audit (2026-09-29).

1. `building_cleanup_2026-09-29.patch` (applied, md5 match): Dissolution T3 per-tier deltas; Library T1 Insight card instead of the browser claim; Undercroft T0 cap 1; overrun Embassy, Undercroft and Courier stop working (CouncilQueries.BuildingTier, NegotiationManager, ParleyDeck read the working tier); Grand Hall over-slot charters go dark (Charters.IsOverSlots, labels); wands recharge where a dive ends at an anchor; text and comment fixes.
2. `blighted_forms_stances_2026-09-30.patch` (applied, md5 match): BlightedForms.cs and twelve forms (design §21a); campus card names each form; stance slots 2 (+1 at Training Grounds T2), T1 retraining, combat cap; OwnedCard.LastUpgradeLunation (year x 100 + moon), asserted.

Review fixes before commit: Tainted Gifts and Loose Lips Exposure survive the same moon's decay; Clouded Water drains only on a real fresh sortie; Courtier price honours Tainted Gifts; Whispering Stacks skips cards already in research; Fevered lock keyed on year; gate label cleared with no card selected; stale stance comment rewritten.

Housekeeping: a `git status` on the device left `.git/index.lock` that could not be deleted without permission; Magos's session granted delete permission and the lock was removed.

Magos's rulings: "your intuition is correct in all of these matters" (stance option A; softer Armory, Gatehouse and Sanctum forms).
