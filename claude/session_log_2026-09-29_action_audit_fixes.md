# Session log, 2026-09-29: action-audit fixes

Fixes for the defects in `docs/action_reachability_audit_2026-09-29.md`. Base: `main` @ d27c0fa. Delivered as `action_audit_fixes_2026-09-29.patch` (one commit, 19 files, +191/-37). Not pushed.

## Rulings made in-session (Claude, per the delegation norm; overturn freely)

1. **Materials faucets.** Two sources: (a) combat salvage, `EncounterRouter.MaterialReward`, paid wherever `GoldReward` is paid (expedition victory, posting defense, city district, campus trial). Bands: Skirmish 6-10, Battle 14-21, Siege 30-44, Ambush/other 11-18 (about 3/4 of gold). (b) Every guild-held supply cache sends 15 materials a moon, +10 with an overseer (`SupplyCacheSystem.MaterialsYield`, `OverseerMaterialsBonus`). Kingdom caches pay no materials. Holding ground is how the campus grows.
2. **Standard ratio 3:1 → 1:1** (`BuildingDefinition.StandardMaterialsPerGold`). At 3:1 a full campus cost ~26,000 materials against ~15 a fight. Explicit `materialsCost` in JSON is untouched (foundational buildings stay 0).
3. **Founding stock 150** (`SaveManager.FoundingMaterials`, set in `NewGame`, so both new-game paths get it). The 10,000 placeholder in `NewGameScreen` is gone. Existing saves keep what they hold. New cycles still start at 0, as gold does.
4. **Spellglass is crafted only.** `CombatLootTable` and `CityMarketService` filter `IsSpellglass`. Blank glasses already in a save stay dead (no migration).
5. **Wand refill by location.** `ArmoryData.RefillWandCharges(Func<string,bool>)` filters by trinket holder. `FieldMarch.RefillWandsAtHome` (sortie end, each new moon) skips anyone posted to a field party or detachment. `FieldMarch.RefillPartyWands` runs in `BankHere` when a party arrives or teleports to a Staging anchor or the parked castle (CastlePark counts: the bastion is a piece of the campus; the Scribe's Tower can gate this later). Debug lever unchanged (refills everything).
6. **D6 naming.** The three combat "scroll" consumables are now Warding / Barrier / Stoneskin **Tablets**; the combat button and popup read "Satchel"; tray role and messages say tablet. Ids and the `consumeKind: "scroll"` key are unchanged, so no save or JSON migration. Existing item instances keep their cached old name until re-acquired.

## Verification

Static only: patches asserted exactly one match each; brace/paren balance matches HEAD on every touched .cs; JSON parses; no em dashes added; patch reverse-applies cleanly. No `dotnet build` possible in the cloud sandbox (package feeds blocked).

## Owed

- `dotnet build` (hard gate).
- In-engine: win a Battle on an expedition → spoils line shows materials and the campus total rises on extract; hold a cache over a new moon → the frontier report says "+N supplies and +M materials"; new guild shows 150 materials and T1 buildings cost materials equal to gold.
- Wands: fire a wand on a field-party member, end the dive → still spent; march the party to a city or the castle → "N wand(s) recharged"; a wand on the wizard or in the armory refills at the new moon.
- Market/loot: no "Spellglass" on shelves after the next lunation refresh.
- No save-graph structs added, so no new round-trip assertion is required; `MaterialReward` is a runtime router property, not saved.
