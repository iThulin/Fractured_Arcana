# Encounter Outcome Expansion — Spec v1

**Date:** 2026-07-18 · **Goal:** turn the narrative-encounter system from a ±gold/hp/step vending machine into a story engine that can create *lasting connections*, so authored discovery content actually matters. Specced against the live working tree.

## Integration points (exact, from source)
- **Model:** `Scripts/Data/FeatureBuilders/NarrativeEncounterData.cs` — `EncounterChoice`.
- **Apply site (the one function):** `ExpeditionManager.OnNarrativeCompleted(encounter, choice, terrain)` (~line 1309). This is where all outcomes resolve. Extend here.
- **Choice list / gating:** `NarrativeEncounterPanel.cs` — builds buttons and the outcome summary (`GoldDelta`/`HPDelta`/`StepDelta` at ~215–220). Gating filter goes where choices become buttons.
- **Persistence:** `SaveManager.ActiveSave.CompletedEvents` (serialized `List<string>`) already stores encounter ids AND `SetFlags`. Reuse or promote to a dedicated set.
- **Loader:** `NarrativeEncounterLoader.cs` — add JSON parse for new fields.

## Current state (verified)
| Field | Defined | Applied | Read/Gated |
|---|---|---|---|
| GoldDelta / HPDelta / StepDelta | ✓ | ✓ | n/a |
| SpellReward | ✓ | ✓ (SpellAcquisition.Learn) | n/a |
| SetFlags | ✓ | ✓ (writes to CompletedEvents) | **✗ never read** |
| RequiredFlag / RequiredSchool / RequiredGold | ✓ | n/a | **✗ never enforced** |

## Tranche 1 — Wire the gate (the true unlock; small, do first)
The highest-leverage change. No new reward types yet.

1. **Flag helpers on save state.** Add `bool HasFlag(string)` / `void SetFlag(string)` (thin wrappers over `CompletedEvents`, or a new `HashSet<string> WorldFlags` — recommend the latter, namespaced, so encounter ids and story flags don't collide). Migrate `SetFlags` writes to it.
2. **Enforce gating in `NarrativeEncounterPanel`** when building choice buttons:
   - `RequiredFlag` non-empty and not set → hide (or show disabled with a greyed reason).
   - `RequiredSchool` non-empty and ≠ active wizard/companion school → hide.
   - `RequiredGold` > current gold → disable.
3. **Author 2–3 proof encounters** using a flag set by one and read by another (e.g. "Lost Traveler" sets `helped_traveler`; a later "Sealed Letter" encounter branches on it). This is the first time the map remembers.

**Exit criterion:** an earlier choice visibly changes a later encounter's available options in the same run/campaign.

## Tranche 2 — Reward verbs that create attachment
Add to `EncounterChoice` (all default-empty/0 so existing JSON still loads), apply in `OnNarrativeCompleted`, surface in the panel summary:

- **`ItemReward` (string item id)** → grant to inventory. Hooks `Data/Items` (22 exist).
- **`CompanionUnlock` (string companion id)** → flip `isAvailable`/add to recruitable roster. **This is the fix for "companions exist but can't be found"** — pairs with a new `Companion` value in `PoiKind` so a companion POI can run a recruit encounter. 16 companions already authored and waiting.
- **`ReputationDelta` ({factionId, amount})** → route to `OverworldFactionManager` / `Campaign.GetDisposition`. Makes map choices echo into the strategic layer you already built.
- **`LoreId` (string)** → append to `EternalLedger` / surface in the Records tab (already exists). Cheap, high "world has depth" payoff.

**Exit criterion:** a run can recruit a companion, gain an item, and shift a faction's disposition purely through exploration choices.

## Tranche 3 — Discovery reach (optional, after content exists)
- **`RevealPois` / `RevealRadius`** → an encounter reveals distant map content, making "information is the primary resource" literal (intel as reward).
- Extend gating with `RequiredItem` / `RequiredCompanion` for party-composition-sensitive branches (ties companions to exploration texture).

## Deliberately NOT in this spec
Secondary-landmark fog reveal, the living-map/dynamic-event layer, and bulk content authoring are separate work items (see the gap report). This spec only makes authored outcomes *possible and consequential*; it does not itself author the world.

## Why this order
Tranche 1 costs the least and changes the most: it makes the system causal. Tranche 2 adds the levers that produce attachment (companions, items, faction ties). Tranche 3 is reach. Do not invert — adding reward verbs before the gate wiring gives you a richer vending machine, not a world with memory.
