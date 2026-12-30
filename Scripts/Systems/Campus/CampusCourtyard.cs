using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CampusCourtyard.cs
//
// Purpose:        What the grounds show once all six landmarks are
//                 restored: a long table laid for twenty-seven on open
//                 ground near the middle of the campus, with the names
//                 on its three empty chairs, and a warm lamp at each
//                 landmark. It is scenery: the ground under the table
//                 can still be built on, and the table then moves.
//
//                 Plain shapes stand in for finished art.
// Layer:          Scene dressing (campus)
// Collaborators:  CampusGridManager.LoadLandmarks (calls it),
//                 AcademyWakes.cs (the names), UITheme (the colours)
// See:            docs/eternal_academy_v1.md section 14
// ============================================================

/// <summary>Builds the courtyard table and the lamps (see the file header).</summary>
public static class CampusCourtyard
{
    public const string TableName = "CourtyardTable";
    public const string LampName = "LandmarkLamp";
    public const string Title = "The Twenty-Seven Places";
    private const int PlacesASide = 13;   // and one at the head

    /// <summary>A lamp over a landmark's tile. The reach is in world units, which the grounds' own scale
    /// does not shrink.</summary>
    public static void Light(Node3D tile)
        => tile.AddChild(new OmniLight3D
        {
            Name = LampName,
            Position = new Vector3(0f, 1.6f, 0.6f),
            LightColor = UITheme.CampusLampLight,
            LightEnergy = 0.35f,
            OmniRange = 0.6f,
            ShadowEnabled = false,
        });

    /// <summary>Set the table on a tile, under its title and the names given to the chairs.</summary>
    public static void SetTable(Node3D tile, bool label)
    {
        var root = new Node3D { Name = TableName };
        root.AddChild(Block(new Vector3(1.40f, 0.05f, 0.26f), new Vector3(0f, 0.26f, 0f), UITheme.CampusTableWood));
        root.AddChild(Block(new Vector3(1.30f, 0.24f, 0.08f), new Vector3(0f, 0.12f, 0f), UITheme.CampusTableWood));

        // The three empty chairs sit together at the foot of one side.
        var taken = new List<Vector3> { new(-0.80f, 0.12f, 0f) };
        var empty = new List<Vector3>();
        for (int i = 0; i < PlacesASide; i++)
        {
            float x = -0.63f + i * 0.105f;
            taken.Add(new Vector3(x, 0.12f, -0.23f));
            (i >= PlacesASide - AcademyWakes.ChairCount ? empty : taken).Add(new Vector3(x, 0.12f, 0.23f));
        }
        root.AddChild(Chairs(taken, UITheme.CampusTableWood));
        root.AddChild(Chairs(empty, UITheme.Gold));

        if (label)
        {
            var names = Enumerable.Range(0, AcademyWakes.ChairCount)
                .Select(i => AcademyWakes.Chair(SaveManager.ActiveSave, i)).Where(n => n != "").ToList();
            root.AddChild(new Label3D
            {
                Text = names.Count == 0 ? Title : $"{Title}\n{string.Join("  ·  ", names)}",
                FontSize = UITheme.Label3DPlaceName,
                OutlineSize = UITheme.Label3DOutlineSize,
                OutlineModulate = UITheme.Label3DOutline,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                PixelSize = 0.009f,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
                Position = new Vector3(0f, 1f, -0.35f),   // low, because the table is: at a hall's height it reads as the name of the hall behind
                Modulate = UITheme.LandmarkTintRestored,
            });
        }
        tile.AddChild(root);
    }

    private static MeshInstance3D Block(Vector3 size, Vector3 at, Color color) => new()
    {
        Mesh = new BoxMesh { Size = size, Material = new StandardMaterial3D { AlbedoColor = color } },
        Position = at,
    };

    private static MultiMeshInstance3D Chairs(List<Vector3> at, Color color)
    {
        var chairs = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new BoxMesh { Size = new Vector3(0.07f, 0.24f, 0.07f), Material = new StandardMaterial3D { AlbedoColor = color } },
            InstanceCount = at.Count,
        };
        for (int i = 0; i < at.Count; i++)
        {
            chairs.SetInstanceTransform(i, new Transform3D(Basis.Identity, at[i]));
        }
        return new MultiMeshInstance3D { Multimesh = chairs };
    }
}
