using Godot;
using System.Collections.Generic;

// ============================================================
// HexGridManager.Canopy.cs  (partial of HexGridManager)
//
// Place batched crowns over woodland. Custom RGB tints each cluster.
// Alpha marks the framing trees, which keep their distance silhouette.
// The camera always gets a clear view of actors and marked ground.
// See docs/painted_terrain_v1.md.
// ============================================================

public partial class HexGridManager : Node3D
{
    [ExportGroup("Canopy Props")]
    [Export] public bool EnableCanopyProps = true;

    /// <summary>Fraction of forest on the board needed to form a roof. Set to zero for isolated groves. The Forest theme always qualifies.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")] public float CanopyForestFraction = 0.32f;

    /// <summary>Explicit canopy shader. If null, loaded from PainterlyCanopyShaderPath.</summary>
    [Export] public Shader PainterlyCanopyShader;

    /// <summary>Fallback load path for the canopy shader.</summary>
    [Export] public string PainterlyCanopyShaderPath = "res://Assets/Shaders/painterly_canopy.gdshader";

    /// <summary>Optional ShaderMaterial. Supply its wind, marks and model height. The feeder binds opening_mask. Leave empty for the shared woodland shader.</summary>
    [Export] public Material PainterlyCanopyMaterial;

    /// <summary>Crown variants with the origin at ground level. Leave empty to use the baked woodland crowns. Supply your own mesh pool to replace them.</summary>
    [Export] public Mesh[] CanopyMeshes;

    /// <summary>Optional relative spawn weights, parallel to CanopyMeshes. Leave empty for equal odds.</summary>
    [Export] public float[] CanopyMeshWeights;

    [Export(PropertyHint.Range, "0,6,1")] public int CanopyPerTile = 1;
    [Export(PropertyHint.Range, "0.1,6.0,0.05")] public float CanopyScale = 1.0f;
    [Export(PropertyHint.Range, "0,0.8,0.05")] public float CanopyScaleJitter = 0.18f;

    /// <summary>0 = canopy scatters evenly; 1 = canopy appears only where the grass clump field is DENSE (copses with clearings). Uses the same noise field as grass/flowers.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")] public float CanopyClumpBias = 0.36f;

    /// <summary>Lift each canopy slightly along +Y (usually 0, since canopy sits on its trunk base).</summary>
    [Export(PropertyHint.Range, "0,0.5,0.01")] public float CanopySurfaceOffset = 0.0f;

    /// <summary>Random tilt (radians). Big masses barely lean, so keep this small.</summary>
    [Export(PropertyHint.Range, "0,0.4,0.01")] public float CanopyTiltJitter = 0.06f;

    /// <summary>Also place canopy on Grass tiles (off = Forest only).</summary>
    [Export] public bool CanopyOnGrass = false;

    /// <summary>Keep the framing trees at overview distance. They still open around action.</summary>
    [Export] public bool CanopyPermanentOnEdge = true;

    /// <summary>Per-instance palette tint via custom data (MULTIPLIES the gradient, so keep entries near-white). Turn OFF for one uniform canopy tone; the permanent flag is still written either way.</summary>
    [Export] public bool UseCanopyColorVariation = true;

    /// <summary>Near-white tints sampled per canopy. They MULTIPLY the shader's gradient, so they nudge tone (warm/cool/light/dark), not recolour.</summary>
    [Export]
    public Color[] CanopyPalette =
    {
        new Color(1.00f, 1.00f, 1.00f), // neutral
        new Color(0.96f, 1.00f, 0.90f), // warm / light
        new Color(0.90f, 0.98f, 0.95f), // cool
        new Color(0.86f, 0.92f, 0.82f)  // darker
    };

    private const string CanopyPropGroup = "canopy_props";
    private Material _painterlyCanopyMaterialCache;
    private CanopyOcclusionManager _canopyOcclusion;
    private ImageTexture _rootGround;
    private Rect2 _rootBounds;

    /// <summary>True while the map has trees that can hide a tile.</summary>
    public bool HasCanopy => IsInstanceValid(_canopyOcclusion) && _canopyOcclusion.CanopyMaterial != null;

