using Godot;
using System.Collections.Generic;

// ============================================================
// GrassClumpMesh.cs
//
// Purpose:        Builds the default grass clump: a patch of separate blades,
//                 tall in the middle and short at the rim, all combed roughly
//                 one way.
// Layer:          Combat / Terrain
// Collaborators:  HexGridManager.PainterlyGrass.cs (asks for one per clump
//                 size), GrassMeshLod.cs (cuts it into the distance versions)
// See:            docs/grass_clumps_v1.md
// ============================================================

/// <summary>Builds a clump of grass blades as a mesh, in world units.</summary>
public static class GrassClumpMesh
{
    // A blade as (how far along, how wide). Widest below the middle, like one press of
    // a flat brush.
    private static readonly Vector2[] BladeProfile = { new(0f, 0.55f), new(0.36f, 1f), new(0.7f, 0.74f), new(1f, 0f) };

    // Blades are rooted within this share of the radius. The rest is their lean.
    private const float RootedWithin = 0.82f;

    /// <param name="radius">Radius of the clump.</param>
    /// <param name="bladeHeight">Length of a blade in the middle of the clump.</param>
    /// <param name="bladeWidth">Width of a blade at its widest.</param>
    /// <param name="density">Blades per square unit of ground.</param>
    /// <param name="seed">Changes the outline and the arrangement of the blades.</param>
    public static ArrayMesh Build(float radius, float bladeHeight, float bladeWidth, float density, int seed)
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)seed };
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var indices = new List<int>();

        int blades = Mathf.Max(Mathf.RoundToInt(Mathf.Pi * radius * radius * density), 4);
        float turn2 = rng.RandfRange(0f, Mathf.Tau), turn3 = rng.RandfRange(0f, Mathf.Tau);
        for (int i = 0; i < blades; i++)
        {
            // The golden angle spreads the roots evenly. Two slow waves round the edge
            // keep the outline from being a circle.
            float around = i * 2.39996f + rng.RandfRange(-0.25f, 0.25f);
            float rim = Mathf.Sqrt((i + 0.5f) / blades);
            float outline = 1f - 0.16f * (1f + Mathf.Sin(around * 2f + turn2)) * 0.5f - 0.14f * (1f + Mathf.Sin(around * 3f + turn3)) * 0.5f;
            var outward = new Vector3(Mathf.Cos(around), 0f, Mathf.Sin(around));
            Vector3 root = outward * (radius * RootedWithin * rim * outline);

            // Combed toward +X, spilling over the rim, and each blade a little its own way.
            Vector3 lean = new Vector3(0.12f, 0f, 0f) + outward * (0.45f * rim * rim)
                + new Vector3(rng.RandfRange(-0.2f, 0.2f), 0f, rng.RandfRange(-0.2f, 0.2f));
            float length = bladeHeight * Mathf.Lerp(1f, 0.6f, rim * rim) * rng.RandfRange(0.72f, 1.15f);
            float facing = rng.RandfRange(0f, Mathf.Tau);
            AddBlade(root, lean, new Vector3(Mathf.Cos(facing), 0f, Mathf.Sin(facing)), length, bladeWidth * rng.RandfRange(0.8f, 1.2f));
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;

        // The lean grows along the blade, so it leaves the ground upright and bows over.
        void AddBlade(Vector3 root, Vector3 lean, Vector3 side, float length, float width)
        {
            Vector3 at = root;
            int previous = -1;
            for (int row = 0; row < BladeProfile.Length; row++)
            {
                float step = row == 0 ? 0f : BladeProfile[row].X - BladeProfile[row - 1].X;
                Vector3 along = (Vector3.Up + lean * (0.4f + 1.4f * BladeProfile[row].X)).Normalized();
                at += along * (length * step);

                Vector3 half = side * (width * 0.5f * BladeProfile[row].Y);
                Vector3 normal = along.Cross(side).Normalized();
                int first = vertices.Count;
                bool tip = row == BladeProfile.Length - 1;
                vertices.Add(tip ? at : at - half);
                normals.Add(normal);
                if (!tip)
                {
                    vertices.Add(at + half);
                    normals.Add(normal);
                }

                if (previous >= 0)
                {
                    indices.AddRange(new[] { previous, previous + 1, first });
                    if (!tip)
                        indices.AddRange(new[] { previous + 1, first + 1, first });
                }
                previous = first;
            }
        }
    }
}
