using Godot;
using System.Collections.Generic;

// ============================================================
// GrassMeshLod.cs
//
// Purpose:        Turns a grass tuft mesh into three versions of itself with
//                 fewer and fewer triangles, for drawing at growing distance.
// Layer:          Combat / Terrain
// Collaborators:  HexGridManager.PainterlyGrass.cs (builds the tiers per
//                 mesh variant), GrassLodController.cs (picks one per chunk)
// See:            docs/grass_rendering_v2.md
//
// A tuft is a handful of separate leaves. The builder finds each leaf (a
// connected piece of the mesh) and writes it out three ways:
//   Near  the leaf as modelled
//   Mid   a four-point diamond, two triangles
//   Far   one triangle: root, tip, and a point out to one side
// Mid and Far keep the leaf's root, tip, lean and area, so the field covers the
// same ground in the same shape.
//
// Leaves modelled as two back-to-back sheets lose one sheet. The grass shader
// draws both faces of every triangle, so the second sheet was never visible.
// ============================================================

/// <summary>Builds the near, mid and far versions of a grass tuft mesh.</summary>
public static class GrassMeshLod
{
    public const int Tiers = 3;

    // A piece with more triangles than this is not a leaf, and the mesh is left alone.
    private const int MaxLeafTriangles = 40;

    // Two leaves are the same leaf twice when every point of one lies this close to
    // the other, as a fraction of the mesh height.
    private const float TwinTolerance = 0.03f;

    private sealed class Leaf
    {
        public readonly List<int> Triangles = new();     // three vertex indices each
        public readonly List<Vector3> Points = new();
        public Vector3 Root, Tip, Middle, Normal;
        public float Area;
    }

    /// <summary>The three tiers of <paramref name="source"/>, near first. A mesh that is not
    /// made of simple leaves comes back unchanged in all three.</summary>
    public static Mesh[] Build(Mesh source)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var indices = new List<int>();
        if (!ReadTriangles(source, vertices, normals, indices))
            return new[] { source, source, source };

        float height = Mathf.Max(source.GetAabb().Size.Y, 0.0001f);
        List<Leaf> leaves = FindLeaves(vertices, indices, height);
        if (leaves == null)
            return new[] { source, source, source };

        RemoveTwins(leaves, height * TwinTolerance);
        foreach (Leaf leaf in leaves)
            Measure(leaf, vertices, normals, height);

        return new Mesh[] { BuildNear(leaves, vertices, normals), BuildSimple(leaves, far: false), BuildSimple(leaves, far: true) };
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

    /// <summary>Splits the triangles into connected pieces. Null when a piece is too complex to be a leaf.</summary>
    private static List<Leaf> FindLeaves(List<Vector3> vertices, List<int> indices, float height)
    {
        // Join by position, not by index: an importer splits a vertex whose two
        // triangles have different normals.
        float cell = height * 0.0005f;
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
            if (leaf.Triangles.Count > MaxLeafTriangles * 3)
                return null;
        }
        return leaves;
    }

    private static void RemoveTwins(List<Leaf> leaves, float tolerance)
    {
        for (int i = 0; i < leaves.Count; i++)
            for (int j = leaves.Count - 1; j > i; j--)
                if (Covers(leaves[i], leaves[j], tolerance) && Covers(leaves[j], leaves[i], tolerance))
                    leaves.RemoveAt(j);
    }

    private static bool Covers(Leaf a, Leaf b, float tolerance)
    {
        foreach (Vector3 p in b.Points)
        {
            bool near = false;
            foreach (Vector3 q in a.Points)
                near |= p.DistanceSquaredTo(q) <= tolerance * tolerance;
            if (!near)
                return false;
        }
        return true;
    }

    private static void Measure(Leaf leaf, List<Vector3> vertices, List<Vector3> normals, float height)
    {
        float low = float.MaxValue;
        foreach (Vector3 p in leaf.Points)
            low = Mathf.Min(low, p.Y);
        leaf.Root = Average(leaf.Points, p => p.Y <= low + height * 0.02f);

        float reach = 0f;
        foreach (Vector3 p in leaf.Points)
            reach = Mathf.Max(reach, p.DistanceTo(leaf.Root));
        Vector3 root = leaf.Root;
        leaf.Tip = Average(leaf.Points, p => p.DistanceTo(root) >= reach - height * 0.02f);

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

    private static Mesh BuildNear(List<Leaf> leaves, List<Vector3> vertices, List<Vector3> normals)
    {
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var idx = new List<int>();
        var moved = new Dictionary<int, int>();
        foreach (Leaf leaf in leaves)
        {
            foreach (int old in leaf.Triangles)
            {
                if (!moved.TryGetValue(old, out int now))
                {
                    moved[old] = now = v.Count;
                    v.Add(vertices[old]);
                    n.Add(normals[old]);
                }
                idx.Add(now);
            }
        }
        return Commit(v, n, idx);
    }

    private static Mesh BuildSimple(List<Leaf> leaves, bool far)
    {
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var idx = new List<int>();
        foreach (Leaf leaf in leaves)
        {
            Vector3 axis = leaf.Tip - leaf.Root;
            Vector3 side = axis.Cross(leaf.Normal).Normalized();
            float length = axis.Length();
            if (length < 1e-5f || side == Vector3.Zero)
                continue;

            // Both shapes have the leaf's area and are widest at its middle. A triangle
            // widest at the root would show mostly the dark root colour from afar.
            Vector3 half = side * (leaf.Area / length);
            int first = v.Count;
            if (far)
            {
                v.AddRange(new[] { leaf.Root, leaf.Middle + half * 2f, leaf.Tip });
                AddTriangle(first, first + 1, first + 2);
            }
            else
            {
                v.AddRange(new[] { leaf.Root, leaf.Middle - half, leaf.Middle + half, leaf.Tip });
                AddTriangle(first, first + 1, first + 2);
                AddTriangle(first + 1, first + 3, first + 2);
            }
            while (n.Count < v.Count)
                n.Add(leaf.Normal);

            // Godot's front face is clockwise. Wind the triangle so its front agrees
            // with the normal, or the engine flips the normal on the wrong side.
            void AddTriangle(int a, int b, int c)
            {
                bool agrees = (v[c] - v[a]).Cross(v[b] - v[a]).Dot(leaf.Normal) >= 0f;
                idx.AddRange(agrees ? new[] { a, b, c } : new[] { a, c, b });
            }
        }
        return Commit(v, n, idx);
    }

    /// <summary>Positions and normals only: the grass shader reads nothing else from the mesh.</summary>
    private static Mesh Commit(List<Vector3> vertices, List<Vector3> normals, List<int> indices)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
