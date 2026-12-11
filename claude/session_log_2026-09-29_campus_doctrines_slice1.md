# Session log, 2026-09-29: campus doctrines, slice 1

Spec: `docs/campus_building_upgrades_design_v1.md` (rulings §7, §9). Applied uncommitted to the Mac tree (`~/Development/Fractured_Arcana`) on top of the action-audit fixes; patch copy in `Claude outputs/campus_doctrines_slice1_2026-09-29.patch`. 22 files, +1655/-365. **Not compiled** (no .NET reachable from either sandbox).

## Built

- **Schema.** `BuildingTier.Doctrines` (`DoctrineDefinition`: id, name, description, `blocked`), `BuildingTier.CharterSlots`. `CycleState.Charters` (`CharterEntry`: building, doctrine, `ActiveFromLunation`) and `CharterFillsUsed`. Per cycle on purpose: a new timeline starts with none.
- **Charters service** (`Charters.cs`). Slots = Grand Hall `charterSlots` summed (1/2/3). The first Slots fills of a timeline are free and in force at once; any fill past that, or any change of an existing charter, is a refit: 60 materials, in force from the next lunation. Unseat frees the slot but never refunds the fill. `IsActive(save, building, doctrine)` is the one gate every consumer reads. Deviation logged: a refit darkens only the doctrine for a lunation, not the whole building.
- **Grand Hall.** New "Charters" section on the Guild panel (`CharterSection.cs`); campus build list names each building's doctrines before the tier is bought and says which is in force after.
- **Scribe's Tower** (`scribes_tower.json`, `ScribesTower.cs`, `CampusScribePanel.cs`, new tab `CampusPanelId.Scribe = 10`, door key `scribe`, floatable in the city view). Scroll scribing and spellglass sealing moved here from the Armory and Expedition tabs (both keep a one-line pointer). T1 scrolls + Common glass; T2 Uncommon glass and field-party wands recharge at staging anchors and the castle (gates the audit patch's `BankHere` refill); T3 Glasswright (Rares sealable at 180g; glass stores `BoundTopTier/BotTier` from the best owned copy and casts the upgraded half) or Wandwright (rebind a wand to any aimable Common/Uncommon known card, 100g, charges unchanged). No Tower: nothing scribed or sealed; home wand recharge and existing glass unaffected.
- **Enchanter's Workshop.** T3 is now a doctrine: Unbinding Floor (Cleanse, and the blight bonus doubles on cleanse) or Attunement Forge (rebind a staff's Innate card to any card in the deck collection, 120g). Cleanse no longer comes with tier 3 alone.
- **Asserts.** `CharterSaveAssert` (new, on the Guild panel's Assert Round-Trips button); `ArmorySaveAssert` covers the two new `ItemInstance` fields.

## Rulings made in-session

1. Teleport Sigil held out of the slice: `FieldMarch.Teleport` already lets parties step anywhere-to-waystone for free, so the ruled design would duplicate or remove it. Corrected design in spec §10, awaiting a ruling.
2. Changing an existing charter is always a paid refit, even with free fills left.
3. Partial shards are **facets** (Magos).

## Owed

- `dotnet build`; `.uid` files for the five new scripts (the editor makes them).
- Guild panel, Assert Round-Trips: CHARTER and ARMORY sections ALL PASSED.
- In-engine: build the Scribe's Tower, site it, seal a Common; confirm the Armory tab no longer seals. Raise Grand Hall to T1 charters (1 slot): raise the Workshop to T3, charter the Unbinding Floor, cleanse a blighted item (blight bonus 1 → 2). Switch to the Attunement Forge: materials drop by 60, the doctrine shows "holds from the next moon", Cleanse is refused, after passing a moon a staff can be attuned and opens the next fight with the chosen card.
- Existing saves keep the 10,000 placeholder materials; test the economy on a new guild.
