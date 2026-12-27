using System;
using System.Collections.Generic;

// ============================================================
// ItemText.cs
//
// Purpose:        The one plain-words summary of what an item does:
//                 stats, passive, and for wands, staffs and spellglass
//                 the spell they cast. The Armory and the Forces screen
//                 both print it, so neither can fall back to a raw key.
// Layer:          Data (pure string building, no nodes)
// Collaborators:  ItemDefinition.cs, CampusArmoryPanel.cs,
//                 ForcesScreen.cs
// See:            docs/voice_and_terms_v1.md (instruction text)
// ============================================================

/// <summary>Plain-words item summaries for every screen that lists gear.</summary>
public static class ItemText
{
    /// <summary>Stats, passive and active on one line, or "No bonuses".</summary>
    public static string Summary(ItemDefinition def)
    {
        if (def == null)
        {
            return "";
        }
        var parts = new List<string>();
        var s = def.Stats;
        if (s != null)
        {
            AddStat(parts, s.MaxHP, "HP");
            AddStat(parts, s.MaxMana, "Mana");
            AddStat(parts, s.Armor, "Armor");
            AddStat(parts, s.BaseSpeed, Math.Abs(s.BaseSpeed) == 1 ? "tile per move" : "tiles per move");
            AddStat(parts, s.AttackDamage, "attack damage");
            AddStat(parts, s.AttackRange, "attack range");
            AddStat(parts, s.SpellDamage, "spell damage");
        }
        if (!string.IsNullOrEmpty(def.Passive) && def.Passive != "None")
        {
            parts.Add(Passive(def.Passive, def.PassiveValue, def.PassiveParam));
        }
        string active = Active(def);
        if (active != "")
        {
            parts.Add(active);
        }
        return parts.Count == 0 ? "No bonuses" : string.Join("  ·  ", parts);
    }

    private static void AddStat(List<string> parts, int value, string name)
    {
        if (value != 0)
        {
            parts.Add(value > 0 ? $"+{value} {name}" : $"{value} {name}");
        }
    }

    /// <summary>What a passive does. An unknown key is spelled out as words, never
    /// printed raw.</summary>
    private static string Passive(string key, int value, string param)
    {
        string school = string.IsNullOrEmpty(param) ? "All" : param;
        return key switch
        {
            "SchoolSpellDamage" => $"{school} spells deal +{value} damage",
            "SchoolSpellCostReduction" => $"{school} spells cost {value} less mana",
            "FirstCardCostReduction" => $"First card each turn costs {value} less mana",
            "RestoreManaOnTurnStart" => $"Restore {value} mana at the start of your turn",
            "StartCombatWithShield" => $"Start each fight with {value} shield",
            "shield_self" => $"Start each fight with {value} shield",
            "BonusDamageAboveHalfHP" => $"+{value} attack damage above half HP",
            "DamageReductionPerHit" => $"Take {value} less damage per hit",
            "apply_bleed" => "Attacks apply bleed",
            "retaliate" => $"Attackers take {value} damage when they strike you",
            "regen_aura" => $"Allies within 1 tile recover {value} HP each turn",
            "corruption_ward" => $"Corrupted ground deals {value} less damage per step",
            "hazard_ward" => $"Hazardous ground deals {value} less damage per step (at least 1)",
            "pathfinder" => $"{param} costs {value} less movement on expeditions (at least 1)",
            "court_standing" => "Envoys: gifts, intelligence and rumors succeed more often",
            "court_introduction" => $"Envoys: the first visit to a court wins {1 + value} Regard",
            _ => key.Replace('_', ' '),
        };
    }

    private static string Active(ItemDefinition def)
    {
        if (string.IsNullOrEmpty(def.BoundCardId))
        {
            return "";
        }
        string spell = CardDatabase.GetByName(def.BoundCardId)?.Prebuilt?.CardName ?? "a spell";
        if (def.IsWand)
        {
            return $"Casts {spell}, {def.MaxCharges} charges per expedition";
        }
        return def.IsStaff ? $"Adds {spell} to your deck" : "";
    }
}
