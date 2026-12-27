using Godot;
using System;

// Two independent surfaces. The boundary follows the map and its gates.
// The optional debug view can be read through scenery without stealing
// movement, targeting, ground marks or the objective border.
public partial class MovementZoneRenderer
{
    private ImmediateMesh _placeEdges;
    private ImmediateMesh _inspection;
    private int? _viewSignature;

    private ImmediateMesh MakeSurface(string name, bool throughScenery)
    {
        var mesh = new ImmediateMesh();
        AddChild(new MeshInstance3D
        {
            Name = name,
            Mesh = mesh,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                NoDepthTest = throughScenery,
                VertexColorUseAsAlbedo = true,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        return mesh;
    }

    private static bool Ground(TileData tile) => tile is { IsWalkable: true, IsBlocked: false };

    private static Vector3 Centre(HexGridManager grid, TileData tile) =>
        grid.AxialToWorld(tile.Axial) + Vector3.Up * (tile.Height * HexTile.HeightStep + 0.065f);

    private Vector3 Corner(int index)
    {
        var p = HexCorner(index % 6);
        return new Vector3(p.X, 0, p.Y);
    }

    private static void Triangle(ImmediateMesh mesh, Color colour, Vector3 a, Vector3 b, Vector3 c)
    {
        mesh.SurfaceSetColor(colour);
        mesh.SurfaceAddVertex(a);
        mesh.SurfaceAddVertex(b);
        mesh.SurfaceAddVertex(c);
    }

    private void Band(ImmediateMesh mesh, Vector3 centre, int edge, float outer, float inner, Color colour)
    {
        Vector3 a = Corner(edge), b = Corner(edge + 1);
        Triangle(mesh, colour, centre + a * outer, centre + b * outer, centre + a * inner);
        if (inner > 0)
            Triangle(mesh, colour, centre + b * outer, centre + b * inner, centre + a * inner);
    }

    private void Ring(ImmediateMesh mesh, Vector3 centre, float outer, float inner, Color colour)
    {
        for (int i = 0; i < 6; i++)
            Band(mesh, centre, i, outer, inner, colour);
    }

    internal void DrawPlaceEdges(HexGridManager grid)
    {
        _placeEdges?.ClearSurfaces();
        if (string.IsNullOrEmpty(grid.ActiveFightId))
            return;
        _placeEdges ??= MakeSurface("PlaceEdges", false);
        _placeEdges.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        foreach (var (c, tile) in grid.Tiles)
        {
            if (!Ground(tile))
                continue;
            Vector3 centre = Centre(grid, tile);
            for (int d = 0; d < 6; d++)
            {
                var neighbour = grid.GetTile(c + HexDirs[d]);
                int edge = EdgeForDir[d];
                bool closed = !Ground(neighbour) || (grid.BlockMovementAtCliffs && grid.IsCliff(tile, neighbour));
                if (!closed && neighbour.Height <= tile.Height)
                    continue;

                Vector3 a = Corner(edge), b = Corner(edge + 1);
                // Tall grass would cover a line on the ground, so lay it on the grass there.
                Vector3 middle = grid.ToGlobal(centre + (a + b) * 0.45f);
                Vector3 at = centre + Vector3.Up * grid.MeadowTopAt(middle.X, middle.Z);
                if (closed)
                {
                    Band(_placeEdges, at, edge, 0.995f, 0.90f, UITheme.GroundMarkInk);
                    Band(_placeEdges, at, edge, 0.90f, 0.86f, UITheme.GroundMarkHalo);
                }
                else
                {
                    // A small uphill wedge marks a traversable change of level.
                    Triangle(_placeEdges, UITheme.GroundMarkHalo, at + (a + b) * 0.45f,
                        at + a * 0.48f + b * 0.16f, at + b * 0.48f + a * 0.16f);
                }
            }
        }
        _placeEdges.SurfaceEnd();
        _viewSignature = null;
    }

    internal void DrawPlaytestView(HexGridManager grid, Key view, Vector2I? eye, Func<Unit, bool> posted)
    {
        if (view == Key.None)
        {
            _inspection?.ClearSurfaces();
            _viewSignature = null;
            return;
        }
        var hash = new HashCode();
        hash.Add(view);
        hash.Add(eye);
        int low = int.MaxValue, high = int.MinValue;
        foreach (var tile in grid.Tiles.Values)
        {
            hash.Add(tile.IsWalkable);
            hash.Add(tile.IsBlocked);
            hash.Add(tile.BlocksLineOfSight);
            hash.Add(tile.Height);
            hash.Add(tile.IsHazardous);
            hash.Add(tile.Occupant);
            if (Ground(tile))
            {
                low = Math.Min(low, tile.Height);
                high = Math.Max(high, tile.Height);
            }
        }
        int signature = hash.ToHashCode();
        if (_viewSignature == signature)
            return;
        _viewSignature = signature;
        _inspection ??= MakeSurface("PlaytestView", true);
        _inspection.ClearSurfaces();
        bool drawing = false;
        foreach (var (c, tile) in grid.Tiles)
        {
            Unit unit = tile.Occupant;
            if (!Ground(tile) || (view == Key.F7 && unit?.TeamId != 1))
                continue;
            if (view == Key.F6 && (!eye.HasValue || (c != eye.Value && !grid.HasLineOfSight(eye.Value, c))))
                continue;
            if (!drawing)
            {
                _inspection.SurfaceBegin(Mesh.PrimitiveType.Triangles);
                drawing = true;
            }
            Vector3 centre = Centre(grid, tile);
            if (view == Key.F7)
            {
                Ring(_inspection, centre, 0.92f, 0.69f, EnemyColor);
                if (posted(unit))
                    Ring(_inspection, centre, 0.58f, 0.44f, ObjectiveColor);
            }
            else if (view == Key.F5)
            {
                float h = (tile.Height - low) / (float)Math.Max(1, high - low);
                Ring(_inspection, centre, 0.81f, 0, new Color(UITheme.VioletDim.Lerp(UITheme.TextPrimary, h), 0.68f));
            }
            else if (view == Key.F6)
            {
                Ring(_inspection, centre, 0.86f, 0, new Color(PlayerColor, 0.34f));
                if (c == eye.Value)
                    Ring(_inspection, centre, 0.97f, 0.78f, ObjectiveColor);
            }
            else
            {
                if (unit?.IsMapObject == true || unit?.IsObjectiveWard == true)
                {
                    Ring(_inspection, centre, 0.7f, 0.5f, ObjectiveColor);
                    continue;
                }
                Ring(_inspection, centre, 0.82f, 0, new Color(PlayerColor, 0.32f));
                if (tile.IsHazardous)
                    Ring(_inspection, centre, 0.31f, 0, UITheme.Danger);
                for (int d = 0; d < 6; d++)
                {
                    Vector2I n = c + HexDirs[d];
                    if (!Ground(grid.GetTile(n)) || !grid.StepLegal(c, n))
                    {
                        Band(_inspection, centre, EdgeForDir[d], 0.98f, 0.91f, UITheme.GroundMarkInk);
                        Band(_inspection, centre, EdgeForDir[d], 0.91f, 0.85f, UITheme.GroundMarkHalo);
                    }
                }
            }
        }
        if (drawing)
            _inspection.SurfaceEnd();
    }
}
