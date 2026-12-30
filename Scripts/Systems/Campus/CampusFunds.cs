using System;

// ============================================================
// CampusFunds.cs
//
// Purpose:        Which money may pay for permanent construction. The
//                 founding grant builds once: a guild's first grant is
//                 good for buildings, and a later timeline's grant is
//                 restricted to everything else, except for what the
//                 first one left unspent. Without it, restarting
//                 timelines would build the campus for nothing.
// Layer:          Systems (static, no Godot types)
// Collaborators:  CycleState.cs (Gold and BuildMaterials call
//                 NoteChange on every change), SaveManager.cs
//                 (RestrictGrant at a new timeline),
//                 CampusConstruction.cs, CampusProjects.cs,
//                 StrategicView (annexation) spend through SpendCapital
// See:            docs/eternal_academy_v1.md section 2
// ============================================================

/// <summary>The founding purse rule (see the file header).</summary>
public static class CampusFunds
{
    /// <summary>A wallet changed. A gain is earned money. A loss is taken from the restricted part
    /// first, and what is left of it uses up the founding allowance.</summary>
    public static void NoteChange(int before, int after, ref int restricted, ref int foundingLeft)
    {
        int lost = before - after;
        if (lost <= 0)
        {
            return;
        }
        int fromRestricted = Math.Min(Math.Max(0, restricted), lost);
        restricted -= fromRestricted;
        foundingLeft = Math.Max(0, foundingLeft - (lost - fromRestricted));
    }

    /// <summary>A new timeline's grant is in <paramref name="fresh"/>'s wallet. Mark how much of it
    /// may build: what the last timeline left of the allowance, and never more than the grant.</summary>
    public static void RestrictGrant(CycleState old, CycleState fresh)
    {
        if (fresh == null)
        {
            return;
        }
        fresh.FoundingGoldLeft = Math.Min(Math.Max(0, old?.FoundingGoldLeft ?? 0), fresh.Gold);
        fresh.FoundingMaterialsLeft = Math.Min(Math.Max(0, old?.FoundingMaterialsLeft ?? 0), fresh.BuildMaterials);
        fresh.RestrictedGold = fresh.Gold - fresh.FoundingGoldLeft;
        fresh.RestrictedMaterials = fresh.BuildMaterials - fresh.FoundingMaterialsLeft;
    }

    /// <summary>What is left of the founding allowance, to give back if a purchase is undone.</summary>
    public static (int gold, int materials) Allowance(GuildSaveData save)
        => (save?.Cycle?.FoundingGoldLeft ?? 0, save?.Cycle?.FoundingMaterialsLeft ?? 0);

    /// <summary>Gold that may pay for buildings, projects and districts.</summary>
    public static int CapitalGold(GuildSaveData save)
        => save?.Cycle == null ? 0 : Math.Max(0, save.Cycle.Gold - save.Cycle.RestrictedGold);

    /// <summary>Materials that may pay for buildings and projects.</summary>
    public static int CapitalMaterials(GuildSaveData save)
        => save?.Cycle == null ? 0 : Math.Max(0, save.Cycle.BuildMaterials - save.Cycle.RestrictedMaterials);

    /// <summary>Why this price cannot be paid out of capital, or null when it can.</summary>
    public static string CannotSpendReason(GuildSaveData save, int gold, int materials)
    {
        if (save?.Cycle == null)
        {
            return "No save.";
        }
        if (save.Gold < gold)
        {
            return $"Needs {gold} gold. You have {save.Gold}.";
        }
        if (save.BuildMaterials < materials)
        {
            return $"Needs {materials} materials. You have {save.BuildMaterials}.";
        }
        if (CapitalGold(save) < gold)
        {
            return $"Needs {gold} gold. Only {CapitalGold(save)} of your {save.Gold} can pay for construction.";
        }
        if (CapitalMaterials(save) < materials)
        {
            return $"Needs {materials} materials. Only {CapitalMaterials(save)} of your {save.BuildMaterials} can pay for construction.";
        }
        return null;
    }

    /// <summary>Pay for something permanent. The restricted part is left alone. False, with nothing
    /// taken, when capital does not cover it.</summary>
    public static bool SpendCapital(GuildSaveData save, int gold, int materials)
    {
        if (gold < 0 || materials < 0 || CannotSpendReason(save, gold, materials) != null)
        {
            return false;
        }
        CycleState c = save.Cycle;
        int keepGold = c.RestrictedGold;
        int keepMaterials = c.RestrictedMaterials;
        // Set aside while the wallet changes, so the loss is counted against the allowance.
        c.RestrictedGold = 0;
        c.RestrictedMaterials = 0;
        c.Gold -= gold;
        c.BuildMaterials -= materials;
        c.RestrictedGold = keepGold;
        c.RestrictedMaterials = keepMaterials;
        return true;
    }

    /// <summary>The wallet line for any screen that sells something permanent.</summary>
    public static string Line(GuildSaveData save)
    {
        if (save?.Cycle == null)
        {
            return "";
        }
        string line = $"You have {save.Gold} gold and {save.BuildMaterials} materials.";
        if (save.Cycle.RestrictedGold > 0 || save.Cycle.RestrictedMaterials > 0)
        {
            line += $" {CapitalGold(save)} gold and {CapitalMaterials(save)} materials can pay for construction."
                  + " The rest is this timeline's founding purse, which pays for everything except construction.";
        }
        return line;
    }
}
