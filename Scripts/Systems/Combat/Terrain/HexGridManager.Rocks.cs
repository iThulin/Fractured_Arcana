using Godot;
using System.Collections.Generic;

// ============================================================
// HexGridManager.Rocks.cs  (partial of HexGridManager)
//
// Scattered rock props over grass/forest tiles: a MultiMesh layer like the
// flowers, but INVERTED: rocks seek BARE ground (where the grass clumping is
// sparse) instead of the dense grass masses. No wind (rocks don't sway). Rocks
// cast shadows and sink slightly into the terrain so they sit embedded.
//
// Reuses helpers from HexGridManager.Flowers.cs (same partial class):
//   InsideHex(...), and the shared scatter members (SampleGrassSurfaceY,
//   GrassClumpFrequency, MapSeed, AxialToWorld, HexDirs, HexRadius, Tiles,
//   PropParent, DensityPreset / MapDensityPreset).
//
// GenerateMap binds the contact mask before building tile materials and
// fills it from actual boulder transforms when scatter is ready.
// ============================================================

public partial class HexGridManager : Node3D
{
    [ExportGroup("Rock Props")]
    [Export] public bool EnableRockProps = true;

    /// <summary>Pool of rock mesh variants. Each scatter point picks one (optionally weighted). REQUIRED: rocks are skipped if empty.</summary>
    [Export] public Mesh[] RockMeshes;

    /// <summary>Optional relative spawn weights, parallel to RockMeshes. Leave empty for equal odds.</summary>
    [Export] public float[] RockMeshWeights;

    /// <summary>Separate LARGE-boulder pool used ONLY on stone/mountain tiles. Drop big rounded rock-face meshes here; grass keeps the small scree in RockMeshes. Empty = mountains reuse RockMeshes.</summary>
    [Export] public Mesh[] MountainRockMeshes;

    /// <summary>Optional weights parallel to MountainRockMeshes.</summary>
    [Export] public float[] MountainRockMeshWeights;

    /// <summary>Material for the rocks. REQUIRED: assign painterly_rock.tres. Skipped if null (never rendered material-less).</summary>
    [Export] public Material RockMaterial;

    /// <summary>Optional SEPARATE material for the mountain/stone boulder pool. Mountains want a warm dry rock palette; meadow scree wants the cool mossy one. Null = mountains reuse RockMaterial.</summary>
    [Export] public Material MountainRockMaterial;

    [Export(PropertyHint.Range, "0,12,1")] public int RocksPerTile = 2;
    [Export(PropertyHint.Range, "0.05,3.0,0.05")] public float RockScale = 0.4f;
    [Export(PropertyHint.Range, "0,0.8,0.05")] public float RockScaleJitter = 0.4f;

    /// <summary>0 = scatter evenly; 1 = rocks appear only in SPARSE-grass (bare) areas. Inverse of the grass/flower clumping, and it uses the same noise field.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")] public float RockBareBias = 0.6f;

    /// <summary>Push rocks DOWN into the terrain so they sit embedded rather than perched on a flat base.</summary>
    [Export(PropertyHint.Range, "0,0.5,0.01")] public float RockSinkDepth = 0.05f;

    /// <summary>Random tilt (radians) so rocks don't all sit perfectly level.</summary>
    [Export(PropertyHint.Range, "0,0.8,0.02")] public float RockTiltJitter = 0.30f;

    [Export] public bool RockOnForest = true;

    /// <summary>Scatter boulders/scree on STONE tiles too (mountains). Off = old grass-only behaviour.</summary>
    [Export] public bool RockOnStone = true;

    /// <summary>Scatter rocks on SNOW tiles. They are the dark accents that stop a snow map reading as one flat value, and they carry snow caps (snow_cover).</summary>
    [Export] public bool RockOnSnow = true;

    /// <summary>Rock COUNT multiplier on stone tiles, since mountains want more scree/boulders than meadows. Applied on top of RocksPerTile.</summary>
    [Export(PropertyHint.Range, "1,8,0.5")] public float RockStoneDensityMult = 2.0f;

    /// <summary>Rock SCALE multiplier on stone tiles, for bigger, protruding boulders on rock faces.</summary>
    [Export(PropertyHint.Range, "1,4,0.1")] public float RockStoneScaleMult = 1.7f;

    /// <summary>Per-instance tint via custom data, read by painterly_rock (use_instance_tint). Turn OFF for one uniform rock colour.</summary>
    [Export] public bool UseRockColorVariation = true;

    /// <summary>Tints sampled per rock when UseRockColorVariation is on. Keep them near-white. They MULTIPLY the shader's rock_base, so they nudge tone (cool/warm/light/dark), not recolour.</summary>
    [Export]
    public Color[] RockPalette =
    {
        new Color(1.00f, 1.00f, 1.00f), // neutral
        new Color(0.92f, 0.90f, 0.86f), // warm/light
        new Color(0.82f, 0.84f, 0.88f), // cool
        new Color(0.78f, 0.76f, 0.74f)  // darker
    };

