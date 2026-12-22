// ============================================================
// EquipRules.cs
//
// Purpose:        Who may equip what. One rule read by every equip
//                 surface (Forces screen, Armory tab), so the two
//                 cannot disagree. ArmoryData.Equip stays a plain
//                 data write: save asserts and starting-weapon
//                 grants call it directly and must not be refused.
// Layer:          Data
// Collaborators:  ItemDefinition.cs (UnitClass, WeaponClass),
//                 CombatManager.Maneuvers.cs (WeaponClassAllowed,
//                 spec v1 §6 access), ForcesScreen.cs,
//                 CampusArmoryPanel.cs
// ============================================================

public static class EquipRules
{
    /// <summary>The player's wizard has no Companion record; it equips as this class.</summary>
    public const string WizardClass = "Arcane";

    /// <summary>True when a unit of <paramref name="unitClass"/> (a Companion.UnitClass
    /// string: "Arcane", "Fighter", "Ranger" or "None") may equip the item.
    /// Two checks: the item's own class tag (Wizard / Martial / Any), then, for a
    /// classed weapon in a martial's hands, spec v1 §6 access (a Fighter fields no
    /// bow, a Ranger no polearm). Unclassed weapons fit whoever the tag allows.</summary>
    public static bool Fits(string unitClass, ItemDefinition def)
    {
        if (def == null)
        {
            return false;
        }

        bool arcane = unitClass == WizardClass;
        bool martial = unitClass == "Fighter" || unitClass == "Ranger";

        if (def.UnitClass == "Wizard" && !arcane)
        {
            return false;
        }
        if (def.UnitClass == "Martial" && !martial)
        {
            return false;
        }

        WeaponClass weapon = def.WeaponClassValue;
        if (weapon == WeaponClass.None || !martial)
        {
            return true;
        }

        MartialClass martialClass = unitClass == "Fighter" ? MartialClass.Fighter : MartialClass.Ranger;
        return CombatManager.WeaponClassAllowed(martialClass, weapon);
    }
}
