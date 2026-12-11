# Session log, 2026-09-24: increment 17, the Forces screen

Appended to `docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md` in the repo. Mirrored here.

---

# Increment 17: the Forces screen, and two equipment bugs

Corrected the same day: the muster drawer (increment 16) answered "where is
everyone" but not what was asked, which was a place to see a force's members,
their stats and their equipment. The drawer is retired into a screen; one
screen for one question.

## `ForcesScreen.cs` (new, `Scripts/UI/`)

Full-screen over the strategic map, from the `Forces` chrome button (never
gated), opening on the selected piece. Three columns.

- **Forces:** castle crew (N aboard, state), each party (N / MaxPartySize,
  state) with its detachments indented (posting, or awaiting collection), the
  campus bench, and Elsewhere (at court, overseeing, held). All from
  `CompanionWhereabouts`.
- **Members** of the chosen force: name, station on the crew, class, school,
  trait, injury.
- **The chosen member:** a slowly turning figure in its own `SubViewport`
  world (`CompanionFigure`, so the rig appears here too when it lands), then
  class, school, trait, where they are; loyalty value and tier; arc stage;
  perk name, effect and whether it is active; the base stats the combat
  spawn reads (HP, Mana, Speed for Arcane; HP, Damage, Range, Speed, Armor,
  Actions otherwise); "downed this expedition"; trained stances and the
  signature; cards contributed. Then EQUIPMENT: the three slot cards with
  the item in its rarity colour, its stat summary, and Unequip; below, every
  unequipped item in the armory that fits the class, with Equip or Swap in.
  Then ASSIGN.

**Moves.** To campus, to castle crew, to any party. The rules are the party
picker's: a party is capped at `MaxPartySize`; the crew IS the active party
(`TryAddToParty` / `RemoveFromParty`, so its cap and its mission and overseer
guards hold); a party only trades people while standing free (not in the
field, not on the road, not working, not returning); the crew stays aboard
while the castle is in the field. A detachment member, an envoy, an overseer
and a prisoner cannot be moved from here, and the reason is written where
the buttons would be. Every move ends in `ReconcilePostings`, a save, and a
refresh of the map's figures and roster.

The screen stores nothing. Equipment is `Armory.Loadouts[companionId]`, which
already follows the person into any force; the screen only reads and calls
`Equip` / `Unequip`.

## Two bugs, fixed because the screen would otherwise show equipment that never applied

1. **`ExpeditionManager.BuildEquipmentLoadouts`** fed `ActivePartyCompanionIds`
   to `EquipmentLoadout.BuildForRun`. On a field dive that list is the crew
   back at the fortress, so a field party's equipment was never built for its
   own run. Now `CompanionRoster.RunRosterIds(save)`.
2. **`CombatManager`** applied loadouts with `unitId = "companion_{i}"`, while
   `Armory.Loadouts` and `BuildForRun` key by companion id and the unit carries
   it in `Unit.CompanionId`. The key matched nothing, so no companion has ever
   received an equipment stat bonus in combat. Now the unit's own
   `CompanionId`, and the wizard is the unit with none, wherever it sits in the
   list (on a field run there is no wizard and index 0 is a companion).

   Not touched: `CombatManager.cs` line 2116 already used `CompanionId` for the
   on-attack item path, which is why item abilities worked while stat bonuses
   did not.

## Verification

Balance deltas against HEAD unchanged on `StrategicView.cs`,
`ExpeditionManager.cs`, `CombatManager.cs`; `ForcesScreen.cs` balances.
Em-dash gates clean. Every external checked against its live declaration:
`GuildSaveData.Armory` / `ActivePartyCompanionIds` / `MaxPartySize`,
`ArmoryData.GetEquipped` / `GetUnequipped` / `GetLoadout` / `Equip` / `Unequip`,
`UnitLoadout.GetSlot`, `ItemDatabase.Get`, `ItemDefinition.Stats` /
`IsConsumable` / `Passive`, `Companion.GetLoyaltyTier` / `BaseActionPoints` /
`SignatureStanceId` / `ContributedCardIds` / `ExpeditionHP`,
`CompanionPerks.PerkActive`, `CompanionRoster.TryAddToParty` /
`RemoveFromParty`, `UITheme.RarityColor` / `CampusTitleBarBorder` / `GoldDim`.

**In-engine confirm owed, after the build:** (1) Forces from the map: three
columns, the figure turning, stats matching the dossier. (2) Equip a weapon
on a field member, take the field, fight: the unit's damage carries the
bonus (bug 2). (3) Move a crew member to the party and back: the crew count
on the castle row and the party count agree with the picker. (4) Try to move
someone off a party on the road: the reason shows, no buttons.