    public void SpawnCanopyProps()
    {
        ClearCanopyProps();

        if (!EnableCanopyProps || InteriorActive || CanopyPerTile <= 0 || Tiles.Count == 0)
            return;

        int forest = 0;
        foreach (var tile in Tiles.Values)
            if (tile.TerrainType == TileTerrainType.Forest)
                forest++;
        if (!CanopyOnGrass && (forest == 0 || forest < CanopyForestFraction * Tiles.Count))
            return;

        var mat = ResolvePainterlyCanopyMaterial();
        if (mat == null)
            return;

        // ── Variant pool (skip nulls, align weights) ──
        var variantMeshes = new List<Mesh>();
        var variantWeights = new List<float>();
        AddVariants(CanopyMeshes, CanopyMeshWeights, variantMeshes, variantWeights);
        bool baked = variantMeshes.Count == 0;
        if (baked)
        {
            for (int i = 0; i < 3; i++)
            {
                var mesh = GD.Load<Mesh>($"res://Assets/Terrain/canopy_crown_{i}.res");
                if (mesh == null)
                    return;
                variantMeshes.Add(mesh);
                variantWeights.Add(1f);
            }
        }
        if (PainterlyCanopyMaterial == null)
            mat.SetShaderParameter("tuft_coordinates", baked);

        int variantCount = variantMeshes.Count;
        var all = new List<int>();
        for (int v = 0; v < variantCount; v++)
            all.Add(v);

        // Crowns begin above the pivot. Use height above ground, including the gap.
        float maxMeshHeight = 0.0001f;
        foreach (var m in variantMeshes)
            maxMeshHeight = Mathf.Max(maxMeshHeight, m.GetAabb().End.Y);
        if (PainterlyCanopyMaterial == null)
            mat.SetShaderParameter("model_height", maxMeshHeight);

        // Trees gather where the clump noise is HIGH (copses), like flowers.
        var field = new ScatterField(this, 0x43_41_4E_50); // "CANP"
        var stance = new ScatterStance
        {
            ClumpBias = CanopyClumpBias,
            Lift = CanopySurfaceOffset,
            TiltJitter = CanopyTiltJitter,
            Scale = CanopyScale,
            ScaleJitter = CanopyScaleJitter,
            MinScale = 0.05f
        };

        bool IsCanopySurface(TileData t) =>
            t.TerrainType == TileTerrainType.Forest ||
            (CanopyOnGrass && t.TerrainType == TileTerrainType.Grass);

        // Edge tile = at least one neighbour coord missing from the grid.
        bool IsBoundaryTile(TileData t)
        {
            for (int k = 0; k < 6; k++)
                if (!Tiles.ContainsKey(t.Axial + HexDirs[k]))
                    return true;
            return false;
        }

        bool paletteOk = UseCanopyColorVariation && CanopyPalette != null && CanopyPalette.Length > 0;

        // Custom data is ALWAYS written (it carries the permanent flag even when
        // colour variation is off), so every bucket collects a custom-data Color.
        var tfBuckets = VariantBuckets<Transform3D>(variantCount);
        var customBuckets = VariantBuckets<Color>(variantCount);

        // Playable tiles at full density, vista tiles at VistaScatterDensity
        // (see HexGridManager.Vista.cs).
        foreach (var (tile, scatterDensity) in ScatterTiles())
        {
            if (tile.TileView == null || tile.IsBlocked || !IsCanopySurface(tile))
                continue;

            // Authored places already have a tree line outside the board.
            bool isVista = VistaTiles.ContainsKey(tile.Axial);
            if (isVista && _activePlace != null)
                continue;
            bool permanent =
                isVista
                || (CanopyPermanentOnEdge && IsBoundaryTile(tile))
                || tile.BlocksMovementByHeight
                || !tile.IsWalkable;
            float permFlag = permanent ? 1f : 0f;

            int count = Mathf.Max(0, Mathf.RoundToInt(CanopyPerTile * ScatterDensityScale * scatterDensity));

            for (int i = 0; i < count; i++)
            {
                if (!TryScatter(field, tile, stance, out Transform3D placed))
                    continue;

                int variant = PickVariant(field.Rng, all, variantWeights);
                tfBuckets[variant].Add(placed);

                Color tint = paletteOk
                    ? CanopyPalette[field.Rng.RandiRange(0, CanopyPalette.Length - 1)]
                    : Colors.White;
                // (tint.rgb, permanentFlag) -> INSTANCE_CUSTOM
                customBuckets[variant].Add(new Color(tint.R, tint.G, tint.B, permFlag));
            }
        }

        if (PainterlyCanopyMaterial == null)
            BindRootGround(mat, baked && ContinuousGroundActive, tfBuckets);

        for (int v = 0; v < variantCount; v++)
        {
            if (tfBuckets[v].Count == 0)
                continue;

            // Trees are TALL and sway, so grow the bounds generously by mesh height.
            float worldCanopyHeight = variantMeshes[v].GetAabb().End.Y * CanopyScale * (1f + CanopyScaleJitter);
            float margin = Mathf.Max(4.0f, worldCanopyHeight * 1.5f + 2.0f);
            // No cast shadow: keep the painted shade stable when an opening moves.
            AddScatterField(CanopyPropGroup, $"CanopyPropField_{v}", variantMeshes[v], mat,
                tfBuckets[v], customBuckets[v], margin, GeometryInstance3D.ShadowCastingSetting.Off);
        }

        // Wire (or re-wire) the occlusion feeder to THIS material instance, so its
        // per-frame occluder writes land on the material the canopy renders with.
        if (System.Array.Exists(tfBuckets, bucket => bucket.Count > 0))
            EnsureCanopyOcclusion(mat);
    }

