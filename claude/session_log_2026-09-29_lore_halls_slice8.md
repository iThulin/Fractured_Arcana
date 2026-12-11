# Session log 2026-09-29: Scriptorum and Scrying Chambers (slice 8)

- **Status:** Magos confirmed slices 1-7 build, and asked to continue the building buildout.
- **Undercroft follow-up (before this slice):** how-to-begin hints on the empty sections of the Undercroft panel, and each informant action's tooltip now shows its access and cover requirement (`undercroft_hints_2026-09-29.patch`).
- **Spec:** `docs/campus_building_upgrades_design_v1.md` §15.
- **Rulings:** my own. Refinement is designed against the real upgrade model (see §15a).

**Delivery:** `lore_halls_slice8_2026-09-29.patch`, applied on the device. The combined md5 of all 12 files matched. **Not compiled.**

A subagent compile review found no compile errors. Its findings, all fixed before commit:
- **Stage 4 unreachable (existing bug):** Scriptorum T3 now grants stage 4 on the upgrade screen and when minting.
- **Portent re-armed after every fight (existing bug):** now tracked per sortie.
- **Third Eye on staggered enemies:** a staggered enemy's re-planned intent now honours the permanent reveal.
- **Upgrade screen:** Refine now refreshes the whole screen.
- **Badges:** 6 and 7 points now read "Transcendent".
- **Naming:** the doctrine state is called "perfected", to avoid clashing with the tier name "Refined".
- **JSON:** re-dumped at a 4-space indent.

## Built

- **`LoreHalls.cs` (new):** doctrine gates, `CannotRefineReason`, `TryRefine`.
- **`OwnedCard`:**
  - New `Refined` field.
  - `PointsRemaining` is now 7 or 6 minus points spent.
- **`CycleState`:** new `RefinementsUsed` field.
- **CardMintService:** a minted 4/4 copy carries `Refined`.
- **CardUpgradeScreen:**
  - Perfect button.
  - Points label.
  - Stage 4.
- **Third Eye:**
  - EnemyIntents marks every enemy's intent permanently revealed on expedition.
  - ExpeditionManager arms the portent under Third Eye, once per sortie.
- **PlayerSession:** new `ScryingPortentSpentThisSortie`.
- **JSON:**
  - Scriptorum T3 doctrines: `refinement`; `dissemination` (blocked).
  - Scrying T3 doctrines: `third_eye`; `the_hand` (blocked).
  - Scrying T3: `scryingPortent` removed.
- **Asserts:** `CharterSaveAssert.AssertRefinement`.

## Test list

1. Run Assert Round-Trips. "Refinement fields: PASS" should appear.
2. With Scriptorum T3, upgrade a card: one half can now reach Stage 4 (4/3).
3. Charter Refinement and wait out the refit moon. Press "Perfect this card"; one more point frees 4/4. The button then shows 0 left this timeline.
4. Charter the Third Eye and go on an expedition. Enemy intents show in full from round 1. The first patrol ambush is slipped once per sortie, even after winning a fight in between.

## Open

- The building spec's live doctrines are done. Blocked doctrines wait on their systems.
- The Embassy's dead tier text still needs cleaning.
