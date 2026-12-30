using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CampusGrounds.cs
//
// Purpose:        The rules of where a hall may stand: which can be
//                 moved, and that no hall is put where it closes the
//                 way to another. Reads only the saved ground and the
//                 saved buildings, so it needs no scene.
//
//                 The way in is the Gatehouse Yard. A hall or landmark
//                 is reached when a walkable hex beside it (or its own,
//                 for a landmark) can be walked to from there. One that
//                 was cut off already does not stop anything.
// Layer:          System (campus)
// Collaborators:  CampusGridManager.PlacementRefusal (every placement),
//                 StrategicView.CampusMoves.cs (the move card)
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

/// <summary>Moving halls and keeping the way to them open (see the file header). Stateless.</summary>
public static class CampusGrounds
{
    public const string GateId = "gatehouse_yard";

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

    /// <summary>What this placement would cut off from the Gatehouse Yard: the hall itself, another hall or
    /// a landmark. Null when the way stays open, or when there is no yard to measure from.</summary>
    public static string CutsOff(CampusMapSaveData map, List<BuildingSaveData> buildings, string buildingId, List<Vector2I> hexes)
    {
        if (map?.Tiles == null || buildings == null)
        {
            return null;
        }
        var ground = new HashSet<Vector2I>(map.Tiles.Where(t => t != null && t.Ground != "Pond").Select(t => new Vector2I(t.Q, t.R)));
        var standing = new Dictionary<string, List<Vector2I>>();
        foreach (var b in buildings)
        {
            if (b != null && b.IsPlaced && b.Tier > 0)
            {
                standing[b.Id] = CampusGridManager.GetFootprintHexes(BuildingDatabase.GetTemplate(b.Id), new Vector2I(b.Q, b.R), b.Rotation);
            }
        }
        if (!standing.ContainsKey(GateId))
        {
            return null;
        }
        var before = Walk(ground, standing);
        standing[buildingId] = hexes;
        var after = Walk(ground, standing);

        if (!hexes.Exists(h => Beside(h, after)))
        {
            return BuildingDatabase.GetTemplate(buildingId)?.Name ?? "This building";
        }
        foreach (var (id, footprint) in standing)
        {
            if (id != buildingId && id != GateId && footprint.Exists(h => Beside(h, before)) && !footprint.Exists(h => Beside(h, after)))
            {
                return BuildingDatabase.GetTemplate(id)?.Name ?? id;
            }
        }
        foreach (var lm in CampusLandmarkRegistry.All)
        {
            var at = new Vector2I(lm.Q, lm.R);
            if (before.Contains(at) && !after.Contains(at))
            {
                return lm.DisplayName;
            }
        }
        return null;
    }

    /// <summary>The worst corruption under this footprint, 0 for clean ground.</summary>
    public static int WorstGround(GuildSaveData save, string buildingId, Vector2I anchor, int rotation)
    {
        var hexes = CampusGridManager.GetFootprintHexes(BuildingDatabase.GetTemplate(buildingId), anchor, rotation);
        return save?.Ledger?.CampusMap?.Tiles?.Where(t => t != null && hexes.Contains(new Vector2I(t.Q, t.R)))
            .Select(t => t.Corruption).DefaultIfEmpty(0).Max() ?? 0;
    }

    private static bool Beside(Vector2I hex, HashSet<Vector2I> reached) => _beside.Any(d => reached.Contains(hex + d));

    /// <summary>Every open hex that can be walked to from the Gatehouse Yard.</summary>
    private static HashSet<Vector2I> Walk(HashSet<Vector2I> ground, Dictionary<string, List<Vector2I>> standing)
    {
        var solid = new HashSet<Vector2I>(standing.Values.SelectMany(f => f));
        var reached = new HashSet<Vector2I>();
        var next = new Queue<Vector2I>(standing[GateId]);
        while (next.Count > 0)
        {
            Vector2I at = next.Dequeue();
            foreach (Vector2I step in _beside)
            {
                Vector2I to = at + step;
                if (ground.Contains(to) && !solid.Contains(to) && reached.Add(to))
                {
                    next.Enqueue(to);
                }
            }
        }
        return reached;
    }
}
