using Godot;
using System.Collections.Generic;

// ============================================================
// CampusGridManager.cs
//
// Purpose:        The 3D campus hex grid. Inherits HexGridManager
//                 directly: gets Tiles, AxialToWorld, GetNeighbors,
//                 Distance, ApplyVisualToTile, HexTileScene3D,
//                 HexRadius, and the whole painterly decoration
//                 export surface for free. Overrides _Ready() to
//                 skip the base class's procedural-generation
//                 fallback entirely; always populated explicitly
//                 from save data via LoadFromSave.
// Layer:          System
// Collaborators:  HexGridManager.cs / HexGridManager.Visuals.cs
//                 (base class), CampusMapSaveData.cs (ground
//                 layout), GuildSaveData.cs (Buildings), Building
//                 Database.cs / BuildingDefinition.cs (Footprint)
// See:            conversation note confirming ApplyVisualToTile
//                 and RebuildTileAndNeighbors are public, and that
//                 _Ready() only self-generates when Tiles is empty;
//                 this class relies on both of those facts.
// ============================================================

/// <summary>3D campus hex grid: a HexGridManager subclass, not a sibling. Reuses the
/// base class's tile machinery and painterly export surface wholesale; supplies its
/// own tile SOURCE (CampusMapSaveData/BuildingSaveData) instead of procedural
/// generation, and never calls GenerateMap() or any of its private helpers.
/// IMPORTANT construction requirement (set by the caller, e.g. CampusScreen, since
/// these are inherited [Export] fields with base-class defaults that don't suit a
/// campus): HexTileScene3D must be assigned, HexRadius should match combat's real
/// value (1.025, confirmed from Battlefield.tscn), and UseBlendedTerrainMesh MUST be
/// set false. Left at the base default (true), ApplyVisualToTile takes the blended-
/// mesh branch, which depends on a private field (_lastWorldFloor) this class never
/// populates.</summary>
public partial class CampusGridManager : HexGridManager
{

    /// <summary>Parallel to Tiles: CampusTileSaveData.IsBuildable per hex. Kept
    /// separate from TileData on purpose: "can a building go here" is a campus-only
    /// concept, and TileData is a shared combat type we don't want to pollute with it.</summary>
    private readonly Dictionary<Vector2I, bool> _buildableMask = new();

    /// <summary>Parallel to Tiles: empty string = no building. Lets a click on ANY
    /// footprint hex resolve back to the owning building's id, and lets placement
    /// validation check occupancy without parsing TileData.ObstacleKind strings.</summary>
    private readonly Dictionary<Vector2I, string> _buildingAtHex = new();

    /// <summary>Parallel to Tiles: empty string = no landmark. Mirrors
    /// <see cref="_buildingAtHex"/> so a click can resolve a hex back to its landmark
    /// id, and for the same reason it is kept off TileData: landmarks are a campus
    /// story concept with no meaning in combat.</summary>
    private readonly Dictionary<Vector2I, string> _landmarkAtHex = new();

    /// <summary>Parallel to <see cref="_landmarkAtHex"/>: the flag-derived phase,
    /// cached at stamp time so a redraw never has to re-run the hasFlag predicate
    /// per tile.</summary>
    private readonly Dictionary<Vector2I, CampusLandmarkData.LandmarkState> _landmarkStateAtHex = new();

    /// <summary>Uniform per-tile VISUAL scale (1 = tiles touch). The city view sets ~0.9:
    /// a district's 7-flower of touching hexes necessarily overhangs its strategic tile's
    /// edge midpoints (max extent ≈ 0.91·R against an apothem of 0.866·R; the septhex
    /// never tiles a hexagon), which read as the flower spilling past the city. At 0.9
    /// the extent drops to the apothem and the grout gaps give the "crafted model" read.
    /// Applied to the tile NODE, so labels and building meshes shrink with it; lattice
    /// positions, contour, and analytic picking are untouched.</summary>
    public float TileVisualShrink = 1f;

    /// <summary>Deliberately does NOT call base._Ready(): that schedules the base
    /// class's AutoGenerateIfEmpty() safety net (a procedural GenerateMap() fallback
    /// this class never wants, since it's always populated explicitly via
    /// LoadFromSave). Overriding as a no-op is safer than relying on Tiles.Count > 0
    /// timing to suppress it.</summary>
    public override void _Ready() { }

    /// <summary>Building/landmark name labels on anchor tiles. The expedition
    /// window sets this false BEFORE LoadFromSave: at run scale the 1/3-scale
    /// city is read-only scenery and the tag cloud reads as noise floating on
    /// the map. Campus and atlas keep the default.</summary>
    public bool ShowNameLabels = true;

    // ── Loading ───────────────────────────────────────────────────────

    /// <summary>Clears any existing tiles and rebuilds the grid from saved data.
    /// Never procedural: the campus is authored/persistent, not a fresh region.</summary>
    public void LoadFromSave(CampusMapSaveData map, List<BuildingSaveData> buildings)
    {
        using IEnumerator<int> load = LoadScenery(map, buildings);
        while (load.MoveNext()) { }
    }

