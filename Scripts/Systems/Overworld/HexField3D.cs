using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// HexField3D.cs
//
// Purpose:        The hex field both 3D map views stand on: where a tile
//                 lies, how high land rises, the per-tile hash, scattered
//                 props, lead rings and the city grounds. WorldAtlas3D
//                 (the world map) and ExpeditionWindow3D (the expedition)
//                 each carried a copy of all of it.
//
//                 What differs between the two on purpose stays with
//                 them: water and fog heights, the window's gentler
//                 relief, and each view's brightness noise, whose bit
//                 masks differ (see Hex3DPalette, which holds the colours
//                 they share).
// Layer:          UI (rendering support)
// Collaborators:  WorldAtlas3D, ExpeditionWindow3D (the two callers),
//                 HexCoord, WorldTile, CampusGridManager
// ============================================================

using TT = OverworldHex.TerrainType;

public static class HexField3D
{
    // ── Layout (flat-top, odd-q; must match HexCoord/WorldData) ─────────────

    /// <summary>Hex circumradius in world units. Column spacing is 1.5R, row spacing
    /// is √3·R with odd columns pushed HALF A TILE toward +Z, the 3D analogue of
    /// HexCoord.OffsetRenderPosition's "odd columns nudged down".</summary>
    public const float HexR = 1.0f;
    public static readonly float ColSpacing = 1.5f * HexR;
    public static readonly float RowSpacing = Mathf.Sqrt(3f) * HexR;

    /// <summary>Flat height of ground nobody has seen: no silhouette leaks through it.</summary>
    public const float VoidSlabHeight = 0.06f;

    /// <summary>Ground-plane position of a tile's center (y = 0).</summary>
    public static Vector3 TileOrigin(int col, int row)
        => new Vector3(
            col * ColSpacing,
            0f,
            row * RowSpacing + (((col & 1) == 1) ? RowSpacing * 0.5f : 0f));

    /// <summary>One step in an axial direction in render space, for an edge whose neighbour
    /// lies off the map.</summary>
    public static Vector3 EdgeStep(int direction)
    {
        var (dq, dr) = HexCoord.AxialDirections[direction];
        return new Vector3(dq * ColSpacing, 0f, (dr + dq * 0.5f) * RowSpacing);
    }

    /// <summary>True when any of the six neighbours of a tile passes the test. The test is
    /// given offset coordinates that may lie off the map.</summary>
    public static bool AnyNeighbor(int col, int row, Func<int, int, bool> test)
    {
        // Offset steps depend on column parity, so neighbours round-trip through axial.
        var (q, r) = HexCoord.OffsetToAxial(col, row);
        for (int i = 0; i < 6; i++)
        {
            var (dq, dr) = HexCoord.AxialDirections[i];
            var (nc, nr) = HexCoord.AxialToOffset(q + dq, r + dr);
            if (test(nc, nr))
            {
                return true;
            }
        }
        return false;
    }

    // ── Relief ──────────────────────────────────────────────────────────────

    /// <summary>Elevation quantization steps for the terrace look. More steps =
    /// smoother slopes; fewer = bolder plateaus. 5 is the pass-1 pick.</summary>
    private const float TerraceSteps = 5f;

    /// <summary>The lowest that land stands.</summary>
    public const float LandBase = 0.22f;

    /// <summary>How high land rises. TERRACED and exaggerated: raw elevation at ~1.3× was
    /// invisible at overview zoom, and quantizing into steps first turns noise into
    /// landforms (plateaus, escarpments, stepped foothills). A terrain bump on top makes
    /// mountain chains read as chains.</summary>
    public static float LandHeight(in WorldTile t)
    {
        float terraced = Mathf.Round(Mathf.Clamp(t.Elevation, 0f, 1f) * TerraceSteps) / TerraceSteps;
        float h = LandBase + terraced * 2.6f;
        switch (t.Terrain)
        {
            case TT.Mountain: h += 1.20f; break;
            case TT.Volcanic: h += 0.90f; break;
            case TT.Snow: h += 0.60f; break;
            case TT.Hills: h += 0.50f; break;
            case TT.Swamp:
            case TT.Marsh: h = Mathf.Min(h, 0.30f); break;
            case TT.Coast: h = Mathf.Min(h, 0.26f); break;
        }
        return h;
    }

