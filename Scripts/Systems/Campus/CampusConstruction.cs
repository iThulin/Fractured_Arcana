using Godot;
using System.Collections.Generic;

// ============================================================
// CampusConstruction.cs
//
// Purpose:        The build/upgrade purchase core, extracted from
//                 CampusScreen.TryBuildOrUpgrade so the strategic
//                 city view can construct buildings without the
//                 full-screen campus overlay (the Phase-2 "build
//                 in place" gap Magos reported 2026-08-13). One
//                 purchase path: the campus tab and the city
//                 construct card both call this.
// Layer:          System (campus)
// Collaborators:  BuildingDatabase (templates/costs),
//                 GuildSaveData.Buildings (= Ledger.Buildings),
//                 CampusScreen (existing caller),
//                 StrategicView construct card (new caller).
// ============================================================

/// <summary>Stateless purchase logic for building tiers. Placement is a
/// separate concern (CampusGridManager.PlaceBuilding): a building can be
/// purchased unplaced and placed later, or placed then purchased; effects
/// gate on IsFunctional (Tier &gt; 0 &amp;&amp; IsPlaced) either way.</summary>
public static class CampusConstruction
{
    /// <summary>Buildings not yet raised (Tier 0), with their tier-1 data. A ruin is not one of them:
    /// it is rebuilt where it stood, to the tier it had (TryRebuild).
    /// This is the city construct card's list. Includes unaffordable ones (the UI
    /// greys them; hiding them hides the goal).</summary>
    public static List<(BuildingSaveData save, Building template)> Unbuilt(GuildSaveData save)
    {
        var result = new List<(BuildingSaveData, Building)>();
        if (save == null) return result;
        foreach (var b in save.Buildings)
        {
            if (b.Tier > 0 || b.RuinedAtTier > 0) continue;
            var t = BuildingDatabase.GetTemplate(b.Id);
            if (t != null) result.Add((b, t));
        }
        return result;
    }

    /// <summary>Null when tier-up is purchasable right now; else the
    /// player-readable reason (cost, cap, or a missing prerequisite).</summary>
    public static string CannotBuildReason(GuildSaveData save, string buildingId)
    {
        if (save == null) return "No save.";
        var template = BuildingDatabase.GetTemplate(buildingId);
        if (template == null) return "Unknown building.";

        var bs = CampusBuildings.Find(save, buildingId);
        if (bs == null) return "Not in the ledger.";
        if (bs.RuinedAtTier > 0) return "It is a ruin. Rebuild it where it stood.";

        int nextTier = bs.Tier + 1;
        if (nextTier > template.MaxTier) return "Already at its final tier.";
        var tierData = template.Tiers.Find(t => t.Tier == nextTier);
        if (tierData == null) return "No tier data.";

        foreach (var reqId in tierData.RequiredBuildings)
        {
            if (CampusBuildings.BuiltTier(save, reqId) <= 0)
            {
                var reqT = BuildingDatabase.GetTemplate(reqId);
                return $"Requires {reqT?.Name ?? reqId}.";
            }
        }

        string seat = SeatGateReason(save, template, tierData, nextTier);
        if (seat != null)
            return seat;

        if (bs.Tier > 0 && bs.CurrentIntegrity < bs.MaxIntegrity)
            return $"Damaged ({bs.CurrentIntegrity}/{bs.MaxIntegrity}). Repair it first.";

        // A project tier is already paid for in deposits when it can be finished, so what is asked
        // here is whether it is paid, proved and standing (docs/eternal_academy_v1.md section 4).
        var project = CampusProjects.Get(tierData.ProjectId);
        if (project != null)
            return CampusProjects.CannotFinishReason(save, project);

        return CampusFunds.CannotSpendReason(save, tierData.GoldCost, tierData.EffectiveMaterialsCost);
    }

