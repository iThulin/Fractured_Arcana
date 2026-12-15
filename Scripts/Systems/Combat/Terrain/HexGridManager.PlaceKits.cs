using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// HexGridManager.PlaceKits.cs  (partial of HexGridManager)
//
// Purpose:        Place kits: the recipe features that make a
//                 battlefield read as a particular place, and their
//                 grey blockout shapes. Six features:
//
//                   path          a strip of ground from one point to
//                                 another, cleared of obstacles
//                   structure     a building, `length` by `width` tiles.
//                                 Blocks movement and sight (full cover)
//                                 and cannot be broken. Drawn as one
//                                 blockout shape over its footprint
//                   edge_walls    cliff on every tile along the board's
//                                 two long sides, and a rising mass of
//                                 rock drawn beyond them, off the board
//                   kit_line      a wall or fence run, with gaps
//                   kit_obstacle  one obstacle on one tile
//                   kit_patch     a patch of ground (a field)
//
//                 Scale: one tile is about 2 metres across, so a house
//                 is 3 tiles by 4 with 3 metre walls. A unit fights
//                 between buildings, not over them.
//
//                 Coords take `<key>_axis` / `<key>_flank` offsets from
//                 the usual token (default the board's midpoint), since
//                 the plain tokens cannot combine the two.
//
//                 The shapes are placeholders. Finished art replaces
//                 BuildStructureShape style by style; footprints and
//                 rules do not change.
// Layer:          Systems / Combat / Terrain
// Collaborators:  HexGridManager.Recipes.cs (ExecuteFeature dispatch,
//                   RunRecipeFeatures clears the lists),
//                 HexGridManager.Visuals.cs (SpawnObstacleVisuals skips
//                   structure tiles and calls SpawnPlacedStructures),
//                 Data/Maps/tp_*.json (the recipes that use them)
//                 HexGridManager.Places.cs (a place's buildings come
//                   through PlaceStructureAt, in metres)
// See:            docs/place_kits_blockout_v1.md, docs/place_first_maps_v1.md
// ============================================================

public partial class HexGridManager
{
    /// <summary>Prefix of a structure tile's ObstacleKind. Starts with "building:"
    /// so every rule that already treats a building shell as solid keeps doing so.</summary>
    public const string StructureKindPrefix = "building:kit_";

    private sealed class PlacedStructure
    {
        public string Kind = "";
        public string Style = "house";
        /// <summary>The footprint's centre, in the grid's own space (as AxialToWorld gives it).</summary>
        public Vector3 Centre;
        /// <summary>Drawn even with no tile on the board: a place's building beyond the fight.</summary>
        public bool KeepOffBoard;
        /// <summary>Height against the style's usual (PlaceBuilding.Tall).</summary>
        public float Tall = 1f;
        public float Yaw;
        public float LengthWorld;
        public float WidthWorld;
        public readonly List<Vector2I> Footprint = new();
    }

    private readonly List<PlacedStructure> _placedStructures = new();

    /// <summary>Rock drawn past the board's edge: (where, the edge tile it rises behind, how many rows out).</summary>
    private readonly List<(Vector2I coord, Vector2I edge, int row)> _kitBackdrop = new();

    /// <summary>From RunRecipeFeatures at the start of each (re)generation.</summary>
    private void ClearPlacedStructures()
    {
        _placedStructures.Clear();
        _kitBackdrop.Clear();
    }

    /// <summary>Centre-to-centre distance between neighbouring tiles.</summary>
    private float KitTileSpacing => HexRadius * Mathf.Sqrt(3f);

    // ── Coordinates ─────────────────────────────────────────────────────────

    /// <summary>A recipe coord (the usual tokens under `key`, default the board's
    /// midpoint) shifted by `key_axis` tiles along the player-enemy axis (negative =
    /// toward the player) and `key_flank` tiles across it.</summary>
    private Vector2I KitCoord(FeatureOp op, string key)
    {
        Vector2I at = CoordFromOp(op, key, GetMidpoint(PlayerLayoutAnchor, EnemyLayoutAnchor));
        int along = op.GetInt(key + "_axis", 0);
        int across = op.GetInt(key + "_flank", 0);
        return at + HexDirs[_layoutAxis] * along + HexDirs[(_layoutAxis + 2) % 6] * across;
    }

