using Godot;
using System.Collections.Generic;

// ============================================================
// GrassMeshLod.cs
//
// Purpose:        Turns a grass clump mesh into three versions of itself with
//                 fewer and fewer triangles, for drawing at growing distance.
// Layer:          Combat / Terrain
// Collaborators:  HexGridManager.PainterlyGrass.cs (builds the tiers per
//                 clump shape), GrassLodController.cs (picks one per chunk)
// See:            docs/grass_rendering_v2.md, docs/grass_clumps_v1.md
//
// A clump is a handful of separate leaves, with or without a solid body under them.
// The builder finds each connected piece of the mesh. A body stays as it is. A leaf
// is written out three ways:
//   Near  the leaf as modelled
//   Mid   a four-point diamond, two triangles
//   Far   one triangle: root, tip, and a point out to one side
// Mid and Far keep the leaf's root, tip, lean and area, so the field covers the
// same ground in the same shape.
//
// Leaves modelled as two back-to-back sheets lose one sheet. The grass shader
// draws both faces of every triangle, so the second sheet was never visible.
//
// What every version carries for the shader:
//   position  scaled so the clump's radius is 1
//   normal    mostly that of a dome over the clump, with a little of the leaf's own,
//             so a clump has a light side and a dark side
//   UV        (a random number per leaf, how far along the leaf 0..1)
//   UV2       (how far the point moves in the wind, its tone from 0 dark to 1 bright)
// ============================================================

/// <summary>Builds the near, mid and far versions of a grass clump mesh.</summary>
public static class GrassMeshLod
{
    public const int Tiers = 3;

    // A piece with more triangles than this is the clump's body, not a leaf.
    private const int MaxLeafTriangles = 16;

    // Two leaves are the same leaf twice when every point of one lies this close to
    // the other. Lengths here are shares of the clump's radius.
    private const float TwinTolerance = 0.03f;

    // How much of a leaf's own facing survives in its normal. The rest is the dome's.
    private const float LeafFacing = 0.3f;

    private sealed class Leaf
    {
        public readonly List<int> Triangles = new();     // three vertex indices each
        public readonly List<Vector3> Points = new();
        public Vector3 Root, Tip, Middle, Normal;
        public float Area;
        public float Random;
        public bool Body;
    }

    /// <summary>The three tiers of <paramref name="source"/>, near first, each with a radius of 1.
    /// Null when the mesh cannot be read.</summary>
    public static Mesh[] Build(Mesh source)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var indices = new List<int>();
        if (!ReadTriangles(source, vertices, normals, indices))
            return null;

        float radius = 0.0001f, top = 0.0001f;
        foreach (Vector3 v in vertices)
        {
            radius = Mathf.Max(radius, new Vector2(v.X, v.Z).Length());
            top = Mathf.Max(top, v.Y);
        }
        for (int i = 0; i < vertices.Count; i++)
            vertices[i] /= radius;
        top /= radius;

        List<Leaf> leaves = FindLeaves(vertices, indices);
        RemoveTwins(leaves);
        for (int i = 0; i < leaves.Count; i++)
        {
            Measure(leaves[i], vertices, normals);
            leaves[i].Random = (i * 0.618034f) % 1f;
        }