    // Reserve the shared texture before the tiles copy the terrain material.
    // Height in red lets roots cross tile seams. Green cools the moss at the foot.
    private void PrepareRootGround()
    {
        _rootGround = null;
        _terrainMaterialTemplate?.SetShaderParameter("root_ground", default(Variant));
        _terrainMaterialTemplate?.SetShaderParameter("root_ground_rect", Vector4.Zero);
        if (!ContinuousGroundActive)
            return;

        Rect2? bounds = null;
        foreach (var (tile, density) in ScatterTiles())
        {
            if (tile.TileView == null || density <= 0f ||
                (tile.TerrainType != TileTerrainType.Forest && tile.TerrainType != TileTerrainType.Grass))
                continue;
            Vector3 p = tile.TileView.GlobalPosition;
            var point = new Vector2(p.X, p.Z);
            bounds = bounds?.Expand(point) ?? new Rect2(point, Vector2.Zero);
        }
        if (bounds == null)
            return;

        _rootBounds = bounds.Value.Grow(HexRadius + RootMargin());
        using Image empty = Image.CreateFromData(1, 1, false, Image.Format.Rgh, new byte[4]);
        _rootGround = ImageTexture.CreateFromImage(empty);
        _terrainMaterialTemplate?.SetShaderParameter("root_ground", _rootGround);
        _terrainMaterialTemplate?.SetShaderParameter("root_ground_rect", RootGroundRect());
    }

    private float RootMargin() => 2.4f * CanopyScale * (1f + CanopyScaleJitter);

    private Vector4 RootGroundRect() =>
        new(_rootBounds.Position.X, _rootBounds.Position.Y, _rootBounds.Size.X, _rootBounds.Size.Y);