    /// <summary>The tile a point in the grid's own space falls on (the inverse of
    /// AxialToWorld), whether or not there is a tile there.</summary>
    private Vector2I KitAxialAt(Vector3 local)
    {
        float q = local.X / (HexRadius * 1.5f);
        float r = local.Z / (HexRadius * Mathf.Sqrt(3f)) - q * 0.5f;
        float x = q, z = r, y = -x - z;
        int rx = Mathf.RoundToInt(x), ry = Mathf.RoundToInt(y), rz = Mathf.RoundToInt(z);
        float dx = Mathf.Abs(rx - x), dy = Mathf.Abs(ry - y), dz = Mathf.Abs(rz - z);
        if (dx > dy && dx > dz)
            rx = -ry - rz;
        else if (dy <= dz)
            rz = -rx - ry;
        return new Vector2I(rx, rz);
    }

    // ── Features ────────────────────────────────────────────────────────────

    /// <summary>A strip of `terrain` from `start` to `goal`, `width` tiles to each
    /// side, cleared of obstacles. Water is paved over too, which makes a ford.
    /// It goes round structures. Author it after the walls it has to pass through.</summary>
    private void PaintPath(Vector2I start, Vector2I goal, int width, TileTerrainType terrain)
    {
        Vector2I current = start;
        int guard = 0;
        while (guard++ < 512)
        {
            PavePathTiles(current, width, terrain);
            if (current == goal)
                break;

            int dq = goal.X - current.X;
            int dr = goal.Y - current.Y;
            Vector2I step = current;
            if (Math.Abs(dq) > Math.Abs(dr))
                step = new Vector2I(current.X + Math.Sign(dq), current.Y);
            else if (dr != 0)
                step = new Vector2I(current.X, current.Y + Math.Sign(dr));
            if (step == current)
                break;
            current = step;
        }
    }

    private void PavePathTiles(Vector2I center, int width, TileTerrainType terrain)
    {
        foreach (var kv in Tiles)
        {
            if (Distance(center, kv.Key) > width)
                continue;
            TileData tile = kv.Value;
            if (tile == null)
                continue;
            if (tile.ObstacleKind != null && tile.ObstacleKind.StartsWith(StructureKindPrefix))
                continue;   // a road goes round a building, not through it
            ApplyTerrainType(tile, terrain);
            tile.IsWalkable = true;
            tile.MoveCost = 1;
        }
    }

    /// <summary>A building `length` tiles long from `start` along `direction` and
    /// `width` tiles wide, centred on that line. The first tile's centre sits half a
    /// tile inside the near wall.</summary>
    private void PaintStructure(Vector2I start, Vector2I direction, int length, int width, string style)
    {
        length = Math.Max(1, length);
        width = Math.Max(1, width);
        float spacing = KitTileSpacing;

        Vector3 origin = AxialToWorld(start);
        Vector3 along = AxialToWorld(start + direction) - origin;
        along.Y = 0f;
        if (along.LengthSquared() < 0.0001f)
            return;
        along = along.Normalized();

        float lengthWorld = length * spacing;
        Vector3 centre = origin + along * ((lengthWorld - spacing) * 0.5f);
        PlaceStructureAt(centre, along, lengthWorld, width * spacing, style, keepOffBoard: false);
    }

