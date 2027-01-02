using Godot;
using System.Collections.Generic;

// ============================================================
// ExpeditionWindow3D.cs
//
// Purpose:        Stage-2 PROTOTYPE: the expedition window rendered
//                 in 3D. The payoff of the convergence refactor: a
//                 renderer that takes the SAME data the live run uses
//                 (WorldData + ExpeditionFogModel + WindowOverlayModel
//                 + a party coord) and draws a bounded window (the
//                 ~469-hex disc) with fog-of-war, a party pawn,
//                 fog-gated POI markers, and click-to-move with real
//                 movement-cost feedback. Because every expedition
//                 RULE now reads through those models (Steps 1–4b),
//                 this view can drive an actual run's logic without
//                 the 2D OverworldHexGrid scene.
//
// Layer:          UI (expedition view, 3D prototype)
// Collaborators:  WorldData / ExpeditionFogModel / WindowOverlayModel
//                 (the data it renders, the run's authorities),
//                 OverworldMovementCost (WorldTile? overloads, Step 3),
//                 HexCoord (disc + neighbours), UITheme (colors),
//                 WorldAtlas3D (shares the render vocabulary),
//                 ExpeditionManager (its host)
// See:            docs/archive/atlas_expedition_convergence_v1.md (Stage 2)
//
// COLOR NOTE: the terrain base-colour / ocean-dissolve / grade helpers
// now live in the shared Hex3DPalette (used by WorldAtlas3D too), so a
// terrain re-tune touches ONE place and both 3D views follow. Kept local
// here: fog handling, per-tile Jitter (this view salts a &0xFFFF hash,
// distinct noise from the Atlas), TileHeight, decorations, and PoiColor
// (POIType, vs the Atlas's PoiKind). The 2D StrategicView still carries
// its own copy. It renders unlit quads and retires only IF the 3D atlas
// can be scaled to serve as the strategic view.
// ============================================================

using TT = OverworldHex.TerrainType;
using Fog = OverworldHex.FogState;
using Site = OverworldHex.POIType;

/// <summary>Renders one expedition window in 3D inside its own SubViewport. Fog-aware:
/// Hidden tiles are a dark void slab, Silhouette shows terrain shape dimmed with no
/// contents, Revealed is full color with decorations + POI markers. Click an adjacent
/// non-water tile to walk the party (reveals vision as it goes); move options show the
/// true step cost via <see cref="OverworldMovementCost"/>, the same numbers the live
/// run charges. Coordinates are world OFFSET coords for the standalone harness (the
/// window is a disc of the world); the live wiring maps local→world in the manager.</summary>
public partial class ExpeditionWindow3D : Node3D
{
    // ── Layout (flat-top, odd-q; matches WorldAtlas3D / HexCoord) ──────────
    private const float HexR = HexField3D.HexR;
    private const float FogSlabHeight = 0.25f;   // flat height for unexplored (Hidden) fog tiles
    private static readonly float ColSpacing = HexField3D.ColSpacing;
    private static readonly float RowSpacing = HexField3D.RowSpacing;

    private const float VoidSlabHeight = HexField3D.VoidSlabHeight;

    // ── Config ──────────────────────────────────────────────────────────────
    [Export] public int WindowRadius = 12;

    // ── Data (the run's authorities) ────────────────────────────────────────
    private WorldData _world;
    private ExpeditionFogModel _fog;
    private WindowOverlayModel _overlay;
    private Vector2I _center;   // window center, offset coords
    private Vector2I _party;    // party position, offset coords
    private List<Vector2I> _windowTiles = new();

    public bool AcceptInput = false;

    /// <summary>Fired when the player clicks a legal adjacent tile;
    /// the host translates it to a run move. The coord is in the renderer's space
    /// (world offset; the host feeds and reads the same space).</summary>
    public event System.Action<Vector2I> MoveRequested;

    /// <summary>Fired as the mouse moves over a tile (world-offset coord), so the host can drive the
    /// tile tooltip the 2D grid drives via HexHovered. <see cref="TileUnhovered"/> fires when the
    /// cursor leaves all tiles.</summary>
    public event System.Action<Vector2I> TileHovered;
    public event System.Action TileUnhovered;

    /// <summary>The words a frontier lure carries (world-offset coord in). The live
    /// host supplies the signal its tooltip gives, so label and tooltip never
    /// disagree. When null, the label falls back to the POI kind.</summary>
    public System.Func<Vector2I, string> LureLabel;
    /// <summary>Is this beacon the pinned campus project's site? It takes the objective's colour.</summary>
    public System.Func<Vector2I, bool> LureIsProject;

    /// <summary>The field, P4 (world-offset coord in): 1 a guard stands here, 2 a guard holds
    /// this ground, 3 the edge of the outing's province, 0 nothing.</summary>
    public System.Func<Vector2I, int> FieldMark;

    /// <summary>SP1 (world-offset coord in): true when the site on this tile is not yet known.
    /// It draws as a grey mark that does not show its kind.</summary>
    public System.Func<Vector2I, bool> SiteHidden;
    public System.Func<string, string> RegionOf;

    private ExpeditionMiniatures.Region ArtFor(in WorldTile tile)
    {
        if (RegionOf == null) return null;
        return ExpeditionMiniatures.RegionFor(string.IsNullOrEmpty(tile.KingdomId)
            ? "frontier_wilds" : RegionOf(tile.KingdomId));
    }
    /// <summary>WG2: the weather over a tile of the table. The table is in world coordinates and
    /// the weather in the window's local ones, so the manager answers.</summary>
    public System.Func<Vector2I, WeatherType> WeatherAtTile;
    public System.Func<Vector2I, Vector2I> LocalOfTile;
    public System.Func<Vector2I, int, bool, string> StepPrice;
    /// <summary>WG2: true for a tile inside the seep the party came for.</summary>
    public System.Func<Vector2I, bool> SeepTile;

    /// <summary>Knowledge ladder L4b1 (D220): the standing rumors' rings, world-offset coords
    /// in: each ring's center, its radius in tiles and its label. The live host supplies them.</summary>
    public System.Func<List<(Vector2I center, int radius, string label)>> LeadRings;

    /// <summary>What spells and deals left on the ground, world-offset coords in: a tint for the
    /// tile and a word over it ("" for none).</summary>
    public System.Func<List<(Vector2I tile, Color tint, string label)>> SpellMarks;

    // ── Scene ───────────────────────────────────────────────────────────────
    private Camera3D _camera;
    private GeometryInstance3D _landLayer;      // welded ArrayMesh (stage 2) or MultiMesh fallback
    private MeshInstance3D _waterLayer;         // painterly water surface (combat shader reuse, 2026-08-27)
    private GeometryInstance3D _canvasLayer;    // Hidden fog = unpainted canvas (welded sheet or MultiMesh fallback)
    private Node3D _mistLayer;                  // 2026-08-21 rev 2: volumetric mist stack (deck + 2 wisp sheets)
    private readonly List<ShaderMaterial> _mistMats = new();   // deck, wispA, wispB: restyled live by ApplySurround
    private MeshInstance3D _riverLayer;         // A9b: one winding ribbon mesh (RiverMesh)
    private MeshInstance3D _roadLayer;          // stage 2: ground-following ribbon too
    private readonly List<Node3D> _decor = new();
    private readonly List<Node3D> _nearDressing = new();
    private readonly List<Node3D> _groveDetails = new();
    private bool _showDressing = true;
    private bool _showGroveDetails = true;
    private readonly List<Node3D> _markers = new();
    private readonly List<Node3D> _entities = new();   // moving entities: enemy patrols + roamer
    private readonly List<Node3D> _moveHints = new();
    private readonly List<Node3D> _stridePath = new();   // §3.4 stride-order preview ribbon
    private readonly List<Node3D> _targetTiles = new();  // S2 spell-targeting range

    private Node3D _pawn;

    private const float PawnHopSeconds = 0.18f; // Standalone castle preview only.
    private Vector2I? _edgeStart;
    private bool _departure, _landing, _onBridge, _onFord, _onRoad;
    private float _turnFrom, _turnTo, _progress;
    private MeshInstance3D _dust, _ripple;
    private readonly List<(Node3D part, Vector3 rest, int walker)> _walkers = new();

    private Vector3 _camTarget = Vector3.Zero;
    private float _camDist = 26f;
    private float _camYaw = 0f;   // camera orbit yaw (Q/E rotate); 0 = looking down +Z as before
    // Max zoom is the Inspector-editable MaxZoom export (default 36, was a const
    // 60) so pulling out frames the projection + table + figures instead of
    // shrinking the map to a dot in a black chamber.
    private const float CamDistMin = 8f;
    private const float CamRotateSpeed = 1.8f;   // rad/s for Q/E
    private const float CamPanSpeed = 1.1f;      // WASD pan speed as a fraction of zoom distance per second
    // Deadzone "leash": how far (as a fraction of the current zoom distance, so it
    // stays screen-relative) the party may drift from the camera focus before the
    // camera eases to follow. Inside this radius the world holds still and the pawn
    // walks; past it the camera trails just enough to keep the pawn in frame.
    private const float CamLeashFactor = 0.27f;
    private float _zoomGoal = 26f;
    private Vector2 _pressPoint;
    private Vector3 _dragAnchor;
    private Tween _follow;
    private Tween _walk;
    private Vector3? _walkGoal;
    private Vector2I? _hoverTile;
    private readonly List<(Node3D node, Vector2I tile)> _siteDetails = new();
    private readonly Dictionary<Vector2I, string> _siteNames = new();
    private readonly Dictionary<Vector2I, Label3D> _inspection = new();
    private readonly List<(Label3D warning, Vector2I tile)> _huntWarnings = new();
    private readonly List<(Node3D node, Vector2I tile)> _stepDetails = new();
    private readonly List<(Node3D node, Vector2I tile)> _patrolDetails = new();

    // The travel view keeps threats and objectives. Hold Alt to inspect the whole field.
    private void ShowDetails(List<(Node3D node, Vector2I tile)> items, bool all)
    {
        foreach (var (node, tile) in items)
        {
            bool visible = all || tile == _hoverTile;
            if (node.Visible != visible)
                node.Visible = visible;
        }
    }

    private Vector3 GroundUnder(Vector2 screen)
    {
        Vector3 start = _camera.ProjectRayOrigin(screen);
        Vector3 ray = _camera.ProjectRayNormal(screen);
        return ray.Y < -0.05f ? start - ray * (start.Y / ray.Y) : _camTarget;
    }

    private void FollowTo(Vector3 target)
    {
        _follow?.Kill();
        if (ReducedMotion)
        {
            _camTarget = target;
            PlaceCamera();
            return;
        }
        _follow = CreateTween();
        _follow.TweenMethod(Callable.From((Vector3 v) => { _camTarget = v; PlaceCamera(); }),
                            _camTarget, target, 0.23)
               .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
    }
    private bool _dragging, _dragMoved;

    public override void _Ready()
    {
        BuildEnvironment();
        // Building a new silhouette reads primitive geometry back from the
        // renderer. Do it before the first order, independently of discovery.
        foreach (Site kind in System.Enum.GetValues<Site>())
            ExpeditionMiniatures.SiteMesh(kind, PoiColor(kind));
        ExpeditionMiniatures.Barricade();
        ExpeditionMiniatures.Patrol();
        ExpeditionMiniatures.Wagon();
        _camera = new Camera3D { Name = "WindowCamera", Far = 400f };
        AddChild(_camera);

        if (_world != null)
            RebuildAll(frameCamera: true);
    }

    /// <summary>Inject the live run's data and render. The thesis in one call: the same
    /// models the 2D run drives, handed to a 3D view.</summary>
    public void SetWindow(WorldData world, ExpeditionFogModel fog, WindowOverlayModel overlay,
                          Vector2I center, Vector2I party, bool frameCamera = true)
    {
        FinishMovementLayers();
        // A different WORLD invalidates the cached city grounds (settlement
        // indices and positions belong to the old world; the per-step refresh
        // only diffs reveal counts, not world identity).
        if (!ReferenceEquals(_world, world)) FreeAllCityGrounds();
        _resetView |= !ReferenceEquals(_world, world) || _lastRadius != WindowRadius;
        _windowMoved = _center != center;
        _lastRadius = WindowRadius;
        RecordReveals(fog, frameCamera || !ReferenceEquals(_world, world));
        _world = world; _fog = fog; _overlay = overlay;
        _center = center; _party = party;
        if (_resetView || _windowMoved || frameCamera) ComputeWindowTiles();
        if (IsInsideTree())
            RebuildAll(frameCamera);
    }

    /// <summary>Fill _windowTiles (Vector2I) from the disc around _center. WorldData.Disc
    /// returns (col,row) tuples; the renderer works in Vector2I throughout.</summary>
    private void ComputeWindowTiles()
    {
        _windowTiles = new List<Vector2I>();
        foreach (var (c, r) in _world.Disc(_center.X, _center.Y, WindowRadius))
            _windowTiles.Add(new Vector2I(c, r));
    }

    // ── Environment + camera ────────────────────────────────────────────────

