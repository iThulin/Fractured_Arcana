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

    // ── Equipment lock (2026-12-24) ──────────────────────────────────────

    /// <summary>Why this unit's equipment and belt cannot be changed right now,
    /// or null when they can. Gear is set before a unit leaves and stays with
    /// it: an envoy at court, a prisoner, an overseer, a detachment, and anyone
    /// in a party that is in the field, on the road, at work or returning.
    /// The same line the Forces screen draws for moving people, so a unit whose
    /// party is standing free can be re-equipped. <paramref name="unitId"/> is a
    /// companion id, or "wizard". Read by the equip screens only: grants,
    /// starting weapons and combat use still write the armory directly.</summary>
    public static string LockReason(CycleState cycle, string unitId)
    {
        if (cycle == null || string.IsNullOrEmpty(unitId))
        {
            return null;
        }

        if (unitId == "wizard")
        {
            if (cycle.FieldParties == null)
            {
                return null;
            }
            foreach (FieldParty p in cycle.FieldParties)
            {
                if (p == null || !p.CarriesWizard)
                {
                    continue;
                }
                string away = PartyAway(cycle, p);
                return away == null
                    ? null
                    : $"The wizard is with {p.Name}, which is {away}. Gear is set before a party leaves.";
            }
            return null;
        }

        Whereabout w = CompanionWhereabouts.Resolve(cycle)
            .Find(x => x.Companion != null && x.Companion.Id == unitId);
        if (w == null)
        {
            return null;
        }

        switch (w.Station)
        {
            case Station.Imprisoned:
                return "Held in a gaol. What they carried is held with them.";
            case Station.Envoy:
                return "Away at court. Their gear went with them and stays until they return.";
            case Station.Overseer:
                return "Overseeing a depot. Their gear stays with them until the garrison is stopped.";
            case Station.Detachment:
                return "Posted with a detachment. Their gear stays with them until it is collected.";
            case Station.FieldParty:
            {
                FieldParty party = cycle.FieldParties?.Find(p => p != null && p.Id == w.PieceId);
                string away = PartyAway(cycle, party);
                return away == null
                    ? null
                    : $"{party.Name} is {away}. Gear is set before a party leaves.";
            }
            case Station.Crew:
                return cycle.CastleSortie != null && cycle.CastleSortie.IsLive()
                    ? "The castle is in the field. The crew's gear stays aboard until it is home."
                    : null;
            default:
                return null;
        }
    }

    /// <summary>How a party is away, or null when it is standing free.</summary>
    private static string PartyAway(CycleState cycle, FieldParty party)
    {
        if (party == null || party.X < 0)
        {
            return null;
        }
        if (party.Sortie != null && party.Sortie.IsLive())
        {
            return "in the field";
        }
        if (party.State == FieldPartyState.Travelling)
        {
            return "on the road";
        }
        if (party.State == FieldPartyState.Working)
        {
            return "at work on a posting";
        }
        return WorldClock.PartyBusy(cycle, party) ? "returning" : null;
    }
}
