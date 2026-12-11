# Session log 2026-09-29: campus corruption (slice 4) and the siege leftovers

**Ask (Magos):** finish the items marked not done. The original idea for enemy sieges is that they try to corrupt the guild's land by destroying buildings and channelling spells during the siege. Corrupted land changes how the buildings on it work.

**Spec:** `docs/campus_building_upgrades_design_v1.md` §11 (Claude's rulings from the brief).

**Commit:** `c630c52` on the cloud clone, on top of slices 1-3. Patch: `Claude outputs/campus_corruption_slice4_2026-09-29.patch`, applied on the device (md5 matched on 6 key files). **Not compiled:** no .NET toolchain here. A subagent did a compile and logic review (no compile errors found); its logic findings were fixed before the commit.

## What was built

- **Data:** `CampusTileSaveData.Corruption` (0-3), `RubbleOf`, `PriorGround`; `BuildingSaveData.BlightLevel`; `IsFunctional` now also needs `BlightLevel < 3`; `ItemInstance.Cracked`. `RebuildTilesFromDistricts` carries corruption and rubble across a district unlock.
- **`CampusBlight.cs` (new):** Recompute (worst tile under the footprint, foundational cap 2, re-runs campus effects when a building is overrun or recovers), CorruptBuildingLand, Cleanse (20m + 5s per level, one step), rubble (MarkRubble, Clear at 8m a tile), TickLunation (drain 1 splinter per fouled building; each blighted patch taints one clean neighbour, seeded).
- **Combat (`CombatManager.SiegeBlight.cs`, new):**
  - Portal strike defense only.
  - Foundations spawn beside each stamped building except the Sigil and foundational buildings (`building_foundation.json`). They use the gate door's pattern.
  - The two longest-reach attackers become blight ritualists. They use a channel planner with the "wizard_charging" telegraph, and damage interrupts it.
  - Results go to the static `SiegeBlightReport`, which the strategic return applies via `TeleportSigil.ApplySiegeBlight`.
  - `HexGridManager.BuildingStamps` records the stamps.
- **Blighted forms:**
  - Scribe's Tower: cracked glass (any rarity, half gold, 3 damage to the caster on shatter).
  - Workshop: half-price enchants that seal a drawback.
  - Crucible: the front is picked by the moon and gives 2 charges.
  - Sigil: learning doubles. At T3, Allied and Friendly cities become waystones with no charter.
  - Grand Hall: one fewer charter slot.
  - Every doctrine goes dark while blighted.
  - An overrun Workshop or Tower shows "stopped working" in its panel.
- **A lost strike** fouls the Sigil's ground. Destroyed buildings leave rubble.
- **UI:**
  - Stain on corrupted campus tiles (`UITheme.CampusBlightTint`), and a blight line with a Cleanse button on the building card.
  - Clear rubble on a destroyed building's card.
  - Cleanse button on the city-view strip.
  - Dark-doctrine wording in CharterSection, the seat panel and the card.
- **Leftovers:**
  - Undercroft: T1 sends early word at pattern knowledge 2; T2 slows learning by one.
  - Recall home: a marching party could not reach it, because every order verb refuses a travelling party. **Move party** now offers "Step home through the Sigil", and `CanTeleportTo` allows a party that has not yet left the dock.
  - Stale `CastleDefenseLaunched` and `PostingDefenseLaunched` are cleared on load.
- **Debug:** "Foul Campus Ground" (one step on the first sited, non-foundational building in id order). `CharterSaveAssert.AssertBlightFields` covers the round-trips, the legacy defaults, the overrun IsFunctional rule and the relayout carry-over.

## Review fixes applied before commit

- The razed-then-fouled order misreported destroyed buildings. Rituals and razes are now summed per building, and ground where a destroyed building stood reports on its own.
- An overrun Workshop kept enchanting. It is now blocked in `TryEnchant` and the panel.
- Cleansing a foundational building on ground at level 3 charged without a visible change. The ground is now clamped to the cap first.
- The cracked-glass log claimed 3 damage through armour. It now logs the real HP loss.
- An overrun Sigil made the guild immune to strikes. Learning and strikes now use `SitedTier`, the tier of a built and placed Sigil whether it works or not.
- An unsited building's default Q/R could have been read as a footprint. That is now guarded.

## Test list

1. Build slices 2, 3 and 4 in Godot. Run "Assert Round-Trips": all sections, including "Campus blight fields", should PASS.
2. Press "Foul Campus Ground" once. The building card shows "Tainted ground", and the campus tiles are stained. Pass a moon: 1 splinter is drained.
3. Press it again to reach Blighted. The doctrine reads dark in the Grand Hall charters and on the card.
   - For the Scribe's Tower: Rares are listed at half price and sealed as "Cracked Spellglass". Shattering one in combat cuts the caster.
4. Press it again to reach Overrun. The building's panel says it has stopped working. Party-size or other campus effects drop if it was that kind of building. Cleanse lowers it one step.
5. With a sited Sigil, use "Force Portal Strike" and fight. The log reports foundations. Two enemies begin blight rituals, and hitting one breaks the ritual. Razing a foundation logs it. The desk report lists fouled ground afterwards, win or lose.
6. Lose a strike that destroys a building. Its footprint is rubble, placement there is refused, and "Clear rubble" restores the ground.
7. Build the Undercroft to T1 with a Hostile kingdom: the desk gets a "studied" note at knowledge 2.
8. Build the Sigil to T2 and march a party. Press Move party and the step-home dialog appears. The party lands at the dock.
9. Quit mid castle defense, reload: the castle assault is offered again.

## Open

- Blighted forms for the remaining buildings.
- Blight as an asset (Unbinding Floor).
- A dedicated ritualist roster.
- Tuning: all numbers are starting values.
