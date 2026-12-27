using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// HexGridManager.cs
//
// Purpose:        The combat hex grid. Node3D parent that owns
//                 every HexTile + TileData pair, exposes axial
//                 coord lookup / neighbours / distance helpers,
//                 manages tile highlight state machines (move /
//                 range / target / deployment), and applies
//                 visual updates after terrain modifier changes.
//                 Axial coordinate convention shared with
//                 OverworldHexGrid (2D).
// Layer:          System
// Collaborators:  HexTile.cs / TileData.cs (children),
//                 Unit.cs (PlaceOnTile / ClearOccupant),
//                 CombatManager.cs (spawns + queries),
//                 MapField.cs (seeded terrain/height field),
//                 every IEffect that touches tiles
// See:            README §3. The combat hex grid is the spatial
//                 substrate for every other combat system
//
// Generation rewrite (substrate pass):
//   - Seeded RandomNumberGenerator (_rng) drives ALL generation
//     randomness; same MapSeed → same map (matches OverworldHexGrid).
//   - MapField produces coherent elevation + moisture; terrain and
//     height are DERIVED from it and correlated (water in lows,
//     stone on ridges, forest in the wet mid-band).
//   - Removed AddTerrainHeightVariation (salt-and-pepper noise) and
//     SmoothTileHeights (it averaged hand-placed features back to
//     flat). The field is already smooth by construction.
//   - Layout skeletons + theme accents now layer ADDITIVELY on the
//     field instead of flood-filling over it.
//   - Theme landmark: the previously-unused Generate*Feature methods
//     are now wired as a central set-piece per theme.
//   - ApplyVisualToTile now assigns the exported terrain Material
//     when one is set (was dead code); falls back to flat colour
//     exactly as before when materials are unassigned.
//   - Optional, null-safe theme atmosphere (sun + WorldEnvironment).
// ============================================================

/// <summary>3D combat hex grid manager. Generates the grid procedurally, exposes axial-coord helpers (GetTile, GetNeighbors, Distance), and drives the highlight state machine across every <see cref="HexTile"/>. Each Tile is paired 1:1 with a <see cref="TileData"/> that holds the game-state side of the grid.</summary>
public partial class HexGridManager : Node3D
{


    [ExportGroup("Grid Generation")]
    [Export] public int GridWidth = 7;
    [Export] public int GridHeight = 6;
    [Export] public float HexRadius = 1f;
    [Export] public MapShape Shape = MapShape.Rectangle;
    [Export] public int MapRadius = 4;                                  // hexagon / triangle / blob size
    [Export(PropertyHint.Range, "0,1,0.05")] public float BlobErosion = 0.5f;

    /// <summary>Deterministic map seed. 0 = randomise on generation (and write the chosen seed back here).</summary>
    [Export] public int MapSeed = 0;
    /// <summary>Map recipe id from Data/Maps. When set and found, the recipe drives shape/terrain/features/atmosphere and overrides the enum Theme/Layout. Empty = use enum path.</summary>
    [Export] public string MapRecipeId = "";

    // Spawn conditions

    [ExportGroup("Spawn Settings")]
    [Export] public int SpawnZonePadding = 1;
    [Export] public int ReservedSpawnRadius = 1;
    [Export] public int PlayerSpawnCount = 3;
    [Export] public int EnemySpawnCount = 3;

    [ExportGroup("Gameplay Settings")]
    public bool BlocksMovementByHeight = false;

    // Debug and testing
    [ExportGroup("Debug Settings")]
    [Export] public bool UseDebugSpawnOverrides = false;
    [Export] public Vector2I DebugPlayerAnchor = new Vector2I(1, 1);
    [Export] public Vector2I DebugEnemyAnchor = new Vector2I(4, 2);
    public Vector2I PlayerLayoutAnchor { get; private set; }
    public Vector2I EnemyLayoutAnchor { get; private set; }

