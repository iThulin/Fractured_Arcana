using Godot;

// ============================================================
// CampusScaffold.cs
//
// Purpose:        What a paid-up campus project looks like on the map:
//                 stakes and rope once anything is paid, poles and one
//                 deck of planks from half the price, and a second deck
//                 when it is paid in full. Drawn from boxes, around
//                 whatever mesh the building has.
// Layer:          System (campus rendering)
// Collaborators:  CampusGridManager.StampBuilding (sole caller),
//                 CampusProjects.PaidShare
// See:            docs/eternal_academy_v1.md section 8
// ============================================================

/// <summary>Builds the scaffolding around a building with an open project (see the file header).</summary>
public static class CampusScaffold
{
    /// <summary>Node name, so a re-stamp can find and replace it.</summary>
    public const string InstanceName = "CampusScaffold";

    private const float Radius = 0.94f;      // the corner of a hex of radius 1, just inside its edge
    private const float StakeHeight = 0.25f;
    private const float DeckHeight = 0.42f;

    private static StandardMaterial3D _wood;

    /// <summary>The scaffolding for this paid share, 0 to 1. Null when nothing is paid.</summary>
    public static Node3D Build(float share)
    {
        if (share <= 0f)
        {
            return null;
        }
        _wood ??= new StandardMaterial3D { AlbedoColor = UITheme.Gold.Darkened(0.45f), Roughness = 0.9f };
        int decks = share >= 1f ? 2 : share >= 0.5f ? 1 : 0;
        float height = decks == 0 ? StakeHeight : decks * DeckHeight + StakeHeight;
        var root = new Node3D { Name = InstanceName };
        for (int i = 0; i < 6; i++)
        {
            Vector3 a = Corner(i);
            Vector3 b = Corner(i + 1);
            AddBox(root, new Vector3(0.07f, height, 0.07f), a + Vector3.Up * height / 2f, 0f);
            if (decks == 0)
            {
                AddSpan(root, a, b, StakeHeight * 0.8f, 0.02f, 0.02f);   // the rope
            }
            for (int d = 1; d <= decks; d++)
            {
                AddSpan(root, a, b, d * DeckHeight, 0.04f, 0.12f);        // the planks
            }
        }
        return root;
    }

    private static Vector3 Corner(int i)
    {
        float angle = Mathf.DegToRad(60f * i);
        return new Vector3(Mathf.Cos(angle) * Radius, 0f, Mathf.Sin(angle) * Radius);
    }

    private static void AddSpan(Node3D root, Vector3 a, Vector3 b, float y, float thick, float wide)
        => AddBox(root, new Vector3(a.DistanceTo(b), thick, wide), (a + b) / 2f + Vector3.Up * y,
                  -Mathf.Atan2(b.Z - a.Z, b.X - a.X));

    private static void AddBox(Node3D root, Vector3 size, Vector3 at, float yaw)
        => root.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size, Material = _wood },
            Position = at,
            Rotation = new Vector3(0f, yaw, 0f),
        });
}
