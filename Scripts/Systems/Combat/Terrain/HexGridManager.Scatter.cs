using Godot;
using System.Collections.Generic;

// ============================================================
// HexGridManager.Scatter.cs
//
// Purpose:        What grass, flowers, rocks and trees have in common
//                 when they are spread over the map: how many, where in
//                 a hex, how the clump field thins them, which mesh, and
//                 the MultiMesh that draws them.
// Layer:          Combat / Terrain
// Collaborators:  HexGridManager.PainterlyGrass.cs, .Flowers.cs, .Rocks.cs,
//                 .Canopy.cs (each keeps its own settings and rules),
//                 .Vista.cs (ScatterTiles), .PropSettle.cs (moves the
//                 finished fields when the ground moves)
// Notes:          The ORDER of the random draws is part of the look. A
//                 draw added, dropped or moved here changes every map
//                 made from a given seed.
// ============================================================

public partial class HexGridManager
{
    /// <summary>What the map's density preset does to every scatter count.</summary>
    private float ScatterDensityScale => DensityPreset switch
    {
        MapDensityPreset.Sparse => 0.5f,
        MapDensityPreset.Standard => 1.0f,
        MapDensityPreset.Dense => 1.4f,
        MapDensityPreset.Wild => 1.8f,
        _ => 1.0f
    };

    /// <summary>One layer's random stream, with the hex shape and the clump field that all
    /// the layers share, so rocks are bare where grass thins and trees stand where it is dense.</summary>
    private sealed class ScatterField
    {
        public readonly RandomNumberGenerator Rng;
        public readonly FastNoiseLite Clump;

        /// <summary>The six directions across a hex's edges, on the ground plane.</summary>
        public readonly Vector2[] EdgeDirs = new Vector2[6];

        /// <summary>From a hex's centre to its edge.</summary>
        public readonly float Apothem;

        /// <param name="salt">Keeps this layer's stream apart from the others'.</param>
        public ScatterField(HexGridManager grid, int salt)
        {
            Rng = new RandomNumberGenerator { Seed = (ulong)(grid.MapSeed ^ salt) };
            Clump = new FastNoiseLite
            {
                Seed = unchecked(grid.MapSeed ^ 0x13577531),
                Frequency = grid.GrassClumpFrequency,
                NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth
            };

            // The lattice is regular and AxialToWorld is linear, so the way to
            // neighbour k is the same from every tile.
            for (int k = 0; k < 6; k++)
            {
                Vector3 d = grid.AxialToWorld(HexDirs[k]);
                EdgeDirs[k] = new Vector2(d.X, d.Z).Normalized();
            }
            Vector3 first = grid.AxialToWorld(HexDirs[0]);
            Apothem = 0.5f * new Vector2(first.X, first.Z).Length();
        }

        public bool Inside(Vector2 p)
        {
            foreach (Vector2 dir in EdgeDirs)
            {
                if (p.Dot(dir) > Apothem)
                    return false;
            }
            return true;
        }
    }

    /// <summary>How one kind of prop stands on the ground.</summary>
    private struct ScatterStance
    {
        /// <summary>0 spreads evenly. 1 follows the clump field fully.</summary>
        public float ClumpBias;

        /// <summary>True to gather where the clump field is LOW, the bare ground.</summary>
        public bool PreferBare;

        /// <summary>Above the surface. Negative sinks the prop into it.</summary>
        public float Lift;

        public float TiltJitter;
        public float Scale;
        public float ScaleJitter;
        public float MinScale;
    }

    /// <summary>Roll one prop on a tile. False when the roll missed the hex or the clump field
    /// thinned it out.</summary>
    private bool TryScatter(ScatterField field, TileData tile, in ScatterStance stance, out Transform3D placed)
    {
        placed = Transform3D.Identity;
        var rng = field.Rng;

        Vector2 p;
        int guard = 0;
        do
        {
            float ang = rng.RandfRange(0f, Mathf.Tau);
            float radc = HexRadius * Mathf.Sqrt(rng.Randf());
            p = new Vector2(Mathf.Cos(ang) * radc, Mathf.Sin(ang) * radc);
            guard++;
        }
        while (!field.Inside(p) && guard < 8);
        if (!field.Inside(p))
            return false;

        Vector3 top = tile.TileView.GlobalPosition;
        float wx = top.X + p.X;
        float wz = top.Z + p.Y;

        if (stance.ClumpBias > 0f)
        {
            float cn = field.Clump.GetNoise2D(wx, wz) * 0.5f + 0.5f; // 0..1
            float accept = Mathf.Lerp(1f, stance.PreferBare ? 1f - cn : cn, stance.ClumpBias);
            if (rng.Randf() > accept)
                return false;
        }

        var pos = new Vector3(wx, SampleGrassSurfaceY(tile, wx, wz) + stance.Lift, wz);

        float yaw = rng.RandfRange(0f, Mathf.Tau);
        float tiltA = rng.RandfRange(0f, stance.TiltJitter);
        float tiltDir = rng.RandfRange(0f, Mathf.Tau);
        float s = Mathf.Max(stance.MinScale,
            stance.Scale * (1f + rng.RandfRange(-stance.ScaleJitter, stance.ScaleJitter)));

        var tiltAxis = new Vector3(Mathf.Cos(tiltDir), 0f, Mathf.Sin(tiltDir));
        Basis basis = new Basis(tiltAxis, tiltA) * new Basis(Vector3.Up, yaw);
        placed = new Transform3D(basis.Scaled(new Vector3(s, s, s)), pos);
        return true;
    }