    // Map generation parameters
    [ExportGroup("Map Generation")]
    [Export] public MapLayoutType LayoutType = MapLayoutType.CentralClash;
    /// <summary>The overworld terrain this fight is located in (battlefield_naming_v1
    /// R2). CombatManager sets it from the encounter's SourceTerrain; the inspector
    /// value only matters for grid-only scenes (staging preview, F6). Drives the
    /// no-recipe fallbacks: field classification, accent set-pieces, atmosphere,
    /// and the default water profile.</summary>
    [Export] public OverworldHex.TerrainType Theme = OverworldHex.TerrainType.Grassland;
    [Export] public bool RandomizeLayout = false;

    // Density controls

    [ExportSubgroup("Map Presets")]
    [Export] public DensityMode DensityControlMode = DensityMode.Preset;
    [Export] public MapDensityPreset DensityPreset = MapDensityPreset.Standard;

    // Manual density controls (used if DensityControlMode is set to Manual)

    [ExportSubgroup("Manual Terrain Settings")]
    [Export(PropertyHint.Range, "0,1,0.05")] public float TerrainDensity = 0.5f;
    [Export(PropertyHint.Range, "0,1,0.05")] public float TerrainRoughness = 0.5f;
    [Export(PropertyHint.Range, "0,1,0.05")] public float ObstacleDensity = 0.4f;
    [Export(PropertyHint.Range, "0,1,0.05")] public float HeightVariation = 0.5f;

    [ExportGroup("Tile Settings")]
    [Export] public PackedScene HexTileScene3D;
    [Export] public PackedScene RockObstacleScene;
    [Export] public PackedScene CrystalObstacleScene;
    [Export] public Node3D ObstacleParent;

    [ExportGroup("Blended Terrain Mesh")]
    [Export] public bool UseBlendedTerrainMesh = true;
    [Export(PropertyHint.Range, "0.4,0.9,0.01")] public float TerrainSolidFactor = 0.75f;

    /// <summary>
    /// Shape of the slope between a tile's flat top and its edge. 0 = straight ramp, which
    /// leaves a hard crease where the flat top ends (every tile reads as a hexagonal
    /// plateau). 1 = the slope starts level and steepens toward the edge, so two
    /// neighbours join in one S-curve and the crease is gone. Applies to every terrain.
    /// </summary>
    [Export(PropertyHint.Range, "0,1,0.05")] public float TerrainRampEase = 1f;
    [Export(PropertyHint.Range, "0,4,1")] public int TerrainTerraceSteps = 0;
    /// <summary>World-unit height of the rolling micro-relief on tile tops. 0 = flat (old behaviour). Start ~0.15.</summary>
    [Export(PropertyHint.Range, "0,0.6,0.01")] public float TerrainNoiseAmplitude = 0.15f;

    /// <summary>Spatial frequency of the top-surface noise. Higher = tighter, busier bumps. Start ~0.6.</summary>
    [Export(PropertyHint.Range, "0.05,2,0.05")] public float TerrainNoiseFrequency = 0.6f;

    /// <summary>Inner-hex subdivision. 1 = old flat fan, 3-4 = rolling relief. Higher = smoother bumps but more verts per tile.</summary>
    [Export(PropertyHint.Range, "1,6,1")] public int TerrainNoiseSubdiv = 5;

    /// <summary>
    /// Height-step difference above which an edge renders as a sheer cliff
    /// AND (when BlockMovementAtCliffs) movement across it is blocked. One number
    /// drives both, so the visual and the rules can never disagree.
    /// </summary>
    [Export(PropertyHint.Range, "1,5,1")] public int CliffHeightThreshold = 2;

    /// <summary>
    /// Block unit movement across cliff edges. Leave this on. Rendering
    /// impassable-looking cliffs that units can walk up is a readability lie.
    /// </summary>
    [Export] public bool BlockMovementAtCliffs = true;

    private float _lastWorldFloor = -1.0f;