    /// <summary>A building by its centre, the direction its long side runs, and its
    /// size in metres. The footprint is every board tile whose centre lies inside
    /// that rectangle (or within a third of a tile of it), so the drawn walls and
    /// the blocked tiles agree. Reserved (spawn) tiles, water and tiles another
    /// structure holds are left out. `centre` and `along` are in the grid's own
    /// space. With `keepOffBoard` the building is drawn even when none of it is on
    /// the board (HexGridManager.Places.cs: the rest of the place).</summary>
    private void PlaceStructureAt(Vector3 centre, Vector3 along, float lengthWorld, float widthWorld,
        string style, bool keepOffBoard, float tall = 1f)
    {
        along.Y = 0f;
        if (along.LengthSquared() < 0.0001f)
            return;
        along = along.Normalized();
        float slack = KitTileSpacing * 0.3f;

        var placed = new PlacedStructure
        {
            Style = string.IsNullOrEmpty(style) ? "house" : style.Trim().ToLowerInvariant(),
            Centre = new Vector3(centre.X, 0f, centre.Z),
            KeepOffBoard = keepOffBoard,
            Tall = tall,
            Yaw = Mathf.Atan2(along.X, along.Z),         // local +Z lies along the footprint
            LengthWorld = lengthWorld,
            WidthWorld = widthWorld,
        };
        placed.Kind = $"{StructureKindPrefix}{placed.Style}_{_placedStructures.Count}";

        foreach (var kv in Tiles)
        {
            TileData tile = kv.Value;
            if (tile == null)
                continue;
            if (!InsideStructure(placed, AxialToWorld(kv.Key), slack))
                continue;

            if (IsReserved(kv.Key) || tile.IsOccupied)
                continue;
            if (tile.TerrainType == TileTerrainType.Water)
                continue;
            if (tile.ObstacleKind != null && tile.ObstacleKind.StartsWith(StructureKindPrefix))
                continue;

            tile.IsBlocked = true;
            tile.IsWalkable = false;
            tile.BlocksLineOfSight = true;
            tile.ObstacleKind = placed.Kind;
            tile.ObstacleHp = 0;                    // cannot be broken
            tile.AuthoredCover = CoverKind.None;    // full cover comes from blocking sight
            placed.Footprint.Add(kv.Key);
        }

        if (placed.Footprint.Count > 0 || keepOffBoard)
            _placedStructures.Add(placed);
    }

    /// <summary>True when a point in the grid's own space lies inside the
    /// structure's rectangle, grown by `slack` on every side.</summary>
    private static bool InsideStructure(PlacedStructure s, Vector3 point, float slack)
    {
        var along = new Vector3(Mathf.Sin(s.Yaw), 0f, Mathf.Cos(s.Yaw));
        return KitInsideRect(s.Centre, along, s.LengthWorld, s.WidthWorld, slack, point);
    }

    /// <summary>The footprint test itself: is `point` inside the rectangle centred on
    /// `centre`, `length` long along the unit direction `along` and `width` wide,
    /// grown by `slack` on every side. All in the grid's own space, heights ignored.
    /// The one place this is worked out, for the painting and for the checks.</summary>
    private static bool KitInsideRect(Vector3 centre, Vector3 along, float length, float width, float slack, Vector3 point)
    {
        var across = new Vector3(-along.Z, 0f, along.X);
        float relX = point.X - centre.X;
        float relZ = point.Z - centre.Z;
        float a = relX * along.X + relZ * along.Z;
        float b = relX * across.X + relZ * across.Z;
        return Mathf.Abs(a) <= length * 0.5f + slack && Mathf.Abs(b) <= width * 0.5f + slack;
    }

    /// <summary>Cliff along the board's two long sides: every tile with no
    /// neighbour on a flank side becomes `kind`, and `rows` of rock are drawn
    /// beyond it, off the board. With a board that is a narrow strip along the
    /// axis this is what makes a pass: there is no ground outside the walls.</summary>
    private void PaintEdgeWalls(string kind, int rows)
    {
        int[] sideDirs =
        {
            (_layoutAxis + 1) % 6, (_layoutAxis + 2) % 6,
            (_layoutAxis + 4) % 6, (_layoutAxis + 5) % 6,
        };
        Vector2I out1 = HexDirs[(_layoutAxis + 2) % 6];
        Vector2I out2 = HexDirs[(_layoutAxis + 5) % 6];
        var drawn = new HashSet<Vector2I>();

        foreach (var kv in Tiles)
        {
            bool edge = false;
            foreach (int d in sideDirs)
                if (!Tiles.ContainsKey(kv.Key + HexDirs[d]))
                { edge = true; break; }
            if (!edge)
                continue;

            for (int k = 1; k <= rows; k++)
            {
                foreach (Vector2I outward in new[] { out1, out2 })
                {
                    Vector2I beyond = kv.Key + outward * k;
                    if (!Tiles.ContainsKey(beyond) && drawn.Add(beyond))
                        _kitBackdrop.Add((beyond, kv.Key, k));
                }
            }

            TileData tile = kv.Value;
            if (tile == null || IsReserved(kv.Key) || tile.IsOccupied)
                continue;
            if (tile.ObstacleKind != null && tile.ObstacleKind.StartsWith(StructureKindPrefix))
                continue;
            ApplyObstacle(tile, kind);
        }
    }

