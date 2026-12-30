using Godot;
using System.Collections.Generic;

// ============================================================
// BuildingMeshLibrary.cs
//
// Purpose:        Building meshes on campus tiles (2026-08-13).
//                 Convention-driven: one packed scene per building
//                 at res://Scenes/Campus/Buildings/{buildingId}.tscn
//                 whose root is a Node3D with child nodes named
//                 "T1", "T2", "T3": one mesh group per tier,
//                 grander as they rise. The library instantiates
//                 the scene, shows the highest Tn <= current tier,
//                 hides the rest, and applies footprint rotation.
//                 NO scene on disk → returns null and the tile
//                 keeps today's tint + label rendering, so buildings
//                 can gain meshes one at a time.
// Layer:          System (campus rendering)
// Collaborators:  CampusGridManager.StampBuilding (sole caller),
//                 Scenes/Campus/Buildings/*.tscn (authored art).
//
// AUTHORING CONTRACT (Blender → glb → inherit into the tscn):
//   - Origin at the hex CENTRE, ground plane at Y = 0, +Y up.
//   - Scale: one hex has RADIUS 1.0 world unit (flat-to-flat
//     ≈ 1.732). Author to fit inside r ≈ 0.9 so neighbours
//     never kiss. The city-grounds 1/3 scale is inherited from
//     the grid transform; author at FULL combat-tile scale.
//   - Rotation 0 faces +Z; footprint rotation turns the whole
//     scene in 60° steps around Y.
//   - Multi-tile buildings: the scene sits on the ANCHOR hex;
//     sprawl across the footprint is the author's freedom.
//   - "Crown" inside a tier holds its defining object. A project
//     that is paid in full shows the next tier without it.
//   - "TurnX", "TurnY" or "TurnZ" (a number may follow) inside a
//     tier turns slowly about that axis.
//
// The stand-in scenes come from tools/generate_campus_buildings.py.
// A tier made only of plain meshes is joined into one mesh for each
// paint when it is first used, so a full campus stays cheap to draw.
// A tier with anything else in it (lights, animation) is used as is.
// ============================================================

/// <summary>Loads and instantiates per-building mesh scenes by convention,
/// with per-tier visibility. Null-safe throughout: missing scenes and
/// missing tier nodes degrade to "less art", never to errors.</summary>
public static class BuildingMeshLibrary
{
    private const string ScenePathFmt = "res://Scenes/Campus/Buildings/{0}.tscn";
    private const string CrownName = "Crown";
    private const string TurnPrefix = "Turn";
    private const float SecondsPerTurn = 24f;

    // A ruin: walls break off between these heights, and its paint is darkened.
    private const float RuinLow = 0.10f;
    private const float RuinHigh = 0.42f;
    private const float RuinDarken = 0.35f;

    /// <summary>Node name given to instances so re-stamps can find and
    /// replace them.</summary>
    public const string InstanceName = "BuildingMesh";

    private static readonly Dictionary<string, PackedScene> _cache = new();
    private static readonly HashSet<string> _known_missing = new();

    /// <summary>One tier, joined: its still part and what turns.</summary>
    private sealed class Joined
    {
        public ArrayMesh Still;
        public readonly List<(Transform3D At, char Axis, ArrayMesh Mesh)> Turning = new();
    }

    /// <summary>Joined tiers by "building|tier|state". A null value: that tier has to be used as authored.</summary>
    private static readonly Dictionary<string, Joined> _joined = new();