    [ExportGroup("Terrain Textures")]
    /// <summary>Use the splat shader with per-terrain textures. Off = vertex-colour blending (Route A look).</summary>
    [Export] public bool UseTerrainTextures = true;
    [Export] public Texture2D GrassTexture;
    [Export] public Texture2D GrassNormal;
    [Export] public Texture2D ForestTexture;
    [Export] public Texture2D ForestNormal;
    [Export] public Texture2D StoneTexture;
    [Export] public Texture2D StoneNormal;
    [Export] public Texture2D WaterTexture;
    [Export] public Texture2D WaterNormal;
    [Export] public Texture2D IceTexture;
    [Export] public Texture2D IceNormal;
    [Export] public Texture2D LavaTexture;
    [Export] public Texture2D LavaNormal;
    [Export] public Texture2D ArcaneTexture;
    [Export] public Texture2D ArcaneNormal;
    [Export] public Texture2D SandTexture;
    [Export] public Texture2D SandNormal;
    /// <summary>All source textures are normalised to this square size when packed.</summary>
    [Export] public int TerrainTextureSize = 512;
    /// <summary>World units → UV. Lower = bigger texture features.</summary>
    [Export(PropertyHint.Range, "0.05,1,0.01")] public float TerrainTextureScale = 0.22f;

    /// <summary>Optional authored terrain material. When set, it's used as the splat
    /// template (so pastel/ground-detail uniforms are editable + persistent in a .tres)
    /// instead of the code-built one. Its terrain_textures/normals/scale are still set
    /// from the exports below, so you don't hand-wire the texture arrays.</summary>
    [Export] public ShaderMaterial TerrainMaterialOverride;

    /// <summary>Skip the extra 2D MSAA resolve for the battlefield HUD on Apple silicon.
    /// The 3D quality preset and the window resolution stay in effect.</summary>
    [Export] public bool SingleSampleMacHud;

    private Viewport.Msaa? _previousCanvasMsaa;

    private ShaderMaterial _terrainMaterialTemplate;

    [ExportSubgroup("Per-Terrain Noise")]
    [Export] public float GrassNoiseAmp = 0.18f;
    [Export] public float GrassNoiseFreq = 0.55f;

    [Export] public float ForestNoiseAmp = 0.22f;
    [Export] public float ForestNoiseFreq = 0.7f;

    [Export] public float StoneNoiseAmp = 0.52f;
    [Export] public float StoneNoiseFreq = 0.68f;

    [Export] public float WaterNoiseAmp = 0.03f;
    [Export] public float WaterNoiseFreq = 0.4f;

    [Export] public float IceNoiseAmp = 0.06f;
    [Export] public float IceNoiseFreq = 0.5f;

    [Export] public float LavaNoiseAmp = 0.15f;
    [Export] public float LavaNoiseFreq = 0.9f;

    [Export] public float ArcaneNoiseAmp = 0.20f;
    [Export] public float ArcaneNoiseFreq = 0.30f;

    [Export] public float SandNoiseAmp = 0.14f;
    [Export] public float SandNoiseFreq = 0.30f;

    // Parent for all scattered prop fields (painterly grass/flowers/rocks/canopy).
    [ExportGroup("Tile Props")]
    [Export] public Node3D PropParent;

    // Theme atmosphere (all optional; null = no-op, zero regression)
    [ExportGroup("Theme Atmosphere")]
    [Export] public DirectionalLight3D ThemeSun;
    [Export] public WorldEnvironment ThemeWorldEnvironment;
    [Export] public PackedScene LandmarkScene;

    // Runtime data structures
    public List<SpawnZone> SpawnZones { get; private set; } = new();
    public List<SpawnSlot> SpawnSlots { get; private set; } = new();
    public Vector3 GridBoundsMin { get; private set; }
    public Vector3 GridBoundsMax { get; private set; }
    private readonly HashSet<Vector2I> ReservedTiles = new();

    public readonly Dictionary<Vector2I, TileData> Tiles = new();