    /// <summary>One obstacle on one tile, by catalog kind or role.</summary>
    private void PaintKitObstacle(Vector2I coord, string kind)
    {
        if (!Tiles.TryGetValue(coord, out var tile) || tile == null)
            return;
        if (IsReserved(coord) || tile.IsOccupied || tile.IsBlocked)
            return;
        if (tile.TerrainType == TileTerrainType.Water)
            return;
        ApplyObstacle(tile, kind);
    }

    // ── Blockout shapes ─────────────────────────────────────────────────────

    private static readonly Color KitPlaster = new(0.80f, 0.74f, 0.63f);
    private static readonly Color KitRoofTile = new(0.58f, 0.31f, 0.22f);
    private static readonly Color KitTimber = new(0.47f, 0.35f, 0.24f);
    private static readonly Color KitThatch = new(0.40f, 0.32f, 0.24f);
    private static readonly Color KitStone = new(0.62f, 0.60f, 0.56f);
    private static readonly Color KitStoneDark = new(0.48f, 0.47f, 0.45f);
    private static readonly Color KitSlate = new(0.33f, 0.35f, 0.42f);
    private static readonly Color KitCanvas = new(0.78f, 0.72f, 0.58f);
    private static readonly Color KitRock = new(0.44f, 0.42f, 0.40f);

    /// <summary>How far a shape's walls run below the ground, so sloping ground
    /// never shows a gap under them.</summary>
    private const float KitSink = 1.0f;

    /// <summary>From SpawnObstacleVisuals, after the per-tile placeholders.</summary>
    private void SpawnPlacedStructures()
    {
        Node parent = ObstacleParent ?? (Node)this;

        // Where the grid's (0,0) is in the world, from any tile that has a view.
        Vector3? gridOrigin = null;
        foreach (var kv in Tiles)
        {
            if (kv.Value?.TileView == null)
                continue;
            Vector3 o = kv.Value.TileView.GlobalPosition - AxialToWorld(kv.Key);
            gridOrigin = new Vector3(o.X, 0f, o.Z);
            break;
        }
        if (gridOrigin == null)
            return;

        foreach (var s in _placedStructures)
        {
            // The ground the building stands on: the highest tile it still holds.
            float baseY = float.MinValue;
            foreach (var coord in s.Footprint)
            {
                if (!Tiles.TryGetValue(coord, out var tile) || tile?.TileView == null)
                    continue;
                if (!tile.IsBlocked || tile.ObstacleKind != s.Kind)
                    continue;
                baseY = Mathf.Max(baseY, tile.TileView.GlobalPosition.Y);
            }

            Vector3 centre = gridOrigin.Value + s.Centre;
            if (baseY == float.MinValue)
            {
                if (!s.KeepOffBoard)
                    continue;   // every tile of it was cleared
                // Off the board: stand it on the out-of-bounds ground under it.
                TileData under = GetTileOrVista(KitAxialAt(s.Centre));
                if (under?.TileView == null)
                    continue;   // past the ground that was built
                baseY = SampleGrassSurfaceY(under, centre.X, centre.Z);
            }

            var root = new Node3D { Name = $"Kit_{s.Style}" };
            parent.AddChild(root);
            root.GlobalPosition = new Vector3(centre.X, baseY, centre.Z);
            root.Rotation = new Vector3(0f, s.Yaw, 0f);
            root.AddToGroup("generated_obstacle");
            // A place may bring its own wall and roof colours. Each building is a
            // shade lighter or darker, by where it stands, so a row is not one slab.
            Color wall = KitPlaster;
            Color roof = KitRoofTile;
            if (_activePlace != null && _activePlace.HasPalette)
            {
                wall = _activePlace.WallColor;
                roof = _activePlace.RoofColor;
            }
            float shade = (PlaceHash(KitAxialAt(s.Centre)) & 0xFF) / 255f - 0.5f;
            wall = shade >= 0f ? wall.Lightened(shade * 0.16f) : wall.Darkened(-shade * 0.16f);
            roof = shade >= 0f ? roof.Darkened(shade * 0.14f) : roof.Lightened(-shade * 0.14f);
            BuildStructureShape(root, s.Style, s.WidthWorld, s.LengthWorld, s.Tall, wall, roof);
        }

        SpawnBoardwalks(parent, gridOrigin.Value);
        SpawnPlaceTrees(parent);     // blockout trees on a place's woodland past the board (HexGridManager.Places.cs)
        SpawnPlaceScenery(parent);   // its fences, walls and props past the board

        foreach (var (coord, edge, row) in _kitBackdrop)
        {
            if (!Tiles.TryGetValue(edge, out var edgeTile) || edgeTile?.TileView == null)
                continue;
            Vector3 at = edgeTile.TileView.GlobalPosition + (AxialToWorld(coord) - AxialToWorld(edge));

            // Taller the further out, with a little unevenness that is the same every rebuild.
            int hash = ((coord.X * 73856093) ^ (coord.Y * 19349663)) & 7;
            float height = 6.5f + row * 1.8f + hash * 0.25f;
            float sunk = 4f;
            var mesh = new CylinderMesh
            {
                TopRadius = HexRadius * 0.96f,
                BottomRadius = HexRadius * 1.04f,
                Height = height + sunk,
                RadialSegments = 6,
            };
            mesh.Material = KitMaterial(KitRock.Darkened(0.04f * (hash % 3)));
            var prism = new MeshInstance3D
            {
                Mesh = mesh,
                RotationDegrees = new Vector3(0f, 30f, 0f),   // align to the flat-top layout
            };
            parent.AddChild(prism);
            prism.GlobalPosition = new Vector3(at.X, at.Y + height - (height + sunk) * 0.5f, at.Z);
            prism.AddToGroup("generated_obstacle");
        }
    }