    // The expedition can prepare hidden scenery a few tiles at a time.
    // Interactive grids finish the same sequence before returning to play.
    internal IEnumerator<int> LoadScenery(CampusMapSaveData map, List<BuildingSaveData> buildings)
    {
        ClearTiles();
        _loadedMap = map;
        _loadedBuildings = buildings;

        bool first = true;
        Vector3 min = Vector3.Zero, max = Vector3.Zero;

        foreach (var tileSave in map.Tiles)
        {
            var coord = new Vector2I(tileSave.Q, tileSave.R);
            var worldPos = AxialToWorld(coord); // inherited
            var tileNode = HexTileScene3D.Instantiate<HexTile>(); // inherited field
            tileNode.Position = worldPos;
            tileNode.Axial = coord;
            if (TileVisualShrink != 1f)
                tileNode.Scale = Vector3.One * TileVisualShrink;
            AddChild(tileNode);
            ApplyChildContour(tileNode, coord);   // contour-follow: sit on its district's terrain

            if (first) { min = worldPos; max = worldPos; first = false; }
            else
            {
                min = new Vector3(Mathf.Min(min.X, worldPos.X), 0, Mathf.Min(min.Z, worldPos.Z));
                max = new Vector3(Mathf.Max(max.X, worldPos.X), 0, Mathf.Max(max.Z, worldPos.Z));
            }

            var terrain = GroundToTerrain(tileSave.Ground);
            var tileData = new TileData
            {
                Axial = coord,
                TileView = tileNode,
                TerrainType = terrain,
                IsWalkable = terrain != TileTerrainType.Water,
                IsBlocked = false,
            };
            if (tileSave.Ground == "Rubble")
                tileData.ApplyTerrainModifier("rubble"); // existing TileData mechanic (see campus_siege_and_defense_v1 §4b)

            tileNode.Data = tileData;
            Tiles[coord] = tileData; // inherited dict

            ApplyVisualToTile(tileData); // inherited PUBLIC method, combat's real terrain palette

            // Corrupted ground (campus_building_upgrades_design_v1 §11) reads as
            // stained: the deeper the blight, the stronger the stain.
            _corruptionAt[coord] = tileSave.Corruption;
            if (tileNode != null)
                _groundColorAt[coord] = tileNode.BaseColor;   // unstained; RefreshBlight stains

            // Rubble is never buildable regardless of the saved flag; clearing it is
            // a separate action, not a placement-time override (same rule as before).
            _buildableMask[coord] = tileSave.Ground == "Rubble" ? false : tileSave.IsBuildable;
            _buildingAtHex[coord] = "";
            yield return Tiles.Count;
        }

        foreach (var b in buildings)
        {
            if (!b.IsPlaced || b.Tier <= 0)
                continue;

            var anchor = new Vector2I(b.Q, b.R);
            var template = BuildingDatabase.GetTemplate(b.Id);
            var footprintHexes = GetFootprintHexes(template, anchor, b.Rotation);

            bool fits = true;
            foreach (var coord in footprintHexes)
                if (!Tiles.ContainsKey(coord)) { fits = false; break; }

            if (!fits)
            {
                // Stranded off the current grid: a building authored for a district that isn't
                // founded yet, or one left behind by a lattice change. UNPLACE it in the save
                // rather than log-and-skip on every load: it becomes a built-but-unsited building
                // the player can re-place once its district is unlocked (the same philosophy as
                // the lattice migration's off-grid unplacement). Once unplaced it's skipped at the
                // IsPlaced guard above next load, so this fires at most once.
                if (b.IsPlaced)
                {
                    b.IsPlaced = false;
                    GD.Print($"[CampusGrid] '{b.Id}' footprint anchored at {anchor} is off the current " +
                             "campus grid; unplaced (re-place it once its district is unlocked).");
                }
                continue;
            }

            StampBuilding(b.Id, anchor, footprintHexes, b.Tier, b.Rotation);
        }
        StampRuins(map, buildings);

        RefreshBlight();
    }

    /// <summary>What is left of each destroyed building, on the rubble it made, until it is rebuilt or
    /// the rubble is cleared.</summary>
    private void StampRuins(CampusMapSaveData map, List<BuildingSaveData> buildings)
    {
        foreach (var b in buildings)
        {
            if (b.RuinedAtTier <= 0 || !map.Tiles.Exists(t => t.Q == b.Q && t.R == b.R && t.Ground == "Rubble" && t.RubbleOf == b.Id))
                continue;
            if (Tiles.GetValueOrDefault(new Vector2I(b.Q, b.R))?.TileView is not { } view || BuildingDatabase.GetTemplate(b.Id) is not { } template)
                continue;
            if (BuildingMeshLibrary.TryInstantiateRuin(b.Id, b.RuinedAtTier, b.Rotation) is { } ruin)
                view.AddChild(ruin);
            if (ShowNameLabels)
                view.SetPoiLabel($"{template.EffectiveMapLabel} (ruin)", UITheme.BuildingLabelPlain, UITheme.Label3DPlaceName, below: true);
        }
    }

    // ── Campus corruption, placeholder visuals (§11) ──────────────────
    // Until the building art pass, a fouled building needs to be readable at a
    // glance: its tiles are stained toward the blight violet, flat hexagonal
    // rings circle its anchor (one per level, pulsing and turning), and its name
    // label turns violet and names the level. Everything here is redrawn from
    // the save by RefreshBlight, which listens to CampusBlight.Changed, so a
    // Cleanse, a debug foul or a moon's creep shows without reloading the grid.

    private const string BlightMarkerName = "BlightMarker";

    /// <summary>The map and building list this grid was loaded from (the save's own
    /// objects for the home campus), read back by RefreshBlight.</summary>
    private CampusMapSaveData _loadedMap;
    private List<BuildingSaveData> _loadedBuildings;

    /// <summary>Each hex's ground colour before any stain, captured at load.</summary>
    private readonly Dictionary<Vector2I, Color> _groundColorAt = new();

    /// <summary>Hexes currently showing a blight stain (so a cleansed one is restored).</summary>
    private readonly HashSet<Vector2I> _stainedAt = new();

    public override void _EnterTree()
    {
        base._EnterTree();
        CampusBlight.Changed += OnBlightChanged;
    }

    public override void _ExitTree()
    {
        CampusBlight.Changed -= OnBlightChanged;
        base._ExitTree();
    }

    private void OnBlightChanged()
    {
        if (IsInstanceValid(this) && IsInsideTree())
            RefreshBlight();
    }