    /// <summary>Battlefield E4: tiles a telegraphed destructive map event will hit next
    /// round. Enemy pathing treats them as hazard-cost; CombatManager fills/clears them.</summary>
    public readonly HashSet<Vector2I> TelegraphedTiles = new();

    // Seeded RNG for all generation randomness. Initialised at the top of GenerateMap.
    private RandomNumberGenerator _rng = new();

    private Vector2I _centerCoord;
    private float _layoutMinX;
    private float _layoutMaxX;

    // Enums

    public enum MapLayoutType
    {
        CentralClash,
        SplitLanes,
        RingCourtyard,
        OpenField,
        Chokepoint,
        HighGround,
        ScatteredCover
    }

    public enum SpawnSide
    {
        Player,
        Enemy,
        Neutral
    }

    public class SpawnSlot
    {
        public Vector2I Coord;
        public SpawnSide Side;
        public int TeamId;
        public bool IsOccupied;
    }

    public class SpawnZone
    {
        public SpawnSide Side;
        public int TeamId;
        public Vector2I Anchor;
        public List<Vector2I> Tiles = new();
    }

    public enum DensityMode
    {
        Preset,
        Manual
    }

    public enum MapDensityPreset
    {
        Sparse,
        Standard,
        Dense,
        Wild
    }

    // Structures

    /// <summary>The combat grid currently in the tree, for code that has a unit but
    /// no grid reference (Unit.ApplyDamage reads cover through it). Set on ready,
    /// cleared on exit. Null outside combat and in headless card tests, and every
    /// reader must treat null as "no cover".</summary>
    public static HexGridManager Current { get; private set; }

    public override void _EnterTree()
    {
        base._EnterTree();
        Current = this;
        if (SingleSampleMacHud && OS.HasFeature("macos") && OS.HasFeature("arm64")
            && GetViewport() is Window window && window.Msaa2D == Viewport.Msaa.Msaa2X)
        {
            _previousCanvasMsaa = window.Msaa2D;
            window.Msaa2D = Viewport.Msaa.Disabled;
        }
    }

    public override void _ExitTree()
    {
        ClearGrassTracks();
        ClearGrassMarks();
        if (_previousCanvasMsaa is Viewport.Msaa previous && GetViewport() is Window window)
        {
            if (window.Msaa2D == Viewport.Msaa.Disabled)
                window.Msaa2D = previous;
            _previousCanvasMsaa = null;
        }
        base._ExitTree();
        if (Current == this)
            Current = null;
    }

    public override void _Ready()
    {
        // Generation is normally driven by CombatManager, which sets the recipe /
        // density / seed first, then calls GenerateMap(). As a fallback for opening
        // a grid-only scene on its own, self-generate after the frame settles, but
        // only if nothing has already generated the grid.
        CallDeferred(nameof(AutoGenerateIfEmpty));
    }

    private void AutoGenerateIfEmpty()
    {
        if (Tiles.Count > 0)
            return;

        GenerateMap();
    }

    public TileData GetTile(Vector2I axial) =>
        Tiles.TryGetValue(axial, out var t) ? t : null;

    public HexTile GetTileView(Vector2I axial) =>
        Tiles.TryGetValue(axial, out var t) ? t.TileView : null;

    public Vector3 AxialToWorld(Vector2I coord)
    {
        int q = coord.X;
        int r = coord.Y;

        float x = HexRadius * 1.5f * q;
        float z = HexRadius * Mathf.Sqrt(3f) * (r + q / 2f);

        return new Vector3(x, 0f, z);
    }

    private static readonly Vector2I[] HexDirs =
    {
        new Vector2I(1, 0),
        new Vector2I(1, -1),
        new Vector2I(0, -1),
        new Vector2I(-1, 0),
        new Vector2I(-1, 1),
        new Vector2I(0, 1)
    };

    public List<Vector2I> GetNeighbors(Vector2I coord)
    {
        var result = new List<Vector2I>();

        foreach (var dir in HexDirs)
        {
            var next = coord + dir;
            if (Tiles.ContainsKey(next))
                result.Add(next);
        }

        return result;
    }

