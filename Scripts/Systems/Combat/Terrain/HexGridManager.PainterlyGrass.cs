using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// HexGridManager.PainterlyGrass.cs  (partial of HexGridManager)
//
// Purpose:        Grows the grass: separate clumps of broad blades with ground
//                 showing between them, on the board and all round it.
// Layer:          System (combat terrain, visuals only, no rules)
// Collaborators:  HexGridManager.Meadow.cs (where the grass is thick or bare),
//                 GrassClumpMesh.cs (the default clump), GrassMeshLod.cs (its
//                 distance versions), GrassLodController.cs (picks between them),
//                 painterly_grass.gdshader (wind, colour, light)
// See:            docs/grass_clumps_v1.md, docs/grass_rendering_v2.md
//
// PLACING: a fine grid over the whole map offers one jittered point per cell.
// The meadow pattern decides which points may grow and how big. The biggest are
// placed first, and a point is dropped when it would crowd one already standing.
// Nothing depends on tile order, so the board's edge leaves no mark in the grass.
//
// DRAWING: clumps are grouped into chunks of tiles. Each chunk is stored biggest
// first with every clump's rank, so any prefix of the buffer is the chunk with its
// smallest clumps missing. GrassLodController draws the prefix and mesh version the
// distance calls for, and the shader shrinks clumps away by the same curve.
//
// CLUMP SHAPES: with GrassMeshVariants empty the clump is built in code. Assign
// variants to use your own meshes, or several shapes at once. Each shape is one more
// draw call per chunk.
// ============================================================

public partial class HexGridManager : Node3D
{
    [ExportGroup("Painterly Grass")]

    /** Master toggle. When off, no grass is spawned and any existing field is cleared. */
    [Export] public bool EnablePainterlyGrass = true;

    /** Explicit grass shader. If left null, the shader is loaded from PainterlyGrassShaderPath. */
    [Export] public Shader PainterlyGrassShader;

    /** Fallback load path for the grass shader, used only when PainterlyGrassShader is null. */
    [Export] public string PainterlyGrassShaderPath = "res://Assets/Shaders/painterly_grass.gdshader";

    /** Explicit grass material. If set, it is used AS-IS: the automatic wind_noise injection is skipped, so you must set the shader's wind_noise slot yourself on this material. Leave null to let the builder create one and wire wind_noise for you. */
    [Export] public Material PainterlyGrassMaterial;

    /** Your own clump shapes: a whole clump per mesh, scaled to fit. Each clump picks one at random by Weight, among those allowed on its terrain. Empty = PainterlyGrassMesh, or the built-in clump. Each shape is a separate draw call per chunk, so keep this to a few. */
    [Export] public GrassMeshVariant[] GrassMeshVariants;

    /** One clump mesh for all the grass, used when GrassMeshVariants is empty. Null = the built-in clump. */
    [Export] public Mesh PainterlyGrassMesh;

    /** Print clump counts per shape to the output log after each spawn. */
    [Export] public bool GrassDebugLog = false;

    /** Radius of the biggest clumps, in world units. A tile is about 2.7 across. */
    [Export(PropertyHint.Range, "0.2,2.5,0.05")] public float GrassClumpRadius = 1.2f;

    /** Radius of the smallest clumps, as a share of the biggest. Every size between the two is used, and thin grass leans to the small end. */
    [Export(PropertyHint.Range, "0.1,1,0.05")] public float GrassClumpSmallest = 0.3f;

    /** Room between neighbouring clumps. 1 = their blades just touch, lower = they grow into each other, higher = clear ground between them. A group closes up more than this, and openings and thin meadow spread out. */
    [Export(PropertyHint.Range, "0.4,2,0.05")] public float GrassClumpGap = 0.9f;

    /** How strongly the clumps gather into groups with open ground between them. 0 = spread evenly through a thick patch, 1 = tight groups and wide openings. */
    [Export(PropertyHint.Range, "0,1,0.05")] public float GrassGrouping = 0.7f;

    /** Size of one group, and of the opening beside it, in world units. A tile is about 2.7 across. */
    [Export(PropertyHint.Range, "1,10,0.25")] public float GrassGroupSize = 3f;