    /// <summary>Re-read corruption from the loaded map and buildings and redraw the
    /// stain, the markers and the labels. Cheap; safe to call any time after load.</summary>
    public void RefreshBlight()
    {
        if (_loadedMap?.Tiles == null)
            return;

        foreach (var t in _loadedMap.Tiles)
        {
            if (t == null)
                continue;
            var coord = new Vector2I(t.Q, t.R);
            _corruptionAt[coord] = t.Corruption;
            if (!Tiles.TryGetValue(coord, out var tile) || tile.TileView == null)
                continue;
            // Only hexes that are, or were, stained are repainted, so landmark and
            // other tints on clean ground are left alone.
            bool wasStained = _stainedAt.Contains(coord);
            if (t.Corruption <= 0 && !wasStained)
                continue;
            bool built = !string.IsNullOrEmpty(_buildingAtHex.GetValueOrDefault(coord, ""));
            Color baseColor = built ? BuildingTint : _groundColorAt.GetValueOrDefault(coord, tile.TileView.BaseColor);
            if (t.Corruption > 0)
            {
                tile.TileView.SetBaseColor(BlightStain(baseColor, t.Corruption));
                _stainedAt.Add(coord);
            }
            else
            {
                tile.TileView.SetBaseColor(baseColor);
                _stainedAt.Remove(coord);
            }
        }

        if (_loadedBuildings == null)
            return;
        foreach (var b in _loadedBuildings)
        {
            if (b == null || !b.IsPlaced || b.Tier <= 0)
                continue;
            if (!Tiles.TryGetValue(new Vector2I(b.Q, b.R), out var anchorTile) || anchorTile.TileView == null)
                continue;
            var view = anchorTile.TileView;

            if (view.GetNodeOrNull(BlightMarkerName) is Node old)
            {
                view.RemoveChild(old);
                old.QueueFree();
            }
            if (b.BlightLevel > 0)
                AddBlightMarker(view, b.BlightLevel);

            var template = BuildingDatabase.GetTemplate(b.Id);
            if (ShowNameLabels && template != null)
            {
                bool isDoor = !string.IsNullOrEmpty(template.HostsSystem);
                string text = b.BlightLevel > 0
                    ? $"{template.EffectiveMapLabel}\n{CampusBlight.LevelName(b.BlightLevel).ToUpperInvariant()}"
                    : template.EffectiveMapLabel;
                Color tint = b.BlightLevel > 0 ? UITheme.CampusBlightText
                           : isDoor ? UITheme.BuildingLabelDoor : UITheme.BuildingLabelPlain;
                view.SetPoiLabel(text, tint, UITheme.Label3DPlaceName, below: true);
            }
        }
    }