    /// <summary>The placeholder for one style, sized in metres. Local +Z runs along
    /// the footprint, local Y is up from the ground the structure stands on.
    /// `width` and `length` are the footprint's.</summary>
    private void BuildStructureShape(Node3D root, string style, float width, float length,
        float tall, Color wall, Color roof)
    {
        switch (style)
        {
            case "barn":
            {
                float walls = 3.4f * tall;
                KitWalls(root, width, walls, length, Vector3.Zero, KitTimber);
                KitRoof(root, new Vector3(width * 1.1f, 2.6f, length * 1.03f), new Vector3(0f, walls + 1.3f, 0f), roof.Darkened(0.25f));
                break;
            }

            case "shed":
            {
                // An outbuilding: low timber walls and a shallow roof.
                float walls = 2.1f * tall;
                KitWalls(root, width, walls, length, Vector3.Zero, KitTimber.Lightened(0.08f));
                KitRoof(root, new Vector3(width * 1.12f, 1.1f, length * 1.05f), new Vector3(0f, walls + 0.55f, 0f), roof.Darkened(0.3f));
                break;
            }

            case "church":
            {
                KitWalls(root, width, 5.0f, length, Vector3.Zero, KitStone);
                KitRoof(root, new Vector3(width * 1.08f, 3.0f, length * 1.02f), new Vector3(0f, 5.0f + 1.5f, 0f), KitSlate);
                float tower = Mathf.Min(width * 0.8f, 4.6f);
                var towerAt = new Vector3(0f, 0f, -length * 0.5f + tower * 0.5f);
                KitWalls(root, tower, 12f, tower, towerAt, KitStone);
                KitSpire(root, tower * 0.74f, 4.0f, towerAt + new Vector3(0f, 12f + 2f, 0f), KitSlate);
                break;
            }

            case "tower":
                KitWalls(root, width * 0.92f, 9.0f, length * 0.92f, Vector3.Zero, KitStone);
                KitBox(root, new Vector3(width * 1.06f, 0.8f, length * 1.06f), new Vector3(0f, 9.4f, 0f), KitStoneDark);
                break;

            case "gatehouse":
                KitWalls(root, width, 7.0f, length, Vector3.Zero, KitStone);
                KitBox(root, new Vector3(width * 1.08f, 0.8f, length * 1.05f), new Vector3(0f, 7.4f, 0f), KitStoneDark);
                break;

            case "ruin":
            {
                // Broken walls with no roof, and two corners still standing.
                KitWalls(root, width, 1.4f, length, Vector3.Zero, KitStoneDark);
                float stub = Mathf.Min(width, length) * 0.28f;
                KitWalls(root, stub, 4.2f, stub,
                    new Vector3(width * 0.5f - stub * 0.5f, 0f, -length * 0.5f + stub * 0.5f), KitStone);
                KitWalls(root, stub, 3.0f, stub,
                    new Vector3(-width * 0.5f + stub * 0.5f, 0f, length * 0.5f - stub * 0.5f), KitStone);
                break;
            }

            case "hull":
            {
                // The upturned keel stands proud of the shallows.
                var hull = new CylinderMesh
                {
                    BottomRadius = 0.5f, TopRadius = 0.26f, Height = 1.85f,
                    RadialSegments = 12, Material = KitMaterial(KitTimber),
                };
                root.AddChild(new MeshInstance3D
                {
                    Mesh = hull, Position = Vector3.Up * 0.65f, Scale = new Vector3(width, 1f, length),
                });
                KitBox(root, new Vector3(0.28f, 0.35f, length * 0.88f), Vector3.Up * 1.57f, KitSlate);
                break;
            }

            case "orrery":
            {
                KitWalls(root, width * 0.72f, 0.8f, length * 0.72f, Vector3.Zero, KitStoneDark);
                var band = new TorusMesh { InnerRadius = 1.36f, OuterRadius = 1.49f, Material = KitMaterial(KitThatch) };
                for (int i = 0; i < 3; i++)
                    root.AddChild(new MeshInstance3D
                    {
                        Mesh = band, Position = Vector3.Up * 2.15f,
                        Rotation = new Vector3(0.4f + 0.53f * i, i * 0.97f, 0f),
                    });
                var globe = new SphereMesh { Radius = 0.68f, Height = 1.36f, Material = KitMaterial(KitSlate) };
                root.AddChild(new MeshInstance3D { Mesh = globe, Position = Vector3.Up * 2.15f });
                break;
            }

            case "siege_works":
                KitWalls(root, width * 0.85f, 2.4f, length * 0.9f, Vector3.Zero, KitTimber);
                KitWalls(root, 0.5f, 4.5f, 0.5f, Vector3.Zero, KitThatch);
                break;

            case "tent":
                KitRoof(root, new Vector3(width * 0.9f, 2.8f, length * 0.9f), new Vector3(0f, 1.4f, 0f), KitCanvas);
                break;

            default:   // "house"
            {
                float walls = 3.0f * tall;
                KitWalls(root, width, walls, length, Vector3.Zero, wall);
                KitRoof(root, new Vector3(width * 1.1f, 2.2f, length * 1.03f), new Vector3(0f, walls + 1.1f, 0f), roof);
                break;
            }
        }
    }

