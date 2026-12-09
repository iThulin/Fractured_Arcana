using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// HexGridManager.Recipes.cs  (partial of HexGridManager)
//
// Purpose:        Executes JSON-authored map recipes. When MapRecipeId
//                 is set and resolves, the recipe drives shape, base
//                 terrain palette, features (by phase), and atmosphere,
//                 replacing the enum theme/layout path. The feature
//                 dispatch maps recipe feature names to the C# builders
//                 in HexGridManager.Features.cs.
// Layer:          System (generation)
// Collaborators:  MapRecipe / MapRecipeRegistry (data),
//                 HexGridManager.Features (builders), MapField (palette)
// ============================================================

public partial class HexGridManager : Node3D
{
    private MapRecipe _activeRecipe;

    /// <summary>v1.2 §9: the overworld terrain name of the fight, set by CombatManager
    /// before GenerateMap. When the resolved recipe carries a skin under this key, the
    /// active recipe is that recipe dressed in the skin. Empty = no skin.</summary>
    public string SkinKey = "";

    /// <summary>Resolves MapRecipeId → recipe and copies its shape into the existing shape exports so GenerateBaseGrid is unchanged. Null recipe = enum path.</summary>
    private void ResolveRecipe()
    {
        _activeRecipe = null;

        if (string.IsNullOrEmpty(MapRecipeId))
            return;

        MapRecipeRegistry.EnsureLoaded();
        _activeRecipe = MapRecipeRegistry.Get(MapRecipeId);

        if (_activeRecipe == null)
        {
            GD.PushWarning($"[MapRecipe] '{MapRecipeId}' not found; falling back to enum theme/layout.");
            return;
        }

        if (!string.IsNullOrEmpty(SkinKey) && _activeRecipe.Skins.TryGetValue(SkinKey, out var skin))
        {
            _activeRecipe = _activeRecipe.WithSkin(skin);
            GD.Print($"[MapRecipe] '{MapRecipeId}' dressed in skin '{SkinKey}'.");
        }

        if (_activeRecipe.Shape is ShapeSpec s)
        {
            Shape = s.Type;
            if (s.Width > 0) GridWidth = s.Width;
            if (s.Height > 0) GridHeight = s.Height;
            if (s.Radius > 0) MapRadius = s.Radius;
            BlobErosion = s.Erosion;
        }
        ApplyBoardGrow();   // C2: a reach fight plays on a larger board (HexGridManager.Reach.cs)
    }

    /// <summary>Builds a MapField using the recipe's base-terrain params, falling back to MapField defaults where unset.</summary>
    private MapField BuildFieldFromRecipe(MapRecipe r)
    {
        int fieldSeed = (int)_rng.Randi();
        var f = new MapField(fieldSeed);

        if (r.BaseTerrain is BaseTerrainSpec b)
        {
            if (b.ElevationFrequency > 0f) f.ElevationFrequency = b.ElevationFrequency;
            if (b.MoistureFrequency > 0f) f.MoistureFrequency = b.MoistureFrequency;
            if (b.DetailWeight >= 0f) f.DetailWeight = b.DetailWeight;
            if (b.MaxHeightStep != 0) f.MaxHeightStep = b.MaxHeightStep;
            if (b.MinHeightStep != 0) f.MinHeightStep = b.MinHeightStep;
            if (b.Flat)
            {
                // "flat": every tile at step 0. The height steps' 0 means "default", so a
                // recipe that wrote 0 and 0 for flat got the field's -2..3 hills.
                f.MaxHeightStep = 0;
                f.MinHeightStep = 0;
            }
        }

        return f;
    }

    /// <summary>Runs every feature op tagged with the given phase ("skeleton" pre-spawn, "accent" post-spawn).</summary>
    // ── E4: map-event runtime operations ────────────────────────
    // ── E3: map objects the map_object op records for CombatManager to spawn post-gen ──
    public readonly System.Collections.Generic.List<(Vector2I coord, string kind, int count)> PendingMapObjects = new();