    /** Length of a blade in the middle of a clump, in world units. */
    [Export(PropertyHint.Range, "0.1,1.5,0.01")] public float GrassBladeHeight = 0.55f;

    /** Width of a blade, in world units. Broad blades read as brush strokes, thin ones as fur. */
    [Export(PropertyHint.Range, "0.02,0.3,0.005")] public float GrassBladeWidth = 0.08f;

    /** Blades per square unit of clump. The main cost of the grass: more is fuller and slower. */
    [Export(PropertyHint.Range, "5,150,1")] public float GrassBladeDensity = 46f;

    /** Grow undergrowth on Forest tiles: the same clumps, darker, taller and always thick. Off = bare green ground there. */
    [Export] public bool GrassOnForest = true;

    /** Tile span of a grass chunk: N×N axial tiles share one MultiMesh per shape. Smaller = tighter culling and finer distance steps, but more draw calls. */
    [Export(PropertyHint.Range, "1,8,1")] public int GrassChunkTiles = 4;

    /** Camera distance up to which clumps use the mesh as modelled (75 degree lens units, like the material's distances). */
    [Export(PropertyHint.Range, "0,80,1")] public float GrassNearMeshDistance = 10f;

    /** Camera distance up to which each leaf is two triangles. Beyond it, one. The density curve itself is on the grass material (Density group). */
    [Export(PropertyHint.Range, "0,120,1")] public float GrassMidMeshDistance = 22f;

    private const string PainterlyGrassGroup = "painterly_grass";

    // The built-in clump is made in this many sizes, so blades are about the same size on
    // a large clump and a small one.
    private const int GrassClumpSizes = 4;

    // How far the ground may stray from a clump's own slope at its rim, in world units.
    private const float MaxClumpMiss = 0.2f;

    private Material _painterlyGrassMaterialCache;

    /// <summary>One clump, placed.</summary>
    private struct GrassClump
    {
        public TileData Tile;
        public float X, Y, Z;
        public Vector3 Up;         // of the ground under it
        public float Radius;
        public float Thick;        // the meadow pattern here, 0 bare to 1 lush
        public float Packed;       // how close its neighbours may stand, 0 apart to 1 inside a group
        public uint Seed;          // source of the clump's own random numbers
    }

    /// <summary>One clump mesh with its distance versions and where it may grow.</summary>
    private sealed class GrassShape
    {
        public Mesh[] Tiers;       // radius 1
        public float Height;       // of the mesh, in those units
        public float Weight = 1f, ScaleMin = 1f, ScaleMax = 1f;
        public float MinRadius, MaxRadius = float.MaxValue;   // the clump sizes it is used for
        public Color Tint = Colors.White;
        public bool OnGrass = true, OnForest = true;
        public FastNoiseLite Pockets;
        public float PocketInfluence, PocketCoverage;
    }