    /// <summary>Flat hexagonal rings of blight laid around the anchor hex, one per
    /// level (1 Tainted, 2 Blighted, 3 Overrun), each a little higher and wider, so
    /// the building reads as ringed in. Opaque on purpose: transparent geometry
    /// overlapping the building box sorted badly and flickered. The rings pulse in
    /// colour, not alpha, and turn slowly. Placeholder art.</summary>
    private static void AddBlightMarker(Node3D view, int level)
    {
        level = Mathf.Clamp(level, 1, 3);
        var root = new Node3D { Name = BlightMarkerName };
        view.AddChild(root);

        Color dim = UITheme.CampusBlightTint;
        Color bright = UITheme.CampusBlightText;
        float pulse = level switch { 1 => 1.4f, 2 => 0.9f, _ => 0.5f };

        for (int i = 0; i < level; i++)
        {
            var mat = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = dim,
            };
            float outer = 0.98f + 0.08f * i;
            var ring = new MeshInstance3D
            {
                Name = $"Ring{i}",
                // A 6-sided torus is a hexagonal band; flattened in Y it lies on the tile.
                Mesh = new TorusMesh
                {
                    InnerRadius = outer - 0.12f,
                    OuterRadius = outer,
                    Rings = 6,
                    RingSegments = 4,
                },
                MaterialOverride = mat,
                Position = new Vector3(0f, 0.06f + 0.18f * i, 0f),
                Scale = new Vector3(1f, 0.35f, 1f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            root.AddChild(ring);

            if (ring.IsInsideTree())
            {
                // Colour pulse, staggered per ring so the band seems to climb.
                var tween = ring.CreateTween().SetLoops();
                if (i > 0)
                    tween.TweenInterval(pulse * 0.3f * i);
                tween.TweenProperty(mat, "albedo_color", bright, pulse)
                     .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
                tween.TweenProperty(mat, "albedo_color", dim, pulse)
                     .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            }
        }

        // A slow turn: the ground is not still. Faster the deeper the blight.
        if (root.IsInsideTree())
        {
            var spin = root.CreateTween().SetLoops();
            spin.TweenProperty(root, "rotation_degrees:y", 360f, level switch { 1 => 24f, 2 => 16f, _ => 9f })
                .From(0f);
        }
    }

    // ── Landmarks ─────────────────────────────────────────────────────

    /// <summary>Landmark id stamped on this hex, or empty. Mirrors
    /// <see cref="GetBuildingIdAt"/>; the atlas uses both to name what is under
    /// the cursor.</summary>
    public string GetLandmarkIdAt(Vector2I coord) => _landmarkAtHex.GetValueOrDefault(coord, "");

    /// <summary>
    /// Stamp landmarks from <see cref="CampusLandmarkRegistry"/> onto the grid: state
    /// tint on the tile plus a billboarded name label. Ported from the retired
    /// 2D CampusHexGrid.LoadLandmarks (858054d); that name is history, not a live
    /// collaborator. All three of its rules are preserved:
    /// clear before restamping, buildings win, and a missing hex is an error rather
    /// than a crash.
    ///
    /// MUST be called after <see cref="LoadFromSave"/>: it reads _buildingAtHex, which
    /// LoadFromSave populates. Safe to call repeatedly: each stamped tile has its
    /// terrain visual reapplied before the tint, so tints never compound.
    ///
    /// <paramref name="hasFlag"/> reads player flag state to derive each landmark's
    /// current phase (ruined / active / restored).
    /// </summary>
    public void LoadLandmarks(System.Func<string, bool> hasFlag)
    {
        // ── Clear: restore the terrain visual on every previously stamped hex, so a
        //    refresh after a narrative beat is clean rather than additive.
        foreach (var coord in _landmarkAtHex.Keys)
        {
            if (!Tiles.TryGetValue(coord, out var stale))
                continue;
            ApplyVisualToTile(stale);          // inherited; resets albedo to terrain
            stale.TileView?.ClearPoiLabel();
            // Drop the stale placeholder massing too (see the stamp below) so a
            // narrative-beat refresh never stacks two meshes on one hex.
            if (stale.TileView?.GetNodeOrNull(BuildingMeshLibrary.InstanceName) is Node staleMesh)
                staleMesh.QueueFree();
        }
        foreach (var node in _wakeProps)
            if (IsInstanceValid(node)) node.QueueFree();
        _wakeProps.Clear();
        _landmarkAtHex.Clear();
        _landmarkStateAtHex.Clear();

        // C2: site the Ceremony Hall on a free hex beside the belfry before stamping.
        CampusLandmarkRegistry.SiteCeremonyHall((q, r) =>
        {
            var at = new Vector2I(q, r);
            return Tiles.ContainsKey(at) && string.IsNullOrEmpty(_buildingAtHex.GetValueOrDefault(at, ""));
        });

        foreach (var lm in CampusLandmarkRegistry.All)
        {
            var coord = new Vector2I(lm.Q, lm.R);

            if (!Tiles.TryGetValue(coord, out var tile))
            {
                // Canary: authored landmark coordinates and CampusMapSaveData.GenerateDefault's
                // radius-5 disc currently agree (docs/campus_landmarks_3d_v1.md §0). If the
                // generator's radius or shape ever changes, this is what tells you.
                GD.PrintErr($"CampusGridManager: landmark '{lm.Id}' at ({lm.Q},{lm.R}) " +
                            "has no matching hex tile.");
                continue;
            }

            // Landmarks don't override buildings: if a building sits here, the
            // building wins visually (the building IS the restoration).
            if (!string.IsNullOrEmpty(_buildingAtHex.GetValueOrDefault(coord, "")))
                continue;

            var state = lm.State(hasFlag);
            _landmarkAtHex[coord] = lm.Id;
            _landmarkStateAtHex[coord] = state;

            // A landmark hex is NOT buildable. Without this the player could site a
            // building on the Belfry, the buildings-win rule above would then skip that
            // landmark on the next load, and its whole restoration arc would vanish from
            // the save: no exception, no log line, no way to notice.
            //
            // Safe to write the mask here because LoadFromSave rebuilds it from the save
            // immediately before every LoadLandmarks call (CampusScreen.LoadCampusGrid is
            // the only call site), so this is never applied twice or left stale.
            _buildableMask[coord] = false;

            // Reapply terrain first so the lerp below always starts from the terrain
            // colour, never from a previous landmark tint.
            ApplyVisualToTile(tile);

            Color tint = state switch
            {
                CampusLandmarkData.LandmarkState.Active => UITheme.LandmarkTintActive,
                CampusLandmarkData.LandmarkState.Restored => UITheme.LandmarkTintRestored,
                _ => UITheme.LandmarkTintRuined,
            };

            if (tile.TileView != null)
            {
                // Lerp rather than replace, the same technique ApplyVisualToTile uses for
                // the spawn-side tints, so a landmark still reads as its ground type.
                tile.TileView.SetBaseColor(
                    tile.TileView.BaseColor.Lerp(tint, UITheme.LandmarkTintStrength));
                // The full name, not an abbreviation: "The Belfry" reads; "BL" needs a
                // legend the player does not have.
                if (ShowNameLabels)
                    tile.TileView.SetPoiLabel(lm.DisplayName, tint, UITheme.Label3DPlaceName, below: true);

                // Placeholder massing (2026-08-19): landmarks get the same convention-scene
                // treatment as buildings: Scenes/Campus/Buildings/{landmarkId}.tscn, tier
                // group driven by the restoration phase (ruined→T1, active→T2, restored→T3),
                // so a landmark visibly grows as its arc advances. Null-safe: no scene on
                // disk keeps today's tint+label rendering.
                if (tile.TileView.GetNodeOrNull(BuildingMeshLibrary.InstanceName) is Node oldMesh)
                    oldMesh.QueueFree();
                int meshTier = state switch
                {
                    CampusLandmarkData.LandmarkState.Restored => 3,
                    CampusLandmarkData.LandmarkState.Active => 2,
                    _ => 1,
                };
                var lmMesh = BuildingMeshLibrary.TryInstantiate(lm.Id, meshTier, 0);
                if (lmMesh != null)
                    tile.TileView.AddChild(lmMesh);
            }
        }
        DressWokenAcademy(hasFlag);
        DressHonors(SaveManager.ActiveSave);
    }

    /// <summary>The table and lamps of the restored academy, to take away on the next restamp.</summary>
    private readonly List<Node> _wakeProps = new();

    /// <summary>All six landmarks restored (docs/eternal_academy_v1.md section 14): a lamp at each, and the
    /// table on the open tile nearest the middle of the campus.</summary>
    private void DressWokenAcademy(System.Func<string, bool> hasFlag)
    {
        foreach (string id in CampusLandmarkServices.Six)
            if (!hasFlag(CampusLandmarkRegistry.Get(id).RestoredFlag))
                return;

        TileData best = null;
        foreach (var (coord, tile) in Tiles)
        {
            if (tile.TileView == null) continue;
            if (System.Array.IndexOf(CampusLandmarkServices.Six, _landmarkAtHex.GetValueOrDefault(coord, "")) >= 0)
            {
                CampusCourtyard.Light(tile.TileView);
                _wakeProps.Add(tile.TileView.GetNode(CampusCourtyard.LampName));
            }
            bool open = _buildableMask.GetValueOrDefault(coord) && _buildingAtHex.GetValueOrDefault(coord, "") == ""
                        && tile.IsWalkable;
            if (open && (best == null || NearerMiddle(coord, best.Axial)))
                best = tile;
        }
        if (best != null)
        {
            CampusCourtyard.SetTable(best.TileView, ShowNameLabels);
            _wakeProps.Add(best.TileView.GetNode(CampusCourtyard.TableName));
        }
    }

    /// <summary>The plinths outside the tiles, the honors at the halls, the last tablets and the strips
    /// between connected places (docs/eternal_academy_v1.md section 16). Taken away with the lamps.</summary>
    private void DressHonors(GuildSaveData save)
    {
        if (save?.Cycle == null || !Tiles.TryGetValue(Vector2I.Zero, out _))
            return;
        for (int i = 0; i < CampusHonors.Shards.Length; i++)
        {
            Vector2I way = CampusGrounds.Way(i);
            int last = 0;
            for (int step = 1; step <= 40; step++)
                if (Tiles.ContainsKey(way * step)) last = step;
            var plinth = CampusMonuments.Plinth(CampusHonors.Shards[i], Pinnacles.Has(save, CampusHonors.Shards[i]), ShowNameLabels);
            Vector3 at = AxialToWorld(way * (last + 1));
            at.Y = Tiles[way * last].TileView?.Position.Y ?? 0f;
            plinth.Position = at;
            AddChild(plinth);
            _wakeProps.Add(plinth);
        }
        foreach (var h in CampusHonors.All(save))
            if (h.Building != "" && CampusBuildings.Find(save, h.Building) is { IsPlaced: true, Tier: > 0 } home)
                Dress(new Vector2I(home.Q, home.R), CampusMonuments.Honor(h));
        int ended = save.Ledger.LoopHistory?.Count ?? 0;
        if (ended > 0 && CampusBuildings.Find(save, Charters.GrandHallId) is { IsPlaced: true, Tier: > 0 } hall)
            Dress(new Vector2I(hall.Q, hall.R), CampusMonuments.Tablets(ended));
        foreach (var d in CampusLinks.All)
        {
            if (!CampusLinks.IsActive(save, d.Id))
                continue;
            var a = CampusLinks.Ground(save, d.A);
            var b = CampusLinks.Ground(save, d.B);
            if (a.Count == 0 || b.Count == 0 || Tiles.GetValueOrDefault(a[0])?.TileView is not { } from || Tiles.GetValueOrDefault(b[0])?.TileView is not { } to)
                continue;
            var strip = CampusMonuments.Strip(from.Position, to.Position, CampusLinks.AsleepReason(save, d) == null);
            AddChild(strip);
            _wakeProps.Add(strip);
        }
    }

    private void Dress(Vector2I coord, Node3D prop)
    {
        if (Tiles.GetValueOrDefault(coord)?.TileView is not { } tile)
        {
            prop.Free();
            return;
        }
        tile.AddChild(prop);
        _wakeProps.Add(prop);
    }

    private bool NearerMiddle(Vector2I a, Vector2I b)
    {
        int da = Distance(a, Vector2I.Zero), db = Distance(b, Vector2I.Zero);
        return da != db ? da < db : a.X != b.X ? a.X < b.X : a.Y < b.Y;
    }

    private void ClearTiles()
    {
        foreach (var tile in Tiles.Values)
            tile.TileView?.QueueFree();
        Tiles.Clear();
        _buildableMask.Clear();
        _buildingAtHex.Clear();
        _corruptionAt.Clear();
        _groundColorAt.Clear();
        _stainedAt.Clear();
        _tintedOver.Clear();
        _landmarkAtHex.Clear();
        _landmarkStateAtHex.Clear();
    }

    /// <summary>Maps CampusTileSaveData.Ground to a combat TileTerrainType. Colour now
    /// comes entirely from the inherited ApplyVisualToTile (combat's own palette);
    /// see the class-level note on the Path/Plaza-both-read-as-Stone trade-off.</summary>
    private static TileTerrainType GroundToTerrain(string ground) => ground switch
    {
        "Path" => TileTerrainType.Stone,
        "Plaza" => TileTerrainType.Stone,
        "Pond" => TileTerrainType.Water,
        "Grove" => TileTerrainType.Forest,
        "Rubble" => TileTerrainType.Stone,
        _ => TileTerrainType.Grass, // Lawn
    };

    // ── Building footprints ───────────────────────────────────────────

    private static Vector2I RotateOffset(HexOffset offset, int steps)
    {
        int x = offset.Q, z = offset.R, y = -x - z;
        steps = ((steps % 6) + 6) % 6;
        for (int i = 0; i < steps; i++)
        {
            int nx = -z, ny = -x, nz = -y;
            x = nx; y = ny; z = nz;
        }
        return new Vector2I(x, z);
    }

    public static List<Vector2I> GetFootprintHexes(Building template, Vector2I anchor, int rotation)
    {
        var footprint = (template?.Footprint != null && template.Footprint.Count > 0)
            ? template.Footprint
            : new List<HexOffset> { new HexOffset { Q = 0, R = 0 } };

        var result = new List<Vector2I>(footprint.Count);
        foreach (var offset in footprint)
            result.Add(anchor + RotateOffset(offset, rotation));
        return result;
    }

    /// <summary>Placeholder occupancy tint on top of the tile's real terrain colour,
    /// a campus-only concept (combat has no notion of "a building is here" baked into
    /// ApplyVisualToTile), so this stays a direct SetBaseColor call rather than trying
    /// to route it through the inherited visual method.</summary>
    private static readonly Color BuildingTint = new Color(0.55f, 0.4f, 0.6f);

    /// <summary>CampusTileSaveData.Corruption per hex, captured at load so a
    /// building stamped later still shows the ground it stands on.</summary>
    private readonly Dictionary<Vector2I, int> _corruptionAt = new();

    /// <summary>A colour stained toward the blight tint by corruption level (1-3).</summary>
    private static Color BlightStain(Color baseColor, int level)
        => baseColor.Lerp(UITheme.CampusBlightTint, Mathf.Clamp(level, 0, 3) switch
        {
            1 => 0.35f,
            2 => 0.6f,
            3 => 0.85f,
            _ => 0f,
        });

    private void StampBuilding(string buildingId, Vector2I anchor, List<Vector2I> footprintHexes,
        int tier = 1, int rotation = 0)
    {
        foreach (var coord in footprintHexes)
        {
            if (!Tiles.TryGetValue(coord, out var tile))
                continue;

            tile.IsBlocked = true;          // footprint is solid; units path around it
            tile.BlocksLineOfSight = true;  // and ranged/targeting treats it as solid
            tile.ObstacleKind = "building:" + buildingId;

            _buildingAtHex[coord] = buildingId;
            int blight = _corruptionAt.GetValueOrDefault(coord, 0);
            tile.TileView?.SetBaseColor(blight > 0 ? BlightStain(BuildingTint, blight) : BuildingTint);
        }

        // ── Name label ────────────────────────────────────────────────────
        // On the ANCHOR hex only. Labelling every footprint hex would print "Teleport
        // Sigil" seven times across its 7-hex footprint.
        //
        // The models are simple shapes, so the name is still what tells a new player which
        // building is which. Colour carries the second half of the message: cyan means the building is
        // a door to a system, grey means it only grants passive bonuses.
        var template = BuildingDatabase.GetTemplate(buildingId);
        if (template != null && Tiles.TryGetValue(anchor, out var anchorTile))
        {
            bool isDoor = !string.IsNullOrEmpty(template.HostsSystem);
            if (ShowNameLabels)
                anchorTile.TileView?.SetPoiLabel(
                    template.EffectiveMapLabel,
                    isDoor ? UITheme.BuildingLabelDoor : UITheme.BuildingLabelPlain,
                    UITheme.Label3DPlaceName, below: true);

            // ── Building mesh (2026-08-13) ─────────────────────────────────
            // Convention scene on the ANCHOR tile, tier group visible per the
            // save's tier, rotated with the footprint. Replaces any previous
            // instance (in-place re-stamp after an upgrade); no authored
            // scene → the tint + label above remain the rendering, as today.
            if (anchorTile.TileView != null)
            {
                if (anchorTile.TileView.GetNodeOrNull(BuildingMeshLibrary.InstanceName) is Node old)
                    old.QueueFree();

                // A project that is paid in full stands as the next tier, without its crown.
                var save = SaveManager.ActiveSave;
                var project = CampusProjects.NextFor(save, buildingId);
                float share = project == null ? 0f : CampusProjects.PaidShare(save, project);
                var mesh = share >= 1f ? BuildingMeshLibrary.TryInstantiate(buildingId, project.TargetTier, rotation, shell: true)
                                       : BuildingMeshLibrary.TryInstantiate(buildingId, tier, rotation);
                if (mesh != null)
                    anchorTile.TileView.AddChild(mesh);

                // Scaffolding, while the next tier's project is being paid for.
                if (anchorTile.TileView.GetNodeOrNull(CampusScaffold.InstanceName) is Node oldScaffold)
                    oldScaffold.Free();
                if (CampusScaffold.Build(share) is { } scaffold)
                    anchorTile.TileView.AddChild(scaffold);
            }
        }
    }

    // ── Placement (drag-and-drop target) ─────────────────────────────

    /// <summary>True when the building may stand there (PlacementRefusal has nothing to say).
    /// Read-only, no side effects.</summary>
    public bool CanPlaceBuilding(Building template, Vector2I anchor, int rotation)
        => PlacementRefusal(template, anchor, rotation) == null;

    private const string DoesNotFitText = "It does not fit there. Turn the footprint, or pick more open ground.";

    /// <summary>Why this building cannot stand there, or null: every hex of the footprint has to exist, be
    /// buildable and hold nothing but the building itself. Landmarks stand on ground that is not
    /// buildable. Halls may stand wall to wall (ruled 2026-12-30).</summary>
    public string PlacementRefusal(Building template, Vector2I anchor, int rotation)
    {
        var hexes = GetFootprintHexes(template, anchor, rotation);
        foreach (var coord in hexes)
        {
            string here = _buildingAtHex.GetValueOrDefault(coord, "");
            if (!Tiles.ContainsKey(coord) || !_buildableMask.GetValueOrDefault(coord) || here != "" && here != template?.Id)
                return DoesNotFitText;
        }
        return null;
    }

    /// <summary>Move a standing building, with its tiers, damage and project. The corruption of the ground
    /// stays where it is. The caller saves and loads the grid again. Returns false, with nothing changed,
    /// when it may not move or may not stand there.</summary>
    public bool MoveBuilding(GuildSaveData save, string buildingId, Vector2I anchor, int rotation)
    {
        var template = BuildingDatabase.GetTemplate(buildingId);
        if (CampusGrounds.CannotMoveReason(save, buildingId) != null || PlacementRefusal(template, anchor, rotation) != null)
            return false;
        var b = CampusBuildings.Find(save, buildingId);
        b.Q = anchor.X;
        b.R = anchor.Y;
        b.Rotation = rotation;
        CampusBlight.Recompute(save);   // the ground it now stands on decides its blight
        SaveManager.MarkDirty();
        return true;
    }

    /// <summary>Validates and commits placement, mutating the matching BuildingSaveData
    /// (Q/R/Rotation/IsPlaced) in the list the caller passes. Returns false with no
    /// side effects if CanPlaceBuilding fails or the building isn't found / already
    /// placed.</summary>
    public bool PlaceBuilding(string buildingId, Vector2I anchor, int rotation, List<BuildingSaveData> buildings)
    {
        BuildingSaveData target = null;
        foreach (var b in buildings)
        {
            if (b.Id == buildingId) { target = b; break; }
        }
        if (target == null || target.Tier <= 0 || target.IsPlaced)
            return false;

        var template = BuildingDatabase.GetTemplate(buildingId);
        if (!CanPlaceBuilding(template, anchor, rotation))
            return false;

        target.Q = anchor.X;
        target.R = anchor.Y;
        target.Rotation = rotation;
        target.IsPlaced = true;
        // The ground it now stands on decides its blight (§11).
        CampusBlight.Recompute(SaveManager.ActiveSave);

        StampBuilding(buildingId, anchor, GetFootprintHexes(template, anchor, rotation),
                      target.Tier, rotation);
        RefreshBlight();   // its ground's stain and marker, if the ground is fouled
        return true;
    }

    /// <summary>Resolves any footprint hex back to its building id. Empty string if
    /// the hex is unoccupied or unknown.</summary>
    public string GetBuildingIdAt(Vector2I coord) => _buildingAtHex.GetValueOrDefault(coord, "");

    /// <summary>Resolve a WORLD-space ray to the grid hex it crosses, WITHOUT physics.
    /// The world atlas renders this grid as a small SCALED model on the home tile, and
    /// Godot's physics engine is unreliable against scaled collision shapes (a scaled
    /// StaticBody either mis-registers or is ignored with a warning), so a ray→collider
    /// query there hits only sporadically. This does the pick analytically instead:
    /// intersect the ray with the grid's tile-centre plane, pull the hit into LOCAL space
    /// through this node's own transform (which carries the scale + translation exactly),
    /// then snap to the nearest tile centre in <see cref="AxialToWorld"/> space. Scale- and
    /// translation-proof by construction. Returns false if the ray is parallel to the plane,
    /// points away from it, or the grid is empty.</summary>
    public bool TryPickRay(Vector3 rayOrigin, Vector3 rayDir, out Vector2I coord)
    {
        coord = default;
        if (Tiles.Count == 0 || Mathf.Abs(rayDir.Y) < 1e-6f)
            return false;

        // Per-tile analytic pick, in WORLD space. With contour-follow each tile sits at its OWN
        // height (ChildTopWorldY), so a single shared plane no longer works: intersect the ray
        // with EACH tile's own top plane and keep the tile whose hit lands nearest its own centre.
        // The plane is lifted by the label height because the player aims at the billboarded name
        // label, which floats Label3DPoiHeight above the tile; intersecting the LABEL plane
        // recovers the tile centre exactly at any camera pitch (see the 2026-08-10 pick-offset
        // fix). Working in world space via TileView.GlobalPosition folds in the grid's 1/3 scale
        // + translation exactly, so this is scale- and contour-proof. A hit is only accepted
        // within a hex circumradius (world units) of the nearest centre, rejecting the gaps and
        // the locked preview flowers (not in Tiles).
        float labelLift = UITheme.Label3DPoiHeight * GlobalTransform.Basis.Y.Length();
        float worldHexR = HexRadius * GlobalTransform.Basis.X.Length();
        float reach = worldHexR * 1.15f;
        float best = reach * reach;
        bool found = false;
        foreach (var kv in Tiles)
        {
            var view = kv.Value.TileView;
            if (view == null) continue;
            Vector3 c = view.GlobalPosition;             // tile top-centre in world (incl. contour Y)

            // TWO candidate aim planes per tile (2026-08-19 pick-offset fix): the tile
            // SURFACE and the LABEL plane. The label-plane-only version (2026-08-10) was
            // right when every click aimed at a floating name from a fixed steep pitch,
            // but the free city camera made surface/building clicks read with a
            // camera-dependent parallax: the lifted plane's hit lands a hex TOWARD the
            // camera, worse the shallower the pitch. Testing both planes and keeping the
            // hit nearest its own tile centre serves both aims exactly.
            for (int plane = 0; plane < 2; plane++)
            {
                float planeY = plane == 0 ? c.Y : c.Y + labelLift;
                float t = (planeY - rayOrigin.Y) / rayDir.Y;
                if (t < 0f) continue;
                Vector3 hit = rayOrigin + rayDir * t;
                float d = new Vector2(c.X - hit.X, c.Z - hit.Z).LengthSquared();
                if (d < best) { best = d; coord = kv.Key; found = true; }
            }
        }
        return found;
    }

    // ── Contour-follow (per-child terrain height) ────────────────────────

    /// <summary>Optional height provider: maps a child coord to the WORLD-space top Y its tile
    /// should sit at, so the campus follows the terrain contour (each district on its strategic
    /// tile's height) instead of a flat pad. Null = flat (every child at the node's own height).
    /// Set on the grid BEFORE <see cref="LoadFromSave"/> / <see cref="BuildDistrictPreview"/>.</summary>
    public System.Func<Vector2I, float> ChildTopWorldY;

    /// <summary>Fit a prepared grid to the terrain now visible under it.</summary>
    internal void RefreshSceneryContour()
    {
        foreach (var (coord, tile) in Tiles)
            ApplyChildContour(tile.TileView, coord);
    }

    /// <summary>Convert the provider's world height to the grid's local scale.</summary>
    private void ApplyChildContour(Node3D node, Vector2I coord)
    {
        if (ChildTopWorldY == null || node == null) return;
        float scaleY = GlobalTransform.Basis.Y.Length();
        if (scaleY <= 0.0001f) return;
        var p = node.Position;
        p.Y = (ChildTopWorldY(coord) - GlobalPosition.Y) / scaleY;
        node.Position = p;
    }

    // ── Annexable-district preview (city view) ───────────────────────────

    private Node3D _previewParent;
    private readonly Dictionary<Vector2I, HexTile> _previewTiles = new();       // child coord → preview node
    private readonly Dictionary<Vector2I, Vector2I> _previewDistrictOf = new();  // child coord → owning district

    /// <summary>Render the given LOCKED districts as dimmed 7-hex flowers around the built campus,
    /// the "room to grow" the player can annex. Uses the SAME HexTile pipeline and
    /// <see cref="AxialToWorld"/> as the real tiles (so they tessellate + contour seamlessly), but
    /// they are NOT added to <see cref="HexGridManager.Tiles"/>; instead they're tracked in a
    /// private map so <see cref="TryPickPreviewDistrict"/> can resolve a click back to its district
    /// without making them buildable.</summary>
    public void BuildDistrictPreview(System.Collections.Generic.IEnumerable<Vector2I> districts, Color lockedColor)
    {
        ClearSurroundingPreview();
        if (HexTileScene3D == null || districts == null) return;
        _previewParent = new Node3D { Name = "AnnexablePreview" };
        AddChild(_previewParent);

        foreach (var d in districts)
        {
            var (cq, cr) = CampusMapSaveData.DistrictCentre(d.X, d.Y);
            foreach (var (q, r) in CampusMapSaveData.FlowerTiles(cq, cr))
            {
                var coord = new Vector2I(q, r);
                if (Tiles.ContainsKey(coord) || _previewTiles.ContainsKey(coord))
                    continue;   // a real tile, or a cell already laid by an adjacent preview district

                var node = HexTileScene3D.Instantiate<HexTile>();
                node.Position = AxialToWorld(coord);
                node.Axial = coord;
                if (TileVisualShrink != 1f)
                    node.Scale = Vector3.One * TileVisualShrink;
                _previewParent.AddChild(node);   // _Ready runs here, material ready for the calls below
                node.SetHeight(0);
                node.SetBaseColor(lockedColor);
                ApplyChildContour(node, coord);   // contour-follow: nestle on its locked tile, not float
                _previewTiles[coord] = node;
                _previewDistrictOf[coord] = d;
            }
        }
    }

    public void ClearSurroundingPreview()
    {
        if (_previewParent != null) { _previewParent.QueueFree(); _previewParent = null; }
        _previewTiles.Clear();
        _previewDistrictOf.Clear();
    }

    /// <summary>Show or hide the annexable preview without rebuilding it. A no-op when no preview
    /// has been built (the host toggles it with "annex mode").</summary>
    public void SetSurroundingPreviewVisible(bool visible)
    {
        if (_previewParent != null) _previewParent.Visible = visible;
    }

    /// <summary>Explore fog (Phase 3): dim the flower tiles of UNREVEALED districts and restore the
    /// normal terrain colour on revealed ones. <paramref name="isRevealed"/> tests a child coord's
    /// owning district. Cheap re-tint over the loaded tiles; call whenever the revealed set changes.</summary>
    /// <summary>Footprint preview (2026-08-13): tint a set of hexes (e.g. a
    /// building's would-be footprint) a flat colour. Restore with
    /// <see cref="RestoreHexVisuals"/>. Hexes not on the grid are skipped;
    /// an off-grid footprint simply shows fewer tinted tiles, which is
    /// itself the "doesn't fit" signal.</summary>
    public void TintHexes(List<Vector2I> hexes, Color color)
    {
        if (hexes == null) return;
        foreach (var h in hexes)
            if (Tiles.TryGetValue(h, out var tile) && tile.TileView != null)
            {
                _tintedOver.TryAdd(h, tile.TileView.BaseColor);
                tile.TileView.SetBaseColor(color);
            }
    }

    /// <summary>What each previewed hex looked like, so a building's or a landmark's ground gets its own
    /// colour back.</summary>
    private readonly Dictionary<Vector2I, Color> _tintedOver = new();

    /// <summary>Undo <see cref="TintHexes"/>: gives each hex back the colour it had.</summary>
    public void RestoreHexVisuals(List<Vector2I> hexes)
    {
        if (hexes == null) return;
        foreach (var h in hexes)
            if (_tintedOver.Remove(h, out Color was) && Tiles.TryGetValue(h, out var tile))
                tile.TileView?.SetBaseColor(was);
    }

    public void ApplyDistrictFog(System.Func<Vector2I, bool> isRevealed, Color fogColor)
    {
        if (isRevealed == null) return;
        foreach (var kv in Tiles)
        {
            var view = kv.Value.TileView;
            if (view == null) continue;
            if (isRevealed(kv.Key))
                ApplyVisualToTile(kv.Value);          // inherited; restores the real terrain colour
            else
                view.SetBaseColor(fogColor);
        }
    }

    /// <summary>Resolve a WORLD-space ray to the DISTRICT of the preview flower it crosses, so a
    /// click in annex mode buys that district. Same per-tile world-space analytic pick as
    /// <see cref="TryPickRay"/> (contour- and scale-proof), but over the preview flowers, and
    /// with NO label lift, since these tiles carry no name label: the player aims at the flower
    /// itself. Returns false when the ray misses every preview flower.</summary>
    public bool TryPickPreviewDistrict(Vector3 rayOrigin, Vector3 rayDir, out Vector2I district)
    {
        district = default;
        if (_previewTiles.Count == 0 || Mathf.Abs(rayDir.Y) < 1e-6f)
            return false;
        float worldHexR = HexRadius * GlobalTransform.Basis.X.Length();
        float reach = worldHexR * 1.15f;
        float best = reach * reach;
        bool found = false;
        foreach (var kv in _previewTiles)
        {
            var view = kv.Value;
            if (view == null) continue;
            Vector3 c = view.GlobalPosition;
            float t = (c.Y - rayOrigin.Y) / rayDir.Y;
            if (t < 0f) continue;
            Vector3 hit = rayOrigin + rayDir * t;
            float d = new Vector2(c.X - hit.X, c.Z - hit.Z).LengthSquared();
            if (d < best) { best = d; district = _previewDistrictOf[kv.Key]; found = true; }
        }
        return found;
    }
}