    /// <summary>Instantiate the building's mesh scene at the given tier and
    /// footprint rotation, or null when no scene is authored yet. <paramref name="shell"/> leaves
    /// the tier's Crown out: the building is up, and waits to be opened.</summary>
    public static Node3D TryInstantiate(string buildingId, int tier, int rotation, bool shell = false)
    {
        var scene = GetScene(buildingId);
        if (scene == null) return null;

        string key = $"{buildingId}|{tier}|{(shell ? "shell" : "whole")}";
        if (!_joined.TryGetValue(key, out var joined))
        {
            if (Pick(scene, buildingId, tier) is not { } picked)
                return null;
            joined = Join(picked.Tier, shell);
            _joined[key] = joined;
            picked.Root.Free();
        }

        Node3D root;
        if (joined != null)
        {
            root = new Node3D();
            root.AddChild(new MeshInstance3D { Mesh = joined.Still });
            foreach (var (at, axis, mesh) in joined.Turning)
            {
                var part = new MeshInstance3D { Mesh = mesh, Transform = at };
                root.AddChild(part);
                KeepTurning(part, axis);
            }
        }
        else
        {
            if (Pick(scene, buildingId, tier) is not { } picked)
                return null;
            root = picked.Root;
            if (shell && picked.Tier.GetNodeOrNull<Node3D>(CrownName) is { } crown)
                crown.Visible = false;
        }

        root.Name = InstanceName;
        root.RotationDegrees = new Vector3(0, -60f * rotation, 0);
        return root;
    }

    /// <summary>What is left of a destroyed building: the tier it had, broken off low and darkened.
    /// Null when the building has no scene, or one that cannot be joined.</summary>
    public static Node3D TryInstantiateRuin(string buildingId, int tier, int rotation)
    {
        string key = $"{buildingId}|{tier}|ruin";
        if (!_joined.TryGetValue(key, out var joined))
        {
            var scene = GetScene(buildingId);
            if (scene == null || Pick(scene, buildingId, tier) is not { } picked)
                return null;
            joined = Join(picked.Tier, shell: true);
            picked.Root.Free();
            if (joined != null)
                joined.Still = Break(joined.Still);
            _joined[key] = joined;
        }
        if (joined == null)
            return null;
        var root = new Node3D { Name = InstanceName, RotationDegrees = new Vector3(0, -60f * rotation, 0) };
        root.AddChild(new MeshInstance3D { Mesh = joined.Still });
        return root;
    }

    /// <summary>The scene with the highest "Tn" child with n &lt;= tier showing, and that child. A
    /// scene missing the exact tier (e.g. only T1 authored so far) shows the best available: art debt
    /// reads as "not yet grander", never as an empty tile. The caller frees the scene.</summary>
    private static (Node3D Root, Node3D Tier)? Pick(PackedScene scene, string buildingId, int tier)
    {
        var made = scene.Instantiate();
        if (made is not Node3D root)
        {
            GD.PrintErr($"[BuildingMesh] {buildingId}.tscn root is not a Node3D. Ignored.");
            made.Free();
            return null;
        }
        Node3D best = null;
        for (int n = 1; n <= 3; n++)
        {
            if (root.GetNodeOrNull<Node3D>($"T{n}") is not { } tn)
                continue;
            tn.Visible = false;
            if (n <= Mathf.Max(tier, 1)) best = tn;
        }
        if (best == null)
        {
            GD.PrintErr($"[BuildingMesh] {buildingId}.tscn has no T1/T2/T3 children. Ignored.");
            root.Free();
            return null;
        }
        best.Visible = true;
        return (root, best);
    }

    // ── Joining a tier ───────────────────────────────────────────────────

    private static Joined Join(Node3D tier, bool shell)
    {
        if (!OnlyMeshes(tier))
            return null;
        var still = new Dictionary<Material, SurfaceTool>();
        var joined = new Joined();
        Gather(tier, tier.Transform, still, shell, joined);
        joined.Still = Commit(still);
        return joined;
    }

    private static bool OnlyMeshes(Node node)
    {
        if (node.GetType() != typeof(Node3D) && !(node is MeshInstance3D { Mesh: not null, Skin: null }) || node.GetScript().VariantType != Variant.Type.Nil)
            return false;
        foreach (var child in node.GetChildren())
            if (!OnlyMeshes(child)) return false;
        return true;
    }