    public void SpawnPainterlyGrass()
    {
        ClearPainterlyGrass();

        if (!EnablePainterlyGrass)
            return;

        Material mat = ResolvePainterlyGrassMaterial();
        if (mat == null)
            return;

        List<GrassShape> shapes = ResolveGrassShapes();
        List<GrassClump> clumps = PlaceGrassClumps();

        // Each list keeps the biggest-first order it is filled in.
        var chunks = new Dictionary<(Vector2I Chunk, int Shape), List<GrassClump>>();
        var perShape = new int[shapes.Count];
        foreach (GrassClump clump in clumps)
        {
            int shape = PickGrassShape(shapes, clump);
            var key = (new Vector2I(
                Mathf.FloorToInt(clump.Tile.Axial.X / (float)Mathf.Max(GrassChunkTiles, 1)),
                Mathf.FloorToInt(clump.Tile.Axial.Y / (float)Mathf.Max(GrassChunkTiles, 1))), shape);
            if (!chunks.TryGetValue(key, out List<GrassClump> list))
                chunks[key] = list = new List<GrassClump>();
            list.Add(clump);
            perShape[shape]++;
            PaintClumpShade(clump.X, clump.Z, clump.Radius);
        }
        UploadMeadowPaint();

        if (GrassDebugLog)
            GD.Print($"[PainterlyGrass] {clumps.Count} clumps in {chunks.Count} chunks, by shape: {string.Join(", ", perShape)}");

        if (clumps.Count == 0)
            return;

        Node parent = PropParent ?? this;
        var lod = new GrassLodController
        {
            Name = "GrassLodController",
            NearMeshDistance = GrassNearMeshDistance,
            MidMeshDistance = GrassMidMeshDistance,
            Material = mat as ShaderMaterial
        };
        lod.AddToGroup(PainterlyGrassGroup);
        parent.AddChild(lod);

        var hues = new FastNoiseLite
        {
            Seed = unchecked(MapSeed ^ 0x48554531),
            Frequency = 0.09f,
            NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth
        };

        // Every chunk shares the one grass material, so wind stays in step everywhere.
        foreach (var ((chunk, shape), list) in chunks)
        {
            MultiMesh mm = BuildClumpMultiMesh(list, shapes[shape], hues);
            var mmi = new MultiMeshInstance3D
            {
                Name = $"PainterlyGrass_c{chunk.X}_{chunk.Y}_v{shape}",
                Multimesh = mm,
                MaterialOverride = mat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            mmi.AddToGroup(PainterlyGrassGroup);

            parent.AddChild(mmi);
            mmi.GlobalTransform = Transform3D.Identity; // instance transforms are world-space

            lod.Register(mmi, shapes[shape].Tiers, mm.CustomAabb);
        }
    }

    /// <summary>The clump shapes to grow: the assigned variants, else the single mesh, else the built-in clump.</summary>
    private List<GrassShape> ResolveGrassShapes()
    {
        var shapes = new List<GrassShape>();
        int index = 0;
        foreach (GrassMeshVariant v in GrassMeshVariants ?? Array.Empty<GrassMeshVariant>())
        {
            index++;
            if (v?.Mesh == null)
                continue;
            AddShape(v.Mesh, new GrassShape
            {
                Weight = Mathf.Max(0f, v.Weight),
                ScaleMin = Mathf.Max(0.05f, Mathf.Min(v.ScaleMin, v.ScaleMax)),
                ScaleMax = Mathf.Max(0.05f, Mathf.Max(v.ScaleMin, v.ScaleMax)),
                Tint = v.Tint,
                OnGrass = v.AllowOnGrass,
                OnForest = v.AllowOnForest,
                PocketInfluence = Mathf.Clamp(v.ClumpInfluence, 0f, 1f),
                PocketCoverage = Mathf.Clamp(v.ClumpCoverage, 0f, 1f),
                // Seeded per variant, so the pockets of two variants do not coincide.
                Pockets = v.ClumpInfluence <= 0f ? null : new FastNoiseLite
                {
                    Seed = unchecked(MapSeed ^ (0x436C0000 + index * 0x00010001)),
                    Frequency = Mathf.Max(0.001f, v.ClumpScale),
                    NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth
                }
            });
        }

        if (shapes.Count == 0 && PainterlyGrassMesh != null)
            AddShape(PainterlyGrassMesh, new GrassShape());
        if (shapes.Count == 0)
        {
            float ratio = Mathf.Pow(Mathf.Clamp(GrassClumpSmallest, 0.1f, 1f), 1f / (GrassClumpSizes - 1));
            for (int i = 0; i < GrassClumpSizes; i++)
            {
                float radius = GrassClumpRadius * Mathf.Pow(ratio, i);
                AddShape(GrassClumpMesh.Build(radius, GrassBladeHeight, GrassBladeWidth, GrassBladeDensity, seed: 7 + i), new GrassShape
                {
                    MinRadius = i == GrassClumpSizes - 1 ? 0f : radius * Mathf.Sqrt(ratio),
                    MaxRadius = i == 0 ? float.MaxValue : radius / Mathf.Sqrt(ratio)
                });
            }
        }
        return shapes;

        void AddShape(Mesh mesh, GrassShape shape)
        {
            shape.Tiers = GrassMeshLod.Build(mesh);
            if (shape.Tiers == null)
            {
                GD.PushWarning($"[PainterlyGrass] '{mesh.ResourcePath}' could not be read as a triangle mesh, so it was skipped.");
                return;
            }
            shape.Height = shape.Tiers[0].GetAabb().End.Y;
            shapes.Add(shape);
        }
    }

    /// <summary>Picks a shape for a clump by weight, among those allowed on its terrain and inside their pockets.
    /// Falls back to every shape when none is allowed, so grass never silently disappears.</summary>
    private static int PickGrassShape(List<GrassShape> shapes, in GrassClump clump)
    {
        if (shapes.Count == 1)
            return 0;

        bool forest = clump.Tile.TerrainType == TileTerrainType.Forest;
        float pick = Random01(clump.Seed, 11);
        float radius = clump.Radius;
        for (int pass = 0; pass < 2; pass++)
        {
            float total = 0f;
            for (int i = 0; i < shapes.Count; i++)
                total += Share(shapes[i], pass, clump.X, clump.Z);
            float left = pick * total;
            for (int i = 0; i < shapes.Count && total > 0f; i++)
            {
                left -= Share(shapes[i], pass, clump.X, clump.Z);
                if (left <= 0f)
                    return i;
            }
        }
        return (int)(pick * (shapes.Count - 0.001f));

        float Share(GrassShape s, int pass, float x, float z)
        {
            if (radius < s.MinRadius || radius >= s.MaxRadius)
                return 0f;
            if (pass == 0 && !(forest ? s.OnForest : s.OnGrass))
                return 0f;
            if (s.Pockets == null)
                return s.Weight;
            float edge = 1f - s.PocketCoverage;
            float inside = Mathf.SmoothStep(edge - 0.15f, edge + 0.15f, s.Pockets.GetNoise2D(x, z) * 0.5f + 0.5f);
            return s.Weight * Mathf.Lerp(1f, inside, s.PocketInfluence);
        }
    }

    /// <summary>Every clump on the map, biggest first.</summary>
    private List<GrassClump> PlaceGrassClumps()
    {
        var nbrDir = new Vector2[6];
        for (int k = 0; k < 6; k++)
        {
            Vector3 d = AxialToWorld(HexDirs[k]);
            nbrDir[k] = new Vector2(d.X, d.Z).Normalized();
        }
        float apothem = HexRadius * 0.8660254f;
        float biggest = Mathf.Max(GrassClumpRadius, 0.05f);
        float smallest = biggest * Mathf.Clamp(GrassClumpSmallest, 0.1f, 1f);
        float cell = smallest * 1.1f;

        bool IsGrassy(TileData t) =>
            t.TerrainType == TileTerrainType.Grass ||
            (GrassOnForest && t.TerrainType == TileTerrainType.Forest);

        // Inside a thick patch the clumps gather into groups, with small tufts and open
        // ground between one group and the next. EvenSpread is the value without grouping.
        const float EvenSpread = 0.7f;
        var groups = new FastNoiseLite
        {
            Seed = unchecked(MapSeed ^ 0x47525550),
            Frequency = 0.55f / Mathf.Max(GrassGroupSize, 0.5f),
            NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth
        };

        var candidates = new List<GrassClump>();
        var closed = new bool[6];
        foreach (var (tile, _) in ScatterTiles())
        {
            if (tile.TileView == null || !IsGrassy(tile))
                continue;

            for (int k = 0; k < 6; k++)
            {
                TileData beyond = GetTileOrVista(tile.Axial + HexDirs[k]);
                closed[k] = beyond != null && !IsGrassy(beyond);
            }

            bool forest = tile.TerrainType == TileTerrainType.Forest;

            // The outermost rings thin out into the far field.
            float rim = tile.VistaHorizon > 0f ? 1f - Mathf.SmoothStep(0.75f, 1f, tile.VistaHorizon) : 1f;

            Vector3 centre = AxialToWorld(tile.Axial);
            for (int cz = Mathf.FloorToInt((centre.Z - HexRadius) / cell); cz * cell <= centre.Z + HexRadius; cz++)
            {
                for (int cx = Mathf.FloorToInt((centre.X - HexRadius) / cell); cx * cell <= centre.X + HexRadius; cx++)
                {
                    uint seed = GrassHash(cx, cz, MapSeed);
                    float x = (cx + Random01(seed, 1)) * cell;
                    float z = (cz + Random01(seed, 2)) * cell;
                    var p = new Vector2(x - centre.X, z - centre.Z);
                    if (!InsideHex(p, nbrDir, apothem))
                        continue;

                    float thick = (forest ? 1f : MeadowAt(x, z)) * rim;
                    if (Random01(seed, 3) > 0.04f + 0.96f * Mathf.SmoothStep(0.1f, 0.7f, thick))
                        continue;

                    // 0 in an opening, 1 in the heart of a group. Forest undergrowth stays even.
                    float group = Mathf.SmoothStep(-0.4f, 0.4f, groups.GetNoise2D(x, z));
                    group = Mathf.Lerp(EvenSpread, group, forest ? 0f : GrassGrouping);

                    // Few big, many small. Thin grass and openings only grow the small ones.
                    float size = Mathf.Pow(Random01(seed, 4), Mathf.Lerp(2.5f, 1f, group))
                        * Mathf.SmoothStep(0.15f, 0.9f, thick) * Mathf.Lerp(0.2f, 1f, group);
                    float radius = Mathf.Lerp(smallest, biggest, size);

                    // Only small clumps fit beside ground that grows none, or round an obstacle.
                    float room = float.MaxValue;
                    for (int k = 0; k < 6; k++)
                        if (closed[k])
                            room = Mathf.Min(room, apothem - p.Dot(nbrDir[k]) + smallest * 0.4f);
                    if (tile.IsBlocked)
                        room = Mathf.Min(room, p.Length() - apothem * 0.7f);

                    radius = Mathf.Min(radius, room);
                    if (radius < smallest * 0.7f)
                        continue;

                    candidates.Add(new GrassClump { Tile = tile, X = x, Z = z, Radius = radius, Thick = thick, Packed = thick * group, Seed = seed });
                }
            }
        }

        // Biggest first, so small clumps fill in round the large ones and never the other
        // way about. Ties fall back to the seed to keep the order fixed.
        static int BiggestFirst(GrassClump a, GrassClump b) =>
            a.Radius != b.Radius ? b.Radius.CompareTo(a.Radius) : a.Seed.CompareTo(b.Seed);
        candidates.Sort(BiggestFirst);

        // Clumps grow into each other inside a group and stand apart outside one.
        float gapThin = Mathf.Max(GrassClumpGap, 0.1f) * 1.6f, gapThick = Mathf.Max(GrassClumpGap, 0.1f) * 0.75f;
        float bucket = biggest * 2f * gapThin;
        var standing = new Dictionary<Vector2I, List<GrassClump>>();
        var placed = new List<GrassClump>();
        foreach (GrassClump candidate in candidates)
        {
            GrassClump c = candidate;
            var at = new Vector2I(Mathf.FloorToInt(c.X / bucket), Mathf.FloorToInt(c.Z / bucket));
            if (Crowded(c, at))
                continue;

            // On a ridge or a cliff edge no single slope fits a wide clump, so it stays small there.
            float miss = SeatClump(ref c);
            if (miss > MaxClumpMiss && c.Radius > smallest)
            {
                c.Radius = Mathf.Max(c.Radius * MaxClumpMiss / miss, smallest);
                SeatClump(ref c);
            }

            if (!standing.TryGetValue(at, out List<GrassClump> here))
                standing[at] = here = new List<GrassClump>();
            here.Add(c);
            placed.Add(c);
        }
        placed.Sort(BiggestFirst);
        return placed;

        bool Crowded(in GrassClump c, Vector2I at)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (!standing.TryGetValue(at + new Vector2I(dx, dz), out List<GrassClump> near))
                        continue;
                    foreach (GrassClump o in near)
                    {
                        float keep = (c.Radius + o.Radius) * Mathf.Lerp(gapThin, gapThick, c.Packed);
                        if ((c.X - o.X) * (c.X - o.X) + (c.Z - o.Z) * (c.Z - o.Z) < keep * keep)
                            return true;
                    }
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Sets a clump on the slope that best fits the ground across its whole width. Set by the
    /// ground at its root alone, a wide clump floats on one side and is buried on the other.
    /// Returns how far that slope still misses the ground at the clump's rim, in world units.
    /// </summary>
    private float SeatClump(ref GrassClump c)
    {
        c.Y = SampleGrassSurfaceY(c.Tile, c.X, c.Z);
        c.Up = Vector3.Up;
        if (!ContinuousGroundActive)
            return 0f;

        const int Points = 6;
        Span<float> rise = stackalloc float[Points];
        float reach = c.Radius * 0.7f;
        float mean = 0f;
        var slope = Vector2.Zero;
        for (int i = 0; i < Points; i++)
        {
            Vector2 way = Vector2.FromAngle(i * Mathf.Tau / Points);
            rise[i] = SampleGrassSurfaceY(c.Tile, c.X + way.X * reach, c.Z + way.Y * reach) - c.Y;
            mean += rise[i] / Points;
            slope += way * (rise[i] * 2f / (Points * reach));
        }

        // Half way between the middle and the rim, so a bump buries a little and floats a little.
        float lift = mean * 0.5f;
        float miss = Mathf.Abs(lift);
        for (int i = 0; i < Points; i++)
            miss = Mathf.Max(miss, Mathf.Abs(lift + slope.Dot(Vector2.FromAngle(i * Mathf.Tau / Points)) * reach - rise[i]));

        c.Y += lift;
        c.Up = new Vector3(-slope.X, 1f, -slope.Y).Normalized();
        return miss;
    }

    private static uint GrassHash(int x, int z, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + z * 668265263) ^ ((uint)seed * 2246822519u);
            h = (h ^ (h >> 15)) * 2654435761u;
            return h ^ (h >> 13);
        }
    }