    private const string RockPropGroup = "rock_props";

    // A single channel shared by all stone tiles. The texture stays bound when
    // the staging scene rebuilds scatter without rebuilding the ground.
    private ImageTexture _rockContacts;
    private Vector2 _rockCorner;
    private float _rockSpan;

    private void PrepareRockContacts()
    {
        _rockContacts = null;
        if (!UseTerrainTextures || _terrainMaterialTemplate == null)
            return;

        _terrainMaterialTemplate.SetShaderParameter("rock_contacts", default(Variant));
        if (InteriorActive || MountainRockMeshes == null || MountainRockMeshes.Length == 0)
            return;

        Rect2? bounds = null;
        foreach (var (tile, density) in ScatterTiles())
        {
            if (tile.TileView == null || tile.TerrainType != TileTerrainType.Stone || density <= 0f)
                continue;
            Vector3 p = tile.TileView.GlobalPosition;
            var xz = new Vector2(p.X, p.Z);
            bounds = bounds?.Expand(xz) ?? new Rect2(xz, Vector2.Zero);
        }
        if (bounds == null)
            return;

        Rect2 area = bounds.Value.Grow(HexRadius * 3f);
        _rockSpan = Mathf.Max(area.Size.X, area.Size.Y);
        _rockCorner = area.Position;
        using var empty = Image.CreateFromData(1, 1, false, Image.Format.R8, new byte[1]);
        _rockContacts = ImageTexture.CreateFromImage(empty);
        _terrainMaterialTemplate.SetShaderParameter("rock_contacts", _rockContacts);
        _terrainMaterialTemplate.SetShaderParameter("rock_contact_corner", _rockCorner);
        _terrainMaterialTemplate.SetShaderParameter("rock_contact_span", _rockSpan);
    }

