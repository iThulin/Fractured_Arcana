using Godot;
using System.Collections.Generic;

// ============================================================
// HexGridManager.GrassMarks.cs
//
// Purpose:        Keep what a tile has to say readable in a thick meadow.
//                 A tile's mark (threat, deployment, target, warning, cursor)
//                 is painted on the ground, so the blades standing on it take
//                 the same colour. Lines and signs that lie flat on the ground
//                 ask here how high they must be drawn to show.
// Layer:          System
// Collaborators:  HexTile.cs (SetTint reports every change),
//                 HexGridManager.PainterlyGrass.cs (gives each tuft its tile's number),
//                 painterly_grass.gdshader (tile_marks),
//                 HexGridManager.Vista.cs, MovementZoneRenderer.Battlefield.cs
//                 and MovementZoneRenderer.GroundMarks.cs (flat drawings)
// See:            docs/meadow_grass_addendum_v1_1_marks.md
// ============================================================

public partial class HexGridManager : Node3D
{
    // One texel per playable tile, so a mark covers exactly its own tile. Tufts carry
    // the number of the tile they stand on. 0 is no tile, for grass outside the board.
    private readonly Dictionary<Vector2I, int> _markNumbers = new();
    [NotSaved] private readonly HashSet<int> _markedTiles = new();
    private Image _markImage;
    private ImageTexture _markTexture;
    private ShaderMaterial _markMaterial;
    [NotSaved] private bool _marksChanged;

    // How much of a blade still stands close to an element's form (HexGridManager.GrassTracks.cs).
    private const float GrassLeftAroundForm = 0.3f;

    /// <summary>Numbers the board's tiles and picks up any marks they already carry. Call
    /// before the tufts are written.</summary>
    private void InitGrassMarks(ShaderMaterial material)
    {
        _markNumbers.Clear();
        _markedTiles.Clear();
        foreach (Vector2I axial in Tiles.Keys)
            _markNumbers[axial] = _markNumbers.Count + 1;

        int side = Mathf.CeilToInt(Mathf.Sqrt(_markNumbers.Count + 1f));
        _markImage = Image.CreateEmpty(side, side, false, Image.Format.Rgba8);
        _markTexture = ImageTexture.CreateFromImage(_markImage);
        _markMaterial = material;
        material.SetShaderParameter("tile_marks", _markTexture);

        foreach (TileData tile in Tiles.Values)
        {
            if (tile.TileView != null)
                SetGrassMark(tile.Axial, tile.TileView.Tint);
        }
        PushGrassMarks();
    }

    private void ClearGrassMarks()
    {
        // The material is shared, so leave it alone if another board has taken it over.
        if (_markMaterial != null && IsInstanceValid(_markMaterial)
            && _markMaterial.GetShaderParameter("tile_marks").AsGodotObject() == _markTexture)
        {
            _markMaterial.SetShaderParameter("use_tile_marks", false);
            _markMaterial.SetShaderParameter("tile_marks", default);
        }
        _markMaterial = null;
        _markTexture = null;
        _markImage = null;
        _markNumbers.Clear();
        _markedTiles.Clear();
    }

    /// <summary>The number of the tile under a tuft, given its position in the grid's own space.</summary>
    private int GrassMarkNumber(Vector3 local) => _markNumbers.GetValueOrDefault(KitAxialAt(local));

    /// <summary>The height of a flat sign in the middle of a tile, above the bumps of the
    /// ground under it and the grass around it.</summary>
    internal float FlatSignHeight(TileData tile, float radius)
    {
        if (tile.TileView == null)
            return tile.Height * HexTile.HeightStep;

        Vector3 middle = tile.TileView.GlobalPosition;
        float ground = SampleGrassSurfaceY(tile, middle.X, middle.Z);
        for (int i = 0; i < 6; i++)
        {
            Vector2 offset = Vector2.FromAngle(i * Mathf.Tau / 6f) * radius;
            ground = Mathf.Max(ground, SampleGrassSurfaceY(tile, middle.X + offset.X, middle.Z + offset.Y));
        }
        return ground + MeadowTopAt(middle.X, middle.Z);
    }

    /// <summary>How high the meadow stands around a point, for a line that has to lie on top
    /// of it. 0 where there is no grass, and in between beside a bare tile.</summary>
    internal float MeadowTopAt(float worldX, float worldZ)
    {
        if (!EnablePainterlyGrass || GrassMeshVariants == null)
            return 0f;

        bool meadow = false;
        foreach (GrassMeshVariant variant in GrassMeshVariants)
            meadow |= variant != null && variant.Mesh == null && variant.GenerateMeadowTuft;
        if (!meadow)
            return 0f;

        float grassy = 0f;
        for (int i = 0; i < 6; i++)
        {
            Vector2 offset = Vector2.FromAngle(i * Mathf.Tau / 6f) * (HexRadius * 0.5f);
            TileData tile = GetTileOrVista(KitAxialAt(ToLocal(new Vector3(worldX + offset.X, 0f, worldZ + offset.Y))));
            if (tile != null && !tile.IsBlocked && (tile.TerrainType == TileTerrainType.Grass
                || (GrassOnForest && tile.TerrainType == TileTerrainType.Forest)))
                grassy += tile.TileView?.HasForm == true ? GrassLeftAroundForm : 1f;
        }
        // The blades bend and differ in length, so most of them end well below the full height.
        return GrassBladeHeight * GrassScale * 0.75f * grassy / 6f;
    }

    /// <summary>Colours the grass on one tile like the mark on its ground. Black clears it.</summary>
    internal void SetGrassMark(Vector2I axial, Color mark)
    {
        if (_markImage == null || !_markNumbers.TryGetValue(axial, out int number))
            return;

        if (mark.R + mark.G + mark.B > 0.004f)
            _markedTiles.Add(number);
        else if (!_markedTiles.Remove(number))
            return;     // it was clear already

        int side = _markImage.GetWidth();
        _markImage.SetPixel(number % side, number / side, new Color(mark.R, mark.G, mark.B));

        // Many tiles change in one go, so send them together at the end of the frame.
        if (!_marksChanged)
        {
            _marksChanged = true;
            CallDeferred(MethodName.PushGrassMarks);
        }
    }

    private void PushGrassMarks()
    {
        _marksChanged = false;
        if (_markTexture == null)
            return;
        _markTexture.Update(_markImage);
        _markMaterial.SetShaderParameter("use_tile_marks", _markedTiles.Count > 0);
    }
}