    private static StandardMaterial3D KitMaterial(Color color) =>
        new() { AlbedoColor = color, Roughness = 1f };

    /// <summary>A box standing on the ground at `foot` (its Y is ignored), `height`
    /// tall, with its base sunk below the ground.</summary>
    private static void KitWalls(Node3D root, float width, float height, float length, Vector3 foot, Color color)
    {
        KitBox(root, new Vector3(width, height + KitSink, length),
            new Vector3(foot.X, (height - KitSink) * 0.5f, foot.Z), color);
    }

    private static void KitBox(Node3D root, Vector3 size, Vector3 at, Color color)
    {
        var mesh = new BoxMesh { Size = size };
        mesh.Material = KitMaterial(color);
        root.AddChild(new MeshInstance3D { Mesh = mesh, Position = at });
    }

    /// <summary>A pitched roof: a triangular prism whose ridge runs along local Z.</summary>
    private static void KitRoof(Node3D root, Vector3 size, Vector3 at, Color color)
    {
        var mesh = new PrismMesh { Size = size };
        mesh.Material = KitMaterial(color);
        root.AddChild(new MeshInstance3D { Mesh = mesh, Position = at });
    }

    /// <summary>A four-sided spire.</summary>
    private static void KitSpire(Node3D root, float radius, float height, Vector3 at, Color color)
    {
        var mesh = new CylinderMesh
        {
            TopRadius = 0f,
            BottomRadius = radius,
            Height = height,
            RadialSegments = 4,
        };
        mesh.Material = KitMaterial(color);
        root.AddChild(new MeshInstance3D
        {
            Mesh = mesh,
            Position = at,
            RotationDegrees = new Vector3(0f, 45f, 0f),
        });
    }
}
