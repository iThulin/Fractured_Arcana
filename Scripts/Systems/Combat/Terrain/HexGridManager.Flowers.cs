using Godot;
using System.Collections.Generic;

// ============================================================
// HexGridManager.Flowers.cs  (partial of HexGridManager)
//
// Scattered flower props over grass/forest tiles: MultiMesh layer(s)
// on top of the painterly grass carpet, mirroring the Blender reference
// where modelled flowers ride the same scatter surface as the grass.
//
// VARIETY: a single MultiMesh can hold only one mesh, so a pool of
// distinct flower meshes (single blooms AND pre-modelled 2/3/5-flower
// clusters) is supported by assigning each scatter point a random
// variant (optionally weighted) and emitting one MultiMesh per variant.
//
// Shares the grass clump-noise field (same seed + frequency) so flowers
// bloom where the grass is dense, and samples the same surface height
// (SampleGrassSurfaceY) so they sit on the blended terrain like the grass.
//
// Per-instance colour (MultiMesh UseColors) tints each placed instance.
// NOTE: a cluster mesh is ONE instance, so it receives ONE palette colour
// across all its blooms. Bake per-bloom colour into the cluster mesh's
// vertex colours and turn UseFlowerColorVariation OFF if you want varied
// colours within a single cluster asset.
//
// INTEGRATION: one line at the tail of GenerateMap(), after
//   SpawnPainterlyGrass();
//       SpawnFlowerProps();
// ============================================================

public partial class HexGridManager : Node3D
{
    [ExportGroup("Flower Props")]
    [Export] public bool EnableFlowerProps = true;

    /// <summary>Pool of flower mesh variants (single blooms and/or multi-flower clusters). Each scatter point picks one at random. If empty, falls back to FlowerMesh, then to a procedural placeholder.</summary>
    [Export] public Mesh[] FlowerMeshes;

    /// <summary>Optional relative spawn weights, parallel to FlowerMeshes. Higher = picked more often. Leave empty for equal odds. Weight dense cluster meshes LOWER since each places several blooms at once.</summary>
    [Export] public float[] FlowerMeshWeights;

    /// <summary>Single-mesh fallback, used only when FlowerMeshes is empty.</summary>
    [Export] public Mesh FlowerMesh;

    /// <summary>Material for the flowers when one material covers the whole mesh. REQUIRED unless UseMeshSurfaceMaterials is on. Assign painterly_flower.tres.</summary>
    [Export] public Material FlowerMaterial;

    /// <summary>When ON, the flower meshes' OWN per-surface materials are used (petal / stem / centre as separate material slots), so FlowerMaterial is ignored. When OFF, FlowerMaterial overrides every surface.</summary>
    [Export] public bool UseMeshSurfaceMaterials = false;

    [Export(PropertyHint.Range, "0,40,1")] public int FlowersPerTile = 6;
    [Export(PropertyHint.Range, "0.05,2.0,0.05")] public float FlowerScale = 0.5f;
    [Export(PropertyHint.Range, "0,0.8,0.05")] public float FlowerScaleJitter = 0.25f;

    /// <summary>0 = flowers scatter evenly; 1 = flowers appear only where the grass clump field is dense. Uses the SAME noise as grass clumping, so blooms land in the grass masses.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")] public float FlowerClumpBias = 0.6f;

    /// <summary>Lift each flower slightly along +Y so it sits on the grass rather than buried in it.</summary>
    [Export(PropertyHint.Range, "0,0.3,0.01")] public float FlowerSurfaceOffset = 0.03f;

    /// <summary>Random tilt (radians) so flowers don't all stand perfectly upright.</summary>
    [Export(PropertyHint.Range, "0,0.6,0.02")] public float FlowerTiltJitter = 0.18f;

    [Export] public bool FlowerOnForest = true;

    /// <summary>Per-instance palette tint via MultiMesh instance colour. The material must read instance/vertex colour (painterly_flower does). Turn OFF for cluster meshes whose per-bloom colours are baked into the mesh.</summary>
    [Export] public bool UseFlowerColorVariation = true;

    /// <summary>Palette sampled per instance when UseFlowerColorVariation is on.</summary>
    [Export]
    public Color[] FlowerPalette =
    {
        new Color(0.97f, 0.84f, 0.30f), // warm yellow
        new Color(0.72f, 0.55f, 0.85f), // soft violet
        new Color(0.96f, 0.96f, 0.92f)  // off-white
    };

    private const string FlowerPropGroup = "flower_props";