    // ── Deterministic scatter ───────────────────────────────────────────────

    /// <summary>A hash for one tile and one use of it. The same tile always scatters the
    /// same props.</summary>
    public static uint Hash(int col, int row, uint salt)
    {
        uint h = (uint)(col * 73856093) ^ (uint)(row * 19349663) ^ (salt * 83492791u);
        h ^= h >> 13;
        h *= 2654435761u;
        h ^= h >> 16;
        return h;
    }

    /// <summary>A hash as a number from 0 to 1.</summary>
    public static float Hash01(uint h) => (h & 0xFFFFu) / 65535f;

    /// <summary>A colour made brighter or darker by a factor, its alpha kept.</summary>
    public static Color Brighten(Color c, float k)
        => new Color(Mathf.Clamp(c.R * k, 0f, 1f), Mathf.Clamp(c.G * k, 0f, 1f), Mathf.Clamp(c.B * k, 0f, 1f), c.A);

    /// <summary>One layer of scattered props as a single MultiMesh.</summary>
    public static MultiMeshInstance3D DecoLayer(string name, List<(Transform3D xf, Color c)> items,
                                                Mesh mesh, float meshExtent)
    {
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = mesh,
            InstanceCount = items.Count,
        };
        for (int i = 0; i < items.Count; i++)
        {
            mm.SetInstanceTransform(i, items[i].xf);
            mm.SetInstanceColor(i, items[i].c);
        }
        // Style-guide scatter law: every world-space MultiMesh needs an explicit
        // CustomAabb (auto AABB on world-space instance transforms is unreliable;
        // whole layers frustum-cull as one unit on a camera turn). Grown by mesh
        // extent × the max scale band.
        if (items.Count > 0)
        {
            Vector3 min = items[0].xf.Origin, max = min;
            for (int i = 1; i < items.Count; i++)
            {
                var o = items[i].xf.Origin;
                min = new Vector3(Mathf.Min(min.X, o.X), Mathf.Min(min.Y, o.Y), Mathf.Min(min.Z, o.Z));
                max = new Vector3(Mathf.Max(max.X, o.X), Mathf.Max(max.Y, o.Y), Mathf.Max(max.Z, o.Z));
            }
            mm.CustomAabb = new Aabb(min, max - min).Grow(meshExtent);
        }
        return new MultiMeshInstance3D { Name = name, Multimesh = mm };
    }

    // ── Marks and grounds ───────────────────────────────────────────────────

    /// <summary>One flattened ring of a lead: translucent, unshaded and drawn through the
    /// terrain.</summary>
    public static MeshInstance3D LeadRing(Vector3 pos, float inner, float outer, Color color)
        => new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = inner, OuterRadius = outer, Rings = 64, RingSegments = 4 },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = color,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                NoDepthTest = true,
            },
            Position = pos,
            Scale = new Vector3(1f, 0.2f, 1f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };

    /// <summary>Slate grey filling a CITY's whole footprint, so the outskirts of a capital
    /// read as part of it.</summary>
    public static readonly Color CityRegionTint = new Color(0.42f, 0.43f, 0.47f);

    /// <summary>A campus grid set up as the 1/3-scale subdivision of the map tiles under a
    /// city. HexRadius 1.0 lands its spacing exactly on the sublattice. The tiles are full
    /// size: a shrink left seams that read as chasms where three districts meet, and the
    /// skirt covers the overhang at the edge. The caller adds it to the tree, places it and
    /// gives it a height for each tile BEFORE LoadFromSave, which reads all three.</summary>
    public static CampusGridManager CityGrounds(string name)
        => new CampusGridManager
        {
            Name = name,
            HexTileScene3D = GD.Load<PackedScene>("res://Scenes/Combat/HexTile.tscn"),
            HexRadius = 1.0f,
            UseBlendedTerrainMesh = false,
            TileVisualShrink = 1f,
            Scale = Vector3.One / 3f,
        };
}