    /// <summary>Purchase the next tier (1 = fresh construction). The exact
    /// logic CampusScreen.TryBuildOrUpgrade carried, verbatim in behavior:
    /// cost + cap + prerequisite gates, integrity refill on a fresh build.
    /// Does NOT touch placement and does NOT refresh any UI. Callers own
    /// both.</summary>
    public static bool TryBuildOrUpgrade(GuildSaveData save, string buildingId)
    {
        if (save == null) return false;
        var template = BuildingDatabase.GetTemplate(buildingId);
        if (template == null) return false;

        var buildingSave = CampusBuildings.Find(save, buildingId);
        if (buildingSave == null) return false;

        int nextTier = buildingSave.Tier + 1;
        if (nextTier > template.MaxTier) return false;
        var tierData = template.Tiers.Find(t => t.Tier == nextTier);
        // One gate, the same one the buttons read (cost, cap, prerequisites,
        // and the school-seat gates).
        if (tierData == null || CannotBuildReason(save, buildingId) != null)
            return false;

        var project = CampusProjects.Get(tierData.ProjectId);
        if (project != null)
            CampusProjects.NoteFinished(save, project);   // its deposits were the price
        else if (!CampusFunds.SpendCapital(save, tierData.GoldCost, tierData.EffectiveMaterialsCost))
            return false;
        if (buildingSave.Tier == 0)
            buildingSave.CurrentIntegrity = buildingSave.MaxIntegrity; // fresh build starts at full HP
        buildingSave.Tier = nextTier;

        // Campus-persistent effects recompute on every purchase (2026-08-13):
        // the city-view upgrade path must apply party-size growth etc.
        // immediately, not on the next campus visit. It is a pure recompute,
        // safe from any caller.
        BuildingEffectApplier.ApplyCampusEffects(save);
        // Quests and Fenna Boltwright's unlock read this. The callers show no quest toasts, so
        // the quest log picks the change up on its next view.
        QuestEvents.RaiseBuilding(buildingId, nextTier);

        SaveManager.Save();
        GD.Print($"[Construction] {buildingSave.Name} tier {nextTier}. " +
                 $"Gold: {save.Gold}, Materials: {save.BuildMaterials}");
        return true;
    }

    // ── Repair (portal strikes, TeleportSigil.cs) ────────────────────────

    /// <summary>Materials per point of missing integrity. A starting value: a
    /// strike's 10 damage costs 30 materials to mend.</summary>
    public const int RepairMaterialsPerPoint = 3;

    /// <summary>Materials to repair this building to full, 0 when it is whole.</summary>
    public static int RepairCost(BuildingSaveData bs)
        => bs == null || bs.Tier <= 0 ? 0
           : System.Math.Max(0, bs.MaxIntegrity - bs.CurrentIntegrity) * RepairMaterialsPerPoint;

    /// <summary>Why this building cannot be repaired now, or null when it can.</summary>
    public static string CannotRepairReason(GuildSaveData save, BuildingSaveData bs)
    {
        if (save == null || bs == null) return "No save.";
        int cost = RepairCost(bs);
        if (cost <= 0) return "Not damaged.";
        if (save.BuildMaterials < cost) return $"Repair needs {cost} materials.";
        return null;
    }

    /// <summary>Mend a damaged building to full integrity for materials.</summary>
    public static bool TryRepair(GuildSaveData save, string buildingId)
    {
        var bs = CampusBuildings.Find(save, buildingId);
        if (CannotRepairReason(save, bs) != null) return false;
        int cost = RepairCost(bs);
        save.BuildMaterials -= cost;
        bs.CurrentIntegrity = bs.MaxIntegrity;
        SaveManager.Save();
        GD.Print($"[Construction] {bs.Name} repaired for {cost} materials.");
        return true;
    }

    // ── Rebuilding a ruin (docs/eternal_academy_v1.md section 6) ─────────

    /// <summary>A ruin costs this share of the materials its tiers cost, within these bounds, and
    /// this much more for each hex past the first.</summary>
    public const float RebuildShare = 0.30f;
    public const int RebuildFloor = 60;
    public const int RebuildCeiling = 120;
    public const int RebuildPerExtraHex = 8;

    /// <summary>Materials still to pay to raise a ruin: its price less what recovery fights have taken
    /// off it.</summary>
    public static int RebuildCost(BuildingSaveData bs)
        => System.Math.Max(0, RebuildPrice(bs) - (bs?.RecoveryPaid ?? 0));