    private static readonly System.Collections.Generic.List<MapEventDef> _noMapEvents = new();

    /// <summary>battlefield_variety_v1.1 §7: per-fight pressure add-ons (an arrival
    /// from a named edge, with or without a lever) rolled by BattlefieldRoster and
    /// handed to the grid after generation. Fresh objects each fight, so the shared-def
    /// ResetRuntime concern does not apply. Empty = nothing injected.</summary>
    public readonly System.Collections.Generic.List<MapEventDef> InjectedMapEvents = new();

    /// <summary>The active recipe's scheduled map events (E4) plus any injected
    /// add-ons, the debug injector and the overworld weather. Empty on the enum path.</summary>
    public System.Collections.Generic.IReadOnlyList<MapEventDef> ActiveMapEvents
    {
        get
        {
            var baseList = _activeRecipe?.MapEvents ?? _noMapEvents;
            var dbg = BuildDebugMapEvent();
            var wx = BuildWeatherMapEvent();
            if (dbg == null && wx == null && InjectedMapEvents.Count == 0)
                return baseList;
            var merged = new System.Collections.Generic.List<MapEventDef>(baseList);
            merged.AddRange(InjectedMapEvents);
            if (dbg != null) merged.Add(dbg);
            if (wx != null) merged.Add(wx);
            return merged;
        }
    }

    /// <summary>Mobile Fortress W3: when the sortie deployed into a fight under
    /// weather, the battlefield inherits a matching recurring weather_turns hazard
    /// (storm=lightning, snow=ice, rain=rising water). Reads the weather the
    /// overworld stashed on the router; null when the fight had no weather (or is
    /// a non-overworld combat, which clears SavedWeather on finish). Fires round 2,
    /// telegraphed 1 ahead, then every 3 rounds: present but not overwhelming.</summary>
    private static MapEventDef BuildWeatherMapEvent()
    {
        var router = EncounterRouter.Instance;
        if (router == null)
            return null;
        string param = WeatherCatalog.Def(router.SavedWeather).CombatHazard;
        if (string.IsNullOrEmpty(param))
            return null;

        var raw = new Godot.Collections.Dictionary();
        raw["weather"] = param;
        raw["per_patch"] = param == "snow" ? 2 : 1;
        raw["announce"] = $"the {WeatherCatalog.Name(router.SavedWeather).ToLower()} reaches the field";
        return new MapEventDef { Kind = "weather_turns", Round = 2, Telegraph = 1, RepeatEvery = 3, Raw = raw };
    }

    /// <summary>CombatDebugLauncher hook: when PlayerSession.DebugMapEventKind is set,
    /// synthesize a recurring MapEventDef so E4 events can be watched on any map. Fires
    /// round 2, telegraphed 1 ahead, then every 2 rounds. Null when no debug kind set.</summary>
    private static MapEventDef BuildDebugMapEvent()
    {
        string kind = PlayerSession.DebugMapEventKind;
        if (string.IsNullOrEmpty(kind))
            return null;
        var raw = new Godot.Collections.Dictionary();
        raw["element"] = PlayerSession.DebugMapEventElement ?? "fire";
        raw["at"] = "midpoint";
        raw["radius"] = kind.StartsWith("ground_") ? 1 : 4;   // ground_collapses/rises/sinks stay small
        raw["into"] = "rubble";                             // debug collapse -> difficult terrain, not water
        raw["steps"] = 1;
        raw["per_patch"] = 1;
        raw["announce"] = $"[debug] {kind}";
        return new MapEventDef { Kind = kind, Round = 2, Telegraph = 1, RepeatEvery = 2, Raw = raw };
    }

    /// <summary>Midpoint of the spawn anchors, the contested centre most events aim at.</summary>
    public Vector2I RecipeMidpoint => GetMidpoint(PlayerLayoutAnchor, EnemyLayoutAnchor);
    public Vector2I RecipeCenter => _centerCoord;

