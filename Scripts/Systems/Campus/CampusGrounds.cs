using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CampusGrounds.cs
//
// Purpose:        Which halls can be moved, and what corruption lies
//                 under a footprint. Reads only the saved ground and the
//                 saved buildings, so it needs no scene.
//
//                 Halls may stand wall to wall, and none needs a way to
//                 the Gatehouse Yard (ruled 2026-12-30). Landmarks are
//                 kept clear by CampusGridManager's buildable ground.
// Layer:          System (campus)
// Collaborators:  CampusGridManager.MoveBuilding,
//                 StrategicView.CampusMoves.cs (the move card)
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

/// <summary>Moving halls (see the file header). Stateless.</summary>
public static class CampusGrounds
{
    private static readonly Vector2I[] _beside =
    {
        new(1, 0), new(1, -1), new(0, -1), new(-1, 0), new(-1, 1), new(0, 1),
    };

    /// <summary>The six ways out of a hex, in order around it.</summary>
    public static Vector2I Way(int i) => _beside[i];

    /// <summary>Why this hall cannot be moved now, or null.</summary>
    public static string CannotMoveReason(GuildSaveData save, string buildingId)
    {
        var template = BuildingDatabase.GetTemplate(buildingId);
        var b = CampusBuildings.Find(save, buildingId);
        if (template == null || b == null || b.Tier <= 0 || !b.IsPlaced)
        {
            return "It does not stand on the campus.";
        }
        if (template.IsFoundational)
        {
            return "This building cannot be moved.";
        }
        if (b.BlightLevel > 0)
        {
            return "The ground under it is corrupted. Cleanse the land first.";
        }
        if (!string.IsNullOrEmpty(save.Cycle?.PendingPortalStrikeKingdomId))
        {
            return "An attack through the Teleport Sigil is waiting. Settle it first.";
        }
        return PlayerSession.IsOnExpedition ? "Finish the expedition first." : null;
    }

    /// <summary>The worst corruption under this footprint, 0 for clean ground.</summary>
    public static int WorstGround(GuildSaveData save, string buildingId, Vector2I anchor, int rotation)
    {
        var hexes = CampusGridManager.GetFootprintHexes(BuildingDatabase.GetTemplate(buildingId), anchor, rotation);
        return save?.Ledger?.CampusMap?.Tiles?.Where(t => t != null && hexes.Contains(new Vector2I(t.Q, t.R)))
            .Select(t => t.Corruption).DefaultIfEmpty(0).Max() ?? 0;
    }
}
