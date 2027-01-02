using Godot;
using System.Collections.Generic;
using Fog = OverworldHex.FogState;

// ExpeditionWindow3D.Refresh.cs
// Compare presentation inputs by value. The simulation can edit a tile or a
// front in place between the move and arrival feeds.
public partial class ExpeditionWindow3D
{
    private readonly bool _forceRebuild = OS.GetEnvironment("ASHFELD_FULL_REBUILD") == "1";
    private Rect2? _changedArea;
    private bool _resetView, _windowMoved;
    private int _lastRadius;
    private object _lastSettings;
    private readonly Dictionary<ulong, MeshInstance3D> _figures = new();
    private readonly HashSet<ulong> _seenFigures = new();

    private readonly record struct GroundInput(OverworldHex.TerrainType Terrain, float Elevation,
        byte Depth, byte River, byte Road, byte Spring, int Settlement, Fog Visibility, string Region);
    private readonly record struct DressingInput(int Poi, bool Site, bool Hidden, bool Seep, bool Marked, Vector2 Gust);
    private readonly record struct AirInput(WeatherType Weather, Vector2 Wind, int Mark, bool Seep);
    private readonly Dictionary<Vector2I, GroundInput> _groundInputs = new();
    private readonly Dictionary<Vector2I, DressingInput> _dressingInputs = new();
    private readonly Dictionary<Vector2I, AirInput> _airInputs = new();

    private readonly record struct MarkerInput(Vector2I Tile, OverworldHex.POIType Poi, int Field,
        bool Objective, bool Hidden, bool Project, string Label, bool Occupied, bool Campus);
    private readonly record struct HintInput(Vector2I Tile, bool Bridge, bool Ford, bool Hazard, string Price, Color Tint);
    private List<MarkerInput> _sites = new(), _nextSites = new();
    private List<HintInput> _prices = new(), _nextPrices = new();
    private List<(Vector2I center, int radius, string label)> _rings = new();
    private List<(Vector2I tile, Color tint, string label)> _spells = new();
    private readonly List<(ulong, Vector2I, Vector2I, string, bool)> _lastActors = new();
    private Vector2I? _lastWagon;
    private Vector2I _lastParty;
    private bool _resetActors;

    private bool CheckMarkers(bool ground)
    {
        _nextSites.Clear();
        foreach (Vector2I c in _windowTiles)
        {
            if (_fog.FogAt(c) != Fog.Revealed) continue;
            var ov = _overlay.OverlayAt(c);
            int mark = _airInputs[c].Mark;
            bool site = !ov.Consumed && ov.Poi != OverworldHex.POIType.None;
            if (!site && mark == 0) continue;
            bool hidden = !site || SiteHidden?.Invoke(c) == true;
            _nextSites.Add(new MarkerInput(c, site ? ov.Poi : OverworldHex.POIType.None, mark,
                ov.Objective, hidden, !hidden && LureIsProject?.Invoke(c) == true,
                hidden ? null : LureLabel?.Invoke(c), c == _party,
                CityVisible(_world.GetTile(c.X, c.Y).SettlementIndex)));
        }
        Stage("siteInputs");
        CollectPrices();
        Stage("prices");
        var rings = LeadRings?.Invoke() ?? new();
        var spells = SpellMarks?.Invoke() ?? new();
        bool dirty = ground || !System.Linq.Enumerable.SequenceEqual(_sites, _nextSites)
            || !System.Linq.Enumerable.SequenceEqual(_prices, _nextPrices)
            || !System.Linq.Enumerable.SequenceEqual(_rings, rings)
            || !System.Linq.Enumerable.SequenceEqual(_spells, spells);
        (_sites, _nextSites) = (_nextSites, _sites);
        (_prices, _nextPrices) = (_nextPrices, _prices);
        if (dirty)
        {
            _rings = new(rings);
            _spells = new(spells);
        }
        _resetActors |= dirty || _lastParty != _party;
        _lastParty = _party;
        return dirty;
    }

    private object RenderSettings() => (
        (_surround, EnableWaterPlane, WaterSurfaceY, WaterDepthNorm, WaterFoamRange, EnableCityGrounds),
        (RidgeAmp, RidgeDetailAmp, SlopeDarken, ContourInk, ContourSpacing),
        (GroundToonBands, GroundToonSoftness, GroundToonJitter, FieldParty),
        (TableColor, FloorColor, TableTopY, FloorY, ProjectionRimEnergy, GlowEnergy, ArcaneGlow),
        (CompanionCount, CompanionHeight, CompanionRingMargin, CompanionRobe, DeskOffset, DeskHeight),
        (ChamberRadiusMul, ChamberWallHeightMul, ChamberPillars, PillarRadius, WallColor),
        (SconceColor, SconceEnergy, DoorWidth, DoorHeight));

    private static bool Changed<T>(Dictionary<Vector2I, T> cache, Vector2I c, T value)
        where T : struct, System.IEquatable<T>
    {
        if (cache.TryGetValue(c, out T old) && old.Equals(value)) return false;
        cache[c] = value;
        return true;
    }

