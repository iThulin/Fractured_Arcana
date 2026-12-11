# Session log 2026-09-29: Training Grounds (slice 5), plus corruption follow-ups

## Corruption follow-ups (after slice 4)

- **Debug button:** Foul Campus Ground could find nothing to foul on a fresh guild, which starts with only its five foundational buildings. It now fouls ordinary buildings first, then foundational ones (up to Blighted).
- **Placeholder blight visuals** (`CampusGridManager.RefreshBlight`, `CampusBlight.Changed`):
  - The tile stain is stronger.
  - The name label turns violet and gains a line naming the level.
  - Everything redraws live on any change to corruption.
  - First marker was a translucent pulsing cone. It flickered against the building box (transparent sorting) and Magos disliked its shape. It was replaced with opaque flat hexagonal rings, one per level, that pulse in colour and turn slowly.
- **Confirmed by Magos:** slices 2-4 compile; all save asserts pass; corruption works in-engine.

## Slice 5: Training Grounds

- **Spec:** `docs/campus_building_upgrades_design_v1.md` §12.
- **Rulings (Magos):**
  - T2 is a stance slot only.
  - Proving Grounds ships with the carried weapon only; finishers come later.
  - Levy Muster ships in full.
- **Commit:** `training_grounds_slice5_2026-09-29.patch`, applied on the device; the combined md5 of the 12 files matched. **Not compiled.** A subagent compile review found no errors. Its fixes were applied before commit:
  - Restored the `hostsSystem` field in the JSON.
  - Corrected the AP text.
  - Re-based the debug weapon override for a carried weapon.
  - Added an overrun message to the Training panel.

### Built

- **`training_grounds.json`:** +1 damage and +4 HP removed; tier text names the AP steps; T3 `doctrines` (`levy_muster`, `proving_grounds`).
- **`TrainingGrounds.cs` (new):** doctrine gates, `MilitiaMoons`, `ManeuversFor` (the Levy Muster Brace drill), `CannotCarryReason`.
- **Loadout and armory:**
  - `UnitLoadout.SecondWeaponInstanceId` (new save field).
  - `ArmoryData.EquipSecondWeapon`, `UnequipSecondWeapon` and `GetSecondWeapon`. `GetUnequipped` and `RemoveItem` honour the carried weapon.
  - `ResolvedLoadout` carried-weapon fields, filled only while Proving Grounds is in force.
- **`CombatManager.WeaponSwap.cs` (new):** the "Change to <weapon>" tray card, 1 AP. It swaps class, attack damage and range; the reverse swap is exact.
- **Tray:** a Levy Muster drill shows Brace with its own header.
- **FieldPostings:** militia fires at or past the doctrine's moons, still once per site.
- **`GuildSaveData.GetBuildingTier`:** reads the functional tier (sited, not overrun).
- **Forces screen:** a CARRIED WEAPON card (Put down), and a Carry button on weapon rows.
- **Side fix:** martials no longer reset to full HP at spawn, so the expedition HP carry now applies to them.
- **`CharterSaveAssert.AssertCarriedWeapon`:** round-trip, legacy default, armory exclusivity, RemoveItem.

### Test list

1. Build and run Assert Round-Trips. Expect "Carried weapon (Proving Grounds): PASS".
2. Build the Training Grounds to T3. The Grand Hall charters show Levy Muster and The Proving Grounds.
3. Charter Proving Grounds and wait out the refit moon. On the Forces screen, pick a Fighter and press Carry on a spare weapon (e.g. a bow). On expedition, the tray shows "Change to Hunter's Bow" at 1 AP. Swap, check the maneuvers and attack change, then swap back.
4. Charter Levy Muster. A martial with twinfang daggers or a maul shows Brace. A garrison's militia offer arrives at moon 2.
5. Expedition: a wounded Fighter now fields at carried HP, not full.

### Open

- Stance finishers (Proving Grounds' second half).
- D9 ranged baseline re-check.
- Loadouts are only built at expedition start.
