using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// HexGridManager.Meadow.cs  (partial of HexGridManager)
//
// Purpose:        The meadow pattern: how thick the grass is at every point of
//                 the map, from bare earth (0) to lush (1). It is one pattern
//                 for the board and everything around it. The grass clumps,
//                 flowers, rocks, canopy and the painted ground all read it, so
//                 they agree about where the thick and the bare patches are.
// Layer:          System (combat terrain, visuals only, no rules)
// Collaborators:  HexGridManager.PainterlyGrass.cs (places clumps by it and
//                 paints the shade under each one), the Flowers, Rocks and
//                 Canopy partials (bias by it), terrain_splat.gdshader (the
//                 meadow group colours the ground from the texture made here)
// See:            docs/grass_clumps_v1.md
// ============================================================

public partial class HexGridManager : Node3D
{
    [ExportGroup("Meadow")]

    /// <summary>Share of the board's grassland that carries grass. The rest is bare earth with the odd tuft.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")] public float MeadowCover = 0.7f;

    /// <summary>Size of the thick and the bare patches, in world units. A tile is about 2.7 across.</summary>
    [Export(PropertyHint.Range, "2,20,0.5")] public float MeadowPatchSize = 7f;

    /// <summary>How gradually thick grass thins out into bare ground. 0 = a hard edge, 1 = barely any contrast between patches.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")] public float MeadowPatchSoftness = 0.45f;

    // Samples of the pattern along one side of the map, and ground texels per sample.
    // The pattern changes slowly. The shade under a clump needs the finer grid.
    private const int MeadowCells = 256;
    private const int MeadowTexelsPerCell = 4;
    private const int MeadowTexels = MeadowCells * MeadowTexelsPerCell;

    private readonly float[] _meadow = new float[MeadowCells * MeadowCells];
    private Vector2 _meadowCorner;
    private float _meadowExtent;                 // world units along one side, 0 = no pattern yet
    private byte[] _meadowPaint;                 // two bytes a texel: thickness, shade under clumps
    private ImageTexture _meadowTexture;

    /// <summary>How thick the grass is at a world point, 0 bare to 1 lush.</summary>
    private float MeadowAt(float worldX, float worldZ)
    {
        if (_meadowExtent <= 0f)
            return 1f;

        float scale = MeadowCells / _meadowExtent;
        float x = Mathf.Clamp((worldX - _meadowCorner.X) * scale - 0.5f, 0f, MeadowCells - 1.001f);
        float z = Mathf.Clamp((worldZ - _meadowCorner.Y) * scale - 0.5f, 0f, MeadowCells - 1.001f);
        int ix = (int)x, iz = (int)z;
        float fx = x - ix, fz = z - iz;
        int i = iz * MeadowCells + ix;
        return Mathf.Lerp(
            Mathf.Lerp(_meadow[i], _meadow[i + 1], fx),
            Mathf.Lerp(_meadow[i + MeadowCells], _meadow[i + MeadowCells + 1], fx), fz);
    }

    /// <summary>
    /// Works out the pattern for this map and hands its texture to the ground material.
    /// Runs before the tile meshes are built, because each tile copies the material.
    /// </summary>
    private void PrepareMeadow()
    {
        bool outdoors = !InteriorActive && Tiles.Count > 0;
        if (outdoors)
            BuildMeadowPattern();
        else
            _meadowExtent = 0f;

        ShaderMaterial ground = UseTerrainTextures ? GetTerrainMaterialTemplate() : null;
        if (ground == null)
            return;

        // Without grass the ground keeps its plain colours.
        bool painted = outdoors && EnablePainterlyGrass;
        ground.SetShaderParameter("use_meadow", painted);
        if (!painted)
            return;
        ground.SetShaderParameter("meadow_map", _meadowTexture);
        ground.SetShaderParameter("meadow_corner", _meadowCorner);
        ground.SetShaderParameter("meadow_extent", _meadowExtent);
    }