    private (bool reset, bool ground, bool decor, bool air, bool slide) CheckLayers(bool frameCamera)
    {
        object settings = RenderSettings();
        bool reset = _resetView || frameCamera || _forceRebuild || !settings.Equals(_lastSettings);
        bool slide = _windowMoved && !reset;
        reset |= _windowMoved;
        _windowMoved = false;
        _lastSettings = settings;
        _resetView = false;
        bool ground = reset, decor = reset, air = reset || QuietEffects != _lastQuiet;
        if (reset)
        {
            _dressingInputs.Clear();
            _airInputs.Clear();
            _groundInputs.Clear();
        }
        else
        {
            // Include the four support rings used by shoreline and mist.
            foreach (Vector2I c in _field.Keys)
            {
                if (!ReadGround(c)) continue;
                ground = true;
                // Bank lips and hidden water affect adjacent centers. Allow a
                // full neighbor spacing plus either kernel and the color warp.
                float reach = 1.74f + Mathf.Max(FieldKernelRadius, ColorKernelRadius + 1.42f * ColorWarpAmp);
                Vector3 p = TileOrigin(c.X, c.Y);
                Rect2 patch = new Rect2(p.X, p.Z, 0, 0).Grow(reach);
                _changedArea = _changedArea?.Merge(patch) ?? patch;
            }
        }
        foreach (Vector2I c in _windowTiles)
        {
            if (_fog.FogAt(c) != Fog.Revealed) continue;
            WorldTile tile = _world.GetTile(c.X, c.Y);
            WeatherType weather = WeatherAtTile?.Invoke(c) ?? WeatherType.Clear;
            Vector2 wind = weather == WeatherType.Clear ? Vector2.Zero : FrontWind(c, weather);
            bool seep = SeepTile?.Invoke(c) == true;
            decor |= Changed(_dressingInputs, c, new DressingInput(tile.PoiIndex,
                _overlay.OverlayAt(c).Poi != OverworldHex.POIType.None,
                tile.SettlementIndex >= 0 && SiteHidden?.Invoke(c) == true, seep, (FieldMark?.Invoke(c) ?? 0) != 0,
                weather == WeatherType.Gale && tile.Terrain == OverworldHex.TerrainType.Forest ? wind : Vector2.Zero));
            air |= Changed(_airInputs, c, new AirInput(weather, wind, FieldMark?.Invoke(c) ?? 0, seep));
        }
        return (reset, ground, decor || ground, air || ground, slide);
    }

    private bool ReadGround(Vector2I c)
    {
        if (!_world.InBounds(c.X, c.Y)) return false;
        WorldTile tile = _world.GetTile(c.X, c.Y);
        return Changed(_groundInputs, c, new GroundInput(tile.Terrain, tile.Elevation,
            tile.OceanDepth, tile.RiverEdges, tile.RoadEdges, tile.SpringEdges,
            tile.SettlementIndex, _fog.FogAt(c),
            _fog.FogAt(c) == Fog.Revealed && !tile.IsWater ? ArtFor(tile)?.Id : null));
    }

    // Stage only movement. Arrival, debug changes and other feeds drain pending
    // work before replacing any of the inputs used to build these layers.
    private enum BuildPass { None, Signals, Terrain, Water, Edges, Finish }
    private bool _pendingMarkers, _pendingAir;
    private BuildPass _buildPass;
    private ulong _preparedFrame;
    private Vector3 _previousCenter;
    private float _previousRadius;
    private bool _movingMap;
    private GeometryInstance3D _nextLand;
    private MeshInstance3D _nextWater, _nextRiver, _nextRoad;

    private void PrepareMovementLayers(Vector3 center, float radius)
    {
        _previousCenter = center;
        _previousRadius = radius;
        _weatherHeights.Clear();
        BuildFieldData();
        RefreshCityGrounds();
        _buildPass = BuildPass.Terrain;
        _preparedFrame = Engine.GetProcessFrames();
    }

    private void FinishMovementLayers()
    {
        while (_buildPass != BuildPass.None) AdvanceMovementLayers();
    }

    private void AdvanceMovementLayers()
    {
        BuildPass pass = _buildPass;
        ulong start = _profile ? Time.GetTicksUsec() : 0;
        switch (pass)
        {
            case BuildPass.Signals:
                if (_pendingMarkers)
                {
                    RebuildMarkers();
                    RebuildMoveHints();
                }
                if (_pendingAir) RebuildAtmosphere();
                else PositionWeatherLabels();
                _buildPass = BuildPass.None;
                break;
            case BuildPass.Terrain:
                _nextLand = BuildHeightmapSurface();
                _nextLand.Hide();
                _buildPass = BuildPass.Water;
                break;
            case BuildPass.Water:
                _nextWater = BuildWaterLayer();
                _nextWater?.Hide();
                // Every ground change invalidates the air layer. Pair it with
                // water so route planning and the first step do less work.
                RebuildAtmosphere();
                _buildPass = BuildPass.Edges;
                break;
            case BuildPass.Edges:
                (_nextRiver, _nextRoad) = BuildEdges();
                _nextRiver.Hide();
                _nextRoad.Hide();
                _buildPass = BuildPass.Finish;
                break;
            case BuildPass.Finish:
                Retire(_landLayer);
                Retire(_waterLayer);
                Retire(_riverLayer);
                Retire(_roadLayer);
                Retire(_mistLayer);
                _landLayer = _nextLand;
                _waterLayer = _nextWater;
                _riverLayer = _nextRiver;
                _roadLayer = _nextRoad;
                _nextLand = _nextWater = _nextRiver = _nextRoad = null;
                _landLayer.Show();
                _waterLayer?.Show();
                _riverLayer.Show();
                _roadLayer.Show();
                RebuildMistLayer();
                AlignChamber(_previousCenter, _previousRadius, true);
                RebuildDecorations();
                _buildPass = BuildPass.None;
                break;
        }
        if (_profile) GD.Print($"LAYER {pass} us={Time.GetTicksUsec() - start}");
    }

    private void AlignChamber(Vector3 previousCenter, float previousRadius, bool slide)
    {
        if (slide && _scryRig != null && Mathf.IsEqualApprox(previousRadius, _mapDiscR))
            _scryRig.Position += new Vector3(_mapCenterX, 0f, _mapCenterZ) - previousCenter;
        else
            BuildScryingRig();
    }
}
