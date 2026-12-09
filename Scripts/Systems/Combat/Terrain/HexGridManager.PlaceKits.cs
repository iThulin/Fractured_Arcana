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
// See:            docs/place_kits_blockout_v1.md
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
        /// <summary>First tile of the footprint's centre line.</summary>
        public Vector2I Start;
        /// <summary>Offset from Start's world position to the footprint's centre.</summary>
        public Vector3 CentreOffset;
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
    /// `width` tiles wide, centred on that line. The footprint is every tile whose
    /// centre lies inside that rectangle (or within a third of a tile of it), so the
    /// drawn walls and the blocked tiles agree. Reserved (spawn) tiles, water and
    /// tiles another structure holds are left out.</summary>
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
        var across = new Vector3(-along.Z, 0f, along.X);

        float lengthWorld = length * spacing;
        float widthWorld = width * spacing;
        float slack = spacing * 0.3f;
        float nearEnd = -spacing * 0.5f;                 // the first tile's centre sits half a tile in
        float farEnd = lengthWorld - spacing * 0.5f;

        var placed = new PlacedStructure
        {
            Style = string.IsNullOrEmpty(style) ? "house" : style.Trim().ToLowerInvariant(),
            Start = start,
            CentreOffset = along * ((nearEnd + farEnd) * 0.5f),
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
            Vector3 rel = AxialToWorld(kv.Key) - origin;
            float a = rel.X * along.X + rel.Z * along.Z;
            float b = rel.X * across.X + rel.Z * across.Z;
            if (a < nearEnd - slack || a > farEnd + slack || Mathf.Abs(b) > widthWorld * 0.5f + slack)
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

        if (placed.Footprint.Count > 0)
            _placedStructures.Add(placed);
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

        foreach (var s in _placedStructures)
        {
            // The ground the building stands on: the highest tile it still holds.
            float baseY = float.MinValue;
            Vector3? anchor = null;
            foreach (var coord in s.Footprint)
            {
                if (!Tiles.TryGetValue(coord, out var tile) || tile?.TileView == null)
                    continue;
                if (!tile.IsBlocked || tile.ObstacleKind != s.Kind)
                    continue;
                Vector3 p = tile.TileView.GlobalPosition;
                baseY = Mathf.Max(baseY, p.Y);
                anchor ??= p - AxialToWorld(coord);   // where the grid's (0,0) is in the world
            }
            if (anchor == null)
                continue;   // every tile of it was cleared

            Vector3 centre = anchor.Value + AxialToWorld(s.Start) + s.CentreOffset;
            var root = new Node3D { Name = $"Kit_{s.Style}" };
            parent.AddChild(root);
            root.GlobalPosition = new Vector3(centre.X, baseY, centre.Z);
            root.Rotation = new Vector3(0f, s.Yaw, 0f);
            root.AddToGroup("generated_obstacle");
            BuildStructureShape(root, s.Style, s.WidthWorld, s.LengthWorld);
        }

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
    private void BuildStructureShape(Node3D root, string style, float width, float length)
    {
        switch (style)
        {
            case "barn":
                KitWalls(root, width, 3.4f, length, Vector3.Zero, KitTimber);
                KitRoof(root, new Vector3(width * 1.1f, 2.6f, length * 1.03f), new Vector3(0f, 3.4f + 1.3f, 0f), KitThatch);
                break;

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

            case "siege_works":
                KitWalls(root, width * 0.85f, 2.4f, length * 0.9f, Vector3.Zero, KitTimber);
                KitWalls(root, 0.5f, 4.5f, 0.5f, Vector3.Zero, KitThatch);
                break;

            case "tent":
                KitRoof(root, new Vector3(width * 0.9f, 2.8f, length * 0.9f), new Vector3(0f, 1.4f, 0f), KitCanvas);
                break;

            default:   // "house"
                KitWalls(root, width, 3.0f, length, Vector3.Zero, KitPlaster);
                KitRoof(root, new Vector3(width * 1.1f, 2.2f, length * 1.03f), new Vector3(0f, 3.0f + 1.1f, 0f), KitRoofTile);
                break;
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