    /// <summary>Materials to raise a destroyed building again at the tier it had, 0 when it is not a
    /// ruin. Its rubble is cleared in the same step.</summary>
    public static int RebuildPrice(BuildingSaveData bs)
    {
        var template = bs == null || bs.RuinedAtTier <= 0 ? null : BuildingDatabase.GetTemplate(bs.Id);
        if (template == null) return 0;
        int spent = 0;
        foreach (var t in template.Tiers)
        {
            if (t.Tier <= bs.RuinedAtTier) spent += t.EffectiveMaterialsCost;
        }
        int share = System.Math.Clamp((int)System.Math.Ceiling(spent * (double)RebuildShare), RebuildFloor, RebuildCeiling);
        return share + System.Math.Max(0, template.Footprint.Count - 1) * RebuildPerExtraHex;
    }

    /// <summary>Why this ruin cannot be rebuilt now, or null when it can. Any materials will do: it is
    /// upkeep of what the guild already earned.</summary>
    public static string CannotRebuildReason(GuildSaveData save, BuildingSaveData bs)
    {
        if (save == null || RebuildPrice(bs) <= 0) return "Not a ruin.";
        int cost = RebuildCost(bs);
        if (save.BuildMaterials < cost) return $"Rebuilding needs {cost} materials. You have {save.BuildMaterials}.";
        return null;
    }

    /// <summary>Raise a ruin again on the ground it stood on, whole, at the tier it had. Corruption in
    /// the ground stays.</summary>
    public static bool TryRebuild(GuildSaveData save, string buildingId)
    {
        var bs = CampusBuildings.Find(save, buildingId);
        if (CannotRebuildReason(save, bs) != null) return false;
        int cost = RebuildCost(bs);
        save.BuildMaterials -= cost;
        CampusBlight.LiftRubble(save, buildingId);
        bs.Tier = bs.RuinedAtTier;
        bs.RuinedAtTier = 0;
        bs.RecoveryPaid = 0;
        bs.CurrentIntegrity = bs.MaxIntegrity;
        bs.IsPlaced = true;
        CampusBlight.Recompute(save);
        BuildingEffectApplier.ApplyCampusEffects(save);
        SaveManager.Save();
        GD.Print($"[Construction] {bs.Name} rebuilt at tier {bs.Tier} for {cost} materials.");
        return true;
    }

    /// <summary>School seats (design §8c): tier 1 needs the school declared (not
    /// facets: DeclarationService deliberately keeps shards off the path to a
    /// school); later tiers need that many facets of the school. Null when clear.</summary>
    private static string SeatGateReason(GuildSaveData save, Building template, BuildingTier tierData, int nextTier)
    {
        if (template == null || !template.IsSchoolSeat)
            return null;
        string school = template.SchoolAffinity;
        if (nextTier == 1 && !DeclarationService.IsDeclared(save, school))
            return $"Unlock the {school} discipline at the Grand Hall first.";
        if (tierData.RequiredFacets > 0)
        {
            int held = Facets.Count(save, school);
            if (held < tierData.RequiredFacets)
                return $"Needs {tierData.RequiredFacets} {school} facets (the guild holds {held}).";
        }
        return null;
    }

    /// <summary>Undo the most recent tier purchase. This is the city construct card's
    /// escape hatch when siting fails AFTER the buy (PlaceBuilding requires
    /// Tier &gt; 0, so purchase must precede placement; a paid-but-unplaceable
    /// building refunds rather than stranding gold). Only steps back one tier
    /// and refunds exactly that tier's costs. <paramref name="allowance"/> is what
    /// CampusFunds.Allowance gave before the purchase, so the refund restores it too.</summary>
    public static void RefundTier(GuildSaveData save, string buildingId, (int gold, int materials) allowance)
    {
        if (save == null) return;
        var template = BuildingDatabase.GetTemplate(buildingId);
        if (template == null) return;

        var bs = CampusBuildings.Find(save, buildingId);
        if (bs == null || bs.Tier <= 0) return;

        var tierData = template.Tiers.Find(t => t.Tier == bs.Tier);
        if (tierData != null)
        {
            save.Gold += tierData.GoldCost;
            save.BuildMaterials += tierData.EffectiveMaterialsCost;
            save.Cycle.FoundingGoldLeft = allowance.gold;
            save.Cycle.FoundingMaterialsLeft = allowance.materials;
        }
        bs.Tier -= 1;
        SaveManager.Save();
        GD.Print($"[Construction] {bs.Name} refunded to tier {bs.Tier}.");
    }
}