        return new[] { BuildTier(leaves, vertices, normals, top, 0), BuildTier(leaves, vertices, normals, top, 1), BuildTier(leaves, vertices, normals, top, 2) };
    }

    private static bool ReadTriangles(Mesh source, List<Vector3> vertices, List<Vector3> normals, List<int> indices)
    {
        for (int s = 0; s < source.GetSurfaceCount(); s++)
        {
            if (source is ArrayMesh am && am.SurfaceGetPrimitiveType(s) != Mesh.PrimitiveType.Triangles)
                return false;

            var arrays = source.SurfaceGetArrays(s);
            var v = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var n = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var idx = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            if (v.Length == 0 || n.Length != v.Length)
                return false;

            int first = vertices.Count;
            vertices.AddRange(v);
            normals.AddRange(n);
            if (idx.Length == 0)
                for (int i = 0; i < v.Length; i++)
                    indices.Add(first + i);
            else
                foreach (int i in idx)
                    indices.Add(first + i);
        }
        return indices.Count >= 3;
    }

    /// <summary>Splits the triangles into connected pieces and marks the ones too big to be a leaf.</summary>
    private static List<Leaf> FindLeaves(List<Vector3> vertices, List<int> indices)
    {
        // Join by position, not by index: an importer splits a vertex whose two
        // triangles have different normals.
        const float cell = 0.0005f;
        var firstAt = new Dictionary<Vector3I, int>();
        var parent = new int[vertices.Count];
        for (int i = 0; i < parent.Length; i++)
        {
            var key = (Vector3I)(vertices[i] / cell).Round();
            parent[i] = firstAt.TryGetValue(key, out int same) ? same : i;
            firstAt.TryAdd(key, i);
        }

        int Find(int a)
        {
            while (parent[a] != a)
                a = parent[a];
            return a;
        }

        for (int t = 0; t + 2 < indices.Count; t += 3)
        {
            parent[Find(indices[t])] = Find(indices[t + 1]);
            parent[Find(indices[t + 1])] = Find(indices[t + 2]);
        }

        var byRoot = new Dictionary<int, Leaf>();
        var leaves = new List<Leaf>();
        for (int t = 0; t + 2 < indices.Count; t += 3)
        {
            int root = Find(indices[t]);
            if (!byRoot.TryGetValue(root, out Leaf leaf))
            {
                byRoot[root] = leaf = new Leaf();
                leaves.Add(leaf);
            }
            for (int k = 0; k < 3; k++)
            {
                leaf.Triangles.Add(indices[t + k]);
                leaf.Points.Add(vertices[indices[t + k]]);
            }
            leaf.Body = leaf.Triangles.Count > MaxLeafTriangles * 3;
        }
        return leaves;
    }

    private static void RemoveTwins(List<Leaf> leaves)
    {
        for (int i = 0; i < leaves.Count; i++)
            for (int j = leaves.Count - 1; j > i; j--)
                if (Covers(leaves[i], leaves[j]) && Covers(leaves[j], leaves[i]))
                    leaves.RemoveAt(j);
    }

    private static bool Covers(Leaf a, Leaf b)
    {
        foreach (Vector3 p in b.Points)
        {
            bool near = false;
            foreach (Vector3 q in a.Points)
                near |= p.DistanceSquaredTo(q) <= TwinTolerance * TwinTolerance;
            if (!near)
                return false;
        }
        return true;
    }

    private static void Measure(Leaf leaf, List<Vector3> vertices, List<Vector3> normals)
    {
        float low = float.MaxValue;
        foreach (Vector3 p in leaf.Points)
            low = Mathf.Min(low, p.Y);
        leaf.Root = Average(leaf.Points, p => p.Y <= low + 0.02f);

        float reach = 0f;
        foreach (Vector3 p in leaf.Points)
            reach = Mathf.Max(reach, p.DistanceTo(leaf.Root));
        Vector3 root = leaf.Root;
        leaf.Tip = Average(leaf.Points, p => p.DistanceTo(root) >= reach - 0.02f);

        for (int t = 0; t < leaf.Triangles.Count; t += 3)
        {
            int ia = leaf.Triangles[t], ib = leaf.Triangles[t + 1], ic = leaf.Triangles[t + 2];
            Vector3 a = vertices[ia], b = vertices[ib], c = vertices[ic];
            float area = (b - a).Cross(c - a).Length() * 0.5f;
            leaf.Area += area;
            leaf.Middle += (a + b + c) / 3f * area;
            leaf.Normal += (normals[ia] + normals[ib] + normals[ic]) * area;
        }
        leaf.Middle /= Mathf.Max(leaf.Area, 1e-9f);
        leaf.Normal = leaf.Normal.Normalized();
    }

    private static Vector3 Average(List<Vector3> points, System.Predicate<Vector3> include)
    {
        Vector3 sum = Vector3.Zero;
        int count = 0;
        foreach (Vector3 p in points)
        {
            if (!include(p))
                continue;
            sum += p;
            count++;
        }
        return count > 0 ? sum / count : Vector3.Zero;
    }

    private static Mesh BuildTier(List<Leaf> leaves, List<Vector3> vertices, List<Vector3> normals, float top, int tier)
    {
        var mesh = new Surface(top);
        foreach (Leaf leaf in leaves)
        {
            if (tier == 0 || leaf.Body)
            {
                var moved = new Dictionary<int, int>();
                foreach (int old in leaf.Triangles)
                {
                    if (!moved.TryGetValue(old, out int now))
                        moved[old] = now = mesh.Add(leaf, vertices[old], normals[old]);
                    mesh.Indices.Add(now);
                }
                continue;
            }

            Vector3 axis = leaf.Tip - leaf.Root;
            Vector3 side = axis.Cross(leaf.Normal).Normalized();
            float length = axis.Length();
            if (length < 1e-5f || side == Vector3.Zero)
                continue;

            // Both shapes have the leaf's area and are widest at its middle. A triangle
            // widest at the root would show mostly the dark root colour from afar.
            Vector3 half = side * (leaf.Area / length);
            int root = mesh.Add(leaf, leaf.Root, leaf.Normal);
            int tip = mesh.Add(leaf, leaf.Tip, leaf.Normal);
            if (tier == 2)
            {
                mesh.Indices.AddRange(new[] { root, mesh.Add(leaf, leaf.Middle + half * 2f, leaf.Normal), tip });
                continue;
            }
            int left = mesh.Add(leaf, leaf.Middle - half, leaf.Normal);
            int right = mesh.Add(leaf, leaf.Middle + half, leaf.Normal);
            mesh.Indices.AddRange(new[] { root, left, right, left, tip, right });
        }
        return mesh.Commit();
    }

    /// <summary>A mesh being written, with everything the grass shader reads.</summary>
    private sealed class Surface
    {
        public readonly List<int> Indices = new();
        private readonly List<Vector3> _vertices = new();
        private readonly List<Vector3> _normals = new();
        private readonly List<Vector2> _leaf = new();
        private readonly List<Vector2> _swayAndTone = new();
        private readonly float _top;

        public Surface(float top) => _top = top;

        public int Add(Leaf leaf, Vector3 point, Vector3 facing)
        {
            Vector3 axis = leaf.Tip - leaf.Root;
            float length = Mathf.Max(axis.Length(), 1e-5f);
            float along = leaf.Body ? 0f : Mathf.Clamp((point - leaf.Root).Dot(axis) / (length * length), 0f, 1f);

            // The dome's centre sits under the ground, so rim leaves face out and up
            // rather than straight sideways.
            Vector3 dome = new Vector3(point.X, Mathf.Max(point.Y, 0f) + 0.45f, point.Z).Normalized();
            if (facing.Dot(dome) < 0f)
                facing = -facing;

            // A leaf rides on whatever it is rooted in, so its root moves as much as the
            // body does at that height, and the rest of it bends on top of that.
            float rooted = Mathf.Max(leaf.Body ? point.Y : leaf.Root.Y, 0f);
            float sway = rooted * rooted / _top * 0.5f + along * along * length;
            float tone = Mathf.Clamp(point.Y / _top, 0f, 1f) * 0.65f + along * 0.35f;

            _vertices.Add(point);
            _normals.Add(leaf.Body ? dome : dome.Lerp(facing, LeafFacing).Normalized());
            _leaf.Add(new Vector2(leaf.Random, along));
            _swayAndTone.Add(new Vector2(sway, tone));
            return _vertices.Count - 1;
        }

        public Mesh Commit()
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _vertices.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = _leaf.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV2] = _swayAndTone.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = Indices.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }
    }
}