    private static bool EventWritable(TileData t) =>
        t != null && t.IsWalkable && !t.IsBlocked && t.TerrainType != TileTerrainType.Water;

    /// <summary>hazard_patch: write `element` onto every writable tile within `radius` of `center`.</summary>
    public int MapEventImbuePatch(Vector2I center, int radius, TileElementType element)
    {
        int n = 0;
        foreach (var kv in Tiles)
        {
            if (Distance(center, kv.Key) > radius) continue;
            if (!EventWritable(kv.Value)) continue;
            TileEntryReactions.ImbueTile(kv.Value, element);
            n++;
        }
        return n;
    }

    /// <summary>ring_closes: imbue the hex ring at exactly `ringRadius` from `center`.</summary>
    public int MapEventImbueRing(Vector2I center, int ringRadius, TileElementType element)
    {
        int n = 0;
        foreach (var kv in Tiles)
        {
            if (Distance(center, kv.Key) != ringRadius) continue;
            if (!EventWritable(kv.Value)) continue;
            TileEntryReactions.ImbueTile(kv.Value, element);
            n++;
        }
        return n;
    }

    /// <summary>hazard_spreads: each existing `element` tile spreads to up to `perPatch`
    /// adjacent writable non-element tiles. Deterministic (lowest axial first), with no
    /// boundary RNG, so replays and saves stay honest. Targets are collected before any
    /// write so a tile imbued this tick can't seed further spread until next tick.</summary>
    public int MapEventSpreadElement(TileElementType element, int perPatch)
    {
        var targets = new System.Collections.Generic.HashSet<Vector2I>();
        foreach (var kv in Tiles)
        {
            if (kv.Value?.ElementType != element) continue;
            int added = 0;
            foreach (var nb in GetNeighbors(kv.Key))
            {
                if (added >= perPatch) break;
                var t = GetTile(nb);
                if (!EventWritable(t) || t.ElementType == element) continue;
                if (targets.Add(nb)) added++;
            }
        }
        var ordered = new System.Collections.Generic.List<Vector2I>(targets);
        ordered.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
        foreach (var c in ordered) TileEntryReactions.ImbueTile(GetTile(c), element);
        return ordered.Count;
    }

    private void RunRecipeFeatures(MapRecipe r, string phase)
    {
        // E3: reset the placement list at the first phase of each (re)generation.
        if (phase == "skeleton")
        {
            PendingMapObjects.Clear();
            BuildingStamps.Clear();
            ClearPlacedStructures();   // place kits (HexGridManager.PlaceKits.cs)
        }
        if (r?.Features == null)
            return;

        foreach (var op in r.Features)
        {
            string p = string.IsNullOrEmpty(op.Phase) ? "accent" : op.Phase;
            if (p != phase)
                continue;

            if (op.Chance < 1f && _rng.Randf() > op.Chance)
                continue;

            ExecuteFeature(op);
        }
    }