    /// <summary>Add every mesh under this node to the still part, and each Turn node to its own.
    /// <paramref name="joined"/> is null inside a Turn node, where a second one is part of the first.</summary>
    private static void Gather(Node node, Transform3D at, Dictionary<Material, SurfaceTool> into, bool shell, Joined joined)
    {
        if (node is MeshInstance3D { Mesh: { } mesh } part)
        {
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                var paint = part.MaterialOverride ?? part.GetSurfaceOverrideMaterial(i) ?? mesh.SurfaceGetMaterial(i) ?? _plain;
                if (!into.TryGetValue(paint, out var tool))
                    into[paint] = tool = new SurfaceTool();
                tool.AppendFrom(mesh, i, at);
            }
        }
        foreach (var child in node.GetChildren())
        {
            if (child is not Node3D { Visible: true } next)
                continue;
            string name = next.Name;
            bool turns = joined != null && name.StartsWith(TurnPrefix) && name.Length > TurnPrefix.Length && "XYZ".Contains(name[TurnPrefix.Length]);
            if (shell && (turns || name == CrownName))
                continue;
            if (!turns)
            {
                Gather(next, at * next.Transform, into, shell, joined);
                continue;
            }
            var turning = new Dictionary<Material, SurfaceTool>();
            Gather(next, Transform3D.Identity, turning, shell, null);
            joined.Turning.Add((at * next.Transform, name[TurnPrefix.Length], Commit(turning)));
        }
    }

    private static readonly StandardMaterial3D _plain = new();

    private static ArrayMesh Commit(Dictionary<Material, SurfaceTool> parts)
    {
        var mesh = new ArrayMesh();
        foreach (var (paint, tool) in parts)
        {
            tool.Commit(mesh);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, paint);
        }
        return mesh;
    }

    /// <summary>The same mesh with everything above a ragged line pressed down onto it.</summary>
    private static ArrayMesh Break(ArrayMesh whole)
    {
        var broken = new ArrayMesh();
        for (int i = 0; i < whole.GetSurfaceCount(); i++)
        {
            var arrays = whole.SurfaceGetArrays(i);
            var points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            for (int v = 0; v < points.Length; v++)
            {
                Vector3 p = points[v];
                float ragged = 0.5f + 0.5f * Mathf.Sin(p.X * 11.3f + 1.7f) * Mathf.Cos(p.Z * 9.1f - 0.6f);
                points[v] = new Vector3(p.X, Mathf.Min(p.Y, Mathf.Lerp(RuinLow, RuinHigh, ragged)), p.Z);
            }
            arrays[(int)Mesh.ArrayType.Vertex] = points;
            broken.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            var paint = whole.SurfaceGetMaterial(i);
            if (paint is StandardMaterial3D plain)
            {
                var burnt = (StandardMaterial3D)plain.Duplicate();
                burnt.AlbedoColor = plain.AlbedoColor.Darkened(RuinDarken);
                burnt.EmissionEnabled = false;
                paint = burnt;
            }
            broken.SurfaceSetMaterial(i, paint);
        }
        return broken;
    }

    private static void KeepTurning(Node3D part, char axis)
    {
        Vector3 start = part.RotationDegrees;
        Vector3 way = axis switch { 'X' => Vector3.Right, 'Z' => Vector3.Back, _ => Vector3.Up };
        part.Ready += () => part.CreateTween().SetLoops()
            .TweenProperty(part, "rotation_degrees", start + way * 360f, SecondsPerTurn).From(start);
    }

    private static PackedScene GetScene(string buildingId)
    {
        if (string.IsNullOrEmpty(buildingId) || _known_missing.Contains(buildingId))
            return null;
        if (_cache.TryGetValue(buildingId, out var cached))
            return cached;

        string path = string.Format(ScenePathFmt, buildingId);
        if (!ResourceLoader.Exists(path))
        {
            _known_missing.Add(buildingId);   // remember, don't re-probe every stamp
            return null;
        }
        var scene = ResourceLoader.Load<PackedScene>(path);
        if (scene != null) _cache[buildingId] = scene;
        return scene;
    }
}