    public void SpawnFlowerProps()
    {
        ClearFlowerProps();

        if (!EnableFlowerProps)
            return;

        if (!UseMeshSurfaceMaterials && FlowerMaterial == null)
        {
            GD.PushWarning("[HexGridManager] FlowerMaterial unassigned and UseMeshSurfaceMaterials is off, so flowers are skipped. " +
                "Assign painterly_flower.tres, or enable UseMeshSurfaceMaterials to use the meshes' own surface materials.");
            return;
        }

        // ── Resolve the variant pool (skip null entries, align weights) ──
        var variantMeshes = new List<Mesh>();
        var variantWeights = new List<float>();
        AddVariants(FlowerMeshes, FlowerMeshWeights, variantMeshes, variantWeights);
        if (variantMeshes.Count == 0)
        {
            variantMeshes.Add(FlowerMesh ?? BuildProceduralFlowerMesh());
            variantWeights.Add(1f);
        }

        int variantCount = variantMeshes.Count;
        var all = new List<int>();
        for (int v = 0; v < variantCount; v++)
            all.Add(v);

        var field = new ScatterField(this, 0x46_4C_57_52); // "FLWR"
        var stance = new ScatterStance
        {
            ClumpBias = FlowerClumpBias,
            Lift = FlowerSurfaceOffset,
            TiltJitter = FlowerTiltJitter,
            Scale = FlowerScale,
            ScaleJitter = FlowerScaleJitter,
            MinScale = 0.02f
        };

        bool IsFlowerSurface(TileData t) =>
            t.TerrainType == TileTerrainType.Grass ||
            (FlowerOnForest && t.TerrainType == TileTerrainType.Forest);

        // Per-variant buckets so each distinct mesh becomes its own MultiMesh.
        bool useColors = UseFlowerColorVariation;
        bool paletteOk = FlowerPalette != null && FlowerPalette.Length > 0;
        var tfBuckets = VariantBuckets<Transform3D>(variantCount);
        var colBuckets = useColors ? VariantBuckets<Color>(variantCount) : null;

        // Playable tiles at full density, vista tiles at VistaScatterDensity
        // (see HexGridManager.Vista.cs).
        foreach (var (tile, scatterDensity) in ScatterTiles())
        {
            if (tile.TileView == null || tile.IsBlocked || !IsFlowerSurface(tile))
                continue;

            int count = Mathf.Max(0, Mathf.RoundToInt(FlowersPerTile * ScatterDensityScale * scatterDensity));

            for (int i = 0; i < count; i++)
            {
                if (!TryScatter(field, tile, stance, out Transform3D placed))
                    continue;

                int variant = PickVariant(field.Rng, all, variantWeights);
                tfBuckets[variant].Add(placed);

                if (colBuckets != null)
                {
                    Color c = paletteOk
                        ? FlowerPalette[field.Rng.RandiRange(0, FlowerPalette.Length - 1)]
                        : Colors.White;
                    colBuckets[variant].Add(c);
                }
            }
        }

        for (int v = 0; v < variantCount; v++)
        {
            if (tfBuckets[v].Count == 0)
                continue;

            // Mesh extent, scale band and a wind-sway margin.
            float meshExtent = variantMeshes[v].GetAabb().Size.Length();
            float margin = Mathf.Max(2.0f, meshExtent * FlowerScale * (1f + FlowerScaleJitter) + 1.0f);
            AddScatterField(FlowerPropGroup, $"FlowerPropField_{v}", variantMeshes[v],
                UseMeshSurfaceMaterials ? null : FlowerMaterial,
                tfBuckets[v], colBuckets?[v],  // palette -> INSTANCE_CUSTOM (frees vertex colour for the mask)
                margin, GeometryInstance3D.ShadowCastingSetting.Off);
        }
    }

    private void ClearFlowerProps() => ClearScatter(FlowerPropGroup);

    // Placeholder rosette, used only if no FlowerMeshes and no FlowerMesh are set.
    private static Mesh BuildProceduralFlowerMesh()
    {
        const int petals = 5;
        const float height = 0.35f;
        const float baseHalf = 0.02f;
        const float tipHalf = 0.07f;
        const float lean = 0.10f;

        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        for (int i = 0; i < petals; i++)
        {
            float a = Mathf.Tau * i / petals;
            var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            var right = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));

            Vector3 bl = -right * baseHalf;
            Vector3 br = right * baseHalf;
            Vector3 tl = -right * tipHalf + Vector3.Up * height + outward * lean;
            Vector3 tr = right * tipHalf + Vector3.Up * height + outward * lean;

            st.SetUV(new Vector2(0f, 0f));
            st.AddVertex(bl);
            st.SetUV(new Vector2(1f, 0f));
            st.AddVertex(br);
            st.SetUV(new Vector2(1f, 1f));
            st.AddVertex(tr);

            st.SetUV(new Vector2(0f, 0f));
            st.AddVertex(bl);
            st.SetUV(new Vector2(1f, 1f));
            st.AddVertex(tr);
            st.SetUV(new Vector2(0f, 1f));
            st.AddVertex(tl);
        }

        st.GenerateNormals();
        st.GenerateTangents();
        return st.Commit();
    }
}