    private Vector2I GetRandomCoord()
    {
        var keys = new List<Vector2I>(Tiles.Keys);
        if (keys.Count == 0)
            return Vector2I.Zero;

        return keys[_rng.RandiRange(0, keys.Count - 1)];
    }

    private Vector2I GetRandomNearbyCoord(Vector2I center, int radius)
    {
        var candidates = new List<Vector2I>();

        foreach (var coord in Tiles.Keys)
        {
            if (Distance(center, coord) <= radius && !IsReserved(coord))
                candidates.Add(coord);
        }

        if (candidates.Count == 0)
            return center;

        return candidates[_rng.RandiRange(0, candidates.Count - 1)];
    }

    private Vector2I GetMidpoint(Vector2I a, Vector2I b)
    {
        // A place's fight may name the ground between its two sides (a junction the
        // fight turns at). Between the layout anchors, that is the midpoint.
        if (PlaceMiddleBetween(a, b) is Vector2I placeMiddle)
            return placeMiddle;
        return new Vector2I((a.X + b.X) / 2, (a.Y + b.Y) / 2);
    }

    /// <summary>U3c: hex distance, extracted STATIC so callers with no grid
    /// reference (Unit's damage path, for the veil aura) share this exact formula
    /// rather than re-deriving it. Same no-parallel-formula rule as MitigateCore.</summary>
    public static int AxialDistance(Vector2I a, Vector2I b)
    {
        int ax = a.X, az = a.Y, ay = -ax - az;
        int bx = b.X, bz = b.Y, by = -bx - bz;

        return (Math.Abs(ax - bx) + Math.Abs(ay - by) + Math.Abs(az - bz)) / 2;
    }

    public int Distance(Vector2I a, Vector2I b) => AxialDistance(a, b);

    public int Distance(HexTile a, HexTile b) => Distance(a.Axial, b.Axial);

    public int Distance(TileData a, TileData b) => Distance(a.Axial, b.Axial);

    private void CenterCameraOverGrid()
    {
        // Sibling path first; fall back to a tree-wide search so the camera is
        // NEVER left on its placeholder bounds. Unframed bounds are what let
        // the rig pan off-board, zoom to orbit, and dip under the rim.
        var controller = GetNodeOrNull<CameraController>("../CameraController")
            ?? GetTree().Root.FindChild("CameraController", recursive: true, owned: false) as CameraController;
        if (controller == null)
        {
            GD.PushError("[HexGridManager] CameraController not found anywhere in the tree. " +
                "Camera bounds/zoom limits NOT applied; the rig is running on placeholder bounds.");
            return;
        }

        controller.FrameGrid(GridBoundsMin, GridBoundsMax);
        // How much world exists to look at: the far field (radius 0 turns containment
        // off when no far field was built). FrameGrid cleared the previous map's extent.
        controller.SetWorldExtent(WorldExtentCenter, WorldExtentRadius, WorldFloorY);

        Vector3 center = (GridBoundsMin + GridBoundsMax) * 0.5f;
        GD.Print($"Grid center: {center}");
    }

    // Map Generation