    /// <summary>Maps a recipe feature name to a builder call, resolving its parameters.</summary>
    private void ExecuteFeature(FeatureOp op)
    {
        switch (op.Feature)
        {
            case "lake":
                CarveLake(CoordFromOp(op, "at", _centerCoord), Roll(op, "radius", 2, 3), Roll(op, "depth", 1, 2));
                break;

            case "river":
                CarveRiver(CoordFromOp(op, "from", PickHighTile()), Roll(op, "length", 10, 14), Roll(op, "width", 0, 1));
                break;

            case "stream":
                CarveStream(CoordFromOp(op, "from", PickHighTile()), Roll(op, "length", 6, 9));
                break;

            case "crevice":
                CarveCrevice(CoordFromOp(op, "at", GetRandomCoord()), ResolveDir(op), Roll(op, "length", 4, 6), Roll(op, "depth", 3, 4));
                break;

            case "mountainside":
                RaiseMountainside(Roll(op, "peak", 3, 4));
                break;

            case "meadow":
                PlantMeadow(CoordFromOp(op, "at", _centerCoord), Roll(op, "radius", 2, 3));
                break;

            case "clearing":
                CarveClearing(CoordFromOp(op, "at", _centerCoord), Roll(op, "radius", 2, 2));
                break;

            case "scatter_copses":
                ScatterCopses(Roll(op, "count", 2, 3), Roll(op, "radius", 1, 2));
                break;

            case "rocky_outcrop":
                RockyOutcrop(CoordFromOp(op, "at", GetRandomCoord()), Roll(op, "radius", 1, 2));
                break;

            case "obstacle_cluster":
                PaintObstacleCluster(CoordFromOp(op, "at", GetRandomCoord()), op.GetStr("kind", "rock"), Roll(op, "size", 2, 3));
                break;

            case "height_hill":
                PaintHeightHill(CoordFromOp(op, "at", _centerCoord), Roll(op, "radius", 2, 2), Roll(op, "peak", 2, 2));
                break;

            case "height_basin":
                PaintHeightBasin(CoordFromOp(op, "at", _centerCoord), Roll(op, "radius", 2, 2), Roll(op, "depth", 2, 2));
                break;

            case "carve_lane":
                CarveLane(CoordFromOp(op, "from", PlayerLayoutAnchor), CoordFromOp(op, "to", EnemyLayoutAnchor), Roll(op, "width", 0, 1));
                break;

            case "patch":
                PaintOrganicPatch(CoordFromOp(op, "at", GetRandomCoord()), MapRecipe.ParseTerrain(op.GetStr("terrain", "grass")), Roll(op, "radius", 2, 3));
                break;

            case "element_patch":
                PaintElementPatch(CoordFromOp(op, "at", _centerCoord), MapRecipe.ParseElement(op.GetStr("element", "arcane")), Roll(op, "radius", 1, 2), op.GetFloat("strength", 1f));
                break;

            case "leyline":
                PaintLeyline(CoordFromOp(op, "at", GetRandomCoord()), ResolveDir(op), Roll(op, "length", 6, 10), op.GetFloat("branch", 0.35f));
                break;

            case "obstacle_band":
                // Per-tile density is "fill" (default 0.7). Before 2026-09-02 "chance"
                // did double duty (RunRecipeFeatures skipped the whole op that often,
                // THEN each tile rolled it again), which is why authored bands came out
                // sparse or missing. "chance" now gates the op only, like every other op.
                PaintObstacleBand(CoordFromOp(op, "at", _centerCoord), ResolveDir(op), Roll(op, "length", 4, 6), op.GetStr("kind", "rock"), op.GetFloat("fill", 0.7f));
                break;

            case "cover_line":
                // Default: across the axis (flank direction) at the midpoint. Authors
                // place it with "at": "axis:-2" / "axis:2" for the thirds. NOTE the
                // op-level "chance" gates the WHOLE op (RunRecipeFeatures); per-tile
                // density is "fill", the same as obstacle_band since 2026-09-02.
                PaintCoverLine(
                    CoordFromOp(op, "at", GetMidpoint(PlayerLayoutAnchor, EnemyLayoutAnchor)),
                    op.Has("dir") ? ResolveDir(op) : FlankDirection(),
                    Roll(op, "length", 4, 6),
                    op.GetStr("kind", "low"),
                    op.GetInt("gaps", 1),
                    op.GetFloat("fill", 0.85f));
                break;

            case "height_ridge":
                PaintHeightRidge(CoordFromOp(op, "at", _centerCoord), ResolveDir(op), Roll(op, "length", 5, 7), Roll(op, "height", 1, 2));
                break;

            case "ring":
                PaintRingFeature(CoordFromOp(op, "at", _centerCoord), Roll(op, "radius", 2, 3), RecipeTileApplier(op), op.GetFloat("chance", 1f));
                break;

            case "filled_radius":
                PaintFilledRadius(CoordFromOp(op, "at", _centerCoord), Roll(op, "radius", 2, 3), RecipeTileApplier(op), op.GetFloat("chance", 1f));
                break;

            case "map_object":
                PendingMapObjects.Add((CoordFromOp(op, "at", _centerCoord), op.GetStr("kind", ""), op.GetInt("count", 1)));
                break;

            case "building_stamp":
                // City siege shells (CityBattlemapCompiler). MUST run after any
                // wall obstacle_band ops, because the stamp restores IsWalkable on
                // footprint tiles a band crossed (see HexGridManager.CityStamps).
                PaintBuildingStamp(CoordFromOp(op, "at", _centerCoord), op.GetInt("radius", 2),
                    op.GetStr("building_id", "unknown"), op.GetInt("height", 0));
                break;

            // Place kits (HexGridManager.PlaceKits.cs): the pieces that make a
            // battlefield a particular place. Coords take `<key>_axis` / `<key>_flank`
            // offsets from the usual token (default the board's midpoint).
            case "path":
                PaintPath(KitCoord(op, "from"), KitCoord(op, "to"), op.GetInt("width", 0),
                    MapRecipe.ParseTerrain(op.GetStr("terrain", "sand")));
                break;

            case "structure":
                PaintStructure(KitCoord(op, "at"), ResolveDir(op), op.GetInt("length", 4), op.GetInt("width", 3),
                    op.GetStr("style", "house"));
                break;

            case "edge_walls":
                PaintEdgeWalls(op.GetStr("kind", "cliff"), op.GetInt("rows", 3));
                break;

            case "kit_line":
                PaintCoverLine(KitCoord(op, "at"), op.Has("dir") ? ResolveDir(op) : FlankDirection(),
                    op.GetInt("length", 4), op.GetStr("kind", "low"), op.GetInt("gaps", 1), op.GetFloat("fill", 1f));
                break;

            case "kit_obstacle":
                PaintKitObstacle(KitCoord(op, "at"), op.GetStr("kind", "low"));
                break;

            case "kit_patch":
                PaintOrganicPatch(KitCoord(op, "at"), MapRecipe.ParseTerrain(op.GetStr("terrain", "sand")), op.GetInt("radius", 1));
                break;

            default:
                GD.PushWarning($"[MapRecipe] Unknown feature '{op.Feature}'.");
                break;
        }
    }