    /// <summary>Add a mesh list to a pool, skipping empty slots and keeping each mesh with its
    /// own weight. A missing weight is 1.</summary>
    private static void AddVariants(Mesh[] source, float[] sourceWeights, List<Mesh> meshes, List<float> weights)
    {
        for (int i = 0; i < (source?.Length ?? 0); i++)
        {
            if (source[i] == null)
                continue;
            meshes.Add(source[i]);
            weights.Add(sourceWeights != null && i < sourceWeights.Length ? Mathf.Max(0f, sourceWeights[i]) : 1f);
        }
    }

    /// <summary>A weighted pick among the given variants. All weights at zero means an even one.</summary>
    private static int PickVariant(RandomNumberGenerator rng, List<int> among, List<float> weights)
    {
        if (among.Count == 1)
            return among[0];
        float total = 0f;
        foreach (int v in among)
            total += weights[v];
        if (total <= 0f)
            return among[rng.RandiRange(0, among.Count - 1)];

        float r = rng.RandfRange(0f, total);
        float acc = 0f;
        foreach (int v in among)
        {
            acc += weights[v];
            if (r <= acc)
                return v;
        }
        return among[among.Count - 1];
    }

    /// <summary>One empty list per mesh variant.</summary>
    private static List<T>[] VariantBuckets<T>(int count)
    {
        var buckets = new List<T>[count];
        for (int v = 0; v < count; v++)
            buckets[v] = new List<T>();
        return buckets;
    }

    /// <summary>Draw one mesh at every transform, as a MultiMesh in the given group.</summary>
    /// <param name="material">Over every surface, or null to keep the mesh's own.</param>
    /// <param name="custom">INSTANCE_CUSTOM per instance, or null for none.</param>
    /// <param name="margin">How far the mesh, its scale and the wind reach past an instance's origin.</param>
    /// <param name="color">The instance colour, or null for none. On the Compatibility renderer a
    /// shader that reads COLOR must be given one whenever custom data is on, or it reads black.</param>
    private MultiMeshInstance3D AddScatterField(string group, string name, Mesh mesh, Material material,
        List<Transform3D> transforms, List<Color> custom, float margin,
        GeometryInstance3D.ShadowCastingSetting shadows, Color? color = null)
    {
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            UseColors = color.HasValue,          // both flags must precede InstanceCount
            UseCustomData = custom != null
        };
        mm.InstanceCount = transforms.Count;

        // Bounds from the actual origins. The box Godot works out for scattered
        // world-space instances is unreliable: the whole field drops out at the
        // screen edge on a small camera turn.
        Vector3 mn = transforms[0].Origin;
        Vector3 mx = mn;
        for (int i = 0; i < transforms.Count; i++)
        {
            mm.SetInstanceTransform(i, transforms[i]);
            if (color.HasValue)
                mm.SetInstanceColor(i, color.Value);
            if (custom != null)
                mm.SetInstanceCustomData(i, custom[i]);
            mn = mn.Min(transforms[i].Origin);
            mx = mx.Max(transforms[i].Origin);
        }
        mm.CustomAabb = new Aabb(mn, mx - mn).Grow(margin);

        var mmi = new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = mm,
            MaterialOverride = material,
            CastShadow = shadows
        };
        mmi.AddToGroup(group);
        (PropParent ?? this).AddChild(mmi);
        mmi.GlobalTransform = Transform3D.Identity; // instance transforms are world-space
        return mmi;
    }

    /// <summary>Free everything a scatter group holds.</summary>
    private void ClearScatter(string group)
    {
        foreach (Node child in (PropParent ?? this).GetChildren())
        {
            if (child.IsInGroup(group))
                child.QueueFree();
        }
    }
}