    private void BuildEnvironment()
    {
        _env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = UITheme.WorldDeep,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            // Travel uses a softer key than the atlas to protect highlights on ridges.
            AmbientLightColor = new Color(0.55f, 0.56f, 0.60f),
            AmbientLightEnergy = 0.5f,
        };
        // Screen-space AO (Forward+ only, which this project is). The one
        // post effect that adds contact and cavity shade to a lit surface
        // without touching the palette: valleys between crests, tree bases,
        // the foot of the barrel wall. LightAffect lets it bite into the sun's
        // light too, not only the fill, or the toon bands would erase it.
        _env.SsaoEnabled = ChamberSsao;
        _env.SsaoRadius = SsaoRadius;
        _env.SsaoIntensity = SsaoIntensity;
        _env.SsaoLightAffect = 0.35f;
        AddChild(new WorldEnvironment { Environment = _env });
        ApplySurround();
        var sun = new DirectionalLight3D
        {
            LightColor = new Color(1f, 0.97f, 0.90f, 1f),
            LightEnergy = SunEnergy,
            ShadowEnabled = true,
            // SHADOW-MAP HYGIENE (the "lines everywhere + spotted shadows"
            // fix). The old rig projected acne artifacts across every tile:
            // - MaxDistance 120 over a ~50-unit scene wasted >half the depth
            //   range → coarse texels → their grid stamped as regularly
            //   spaced straight stripes on the gently sloped tops (the toon
            //   light() multiplies raw ATTENUATION at full albedo contrast,
            //   so acne shows far harder than under PBR).
            // - Blur 3 spread the PCF sampling noise into a visible stipple
            //   ("spotted shadows") instead of hiding it.
            // - Orthogonal single-split: uniform texel density, no split
            //   seams, max precision for a small fixed-size scene.
            DirectionalShadowMaxDistance = 45f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            ShadowBlur = 1.0f,
            ShadowBias = 0.3f,
            ShadowNormalBias = SunShadowNormalBias,
        };
        AddChild(sun);
        sun.RotationDegrees = new Vector3(SunPitchDeg, SunYawDeg, 0f);
        _sun = sun;
    }

    // ── Surround / unexplored look (three switchable styles, cycle with B) ───
    // The world used to be a hard-edged pale slab floating in black. Each style
    // reconfigures FOUR things together so it reads as one intentional look:
    // the background colour, distance fog (dissolves the mesh edge so there's
    // no floating rectangle), the unexplored-tile tone (so unknown ground is
    // obvious), and the rim colour the ground fades toward. Cycled live so the
    // look can be judged in-scene; the mesh recolours + refogs on each switch.
    public enum SurroundStyle { Haze, Desk, Vignette }
    // Default is the dark chamber (Vignette), the scrying-table setting. B still
    // cycles to Haze/Desk for comparison.
    private SurroundStyle _surround = SurroundStyle.Vignette;
    private Godot.Environment _env;

    /// <summary>Colour the ground fades toward at its rim (set per style). The
    /// heightmap lerps edge vertices to this so the boundary dissolves.</summary>
    private Color _surroundEdge = new Color(0.92f, 0.89f, 0.82f);

    // ── Scrying table rig (Phase 1: glowing projection over a table, watched by
    //    stand-in companions in a dark chamber; free camera keeps the table as a
    //    peripheral frame). The map disc is the "scried projection" hovering just
    //    above a round table; a ring of stylised figures stands around it. ──────
    private Node3D _scryRig;
    private float _mapCenterX, _mapCenterZ, _mapDiscR;   // set by BuildHeightmapSurface

    // ── Inspector tuning (Path A) ────────────────────────────────────────────
    // Editable in the Godot Inspector on the ExpeditionWindow3D node; grouped so
    // the scrying-view knobs are all in one place. Tweak, re-run (F6 to preview
    // standalone), see the change. No code edits.
    [ExportGroup("Scrying Chamber")]
    [Export] public Color ChamberBackground = new Color(0.035f, 0.045f, 0.065f);
    // Playtest 2026-08-21 ("too dark in general"): the map readability knobs are
    // the CHAMBER's, not the shared daylight rig. The base sun/ambient stay at
    // the A4b atlas-parity values so the two 3D views keep lighting the A1
    // palette identically. Fog density down (dark distance fog was eating the
    // projection), chamber ambient up.
    // 0.032 until 2026-09-23. At that density the far wall of the chamber
    // (about 4.5 R from the look-up camera) kept 4% of its colour, so the room
    // could not be seen however it was lit. Halved; the map at max zoom reads
    // a little brighter for it.
    [Export] public float ChamberFogDensity = 0.016f;
    // 0.62 until 2026-09-23 ("play-dough pastel lump, no definition"). Fill
    // that strong flattens every slope into the same tone; the brightness the
    // 08-21 playtest wanted now comes from the sun (SunEnergy), which lights
    // slopes unequally, which is the whole point of a sun.
    [Export] public float ChamberAmbientEnergy = 0.45f;
    /// <summary>Arcane glow shared by the projection rim, the chamber light, and
    /// the figures' under-light, so the scene reads as one magical source.</summary>
    [Export] public Color ArcaneGlow = new Color(0.42f, 0.68f, 0.92f);

    [ExportGroup("Scrying Table")]
    [Export] public Color TableColor = new Color(0.20f, 0.16f, 0.14f);
    [Export] public Color FloorColor = new Color(0.11f, 0.11f, 0.14f);
    [Export] public float TableTopY = -0.35f;   // just below the map ⇒ projection floats
    [Export] public float FloorY = -3.2f;       // chamber floor the figures stand on
    [Export] public float ProjectionRimEnergy = 3.4f;
    [Export] public float GlowEnergy = 3.6f;   // was 3.2, part of the 2026-08-21 brightness pass

    [ExportGroup("Companions")]
    [Export] public int CompanionCount = 5;
    [Export] public float CompanionHeight = 6.0f;   // was 3.2: a figure a quarter the table's radius, not a chess piece
    [Export] public float CompanionRingMargin = 3.6f;   // ring radius = map radius + this
    [Export] public Color CompanionRobe = new Color(0.10f, 0.10f, 0.13f);

    [ExportGroup("Camera")]
    [Export] public float MaxZoom = 36f;

    private void CycleSurround()
    {
        FinishMovementLayers();
        _surround = (SurroundStyle)(((int)_surround + 1) % 3);
        GD.Print($"[ExpeditionWindow3D] Surround style: {_surround}");
        ApplySurround();
        if (_world != null) RebuildTiles();   // unexplored tone + rim fade depend on style
    }

    /// <summary>Configure the environment (background + fog) and the rim-fade
    /// colour for the active style. The unexplored TONE is applied in
    /// BuildFieldData via <see cref="StyleUnexplored"/>.</summary>
    private void ApplySurround()
    {
        if (_env == null) return;
        switch (_surround)
        {
            case SurroundStyle.Haze:
                // Warm morning mist: ground dissolves into a soft sky, unexplored
                // reads as pale fog the painted world emerges from.
                _surroundEdge = new Color(0.91f, 0.88f, 0.81f);
                _env.BackgroundColor = new Color(0.90f, 0.88f, 0.83f);
                _env.AmbientLightColor = new Color(0.60f, 0.61f, 0.63f);
                _env.AmbientLightEnergy = 0.55f;
                _env.FogEnabled = true;
                _env.FogLightColor = new Color(0.92f, 0.89f, 0.83f);
                _env.FogLightEnergy = 1.0f;
                _env.FogDensity = 0.035f;
                break;
            case SurroundStyle.Desk:
                // Cartographer's artifact: the map sits on a dark warm surface,
                // its edges fading into the desk; unexplored is blank parchment.
                _surroundEdge = new Color(0.20f, 0.16f, 0.12f);
                _env.BackgroundColor = new Color(0.16f, 0.13f, 0.10f);
                _env.AmbientLightColor = new Color(0.52f, 0.52f, 0.54f);
                _env.AmbientLightEnergy = 0.5f;
                _env.FogEnabled = true;
                _env.FogLightColor = new Color(0.18f, 0.145f, 0.11f);
                _env.FogLightEnergy = 1.0f;
                _env.FogDensity = 0.05f;
                break;
            case SurroundStyle.Vignette:
                // Scrying chamber: a dark room the projection glows in. Driven by
                // the Inspector-editable Chamber exports. The map rim fades to a
                // faint arcane tone (not black), so the edge reads as the
                // projection's light spilling into the dark.
                _surroundEdge = new Color(0.10f, 0.16f, 0.22f);
                _env.BackgroundColor = ChamberBackground;
                _env.AmbientLightColor = new Color(0.42f, 0.47f, 0.58f);
                _env.AmbientLightEnergy = ChamberAmbientEnergy;
                _env.FogEnabled = true;
                _env.FogLightColor = ChamberBackground.Darkened(0.2f);
                _env.FogLightEnergy = 1.0f;
                _env.FogDensity = ChamberFogDensity;
                break;
        }
        ApplyMistStyle();   // the mist must match the active look (B-cycle safe)
    }

    /// <summary>Restyle an unexplored (canvas) tile's tone so unknown ground is
    /// obvious and matches the active surround.</summary>
    private Color StyleUnexplored(Color canvas) => _surround switch
    {
        // Pale mist: lift toward white so the painted world pops against it.
        SurroundStyle.Haze => canvas.Lerp(new Color(0.95f, 0.94f, 0.91f), 0.45f),
        // Flat blank parchment: warmer/greyer than painted ground.
        SurroundStyle.Desk => canvas.Lerp(new Color(0.80f, 0.74f, 0.62f), 0.5f),
        // Sink toward shadow so unexplored recedes.
        SurroundStyle.Vignette => canvas.Darkened(0.5f),
        _ => canvas,
    };

    private DirectionalLight3D _sun;

    private static Vector3 TileOrigin(int col, int row) => HexField3D.TileOrigin(col, row);

    private static IEnumerable<Vector2I> HexNeighbours(Vector2I c)
    {
        var (q, r) = HexCoord.OffsetToAxial(c.X, c.Y);
        foreach (var (dq, dr) in HexCoord.AxialDirections)
        {
            var (nc, nr) = HexCoord.AxialToOffset(q + dq, r + dr);
            yield return new Vector2I(nc, nr);
        }
    }

    private void FrameCamera()
    {
        // Start close on the party: an expedition is walked, not surveyed. The
        // revealed bubble (~7 tiles across) should fill the frame, not float in it.
        _camTarget = TileOrigin(_party.X, _party.Y);
        _camDist = _zoomGoal = 16f;
        PlaceCamera();
    }

    private void PlaceCamera()
    {
        float zoom01 = Mathf.InverseLerp(CamDistMin, MaxZoom, _camDist);
        float pitch = Mathf.DegToRad(Mathf.Lerp(55f, 68f, zoom01));
        // Preserve the chamber framing and the full survey extent.
        _camera.Fov = Mathf.Lerp(Mathf.Lerp(49f, 75f, zoom01), 75f, _lookUp);
        float dist = _camDist;
        Vector3 target = _camTarget;

        // Looking up (2026-09-23): the gaze lifts off the stone toward the far
        // wall. Lower pitch, further back, and the focus slides from wherever
        // the party was to a point above the table on the door's side, so the
        // desk falls into the bottom of the frame and the door into the middle.
        // Blended rather than switched, so the orbit and the look-up are one
        // camera and Q/E still work at either end.
        if (_lookUp > 0f)
        {
            Vector3 c = new Vector3(_mapCenterX, 0f, _mapCenterZ);
            Vector3 roomTarget = c + new Vector3(0f, _mapDiscR * 0.12f, -_mapDiscR * 0.45f);
            float roomPitch = Mathf.DegToRad(16f);
            float roomDist = _mapDiscR * 2.6f;
            pitch = Mathf.Lerp(pitch, roomPitch, _lookUp);
            dist = Mathf.Lerp(dist, roomDist, _lookUp);
            target = target.Lerp(roomTarget, _lookUp);
        }

        // Base orbit offset (behind + above), yawed around the focus so Q/E rotate the view.
        float cp = Mathf.Cos(pitch), sp = Mathf.Sin(pitch);
        float yaw = Mathf.LerpAngle(_camYaw, 0, _lookUp);
        float cy = Mathf.Cos(yaw), sy = Mathf.Sin(yaw);
        Vector3 offset = new Vector3(cp * sy, sp, cp * cy) * dist;
        UpdateDressingDistance(dist);
        _camera.Position = target + offset;
        _camera.LookAt(target, Vector3.Up);

        // Zoomed right out, the camera rises through the chamber's ceiling, which then hid the
        // whole table (2026-11-10). The ceiling is only drawn while the camera is under it.
        var ceiling = _scryRig?.GetNodeOrNull<MeshInstance3D>("ChamberCeiling");
        if (ceiling != null)
        {
            ceiling.Visible = _camera.Position.Y < ceiling.Position.Y - 0.5f;
        }
    }

    // Labels are sized in world units, so they shrank to nothing when the camera pulled back
    // (2026-11-10). Past a middle distance they grow with it, and so hold their size on screen.
    private const float LabelZoomFrom = 24f;
    private const float LabelZoomMax = 1.6f;
    private const string LabelBaseMeta = "base_pixel_size";
    private float _labelZoomClock;

    private void ScaleLabelsForZoom()
    {
        float factor = Mathf.Clamp(_camDist / LabelZoomFrom, 1f, LabelZoomMax);
        foreach (var node in FindChildren("*", "Label3D", true, false))
        {
            if (node is not Label3D label)
            {
                continue;
            }
            if (!label.HasMeta(LabelBaseMeta))
            {
                label.SetMeta(LabelBaseMeta, label.PixelSize);
            }
            float scale = label.GetParent() == _atmosphere
                ? Mathf.Clamp(_camDist / 16f, 1f, 2.65f) : factor;
            float want = label.GetMeta(LabelBaseMeta).AsSingle() * scale;
            if (!Mathf.IsEqualApprox(label.PixelSize, want))
            {
                label.PixelSize = want;
            }
        }
    }

    public override void _Process(double delta)
    {
        if (_buildPass != BuildPass.None && Engine.GetProcessFrames() != _preparedFrame)
            AdvanceMovementLayers();
        if (_cityLoads.Count > 0) PrepareCityTiles();
        if (_world != null && _lastQuiet != QuietEffects) RebuildAtmosphere();
        if (_atmosphere != null) _atmosphere.Visible = _lookUp < .6f;
        UpdateAmbience((float)delta);
        _labelZoomClock += (float)delta;
        if (_labelZoomClock >= 0.2f)
        {
            _labelZoomClock = 0f;
            ScaleLabelsForZoom();
        }
        if (!AcceptInput)
        {
            if (_hoverTile.HasValue) TileUnhovered?.Invoke();
            _hoverTile = null;
            _dragging = false;
        }
        bool inspect = _lookUp == 0f && (InspectPinned || (AcceptInput && Input.IsKeyPressed(Key.Alt)));
        if (_boundaries != null) _boundaries.Visible = inspect;
        ShowDetails(_magicDetails, inspect);
        ShowDetails(_stepDetails, inspect);
        ShowDetails(_siteDetails, inspect);
        ShowDetails(_patrolDetails, inspect);
        foreach (var (warning, tile) in _huntWarnings)
            warning.Visible = !inspect && tile != _hoverTile;
        if (!AcceptInput || _camera == null) return;
        float dt = (float)delta;
        bool moved = false;

        if (!_dragging && _camDist != _zoomGoal)
        {
            _camDist = ReducedMotion ? _zoomGoal : Mathf.Lerp(_camDist, _zoomGoal, 1f - Mathf.Exp(-15f * dt));
            if (Mathf.Abs(_camDist - _zoomGoal) < 0.01f)
                _camDist = _zoomGoal;
            moved = true;
        }

        // Q/E rotate the camera around its focus.
        if (Input.IsKeyPressed(Key.Q)) { _camYaw -= CamRotateSpeed * dt; moved = true; }
        if (Input.IsKeyPressed(Key.E)) { _camYaw += CamRotateSpeed * dt; moved = true; }

        // WASD pan the focus across the ground, relative to the current facing (yaw).
        float cy = Mathf.Cos(_camYaw), sy = Mathf.Sin(_camYaw);
        Vector2 fwd = new Vector2(-sy, -cy);     // into the screen, on the ground
        Vector2 right = new Vector2(cy, -sy);
        Vector2 pan = Vector2.Zero;
        if (Input.IsKeyPressed(Key.W)) pan += fwd;
        if (Input.IsKeyPressed(Key.S)) pan -= fwd;
        if (Input.IsKeyPressed(Key.D)) pan += right;
        if (Input.IsKeyPressed(Key.A)) pan -= right;
        if (pan != Vector2.Zero)
        {
            _follow?.Kill();
            pan = pan.Normalized() * (CamPanSpeed * _camDist * dt);
            _camTarget += new Vector3(pan.X, 0f, pan.Y);
            moved = true;
        }

        if (moved)
        {
            PlaceCamera();
            if (!_dragging && _lookUp == 0f)
                HoverAt(GetViewport().GetMousePosition());
        }
    }

    /// <summary>Lazy deadzone follow. If the party sits within CamLeashFactor·zoom of
    /// the camera focus, do nothing: the world stays put and the pawn walks across it
    /// (the treadmill fix). Only once a step carries the party past that leash does the
    /// camera ease, and only far enough to bring the pawn back to the leash edge, never
    /// a full recenter. Tweens _camTarget via a method callback (it's a plain field, not
    /// a Godot property) so PlaceCamera runs each interpolation step.</summary>
    public void LeashCameraToParty()
    {
        if (_camera == null || _dragging || _lookUp > 0f ||
            Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.A) ||
            Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.D)) return;
        Vector3 pawnGround = TileOrigin(_party.X, _party.Y);   // frame on ground, ignore height
        var offset = new Vector2(pawnGround.X - _camTarget.X, pawnGround.Z - _camTarget.Z);
        float dist = offset.Length();
        float leash = _camDist * CamLeashFactor;
        if (dist <= leash) return;   // inside the deadzone: hold the world still

        Vector2 pull = offset.Normalized() * (dist - leash);
        FollowTo(_camTarget + new Vector3(pull.X, 0f, pull.Y));
    }

    public void InvalidateHover()
    {
        _hoverTile = null;
        ClearStridePath();
    }

    private void HoverAt(Vector2 point)
    {
        if (TryPickTile(point, out var tile))
        {
            if (_hoverTile == tile) return;
            _hoverTile = tile;
            TileHovered?.Invoke(tile);
        }
        else
        {
            _hoverTile = null;
            TileUnhovered?.Invoke();
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut)
            _dragging = false;
    }

    public override void _UnhandledInput(InputEvent ev)
    {
        if (PlayerSession.DebugMode && AcceptInput && ev is InputEventKey
            { Pressed: true, Echo: false, Keycode: Key.F4, AltPressed: false })
        {
            FinishMovementLayers();
            _showCrossingSamples = !_showCrossingSamples;
            RebuildEdges();
            return;
        }
        // The V debug-viz cycler was retired on 2026-11-11 (Magos): V is the manager's debug
        // jump to a shard vault.
        // Debug only: B cycles the surround style (Haze → Desk → Vignette) live.
        if (PlayerSession.DebugMode && ev is InputEventKey bkey && bkey.Pressed && !bkey.Echo && bkey.Keycode == Key.B)
        {
            CycleSurround();
            return;
        }
        if (!AcceptInput || _camera == null) return;
        if (ev is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Space && _lookUp == 0f)
        {
            FollowTo(TileOrigin(_party.X, _party.Y));
            GetViewport().SetInputAsHandled();
        }
        else if (ev is InputEventMouseButton mb)
        {
            if (mb.Pressed && (mb.ButtonIndex == MouseButton.WheelUp || mb.ButtonIndex == MouseButton.WheelDown))
            {
                float factor = mb.ButtonIndex == MouseButton.WheelUp ? 1f / 1.1f : 1.1f;
                _zoomGoal = Mathf.Clamp(_zoomGoal * factor, CamDistMin, MaxZoom);
            }
            else if (mb.ButtonIndex == MouseButton.Left)
            {
                if (mb.Pressed)
                {
                    _dragging = true;
                    _dragMoved = false;
                    _pressPoint = mb.Position;
                    _dragAnchor = GroundUnder(mb.Position);
                }
                else
                {
                    bool click = _dragging && !_dragMoved && _pressPoint.DistanceTo(mb.Position) < 5f;
                    _dragging = false;
                    if (click) PickAndMove(mb.Position);
                    else HoverAt(mb.Position);
                }
            }
        }
        else if (ev is InputEventMouseMotion mm)
        {
            if (!_dragging)
                HoverAt(mm.Position);
            else if (_dragMoved || _pressPoint.DistanceTo(mm.Position) >= 5f)
            {
                if (!_dragMoved)
                {
                    _follow?.Kill();
                    _hoverTile = null;
                    TileUnhovered?.Invoke();
                }
                _dragMoved = true;
                _camTarget += _dragAnchor - GroundUnder(mm.Position);
                PlaceCamera();
            }
        }
    }

    private void PickAndMove(Vector2 screenPos)
    {
        if (!TryPickTile(screenPos, out var best))
            return;
        if (_world.GetTile(best.X, best.Y).IsWater) return;   // water always blocks

        // Report the clicked tile to the host. Adjacent is a single step,
        // a distant tile is a stride order (§3.4). The host validates reach/fog.
        MoveRequested?.Invoke(best);
    }

    /// <summary>RAY pick that respects tile HEIGHT: intersect the click ray with EACH tile's own top
    /// plane (y = its RENDERED height, flat for fog) and keep the tile the ray actually crosses (hit
    /// within its hex), NEAREST to the camera. Picks the tile you're looking at even when tiles are
    /// raised; the old nearest-projected-CENTRE pick was ambiguous between adjacent tiles at this
    /// shallow angle and moved the pawn the wrong way. Used by both click-to-move and hover.</summary>
    private bool TryPickTile(Vector2 screenPos, out Vector2I tile)
    {
        tile = default;
        if (_camera == null) return false;
        Vector3 origin = _camera.ProjectRayOrigin(screenPos);
        Vector3 dir = _camera.ProjectRayNormal(screenPos);
        if (Mathf.Abs(dir.Y) < 1e-5f) return false;

        float bestT = float.MaxValue;
        bool found = false;
        float reachSq = (HexR * 0.95f) * (HexR * 0.95f);
        foreach (var c in _windowTiles)
        {
            float h = _fog.FogAt(c) == Fog.Hidden ? FogSlabHeight : TileHeight(c);
            float t = (h - origin.Y) / dir.Y;
            if (t < 0f)
                continue;
            Vector3 hit = origin + dir * t;
            Vector3 ctr = TileOrigin(c.X, c.Y);
            if (new Vector2(ctr.X - hit.X, ctr.Z - hit.Z).LengthSquared() > reachSq)
                continue;                              // click isn't over this tile's top
            if (t < bestT) { bestT = t; tile = c; found = true; }   // nearest tile to camera wins
        }
        return found;
    }

    // ── Build ────────────────────────────────────────────────────────────────

    private void RebuildAll(bool frameCamera)
    {
        _hoverTile = null;
        Vector3 previousCenter = new Vector3(_mapCenterX, 0f, _mapCenterZ);
        float previousRadius = _mapDiscR;
        var (reset, ground, decor, air, slide) = CheckLayers(frameCamera);
        Stage("input");
        bool stageSignals = _movingMap && FieldParty && !ground;
        bool staged = _movingMap && FieldParty && ground && (!reset || slide);
        _movingMap = false;
        if (ground)
        {
            if (staged) PrepareMovementLayers(previousCenter, previousRadius);
            else RebuildTiles();
            if (reset)
                foreach (Vector2I c in _field.Keys) ReadGround(c);
        }
        else
        {
            RefreshCityGrounds();
        }
        if (reset && !staged) AlignChamber(previousCenter, previousRadius, slide);
        Stage("rig");
        if (ground && !staged) RebuildEdges();
        Stage("roads");
        if (decor && !staged) RebuildDecorations();
        Stage("decor");
        bool markers = CheckMarkers(ground);
        Stage("signals");
        if (stageSignals && (air || markers))
        {
            // A step inside explored terrain still changes the route hints and weather.
            // Keep their mesh uploads out of the order and landing callbacks.
            _pendingMarkers = markers;
            _pendingAir = air;
            _buildPass = BuildPass.Signals;
            _preparedFrame = Engine.GetProcessFrames();
        }
        else if (markers) RebuildMarkers();
        Stage("markers");
        if (!staged && _buildPass != BuildPass.Signals)
        {
            if (air) RebuildAtmosphere();
            else PositionWeatherLabels();
        }
        Stage("weather");
        // First feed (frameCamera) snaps the pawn into place; a refresh (the live
        // host re-feeding after a run move) glides it, so a driven run walks across
        // the world. No teleport.
        BuildPawn(animate: !frameCamera);
        ClearStridePath();
        if (markers && !stageSignals) RebuildMoveHints();
        Stage("text");
        // Frame hard on the FIRST feed; on a refresh (a host-driven run move) apply
        // the lazy leash instead of a recenter: the camera trails only when the pawn
        // would otherwise leave frame, so the world holds still step to step (the
        // treadmill fix) but the party can't be walked off-screen.
        if (frameCamera) FrameCamera();
        else if (!FieldParty) LeashCameraToParty();
    }

    // ── Unified heightmap surface (2026-08-16 rewrite) ───────────────────────
    // The ground is now ONE continuous mesh. Height and colour come from SMOOTH
    // FIELDS: at any world point, each nearby hex's fog-aware rendered height
    // and colour are blended by an overlapping smooth kernel (a partition of
    // unity). The fields are C1-continuous and have ZERO relationship to tile
    // topology, so there is no cell, seam, facet, or crack for a line to live
    // in. The entire class of tile-lattice artifacts is gone by construction.
    // Hexes stay pure gameplay data (picking, fog, movement, POIs unchanged).
    // Replaced the welded-fan land + canvas sheet + water prisms.

    /// <summary>Per-hex fog-aware rendered height + colour, the field's sample
    /// points, plus whether the sample is water (the colour kernel weights
    /// water down so beds do not tint the land). Rebuilt each RebuildTiles.</summary>
    private readonly Dictionary<Vector2I, (float h, Color col, bool water, float rug)> _field = new();

    /// <summary>How much crag a terrain carries, 0..1. Blended through the
    /// wide height kernel into a smooth mask that gates RidgeRelief, so the
    /// crags fade in over a tile's width rather than switching on at a hex
    /// edge. Water, hidden ground and the flat wet terrains carry none.</summary>
    private static float Ruggedness(TT t)
    {
        switch (t)
        {
            case TT.Mountain: return 1.0f;
            case TT.Volcanic: return 0.85f;
            case TT.Snow: return 0.6f;
            case TT.Hills: return 0.45f;
            case TT.Tundra: return 0.2f;
            case TT.Ruins: return 0.15f;
            case TT.Forest: return 0.12f;
            case TT.Desert: return 0.10f;   // dunes
            case TT.ArcaneGround: return 0.10f;
            case TT.Grassland: return 0.05f;
            case TT.Road: return 0.03f;
            default: return 0f;   // Swamp, Marsh, Coast, Water, Lake
        }
    }

    /// <summary>Ridged noise on two rotated domains: crests where the noise
    /// crosses its midline, squared so the crests are narrow and the valleys
    /// wide. Wavelengths about 1.8 and 0.9 units, both above the vertex grid
    /// (0.33), so it cannot alias the way the brush grain did. Centred so the
    /// average lift is near zero and the tile's own height stays the height.</summary>
    private float RidgeRelief(float wx, float wz)
    {
        const float c1 = 0.8910f, s1 = 0.4540f;   // 27 degrees
        const float c2 = 0.4540f, s2 = 0.8910f;   // 63 degrees
        float x1 = (wx * c1 - wz * s1) * 0.55f + 17.1f, z1 = (wx * s1 + wz * c1) * 0.55f;
        float x2 = (wx * c2 - wz * s2) * 1.15f - 42.6f, z2 = (wx * s2 + wz * c2) * 1.15f + 8.3f;
        float r1 = 1f - Mathf.Abs(UNoise(x1, z1) * 2f - 1f);
        float r2 = 1f - Mathf.Abs(UNoise(x2, z2) * 2f - 1f);
        r1 *= r1;
        r2 *= r2;
        return (r1 - 0.33f) * RidgeAmp + (r2 - 0.33f) * RidgeDetailAmp;
    }
    private Vector2 _fieldMin, _fieldMax;
    /// <summary>Kernel radius in WORLD units. Must exceed the hex spacing
    /// (~1.5–1.73) so kernels overlap and the blended field is smooth. Larger =
    /// softer washes and gentler slopes; smaller = crisper terrain identity.
    /// 2.0 (was 2.4, relief pass 2026-08-27): the wide kernel averaged hills
    /// and mountains into pancakes; at 2.0 a neighbour's pull drops from 0.22
    /// to 0.05, so per-tile relief survives while the field stays C1.</summary>
    private const float FieldKernelRadius = 2.0f;

    private void RebuildTiles()
    {
        Retire(_landLayer);
        Retire(_waterLayer);
        Retire(_canvasLayer);
        Retire(_mistLayer);
        _waterLayer = null;
        _canvasLayer = null;
        _mistLayer = null;

        _weatherHeights.Clear();
        BuildFieldData();
        _landLayer = BuildHeightmapSurface();
        Stage("ground");
        _waterLayer = BuildWaterLayer();   // needs _mapCenter/_mapDiscR set by the heightmap build
        Stage("water");
        RefreshCityGrounds();   // after the field: grounds contour-sample it
        Stage("cities");
        RebuildMistLayer();
        Stage("fog");
    }

    /// <summary>Populate <see cref="_field"/> with every window tile plus a few
    /// margin rings (so the disc sits on paper and the kernel has support past
    /// the edge), each carrying its fog-aware RENDERED height and colour:
    /// exactly what the old per-tile path drew, now as field samples.</summary>
    private void BuildFieldData()
    {
        _field.Clear();
        _fogWaterContinuation.Clear();
        void Add(Vector2I c)
        {
            if (_field.ContainsKey(c)) return;
            bool hidden = !_world.InBounds(c.X, c.Y) || _fog.FogAt(c) == Fog.Hidden;
            if (hidden)
            {
                // Water continuation ("fog falls onto water", 2026-08-27): a
                // hidden tile touching visible water stays at bed height with a
                // deep-water tone instead of rising to the tan canvas slab, so
                // the water surface runs on under the mist and the fog meets
                // WATER, not a parchment beach ramp. The slab (and its canvas
                // tone) begins one ring deeper, where the mist is opaque.
                if (EnableWaterPlane && TouchesVisibleWater(c))
                {
                    _fogWaterContinuation.Add(c);
                    _field[c] = (WaterHiddenBed, WaterHiddenColor, true, 0f);
                    return;
                }
                float edge = HasPaintedNeighbor(c) ? Hex3DPalette.WetEdgeAmount(c.X, c.Y) : 0f;
                _field[c] = (FogSlabHeight, StyleUnexplored(Hex3DPalette.CanvasTone(c.X, c.Y, edge)), false, 0f);
            }
            else
            {
                var f = _fog.FogAt(c);
                var tile = _world.GetTile(c.X, c.Y);
                _field[c] = (RenderedTileHeight(c) + BankLip(c), TileColor(tile, c, f),
                             tile.IsWater, tile.IsWater ? 0f : Ruggedness(tile.Terrain));
            }
        }

        foreach (var c in _windowTiles) Add(c);
        var frontier = new List<Vector2I>(_windowTiles);
        for (int ring = 0; ring < 4; ring++)
        {
            var next = new List<Vector2I>();
            foreach (var c in frontier)
            {
                var (q, r) = HexCoord.OffsetToAxial(c.X, c.Y);
                for (int i = 0; i < 6; i++)
                {
                    var (dq, dr) = HexCoord.AxialDirections[i];
                    var (nc, nr) = HexCoord.AxialToOffset(q + dq, r + dr);
                    var nco = new Vector2I(nc, nr);
                    if (_field.ContainsKey(nco)) continue;
                    Add(nco);
                    next.Add(nco);
                }
            }
            frontier = next;
        }

        float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
        foreach (var c in _field.Keys)
        {
            var o = TileOrigin(c.X, c.Y);
            minX = Mathf.Min(minX, o.X); maxX = Mathf.Max(maxX, o.X);
            minZ = Mathf.Min(minZ, o.Z); maxZ = Mathf.Max(maxZ, o.Z);
        }
        _fieldMin = new Vector2(minX, minZ);
        _fieldMax = new Vector2(maxX, maxZ);
    }

    // ── Colour field sharpening (ground pass 1, 2026-08-27) ─────────────────
    // The height kernel (2.4) exists to kill lattice artifacts; using the SAME
    // kernel for colour smeared every terrain into one gradient (nothing was
    // nameable at a glance). Colour now uses its own tighter, sharpened kernel
    // sampled at a domain-warped position: terrains read as distinct
    // watercolour washes with wobbly organic boundaries, while the geometry
    // keeps the wide artifact-free kernel. A low-frequency two-tone mottle
    // breaks large single-terrain fields.

    /// <summary>Colour-kernel radius. Just under the hex spacing, so each wash
    /// is dominated by its own tile with soft edges to neighbours.</summary>
    private const float ColorKernelRadius = 1.55f;
    /// <summary>World-unit amplitude of the colour-boundary domain warp.</summary>
    private const float ColorWarpAmp = 0.45f;
    /// <summary>Value amplitude of the wash mottle (fraction of base colour).</summary>
    private const float MottleAmp = 0.07f;

    /// <summary>Low-frequency two-octave value noise on rotated domains (the
    /// Undulation lesson: axis-aligned octaves stamp a rectangular grid).
    /// Wavelengths ~7 and ~3 units: well above the 0.4-unit vertex grid, so
    /// it cannot alias the way the killed brush grain did.</summary>
    private static float MottleNoise(float wx, float wz)
    {
        const float c1 = 0.9781f, s1 = 0.2079f;   // 12 degrees off-axis
        float a = UNoise((wx * c1 - wz * s1) * 0.14f, (wx * s1 + wz * c1) * 0.14f);
        const float c2 = 0.7314f, s2 = 0.6820f;   // 43 degrees
        float b = UNoise((wx * c2 - wz * s2) * 0.33f, (wx * s2 + wz * c2) * 0.33f);
        return a * 0.65f + b * 0.35f;
    }

    /// <summary>Smooth blended field at a world point: kernel-weighted average of
    /// nearby hexes' heights and colours (partition of unity ⇒ C1-smooth). Out
    /// param carries the colour; return value is the height PRE-undulation.
    /// Height and colour use SEPARATE kernels (see the pass-1 note above).</summary>
    private float SampleField(float wx, float wz, out Color col)
    {
        var (cc, cr) = WorldToOffset(wx, wz);
        var (q0, r0) = HexCoord.OffsetToAxial(cc, cr);
        float wsum = 0f, hsum = 0f, rr = 0f, gg = 0f, bb = 0f, rsum = 0f;
        float cw = 0f, crr = 0f, cgg = 0f, cbb = 0f;
        float R = FieldKernelRadius, R2 = R * R;
        float Rc = ColorKernelRadius, Rc2 = Rc * Rc;
        // Domain-warped colour position. The warp stays under ColorWarpAmp, so
        // with the 5x5 axial probe there is always a sample inside Rc.
        const float wc1 = 0.9781f, ws1 = 0.2079f;
        float wxr = wx * wc1 - wz * ws1, wzr = wx * ws1 + wz * wc1;
        float cwx = wx + (UNoise(wxr * 0.35f, wzr * 0.35f) - 0.5f) * 2f * ColorWarpAmp;
        float cwz = wz + (UNoise(wxr * 0.35f + 71.3f, wzr * 0.35f - 37.7f) - 0.5f) * 2f * ColorWarpAmp;
        for (int dq = -2; dq <= 2; dq++)
            for (int dr = -2; dr <= 2; dr++)
            {
                var (nc, nr) = HexCoord.AxialToOffset(q0 + dq, r0 + dr);
                var o = TileOrigin(nc, nr);
                float dx = wx - o.X, dz = wz - o.Z;
                float dist2 = dx * dx + dz * dz;
                float cdx = cwx - o.X, cdz = cwz - o.Z;
                float cdist2 = cdx * cdx + cdz * cdz;
                if (dist2 >= R2 && cdist2 >= Rc2) continue;
                if (!_field.TryGetValue(new Vector2I(nc, nr), out var d)) continue;
                if (dist2 < R2)
                {
                    float tt = Mathf.Sqrt(dist2) / R;             // 0 at centre, 1 at radius
                    float w = 1f - tt * tt * (3f - 2f * tt);      // smoothstep-down, C1
                    wsum += w; hsum += w * d.h; rsum += w * d.rug;
                    rr += w * d.col.R; gg += w * d.col.G; bb += w * d.col.B;
                }
                if (cdist2 < Rc2)
                {
                    float ct = Mathf.Sqrt(cdist2) / Rc;
                    float w2 = 1f - ct * ct * (3f - 2f * ct);
                    w2 *= w2;                                     // sharpen: own tile dominates
                    // Water samples barely vote on colour: the bed tint was
                    // washing a blue band across shoreline land (user report
                    // 2026-08-27). Land now keeps its colour to the waterline;
                    // over open water the factor cancels (uniform weights),
                    // and near-shore beds pick up land tone, which reads as
                    // sandy shallows under the transparent plane. Heights are
                    // untouched: the bank-lip math needs the symmetric kernel.
                    if (d.water) w2 *= 0.15f;
                    cw += w2; crr += w2 * d.col.R; cgg += w2 * d.col.G; cbb += w2 * d.col.B;
                }
            }
        if (wsum <= 1e-6f) { col = UITheme.CanvasUnseen; return FogSlabHeight; }
        // Sharp colour kernel first; wide-kernel colour is the fallback.
        col = cw > 1e-6f
            ? new Color(crr / cw, cgg / cw, cbb / cw, 1f)
            : new Color(rr / wsum, gg / wsum, bb / wsum, 1f);
        float m = 1f + (MottleNoise(wx, wz) - 0.5f) * 2f * MottleAmp;
        col = new Color(Mathf.Clamp(col.R * m, 0f, 1f),
                        Mathf.Clamp(col.G * m, 0f, 1f),
                        Mathf.Clamp(col.B * m, 0f, 1f), 1f);
        // Crag on top of the smooth field, gated by the blended ruggedness so
        // it belongs to mountains and hills and fades out over their skirts.
        float rug = rsum / wsum;
        return hsum / wsum + (rug > 0.01f ? RidgeRelief(wx, wz) * rug : 0f);
    }

    // Height-only queries dominate draping. The second ring starts at three
    // world units and the nearest centre is at most one unit away. The
    // two-unit kernel therefore gives that ring zero weight.
    private float SampleFieldHeight(float wx, float wz)
    {
        var (col, row) = WorldToOffset(wx, wz);
        var (q, r) = HexCoord.OffsetToAxial(col, row);
        float sum = 0, height = 0, rug = 0;
        for (int dq = -1; dq <= 1; dq++)
        {
            for (int dr = -1; dr <= 1; dr++)
            {
                if (Mathf.Abs(dq + dr) > 1) continue;
                var (x, y) = HexCoord.AxialToOffset(q + dq, r + dr);
                Vector3 p = TileOrigin(x, y);
                float dx = wx - p.X, dz = wz - p.Z;
                float d2 = dx * dx + dz * dz;
                if (d2 >= FieldKernelRadius * FieldKernelRadius ||
                    !_field.TryGetValue(new Vector2I(x, y), out var sample)) continue;
                float t = Mathf.Sqrt(d2) / FieldKernelRadius;
                float weight = 1f - t * t * (3f - 2f * t);
                sum += weight;
                height += weight * sample.h;
                rug += weight * sample.rug;
            }
        }
        float ground = sum <= 1e-6f ? FogSlabHeight : height / sum;
        if (sum > 1e-6f && rug / sum > .01f) ground += RidgeRelief(wx, wz) * (rug / sum);
        return ground + Undulation(wx, wz);
    }

    private readonly System.Threading.Tasks.ParallelOptions _rowOptions = new()
    {
        MaxDegreeOfParallelism = Mathf.Clamp(System.Environment.ProcessorCount / 2, 1, 8),
    };
    private Vector3[] _positions = System.Array.Empty<Vector3>();
    private Vector3[] _waterPoints = System.Array.Empty<Vector3>();
    private Vector3[] _waterNormals;
    private Color[] _waterColors;
    private int[] _waterIndices;

    // Assigning a packed array retains a native copy in the Godot array.
    // Release the temporary Variant immediately, including on failed uploads.
    private static void Pack(Godot.Collections.Array arrays, Mesh.ArrayType channel, Variant data)
    {
        using (data)
        {
            arrays[(int)channel] = data;
        }
    }

    private Vector3[] _normals;
    private Color[] _colors;
    private int[] _indices = System.Array.Empty<int>();

    /// <summary>Build the single continuous ground mesh over the field bounds:
    /// a regular XZ grid, each vertex placed at the smooth field height with a
    /// grid-derived smooth normal and the smooth field colour. Dense grid + a
    /// smooth field ⇒ Gouraud vertex colour interpolates smoothly (no mosaic),
    /// grid-difference normals vary smoothly (no facets).</summary>
    private MeshInstance3D BuildHeightmapSurface()
    {
        const float vertsPerUnit = 3.0f;   // 2.5 until the ridges (2026-09-23): the 0.9 unit octave needs the samples
        float wSpan = _fieldMax.X - _fieldMin.X, hSpan = _fieldMax.Y - _fieldMin.Y;
        int nx = Mathf.Max(2, Mathf.CeilToInt(wSpan * vertsPerUnit));
        int nz = Mathf.Max(2, Mathf.CeilToInt(hSpan * vertsPerUnit));
        int stride = nx + 1;
        int count = stride * (nz + 1);
        if (_positions.Length != count)
        {
            _positions = new Vector3[count];
            _normals = new Vector3[count];
            _colors = new Color[count];
        }
        var pos = _positions;
        var col = _colors;
        // Disc clip + rim fade (the "floating rectangle" fix). The field bounds
        // are a RECTANGLE, which drew a hard slab with cut corners. Clip the
        // mesh to the largest inscribed circle and fade the last few units of
        // ground toward the surround colour, so the world is a soft-edged island
        // that dissolves into the fog instead of a slab with a hard edge.
        float cx = (_fieldMin.X + _fieldMax.X) * 0.5f, cz = (_fieldMin.Y + _fieldMax.Y) * 0.5f;
        float discR = 0.5f * Mathf.Min(wSpan, hSpan);
        _mapCenterX = cx; _mapCenterZ = cz; _mapDiscR = discR;   // the scrying rig frames this
        const float rimFade = 7f;
        // Rows only sample the completed, read-only field. Godot objects and
        // the mesh upload stay on the main thread after all rows have joined.
        System.Threading.Tasks.Parallel.For(0, nz + 1, _rowOptions, j =>
        {
            for (int i = 0; i <= nx; i++)
            {
                float wx = _fieldMin.X + wSpan * i / nx;
                float wz = _fieldMin.Y + hSpan * j / nz;
                int idx = j * stride + i;
                float rad = Mathf.Sqrt((wx - cx) * (wx - cx) + (wz - cz) * (wz - cz));
                // Rim CLAMP, not clip (2026-08-21 rev 9, the final sawtooth
                // fix). Dropping whole quads outside the disc left a staircase
                // OUTLINE that survived every cover-up (sink, mist alpha) and
                // kept silhouetting through the translucent rim band. Instead,
                // vertices beyond the disc are pulled RADIALLY onto the circle:
                // the mesh boundary IS the circle now. There is no sawtooth to
                // hide. Outer quads compress to thin slivers along the arc
                // (zero-area ones render nothing), so no quad is ever
                // dropped.
                if (rad > discR)
                {
                    float k = discR / rad;
                    wx = cx + (wx - cx) * k;
                    wz = cz + (wz - cz) * k;
                    rad = discR;
                }
                if (_changedArea is Rect2 area && !area.HasPoint(new Vector2(wx, wz))) continue;
                float baseH = SampleField(wx, wz, out var c);   // one sample: height + colour
                if (rad > discR - rimFade)
                {
                    float t = Mathf.Clamp((rad - (discR - rimFade)) / rimFade, 0f, 1f);
                    c = c.Lerp(_surroundEdge, t * t * (3f - 2f * t));   // smoothstep to surround
                }
                // Rim sink (rev 7): the outermost band dives below the mist
                // deck to exactly TableTopY, so the (now circular) boundary
                // meets the barrel base under the fog, out of sight.
                const float sinkBand = 2.0f;
                if (rad > discR - sinkBand)
                {
                    float s = Mathf.Clamp((rad - (discR - sinkBand)) / sinkBand, 0f, 1f);
                    s = s * s * (3f - 2f * s);
                    baseH = Mathf.Lerp(baseH, FogSlabHeight - 0.6f, s);
                }
                pos[idx] = new Vector3(wx, baseH + Undulation(wx, wz), wz);
                col[idx] = c;
            }
        });

        _changedArea = null;
        // Recompute normals across patch boundaries to keep a continuous seam.
        // Grid-difference normals (cheap, smooth), central where possible.
        float dx0 = wSpan / nx, dz0 = hSpan / nz;
        var nrm = _normals;
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                int L = j * stride + Mathf.Max(i - 1, 0);
                int Rr = j * stride + Mathf.Min(i + 1, nx);
                int D = Mathf.Max(j - 1, 0) * stride + i;
                int U = Mathf.Min(j + 1, nz) * stride + i;
                float gx = (pos[Rr].Y - pos[L].Y) / ((Mathf.Min(i + 1, nx) - Mathf.Max(i - 1, 0)) * dx0);
                float gz = (pos[U].Y - pos[D].Y) / ((Mathf.Min(j + 1, nz) - Mathf.Max(j - 1, 0)) * dz0);
                nrm[j * stride + i] = new Vector3(-gx, 1f, -gz).Normalized();
            }

        int cursor = 0;
        if (_indices.Length != 6 * nx * nz) _indices = new int[6 * nx * nz];
        void AddTri(int a, int b, int c)
        {
            // Up-facing under Godot's CW front-face rule (numeric, orientation-proof).
            float crossY = (pos[b].Z - pos[a].Z) * (pos[c].X - pos[a].X)
                         - (pos[b].X - pos[a].X) * (pos[c].Z - pos[a].Z);
            if (crossY > 0f) (b, c) = (c, b);
            _indices[cursor++] = a;
            _indices[cursor++] = b;
            _indices[cursor++] = c;
        }
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * stride + i, b = a + 1, c = a + stride, d = c + 1;
                AddTri(a, c, b);
                AddTri(b, c, d);
            }

        var mat = PainterlyPrism.TileMaterial(PainterlyPrism.Land, 0.9f);
        if (mat is ShaderMaterial sm)
        {
            sm.SetShaderParameter("use_color_map", false);   // colour is smooth vertex colour
            sm.SetShaderParameter("top_undulation", 0f);     // undulation is baked into vertices
            // grain OFF (0, was 0.07): CONFIRMED cause of the lines. The fbm2
            // brush grain is high-frequency world-space noise; across the large
            // ground at distance/grazing angles it undersamples and ALIASES into
            // regular moiré lines. How badly depends on resolution/GPU/MSAA,
            // which is why it showed on this desktop but not the laptop. The
            // painterly read is carried by the toon light + colour, not grain;
            // if fine surface texture is wanted back, re-add it camera-distance-
            // faded so it only appears close up where it can be sampled.
            // Ground pass 3 (2026-08-27): done exactly that. The shader now has
            // an explicit camera-distance fade (grain_fade_start/end) on top of
            // its fwidth ramp; grain exists only at walking zoom, where it
            // samples cleanly, and is fully gone before the moire distances.
            sm.SetShaderParameter("grain_strength", 0.05f);
            sm.SetShaderParameter("grain_scale", 1.3f);
            sm.SetShaderParameter("grain_fade_start", 9f);
            sm.SetShaderParameter("grain_fade_end", 16f);
            sm.SetShaderParameter("skirt_darken", 0.10f);
            sm.SetShaderParameter("stripe_strength", 0.06f);
            sm.SetShaderParameter("toon_softness", GroundToonSoftness);
            sm.SetShaderParameter("toon_bands", GroundToonBands);
            sm.SetShaderParameter("toon_jitter", GroundToonJitter);
            sm.SetShaderParameter("slope_darken", SlopeDarken);
            sm.SetShaderParameter("contour_strength", ContourInk);
            sm.SetShaderParameter("contour_spacing", ContourSpacing);
            sm.SetShaderParameter("contour_fade_start", 22f);
            sm.SetShaderParameter("contour_fade_end", 40f);
        }
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        Pack(arrays, Mesh.ArrayType.Vertex, pos);
        Pack(arrays, Mesh.ArrayType.Normal, nrm);
        Pack(arrays, Mesh.ArrayType.Color, col);
        Pack(arrays, Mesh.ArrayType.Index, _indices);
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        var node = new MeshInstance3D { Name = "WinHeightmap", Mesh = mesh, MaterialOverride = mat };
        AddChild(node);
        return node;
    }

    // ── Painterly water surface (combat shader reuse, 2026-08-27) ────────────
    // The combat maps' painterly_water.gdshader ported to the window so water
    // reads as WATER (mirror, foam, depth tint) instead of a blue smear in the
    // smooth colour field: the walkability boundary becomes the shoreline.
    // Only the SHADER is shared; none of the combat mesh pipeline (basin dig,
    // per-body waterlines, corner welds) is needed here. Because the unified
    // heightmap dips smoothly from land (0.22+) down to the water beds, one
    // FLAT plane at WaterSurfaceY intersects the ground along an organic
    // contour, and the shader's depth-read foam hugs that intersection
    // exactly. The fog slab (0.25) sits above the waterline, so Hidden water
    // is buried by its own canvas: the discovery law costs nothing.
    // Silhouette water uses the SAME material as revealed water (user ruling
    // 2026-08-27: the earlier muted underpaint variant read as a tan band at
    // the fog line). Water also CONTINUES one ring under the mist: hidden
    // tiles touching visible water keep bed-height ground and water cover, so
    // the fog falls onto water instead of exposing a canvas beach ramp.

    [ExportGroup("Water")]
    [Export] public bool EnableWaterPlane = true;
    /// <summary>Waterline height. Must sit above the ocean/lake beds (0.02 /
    /// 0.07) and below the land floor (0.22) and fog slab (0.25).</summary>
    [Export(PropertyHint.Range, "0.10,0.21,0.005")] public float WaterSurfaceY = 0.175f;
    /// <summary>World-unit water thickness at which the depth tint saturates to
    /// deep_color. Window depths run about 0.10 (lake) to 0.155 (ocean).</summary>
    [Export(PropertyHint.Range, "0.05,0.4,0.005")] public float WaterDepthNorm = 0.14f;
    /// <summary>Thickness of the depth-read foam band at the shoreline.</summary>
    [Export(PropertyHint.Range, "0.01,0.12,0.005")] public float WaterFoamRange = 0.035f;

    private const string WaterShaderPath = "res://Assets/Shaders/painterly_water.gdshader";
    /// <summary>Bed height and tone for hidden tiles that continue visible
    /// water under the mist (see BuildFieldData).</summary>
    private const float WaterHiddenBed = 0.02f;
    private static readonly Color WaterHiddenColor = new Color(0.10f, 0.20f, 0.30f);
    private ShaderMaterial _waterMat;
    private static Texture2D _waterNoiseTex;   // one seamless noise for every window
    /// <summary>Hidden tiles rendered as under-fog water continuation this
    /// rebuild. Filled by BuildFieldData, read by the water cover + fog spill
    /// (those tiles do NOT count as fog frontier for the water fade).</summary>
    private readonly HashSet<Vector2I> _fogWaterContinuation = new();

    /// <summary>FIELD-SAMPLE bank lip for land beside water (2026-08-27). The
    /// kernel dilutes a land sample against neighbouring beds: a land tile
    /// with several deep-water neighbours blends BELOW the waterline, so
    /// isthmuses drowned and one-tile islands surfaced only as foam stars.
    /// Lifting the SAMPLE by ~0.033 per water neighbour pre-compensates the
    /// dilution: worst case (six ocean neighbours) blends to ~0.19, above the
    /// 0.175 waterline. Applied to field samples only, so pawn/marker heights
    /// (TileHeight) are untouched; ordinary coasts gain a subtle bank, which
    /// the shoreline wanted anyway (combat's WaterShoreLip, same lesson).</summary>
    // 0.022 (was 0.036): recomputed for FieldKernelRadius 2.0. Neighbour
    // dilution fell from 0.22 to 0.05 per water tile, so the old lip built
    // conspicuous coastal levees; 0.022 keeps the worst case (six ocean
    // neighbours, undulation trough) at ~0.25 blended, above the 0.175
    // waterline with margin.
    private const float WaterBankLipPerNeighbor = 0.022f;

    private float BankLip(Vector2I c)
    {
        if (!EnableWaterPlane || _world.GetTile(c.X, c.Y).IsWater) return 0f;
        int n = 0;
        var (q, r) = HexCoord.OffsetToAxial(c.X, c.Y);
        foreach (var (dq, dr) in HexCoord.AxialDirections)
        {
            var (nc, nr) = HexCoord.AxialToOffset(q + dq, r + dr);
            if (_world.InBounds(nc, nr) && _fog.FogAt(new Vector2I(nc, nr)) != Fog.Hidden
                && _world.GetTile(nc, nr).IsWater) n++;
        }
        return WaterBankLipPerNeighbor * n;
    }

    /// <summary>True when any neighbour of c is a visible (non-Hidden,
    /// in-bounds) water tile.</summary>
    private bool TouchesVisibleWater(Vector2I c)
    {
        var (q, r) = HexCoord.OffsetToAxial(c.X, c.Y);
        foreach (var (dq, dr) in HexCoord.AxialDirections)
        {
            var (nc, nr) = HexCoord.AxialToOffset(q + dq, r + dr);
            if (!_world.InBounds(nc, nr)) continue;
            if (_fog.FogAt(new Vector2I(nc, nr)) == Fog.Hidden) continue;
            if (_world.GetTile(nc, nr).IsWater) return true;
        }
        return false;
    }

    private MeshInstance3D BuildWaterLayer()
    {
        if (!EnableWaterPlane || _world == null) return null;

        // Coverage: every non-Hidden water tile in the field (window + margin
        // rings, so a lake is not sliced at the window edge), the under-fog
        // continuation tiles, plus a one-ring skirt into their neighbours.
        // The skirt is buried wherever the smooth ground rises above the
        // waterline (land, fog slab), so the visible waterline is the terrain
        // intersection, never a hex silhouette.
        var cover = new HashSet<Vector2I>();
        void Claim(Vector2I c)
        {
            if (!cover.Add(c)) return;
            var (q, r) = HexCoord.OffsetToAxial(c.X, c.Y);
            foreach (var (dq, dr) in HexCoord.AxialDirections)
            {
                var (nc, nr) = HexCoord.AxialToOffset(q + dq, r + dr);
                cover.Add(new Vector2I(nc, nr));
            }
        }
        foreach (var c in _field.Keys)
        {
            if (_fogWaterContinuation.Contains(c)) { Claim(c); continue; }
            if (!_world.InBounds(c.X, c.Y)) continue;
            if (_fog.FogAt(c) == Fog.Hidden) continue;
            if (_world.GetTile(c.X, c.Y).IsWater) Claim(c);
        }
        // Load the shader and noise even on an inland start. Warm the water
        // pipeline below the opaque table before the first coastal slide.
        bool warm = cover.Count == 0 && _waterMat == null;
        if (warm) cover.Add(_center);
        if (cover.Count == 0) return null;

        ResolveWaterMaterials();
        if (_waterMat == null) return null;   // shader missing; warned inside

        var mesh = new ArrayMesh();
        if (AppendWaterSurface(mesh, cover) < 0) return null;

        var water = new MeshInstance3D
        {
            Name = "WinWater",
            Mesh = mesh,
            ExtraCullMargin = 0.5f,   // swell displacement headroom
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        water.SetSurfaceOverrideMaterial(0, _waterMat);
        if (warm)
        {
            water.Name = "WaterWarmup";
            water.Position = Vector3.Down * 1.5f;
        }
        AddChild(water);
        if (!warm) return water;
        GetTree().CreateTimer(.4).Timeout += () =>
        {
            if (GodotObject.IsInstanceValid(water)) water.QueueFree();
        };
        return null;
    }

    /// <summary>Append one flat fan (centre + alternating corner/edge-midpoint
    /// ring) per covered hex. Returns the new surface index, or -1 when the
    /// cover is empty.</summary>
    private int AppendWaterSurface(ArrayMesh mesh, HashSet<Vector2I> cover)
    {
        if (cover.Count == 0) return -1;
        float y = WaterSurfaceY;
        int count = 19 * cover.Count;
        if (_waterPoints.Length < count)
        {
            int capacity = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)cover.Count);
            _waterPoints = new Vector3[19 * capacity];
            _waterColors = new Color[19 * capacity];
            _waterNormals = new Vector3[19 * capacity];
            System.Array.Fill(_waterNormals, Vector3.Up);
            _waterIndices = new int[72 * capacity];
        }
        Vector3[] points = _waterPoints;
        Color[] colors = _waterColors;
        int[] indices = _waterIndices;
        int offset = 0, cursor = 0;

        // Two-ring fan: centre, mid ring at 0.5R (6), outer ring (12). The
        // baked spill fades are radial fields sampled at vertices; on the old
        // single-ring fan the interpolation rendered a fade hole as a pointed
        // six-star (the "island stars"). The mid ring rounds them off.
        void Vertex(int index, Vector3 point)
        {
            points[offset + index] = point;
            colors[offset + index] = WaterVertexColor(point.X, point.Z);
        }

        void Tri(int i, int j, int k)
        {
            Vector3 a = points[offset + i], b = points[offset + j], c = points[offset + k];
            if ((b.Z - a.Z) * (c.X - a.X) > (b.X - a.X) * (c.Z - a.Z)) (j, k) = (k, j);
            indices[cursor++] = offset + i;
            indices[cursor++] = offset + j;
            indices[cursor++] = offset + k;
        }

        foreach (var key in cover)
        {
            var o = TileOrigin(key.X, key.Y);
            var centre = new Vector3(o.X, y, o.Z);
            for (int i = 0; i < 12; i++)
            {
                // Even slots: corners at 60°·k, radius R. Odd slots: edge
                // midpoints at 30°+60°·k, radius R·cos30. Both fans of a shared
                // edge emit the same three points, so seams are watertight.
                float ang = Mathf.DegToRad(30f * i);
                float rad = (i % 2 == 0) ? HexR : HexR * 0.8660254f;
                Vertex(i, new Vector3(o.X + Mathf.Cos(ang) * rad, y, o.Z + Mathf.Sin(ang) * rad));
            }
            for (int k = 0; k < 6; k++)
            {
                float ang = Mathf.DegToRad(60f * k);
                Vertex(12 + k, new Vector3(o.X + Mathf.Cos(ang) * HexR * 0.5f, y, o.Z + Mathf.Sin(ang) * HexR * 0.5f));
            }
            Vertex(18, centre);
            for (int k = 0; k < 6; k++)
            {
                int m = 12 + k, next = 12 + (k + 1) % 6;
                int e0 = 2 * k, e1 = 2 * k + 1, e2 = (2 * k + 2) % 12;
                Tri(18, m, next);
                Tri(m, e0, e1);
                Tri(m, e1, next);
                Tri(next, e1, e2);
            }
            offset += 19;
        }
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        Pack(arrays, Mesh.ArrayType.Vertex, System.MemoryExtensions.AsSpan(points, 0, count));
        Pack(arrays, Mesh.ArrayType.Normal, System.MemoryExtensions.AsSpan(_waterNormals, 0, count));
        Pack(arrays, Mesh.ArrayType.Color, System.MemoryExtensions.AsSpan(colors, 0, count));
        Pack(arrays, Mesh.ArrayType.Index, System.MemoryExtensions.AsSpan(indices, 0, cursor));
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh.GetSurfaceCount() - 1;
    }

    /// <summary>Bake the shader's vertex channels for a water vertex.
    /// R: shore distance stand-in from true thickness (calms ripple at banks).
    /// G: depth 0..1 against WaterDepthNorm. B: reserved (flow, unused).
    /// A: spill = the water's fade-to-nothing channel, the max of two ramps:
    /// the disc-rim ramp (the rim sink dives the ground below the waterline,
    /// which would draw a water ring around the whole island) and the fog
    /// frontier ramp (the water mesh ends on hex outlines at the edge of the
    /// covered set; without a fade that polygon edge reads as a hex-stepped
    /// border inside the mist). Both dissolve the water well before its own
    /// mesh edge, so the only visible boundary is the mist itself.</summary>
    private Color WaterVertexColor(float wx, float wz)
    {
        float ground = SampleFieldHeight(wx, wz);
        float depth = WaterSurfaceY - ground;
        float r = Mathf.Clamp(depth / 0.09f, 0f, 1f);
        float g = Mathf.Clamp(depth / WaterDepthNorm, 0f, 1f);
        float dx = wx - _mapCenterX, dz = wz - _mapCenterZ;
        float dist = Mathf.Sqrt(dx * dx + dz * dz);
        // spill 0.40 (fade start) lands at discR-5.6, 0.85 (gone) at discR-2.9,
        // inside the mist rim so the dissolve hides under the fog wall.
        float a = Mathf.Clamp((dist - (_mapDiscR - 8f)) / 6f, 0f, 1f);
        a = Mathf.Max(a, ProximitySpills(wx, wz));
        return new Color(r, g, 0f, a);
    }

    /// <summary>Two spill ramps from one neighbourhood probe.
    /// FOG: fades water approaching DEEP hidden ground (hidden tiles that are
    /// not water continuations), so the surface dissolves under the opaque
    /// mist instead of ending on the covered set's hex outline. Continuation
    /// tiles do not count as frontier: water runs one ring under the mist and
    /// dies past it. Out-of-bounds counts as deep hidden.
    /// LAND: fades water out over any visible land tile's centre. The smooth
    /// field can drag a land tile with several deep-water neighbours below
    /// the flat waterline (the party's isthmus, 2026-08-27 screenshot); the
    /// ground then fails to bury the plane and a WALKABLE tile reads as
    /// water. The ramp guarantees the plane is gone by mid-tile while leaving
    /// the outer skirt (and so the depth foam waterline) untouched. On normal
    /// banks the faded region is already buried, so nothing changes.</summary>
    private float ProximitySpills(float wx, float wz)
    {
        var (cc, cr) = WorldToOffset(wx, wz);
        var (q0, r0) = HexCoord.OffsetToAxial(cc, cr);
        float bestFog = float.MaxValue, bestLand = float.MaxValue;
        for (int dq = -2; dq <= 2; dq++)
            for (int dr = -2; dr <= 2; dr++)
            {
                if (Mathf.Abs(dq + dr) > 2) continue;   // keep the probe a hex disc
                var (nc, nr) = HexCoord.AxialToOffset(q0 + dq, r0 + dr);
                var co = new Vector2I(nc, nr);
                bool hidden = !_world.InBounds(nc, nr) || _fog.FogAt(co) == Fog.Hidden;
                bool deepHidden = hidden && !_fogWaterContinuation.Contains(co);
                bool visibleLand = !hidden && !_world.GetTile(nc, nr).IsWater;
                if (!deepHidden && !visibleLand) continue;
                var o = TileOrigin(nc, nr);
                float ddx = wx - o.X, ddz = wz - o.Z;
                float d2 = ddx * ddx + ddz * ddz;
                if (deepHidden) bestFog = Mathf.Min(bestFog, d2);
                else bestLand = Mathf.Min(bestLand, d2);
            }
        float spill = 0f;
        if (bestFog < float.MaxValue)
        {
            float d = Mathf.Sqrt(bestFog);
            // Full spill within a hex radius of a deep-hidden centre; fade
            // begins about 2.2 units out (inside the continuation ring).
            spill = Mathf.Clamp((2.2f - d) / 1.2f, 0f, 1f);
        }
        if (bestLand < float.MaxValue)
        {
            float d = Mathf.Sqrt(bestLand);
            // Through the shader's 0.40/0.85 fade window this starts thinning
            // at d = 0.71 and is fully gone inside d = 0.55, well clear of
            // the pawn's footprint at the tile centre.
            spill = Mathf.Max(spill, Mathf.Clamp((0.85f - d) / 0.35f, 0f, 1f));
        }
        return spill;
    }

    /// <summary>Create (once) and restyle (every rebuild, so a surround cycle
    /// retunes it) the water material. Scale note: the combat shader's
    /// defaults assume combat world scale (depths 0.4 to 1.5 units); window
    /// water is a tenth of that, so every depth-driven knob is rescaled here.</summary>
    private void ResolveWaterMaterials()
    {
        if (_waterMat == null)
        {
            var shader = GD.Load<Shader>(WaterShaderPath);
            if (shader == null)
            {
                GD.PushWarning($"[ExpeditionWindow3D] Water shader missing at '{WaterShaderPath}'; water plane skipped.");
                EnableWaterPlane = false;
                return;
            }
            _waterNoiseTex ??= WindNoise.CreateSeamless(512, 0.008f, 24680);
            _waterMat = new ShaderMaterial { Shader = shader };
            _waterMat.SetShaderParameter("water_noise", _waterNoiseTex);
        }

        // Sky tones per surround, so the mirror reflects the ACTIVE sky story
        // rather than combat's blue day (a bright blue mirror inside the dark
        // scrying chamber would glow like a screen).
        Color horizon, zenith; float clouds;
        switch (_surround)
        {
            case SurroundStyle.Desk:
                horizon = new Color(0.62f, 0.55f, 0.45f); zenith = new Color(0.38f, 0.34f, 0.30f); clouds = 0.20f;
                break;
            case SurroundStyle.Vignette:
                horizon = new Color(0.30f, 0.42f, 0.55f); zenith = new Color(0.10f, 0.16f, 0.24f); clouds = 0.25f;
                break;
            default:   // Haze
                horizon = new Color(0.88f, 0.87f, 0.82f); zenith = new Color(0.45f, 0.60f, 0.74f); clouds = 0.55f;
                break;
        }

        void Common(ShaderMaterial m)
        {
            // MAP-SCALE motion (playtest 2026-08-27: combat-tuned motion read
            // as churning surf on the scrying map). One hex is kilometres, so
            // the surface may only shimmer: tiny amplitudes, drifts an order
            // of magnitude slower than combat, a softer per-pixel normal
            // (larger sample distance = gentler mirror wobble).
            m.SetShaderParameter("swell_amplitude", 0.006f);
            m.SetShaderParameter("swell_frequency", 2.2f);
            m.SetShaderParameter("swell_speed", 0.12f);
            m.SetShaderParameter("ripple_amplitude", 0.004f);
            m.SetShaderParameter("ripple_scale", 0.30f);
            m.SetShaderParameter("ripple_drift", new Vector2(0.008f, 0.012f));
            m.SetShaderParameter("normal_sample_dist", 0.08f);
            m.SetShaderParameter("micro_normal_strength", 0.10f);
            m.SetShaderParameter("micro_normal_scale", 2.6f);
            // Depth-driven knobs rescaled to window thickness.
            m.SetShaderParameter("use_depth_reads", true);
            m.SetShaderParameter("foam_from_depth", true);
            m.SetShaderParameter("foam_depth_range", WaterFoamRange);
            m.SetShaderParameter("depth_tint_distance", WaterDepthNorm);
            m.SetShaderParameter("edge_fade_distance", 0.02f);
            m.SetShaderParameter("foam_noise_scale", 0.9f);
            m.SetShaderParameter("foam_wobble", 0.03f);
            m.SetShaderParameter("foam_drift", new Vector2(0.004f, 0.006f));
            m.SetShaderParameter("cloud_drift", new Vector2(0.006f, 0.002f));
            // The banded sun glint saturates whole regions at survey distance
            // (the blown-white sheet): tighten and dim it hard.
            m.SetShaderParameter("glint_threshold", 0.995f);
            m.SetShaderParameter("glint_intensity", 0.25f);
            // Honest shallows (2026-08-27, "the blue is still there"): the
            // at-grade coasts make a wide shelf just under the waterline, and
            // at alpha 0.55 + the reflection floor it painted a solid teal
            // band that read as tinted GROUND. Near-transparent shallows show
            // the sandy bed instead; blue arrives with depth.
            m.SetShaderParameter("alpha_shallow", 0.28f);
            m.SetShaderParameter("reflection_base", 0.25f);
            // Rim handled by baked spill; the endless-sea horizon melt would
            // paint an opaque haze ring instead. Off.
            m.SetShaderParameter("horizon_melt_max", 0f);
            m.SetShaderParameter("sky_horizon", horizon);
            m.SetShaderParameter("sky_zenith", zenith);
            if (_sun != null)
                m.SetShaderParameter("sun_direction", -_sun.GlobalTransform.Basis.Z);
        }

        Common(_waterMat);
        _waterMat.SetShaderParameter("cloud_strength", clouds);
        // Sparse, slow sparkle: single paint daubs that wink, not glitter
        // fields (density lives in the threshold, size in the scale).
        _waterMat.SetShaderParameter("sparkle_scale", 2.2f);
        _waterMat.SetShaderParameter("sparkle_threshold", 0.93f);
        _waterMat.SetShaderParameter("sparkle_speed", 0.05f);
        _waterMat.SetShaderParameter("sparkle_ambient", 0.10f);
        _waterMat.SetShaderParameter("sparkle_sun_boost", 0.7f);
        _waterMat.SetShaderParameter("sparkle_sun_focus", 12f);
    }

    // ── City grounds (2026-08-27): real buildings instead of the grey blot ──
    // The strategic map's phase-2 trick, replayed here: a City's footprint
    // hosts a CampusGridManager at 1/3 scale, so the HOME city shows its
    // actual campus buildings and NPC cities show their paved district
    // lattices (the same thing the atlas renders; NPC layouts come from the
    // SHARED WorldAtlas3D.CityLayoutFor so the two views cannot drift).
    // Build nearby grounds ahead of travel. Only show them once the full
    // footprint is revealed and the site is known. Resample the contour
    // before showing a cached grid and release distant grids.
    // Contour: each 1/3-scale child tile samples the smooth field at its own
    // world position, so a hillside city drapes the slope. Read-only scenery;
    // window picking is pure math over the world grid and ignores it.

    [ExportGroup("Cities")]
    [Export] public bool EnableCityGrounds = true;

    private const float CityGroundsLift = 0.02f;
    private readonly Dictionary<int, CampusGridManager> _cityGrounds3D = new();
    private readonly Dictionary<int, IEnumerator<int>> _cityLoads = new();
    private bool _initialCities = true;

    private bool CityVisible(int index)
        => _cityGrounds3D.TryGetValue(index, out CampusGridManager grounds) && grounds.Visible;

    private void PrepareCityTiles()
    {
        foreach (int i in _cityLoads.Keys)
        {
            AdvanceCity(i, false);
            break;
        }
    }

    private void AdvanceCity(int i, bool finish)
    {
        if (!_cityLoads.TryGetValue(i, out IEnumerator<int> load)) return;
        ulong start = Time.GetTicksUsec();
        while (load.MoveNext())
        {
            if (!finish && Time.GetTicksUsec() - start >= 1500) return;
        }
        load.Dispose();
        _cityLoads.Remove(i);
        WorldSettlement city = _world.Settlements[i];
        if (city.CenterX == _world.HomeX && city.CenterY == _world.HomeY && SaveManager.ActiveSave != null)
            _cityGrounds3D[i].LoadLandmarks(SaveManager.ActiveSave.HasFlag);
    }

    private void RefreshCityGrounds()
    {
        if (!EnableCityGrounds || _world == null)
        {
            FreeAllCityGrounds();
            return;
        }
        for (int i = 0; i < _world.Settlements.Count; i++)
        {
            var s = _world.Settlements[i];
            if (s.Tier != SettlementTier.City) { continue; }
            int distance = HexCoord.OffsetDistance(_center.X, _center.Y, s.CenterX, s.CenterY);
            bool known = s.Tiles.Count > 0;
            foreach (var (x, y) in s.Tiles)
            {
                if (_fog.FogAt(new Vector2I(x, y)) == Fog.Revealed) continue;
                known = false;
                break;
            }
            if (known && SiteHidden?.Invoke(new Vector2I(s.CenterX, s.CenterY)) == true)
                known = false;
            // One extra window of lead time. Hysteresis keeps the grid alive
            // across a reversal. Never show a partially revealed city.
            if (!known && distance > WindowRadius * 2)
            {
                if (_cityGrounds3D.TryGetValue(i, out CampusGridManager far))
                {
                    far.Hide();
                    if (distance > WindowRadius * 2 + 3)
                    {
                        if (_cityLoads.Remove(i, out IEnumerator<int> load)) load.Dispose();
                        _cityGrounds3D.Remove(i);
                        Retire(far);
                    }
                }
                continue;
            }
            if (!_cityGrounds3D.ContainsKey(i)) BuildCityGrounds(i, s);
            if (!_cityGrounds3D.TryGetValue(i, out CampusGridManager node)) continue;
            if (_initialCities || known) AdvanceCity(i, true);
            if (known && !node.Visible)
            {
                Vector3 c = TileOrigin(s.CenterX, s.CenterY);
                node.Position = new Vector3(c.X, SampleFieldHeight(c.X, c.Z) + CityGroundsLift, c.Z);
                node.RefreshSceneryContour();
            }
            node.Visible = known;
        }
        _initialCities = false;
    }

    private void FreeAllCityGrounds()
    {
        foreach (IEnumerator<int> load in _cityLoads.Values) load.Dispose();
        _cityLoads.Clear();
        foreach (var g in _cityGrounds3D.Values) Retire(g);
        _cityGrounds3D.Clear();
        _initialCities = true;
    }

    private void BuildCityGrounds(int index, WorldSettlement s)
    {
        var save = SaveManager.ActiveSave;
        bool isHome = s.CenterX == _world.HomeX && s.CenterY == _world.HomeY;
        CampusMapSaveData map;
        List<BuildingSaveData> buildings;
        if (isHome && save?.Ledger?.CampusMap != null && save.Ledger.CampusMap.Tiles.Count > 0)
        {
            map = save.Ledger.CampusMap;
            buildings = save.Ledger.Buildings;
        }
        else
        {
            map = WorldAtlas3D.CityLayoutFor(s);
            buildings = new List<BuildingSaveData>();
        }
        if (map.Tiles.Count == 0) return;

        var grounds = HexField3D.CityGrounds($"WinCityGrounds{index}");
        grounds.ShowNameLabels = false;   // scenery here: no floating tag cloud
        grounds.Hide();
        grounds.ProcessMode = ProcessModeEnum.Disabled;
        AddChild(grounds);
        Vector3 c = TileOrigin(s.CenterX, s.CenterY);
        // Transform + height provider BEFORE LoadFromSave (the atlas's rule:
        // the provider's world→local conversion reads the global transform).
        grounds.Position = new Vector3(c.X, SampleFieldHeight(c.X, c.Z) + CityGroundsLift, c.Z);
        grounds.ChildTopWorldY = child =>
        {
            // Child axial → world XZ on the 1/3 sublattice (flat-top axial
            // formula scaled by HexRadius/3), then the smooth field height.
            float lx = child.X * 1.5f / 3f;
            float lz = (child.Y + child.X * 0.5f) * Mathf.Sqrt(3f) / 3f;
            return SampleFieldHeight(c.X + lx, c.Z + lz) + CityGroundsLift;
        };
        _cityGrounds3D[index] = grounds;
        _cityLoads[index] = grounds.LoadScenery(map, buildings);
    }

    // ── Scrying table rig ────────────────────────────────────────────────────
    private const uint RigLayer = 2;   // render layer for table/figures (bit 1)

    /// <summary>Build the scrying-chamber frame around the map: a round table the
    /// projection hovers over, a chamber floor, a glowing projection rim, an
    /// arcane light, and a ring of stand-in companions. Positioned at the current
    /// map centre so it travels with a sliding window. The arcane light is
    /// cull-masked to <see cref="RigLayer"/> so it lights only the rig; the map's
    /// tuned colours are untouched. Nothing here is pickable (picking is pure math
    /// over the tile grid, not physics), so it's purely a visual frame.</summary>
    private void BuildScryingRig()
    {
        // The messenger must survive a refresh while the party takes a step.
        if (_messenger != null && GodotObject.IsInstanceValid(_messenger) && _messenger.GetParent() == _scryRig)
            _messenger.Reparent(this);
        Retire(_scryRig);
        _scryRig = new Node3D { Name = "ScryingRig" };
        AddChild(_scryRig);

        float R = _mapDiscR;
        Vector3 c = new Vector3(_mapCenterX, 0f, _mapCenterZ);
        float tableTopY = TableTopY;   // just below the map's lowest ground ⇒ projection floats
        float floorY = FloorY;         // chamber floor the figures stand on

        void Add(Node3D n) { if (n is VisualInstance3D vi) vi.Layers = RigLayer; _scryRig.AddChild(n); }

        // The chamber shell: floor, a round wall, a ceiling, a ring of pillars
        // and the sconces between them. All of it sized off R (see the Room
        // exports), so the room stays the same room whatever window radius the
        // sortie was built with.
        float chamberR = R * ChamberRadiusMul;
        float wallH = R * ChamberWallHeightMul;
        var wallMat = new StandardMaterial3D
        {
            AlbedoColor = WallColor, Roughness = 0.95f,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,   // seen from inside
        };
        Add(new MeshInstance3D
        {
            Name = "ChamberFloor",
            Mesh = new CylinderMesh { TopRadius = chamberR, BottomRadius = chamberR, Height = 0.4f, RadialSegments = 64 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = FloorColor, Roughness = 1f },
            Position = c + new Vector3(0f, floorY - 0.2f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        Add(new MeshInstance3D
        {
            Name = "ChamberWall",
            Mesh = new CylinderMesh
            {
                TopRadius = chamberR, BottomRadius = chamberR, Height = wallH,
                RadialSegments = 64, CapTop = false, CapBottom = false,
            },
            MaterialOverride = wallMat,
            Position = c + new Vector3(0f, floorY + wallH * 0.5f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        Add(new MeshInstance3D
        {
            Name = "ChamberCeiling",
            Mesh = new CylinderMesh { TopRadius = chamberR, BottomRadius = chamberR, Height = 0.4f, RadialSegments = 64 },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = FloorColor.Darkened(0.25f), Roughness = 1f,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,   // seen from below
            },
            Position = c + new Vector3(0f, floorY + wallH + 0.2f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        // Pillars sit half a step off the cardinal angles so none stands in
        // front of the door (which is at -Z); the sconces sit ON the cardinal
        // angles, so one hangs directly over the door and lights it.
        int pillars = Mathf.Max(3, ChamberPillars);
        float pillarRing = chamberR - PillarRadius - 0.6f;
        var pillarMat = new StandardMaterial3D { AlbedoColor = WallColor.Lightened(0.08f), Roughness = 0.9f };
        for (int i = 0; i < pillars; i++)
        {
            float a = Mathf.Tau * (i + 0.5f) / pillars;
            Add(new MeshInstance3D
            {
                Name = $"Pillar{i}",
                Mesh = new CylinderMesh { TopRadius = PillarRadius, BottomRadius = PillarRadius * 1.15f, Height = wallH, RadialSegments = 12 },
                MaterialOverride = pillarMat,
                Position = c + new Vector3(Mathf.Cos(a) * pillarRing, floorY + wallH * 0.5f, Mathf.Sin(a) * pillarRing),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        float sconceRing = chamberR - 2.2f;
        float sconceY = floorY + wallH * 0.48f;
        var flameMat = new StandardMaterial3D
        {
            AlbedoColor = SconceColor, EmissionEnabled = true, Emission = SconceColor, EmissionEnergyMultiplier = 3.0f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        for (int i = 0; i < pillars; i++)
        {
            float a = Mathf.Tau * i / pillars;
            Vector3 sp = c + new Vector3(Mathf.Cos(a) * sconceRing, sconceY, Mathf.Sin(a) * sconceRing);
            Add(new MeshInstance3D
            {
                Name = $"SconceFlame{i}",
                Mesh = new SphereMesh { Radius = 0.42f, Height = 0.84f, RadialSegments = 8, Rings = 4 },
                MaterialOverride = flameMat,
                Position = sp,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
            Add(new OmniLight3D
            {
                Name = $"Sconce{i}",
                LightColor = SconceColor, LightEnergy = SconceEnergy * 4f, OmniRange = R * 1.4f,
                OmniAttenuation = .68f,
                ShadowEnabled = false, LightCullMask = RigLayer,
                Position = sp,
            });
        }

        // The scrying table: a round pedestal/basin the projection sits over.
        Add(new MeshInstance3D
        {
            Name = "ScryTable",
            Mesh = new CylinderMesh { TopRadius = R + 1.2f, BottomRadius = R + 2.2f, Height = tableTopY - floorY, RadialSegments = 48 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = TableColor, Roughness = 0.85f },
            Position = c + new Vector3(0f, (tableTopY + floorY) * 0.5f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        // The LENS FRAME (2026-08-21 playtest: "contained in the frame"). The
        // rim used to be a flat annulus at table level, far below the mist, so
        // the fog looked like it was spilling over an open plate. Now the
        // frame is a vessel: a dark barrel wall rises from the table top to
        // just above the mist deck's crests, and the glowing annulus sits on
        // its lip, so the mist reads as held INSIDE the scrying lens.
        float rimY = FogSlabHeight + 0.12f + MistDeckAmp + 0.35f;   // just above the mist tops
        Add(new MeshInstance3D
        {
            Name = "LensBarrel",
            Mesh = new CylinderMesh
            {
                TopRadius = R + 0.55f, BottomRadius = R + 0.75f,
                Height = rimY - tableTopY, RadialSegments = 64,
                CapTop = false, CapBottom = false,
            },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = TableColor.Darkened(0.15f), Roughness = 0.8f,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,   // inner wall visible from above
            },
            Position = c + new Vector3(0f, (rimY + tableTopY) * 0.5f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        // A narrow line of light sits inside a graduated brass rim.
        var brass = new StandardMaterial3D
        {
            AlbedoColor = UITheme.Gold, Metallic = .48f, Roughness = .38f,
            EmissionEnabled = true, Emission = UITheme.Gold, EmissionEnergyMultiplier = .34f,
        };
        void Band(string name, float radius, float y, float width, Vector3 origin)
        {
            Add(new MeshInstance3D
            {
                Name = name,
                Mesh = new TorusMesh { InnerRadius = radius-width, OuterRadius = radius+width,
                    Rings = 112, RingSegments = 8 },
                MaterialOverride = brass, Position = origin + Vector3.Up*y,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        Band("BrassRim", R+.68f, rimY, .24f, c);
        Band("LowerRim", R+.78f, tableTopY, .11f, c);
        Band("FloorInlay", R+3.1f, floorY+.02f, .07f, c);
        Band("Cornice", chamberR-.4f, floorY+wallH-.85f, .24f, c);
        Band("Dado", chamberR-.42f, floorY+2f, .13f, c);
        for (int i = 0; i < 48; i++)
        {
            var frame = new Basis(Vector3.Up, i*Mathf.Tau/48);
            Add(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(.14f, i%4 == 0 ? 1.35f : .52f, .16f) },
                MaterialOverride = brass, Basis = frame,
                Position = c + frame.Z*(R+.68f) + Vector3.Up*(rimY-.45f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        Add(MakeRing(c + new Vector3(0f, rimY, 0f), R + 0.21f, R + 0.46f, ArcaneGlow, ProjectionRimEnergy));

        // Arcane light from the projection. It lights ONLY the rig (cull mask), so
        // the map colours stay as tuned. No shadows (avoids the acne we fixed).
        // Energy/range up so it pools visible light on the table + floor around
        // the projection rather than leaving a black void when zoomed out.
        Add(new OmniLight3D
        {
            Name = "ScryGlow",
            LightColor = ArcaneGlow, LightEnergy = GlowEnergy, OmniRange = R * 2.8f,
            ShadowEnabled = false, LightCullMask = RigLayer,
            Position = c + new Vector3(0f, tableTopY + 2.4f, 0f),
        });

        // The wizard's desk, beside the stone (2026-09-23). Notes land here.
        // Placed on the camera's side of the table so it sits at the bottom of
        // the frame when the wizard looks up, where a desk beside you would be.
        _deskPos = c + new Vector3(R + DeskOffset, floorY, R * 0.55f);
        Add(new MeshInstance3D
        {
            Name = "ScryDesk",
            Mesh = new BoxMesh { Size = new Vector3(7.4f, DeskHeight, 4.2f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = TableColor.Lightened(0.08f), Roughness = 0.9f },
            Position = _deskPos + new Vector3(0f, DeskHeight * 0.5f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        Add(new MeshInstance3D
        {
            Name = "DeskEdging", Mesh = new BoxMesh { Size = new Vector3(7.55f, .11f, 4.32f) },
            Position = _deskPos + Vector3.Up * (DeskHeight - .17f), MaterialOverride = brass,
        });
        Add(new OmniLight3D
        {
            Name = "ReadingLight", LightColor = SconceColor, LightEnergy = 3f, OmniRange = 10f,
            Position = _deskPos + new Vector3(-1.8f, DeskHeight + 2.4f, .6f), LightCullMask = RigLayer,
        });
        // The chamber door, set into the far wall. Messengers come in through it.
        _doorPos = c + new Vector3(0f, floorY, -(chamberR - 0.8f));
        Add(new MeshInstance3D
        {
            Name = "ChamberDoorFrame",
            Mesh = new BoxMesh { Size = new Vector3(DoorWidth + 1.6f, DoorHeight + 0.8f, 0.9f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = WallColor.Lightened(0.15f), Roughness = 0.9f },
            Position = _doorPos + new Vector3(0f, (DoorHeight + 0.8f) * 0.5f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        Add(new MeshInstance3D
        {
            Name = "ChamberDoor",
            Mesh = new BoxMesh { Size = new Vector3(DoorWidth, DoorHeight, 0.5f) },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = TableColor.Darkened(0.35f), Roughness = 0.95f,
                EmissionEnabled = true, Emission = ArcaneGlow, EmissionEnergyMultiplier = 0.04f,
            },
            Position = _doorPos + new Vector3(0f, DoorHeight * 0.5f, 0.3f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        // Notes already waiting are re-laid every time the rig rebuilds.
        _noteStack = new Node3D { Name = "DeskNotes" };
        Add(_noteStack);
        SetDeskNotes(_deskNoteCount);

        // Stand-in companions around the rim, faces turned to the map.
        int n = Mathf.Max(1, CompanionCount);
        float ringR = R + CompanionRingMargin;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Tau * (i + 0.5f) / n;
            var basePos = c + new Vector3(Mathf.Cos(a) * ringR, floorY, Mathf.Sin(a) * ringR);
            Add(MakeStandIn(basePos, c));
        }
    }

    /// <summary>Flat emissive annulus (ring) in the XZ plane, orientation-proof
    /// (built directly), used for the glowing projection rim.</summary>
    private MeshInstance3D MakeRing(Vector3 centre, float inner, float outer, Color glow, float energy)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        const int seg = 72;
        for (int i = 0; i < seg; i++)
        {
            float a0 = Mathf.Tau * i / seg, a1 = Mathf.Tau * (i + 1) / seg;
            Vector3 i0 = centre + new Vector3(Mathf.Cos(a0) * inner, 0f, Mathf.Sin(a0) * inner);
            Vector3 i1 = centre + new Vector3(Mathf.Cos(a1) * inner, 0f, Mathf.Sin(a1) * inner);
            Vector3 o0 = centre + new Vector3(Mathf.Cos(a0) * outer, 0f, Mathf.Sin(a0) * outer);
            Vector3 o1 = centre + new Vector3(Mathf.Cos(a1) * outer, 0f, Mathf.Sin(a1) * outer);
            foreach (var v in new[] { i0, o0, o1, i0, o1, i1 })
            { st.SetNormal(Vector3.Up); st.AddVertex(v); }
        }
        return new MeshInstance3D
        {
            Name = "ProjectionRim",
            Mesh = st.Commit(),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = glow, EmissionEnabled = true, Emission = glow, EmissionEnergyMultiplier = energy,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    /// <summary>One stylised stand-in companion: a robed body + head, dark with a
    /// faint arcane under-light, turned to face the map centre. Real companion
    /// models replace these in a later pass.</summary>
    // ── Looking up from the stone (2026-09-23) ──────────────────────────
    //    Ruled: the wizard can look up from the palantir. News arrives as a
    //    note on the desk, a messenger through the door, or a sending through
    //    the stone itself. The room already existed as set dressing; this
    //    gives it a desk, a door, and a reason to be looked at.

    [ExportGroup("Scrying Chamber Desk")]
    [Export] public float DeskOffset = 5.5f;      // desk edge past the table's rim
    [Export] public float DeskHeight = 3.0f;      // a writing desk beside a 6 unit figure
    [Export] public float LookUpSeconds = 0.55f;
    [Export] public float MessengerWalkSeconds = 1.4f;

    // The chamber proper (2026-09-23: "just a dark room, expand it"). Sized off
    // the projection radius R, the one length the player has a feel for: a desk
    // four units wide means nothing until it stands beside a table twenty four
    // across. The wall and pillars give the fog something to sit against; the
    // sconces give the wall something to be lit by; the ceiling keeps the
    // look-up from staring into the void above the wall's lip.
    [ExportGroup("Scrying Chamber Room")]
    [Export] public float ChamberRadiusMul = 2.8f;       // wall radius = R * this (look-up camera sits at about 2.05 R)
    [Export] public float ChamberWallHeightMul = 1.3f;   // wall height = R * this
    [Export] public int ChamberPillars = 8;
    [Export] public float PillarRadius = 1.6f;
    [Export] public Color WallColor = new Color(0.17f, 0.16f, 0.20f);
    [Export] public Color SconceColor = new Color(1.0f, 0.74f, 0.46f);
    [Export] public float SconceEnergy = 1.8f;
    [Export] public float DoorWidth = 4.4f;
    [Export] public float DoorHeight = 9.6f;

    // Ground definition (2026-09-23). The smooth field is C1 by design and
    // was reading as one soft lump: nothing in the geometry for the light to
    // catch. Three levers, each an export so the look is judged in-scene:
    // RIDGES (per-terrain crag noise masked by a ruggedness field, so plains
    // stay calm and mountains break into crests), the SUN (lower and stronger
    // against a weaker fill, so slopes actually differ in tone), and INK
    // (slope darkening and optional contour lines in the shader, the map
    // convention a scrying table would use).
    [ExportGroup("Ground Definition")]
    [Export] public float RidgeAmp = 0.55f;          // crest height on full-ruggedness ground, world units
    [Export] public float RidgeDetailAmp = 0.16f;    // finer second octave
    [Export] public float SlopeDarken = 0.35f;       // steep faces darken toward this fraction
    [Export] public float ContourInk = 0.22f;        // 0 = no contour lines
    [Export] public float ContourSpacing = 0.30f;    // world units between lines
    [Export] public float GroundToonBands = 4f;
    [Export] public float GroundToonSoftness = 0.12f;
    [Export] public float GroundToonJitter = 0.6f;

    [ExportGroup("Chamber Sun")]
    [Export] public float SunPitchDeg = -34f;        // was -45: a lower sun rakes the relief
    [Export] public float SunYawDeg = -40f;
    [Export] public float SunEnergy = 0.94f;
    [Export] public float SunShadowNormalBias = 2.0f;   // was 3.0; lower lets ridges shade themselves, raise if acne returns
    [Export] public bool ChamberSsao = true;
    [Export] public float SsaoRadius = 1.4f;
    [Export] public float SsaoIntensity = 2.4f;

    private Vector3 _deskPos;
    private Vector3 _doorPos;
    private Node3D _noteStack;
    private int _deskNoteCount;
    private Node3D _messenger;
    private Tween _lookTween;
    private Tween _messengerTween;

    /// <summary>0 at the stone, 1 looking up at the room. Blended inside
    /// PlaceCamera so the ordinary orbit and the look-up share ONE camera
    /// function and cannot drift apart.</summary>
    private float _lookUp;

    /// <summary>Fired when a look-up or look-down finishes.</summary>
    [Signal] public delegate void LookChangedEventHandler(bool lookingUp);

    /// <summary>Lift the gaze from the stone to the room. The desk comes into
    /// the bottom of the frame, the door into the middle distance.</summary>
    public void LookUp()
    {
        AnimateLook(1f);
    }

    public void LookDown()
    {
        AnimateLook(0f);
    }

    private void AnimateLook(float target)
    {
        _follow?.Kill();
        _dragging = false;
        InvalidateHover();
        TileUnhovered?.Invoke();
        _lookTween?.Kill();
        _lookTween = CreateTween();
        _lookTween.TweenMethod(Callable.From<float>(v => { _lookUp = v; PlaceCamera(); }),
                               _lookUp, target, ReducedMotion ? 0.01f : LookUpSeconds)
                  .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _lookTween.Finished += () => EmitSignal(SignalName.LookChanged, target > 0.5f);
    }

    /// <summary>Lay N notes on the desk. Small pale leaves, slightly fanned so
    /// three do not read as one. Called by the host whenever the unread count
    /// changes and by the rig when it rebuilds.</summary>
    public void SetDeskNotes(int count)
    {
        _deskNoteCount = Mathf.Max(0, count);
        if (_noteStack == null)
        {
            return;
        }
        foreach (var ch in _noteStack.GetChildren())
        {
            ch.QueueFree();
        }
        int shown = Mathf.Min(_deskNoteCount, 6);
        for (int i = 0; i < shown; i++)
        {
            float fan = (i - (shown - 1) * 0.5f) * 0.18f;
            float ns = DeskHeight / 2.4f;   // the leaves were drawn for a 2.4 desk
            var leaf = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(1.3f * ns, 0.05f, 0.9f * ns) },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = UITheme.ScryNotePaper, Roughness = 1f,
                    EmissionEnabled = true, Emission = UITheme.ScryNotePaper, EmissionEnergyMultiplier = 0.12f,
                },
                Position = _deskPos + new Vector3(0.6f * ns + i * 0.08f, DeskHeight + 0.03f + i * 0.055f, -0.3f * ns + i * 0.06f),
                RotationDegrees = new Vector3(0f, 8f + fan * 60f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Layers = RigLayer,
            };
            _noteStack.AddChild(leaf);
        }
    }

    /// <summary>A figure comes through the door and walks to the wizard's side.
    /// <paramref name="onArrived"/> fires when they stop, which is when there
    /// is something to say. One at a time: a second summons while one is in
    /// the room replaces them, because two people talking over each other is
    /// worse than one of them being late.</summary>
    public void EnterMessenger(System.Action onArrived)
    {
        DismissMessenger(immediate: true);
        if (_scryRig == null)
        {
            onArrived?.Invoke();
            return;
        }

        // The door, desk and visitor tween all live in chamber coordinates.
        Vector3 c = new Vector3(_mapCenterX, 0f, _mapCenterZ) - _scryRig.Position;
        Vector3 stand = c + new Vector3(-(_mapDiscR + 4.2f), FloorY, -2.4f);
        _messenger = MakeStandIn(_doorPos, c);
        _messenger.Name = "Messenger";
        _scryRig.AddChild(_messenger);

        _messengerTween?.Kill();
        _messengerTween = CreateTween();
        _messengerTween.TweenProperty(_messenger, "position", stand, MessengerWalkSeconds)
                       .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        _messengerTween.Finished += () => onArrived?.Invoke();
    }

    /// <summary>The messenger leaves the way they came.</summary>
    public void DismissMessenger(bool immediate = false)
    {
        _messengerTween?.Kill();
        var fig = _messenger;
        _messenger = null;
        if (fig == null || !GodotObject.IsInstanceValid(fig))
        {
            return;
        }
        if (immediate)
        {
            fig.QueueFree();
            return;
        }
        var t = CreateTween();
        t.TweenProperty(fig, "position", _doorPos, MessengerWalkSeconds)
         .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
        t.Finished += () => { if (GodotObject.IsInstanceValid(fig)) fig.QueueFree(); };
    }

    /// <summary>The stone flares: the glow light pulses up and back. The
    /// visible half of a sending; the pause is the host's.</summary>
    public void PulseStone(float seconds)
    {
        var glow = _scryRig?.GetNodeOrNull<OmniLight3D>("ScryGlow");
        if (glow == null)
        {
            return;
        }
        float baseEnergy = glow.LightEnergy;
        var t = CreateTween();
        t.TweenProperty(glow, "light_energy", baseEnergy * 3.2f, seconds * 0.35f)
         .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        t.TweenProperty(glow, "light_energy", baseEnergy, seconds * 0.65f)
         .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
    }

    private Node3D MakeStandIn(Vector3 basePos, Vector3 lookCentre)
    {
        float h = CompanionHeight;   // head clears the table rim to peer at the map
        float k = h / 3.2f;          // girth follows height (the radii were drawn for 3.2)
        var fig = new Node3D { Position = basePos };
        var robe = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.28f * k, BottomRadius = 0.62f * k, Height = h * 0.8f, RadialSegments = 8 },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = CompanionRobe, Roughness = 1f,
                EmissionEnabled = true, Emission = ArcaneGlow, EmissionEnergyMultiplier = 0.10f,
            },
            Position = new Vector3(0f, h * 0.4f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Layers = RigLayer,
        };
        var head = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.26f * k, Height = 0.52f * k, RadialSegments = 10, Rings = 6 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.14f, 0.13f, 0.16f), Roughness = 1f },
            Position = new Vector3(0f, h * 0.8f + 0.18f * k, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Layers = RigLayer,
        };
        fig.AddChild(robe); fig.AddChild(head);
        // Yaw to face the map centre (compute directly; no in-tree LookAt needed).
        Vector3 dir = new Vector3(lookCentre.X - basePos.X, 0f, lookCentre.Z - basePos.Z);
        if (dir.LengthSquared() > 1e-4f)
            fig.Rotation = new Vector3(0f, Mathf.Atan2(dir.X, dir.Z), 0f);
        return fig;
    }

    /// <summary>True when any hex neighbor of a Hidden tile is itself not Hidden:
    /// the canvas tile borders painted/underpainted ground and takes the wet-edge
    /// darkening (see Hex3DPalette.CanvasTone). Absent coords read Hidden, matching
    /// the fog model's contract, so the window boundary stays clean canvas.</summary>
    private bool HasPaintedNeighbor(Vector2I c)
        => HexField3D.AnyNeighbor(c.X, c.Y, (nc, nr) => _fog.FogAt(new Vector2I(nc, nr)) != Fog.Hidden);

    /// <summary>WINDOW-ONLY height compression (user ruling 2026-08-12: full
    /// strategic terracing is busy and hard to navigate at walking zoom). The
    /// strategic map's relief is INFORMATION at survey distance; here the
    /// information is adjacency and walkability, so the variable part of the
    /// height is compressed: relief survives as gentle steps, cliffs stop
    /// occluding the tiles behind them. 1.0 restores the strategic profile.</summary>
    // 0.65 (was 0.45, relief pass 2026-08-27): the 0.45 ruling answered
    // TERRACED tiles occluding rows behind them; the smooth heightmap has no
    // terraces, and at 0.45 on top of the wide kernel the map read as a
    // billiard table. Pull back toward 0.45 if tall revealed peaks start
    // hiding tiles at shallow pitch.
    private const float HeightScale = 0.65f;

    private float TileHeight(Vector2I c)
    {
        var t = _world.GetTile(c.X, c.Y);
        if (_fog.FogAt(c) == Fog.Hidden) return VoidSlabHeight;
        // Water beds sit deeper when the painterly water plane is on: the plane
        // needs real thickness under it for the depth tint and depth foam to
        // read (waterline 0.175 minus bed). With the plane off, the old flat
        // colour heights return unchanged.
        if (t.IsOcean) return EnableWaterPlane ? 0.02f : 0.08f;
        if (t.IsLake) return EnableWaterPlane ? 0.07f : 0.12f;
        float h = HexField3D.LandHeight(t);
        return HexField3D.LandBase + (h - HexField3D.LandBase) * HeightScale;
    }

    // ── Volumetric mist over undiscovered ground (2026-08-21, rev 2) ─────────
    // Playtest rev 2: the single translucent sheet read as a flat wash and let
    // the unexplored terrain colour bleed through. Now a three-layer stack that
    // fakes a volume convincingly on any renderer:
    //  1. DECK: a subdivided plane vertex-DISPLACED by curl-bent scrolling
    //     noise (real lumpy geometry, finite-difference normals, manual lambert
    //     shading) that goes NEAR-OPAQUE over fully hidden ground, so the
    //     canvas colour underneath is actually gone;
    //  2/3. WISPS: two light translucent sheets above at different scales,
    //     speeds and directions; their parallax against the moving deck is
    //     what sells the volume. All alpha comes from the blurred hidden-mask
    //     (world-space lookup), so mist sits only over undiscovered ground and
    //     thins to wisps at the frontier. Silhouette-ring tiles stay unmisted.
    private const float MistDeckHeight = FogSlabHeight + 0.12f;
    private const float MistDeckAmp = 0.95f;      // vertex displacement ceiling
    private const int MistMaskRes = 112;
    private NoiseTexture2D _mistNoise;
    private ImageTexture _mistMask;
    private readonly float[] _fogSamples = new float[MistMaskRes * MistMaskRes];
    private readonly byte[] _fogPixels = new byte[MistMaskRes * MistMaskRes];
    private readonly Dictionary<string, Shader> _mistShaders = new();
    private const int MistDeckSubdiv = 100;

    private const string MistDeckShaderCode = @"
shader_type spatial;
render_mode unshaded, blend_mix, cull_back, shadows_disabled;

uniform sampler2D hidden_mask : filter_linear, repeat_disable;
uniform sampler2D noise_tex : filter_linear, repeat_enable;
uniform vec4 mist_color : source_color = vec4(0.52, 0.55, 0.72, 1.0);
uniform float density : hint_range(0.0, 1.0) = 0.96;
uniform float amp = 0.95;
uniform float swirl = 0.4;
uniform float speed = 0.03;
uniform vec2 mask_min;
uniform vec2 mask_size;
uniform vec2 disc_center;
uniform float disc_radius = 1e6;
uniform float rim_fade = 6.0;
uniform vec2 wind = vec2(1.0, 0.35);
uniform float rim_reach = 0.5;

varying float v_cloud;
varying vec3 v_normal;
varying vec3 v_world;

// Rolling ADVECTION, not churn: every octave drifts the SAME heading at a
// different rate (in-cloud parallax), and the curl field itself evolves
// slowly. The old counter-scrolling octaves had zero net motion: pure
// in-place churn, which reads as boiling liquid, not weather.
float cloud(vec2 p, float t) {
    vec2 drift = normalize(wind) * t;
    float na = textureLod(noise_tex, p * 0.9 - drift * 0.35 + vec2(0.0, t * 0.05), 0.0).r;
    float nb = textureLod(noise_tex, p * 1.3 - drift * 0.5 + vec2(t * 0.04, 0.0), 0.0).r;
    vec2 bend = vec2(na - 0.5, nb - 0.5) * swirl;
    float body = textureLod(noise_tex, p * 0.5 + bend - drift, 0.0).r;
    float wisp = textureLod(noise_tex, p * 1.5 + bend * 1.4 - drift * 1.4, 0.0).r;
    return clamp(body * 0.75 + wisp * 0.45, 0.0, 1.0);
}

void vertex() {
    vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    vec2 muv = (wp.xz - mask_min) / mask_size;
    float m = textureLod(hidden_mask, muv, 0.0).r;
    float t = TIME * speed;
    // Broader features than rev 2 (0.13 → 0.09): banks and shelves, not bubbles.
    vec2 p = wp.xz * 0.09;
    float c = cloud(p, t);
    // Finite-difference normal from the same field (dx in world units).
    float e = 0.5;
    float cx = cloud(p + vec2(e * 0.09, 0.0), t);
    float cz = cloud(p + vec2(0.0, e * 0.09), t);
    // Displacement is full-height to the wall (rev 6): the barrel lip sits
    // at deck base + FULL amp + 0.35, so rolling cloud clears the frame.
    // Rim/mask ALPHA moved to the FRAGMENT stage (rev 8): computed per-
    // vertex they were interpolated across the 100² grid's triangles, which
    // quantized the circular fade into a sawtooth at the rim (the arrowed
    // jagged seam). Per-pixel, the edge is a true circle.
    VERTEX.y += c * amp * m;
    v_cloud = c;
    v_world = wp;
    v_normal = normalize(vec3((c - cx) * amp * m / e, 1.0, (c - cz) * amp * m / e));
}

void fragment() {
    // Manual lambert off the displaced surface: crests catch light, hollows
    // sink. The shading is what makes the deck read as a body, not a sheet.
    float lit = clamp(dot(normalize(v_normal), normalize(vec3(0.45, 0.75, 0.35))), 0.0, 1.0);
    ALBEDO = mist_color.rgb * (0.52 + 0.50 * lit) + vec3(v_cloud * 0.04);
    // Near-opaque over fully hidden ground (the underlying colour must GO);
    // the frontier fade rides the blurred mask, the disc clip the rim.
    // Both are PER-PIXEL (rev 8), so neither edge can alias against the grid.
    float m = texture(hidden_mask, (v_world.xz - mask_min) / mask_size).r;
    float dRim = distance(v_world.xz, disc_center);
    float arim = 1.0 - smoothstep(disc_radius - 1.2, disc_radius + rim_reach, dRim);
    ALPHA = smoothstep(0.04, 0.45, m) * density * arim;
}";

    private const string MistWispShaderCode = @"
shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, shadows_disabled;

uniform sampler2D hidden_mask : filter_linear, repeat_disable;
uniform sampler2D noise_tex : filter_linear, repeat_enable;
uniform vec4 mist_color : source_color = vec4(0.58, 0.61, 0.78, 1.0);
uniform float density : hint_range(0.0, 1.0) = 0.4;
uniform float scale = 0.2;
uniform float swirl = 0.35;
uniform float speed = 0.045;
uniform vec2 mask_min;
uniform vec2 mask_size;
uniform vec2 disc_center;
uniform float disc_radius = 1e6;
uniform float rim_fade = 6.0;
uniform vec2 wind = vec2(1.0, 0.35);
uniform float rim_reach = 0.5;

varying vec3 world_pos;

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec2 muv = (world_pos.xz - mask_min) / mask_size;
    float m = texture(hidden_mask, muv).r;
    if (m < 0.02) {
        ALPHA = 0.0;
    } else {
        vec2 uv = world_pos.xz * scale;
        float t = TIME * speed;
        // Same one-heading advection as the deck (see MistDeckShaderCode).
        vec2 drift = normalize(wind) * t;
        float na = texture(noise_tex, uv * 0.9 - drift * 0.35 + vec2(0.0, t * 0.05)).r;
        float nb = texture(noise_tex, uv * 1.3 - drift * 0.5 + vec2(t * 0.04, 0.0)).r;
        vec2 bend = vec2(na - 0.5, nb - 0.5) * swirl;
        float body = texture(noise_tex, uv * 0.55 + bend - drift).r;
        float wisp = texture(noise_tex, uv * 1.8 + bend * 1.4 - drift * 1.4).r;
        // Threshold into puffs (not a wash) so each sheet reads as drifting
        // cloud matter with gaps the deck shows through: the parallax cue.
        float puff = smoothstep(0.42, 0.75, body * 0.7 + wisp * 0.45);
        float edge = smoothstep(0.05, 0.55, m);
        // Alpha runs to rim_reach past the disc (the barrel wall), matching the
        // deck (see the deck shader's jagged-seam note).
        float rim = 1.0 - smoothstep(disc_radius - 1.2, disc_radius + rim_reach, distance(world_pos.xz, disc_center));
        ALPHA = puff * density * edge * rim;
        ALBEDO = mist_color.rgb + vec3(wisp * 0.05);
    }
}";

    /// <summary>Build the three-layer mist stack over the current field bounds:
    /// bake the blurred hidden-mask from the fog model, then the displaced deck
    /// plus two wisp sheets. Rebuilt with the tiles (fog changes every reveal).
    /// Style tint/density applied via <see cref="ApplyMistStyle"/>.</summary>
    private void RebuildMistLayer()
    {
        _mistMats.Clear();
        float w = _fieldMax.X - _fieldMin.X, h = _fieldMax.Y - _fieldMin.Y;
        if (w <= 0f || h <= 0f) return;

        // Bake the hidden mask: 1 = undiscovered (or off-world), 0 = painted.
        float[] raw = _fogSamples;
        for (int j = 0; j < MistMaskRes; j++)
        {
            for (int i = 0; i < MistMaskRes; i++)
            {
                float wx = _fieldMin.X + (i + 0.5f) / MistMaskRes * w;
                float wz = _fieldMin.Y + (j + 0.5f) / MistMaskRes * h;
                var (c, r) = WorldToOffset(wx, wz);
                bool hidden = !_world.InBounds(c, r) ||
                              _fog.FogAt(new Vector2I(c, r)) == Fog.Hidden;
                raw[j * MistMaskRes + i] = hidden ? 1f : 0f;
            }
        }
        // One 3×3 box pass: softens the tile-quantised edge so the shaders'
        // smoothsteps have a gradient to ride (wisps at the frontier).
        byte[] pixels = _fogPixels;
        for (int j = 0; j < MistMaskRes; j++)
        {
            for (int i = 0; i < MistMaskRes; i++)
            {
                float sum = 0f; int n = 0;
                for (int dj = -1; dj <= 1; dj++)
                {
                    for (int di = -1; di <= 1; di++)
                    {
                        int x = i + di, y = j + dj;
                        if (x < 0 || y < 0 || x >= MistMaskRes || y >= MistMaskRes) continue;
                        sum += raw[y * MistMaskRes + x]; n++;
                    }
                }
                float v = sum / n;
                pixels[j * MistMaskRes + i] = (byte)(v * 255f);
            }
        }
        using var img = Image.CreateFromData(MistMaskRes, MistMaskRes, false, Image.Format.L8, pixels);
        if (_mistMask == null) _mistMask = ImageTexture.CreateFromImage(img);
        else _mistMask.Update(img);

        _mistNoise ??= new NoiseTexture2D
        {
            Noise = new FastNoiseLite
            {
                NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin,
                Frequency = 0.02f,
                FractalOctaves = 3,
            },
            Seamless = true,
            Width = 256,
            Height = 256,
        };

        _mistLayer = new Node3D { Name = "MistStack" };
        AddChild(_mistLayer);

        ShaderMaterial MakeMat(string code)
        {
            if (!_mistShaders.TryGetValue(code, out Shader shader))
                _mistShaders[code] = shader = new Shader { Code = code };
            var mat = new ShaderMaterial { Shader = shader };
            mat.SetShaderParameter("hidden_mask", _mistMask);
            mat.SetShaderParameter("noise_tex", _mistNoise);
            mat.SetShaderParameter("mask_min", new Vector2(_fieldMin.X, _fieldMin.Y));
            mat.SetShaderParameter("mask_size", new Vector2(w, h));
            // Scrying-disc clip: BuildHeightmapSurface ran just before us and
            // stamped the projection's centre/radius. The mist stack must be
            // the same round island the land is (rim band matches its 7u fade).
            mat.SetShaderParameter("disc_center", new Vector2(_mapCenterX, _mapCenterZ));
            mat.SetShaderParameter("disc_radius", _mapDiscR);
            mat.SetShaderParameter("rim_fade", 6.0f);
            // Alpha reach past the disc edge: keep just inside the barrel's
            // inner wall (R + 0.55 at the top) so mist laps the vessel and
            // buries the land mesh's whole-quad clip staircase.
            mat.SetShaderParameter("rim_reach", 0.5f);
            _mistMats.Add(mat);
            return mat;
        }
        void AddPlane(string name, ShaderMaterial mat, float y, int subdiv)
        {
            _mistLayer.AddChild(new MeshInstance3D
            {
                Name = name,
                Mesh = new PlaneMesh
                {
                    Size = new Vector2(w, h),
                    SubdivideWidth = subdiv,
                    SubdivideDepth = subdiv,
                },
                MaterialOverride = mat,
                Position = new Vector3((_fieldMin.X + _fieldMax.X) * 0.5f, y,
                                       (_fieldMin.Y + _fieldMax.Y) * 0.5f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }

        // Deck: the displaced, near-opaque body of the mist.
        var deck = MakeMat(MistDeckShaderCode);
        deck.SetShaderParameter("amp", MistDeckAmp);
        AddPlane("MistDeck", deck, MistDeckHeight, MistDeckSubdiv);

        // Wisps: two translucent drift sheets. Same general WIND HEADING as the
        // deck (opposite directions read as churn, the "bubbling" complaint),
        // but different rates and a small angular spread, so the layers slide
        // over each other like cloud decks in shear (the parallax volume cue).
        var wispA = MakeMat(MistWispShaderCode);
        wispA.SetShaderParameter("scale", 0.20f);
        wispA.SetShaderParameter("speed", 0.045f);
        AddPlane("MistWispA", wispA, MistDeckHeight + MistDeckAmp * 0.75f, 0);

        var wispB = MakeMat(MistWispShaderCode);
        wispB.SetShaderParameter("scale", 0.30f);
        wispB.SetShaderParameter("speed", 0.06f);
        wispB.SetShaderParameter("wind", new Vector2(0.8f, 0.6f));   // ~20° off the deck's heading
        AddPlane("MistWispB", wispB, MistDeckHeight + MistDeckAmp * 1.15f, 0);

        ApplyMistStyle();
    }

    /// <summary>Tint + thickness of the mist per surround style, applied at build
    /// and again when B cycles the surround (the mist must read as part of each
    /// look, not pasted over it). Layer order in <see cref="_mistMats"/> is
    /// deck, wispA, wispB.</summary>
    private void ApplyMistStyle()
    {
        if (_mistMats.Count == 0) return;
        var (col, deckDen) = _surround switch
        {
            SurroundStyle.Haze => (new Color(0.93f, 0.92f, 0.88f), 0.93f),
            SurroundStyle.Desk => (new Color(0.85f, 0.79f, 0.68f), 0.92f),
            _ => (new Color(0.50f, 0.53f, 0.70f), 0.96f),   // Vignette chamber
        };
        for (int i = 0; i < _mistMats.Count; i++)
        {
            // Upper sheets run lighter and thinner than the deck.
            var layerCol = i == 0 ? col : col.Lightened(0.08f * i);
            float den = i == 0 ? deckDen : (i == 1 ? 0.40f : 0.28f);
            _mistMats[i].SetShaderParameter("mist_color", layerCol);
            _mistMats[i].SetShaderParameter("density", den);
        }
    }


    // ── Rivers & roads (edge masks) ──────────────────────────────────────────

    private static readonly Color ChannelColor = Hex3DPalette.RiverWater.Lightened(0.16f);
    private readonly HashSet<Vector2I> _crossingApproaches = new();
    private const float CrossingBend = 0.68f;
    private bool _showCrossingSamples;

    private static bool IsCrossing(WorldTile other, int reverse, bool road)
    {
        int bit = 1 << reverse;
        return !other.IsWater && (other.RiverEdges & bit) != 0 && ((other.RoadEdges & bit) != 0) == road;
    }

    private void BuildCrossing(Vector3 mid, Vector3 along, Vector3 across, bool bridge,
        List<(Transform3D, Color)> spans, List<(Transform3D, Color)> stones,
        List<(Transform3D, Color)> samples)
    {
        var basis = new Basis(along, Vector3.Up, across);
        Vector3 Ground(float distance, float lateral = 0f)
        {
            Vector3 point = mid + along * distance + across * lateral;
            point.Y = SampleFieldHeight(point.X, point.Z);
            return point;
        }

        if (_showCrossingSamples)
        {
            for (int i = -4; i <= 4; i++)
            {
                Vector3 point = Ground(i * 0.13f);
                samples.Add((new Transform3D(basis * Basis.FromScale(new Vector3(0.035f, 0.42f, 0.035f)),
                    point + Vector3.Up * 0.21f), i == 4 ? UITheme.Danger : UITheme.Gold));
            }
        }

        Color stone = Hex3DPalette.TerrainColor(TT.Mountain).Lightened(0.62f);
        if (!bridge)
        {
            // The shallow patch covers the dark banks. Stones sit above the water.
            stones.Add((new Transform3D(basis * Basis.FromScale(new Vector3(0.62f, 0.045f, 0.46f)),
                Ground(0) + Vector3.Up * 0.055f), ChannelColor.Lightened(0.08f)));
            for (int i = -2; i <= 2; i++)
            {
                Vector3 point = Ground(i * 0.145f, i % 2 == 0 ? 0.04f : -0.04f);
                stones.Add((new Transform3D(basis * Basis.FromScale(new Vector3(0.13f, 0.105f, 0.19f)),
                    point + Vector3.Up * 0.073f), stone));
            }
            return;
        }

        Color timber = Hex3DPalette.RoadStroke.Darkened(0.42f);
        Vector3 Deck(float t)
        {
            float arch = 0.16f * (1f - t * t);
            return Ground(t * 0.52f) + Vector3.Up * (0.065f + arch);
        }

        // Fit each course and its raised kerbs to the slope of the deck.
        for (int i = 0; i < 10; i++)
        {
            Vector3 start = Deck(i * 0.2f - 1f);
            Vector3 end = Deck((i + 1) * 0.2f - 1f);
            Vector3 tangent = (end - start).Normalized();
            var frame = new Basis(tangent, across.Cross(tangent), across);
            float length = start.DistanceTo(end);
            Vector3 center = (start + end) * 0.5f;
            var plank = new Vector3(length, 0.065f, 0.42f);
            spans.Add((new Transform3D(frame * Basis.FromScale(plank), center),
                Hex3DPalette.RoadStroke.Lightened(i % 2 == 0 ? 0.34f : 0.22f)));
            for (int side = -1; side <= 1; side += 2)
            {
                var curb = new Vector3(length + 0.006f, 0.11f, 0.055f);
                Vector3 pos = center + across * (side * 0.19f) + Vector3.Up * 0.05f;
                spans.Add((new Transform3D(frame * Basis.FromScale(curb), pos), timber));
                if (i == 0 || i == 9)
                {
                    var post = new Vector3(0.09f, 0.31f, 0.09f);
                    spans.Add((new Transform3D(basis * Basis.FromScale(post), pos + Vector3.Up * 0.04f), timber));
                }
            }
        }
    }

    /// <summary>Build half ribbons from mirrored edge masks. Only a revealed
    /// pair of land tiles can own a crossing.</summary>
    private void RebuildEdges()
    {
        Retire(_riverLayer);
        Retire(_roadLayer);
        (_riverLayer, _roadLayer) = BuildEdges();
    }

    private (MeshInstance3D river, MeshInstance3D road) BuildEdges()
    {
        var spans = new List<(Transform3D, Color)>();
        var stones = new List<(Transform3D, Color)>();
        var samples = new List<(Transform3D, Color)>();
        var pools = new List<(Transform3D, Color)>();
        _crossingApproaches.Clear();
        // Rivers and roads are ground-following ribbons: every vertex re-heighted
        // by SampleGround (the unified heightmap field), so strokes lie ON the
        // surface.
        var riverTiles = new List<(Vector3 center, List<Vector3> mids, System.Func<Vector3, float> ground)>();
        var roadTiles = new List<(Vector3 center, List<Vector3> mids, System.Func<Vector3, float> ground)>();

        foreach (var c in _windowTiles)
        {
            if (_fog.FogAt(c) != Fog.Revealed) continue;
            var tile = _world.GetTile(c.X, c.Y);
            if (tile.IsWater) continue;                          // no rivers/roads over open water
            if ((tile.RiverEdges | tile.RoadEdges) == 0) continue;

            Vector3 center = TileOrigin(c.X, c.Y);
            center.Y = TileHeight(c) + 0.03f;
            var cc = c;   // closure copy
            System.Func<Vector3, float> ground = p => SampleGround(cc, p);
            List<Vector3> riverMids = null;
            List<Vector3> roadMids = null;
            var (q, r) = HexCoord.OffsetToAxial(c.X, c.Y);
            for (int i = 0; i < 6; i++)
            {
                bool riv = (tile.RiverEdges & (1 << i)) != 0;
                bool road = (tile.RoadEdges & (1 << i)) != 0;
                if (!riv && !road) continue;

                var (dq, dr) = HexCoord.AxialDirections[i];
                var (nc, nr) = HexCoord.AxialToOffset(q + dq, r + dr);
                bool inBounds = _world.InBounds(nc, nr);
                Vector3 nbr = inBounds ? TileOrigin(nc, nr) : center + HexField3D.EdgeStep(i);
                // CONTINUITY: edge midpoint at the AVERAGE of the two rendered
                // heights (hidden neighbours count at the canvas slab, so a stroke
                // dives into the fog). With welded terrain the sampler overrides
                // these Y values anyway; they remain the non-welded fallback.
                float nbrH = inBounds ? RenderedTileHeight(new Vector2I(nc, nr)) : TileHeight(c);
                Vector3 edgeMid = new Vector3((center.X + nbr.X) * 0.5f,
                                              (TileHeight(c) + nbrH) * 0.5f + 0.03f,
                                              (center.Z + nbr.Z) * 0.5f);
                var neighbour = new Vector2I(nc, nr);
                if (riv && InWindow(neighbour) && _fog.FogAt(c) == Fog.Revealed
                    && _fog.FogAt(neighbour) == Fog.Revealed
                    && IsCrossing(_world.GetTile(nc, nr), (i + 3) % 6, road))
                {
                    // Both halves meet perpendicular to travel. Opposite travel
                    // directions put the two control points on opposite banks.
                    Vector3 along = (nbr - TileOrigin(c.X, c.Y)).Normalized();
                    Vector3 across = along.Cross(Vector3.Up);
                    Vector3 control = edgeMid + across * CrossingBend;
                    riverTiles.Add((control, new List<Vector3> { center, edgeMid }, ground));
                    _crossingApproaches.Add(c);
                    // Own the span by the lower world index, independent of the window.
                    if (c.Y < nr || (c.Y == nr && c.X < nc))
                    {
                        BuildCrossing(edgeMid, along, across, road, spans, stones, samples);
                    }
                    if (road)
                    {
                        // Stop the road under the first planks, leaving the channel clear.
                        edgeMid -= along * 0.45f;
                    }
                }
                else if (riv)
                {
                    (riverMids ??= new List<Vector3>()).Add(edgeMid);
                }
                if (road)
                    (roadMids ??= new List<Vector3>()).Add(edgeMid);
            }
            if (_crossingApproaches.Contains(c))
            {
                // Round off the ends and weld incoming bends at confluences.
                Vector3 pool = center;
                pool.Y = ground(pool) + 0.055f;
                pools.Add((new Transform3D(Basis.FromScale(new Vector3(0.34f, 0.026f, 0.34f)), pool),
                    ChannelColor.Darkened(0.18f)));
            }
            if (riverMids != null)
                riverTiles.Add((center, riverMids, ground));
            if (roadMids != null)
                roadTiles.Add((center, roadMids, ground));
        }

        var riverLayer = new MeshInstance3D
        {
            Name = "WinRivers",
            // Stage 2d: lift raised; covers inter-sample pokes on fan creases.
            Mesh = RiverMesh.Build(riverTiles, 0.37f, ChannelColor, Hex3DPalette.RiverBank,
                                   lift: 0.06f, meanderScale: 0.14f),
            // The ribbon carries pigment in vertex colours. The lake shader
            // interprets those channels as shore distance and depth.
            MaterialOverride = new StandardMaterial3D
            {
                VertexColorUseAsAlbedo = true,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            },
        };
        AddChild(riverLayer);
        var roadLayer = new MeshInstance3D
        {
            Name = "WinRoads",
            // Roads: narrow, barely-winding, matte earth. Same ground-following
            // builder so they hug the welded terrain exactly like the rivers.
            Mesh = RiverMesh.Build(roadTiles, 0.24f, Hex3DPalette.RoadStroke.Lightened(0.24f),
                                   Hex3DPalette.RoadStroke.Darkened(0.12f),
                                   lift: 0.055f, meanderScale: 0.18f),
            MaterialOverride = new StandardMaterial3D
            {
                VertexColorUseAsAlbedo = true,
                Roughness = 0.95f,
            },
        };
        AddChild(roadLayer);

        // Parent all edge batches to the river layer for the same refresh lifetime.
        void Batch(string name, List<(Transform3D, Color)> pieces, Mesh mesh, bool unshaded = false)
        {
            if (pieces.Count == 0) return;
            mesh.SurfaceSetMaterial(0, new StandardMaterial3D
            {
                VertexColorUseAsAlbedo = true,
                ShadingMode = unshaded ? BaseMaterial3D.ShadingModeEnum.Unshaded
                                       : BaseMaterial3D.ShadingModeEnum.PerPixel,
            });
            riverLayer.AddChild(HexField3D.DecoLayer(name, pieces, mesh, 0.6f));
        }

        Batch("RiverPools", pools, new CylinderMesh { RadialSegments = 12, Rings = 1, Height = 1f }, true);
        Batch("BridgeTimber", spans, new BoxMesh());
        Batch("FordStones", stones, new CylinderMesh { RadialSegments = 7, Rings = 1, Height = 1f });
        Batch("CrossingSamples", samples, new BoxMesh(), true);
        if (roadTiles.Count > 0)
        {
            roadLayer.AddChild(new MeshInstance3D
            {
                Name = "RoadShoulder",
                Mesh = RiverMesh.Build(roadTiles, 0.36f, Hex3DPalette.RoadStroke,
                    Hex3DPalette.RoadStroke.Darkened(0.36f), 0.033f, 0.18f),
                MaterialOverride = roadLayer.MaterialOverride,
            });
        }
        if (riverTiles.Count > 0)
        {
            riverLayer.AddChild(new MeshInstance3D
            {
                Name = "DampBanks",
                Mesh = RiverMesh.Build(riverTiles, 0.49f, Hex3DPalette.RiverBank,
                    Hex3DPalette.RoadStroke.Darkened(0.42f), 0.035f, 0.14f),
                MaterialOverride = roadLayer.MaterialOverride,
            });
        }
        return (riverLayer, roadLayer);
    }

    /// <summary>A tile's height as it actually RENDERS: hidden tiles sit at the
    /// canvas slab (FogSlabHeight), not TileHeight's internal void value. Used
    /// for edge-midpoint averaging so strokes meet what is really drawn.</summary>
    private float RenderedTileHeight(Vector2I c)
        => _fog.FogAt(c) == Fog.Hidden ? FogSlabHeight : TileHeight(c);

    // ── Baked undulation amplitude (world-space height roll) ────────────────
    // 0 (was 0.06): the fine world-locked height roll. Its normals, resolved by
    // the toon-banded directional light, paint a soft ~2-unit quilt across the
    // ground: the renderer-dependent "lines" (visible on Forward+/this GPU,
    // hidden on the laptop). Killed while we confirm the diagnosis; a smoother
    // reintroduction (shaded flat, or fewer harder bands) can follow.
    // Re-enabled at LOW amplitude (ground pass 3, 2026-08-27; was 0.06, then
    // 0 during the line-artifact hunt). The confirmed culprit was the brush
    // grain aliasing, not this: the rotated octaves + quintic fade below are
    // the undulation's own artifact fixes and are already in place. 0.025
    // restores a gentle roll to the plains without the old crease risk.
    private const float UndulationAmp = 0.04f;   // 0.025 → 0.04, relief pass 2026-08-27

    /// <summary>World XZ → offset tile coord, via fractional axial + cube
    /// rounding (inverse of <see cref="TileOrigin"/>: x = q·1.5, z = √3·(r + q/2)).</summary>
    private static (int col, int row) WorldToOffset(float wx, float wz)
    {
        float qf = wx / ColSpacing;
        float rf = wz / RowSpacing - qf * 0.5f;
        Vector2I at = HexCoord.Round(qf, rf);
        return HexCoord.AxialToOffset(at.X, at.Y);
    }

    /// <summary>The true rendered ground height at a world point inside (or just
    /// beside) a tile: welded fan interpolation + baked undulation. This is the
    /// single source of truth the stroke ribbons follow.</summary>
    private float SampleGround(Vector2I tile, Vector3 p)
    {
        // Unified-heightmap rewrite: the true surface is now the smooth field,
        // so rivers/roads/props read it directly (tile arg kept for signature).
        // Falls back to the flat rendered tile height before the field is built.
        if (_field.Count == 0)
            return RenderedTileHeight(tile) + Undulation(p.X, p.Z);
        return SampleFieldHeight(p.X, p.Z);
    }

    // Deterministic CPU value noise for the baked undulation (window-local; the
    // shader's top_undulation stays 0 here; geometry carries the roll).
    private static float UHash(int x, int z)
    {
        uint h = (uint)(x * 73856093) ^ (uint)(z * 19349663) ^ 0xA511E9B3u;
        h ^= h >> 13; h *= 2654435761u; h ^= h >> 16;
        return (h & 0xFFFFu) / 65535f;
    }

    private static float UNoise(float x, float z)
    {
        int xi = Mathf.FloorToInt(x), zi = Mathf.FloorToInt(z);
        float fx = x - xi, fz = z - zi;
        // Quintic fade (C2), not smoothstep (C1): smoothstep's curvature snaps
        // at every noise-cell boundary, the analytic-gradient normals inherit
        // the kink, and the lit ground shows a straight crease along every
        // lattice line. Quintic removes the second-derivative discontinuity.
        fx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
        fz = fz * fz * fz * (fz * (fz * 6f - 15f) + 10f);
        float a = UHash(xi, zi), b = UHash(xi + 1, zi);
        float c = UHash(xi, zi + 1), d = UHash(xi + 1, zi + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fz);
    }

    private static float Undulation(float wx, float wz)
    {
        // ROTATED octave domains. Value noise lives on an integer lattice; with
        // both octaves axis-aligned, their cell boundaries (2.0 and 0.83 world
        // units) stamp a RECTANGULAR, REGULARLY SPACED grid of shading creases
        // across the ground: the reported "straight lines on the tiles".
        // Rotating each octave (18° / 49°) off the world axes and off each
        // other breaks the aligned grid into unstructured rolling. Pure
        // function of world XZ as before, so welds, SampleGround, and the stroke
        // ribbons all stay consistent by construction.
        const float c1 = 0.9511f, s1 = 0.3090f;   // 18°
        const float c2 = 0.6561f, s2 = 0.7547f;   // 49°
        float x1 = (wx * c1 - wz * s1) * 0.5f, z1 = (wx * s1 + wz * c1) * 0.5f;
        float x2 = (wx * c2 - wz * s2) * 1.2f + 31.7f, z2 = (wx * s2 + wz * c2) * 1.2f;
        return ((UNoise(x1, z1) + UNoise(x2, z2) * 0.5f) - 0.75f) * UndulationAmp;
    }

    // ── Decorations (revealed land only) ─────────────────────────────────────

    // Keep two thresholds per band so a small wheel correction cannot flash foliage.
    private void UpdateDressingDistance(float distance)
    {
        bool near = distance < (_showDressing ? 23f : 21f);
        bool groves = distance < (_showGroveDetails ? 31f : 29f);
        if (near != _showDressing)
        {
            _showDressing = near;
            foreach (Node3D layer in _nearDressing) layer.Visible = near;
        }
        if (groves != _showGroveDetails)
        {
            _showGroveDetails = groves;
            foreach (Node3D layer in _groveDetails) layer.Visible = groves;
        }
    }

    // Stay inside the inscribed disc of the hex. Neighbours can then be
    // generated independently, including at either edge of a streamed window.
    private static bool ClearOfRoute(WorldTile tile, Vector3 offset, float radius)
    {
        for (int i = 0; i < 6; i++)
        {
            int bit = 1 << i;
            if (((tile.RiverEdges | tile.RoadEdges) & bit) == 0) continue;
            Vector3 edge = HexField3D.EdgeStep(i) * 0.5f;
            Vector3 nearest = edge * Mathf.Clamp(offset.Dot(edge) / edge.LengthSquared(), 0f, 1f);
            if (offset.DistanceTo(nearest) < radius + 0.22f) return false;
            if ((tile.RiverEdges & bit) == 0) continue;
            // Reserve the outside bend as well as the straight approach.
            Vector3 control = edge + edge.Normalized().Cross(Vector3.Up) * CrossingBend;
            for (int j = 1; j < 8; j++)
            {
                float u = j / 8f;
                Vector3 channel = control * (2f * u * (1f - u)) + edge * (u * u);
                if (offset.DistanceTo(channel) < radius + 0.27f) return false;
            }
        }
        return true;
    }

    private bool SeatProp(ref Vector3 point, float radius, float tolerance)
    {
        float low = SampleFieldHeight(point.X, point.Z);
        float high = low;
        for (int i = 0; i < 4; i++)
        {
            float x = point.X + (i % 2 == 0 ? radius : -radius);
            float z = point.Z + (i < 2 ? radius : -radius);
            float h = SampleFieldHeight(x, z);
            low = Mathf.Min(low, h);
            high = Mathf.Max(high, h);
        }
        point.Y = low - 0.015f;
        return high - low <= tolerance;
    }

    private void RebuildDecorations()
    {
        foreach (var d in _decor) Retire(d);
        _decor.Clear();
        _nearDressing.Clear();
        _groveDetails.Clear();
        var landmarks = new Dictionary<ExpeditionMiniatures.Region, List<(Transform3D, Color)>>();
        void Place(ExpeditionMiniatures.Region style, Basis facing, Vector3 pos)
        {
            if (!landmarks.TryGetValue(style, out var copies))
                landmarks.Add(style, copies = new List<(Transform3D, Color)>());
            copies.Add((new Transform3D(facing, pos), Colors.White));
        }

        var walls = new List<(Transform3D, Color)>();
        var roofs = new List<(Transform3D, Color)>();
        var trunks = new List<(Transform3D, Color)>();
        var outcrops = new List<(Transform3D, Color)>();
        var saplings = new List<(Transform3D, Color)>();
        var crops = new List<(Transform3D, Color)>();
        var broadleaf = new List<(Transform3D, Color)>();
        var conifers = new List<(Transform3D, Color)>();
        var peaks = new List<(Transform3D, Color)>();
        // Ground pass 2 (2026-08-27): silhouettes for the previously bare
        // terrains. The crafted-model read comes from tiny props catching the
        // raking light, not from surface texture.
        var tuftFlecks = new List<(Transform3D, Color)>();   // flower/fleck dabs
        var dunes = new List<(Transform3D, Color)>();
        var reeds = new List<(Transform3D, Color)>();
        var stones = new List<(Transform3D, Color)>();
        foreach (var c in _windowTiles)
        {
            if (_fog.FogAt(c) != Fog.Revealed) continue;
            var t = _world.GetTile(c.X, c.Y);
            if (t.IsWater) continue;
            var basePos = TileOrigin(c.X, c.Y);
            // Props stand on the smooth heightmap surface, not the flat tile height.
            float GroundAt(Vector3 p) => SampleGround(c, p);
            if (SeepTile?.Invoke(c) == true && t.RoadEdges == 0 && t.SettlementIndex < 0 && Hash(c, 220) % 3 == 0)
            {
                Vector3 stem = basePos + new Vector3(.44f, 0, -.27f);
                stem.Y = GroundAt(stem);
                for (int j = -1; j <= 1; j++)
                {
                    var fork = new Basis(Vector3.Back, j * .48f);
                    trunks.Add((new Transform3D(fork * Basis.FromScale(new Vector3(.032f, .24f, .032f)),
                        stem + fork.Y * .12f), UITheme.Violet.Darkened(.44f)));
                }
            }
            ExpeditionMiniatures.Region art = ArtFor(t);
            // Town houses occupy alternating lots around an open entrance.
            // City grounds already supply their own buildings.
            if (t.SettlementIndex >= 0 && t.SettlementIndex < _world.Settlements.Count)
            {
                WorldSettlement town = _world.Settlements[t.SettlementIndex];
                if (town.Tier != SettlementTier.Town || SiteHidden?.Invoke(c) == true) continue;
                int built = 0;
                int first = (int)(Hash(c, 301) % 12);
                for (int lot = 0; lot < 11 && built < 4; lot++)
                {
                    float angle = (first + lot) * Mathf.Pi / 6f;
                    var yaw = new Basis(Vector3.Up, angle);
                    Vector3 offset = yaw.X * 0.59f;
                    if (!ClearOfRoute(t, offset, 0.21f)) continue;
                    Vector3 pos = basePos + offset;
                    if (!SeatProp(ref pos, 0.13f, 0.12f)) continue;
                    bool tower = built == 0 && town.CenterX == c.X && town.CenterY == c.Y;
                    if (tower && art != null)
                    {
                        Place(art, yaw * Basis.FromScale(Vector3.One * .8f), pos);
                        built++;
                        lot++;
                        continue;
                    }
                    float height = tower ? 0.52f : 0.21f + 0.07f * H01(Hash(c, (uint)(303 + lot)));
                    var size = new Vector3(0.24f, height, 0.23f);
                    walls.Add((new Transform3D(yaw * Basis.FromScale(size), pos + Vector3.Up * height * 0.5f),
                        art?.Wall ?? Hex3DPalette.TerrainColor(TT.Ruins).Lightened(0.44f)));
                    float rise = tower ? 0.29f : (art?.Pitch ?? 0.16f);
                    var roof = new Vector3(0.43f, rise, 0.41f);
                    var ridge = new Basis(Vector3.Up, angle + Mathf.Pi / 4f);
                    roofs.Add((new Transform3D(ridge * Basis.FromScale(roof), pos + Vector3.Up * (height + rise * 0.5f)),
                        tower ? Hex3DPalette.RiverBank : Jitter(art?.Trim ?? new Color(0.62f, 0.28f, 0.16f), c, 0.18f)));
                    built++;
                    lot++; // Leave the next lot clear of the eaves.
                }
                continue;
            }
            if (t.PoiIndex >= 0 || _overlay.OverlayAt(c).Poi != OverworldHex.POIType.None) continue;

            // Stagger candidate lots in world space so sliding the window cannot move a landmark.
            if (art != null && (c.X + 2 * c.Y) % 5 == 0 && (c.Y + c.X) % 3 == 0
                && t.RiverEdges == 0 && t.SpringEdges == 0 && t.RoadEdges == 0
                && t.Terrain is not (TT.Mountain or TT.Volcanic)
                && !_crossingApproaches.Contains(c) && SeepTile?.Invoke(c) != true
                && (FieldMark?.Invoke(c) ?? 0) == 0)
            {
                var facing = new Basis(Vector3.Up, H01(Hash(c, 377)) * Mathf.Tau);
                Vector3 pos = basePos + facing.X * .51f;
                if (SeatProp(ref pos, .12f, .095f))
                {
                    Place(art, facing * Basis.FromScale(Vector3.One * .72f), pos);
                    continue;
                }
            }

            bool forest = t.Terrain == TT.Forest;
            bool bank = t.RiverEdges != 0 && t.Terrain is TT.Grassland or TT.Marsh or TT.Swamp;
            if (forest || bank)
            {
                // Opposing groups leave the centre open for travellers. The first
                // accepted crown survives at survey zoom even on a narrow bank.
                float bearing = H01(Hash(c, 7)) * Mathf.Tau;
                int planted = 0;
                for (int i = 0; i < 6 && planted < (forest ? 4 : 2); i++)
                {
                    float angle = bearing + i * Mathf.Pi / 3f;
                    var offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.57f;
                    float scale = 0.44f + H01(Hash(c, (uint)(53 + i))) * 0.12f;
                    if (!ClearOfRoute(t, offset, bank ? 0.20f : 0.29f)) continue;
                    Vector3 pos = basePos + offset;
                    if (!SeatProp(ref pos, 0.08f, 0.14f)) continue;
                    bool pine = forest && Hash(c, (uint)(71 + i)) % 10 < 3;
                    bool extra = planted >= 2;
                    float width = bank ? 0.36f : scale;
                    var yaw = new Basis(Vector3.Up, H01(Hash(c, (uint)(97 + i))) * Mathf.Tau);
                    var size = new Vector3(width, scale * 1.32f, width);
                    float lift = extra ? -0.06f : 0.09f;
                    if (WeatherAtTile?.Invoke(c) == WeatherType.Gale)
                    {
                        Vector2 wind = FrontWind(c, WeatherType.Gale);
                        yaw = new Basis(new Vector3(wind.Y, 0, -wind.X), .24f) * yaw;
                    }
                    var tree = new Transform3D(yaw * Basis.FromScale(size), pos + Vector3.Up * lift);
                    Color leaves = Hex3DPalette.TerrainColor(TT.Forest).Lerp(
                        Hex3DPalette.TerrainColor(TT.Tundra), 0.16f + 0.3f * H01(Hash(c, (uint)(321 + i))));
                    if (art != null) leaves = leaves.Lerp(art.Ground, .32f);
                    if (extra)
                        saplings.Add((tree, leaves));
                    else
                    {
                        trunks.Add((new Transform3D(Basis.FromScale(new Vector3(0.085f, 0.32f, 0.085f)),
                            pos + Vector3.Up * 0.15f), Hex3DPalette.RoadStroke.Darkened(0.53f)));
                        if (pine) conifers.Add((tree, leaves.Darkened(0.3f)));
                        else broadleaf.Add((tree, leaves));
                    }
                    planted++;
                }
                continue;
            }

            // Keep other scatter off junctions and channels, including the
            // road shoulders. Hills carry small, partly buried rock groups.
            if ((t.RoadEdges | t.RiverEdges) != 0) continue;
            if (t.Terrain == TT.Grassland && Hash(c, 351) % 3 != 0
                && HexField3D.AnyNeighbor(c.X, c.Y, (x, y) => _world.InBounds(x, y)
                    && _fog.FogAt(new Vector2I(x, y)) == Fog.Revealed
                    && _world.GetTile(x, y).SettlementIndex >= 0))
            {
                var rows = new Basis(Vector3.Up, Mathf.Pi / 6f);
                for (int row = 0; row < 4; row++)
                {
                    Vector3 pos = basePos + rows.X * 0.42f + rows.Z * (row - 1.5f) * 0.16f;
                    if (!SeatProp(ref pos, 0.2f, 0.065f)) continue;
                    Color tint = row == 0 ? Hex3DPalette.TerrainColor(TT.Forest)
                                          : Hex3DPalette.TerrainColor(TT.Desert);
                    var size = new Vector3(0.48f, row == 0 ? 0.14f : 0.085f, 0.12f);
                    crops.Add((new Transform3D(rows * Basis.FromScale(size), pos + Vector3.Up * size.Y * 0.5f),
                        Jitter(tint, c, 0.12f)));
                }
                continue;
            }
            if (t.Terrain == TT.Hills || (t.Terrain == TT.Grassland && Hash(c, 341) % 9 == 0))
            {
                float slopeX = GroundAt(basePos + Vector3.Right * 0.5f) - GroundAt(basePos - Vector3.Right * 0.5f);
                float slopeZ = GroundAt(basePos + Vector3.Back * 0.5f) - GroundAt(basePos - Vector3.Back * 0.5f);
                if (Mathf.Abs(slopeX) + Mathf.Abs(slopeZ) > 0.09f || Hash(c, 342) % 3 == 0)
                {
                    var slope = new Basis(Vector3.Up, Mathf.Atan2(-slopeZ, slopeX));
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 pos = basePos + slope.X * (0.43f + 0.07f * i) + slope.Z * (i - 1) * 0.15f;
                        if (!SeatProp(ref pos, 0.08f, 0.18f)) continue;
                        float height = (i == 1 ? 0.34f : 0.2f) * (0.8f + 0.4f * H01(Hash(c, (uint)(343 + i))));
                        var cut = slope * new Basis(Vector3.Forward, 0.14f * (i + 1));
                        var size = new Vector3(0.23f, height, 0.21f);
                        outcrops.Add((new Transform3D(cut * Basis.FromScale(size), pos + Vector3.Up * height * 0.35f),
                            Jitter(Hex3DPalette.TerrainColor(TT.Mountain).Lightened(0.22f), c, 0.2f)));
                    }
                    continue;
                }
            }
            if (t.Terrain == TT.Hills && Hash(c, 4) % 10 < 4)
            {
                // Shrub clumps on hills (window-only): breaks the big gold fields
                // at walking zoom. The atlas reads hills fine at survey distance.
                int n = 1 + (int)(Hash(c, 5) % 2);
                for (int i = 0; i < n; i++)
                {
                    float a = H01(Hash(c, (uint)(61 + i))) * Mathf.Tau;
                    float rad = 0.15f + H01(Hash(c, (uint)(67 + i))) * 0.45f;
                    float s = 0.24f + H01(Hash(c, (uint)(73 + i))) * 0.14f;
                    var pos = basePos + new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                    pos.Y = GroundAt(pos) - 0.02f;
                    var yaw = new Basis(Vector3.Up, H01(Hash(c, (uint)(79 + i))) * Mathf.Tau);
                    broadleaf.Add((new Transform3D(yaw * Basis.FromScale(new Vector3(s, s * 0.8f, s)), pos),
                                   Jitter(new Color(0.44f, 0.45f, 0.24f), c, 0.14f)));
                }
            }
            else if ((t.Terrain == TT.Mountain || t.Terrain == TT.Volcanic) && Hash(c, 2) % 10 < 5)
            {
                float s = 0.7f + H01(Hash(c, 11)) * 0.6f;
                peaks.Add((new Transform3D(Basis.FromScale(new Vector3(s, s, s)),
                          basePos + new Vector3(0f, GroundAt(basePos) + 0.9f * s * 0.5f - 0.04f, 0f)),
                          t.Terrain == TT.Volcanic ? new Color(0.30f, 0.22f, 0.20f) : new Color(0.55f, 0.52f, 0.48f)));
            }
            else if (t.Terrain == TT.Snow && Hash(c, 3) % 10 < 5)
            {
                float s = 0.6f + H01(Hash(c, 13)) * 0.5f;
                peaks.Add((new Transform3D(Basis.FromScale(new Vector3(s, s, s)),
                          basePos + new Vector3(0f, GroundAt(basePos) + 0.9f * s * 0.5f - 0.04f, 0f)),
                          new Color(0.92f, 0.94f, 0.97f)));
            }
            else if (t.Terrain == TT.Grassland)
            {
                // Meadow: small canopy-blob tufts, plus occasional bright
                // flecks (flower dabs) so the big green fields carry life.
                if (Hash(c, 101) % 10 < 4)
                {
                    int n = 1 + (int)(Hash(c, 103) % 2);
                    for (int i = 0; i < n; i++)
                    {
                        float a = H01(Hash(c, (uint)(107 + i))) * Mathf.Tau;
                        float rad = 0.1f + H01(Hash(c, (uint)(109 + i))) * 0.5f;
                        float s = 0.12f + H01(Hash(c, (uint)(113 + i))) * 0.10f;
                        var pos = basePos + new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                        pos.Y = GroundAt(pos) - 0.015f;
                        var yaw = new Basis(Vector3.Up, H01(Hash(c, (uint)(127 + i))) * Mathf.Tau);
                        broadleaf.Add((new Transform3D(yaw * Basis.FromScale(new Vector3(s, s * 0.7f, s)), pos),
                                       Jitter(new Color(0.30f, 0.42f, 0.20f), c, 0.15f)));
                    }
                }
                if (Hash(c, 131) % 10 < 2)
                {
                    int n = 2 + (int)(Hash(c, 137) % 2);
                    for (int i = 0; i < n; i++)
                    {
                        float a = H01(Hash(c, (uint)(139 + i))) * Mathf.Tau;
                        float rad = H01(Hash(c, (uint)(149 + i))) * 0.6f;
                        var pos = basePos + new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                        pos.Y = GroundAt(pos) + 0.02f;
                        Color fc = (Hash(c, (uint)(151 + i)) % 3) switch
                        {
                            0 => new Color(0.85f, 0.55f, 0.60f),
                            1 => new Color(0.92f, 0.90f, 0.80f),
                            _ => new Color(0.90f, 0.75f, 0.40f),
                        };
                        tuftFlecks.Add((new Transform3D(Basis.Identity, pos), fc));
                    }
                }
            }
            else if (t.Terrain == TT.Desert && Hash(c, 157) % 10 < 5)
            {
                // Dune ridges: long flattened mounds, random yaw, a shade off
                // the ground tone so the raking light draws the crescents.
                int n = 1 + (int)(Hash(c, 163) % 2);
                for (int i = 0; i < n; i++)
                {
                    float a = H01(Hash(c, (uint)(167 + i))) * Mathf.Tau;
                    float rad = H01(Hash(c, (uint)(173 + i))) * 0.45f;
                    float s = 0.7f + H01(Hash(c, (uint)(179 + i))) * 0.6f;
                    var pos = basePos + new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                    pos.Y = GroundAt(pos) - 0.02f;
                    var yaw = new Basis(Vector3.Up, H01(Hash(c, (uint)(181 + i))) * Mathf.Tau);
                    dunes.Add((new Transform3D(yaw * Basis.FromScale(new Vector3(s, s * 0.16f, s * 0.42f)), pos),
                               Jitter(new Color(0.80f, 0.70f, 0.50f), c, 0.08f)));
                }
            }
            else if ((t.Terrain == TT.Swamp || t.Terrain == TT.Marsh)
                     && !_crossingApproaches.Contains(c) && Hash(c, 191) % 10 < 6)
            {
                // Reed clusters: thin dark cones leaning slightly, wetland tone.
                int n = 2 + (int)(Hash(c, 193) % 3);
                for (int i = 0; i < n; i++)
                {
                    float a = H01(Hash(c, (uint)(197 + i))) * Mathf.Tau;
                    float rad = 0.1f + H01(Hash(c, (uint)(199 + i))) * 0.5f;
                    float s = 0.7f + H01(Hash(c, (uint)(211 + i))) * 0.6f;
                    var pos = basePos + new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                    pos.Y = GroundAt(pos) + 0.4f * s * 0.5f - 0.02f;
                    var lean = new Basis(Vector3.Up, H01(Hash(c, (uint)(223 + i))) * Mathf.Tau)
                             * new Basis(Vector3.Right, (H01(Hash(c, (uint)(227 + i))) - 0.5f) * 0.3f);
                    reeds.Add((new Transform3D(lean * Basis.FromScale(new Vector3(s, s, s)), pos),
                               Jitter(new Color(0.22f, 0.30f, 0.18f), c, 0.12f)));
                }
            }
            else if (t.Terrain == TT.Ruins && Hash(c, 229) % 10 < 6)
            {
                // Broken masonry: tilted grey blocks, the "something stood
                // here" cue the flat splat never gave.
                int n = 2 + (int)(Hash(c, 233) % 2);
                for (int i = 0; i < n; i++)
                {
                    float a = H01(Hash(c, (uint)(239 + i))) * Mathf.Tau;
                    float rad = 0.08f + H01(Hash(c, (uint)(241 + i))) * 0.45f;
                    float s = 0.7f + H01(Hash(c, (uint)(251 + i))) * 0.7f;
                    var pos = basePos + new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                    pos.Y = GroundAt(pos) + 0.09f * s;
                    var tilt = new Basis(Vector3.Up, H01(Hash(c, (uint)(257 + i))) * Mathf.Tau)
                             * new Basis(Vector3.Forward, (H01(Hash(c, (uint)(263 + i))) - 0.5f) * 0.35f);
                    stones.Add((new Transform3D(tilt * Basis.FromScale(new Vector3(s, s, s)), pos),
                                Jitter(new Color(0.52f, 0.50f, 0.47f), c, 0.10f)));
                }
            }
        }
        foreach (var entry in landmarks)
            _decor.Add(MakeDecoLayer("Region_" + entry.Key.Id, entry.Value,
                ExpeditionMiniatures.Landmark(entry.Key), .95f));
        _decor.Add(MakeDecoLayer("WinBroadleaf", broadleaf, PainterlyProps.BroadleafCanopy(), 1.3f));
        _decor.Add(MakeDecoLayer("WinConifers", conifers, PainterlyProps.ConiferCanopy(), 1.4f));
        _decor.Add(MakeDecoLayer("WinPeaks", peaks, PainterlyProps.PeakCone(0.34f, 0.9f), 1.6f));
        // Primitive prop meshes need the shared gouache material explicitly,
        // or MultiMesh instance colours are ignored and everything is white.
        var propMat = PainterlyProps.SharedPropMaterial();
        var box = new BoxMesh { Material = propMat };
        _groveDetails.Add(MakeDecoLayer("WinCrops", crops, box, 0.4f));
        _decor.Add(MakeDecoLayer("WinHouses", walls, box, 0.65f));
        _decor.Add(MakeDecoLayer("WinRoofs", roofs, new CylinderMesh
        {
            TopRadius = 0f, BottomRadius = 0.5f, Height = 1f, RadialSegments = 4, Rings = 0, Material = propMat,
        }, 0.5f));
        _decor.Add(MakeDecoLayer("WinTrunks", trunks, box, 0.4f));
        _decor.Add(MakeDecoLayer("WinOutcrops", outcrops, new CylinderMesh
        {
            TopRadius = 0.34f, BottomRadius = 0.55f, Height = 1f, RadialSegments = 5, Rings = 0, Material = propMat,
        }, 0.55f));
        _groveDetails.Add(MakeDecoLayer("WinSaplings", saplings, PainterlyProps.BroadleafCanopy(), 1f));
        _nearDressing.Add(MakeDecoLayer("WinFlecks", tuftFlecks,
            new SphereMesh { Radius = 0.05f, Height = 0.07f, RadialSegments = 6, Rings = 3, Material = propMat }, 0.2f));
        _decor.Add(MakeDecoLayer("WinDunes", dunes,
            new SphereMesh { Radius = 0.5f, Height = 0.5f, RadialSegments = 10, Rings = 5, Material = propMat }, 1.2f));
        // NOT PainterlyProps.PeakCone: that factory caches its FIRST call's
        // dimensions, so asking it for a thin reed
        // cone would silently return the mountain spire. Fresh mesh instead.
        _nearDressing.Add(MakeDecoLayer("WinReeds", reeds,
            new CylinderMesh { TopRadius = 0f, BottomRadius = 0.05f, Height = 0.4f,
                               RadialSegments = 5, Rings = 0, Material = propMat }, 0.8f));
        _nearDressing.Add(MakeDecoLayer("WinStones", stones,
            new BoxMesh { Size = new Vector3(0.16f, 0.20f, 0.13f), Material = propMat }, 0.5f));
        _decor.AddRange(_nearDressing);
        _decor.AddRange(_groveDetails);
        foreach (Node3D layer in _nearDressing) layer.Visible = _showDressing;
        foreach (Node3D layer in _groveDetails) layer.Visible = _showGroveDetails;
    }

    private MultiMeshInstance3D MakeDecoLayer(string name, List<(Transform3D, Color)> items, Mesh mesh, float meshExtent)
    {
        var node = HexField3D.DecoLayer(name, items, mesh, meshExtent);
        AddChild(node);
        return node;
    }

    // ── POI markers (revealed, unconsumed) ───────────────────────────────────

    private void RebuildMarkers()
    {
        foreach (var m in _markers) Retire(m);
        _markers.Clear();
        _siteDetails.Clear();
        _magicDetails.Clear();
        _siteNames.Clear();
        _inspection.Clear();
        foreach (var c in _windowTiles)
        {
            if (_fog.FogAt(c) != Fog.Revealed) continue;   // silhouette hides contents (G2)
            var ov = _overlay.OverlayAt(c);
            int fieldMark = FieldMark != null ? FieldMark(c) : 0;
            if (fieldMark != 0)
            {
                AddFieldMark(c, fieldMark);
            }
            if (ov.Poi == OverworldHex.POIType.None || ov.Consumed) continue;
            bool hidden = SiteHidden?.Invoke(c) == true;
            Site kind = hidden ? Site.None : ov.Poi;
            Vector3 pos = TileOrigin(c.X, c.Y);
            bool occupied = c == _party;
            if (occupied) pos += new Vector3(-0.53f, 0f, -0.36f);
            pos.Y = SampleGround(c, pos) + 0.025f;
            WorldTile tile = _world.GetTile(c.X, c.Y);
            bool hasTown = kind == Site.Settlement && tile.SettlementIndex >= 0
                && tile.SettlementIndex < _world.Settlements.Count
                && (CityVisible(tile.SettlementIndex)
                    || _world.Settlements[tile.SettlementIndex].Tier == SettlementTier.Town);
            if (!hasTown)
            {
                _markers.Add(AddChildReturn(new MeshInstance3D
                {
                    Name = hidden ? "ClosedSeal" : $"Site{kind}",
                    Mesh = ExpeditionMiniatures.SiteMesh(kind, PoiColor(kind)),
                    Position = pos,
                    Scale = Vector3.One * (occupied ? 0.63f : 1f),
                }));
            }

            bool tracked = ov.Objective || kind == Site.Objective || (!hidden && LureIsProject?.Invoke(c) == true);
            if (tracked)
                AddLeadRingMesh(pos + Vector3.Up * 0.05f, 0.50f, 0.58f, UITheme.POIObjective);

            string name = hidden ? "Unknown site" : LureLabel?.Invoke(c) ?? kind.ToString();
            if (!hidden && kind == Site.Narrative && !tracked) name = "Story";
            if (fieldMark == 1) name = kind == Site.Combat ? "Guard" : $"Guard\n{name}";
            if (!hidden && ov.Objective) name = $"Objective\n{name}";
            _siteNames[c] = name;
            InspectionLabel(c).Text = name;
        }

        Stage("sites");
        // Knowledge ladder L4b1 (D220): the rumors' rings.
        AddLeadRings();
        AddSpellMarks();
    }

    /// <summary>A tinted disc on each tile a spell or a deal marked, with its word over it. All
    /// join <see cref="_markers"/>, so the next rebuild frees them.</summary>
    private void AddSpellMarks()
    {
        var marks = _spells;
        if (marks == null || marks.Count == 0)
        {
            return;
        }
        var loaded = new HashSet<Vector2I>(_windowTiles);
        foreach (var (tile, tint, label) in marks)
        {
            if (!loaded.Contains(tile))
            {
                continue;
            }
            var pos = TileOrigin(tile.X, tile.Y);
            pos.Y = RenderedTileHeight(tile) + 0.08f;
            _markers.Add(AddChildReturn(new MeshInstance3D
            {
                Mesh = new CylinderMesh
                {
                    TopRadius = HexR * .28f, BottomRadius = HexR * .28f, Height = .025f,
                    RadialSegments = 4, Rings = 0,
                },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = tint with { A = .8f },
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    NoDepthTest = true,
                },
                Position = pos,
                RotationDegrees = new Vector3(0f, 30f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            }));
            if (string.IsNullOrEmpty(label))
            {
                continue;
            }
            var text = new Label3D
            {
                Text = label,
                Position = pos + new Vector3(0f, 1.2f, 0f),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                RenderPriority = 4,
                OutlineRenderPriority = 3,
                FontSize = 26,
                PixelSize = 0.010f,
                Modulate = tint,
                OutlineSize = 10,
                OutlineModulate = UITheme.RoadChoiceOutline,
            };
            AddChild(text);
            _markers.Add(text);
            _magicDetails.Add((text, tile));
        }
    }

    /// <summary>Width of a rumor's ring band in the field, in world units.</summary>
    private const float LeadRingBand = 0.18f;

    /// <summary>Knowledge ladder L4b1 (D220): every standing rumor whose center is in this
    /// window draws as a faint ring of its radius, flattened and drawn through the terrain in
    /// the beacon tint, with a mark at its center, where a party stops to search it, and the
    /// rumor's words over the mark. All of it joins <see cref="_markers"/>, so the next
    /// rebuild frees it.</summary>
    private void AddLeadRings()
    {
        var rings = _rings;
        if (rings == null || rings.Count == 0)
        {
            return;
        }
        var loaded = new HashSet<Vector2I>(_windowTiles);
        Color tint = UITheme.BeaconMark;
        foreach (var (center, radius, label) in rings)
        {
            if (!loaded.Contains(center))
            {
                continue;
            }
            var pos = TileOrigin(center.X, center.Y);
            pos.Y = TileHeight(center) + 0.25f;
            float outer = (Mathf.Max(1, radius) + 0.5f) * RowSpacing;
            AddLeadRingMesh(pos, outer - LeadRingBand, outer, tint with { A = 0.45f });
            _magicDetails.Add((_markers[^1], center));
            AddLeadRingMesh(pos, HexR * 0.22f, HexR * 0.34f, new Color(tint, 0.85f));
            if (string.IsNullOrEmpty(label))
            {
                continue;
            }
            var text = new Label3D
            {
                Text = label,
                Position = pos + new Vector3(0f, 1.2f, 0f),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                RenderPriority = 4,
                OutlineRenderPriority = 3,
                FontSize = 26,
                PixelSize = 0.010f,
                Modulate = tint,
                OutlineSize = 10,
                OutlineModulate = UITheme.RoadChoiceOutline,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Width = 520f,
            };
            AddChild(text);
            text.Text = $"{label}\nSearch within {radius} tiles";
            _markers.Add(text);
            _magicDetails.Add((text, center));
        }
    }

    /// <summary>One flattened ring for <see cref="AddLeadRings"/>: translucent, unshaded and
    /// drawn through the terrain.</summary>
    private void AddLeadRingMesh(Vector3 pos, float inner, float outer, Color color)
    {
        var ring = HexField3D.LeadRing(pos, inner, outer, color);
        AddChild(ring);
        _markers.Add(ring);
    }

    /// <summary>Keep the guard barricade separate from its underlying site.
    /// Held ground and the province boundary use their existing ground marks.</summary>
    private void AddFieldMark(Vector2I c, int mark)
    {
        Vector3 ground = TileOrigin(c.X, c.Y);
        ground.Y = SampleGround(c, ground) + 0.06f;
        if (mark == 1)
        {
            _markers.Add(AddChildReturn(new MeshInstance3D
            {
                Mesh = ExpeditionMiniatures.Barricade(),
                Position = ground + Vector3.Back * 0.47f,
            }));
            Vector3 feet = ground + new Vector3(.43f, 0, .32f);
            feet.Y = SampleGround(c, feet);
            _markers.Add(AddChildReturn(Prism(UITheme.WorldDeep, .085f, .15f, .39f,
                feet + Vector3.Up * .195f)));
            _markers.Add(AddChildReturn(Prism(UITheme.TextSecondary, .072f, .093f, .14f,
                feet + Vector3.Up * .45f)));
            _markers.Add(AddChildReturn(Prism(UITheme.Gold, .015f, .023f, .81f,
                feet + new Vector3(.17f, .405f, 0))));
        }
        if (mark == 3) return;
        const float radius = 0.6f;
        _markers.Add(AddChildReturn(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = 0.03f, RadialSegments = 12, Rings = 1 },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = UITheme.Danger with { A = 0.13f },
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                NoDepthTest = true,
            },
            Position = ground,
        }));
    }

    // One stack per tile keeps a site, travelling actors and their orders legible together.
    private Label3D InspectionLabel(Vector2I tile)
    {
        if (_inspection.TryGetValue(tile, out Label3D existing)) return existing;
        Vector3 pos = TileOrigin(tile.X, tile.Y);
        pos.Y = SampleGround(tile, pos) + (tile == _party ? 1.70f : 1.15f);
        var label = new Label3D
        {
            Position = pos,
            VerticalAlignment = tile == _party ? VerticalAlignment.Center : VerticalAlignment.Bottom,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            RenderPriority = 4,
            OutlineRenderPriority = 3,
            FontSize = 22,
            PixelSize = 0.010f,
            Modulate = UITheme.TextPrimary,
            OutlineSize = 10,
            OutlineModulate = UITheme.RoadChoiceOutline,
            Visible = false,
        };
        AddChild(label);
        _markers.Add(label);
        _siteDetails.Add((label, tile));
        _inspection.Add(tile, label);
        return label;
    }

    // ── Party pawn ────────────────────────────────────────────────────────────

    private void PlacePartyAtRest()
    {
        Vector3 p = TileOrigin(_party.X, _party.Y);
        p.Y = SampleGround(_party, p);
        _pawn.Position = p;
        _dust.Visible = _ripple.Visible = false;
        PoseParty(0f, 0f);
    }

    public void BeginPartyStep(Vector2I start, bool departure, bool landing)
    {
        LeashCameraToParty();
        _edgeStart = start;
        _departure = departure;
        _landing = landing;
        Vector3 direction = TileOrigin(_party.X, _party.Y) - TileOrigin(start.X, start.Y);
        _turnFrom = _pawn.Rotation.Y;
        _turnTo = Mathf.Atan2(-direction.X, -direction.Z);
        Vector2I from = LocalOfTile(start), to = LocalOfTile(_party);
        var tile = _world.GetTile(start.X, start.Y);
        _onRoad = OverworldMovementCost.EdgeHasRoad(tile, from, to);
        _onFord = OverworldMovementCost.EdgeHasUnbridgedRiver(tile, from, to);
        _onBridge = (tile.BridgeEdges & (1 << OverworldMovementCost.EdgeDirection(from, to))) != 0;
        PlayFieldStep();
        AdvanceParty(0f);
    }

    // The token pushes distance travelled, including its final sample before PartyArrived.
    public void AdvanceParty(float progress)
    {
        if (_edgeStart is not Vector2I start) return;
        _progress = progress;
        float t = progress;
        if (_departure) t -= progress * (1 - progress) * (1 - progress);
        if (_landing) t += progress * progress * (1 - progress);
        Vector3 a = TileOrigin(start.X, start.Y), b = TileOrigin(_party.X, _party.Y);
        Vector3 p = a.Lerp(b, t);
        float distance = (t - 0.5f) * a.DistanceTo(b);
        p.Y = FootHeight(p, distance);
        _pawn.Position = p;
        _pawn.Rotation = Vector3.Up * Mathf.LerpAngle(_turnFrom, _turnTo, Mathf.SmoothStep(0, 0.38f, progress));
        float squeeze = _onBridge || _onFord ? 1f - Mathf.SmoothStep(0.47f, 0.86f, Mathf.Abs(distance)) : 0f;
        PoseParty(progress, squeeze);
        _dust.Visible = !QuietEffects && _onRoad && !_onBridge && t > 0.1f && t < 0.9f;
        _dust.Scale = Vector3.One * (0.1f + 0.9f * Mathf.Sin(Mathf.Pi * t));
        _ripple.Visible = !QuietEffects && _onFord && Mathf.Abs(distance) < 0.3f;
        _ripple.Scale = Vector3.One * (0.25f + t);
        if (progress >= 1f)
        {
            _edgeStart = null;
            if (_landing) PlayArrival();
            PlacePartyAtRest();
        }
    }

    private float FootHeight(Vector3 point, float distance)
    {
        float ground = SampleGround(_party, point);
        float d = Mathf.Abs(distance);
        if (_onBridge)
        {
            float arch = 0.16f * Mathf.Max(0, 1 - Mathf.Pow(d / 0.52f, 2));
            return ground + arch + 0.098f * (1 - Mathf.SmoothStep(0.52f, 0.66f, d));
        }
        return _onFord ? ground + 0.126f * (1 - Mathf.SmoothStep(0.35f, 0.47f, d)) : ground;
    }

    private void PoseParty(float progress, float squeeze)
    {
        float scale = _pawn.Scale.X;
        Basis facing = Basis.FromEuler(_pawn.Rotation);
        Vector3 mid = _edgeStart is Vector2I start
            ? TileOrigin(start.X, start.Y).Lerp(TileOrigin(_party.X, _party.Y), 0.5f) : Vector3.Zero;
        Vector3 axis = new Vector3(-Mathf.Sin(_turnTo), 0, -Mathf.Cos(_turnTo));
        foreach (var (part, rest, walker) in _walkers)
        {
            float beat = Mathf.Sin(progress * Mathf.Tau * 2f) * (walker == 0 ? -1 : 1);
            float x = walker == 0 ? -0.15f : walker == 2 ? 0.17f : 0.02f;
            float z = walker == 0 ? 0.08f : walker == 2 ? 0.06f : -0.10f;
            Vector3 offset = new Vector3(-x * squeeze * 0.88f, 0,
                (walker == 0 ? 0.14f : walker == 2 ? -0.06f : -0.12f) * squeeze + beat * 0.016f);
            Vector3 foot = _pawn.Position + facing * ((new Vector3(x, 0, z) + offset) * scale);
            float height = _edgeStart.HasValue ? FootHeight(foot, (foot - mid).Dot(axis)) : SampleGround(_party, foot);
            offset.Y = (height - _pawn.Position.Y) / scale + Mathf.Abs(beat) * (rest.Y > 0.3f ? 0.03f : 0.018f);
            part.Position = rest + offset;
        }
    }

    private void BuildPawn(bool animate = false)
    {
        // Refresh path (animate): the pawn already exists, so glide it to the new
        // party tile instead of freeing and re-spawning it, so a host-driven run
        // reads as a walk, not a blink.
        if (animate && _pawn != null)
        {
            if (FieldParty)
            {
                if (_edgeStart.HasValue) AdvanceParty(_progress);
                else PlacePartyAtRest();
                return;
            }
            var target = TileOrigin(_party.X, _party.Y);
            target.Y = TileHeight(_party);
            if (_walkGoal == target) return;
            _walkGoal = target;
            _walk?.Kill();
            _walk = CreateTween();
            float travel = PawnHopSeconds;
            if (!FieldParty)
            {
                float shift = PawnHopSeconds * 0.2f;
                travel -= shift;
                float lean = target.X < _pawn.Position.X ? 0.09f : -0.09f;
                _walk.TweenProperty(_pawn, "rotation:z", lean, shift);
                _walk.TweenProperty(_pawn, "rotation:z", 0f, travel);
                _walk.Parallel();
            }
            _walk.TweenProperty(_pawn, "position", target, travel)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            return;
        }
        _walk?.Kill();
        _walkGoal = null;
        _edgeStart = null;
        Retire(_pawn);
        _pawn = FieldParty ? BuildFieldPartyToken() : BuildCastleToken();
        var p = TileOrigin(_party.X, _party.Y); p.Y = TileHeight(_party);
        _pawn.Position = p;
        AddChild(_pawn);
        if (FieldParty) PlacePartyAtRest();
    }

    /// <summary>The walking castle as it reads on the overworld: a body, not a
    /// pawn. Built from the SAME vocabulary the combat scene's castle uses
    /// (six-sided prisms rotated 30 degrees, hull over legs under stacks, the
    /// iron tints from SpawnCastleBodyStamp) so the fortress the player drives
    /// is recognisably the fortress they defend. Procedural on purpose: the
    /// combat castle is placeholder geometry too, and both can be swapped for a
    /// sculpted mesh together rather than drifting apart in the meantime.
    ///
    /// <para>The school tints the Heart and the lantern, which is the one place
    /// a Cinderhold reads differently from an Ossuary Ambulant at a glance.
    /// CastleTypeDef already names the chassis per school; this gives it a
    /// colour.</para></summary>
    private Node3D BuildCastleToken()
    {
        var root = new Node3D { Name = "CastlePawn" };

        // The combat castle's palette, so the two read as one object.
        var hullTint = new Color(0.33f, 0.30f, 0.28f);
        var legTint = new Color(0.24f, 0.22f, 0.21f);
        var stackTint = new Color(0.20f, 0.19f, 0.19f);
        Color accent = SchoolColors.GetBorderColor(PlayerSession.SelectedSchool);

        // Legs: narrow columns the hull rides on. Two is enough at this scale;
        // more just reads as noise on a one-tile token.
        root.AddChild(Prism(legTint, 0.09f, 0.13f, 0.30f, new Vector3(-0.17f, 0.15f, 0.06f)));
        root.AddChild(Prism(legTint, 0.09f, 0.13f, 0.30f, new Vector3(0.17f, 0.15f, -0.06f)));

        // Hull: wide and tapered, the mass that says fortress rather than figure.
        root.AddChild(Prism(hullTint, 0.34f, 0.40f, 0.30f, new Vector3(0f, 0.45f, 0f)));

        // Keep: the upper block, narrower again.
        root.AddChild(Prism(hullTint * 1.08f, 0.17f, 0.25f, 0.24f, new Vector3(0f, 0.72f, 0f)));

        // Stacks: thin, tall, off-centre so the silhouette is not symmetrical.
        root.AddChild(Prism(stackTint, 0.05f, 0.07f, 0.22f, new Vector3(-0.10f, 0.95f, 0.05f)));
        root.AddChild(Prism(stackTint, 0.04f, 0.06f, 0.16f, new Vector3(0.09f, 0.92f, -0.04f)));

        // The Heart, banked in the hull: the one warm thing on a cold body.
        var heart = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.08f, Height = 0.16f, RadialSegments = 8, Rings = 5 },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = accent,
                EmissionEnabled = true,
                Emission = accent,
                EmissionEnergyMultiplier = 1.6f,
            },
            Position = new Vector3(0f, 0.50f, 0.30f),
        };
        root.AddChild(heart);

        // The lantern. Only the castle carries light: a field party is a handful
        // of people on foot, and two of these would both look wrong and cost
        // twice as much to render.
        root.AddChild(new OmniLight3D
        {
            LightColor = accent.Lerp(Colors.White, 0.35f),
            LightEnergy = 1.2f,
            OmniRange = 7f,
            Position = new Vector3(0f, 1.05f, 0f),
        });

        return root;
    }

    /// <summary>Expedition v2: true when this window is showing a FIELD PARTY
    /// rather than the fortress. Set by the host before the first build.</summary>
    public bool FieldParty = false;

    /// <summary>Three walkers, packs and a folded Academy standard.</summary>
    private Node3D BuildFieldPartyToken()
    {
        var root = new Node3D { Name = "FieldPartyPawn", Scale = Vector3.One * 1.52f };
        root.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.38f, OuterRadius = 0.424f, Rings = 40, RingSegments = 6 },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = UITheme.Gold,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                NoDepthTest = true,
            },
            Position = Vector3.Up * 0.055f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        var cloakTint = new Color(0.30f, 0.26f, 0.32f);
        var packTint = new Color(0.34f, 0.28f, 0.20f);
        Color accent = SchoolColors.GetBorderColor(PlayerSession.SelectedSchool);

        // Three figures, staggered so the group has a front and a back rather
        // than reading as a single blob from above.
        root.AddChild(Prism(cloakTint, 0.07f, 0.11f, 0.34f, new Vector3(-0.15f, 0.17f, 0.08f)));
        root.AddChild(Prism(cloakTint * 1.12f, 0.07f, 0.11f, 0.38f, new Vector3(0.02f, 0.19f, -0.10f)));
        root.AddChild(Prism(cloakTint * 0.92f, 0.06f, 0.10f, 0.30f, new Vector3(0.17f, 0.15f, 0.06f)));

        // Packs: the load is what makes them a party and not three wanderers.
        root.AddChild(Prism(packTint, 0.06f, 0.07f, 0.09f, new Vector3(-0.15f, 0.38f, 0.08f)));
        root.AddChild(Prism(packTint, 0.06f, 0.07f, 0.09f, new Vector3(0.17f, 0.34f, 0.06f)));

        root.AddChild(new MeshInstance3D { Mesh = ExpeditionMiniatures.Standard(accent) });
        _walkers.Clear();
        int[] walkers = { 0, 1, 2, 0, 2, 1 };
        for (int i = 0; i < walkers.Length; i++)
        {
            var part = root.GetChild<Node3D>(i + 1);
            _walkers.Add((part, part.Position, walkers[i]));
        }
        _dust = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.075f, Height = 0.085f, RadialSegments = 8, Rings = 4 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = Hex3DPalette.RoadStroke.Lightened(0.3f) },
            Position = new Vector3(0, 0.04f, 0.24f),
        };
        _ripple = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.12f, OuterRadius = 0.135f, Rings = 20, RingSegments = 4 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = ChannelColor.Lightened(0.55f) },
            Position = new Vector3(0, 0.01f, 0.07f),
        };
        root.AddChild(_dust);
        root.AddChild(_ripple);

        return root;
    }

    /// <summary>One six-sided prism in the castle's material language. Rotated
    /// 30 degrees like the combat stamps so flats face the camera.</summary>
    private static MeshInstance3D Prism(Color tint, float top, float bottom, float height, Vector3 at)
    {
        var mesh = new CylinderMesh
        {
            TopRadius = top,
            BottomRadius = bottom,
            Height = height,
            RadialSegments = 6,
            Rings = 0,
        };
        mesh.Material = new StandardMaterial3D
        {
            AlbedoColor = tint,
            Roughness = 0.9f,
            Metallic = 0.15f,
        };
        return new MeshInstance3D
        {
            Mesh = mesh,
            Position = at,
            RotationDegrees = new Vector3(0f, 30f, 0f),
        };
    }

    // ── Move-option hints (adjacent, walkable, with true cost) ───────────────

    private void CollectPrices()
    {
        _nextPrices.Clear();
        var fromTile = _world.GetTile(_party.X, _party.Y);
        var (pq, pr) = HexCoord.OffsetToAxial(_party.X, _party.Y);
        foreach (var (dq, dr) in HexCoord.AxialDirections)
        {
            var (nc, nr) = HexCoord.AxialToOffset(pq + dq, pr + dr);
            var coord = new Vector2I(nc, nr);
            if (!InWindow(coord)) continue;
            var t = _world.GetTile(nc, nr);
            if (t.IsWater) continue;   // party rule: only water blocks

            // TRUE cost via the shared cost fn (the WorldTile overload from Step 3),
            // the same number the live run charges. Colour signals road/ford like 2D.
            int pathfinder = EquipmentLoadout.PartyPathfinder(t.Terrain.ToString());
            if (_fog.FogAt(coord) != Fog.Revealed) continue;
            Vector2I from = LocalOfTile?.Invoke(_party) ?? new Vector2I(pq, pr);
            Vector2I to = LocalOfTile?.Invoke(coord) ?? from + new Vector2I(dq, dr);
            int cost = OverworldMovementCost.StepCost(t.Terrain, fromTile, from, to, pathfinder);
            bool road = OverworldMovementCost.EdgeHasRoad(fromTile, from, to);
            bool ford = OverworldMovementCost.EdgeHasUnbridgedRiver(fromTile, from, to);
            int direction = OverworldMovementCost.EdgeDirection(from, to);
            bool bridge = road && (fromTile.BridgeEdges & (1 << direction)) != 0;
            string price = StepPrice?.Invoke(to, cost, road || t.Terrain == TT.Road) ?? cost.ToString();
            if (price.Length == 0) continue;
            Color tint = road ? UITheme.MoveHighlightCheap
                       : ford ? UITheme.MoveHighlightExpensive
                       : cost <= 1 ? UITheme.MoveHighlightCheap
                       : cost == 2 ? UITheme.MoveHighlightModerate
                       : UITheme.MoveHighlightExpensive;

            bool hazard = !road && t.Terrain != TT.Road && OverworldMovementCost.TerrainDrainsHull(t.Terrain);
            _nextPrices.Add(new HintInput(coord, bridge, ford, hazard, price, tint));
        }
    }

    private void RebuildMoveHints()
    {
        foreach (var h in _moveHints) Retire(h);
        _moveHints.Clear();
        _stepDetails.Clear();
        foreach (var (coord, bridge, ford, hazard, price, tint) in _prices)
        {
            int nc = coord.X, nr = coord.Y;
            // Playtest 2026-08-21 redesign: the old translucent hex-disc fills
            // implied a tile lattice the smooth heightmap no longer shows, and
            // their 30%-alpha colours vanished into same-hue terrain (amber on
            // savanna). Now: a crisp UNSHADED ring (reads as UI, not ground)
            // over a near-black underlay disc that guarantees contrast on any
            // terrain colour, in any chamber lighting. Circles, not hexagons:
            // the ground has no cells to echo.
            // Float the hint a touch higher and render it with NoDepthTest so the
            // undulating terrain can never poke through the flat ring. It reads as
            // a UI pin over the map (the same treatment the POI markers use), not a
            // decal welded to a sloped tile. (Was clipping into terrain constantly.)
            var pos = TileOrigin(nc, nr); pos.Y = TileHeight(coord) + 0.18f;

            var under = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = HexR * 0.62f, BottomRadius = HexR * 0.62f,
                                          Height = 0.02f, RadialSegments = 32, Rings = 0 },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.02f, 0.02f, 0.05f, 0.45f),
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    NoDepthTest = true,
                },
                Position = pos - new Vector3(0f, 0.03f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(under); _moveHints.Add(under);
            _stepDetails.Add((under, coord));
            under.Visible = false;

            // Place the hazard pip on the rim to leave the site visible.
            // The ring's colour already encodes fuel cost, so hazard
            // needs its own channel rather than competing for the same one. Uses
            // the pure predicate, never TerrainHPDrain, which rolls a die for
            // Volcanic and would make the pip flicker on every redraw.
            if (hazard)
            {
                var pip = new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = HexR * 0.16f, Height = HexR * 0.32f,
                                            RadialSegments = 10, Rings = 5 },
                    MaterialOverride = new StandardMaterial3D
                    {
                        AlbedoColor = UITheme.Danger,
                        EmissionEnabled = true,
                        Emission = UITheme.Danger,
                        EmissionEnergyMultiplier = 0.8f,
                        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                        NoDepthTest = true,
                    },
                    Position = pos + new Vector3(0.46f, 0.04f, 0.25f),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                AddChild(pip); _moveHints.Add(pip);
            }

            var ring = new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = HexR * 0.46f, OuterRadius = HexR * 0.58f,
                                       Rings = 32, RingSegments = 6 },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = tint with { A = 0.95f },
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    NoDepthTest = true,
                },
                Position = pos,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(ring); _moveHints.Add(ring);
            _stepDetails.Add((ring, coord));
            ring.Visible = false;

            string step = bridge ? $"Bridge\n{price}" : ford ? $"Ford\n{price}" : price;
            if (_siteNames.TryGetValue(coord, out string site))
            {
                _siteNames[coord] = $"{site}\n{step}";
                InspectionLabel(coord).Text = _siteNames[coord];
                continue;
            }
            var label = new Label3D
            {
                Text = step,
                Position = pos + new Vector3(0f, 0.4f, 0f),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true,
                FontSize = 28, PixelSize = 0.011f,
                Modulate = UITheme.TextPrimary, OutlineSize = 12,
                OutlineModulate = UITheme.RoadChoiceOutline,
            };
            AddChild(label); _moveHints.Add(label);
            _stepDetails.Add((label, coord));
            label.Visible = false;
        }
    }

    // ── §3.4 Stride-order path preview ────────────────────────────────────────
    public void ShowStridePath(List<Vector2I> path, string symbol, bool danger, bool uncertain)
    {
        ClearStridePath();
        if (path.Count == 0) return;
        Color tint = danger ? UITheme.Danger : uncertain ? UITheme.TextPrimary : UITheme.Gold;
        Vector2I goal = path[^1];
        if (symbol != "×")
        {
            DrawRouteStroke(path, uncertain, 0.064f, UITheme.WorldDeep, 2);
            DrawRouteStroke(path, uncertain, 0.032f, tint, 3);
        }
        Vector3 point = TileOrigin(goal.X, goal.Y);
        point.Y = SampleGround(goal, point) + 0.38f;
        // Keep the badge beyond the price and any shared site inspection text.
        point += _camera.GlobalBasis.X * 0.64f;
        var marker = new Label3D
        {
            Text = symbol, Position = point, Modulate = tint, OutlineModulate = UITheme.WorldDeep,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true,
            FontSize = 42, PixelSize = 0.009f, OutlineSize = 10, RenderPriority = 4,
        };
        AddChild(marker);
        _stridePath.Add(marker);
    }

    private void DrawRouteStroke(List<Vector2I> path, bool dashed, float radius, Color tint, int priority)
    {
        var mesh = new ImmediateMesh();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles, new StandardMaterial3D
        {
            AlbedoColor = tint, NoDepthTest = true, RenderPriority = priority,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        });
        Vector3 a = TileOrigin(_party.X, _party.Y);
        a.Y = SampleGround(_party, a) + 0.09f;
        for (int edge = 0; edge < path.Count; edge++)
        {
            Vector2I tile = path[edge];
            Vector3 b = TileOrigin(tile.X, tile.Y);
            Vector3 direction = new Vector3(b.X - a.X, 0, b.Z - a.Z).Normalized();
            if (edge == 0) a += direction * 0.55f;
            if (edge == path.Count - 1) b -= direction * 0.66f;
            a.Y = SampleGround(tile, a) + 0.09f;
            Vector3 side = (b - a).Cross(Vector3.Up).Normalized() * radius;
            int count = Mathf.CeilToInt(a.DistanceTo(b) * 5);
            Vector3 prev = a;
            for (int i = 1; i <= count; i++)
            {
                Vector3 p = a.Lerp(b, (float)i / count);
                p.Y = SampleGround(tile, p) + 0.09f;
                if (!dashed || i % 3 != 0)
                {
                    mesh.SurfaceAddVertex(prev - side);
                    mesh.SurfaceAddVertex(prev + side);
                    mesh.SurfaceAddVertex(p + side);
                    mesh.SurfaceAddVertex(prev - side);
                    mesh.SurfaceAddVertex(p + side);
                    mesh.SurfaceAddVertex(p - side);
                }
                prev = p;
            }
            a = prev;
        }
        mesh.SurfaceEnd();
        var stroke = new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(stroke);
        _stridePath.Add(stroke);
    }

    public void ClearStridePath()
    {
        foreach (var n in _stridePath)
            if (GodotObject.IsInstanceValid(n))
            {
                n.Hide();
                n.QueueFree();
            }
        _stridePath.Clear();
    }

    /// <summary>Paint the tiles a spell could be aimed at. The 2D grid does this
    /// by adding a Polygon2D child to each hex node; there are no hex nodes here,
    /// so the range is drawn as unshaded discs floating just above the ground,
    /// the same trick the stride ribbon uses to stay readable over any terrain.
    ///
    /// <para>Without this the 3D view showed no range at all, which made every
    /// tile-targeted Grimoire spell a guess.</para></summary>
    public void ShowTargetTiles(List<Vector2I> worldTiles)
    {
        _hoverTile = null;
        ClearTargetTiles();
        AddTargetDiscs(worldTiles, 0.45f);
    }

    private void AddTargetDiscs(List<Vector2I> worldTiles, float alpha)
    {
        if (worldTiles == null || worldTiles.Count == 0)
            return;

        foreach (var c in worldTiles)
        {
            if (!InWindow(c))
                continue;

            var pos = TileOrigin(c.X, c.Y);
            pos.Y = RenderedTileHeight(c) + 0.06f;
            var disc = new MeshInstance3D
            {
                Mesh = new CylinderMesh
                {
                    TopRadius = ColSpacing * 0.42f,
                    BottomRadius = ColSpacing * 0.42f,
                    Height = 0.02f,
                    RadialSegments = 6,
                    Rings = 0,
                },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = UITheme.SpellTargetHighlight with { A = alpha },
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    NoDepthTest = true,
                },
                Position = pos,
                RotationDegrees = new Vector3(0f, 30f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(disc);
            _targetTiles.Add(disc);
        }
    }

    public void ClearTargetTiles()
    {
        foreach (var n in _targetTiles)
            if (GodotObject.IsInstanceValid(n)) n.QueueFree();
        _targetTiles.Clear();
    }

    private bool InWindow(Vector2I c)
        => HexCoord.OffsetDistance(c.X, c.Y, _center.X, _center.Y) <= WindowRadius
           && _world.InBounds(c.X, c.Y);

    // An actor and its permitted intent travel together, including when two
    // patrols occupy the same tile or a target is outside the loaded window.
    public void SetActors(IEnumerable<(ulong id, Vector2I tile, Vector2I target, string intent, bool hostile)> patrols,
                          Vector2I? caravan)
    {
        if (!_resetActors && caravan == _lastWagon && System.Linq.Enumerable.SequenceEqual(_lastActors, patrols))
            return;
        _lastActors.Clear();
        _lastActors.AddRange(patrols);
        _lastWagon = caravan;
        _resetActors = false;
        foreach (Node3D actor in _entities) Retire(actor);
        _entities.Clear();
        _patrolDetails.Clear();
        _huntWarnings.Clear();
        foreach (var (tile, label) in _inspection)
            label.Text = _siteNames.GetValueOrDefault(tile, "");

        var slots = new Dictionary<Vector2I, int>();
        _seenFigures.Clear();
        Node3D Place(ulong id, Vector2I tile, bool patrol, string description)
        {
            Vector3 pos = TileOrigin(tile.X, tile.Y);
            int slot = slots.GetValueOrDefault(tile);
            slots[tile] = slot + 1;
            bool shared = tile == _party || _siteNames.ContainsKey(tile) || slot > 0;
            if (shared)
            {
                float angle = slot * 2.1f + 0.55f;
                pos += new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.65f;
            }
            pos.Y = SampleGround(tile, pos) + 0.035f;
            _seenFigures.Add(id);
            if (!_figures.TryGetValue(id, out MeshInstance3D actor))
            {
                actor = new MeshInstance3D
                {
                    Name = patrol ? "FieldPatrol" : "CoveredWagon",
                    Mesh = patrol ? ExpeditionMiniatures.Patrol() : ExpeditionMiniatures.Wagon(),
                };
                AddChild(actor);
                _figures.Add(id, actor);
            }
            actor.Transform = new Transform3D(Basis.FromScale(Vector3.One * (shared ? 0.73f : 1f)), pos);
            Label3D label = InspectionLabel(tile);
            if (label.Text.Length > 0) label.Text += "\n";
            label.Text += description;
            return actor;
        }

        _audibleWagon = caravan is Vector2I nearby && InWindow(nearby) && _fog.FogAt(nearby) == Fog.Revealed
            && HexCoord.OffsetDistance(nearby.X, nearby.Y, _party.X, _party.Y) <= 2;
        if (caravan is Vector2I wagon && InWindow(wagon) && _fog.FogAt(wagon) != Fog.Hidden)
            Place(0, wagon, false, "Caravan");

        foreach (var (id, from, to, word, hostile) in _lastActors)
        {
            if (!InWindow(from) || _fog.FogAt(from) == Fog.Hidden) continue;
            Node3D actor = Place(id, from, true, word == "On patrol" ? "Patrol" : $"Patrol: {word}");
            Vector3 a = actor.Position + Vector3.Up * 0.5f;
            Color color = hostile ? UITheme.Danger : UITheme.TextPrimary;
            if (hostile)
            {
                var warning = new Label3D
                {
                    Text = word,
                    Position = a + Vector3.Up * (0.65f + (slots[from] - 1) * 0.36f),
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                    NoDepthTest = true,
                    RenderPriority = 5,
                    FontSize = 25,
                    PixelSize = 0.011f,
                    Modulate = color,
                    OutlineSize = 10,
                    OutlineModulate = UITheme.RoadChoiceOutline,
                };
                _entities.Add(AddChildReturn(warning));
                _huntWarnings.Add((warning, from));
            }
            if (to == from || !_world.InBounds(to.X, to.Y)) continue;
            Vector3 heading = TileOrigin(to.X, to.Y) - TileOrigin(from.X, from.Y);
            actor.Rotation = new Vector3(0f, Mathf.Atan2(-heading.X, -heading.Z), 0f);
            var b = TileOrigin(to.X, to.Y);
            b.Y = TileHeight(to) + 0.5f;
            int dots = Mathf.Clamp(Mathf.RoundToInt(a.DistanceTo(b) / 0.9f), 2, 24);
            for (int i = 1; i < dots; i++)
            {
                _entities.Add(AddChildReturn(new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = 0.09f, Height = 0.18f, RadialSegments = 6, Rings = 3 },
                    MaterialOverride = new StandardMaterial3D
                    {
                        AlbedoColor = color,
                        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                        NoDepthTest = true,
                    },
                    Position = a.Lerp(b, i / (float)dots),
                    Visible = hostile,
                }));
                if (!hostile) _patrolDetails.Add((_entities[^1], from));
            }
        }
        foreach (var (tile, label) in _inspection)
        {
            if (slots.ContainsKey(tile) || _siteNames.ContainsKey(tile)) continue;
            _markers.Remove(label);
            _siteDetails.Remove((label, tile));
            _inspection.Remove(tile);
            Retire(label);
        }
        foreach (var (id, actor) in _figures)
        {
            if (_seenFigures.Contains(id)) continue;
            Retire(actor);
            _figures.Remove(id);
        }
    }

    private Node3D AddChildReturn(Node3D n) { AddChild(n); return n; }

    // ════════════════════════════════════════════════════════════════════════
    // Fog-aware color: a marked copy of WorldAtlas3D's helpers (see header)
    // ════════════════════════════════════════════════════════════════════════

    private static uint Hash(Vector2I c, uint salt) => HexField3D.Hash(c.X, c.Y, salt);
    private static float H01(uint h) => HexField3D.Hash01(h);

    private Color TileColor(in WorldTile t, Vector2I c, Fog fog)
    {
        // Base terrain/ocean colour + land grade come from the shared Hex3DPalette
        // (identical for the Atlas view). Fog handling and per-tile jitter are
        // view-local: the window's jitter uses a salted &0xFFFF hash, distinct from
        // the Atlas's &1023 noise, so they stay here.
        Color baseCol = Hex3DPalette.TerrainColorOf(t);
        // Hidden is normally routed to the canvas layer in RebuildTiles; this guard
        // is a safety net for any other caller. Silhouette is the UNDERPAINTING:
        // a flat pale wash, terrain hue faintly present (art pass A6; shared with
        // the strategic map via Hex3DPalette so the discovery language can't drift).
        if (fog == Fog.Hidden) return Hex3DPalette.CanvasTone(c.X, c.Y);
        if (fog == Fog.Silhouette) return Hex3DPalette.Underpaint(baseCol);
        // Reuse the atlas pigments. Keep unseen regions and the strategic map unchanged.
        if (t.Terrain == TT.Hills)
        {
            baseCol = baseCol.Lerp(Hex3DPalette.TerrainColor(TT.Forest), 0.31f)
                             .Lerp(Hex3DPalette.TerrainColor(TT.Mountain), 0.28f);
        }
        else if (t.Terrain == TT.Grassland)
        {
            baseCol = baseCol.Lerp(Hex3DPalette.TerrainColor(TT.Tundra), 0.22f);
        }
        if (!t.IsWater && t.RiverEdges != 0)
        {
            baseCol = baseCol.Lerp(Hex3DPalette.RiverBank, 0.16f);
        }
        else if (t.Terrain == TT.Grassland && t.SettlementIndex >= 0)
        {
            baseCol = baseCol.Lerp(Hex3DPalette.RoadStroke, 0.28f);
        }
        if (!t.IsWater && ArtFor(t) is { } art)
        {
            float band = Mathf.Sin(c.X * .91f + c.Y * .54f + Mathf.Sin(c.Y * 1.13f));
            baseCol = baseCol.Lerp(art.Ground, .16f + .09f * band);
        }
        // City footprints: with the 3D grounds on, the buildings/lattice ARE
        // the city read, so the ground keeps its terrain colour (the old grey
        // blot is the fallback for EnableCityGrounds = false only).
        if (!EnableCityGrounds && t.SettlementIndex >= 0 && _world != null
            && t.SettlementIndex < _world.Settlements.Count
            && _world.Settlements[t.SettlementIndex].Tier == SettlementTier.City)
            baseCol = HexField3D.CityRegionTint;
        return Jitter(baseCol, c, Hex3DPalette.JitterAmp(t));
    }

    private static Color Jitter(Color c, Vector2I co, float amp)
    {
        float k = 1f + (H01(Hash(co, 999)) - 0.5f) * 2f * amp;
        return HexField3D.Brighten(c, k);
    }

    private static Color PoiColor(OverworldHex.POIType k) => k switch
    {
        OverworldHex.POIType.Combat => UITheme.POICombat,
        OverworldHex.POIType.Rest => UITheme.POIRest,
        OverworldHex.POIType.Narrative => UITheme.POINarrative,
        OverworldHex.POIType.Negotiation => UITheme.POINegotiation,
        OverworldHex.POIType.Outpost => UITheme.POIOutpost,
        OverworldHex.POIType.Seat => UITheme.Gold,
        OverworldHex.POIType.Settlement => UITheme.ArcaneBlue,
        OverworldHex.POIType.SupplyCache => UITheme.Success,
        OverworldHex.POIType.Stash => UITheme.Gold,
        OverworldHex.POIType.Shrine => UITheme.ArcaneBlue,
        _ => UITheme.TextPrimary,
    };
}
