using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// CampusMonuments.cs
//
// Purpose:        What the guild has earned, on the campus itself: the
//                 six plinths and what the shards raised on them, the
//                 honor at each building, the last three timelines'
//                 tablets, and the strips between connected places.
//                 Built from plain shapes, with no collision, so nothing
//                 here can block the way or a click.
// Layer:          System (campus rendering)
// Collaborators:  CampusGridManager.DressHonors (sole caller),
//                 CampusHonors.cs, CampusLinks.cs, Pinnacles.cs
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

/// <summary>Builds the campus's monuments (see the file header). Stateless.</summary>
public static class CampusMonuments
{
    private const float FrontEdge = 0.80f;   // inside a hex of radius 1, clear of the hall on it
    private const int TurnSeconds = 12;

    // ── The plinths ──────────────────────────────────────────────────────

    /// <summary>A plinth, bare until the guild holds the shard.</summary>
    public static Node3D Plinth(string shard, bool held, bool label)
    {
        var root = new Node3D { Name = $"Plinth_{shard}" };
        var stone = Paint(UITheme.TextDim);
        AddCylinder(root, 0.42f, 0.16f, new Vector3(0f, 0.08f, 0f), stone);
        AddCylinder(root, 0.30f, 0.34f, new Vector3(0f, 0.33f, 0f), stone);
        if (!held)
        {
            return root;
        }
        Color color = SchoolColors.GetBorderColor(SchoolOf(shard));
        var bright = Paint(color, glows: true);
        var metal = Paint(UITheme.GoldDim);
        const float top = 0.50f;
        switch (shard)
        {
            case Pinnacles.Athenaeum:   // a folio that turns
                var folio = new Node3D { Position = new Vector3(0f, top + 0.35f, 0f) };
                root.AddChild(folio);
                AddBox(folio, new Vector3(0.30f, 0.03f, 0.36f), new Vector3(-0.14f, 0f, 0f), bright, new Vector3(0f, 0f, -14f));
                AddBox(folio, new Vector3(0.30f, 0.03f, 0.36f), new Vector3(0.14f, 0f, 0f), bright, new Vector3(0f, 0f, 14f));
                Turn(folio, "rotation_degrees:y");
                break;
            case Pinnacles.Oathhall:   // paired banners
                foreach (float x in new[] { -0.17f, 0.17f })
                {
                    AddBox(root, new Vector3(0.03f, 0.80f, 0.03f), new Vector3(x, top + 0.40f, 0f), metal);
                    AddBox(root, new Vector3(0.20f, 0.50f, 0.02f), new Vector3(x, top + 0.52f, 0.03f), bright);
                }
                break;
            case Pinnacles.Ossuary:   // memorial lamps
                for (int i = 0; i < 5; i++)
                {
                    float a = Mathf.Tau * i / 5f;
                    AddBox(root, new Vector3(0.08f, 0.16f, 0.08f), new Vector3(Mathf.Cos(a) * 0.20f, top + 0.08f, Mathf.Sin(a) * 0.20f), bright);
                }
                AddBox(root, new Vector3(0.14f, 0.44f, 0.10f), new Vector3(0f, top + 0.22f, 0f), stone);
                break;
            case Pinnacles.StilledHour:   // a pendulum that hangs to one side and does not move
                AddBox(root, new Vector3(0.05f, 0.80f, 0.05f), new Vector3(-0.22f, top + 0.40f, 0f), metal);
                AddBox(root, new Vector3(0.05f, 0.80f, 0.05f), new Vector3(0.22f, top + 0.40f, 0f), metal);
                AddBox(root, new Vector3(0.49f, 0.05f, 0.05f), new Vector3(0f, top + 0.80f, 0f), metal);
                AddBox(root, new Vector3(0.02f, 0.50f, 0.02f), new Vector3(0.09f, top + 0.55f, 0f), metal, new Vector3(0f, 0f, 20f));
                AddBox(root, new Vector3(0.14f, 0.14f, 0.05f), new Vector3(0.17f, top + 0.30f, 0f), bright);
                break;
            case Pinnacles.PatternFoundry:   // a flywheel
                AddBox(root, new Vector3(0.06f, 0.40f, 0.20f), new Vector3(0f, top + 0.20f, 0f), metal);
                var wheel = new Node3D { Position = new Vector3(0f, top + 0.40f, 0.12f) };
                root.AddChild(wheel);
                wheel.AddChild(new MeshInstance3D
                {
                    Mesh = new TorusMesh { InnerRadius = 0.22f, OuterRadius = 0.30f, Rings = 12, RingSegments = 6, Material = bright },
                    RotationDegrees = new Vector3(90f, 0f, 0f),
                });
                AddBox(wheel, new Vector3(0.50f, 0.04f, 0.04f), Vector3.Zero, bright);
                AddBox(wheel, new Vector3(0.04f, 0.50f, 0.04f), Vector3.Zero, bright);
                Turn(wheel, "rotation_degrees:z");
                break;
            default:   // the Hearth's four flames
                foreach (var (x, z) in new[] { (-0.14f, -0.14f), (0.14f, -0.14f), (-0.14f, 0.14f), (0.14f, 0.14f) })
                {
                    root.AddChild(new MeshInstance3D
                    {
                        Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.09f, Height = 0.36f, RadialSegments = 6, Material = bright },
                        Position = new Vector3(x, top + 0.18f, z),
                    });
                }
                break;
        }
        if (label)
        {
            root.AddChild(new Label3D
            {
                Text = Pinnacles.NameOf(shard),
                FontSize = UITheme.Label3DPlaceName,
                OutlineSize = UITheme.Label3DOutlineSize,
                OutlineModulate = UITheme.Label3DOutline,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                PixelSize = 0.009f,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
                Position = new Vector3(0f, 1.65f, 0f),
                Modulate = color,
            });
        }
        return root;
    }

    private static CardSchool SchoolOf(string shard) => shard switch
    {
        Pinnacles.Athenaeum => CardSchool.Arcanist,
        Pinnacles.Oathhall => CardSchool.Enchanter,
        Pinnacles.Ossuary => CardSchool.Necromancer,
        Pinnacles.StilledHour => CardSchool.Chronomancer,
        Pinnacles.PatternFoundry => CardSchool.Tinker,
        _ => CardSchool.Elementalist,
    };

    // ── Honors at a building ─────────────────────────────────────────────

    /// <summary>The honor that stands at a building, at the front of its tile.</summary>
    public static Node3D Honor(CampusHonors.Honor h)
    {
        var root = new Node3D { Name = "CampusHonor" };
        var wood = Paint(UITheme.CampusTableWood);
        var gold = Paint(UITheme.Gold);
        if (h.Key.StartsWith(CampusHonors.Trim, StringComparison.Ordinal))
        {
            Color school = SchoolColors.GetBorderColor(Enum.TryParse(h.Detail, true, out CardSchool s) ? s : CardSchool.Adept);
            root.AddChild(new MeshInstance3D   // six sides, so it follows the tile
            {
                Mesh = new TorusMesh { InnerRadius = 0.86f, OuterRadius = 0.92f, Rings = 6, RingSegments = 4, Material = Paint(school) },
                Position = new Vector3(0f, 0.05f, 0f),
            });
            return root;
        }
        if (h.Key.StartsWith(CampusHonors.Seam, StringComparison.Ordinal))
        {
            for (int i = 0; i < 6; i++)
            {
                AddBox(root, new Vector3(0.17f, 0.03f, 0.05f), new Vector3(-0.38f + i * 0.15f, 0.04f, FrontEdge - 0.06f), gold, new Vector3(0f, i % 2 == 0 ? 32f : -32f, 0f));
            }
            return root;
        }
        root.Position = new Vector3(0.42f, 0f, FrontEdge - 0.22f);
        if (h.Key.StartsWith(CampusHonors.Keepsake, StringComparison.Ordinal))
        {
            AddBox(root, new Vector3(0.16f, 0.22f, 0.16f), new Vector3(0f, 0.11f, 0f), Paint(UITheme.TextDim));
            switch (h.Kind)
            {
                case "manuscript":
                    AddBox(root, new Vector3(0.20f, 0.04f, 0.15f), new Vector3(0f, 0.25f, 0f), Paint(UITheme.TextPrimary), new Vector3(12f, 0f, 0f));
                    break;
                case "tool":
                    AddBox(root, new Vector3(0.03f, 0.22f, 0.03f), new Vector3(0f, 0.33f, 0f), wood);
                    AddBox(root, new Vector3(0.14f, 0.06f, 0.06f), new Vector3(0f, 0.44f, 0f), gold);
                    break;
                case "memorial":
                    AddBox(root, new Vector3(0.12f, 0.30f, 0.05f), new Vector3(0f, 0.37f, 0f), Paint(UITheme.TextSecondary));
                    break;
                default:
                    AddBox(root, new Vector3(0.22f, 0.28f, 0.03f), new Vector3(0f, 0.36f, 0f), gold);
                    AddBox(root, new Vector3(0.16f, 0.22f, 0.02f), new Vector3(0f, 0.36f, 0.015f), wood);
                    break;
            }
            return root;
        }
        bool banner = h.Key == CampusHonors.Banner;
        AddBox(root, new Vector3(0.03f, 0.90f, 0.03f), new Vector3(0f, 0.45f, 0f), wood);
        AddBox(root, banner ? new Vector3(0.26f, 0.44f, 0.02f) : new Vector3(0.36f, 0.16f, 0.02f),
               banner ? new Vector3(0.14f, 0.66f, 0f) : new Vector3(0.19f, 0.80f, 0f), banner ? gold : Paint(UITheme.Violet));
        return root;
    }

    /// <summary>Up to three standing tablets, for the Grand Hall's tile.</summary>
    public static Node3D Tablets(int count)
    {
        var root = new Node3D { Name = "CampusTablets" };
        for (int i = 0; i < Math.Min(3, count); i++)
        {
            AddBox(root, new Vector3(0.14f, 0.30f, 0.05f), new Vector3(-0.60f + i * 0.19f, 0.15f, FrontEdge - 0.22f + i * 0.04f), Paint(UITheme.TextSecondary));
        }
        return root;
    }

    // ── Connections ──────────────────────────────────────────────────────

    /// <summary>A strip on the ground between two places: lit while the connection works, dull while it sleeps.</summary>
    public static Node3D Strip(Vector3 from, Vector3 to, bool lit)
    {
        var root = new Node3D { Name = "CampusLinkStrip" };
        Vector3 along = to - from;
        AddBox(root, new Vector3(along.Length(), 0.02f, lit ? 0.12f : 0.07f), (from + to) / 2f + Vector3.Up * 0.05f,
               lit ? Paint(UITheme.Gold, glows: true) : Paint(UITheme.TextDim), new Vector3(0f, -Mathf.RadToDeg(Mathf.Atan2(along.Z, along.X)), 0f));
        return root;
    }

    // ── Shapes ───────────────────────────────────────────────────────────

    private static StandardMaterial3D Paint(Color color, bool glows = false) => new()
    {
        AlbedoColor = color,
        Roughness = 0.85f,
        EmissionEnabled = glows,
        Emission = glows ? color : Colors.Black,
        EmissionEnergyMultiplier = 0.6f,
    };

    private static void AddBox(Node3D root, Vector3 size, Vector3 at, Material paint, Vector3 turned = default)
        => root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = paint }, Position = at, RotationDegrees = turned });

    private static void AddCylinder(Node3D root, float radius, float height, Vector3 at, Material paint)
        => root.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = height, RadialSegments = 6, Material = paint },
            Position = at,
        });

    private static void Turn(Node3D node, string property)
        => node.Ready += () => node.CreateTween().SetLoops().TweenProperty(node, property, 360f, TurnSeconds).From(0f);
}