    // The headless map verifier stops after the same rules and deployment
    // pass that a live fight uses. It needs no scenery, meshes or camera.
    internal MapField GenerateBoard()
    {
        InitRng();
        ResolveRecipe();          // may override Shape/size from the recipe; null = enum path
        PrepareInteriorGeneration(); // hand back the splat template; an interior flattens the tile tops (Interior partial)
        GenerateBaseGrid();
        ClearReservedTiles();

        if (RandomizeLayout && _activeRecipe == null)
        {
            var values = Enum.GetValues<MapLayoutType>();
            LayoutType = values[_rng.RandiRange(0, values.Length - 1)];
        }

        ApplyDensityPreset();
        ResolveDeployment();      // battlefield_variety_spec_v1 §3: rolls the axis + variant; no-op without a deployments block
        DetermineLayoutAnchors();
        ApplyPlaceAnchors();      // a place's fight names its own two ends (HexGridManager.Places.cs)

        MapField field = _activeRecipe != null ? BuildFieldFromRecipe(_activeRecipe) : BuildField();
        ApplyFieldTerrainAndHeight(field);

        // Skeleton phase (pre-spawn): recipe skeleton features, or the enum layout.
        if (_activeRecipe != null)
            RunRecipeFeatures(_activeRecipe, "skeleton");
        else
            GenerateLayoutSkeleton();

        PaintActivePlace();       // the place's ground, buildings, walls and props, before anyone is seated

        GenerateSpawnPlan();

        // Accent phase (post-spawn): recipe accent features, or enum theme + landmark.
        if (_activeRecipe != null)
        {
            RunRecipeFeatures(_activeRecipe, "accent");
        }
        else
        {
            ApplyThemeToLayout();
            PlaceThemeLandmark();
        }

        ApplyObstruction();   // C8: a wall across the board with a gate (HexGridManager.Obstruction.cs)

        EnsureReservedTilesArePlayable();
        EnsureConnectivityBetweenSpawns();
        EnsureReachConnectivity();   // C2: the party can walk to the marked ground (HexGridManager.Reach.cs)

        // Use the actual deployments to place cover, then measure the result.
        FinishTacticalLayout();

        // Guarantee pass (E2.1 #4): cap initial hazards AFTER connectivity so a
        // recipe (or dense element ring) can't hand the player a mostly-lava map.
        EnforceHazardCap();
        return field;
    }

    /// <summary>Builds the combat board and the scenery around it from the configured recipe and seed.</summary>
    public void GenerateMap()
    {
        MapField field = GenerateBoard();

        // Vista DATA must exist before the playable meshes build (edge tiles
        // blend outward into it); vista MESHES build after ApplyTileVisuals,
        // once _lastWorldFloor + the splat template exist. See HexGridManager.Vista.cs.
        GenerateVistaRing(InteriorActive ? null : field);   // indoors there is no world past the board
        PaintPlaceScenery();      // the place's streets carry on past the board (HexGridManager.Places.cs)

        // Water bodies (playable + vista water) must sit in real basins dug
        // below their banks BEFORE heights bake. See WaterPlane partial.
        DigWaterBasins();

        // An interior's laid floor goes on its own copy of the splat template, BEFORE
        // the sand style, the heights and the horizon write to whichever template is
        // current (Interior partial; the copy is handed back at the top of the next
        // generation).
        ApplyInteriorGroundStyle();

        // Per-recipe sand palette into the shared splat template, before
        // tiles duplicate it in ApplyTileVisuals. See Visuals partial.
        ApplyRecipeSandStyle();
        PrepareRockContacts();   // share one mask before tiles duplicate the terrain material
        PrepareRootGround();

        ApplyTileHeights();

        // Atmosphere BEFORE the vista meshes (camera_lens_slice1). Tiles duplicate the
        // splat template in SetGeneratedMesh, so the horizon_color that ApplyHorizon
        // pushes must already be on the template, or every VISTA tile melts toward the
        // PREVIOUS fight's fog colour. (Playable tiles duplicate earlier, inside
        // ApplyTileHeights, but never read horizon_color.) ApplyHorizon only needs
        // _lastWorldFloor, which ApplyTileHeights has just computed.
        PrepareInteriorEnvironment();   // an interior writes its atmosphere to its own copy (Interior partial)
        if (_activeRecipe?.Atmosphere != null)
            ApplyRecipeAtmosphere(_activeRecipe.Atmosphere);
        else
            ApplyThemeAtmosphere();
        // Settled snow on rocks, stone tops and ledges. Always set, 0 included: the
        // shader global outlives the fight (SnowCover partial).
        ApplySnowCover(_activeRecipe?.Atmosphere?.SnowCover ?? 0f);
        ApplyCameraLens();        // combat lens + fog compensation (FarField partial)
        ApplyInteriorBackground(); // no sky indoors

        ApplyTileVisuals();
        BuildVistaMeshes();
        BuildArenaBoundary();
        BuildFarField(InteriorActive ? null : field);     // landscape beyond the vista (FarField partial); none indoors

        SpawnObstacleVisuals();
        if (InteriorActive)
        {
            // A hall floor grows no grass and sheds no scree; the set dresses it instead.
            ClearPainterlyGrass();
            ClearFlowerProps();
            ClearRockProps();
            ClearCanopyProps();
        }
        else
        {
            SpawnPainterlyGrass();
            SpawnFlowerProps();
            SpawnRockProps();
            SpawnCanopyProps();
        }
        RememberPropGround();     // so they can follow the ground if it moves mid-fight
        SpawnWaterPlane();
        RefreshAllTileLabels();

        RecomputeGridBounds();
        BuildInteriorSet();       // the set around the board, or clear a previous map's (Interior partial)
        CenterCameraOverGrid();
    }