    private void ApplyRecipeAtmosphere(AtmosphereSpec a)
    {
        if (ThemeSun != null)
        {
            ThemeSun.LightColor = a.Sun;
            ThemeSun.LightEnergy = a.SunEnergy;
        }

        if (ThemeWorldEnvironment?.Environment is Godot.Environment env)
        {
            env.AmbientLightColor = a.Ambient;
            env.AmbientLightEnergy = a.AmbientEnergy;
            env.FogEnabled = true;
            env.FogLightColor = a.Fog;
            env.FogDensity = a.FogDensity;
        }

        // Outer vista rings + the backdrop plane melt toward this fog colour
        // (see HexGridManager.Vista.cs).
        ApplyHorizon(a.Fog);
    }

    // ── Param resolvers ─────────────────────────────────────────────────────

    private int Roll(FeatureOp op, string key, int defMin, int defMax)
    {
        var (a, b) = op.GetIntRange(key, defMin, defMax);
        return _rng.RandiRange(Math.Min(a, b), Math.Max(a, b));
    }

    private Vector2I CoordFromOp(FeatureOp op, string key, Vector2I fallback) =>
        op.Has(key) ? ResolveCoord(op.GetVariant(key)) : fallback;

    /// <summary>E2.3: midpoint of the anchors, shifted `n` tiles along (or perpendicular
    /// to) the player->enemy axis. Backs the axis:N / flank:N coord tokens.</summary>
    private Vector2I AxisShift(int n, bool perpendicular)
    {
        var mid = GetMidpoint(PlayerLayoutAnchor, EnemyLayoutAnchor);
        int di = _layoutAxis;   // = HexDirection.Pick(anchors) without a deployment; the rolled axis with one
        if (perpendicular) di = (di + 2) % 6;
        return mid + HexDirs[di] * n;
    }