    private void BuildMeadowPattern()
    {
        var low = new Vector2(float.MaxValue, float.MaxValue);
        var high = -low;
        foreach (var tiles in new[] { Tiles, VistaTiles })
        {
            foreach (Vector2I axial in tiles.Keys)
            {
                Vector3 p = AxialToWorld(axial);
                low = low.Min(new Vector2(p.X, p.Z));
                high = high.Max(new Vector2(p.X, p.Z));
            }
        }
        Vector2 middle = (low + high) * 0.5f;
        _meadowExtent = Mathf.Max(high.X - low.X, high.Y - low.Y) + HexRadius * 4f;
        _meadowCorner = middle - Vector2.One * (_meadowExtent * 0.5f);

        // Two sizes of noise: the patches, and a finer one that breaks up their edges.
        var patches = new FastNoiseLite
        {
            Seed = unchecked(MapSeed ^ 0x13577531),
            Frequency = 0.55f / Mathf.Max(MeadowPatchSize, 0.5f),
            NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth
        };
        var edges = new FastNoiseLite
        {
            Seed = unchecked(MapSeed ^ 0x2B7E1516),
            Frequency = 2f / Mathf.Max(MeadowPatchSize, 0.5f),
            NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth
        };

        float cell = _meadowExtent / MeadowCells;
        var onBoard = new List<float>();
        for (int z = 0; z < MeadowCells; z++)
        {
            for (int x = 0; x < MeadowCells; x++)
            {
                var p = _meadowCorner + new Vector2(x + 0.5f, z + 0.5f) * cell;
                float n = patches.GetNoise2D(p.X, p.Y) + edges.GetNoise2D(p.X, p.Y) * 0.35f;
                _meadow[z * MeadowCells + x] = n;
                if (Tiles.ContainsKey(NearestAxial(p)))
                    onBoard.Add(n);
            }
        }

        // The board's own samples set the level, so MeadowCover is the real share of
        // covered ground on every map, not an average over many seeds.
        onBoard.Sort();
        float At(float share) => onBoard[Mathf.Clamp((int)(share * onBoard.Count), 0, onBoard.Count - 1)];
        float densityShift = DensityPreset switch
        {
            MapDensityPreset.Sparse => -0.25f,
            MapDensityPreset.Dense => 0.15f,
            MapDensityPreset.Wild => 0.25f,
            _ => 0f
        };
        float edge = At(1f - Mathf.Clamp(MeadowCover + densityShift, 0f, 1f));
        float soft = Mathf.Max((At(0.95f) - At(0.05f)) * 0.5f * MeadowPatchSoftness, 0.001f);

        for (int i = 0; i < _meadow.Length; i++)
            _meadow[i] = Mathf.SmoothStep(edge - soft, edge + soft, _meadow[i]);

        ClearMeadowAroundObstacles(cell);
        PaintMeadowThickness();
        UploadMeadowPaint();
    }

    /// <summary>Wears the ground bare under whatever stands on a blocked tile, in a soft round patch.</summary>
    private void ClearMeadowAroundObstacles(float cell)
    {
        float apothem = HexRadius * 0.8660254f;
        foreach (TileData tile in Tiles.Values)
        {
            if (!tile.IsBlocked)
                continue;

            Vector3 centre = AxialToWorld(tile.Axial);
            var at = (new Vector2(centre.X, centre.Z) - _meadowCorner) / cell - Vector2.One * 0.5f;
            int reach = Mathf.CeilToInt(HexRadius / cell);
            for (int z = Math.Max((int)at.Y - reach, 0); z <= Math.Min((int)at.Y + reach, MeadowCells - 1); z++)
                for (int x = Math.Max((int)at.X - reach, 0); x <= Math.Min((int)at.X + reach, MeadowCells - 1); x++)
                    _meadow[z * MeadowCells + x] *= Mathf.SmoothStep(0.45f, 1.05f, at.DistanceTo(new Vector2(x, z)) * cell / apothem);
        }
    }

    private void PaintMeadowThickness()
    {
        _meadowPaint ??= new byte[MeadowTexels * MeadowTexels * 2];
        float texel = _meadowExtent / MeadowTexels;
        for (int z = 0; z < MeadowTexels; z++)
        {
            for (int x = 0; x < MeadowTexels; x++)
            {
                int i = (z * MeadowTexels + x) * 2;
                float thick = MeadowAt(_meadowCorner.X + (x + 0.5f) * texel, _meadowCorner.Y + (z + 0.5f) * texel);
                _meadowPaint[i] = (byte)(thick * 255f);
                _meadowPaint[i + 1] = 0;
            }
        }
    }

    /// <summary>Darkens the ground under one clump, full at its middle and gone at the radius.</summary>
    private void PaintClumpShade(float worldX, float worldZ, float radius)
    {
        float scale = MeadowTexels / _meadowExtent;
        float cx = (worldX - _meadowCorner.X) * scale - 0.5f;
        float cz = (worldZ - _meadowCorner.Y) * scale - 0.5f;
        float r = Mathf.Max(radius * scale, 0.5f);

        for (int z = Math.Max(Mathf.FloorToInt(cz - r), 0); z <= Math.Min(Mathf.CeilToInt(cz + r), MeadowTexels - 1); z++)
        {
            for (int x = Math.Max(Mathf.FloorToInt(cx - r), 0); x <= Math.Min(Mathf.CeilToInt(cx + r), MeadowTexels - 1); x++)
            {
                float d = ((x - cx) * (x - cx) + (z - cz) * (z - cz)) / (r * r);
                if (d >= 1f)
                    continue;
                int i = (z * MeadowTexels + x) * 2 + 1;
                float shade = 1f - d;
                _meadowPaint[i] = Math.Max(_meadowPaint[i], (byte)(shade * shade * (3f - 2f * shade) * 255f));
            }
        }
    }

    /// <summary>Sends the painted ground to the GPU. The texture object stays the same, so every
    /// material that already holds it sees the change.</summary>
    private void UploadMeadowPaint()
    {
        Image image = Image.CreateFromData(MeadowTexels, MeadowTexels, false, Image.Format.Rg8, _meadowPaint);
        image.GenerateMipmaps();
        if (_meadowTexture == null)
            _meadowTexture = ImageTexture.CreateFromImage(image);
        else
            _meadowTexture.Update(image);
    }
}