    private void BindRootGround(ShaderMaterial mat, bool enabled, List<Transform3D>[] buckets)
    {
        if (!enabled || _rootGround == null)
            return;

        // The surround may reach much farther than the last tree. Limit
        // height samples to occupied ground, plus room for the longest roots.
        Rect2? occupied = null;
        foreach (List<Transform3D> trees in buckets)
        {
            foreach (Transform3D tree in trees)
            {
                var p = new Vector2(tree.Origin.X, tree.Origin.Z);
                occupied = occupied?.Expand(p) ?? new Rect2(p, Vector2.Zero);
            }
        }
        if (occupied == null)
            return;

        // Resolve the narrow transition at a cliff lip. Limit the shared
        // texture to 4 MiB even on maps with a very wide surround.
        const float samplesPerMetre = 9f;
        int width = Mathf.Clamp(Mathf.CeilToInt(_rootBounds.Size.X * samplesPerMetre), 2, 1024);
        int height = Mathf.Clamp(Mathf.CeilToInt(_rootBounds.Size.Y * samplesPerMetre), 2, 1024);
        Vector2 step = _rootBounds.Size / new Vector2(width, height);
        Vector2 first = _rootBounds.Position + step * 0.5f;
        using Image ground = Image.CreateEmpty(width, height, false, Image.Format.Rgh);
        ground.Fill(Colors.Black);
        Rect2 area = occupied.Value.Grow(RootMargin());
        Vector2 begin = (area.Position - first) / step;
        Vector2 end = (area.End - first) / step;
        int lastX = Mathf.Min(width - 1, Mathf.CeilToInt(end.X));
        int lastZ = Mathf.Min(height - 1, Mathf.CeilToInt(end.Y));
        for (int z = Mathf.Max(0, Mathf.FloorToInt(begin.Y)); z <= lastZ; z++)
        {
            for (int x = Mathf.Max(0, Mathf.FloorToInt(begin.X)); x <= lastX; x++)
            {
                float y = GroundSurface.Sample(this, first.X + x * step.X, first.Y + z * step.Y);
                ground.SetPixel(x, z, new Color(y + CanopySurfaceOffset, 0f, 0f));
            }
        }

        // Keep the deeper wash where several flares meet.
        foreach (List<Transform3D> trees in buckets)
        {
            foreach (Transform3D tree in trees)
            {
                Vector2 center = (new Vector2(tree.Origin.X, tree.Origin.Z) - first) / step;
                Vector2 radius = Vector2.One * (1.34f * tree.Basis.X.Length()) / step;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(center.X - radius.X));
                int x1 = Mathf.Min(width, Mathf.CeilToInt(center.X + radius.X));
                int z0 = Mathf.Max(0, Mathf.FloorToInt(center.Y - radius.Y));
                int z1 = Mathf.Min(height, Mathf.CeilToInt(center.Y + radius.Y));
                for (int z = z0; z < z1; z++)
                for (int x = x0; x < x1; x++)
                {
                    float d = ((new Vector2(x, z) - center) / radius).Length();
                    Color sample = ground.GetPixel(x, z);
                    sample.G = Mathf.Max(sample.G, 1f - Mathf.SmoothStep(0.10f, 1f, d));
                    ground.SetPixel(x, z, sample);
                }
            }
        }
        _rootGround.SetImage(ground);
        mat.SetShaderParameter("root_ground", _rootGround);
        mat.SetShaderParameter("root_ground_rect", RootGroundRect());
    }

    private void EnsureCanopyOcclusion(ShaderMaterial mat)
    {
        Node parent = PropParent ?? this;

        if (_canopyOcclusion == null || !IsInstanceValid(_canopyOcclusion))
            _canopyOcclusion = parent.GetNodeOrNull<CanopyOcclusionManager>("CanopyOcclusionManager");

        if (_canopyOcclusion == null || !IsInstanceValid(_canopyOcclusion))
        {
            _canopyOcclusion = new CanopyOcclusionManager { Name = "CanopyOcclusionManager" };
            parent.AddChild(_canopyOcclusion);
        }

        _canopyOcclusion.SetCanopyMaterial(mat, this);
    }

    private void ClearCanopyProps()
    {
        if (_painterlyCanopyMaterialCache is ShaderMaterial canopy)
        {
            canopy.SetShaderParameter("root_ground", default(Variant));
            canopy.SetShaderParameter("root_ground_rect", Vector4.Zero);
        }
        if (_rootGround != null && _rootGround.GetWidth() > 1)
        {
            using Image empty = Image.CreateFromData(1, 1, false, Image.Format.Rgh, new byte[4]);
            _rootGround.SetImage(empty);
        }
        ClearScatter(CanopyPropGroup);
        if (IsInstanceValid(_canopyOcclusion))
            _canopyOcclusion.SetCanopyMaterial(null);
    }

    private ShaderMaterial ResolvePainterlyCanopyMaterial()
    {
        if (PainterlyCanopyMaterial is ShaderMaterial explicitSm)
            return explicitSm; // used as-is: you must set wind_noise + model_height

        if (PainterlyCanopyMaterial != null)
        {
            GD.PushWarning("[HexGridManager] PainterlyCanopyMaterial is not a ShaderMaterial. The occlusion feeder needs one, so canopy was skipped.");
            return null;
        }

        if (_painterlyCanopyMaterialCache is ShaderMaterial cached)
            return cached;

        Shader shader = PainterlyCanopyShader;
        if (shader == null && !string.IsNullOrEmpty(PainterlyCanopyShaderPath))
            shader = GD.Load<Shader>(PainterlyCanopyShaderPath);

        if (shader == null)
        {
            GD.PushWarning($"[HexGridManager] Painterly canopy shader not found " +
                $"(assign PainterlyCanopyShader, or place it at '{PainterlyCanopyShaderPath}'). Canopy skipped.");
            return null;
        }

        var sm = new ShaderMaterial { Shader = shader };
        sm.SetShaderParameter("wind_noise", GD.Load<Texture2D>("res://Assets/Materials/PainterlyMaterials/Painterly_wind_noise.tres"));
        sm.SetShaderParameter("leaf_marks", GD.Load<Texture2D>("res://Assets/Terrain/canopy_marks.res"));
        sm.SetShaderParameter("pine_sprays", GD.Load<Texture2D>("res://Assets/Terrain/canopy_sprays.res"));
        sm.SetShaderParameter("broadleaf_fans", GD.Load<Texture2D>("res://Assets/Terrain/canopy_fans.res"));
        sm.SetShaderParameter("bark_marks", GD.Load<Texture2D>("res://Assets/Terrain/canopy_bark.res"));
        _painterlyCanopyMaterialCache = sm;
        return sm;
    }
}
