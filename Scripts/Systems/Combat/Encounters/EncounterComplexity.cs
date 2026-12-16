// ============================================================
// EncounterComplexity.cs
// Phase 5 of docs/enemy_combat_integration_v1.md (2026-12-16):
// tactical complexity, counted beside the numerical difficulty.
//
// Four enemies with artillery, protection and displacement between
// them can be a harder fight than four enemies with bigger numbers.
// Complexity is a second number for that: how many separate problems
// a roster puts in front of the player at once.
//
// A unit's cost is "complexity" in its JSON when it authors one.
// Otherwise it is derived from what the unit does:
//
//   4  an elite or a boss
//   3  artillery and channelling casters; ground casters, the gust
//      and the warp channeler; anything that spawns other units
//   2  the brute, a defender that keeps a ward, the lancer, chargers
//   1  everything else (soldiers, archers, turrets, pack hunters,
//      flankers, stalkers)
//
// Budgets by tier, from the plan document. They are a guide for
// authoring and a number for the tools to show. Nothing rejects a
// roster for being over or under.
//
//   Skirmish  3 to 5
//   Battle    5 to 8
//   Ambush    5 to 8
//   Siege     8 to 11
//   Boss      10 to 14
//
// Layer:          Data / encounter authoring
// Collaborators:  UnitRegistry, UnitDefinition.Complexity,
//                 CombatDebugLauncher.Demonstrations.cs
// ============================================================

using System;
using System.Collections.Generic;

public static class EncounterComplexity
{
    /// <summary>One unit's cost: authored, or derived by the rules above.</summary>
    public static int Of(UnitDefinition def)
    {
        if (def == null)
            return 0;
        if (def.Complexity.HasValue)
            return Math.Max(0, def.Complexity.Value);

        string key = (def.BehaviorKey ?? "").ToLowerInvariant();
        if (key == "" || key == "inert" || def.BehaviorTags.Contains("structure"))
            return 0;
        if (def.Role == "elite" || def.Role == "boss")
            return 4;

        bool spawns = false;
        foreach (var ability in def.Abilities)
        {
            string text = ((ability?.Key ?? "") + " " + (ability?.Name ?? "")).ToLowerInvariant();
            if (text.Contains("spawn") || text.Contains("summon") || text.Contains("fabricate"))
                spawns = true;
        }
        if (spawns || key == "ranged_charge" || key == "shove" || key == "warp_channeler"
            || def.IntentCycle.Contains("imbue") || def.BehaviorTags.Contains("indirect")
            || def.MinimumRange > 0 || def.AreaRadius > 0)
            return 3;

        if (key == "melee_target_highest_hp" || key == "lane_charge"
            || def.BehaviorTags.Contains("bulwark") || def.BehaviorTags.Contains("charge"))
            return 2;
        return 1;
    }

    /// <summary>A roster's total, by unit id. Unknown ids count nothing.</summary>
    public static int Total(IEnumerable<string> unitIds)
    {
        int total = 0;
        if (unitIds == null)
            return total;
        foreach (var id in unitIds)
        {
            if (!string.IsNullOrEmpty(id))
                total += Of(UnitRegistry.Get(id));
        }
        return total;
    }

    /// <summary>The guide budget for a tier.</summary>
    public static (int low, int high) Budget(EncounterTier tier) => tier switch
    {
        EncounterTier.Skirmish => (3, 5),
        EncounterTier.Battle   => (5, 8),
        EncounterTier.Ambush   => (5, 8),
        EncounterTier.Siege    => (8, 11),
        _                      => (10, 14),
    };

    /// <summary>"Complexity 7 (Battle 5 to 8)", with "over" or "under" when it is outside.</summary>
    public static string Describe(int total, EncounterTier tier)
    {
        var (low, high) = Budget(tier);
        string where = total < low ? ", under" : total > high ? ", over" : "";
        return $"Complexity {total} ({tier} {low} to {high}{where})";
    }
}