    /// <summary>Public resolver for the recipe coord vocabulary (center, midpoint,
    /// player_anchor, enemy_anchor, axis:N, flank:N, random, high_tile, low_tile,
    /// a literal "q,r", and on castle recipes heart and gangway), so map events
    /// can be placed with the same tokens as features.</summary>
    public Vector2I ResolveRecipeCoord(string token)
        => ResolveCoord(Variant.From(token ?? "center"));

    private Vector2I ResolveCoord(Variant spec)
    {
        if (spec.VariantType == Variant.Type.Array)
        {
            var a = spec.AsGodotArray();
            if (a.Count >= 2)
                return new Vector2I(a[0].AsInt32(), a[1].AsInt32());
        }

        string s = spec.VariantType == Variant.Type.String ? spec.AsString() : "center";

        // castle_defense_v2: a literal "q,r" so a compiler can pin an event to a
        // tile it computed, and the castle's own landmarks.
        var qr = s.Split(',');
        if (qr.Length == 2 && int.TryParse(qr[0].Trim(), out int _q) && int.TryParse(qr[1].Trim(), out int _r))
            return new Vector2I(_q, _r);
        if (s == "heart" && ActiveSiege?.Heart is Vector2I heartAt)
            return heartAt;
        if (s == "gangway" && ActiveSiege?.GateGap != null && ActiveSiege.GateGap.Count > 0)
            return ActiveSiege.GateGap[ActiveSiege.GateGap.Count - 1];

        // E2.3: axis:N shifts the midpoint N tiles along the player->enemy axis
        // (negative = toward the player); flank:N shifts it N tiles perpendicular.
        if (s.StartsWith("axis:") && int.TryParse(s.Substring(5), out int _an))
            return AxisShift(_an, perpendicular: false);
        if (s.StartsWith("flank:") && int.TryParse(s.Substring(6), out int _fn))
            return AxisShift(_fn, perpendicular: true);

        return s switch
        {
            "center" => _centerCoord,
            "midpoint" => GetMidpoint(PlayerLayoutAnchor, EnemyLayoutAnchor),
            "random" => GetRandomCoord(),
            "high_tile" => PickHighTile(),
            "low_tile" => PickLowTile(),
            "player_anchor" => PlayerLayoutAnchor,
            "enemy_anchor" => EnemyLayoutAnchor,
            _ => _centerCoord
        };
    }

    /// <summary>E2.2: builds the per-tile writer for `ring` / `filled_radius` from the
    /// op's payload: element, obstacle_kind (a LoS-blocking wall/rock), terrain, or
    /// height. First key present wins.</summary>
    private System.Action<TileData> RecipeTileApplier(FeatureOp op)
    {
        if (op.Has("element"))
        {
            var el = MapRecipe.ParseElement(op.GetStr("element", "arcane"));
            float strength = op.GetFloat("strength", 1f);
            return t => { t.ElementType = el; t.ElementStrength = strength; if (el == TileElementType.Fire) t.IsHazardous = true; };
        }
        if (op.Has("obstacle_kind"))
        {
            string kind = op.GetStr("obstacle_kind", "wall");
            return t => ApplyObstacle(t, kind);   // low kinds (low_wall, fence...) keep sight clear and give Low cover
        }
        if (op.Has("terrain"))
        {
            var tr = MapRecipe.ParseTerrain(op.GetStr("terrain", "grass"));
            // Full-fidelity write (2026-08-11): TerrainType alone left gameplay
            // flags stale, so recipe-written water was WALKABLE. ApplyTerrainType
            // sets walkability/cost/hazard to match the terrain. NOTE it also
            // clears obstacle flags, so terrain ops must never target wall tiles
            // (the city compiler orders its ops accordingly).
            return t => ApplyTerrainType(t, tr);
        }
        if (op.Has("height"))
        {
            int h = op.GetInt("height", 1);
            return t => { t.Height = System.Math.Max(t.Height, h); };
        }
        return t => { };
    }