    /// <summary>The n-th random number (0 to 1) of a clump's seed.</summary>
    private static float Random01(uint seed, uint n)
    {
        unchecked
        {
            uint h = (seed + n * 2654435769u) * 3266489917u;
            h = (h ^ (h >> 16)) * 668265263u;
            return (h ^ (h >> 15)) / 4294967296f;
        }
    }

    /// <summary>One chunk's clumps as a MultiMesh, written in a single buffer upload.
    /// Custom data is (hue 0 cool to 1 warm, rank in the chunk, a random number, thickness of the grass or 2 on forest).</summary>
    private MultiMesh BuildClumpMultiMesh(List<GrassClump> clumps, GrassShape shape, FastNoiseLite hues)
    {
        // The Compatibility renderer reads COLOR as black when custom data is on and
        // colours are off, so it always gets the colour slot.
        bool useColors = shape.Tint != Colors.White || RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";

        int stride = useColors ? 20 : 16;
        var buffer = new float[clumps.Count * stride];
        Vector3 low = Vector3.One * float.MaxValue, high = -low;
        float largest = 0f;

        for (int i = 0; i < clumps.Count; i++)
        {
            GrassClump c = clumps[i];
            var root = new Vector3(c.X, c.Y, c.Z);

            // Stretched one way and squeezed the other, so clumps of the same shape do not
            // look alike. A mesh taller than it is wide is held to the height of the grass.
            float radius = Mathf.Min(c.Radius, GrassBladeHeight * 1.5f / shape.Height) * Mathf.Lerp(shape.ScaleMin, shape.ScaleMax, Random01(c.Seed, 5));
            float stretch = Mathf.Lerp(0.82f, 1.2f, Random01(c.Seed, 10));
            bool forest = c.Tile.TerrainType == TileTerrainType.Forest;
            float height = radius * Mathf.Lerp(0.8f, 1.2f, Random01(c.Seed, 6)) * (forest ? 1.3f : 1f);
            var size = new Vector3(radius * stretch, height, radius / stretch);
            Basis basis = new Basis(new Quaternion(Vector3.Up, c.Up))
                * new Basis(Vector3.Up, Random01(c.Seed, 7) * Mathf.Tau) * Basis.FromScale(size);

            int o = i * stride;
            for (int row = 0; row < 3; row++)
            {
                Vector3 r = row == 0 ? basis.Row0 : row == 1 ? basis.Row1 : basis.Row2;
                buffer[o++] = r.X;
                buffer[o++] = r.Y;
                buffer[o++] = r.Z;
                buffer[o++] = root[row];
            }
            if (useColors)
            {
                buffer[o++] = shape.Tint.R;
                buffer[o++] = shape.Tint.G;
                buffer[o++] = shape.Tint.B;
                buffer[o++] = shape.Tint.A;
            }
            buffer[o++] = Mathf.Clamp(0.5f + hues.GetNoise2D(c.X, c.Z) * 0.5f + (Random01(c.Seed, 8) - 0.5f) * 0.9f, 0f, 1f);
            buffer[o++] = (i + 0.5f) / clumps.Count;
            buffer[o++] = Random01(c.Seed, 9);
            buffer[o] = forest ? 2f : c.Thick;

            low = low.Min(root);
            high = high.Max(root);
            largest = Mathf.Max(largest, radius * Mathf.Max(1.25f, shape.Height * 1.2f));
        }

        return new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = shape.Tiers[0],
            UseColors = useColors,          // both flags must precede InstanceCount
            UseCustomData = true,
            InstanceCount = clumps.Count,
            Buffer = buffer,
            // Grown by the largest clump: the shader widens a thinned clump by up to 1.5,
            // and wind leans a blade by up to about its height.
            CustomAabb = new Aabb(low, high - low).Grow(largest * 2f)
        };
    }

    /** 
    /// Per-blade surface height, sampled the same way props are (analytic
    /// blended-mesh sample) so grass and props sit at identical heights on
    /// slopes. Legacy mode falls back to the flat tile top.
    ///  */
    private float SampleGrassSurfaceY(TileData tile, float worldX, float worldZ)
    {
        if (UseBlendedTerrainMesh && tile.TileView != null)
            return HexMeshBuilder.SampleSurfaceWorldY(
                this, tile, worldX, worldZ, TerrainSolidFactor, TerrainTerraceSteps);

        return tile.TileView != null ? tile.TileView.GlobalPosition.Y : 0f;
    }

    private void ClearPainterlyGrass()
    {
        Node parent = PropParent ?? this;
        foreach (Node child in parent.GetChildren())
        {
            if (child.IsInGroup(PainterlyGrassGroup))
                child.QueueFree();
        }
    }

    private Material ResolvePainterlyGrassMaterial()
    {
        if (PainterlyGrassMaterial != null)
        {
            // Wire the board-wide imbuement lookup into the explicit material too.
            // This is the ONE thing the "used as-is" contract above gets an
            // exception for, and it is safe: the shader's use_imbuement_field
            // defaults to false, so a material that never reaches this call is
            // byte-for-byte the grass it always was.
            ImbuementField.Attach(PainterlyGrassMaterial as ShaderMaterial, this);
            GlyphGrassField.Attach(PainterlyGrassMaterial as ShaderMaterial);
            return PainterlyGrassMaterial;
        }

        if (_painterlyGrassMaterialCache != null)
            return _painterlyGrassMaterialCache;

        Shader shader = PainterlyGrassShader;
        if (shader == null && !string.IsNullOrEmpty(PainterlyGrassShaderPath))
            shader = GD.Load<Shader>(PainterlyGrassShaderPath);

        if (shader == null)
        {
            GD.PushWarning($"[HexGridManager] Painterly grass shader not found " +
                $"(assign PainterlyGrassShader, or place it at '{PainterlyGrassShaderPath}'). Grass skipped.");
            return null;
        }

        var sm = new ShaderMaterial { Shader = shader };
        sm.SetShaderParameter("wind_noise", WindNoise.CreateSeamless());
        ImbuementField.Attach(sm, this);
        GlyphGrassField.Attach(sm);
        _painterlyGrassMaterialCache = sm;
        return sm;
    }
}