    // Keep the deeper of two overlapping shadows so dense clusters do not turn black.
    private void PaintRockContacts(List<Mesh> meshes, List<bool> mountain, List<Transform3D>[] instances)
    {
        if (_rockContacts == null)
            return;

        int size = Mathf.Clamp(Mathf.CeilToInt(_rockSpan * 12f), 128, 1024);
        float scale = size / _rockSpan;
        byte[] mask = null;
        for (int v = 0; v < meshes.Count; v++)
        {
            if (!mountain[v] || instances[v].Count == 0)
                continue;
            mask ??= new byte[size * size];
            Vector3 extent = meshes[v].GetAabb().Size;
            float baseRadius = (extent.X + extent.Z) * 0.41f * scale;
            foreach (Transform3D t in instances[v])
            {
                Vector2 center = (new Vector2(t.Origin.X, t.Origin.Z) - _rockCorner) * scale;
                float radius = Mathf.Max(1f, baseRadius * t.Basis.X.Length());
                int x0 = Mathf.Max(0, Mathf.FloorToInt(center.X - radius));
                int x1 = Mathf.Min(size, Mathf.CeilToInt(center.X + radius));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(center.Y - radius));
                int y1 = Mathf.Min(size, Mathf.CeilToInt(center.Y + radius));
                for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float d = center.DistanceSquaredTo(new Vector2(x + 0.5f, y + 0.5f));
                    float shade = 1f - Mathf.SmoothStep(0.06f, 1f, d / (radius * radius));
                    int index = y * size + x;
                    mask[index] = (byte)Mathf.Max(mask[index], Mathf.RoundToInt(255f * shade));
                }
            }
        }
        if (mask == null)
            return;

        using var image = Image.CreateFromData(size, size, false, Image.Format.R8, mask);
        _rockContacts.SetImage(image);
    }

    public void SpawnRockProps()
    {
        ClearRockProps();

        if (!EnableRockProps)
            return;

        if (RockMaterial == null)
        {
            GD.PushWarning("[HexGridManager] RockMaterial unassigned, so rocks were skipped. Assign painterly_rock.tres.");
            return;
        }

        // ── Variant pools (skip nulls, align weights) ──
        // TWO pools sharing one variant list: the grass scree pool (RockMeshes)
        // and the mountain boulder pool (MountainRockMeshes). variantIsMountain
        // flags which is which; grassIdx/mountainIdx let PickVariant draw from
        // the right pool per tile. Stone tiles draw mountain boulders when that
        // pool is non-empty, else fall back to the scree pool.
        var variantMeshes = new List<Mesh>();
        var variantWeights = new List<float>();
        var variantIsMountain = new List<bool>();

        void AddPool(Mesh[] meshes, float[] weights, bool mountain)
        {
            AddVariants(meshes, weights, variantMeshes, variantWeights);
            while (variantIsMountain.Count < variantMeshes.Count)
                variantIsMountain.Add(mountain);
        }
        AddPool(RockMeshes, RockMeshWeights, false);
        AddPool(MountainRockMeshes, MountainRockMeshWeights, true);

        if (variantMeshes.Count == 0)
        {
            GD.PushWarning("[HexGridManager] RockMeshes empty, so rocks were skipped. Assign at least one rock mesh.");
            return;
        }

        // Which variants belong to which pool, for picking within one.
        var grassIdx = new List<int>();
        var mtnIdx = new List<int>();
        for (int v = 0; v < variantMeshes.Count; v++)
            (variantIsMountain[v] ? mtnIdx : grassIdx).Add(v);

        int variantCount = variantMeshes.Count;
        var field = new ScatterField(this, 0x52_4F_43_4B); // "ROCK"

        bool IsRockSurface(TileData t) =>
            t.TerrainType == TileTerrainType.Grass ||
            (RockOnForest && t.TerrainType == TileTerrainType.Forest) ||
            (RockOnStone && t.TerrainType == TileTerrainType.Stone) ||
            (RockOnSnow && t.TerrainType == TileTerrainType.Snow);

        bool useColors = UseRockColorVariation;
        bool paletteOk = RockPalette != null && RockPalette.Length > 0;
        var tfBuckets = VariantBuckets<Transform3D>(variantCount);
        var colBuckets = useColors ? VariantBuckets<Color>(variantCount) : null;

        // Playable tiles at full density, vista tiles at VistaScatterDensity
        // (see HexGridManager.Vista.cs).
        foreach (var (tile, scatterDensity) in ScatterTiles())
        {
            if (tile.TileView == null || tile.IsBlocked || !IsRockSurface(tile))
                continue;

            bool isStone = tile.TerrainType == TileTerrainType.Stone;
            float stoneCountMult = isStone ? RockStoneDensityMult : 1f;
            int count = Mathf.Max(0, Mathf.RoundToInt(RocksPerTile * ScatterDensityScale * scatterDensity * stoneCountMult));

            // Bare bias: rocks CLUSTER into scree fields where the clump noise is
            // low instead of an even carpet. Stone uses HALF strength, so
            // mountains read rocky but still clumped, with bare rock faces
            // showing between the scree, not a solid blanket.
            var stance = new ScatterStance
            {
                ClumpBias = isStone ? RockBareBias * 0.5f : RockBareBias,
                PreferBare = true,
                Lift = -RockSinkDepth,
                TiltJitter = RockTiltJitter,
                Scale = RockScale * (isStone ? RockStoneScaleMult : 1f),
                ScaleJitter = RockScaleJitter,
                MinScale = 0.02f
            };
            // Stone draws the big boulders when that pool has any. The rest draws scree.
            var pool = isStone && mtnIdx.Count > 0 ? mtnIdx : grassIdx;

            for (int i = 0; i < count; i++)
            {
                if (!TryScatter(field, tile, stance, out Transform3D placed))
                    continue;

                int variant = PickVariant(field.Rng, pool, variantWeights);
                if (variantIsMountain[variant] && RockBareBias > 0f)
                {
                    // Leave broad stretches of bedrock between outcrops. Taper
                    // the existing stones without changing any placement rolls.
                    float outcrop = field.Clump.GetNoise2D(placed.Origin.X * 0.45f, placed.Origin.Z * 0.45f);
                    float size = 1f - RockBareBias * Mathf.SmoothStep(-0.5f, 0.3f, outcrop);
                    placed.Basis = placed.Basis.Scaled(Vector3.One * size);
                }
                tfBuckets[variant].Add(placed);

                if (colBuckets != null)
                {
                    Color c = paletteOk
                        ? RockPalette[field.Rng.RandiRange(0, RockPalette.Length - 1)]
                        : Colors.White;
                    colBuckets[variant].Add(c);
                }
            }
        }

        PaintRockContacts(variantMeshes, variantIsMountain, tfBuckets);

        // Room for the larger stone boulders too, or their fields drop out early.
        float maxScaleMult = RockOnStone ? Mathf.Max(1f, RockStoneScaleMult) : 1f;
        for (int v = 0; v < variantCount; v++)
        {
            if (tfBuckets[v].Count == 0)
                continue;

            float meshExtent = variantMeshes[v].GetAabb().Size.Length();
            float margin = Mathf.Max(2.0f, meshExtent * RockScale * maxScaleMult * (1f + RockScaleJitter) + 1.0f);
            // Mountain boulders get their own material when one is assigned,
            // so stone tiles can run a warm dry palette while grass scree
            // keeps the cool mossy one. Same shader, different .tres.
            Material material = variantIsMountain[v] && MountainRockMaterial != null
                ? MountainRockMaterial
                : RockMaterial;
            AddScatterField(RockPropGroup, $"RockPropField_{v}", variantMeshes[v], material,
                tfBuckets[v], colBuckets?[v],  // tint -> INSTANCE_CUSTOM
                margin, GeometryInstance3D.ShadowCastingSetting.On);
        }
    }

    private void ClearRockProps()
    {
        if (_rockContacts != null && _rockContacts.GetWidth() > 1)
        {
            using var empty = Image.CreateFromData(1, 1, false, Image.Format.R8, new byte[1]);
            _rockContacts.SetImage(empty);
        }
        ClearScatter(RockPropGroup);
    }
}