    /// <summary>Unit step perpendicular to the player-enemy axis (the direction the
    /// flank:N token walks). A cover line laid along it faces both spawn sides.</summary>
    /// <summary>Public direction resolver for map events: a hex direction index
    /// 0..5, "flank" (across the player-enemy axis), "axis" (along it), or empty
    /// for flank.</summary>
    public Vector2I ResolveEventDirection(string token)
    {
        if (int.TryParse(token, out int i))
            return HexDirs[((i % 6) + 6) % 6];
        if (TryRelativeDir(token, out int rel))
            return HexDirs[rel];
        return FlankDirection();
    }

    private Vector2I FlankDirection()
    {
        return HexDirs[(_layoutAxis + 2) % 6];
    }

    /// <summary>Axis-relative direction tokens (battlefield_variety_spec_v1 §3.2):
    /// "axis" (player→enemy), "flank" (across it), "axis+N" / "axis-N" (rotated N
    /// hex steps). These follow the rolled deployment axis, so a ridge authored along
    /// the axis stays along it when the fight enters from the north. Literal ints
    /// stay absolute. Before this spec a string dir fell through to a RANDOM
    /// direction (courtyard and frost_steppe were already authoring "flank"/"axis").</summary>
    private bool TryRelativeDir(string token, out int index)
    {
        index = 0;
        if (string.IsNullOrEmpty(token))
            return false;
        string t = token.Trim().ToLowerInvariant();
        int offset;
        if (t == "axis")
            offset = 0;
        else if (t == "flank")
            offset = 2;
        else if (t.StartsWith("axis+") && int.TryParse(t.Substring(5), out int plus))
            offset = plus;
        else if (t.StartsWith("axis-") && int.TryParse(t.Substring(5), out int minus))
            offset = -minus;
        else
            return false;
        index = (((_layoutAxis + offset) % 6) + 6) % 6;
        return true;
    }

    private Vector2I ResolveDir(FeatureOp op)
    {
        if (op.Has("dir"))
        {
            Variant v = op.GetVariant("dir");
            // Godot.Json hands JSON numbers over as Float, never Int, so the Int-only
            // test that used to live here sent every literal "dir": 5 to the random
            // branch below. Accept both.
            if (v.VariantType == Variant.Type.Int || v.VariantType == Variant.Type.Float)
            {
                int i = v.AsInt32();
                return HexDirs[((i % HexDirs.Length) + HexDirs.Length) % HexDirs.Length];
            }
            if (v.VariantType == Variant.Type.String && TryRelativeDir(v.AsString(), out int rel))
                return HexDirs[rel];
            if (v.VariantType == Variant.Type.String)
                GD.PushWarning($"[MapRecipe] {op.Feature}: unknown dir token '{v.AsString()}'; rolling a random direction.");
        }

        return HexDirs[_rng.RandiRange(0, HexDirs.Length - 1)];
    }

    private Vector2I PickLowTile()
    {
        Vector2I best = Vector2I.Zero;
        int bestH = int.MaxValue;
        bool found = false;

        foreach (var kvp in Tiles)
        {
            if (IsReserved(kvp.Key))
                continue;
            if (!found || kvp.Value.Height < bestH)
            {
                bestH = kvp.Value.Height;
                best = kvp.Key;
                found = true;
            }
        }

        return found ? best : GetRandomCoord();
    }

    private void PaintOrganicPatch(Vector2I center, TileTerrainType terrain, int radius)
    {
        OrganicBlob(center, radius, 0.65f, 0.5f, (tile, t) =>
        {
            if (tile.TerrainType == TileTerrainType.Water && terrain != TileTerrainType.Water)
                return;
            ApplyTerrainType(tile, terrain);
        });
    }
}