    private void InitRng()
    {
        _rng = new RandomNumberGenerator();

        if (MapSeed == 0)
        {
            _rng.Randomize();
            do
            {
                MapSeed = (int)_rng.Randi();
            } while (MapSeed == 0);
        }
        // Start at the recorded seed even on the first, random launch.
        _rng.Seed = (ulong)MapSeed;
    }

    /// <summary>Recomputes GridBoundsMin/Max from actual tile-top positions,
    /// INCLUDING height. Must run after ApplyTileHeights, because GenerateBaseGrid's
    /// initial bounds are captured before heights exist and sit at Y = 0.</summary>
    private void RecomputeGridBounds()
    {
        bool first = true;
        Vector3 min = Vector3.Zero, max = Vector3.Zero;

        foreach (var tile in Tiles.Values)
        {
            if (tile.TileView == null)
                continue;

            var p = tile.TileView.GlobalPosition; // tile origin = top surface
            if (first)
            {
                min = p;
                max = p;
                first = false;
            }
            else
            {
                min = new Vector3(Mathf.Min(min.X, p.X), Mathf.Min(min.Y, p.Y), Mathf.Min(min.Z, p.Z));
                max = new Vector3(Mathf.Max(max.X, p.X), Mathf.Max(max.Y, p.Y), Mathf.Max(max.Z, p.Z));
            }
        }

        // Pad XZ by one hex so border tiles sit fully inside the framed volume.
        min -= new Vector3(HexRadius, 0f, HexRadius);
        max += new Vector3(HexRadius, 0f, HexRadius);

        GridBoundsMin = min;
        GridBoundsMax = max;
    }

    private Vector2I NearestTileTo(Vector3 target)
    {
        Vector2I best = Vector2I.Zero;
        float bestDist = float.MaxValue;
        bool found = false;

        foreach (var c in Tiles.Keys)
        {
            float d = (AxialToWorld(c) - target).LengthSquared();
            if (!found || d < bestDist)
            {
                bestDist = d;
                best = c;
                found = true;
            }
        }

        return best;
    }

    private Vector2I GetRandomCentralCoord()
    {
        var candidates = new List<Vector2I>();

        foreach (var coord in Tiles.Keys)
        {
            if (Distance(coord, _centerCoord) <= 3)
                candidates.Add(coord);
        }

        if (candidates.Count == 0)
            return GetRandomCoord();

        return candidates[_rng.RandiRange(0, candidates.Count - 1)];
    }

    // Terrain helpers

    public List<Vector2I> GetNeighborCoords(Vector2I coord)
    {
        // Axial hex directions
        var dirs = new Vector2I[]
        {
            new(1, 0), new(1, -1), new(0, -1),
            new(-1, 0), new(-1, 1), new(0, 1)
        };

        var result = new List<Vector2I>();
        foreach (var d in dirs)
            result.Add(coord + d);
        return result;
    }
}
