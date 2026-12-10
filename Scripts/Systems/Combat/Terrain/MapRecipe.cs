using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// MapRecipe.cs
//
// Purpose:        Data model for a JSON-authored combat map recipe.
//                 A recipe declares the grid shape, the base-terrain
//                 palette (elevation/moisture rules), optional theme
//                 atmosphere, and an ordered list of feature ops that
//                 compose the existing HexGridManager feature builders.
//                 Parsed from Godot.Json so it needs no extra packages
//                 and handles scalar-or-range fields naturally.
// Layer:          System (data)
// Collaborators:  MapRecipeRegistry (loads these), HexGridManager.Recipes
//                 (executes feature ops), MapField (ClassifyByPalette)
// ============================================================

/// <summary>One elevation/moisture rule in a base-terrain palette. First matching rule wins.</summary>
public sealed class PaletteRule
{
    public TileTerrainType Terrain;
    public float? MaxElevation;
    public float? MinElevation;
    public float? MaxMoisture;
    public float? MinMoisture;

    public static PaletteRule FromDict(Godot.Collections.Dictionary d)
    {
        return new PaletteRule
        {
            Terrain = MapRecipe.ParseTerrain(MapRecipe.Str(d, "terrain", "grass")),
            MaxElevation = d.ContainsKey("max_elevation") ? d["max_elevation"].AsSingle() : (float?)null,
            MinElevation = d.ContainsKey("min_elevation") ? d["min_elevation"].AsSingle() : (float?)null,
            MaxMoisture = d.ContainsKey("max_moisture") ? d["max_moisture"].AsSingle() : (float?)null,
            MinMoisture = d.ContainsKey("min_moisture") ? d["min_moisture"].AsSingle() : (float?)null
        };
    }
}

public sealed class ShapeSpec
{
    public MapShape Type = MapShape.Rectangle;
    public int Width = 7;
    public int Height = 6;
    public int Radius = 4;
    public float Erosion = 0.5f;

    public static ShapeSpec FromDict(Godot.Collections.Dictionary d) => new()
    {
        Type = MapRecipe.ParseShape(MapRecipe.Str(d, "type", "rectangle")),
        Width = MapRecipe.Int(d, "width", 7),
        Height = MapRecipe.Int(d, "height", 6),
        Radius = MapRecipe.Int(d, "radius", 4),
        Erosion = MapRecipe.Flt(d, "erosion", 0.5f)
    };
}

public sealed class BaseTerrainSpec
{
    public float ElevationFrequency = 0f; // 0 = use MapField default
    public float MoistureFrequency = 0f;
    public float DetailWeight = -1f;       // <0 = use default
    public int MaxHeightStep = 0;          // 0 = use default
    public int MinHeightStep = 0;
    /// <summary>Every tile at height step 0: no hills, no basins. The height steps above
    /// use 0 to mean "the field's default" (-2 to 3), so they cannot say "flat"; this can.
    /// Feature ops may still raise or lower tiles afterwards.</summary>
    public bool Flat = false;
    public List<PaletteRule> Palette = new();

    public static BaseTerrainSpec FromDict(Godot.Collections.Dictionary d)
    {
        var b = new BaseTerrainSpec
        {
            ElevationFrequency = MapRecipe.Flt(d, "elevation_frequency", 0f),
            MoistureFrequency = MapRecipe.Flt(d, "moisture_frequency", 0f),
            DetailWeight = MapRecipe.Flt(d, "detail_weight", -1f),
            MaxHeightStep = MapRecipe.Int(d, "max_height_step", 0),
            MinHeightStep = MapRecipe.Int(d, "min_height_step", 0),
            Flat = d.ContainsKey("flat") && d["flat"].AsBool(),
        };

        if (d.ContainsKey("palette"))
            foreach (var item in d["palette"].AsGodotArray())
                b.Palette.Add(PaletteRule.FromDict(item.AsGodotDictionary()));

        return b;
    }
}

public sealed class AtmosphereSpec
{
    public Color Sun = new(1, 1, 1);
    public float SunEnergy = 1f;
    public Color Ambient = new(0.5f, 0.5f, 0.5f);
    public float AmbientEnergy = 0.4f;
    public Color Fog = new(0.7f, 0.7f, 0.7f);
    public float FogDensity = 0.01f;

    /// <summary>Settled snow on rocks, stone tops and ledges, 0..1 (recipe key "snow_cover").
    /// 0 on maps that do not name it. See HexGridManager.SnowCover.cs.</summary>
    public float SnowCover = 0f;

    public static AtmosphereSpec FromDict(Godot.Collections.Dictionary d) => new()
    {
        Sun = MapRecipe.Col(d, "sun_color", new Color(1, 1, 1)),
        SunEnergy = MapRecipe.Flt(d, "sun_energy", 1f),
        Ambient = MapRecipe.Col(d, "ambient_color", new Color(0.5f, 0.5f, 0.5f)),
        AmbientEnergy = MapRecipe.Flt(d, "ambient_energy", 0.4f),
        Fog = MapRecipe.Col(d, "fog_color", new Color(0.7f, 0.7f, 0.7f)),
        FogDensity = MapRecipe.Flt(d, "fog_density", 0.01f),
        SnowCover = MapRecipe.Flt(d, "snow_cover", 0f)
    };
}

/// <summary>
/// Optional per-recipe water personality (S1.5): a named profile from
/// HexGridManager.WaterPlane's preset table plus inline field overrides.
/// Example: { "profile": "murky_swamp", "foam_strength": 0.45 }
/// </summary>
public sealed class WaterSpec
{
    public string Profile = "";
    public Godot.Collections.Dictionary Raw;

    public static WaterSpec FromDict(Godot.Collections.Dictionary d) => new()
    {
        Profile = MapRecipe.Str(d, "profile", ""),
        Raw = d
    };

    public bool Has(string key) => Raw != null && Raw.ContainsKey(key);
    public float Flt(string key, float def) => Has(key) ? Raw[key].AsSingle() : def;
    public Color Col(string key, Color def) => Raw != null ? MapRecipe.Col(Raw, key, def) : def;
}

/// <summary>
/// Optional per-recipe sand style (S2): overrides the splat sand_ground
/// palette for this map. Example: { "light": [0.78,0.65,0.42], "warm": [0.56,0.40,0.24] }
/// </summary>
public sealed class SandSpec
{
    public Color? Light;
    public Color? Warm;

    public static SandSpec FromDict(Godot.Collections.Dictionary d) => new()
    {
        Light = d.ContainsKey("light") ? MapRecipe.Col(d, "light", default) : null,
        Warm = d.ContainsKey("warm") ? MapRecipe.Col(d, "warm", default) : null
    };
}

/// <summary>Obstacle dressing palette (cover_and_zoc_v1 §9): which catalog kind
/// each ROLE resolves to on this map, so layout ops can say "low" or "pillar" and
/// the Hills map grows rock ledges where the Ruins map grows broken masonry.
/// Example: { "low": "rock_ledge", "high": "rock", "pillar": "standing_stone" }.
/// Missing roles fall back to <see cref="DefaultFor"/> by dominant base terrain.</summary>
public sealed class ObstaclePalette
{
    public string Low = "";
    public string High = "";
    public string Pillar = "";

    public string Get(string role) => role switch
    {
        "low" => Low,
        "high" => High,
        "pillar" => Pillar,
        _ => ""
    };

    public static ObstaclePalette FromDict(Godot.Collections.Dictionary d) => new()
    {
        Low = MapRecipe.Str(d, "low", ""),
        High = MapRecipe.Str(d, "high", ""),
        Pillar = MapRecipe.Str(d, "pillar", "")
    };

    /// <summary>Terrain-keyed defaults for recipes that declare no palette and for
    /// the enum-theme generator. Every kind named here must exist in the catalog.</summary>
    public static string DefaultFor(TileTerrainType terrain, string role)
    {
        switch (terrain)
        {
            case TileTerrainType.Forest:
                return role == "low" ? "fallen_log" : role == "pillar" ? "old_trunk" : "old_trunk";
            case TileTerrainType.Stone:
                return role == "low" ? "rock_ledge" : role == "pillar" ? "standing_stone" : "rock";
            case TileTerrainType.Lava:
                return role == "low" ? "cooled_crust" : "basalt_column";
            case TileTerrainType.Ice:
                return role == "low" ? "ice_ridge" : role == "pillar" ? "ice_spire" : "crystal";
            case TileTerrainType.Sand:
                return role == "low" ? "sandstone_ledge" : "hoodoo";
            case TileTerrainType.Snow:
                return role == "low" ? "rock_ledge" : role == "pillar" ? "standing_stone" : "rock";
            case TileTerrainType.Arcane:
                return role == "low" ? "rune_stone" : role == "pillar" ? "ley_pillar" : "crystal";
            case TileTerrainType.Water:
                return role == "low" ? "driftwood" : "sunk_piling";
            default:   // Grass and anything new
                return role == "low" ? "drystone_wall" : role == "pillar" ? "standing_stone" : "rock";
        }
    }
}

/// <summary>Tactical targets a recipe promises (cover_and_zoc_v1 §7.6). Checked by
/// HexGridManager.Tactics after generation and logged as a warning when missed, so an
/// author learns a layout is open BEFORE a playtest does. Example:
/// { "max_visibility": 0.45, "min_cover": 0.30 }. Both optional.</summary>
public sealed class TacticsSpec
{
    /// <summary>Upper bound on the fraction of player-zone to enemy-zone tile pairs
    /// with clear line of sight. 1.0 = every deployment tile sees every enemy tile.</summary>
    public float MaxVisibility = 1f;

    /// <summary>Lower bound on the fraction of open, unreserved tiles that have cover
    /// on at least one side.</summary>
    public float MinCover = 0f;

    public static TacticsSpec FromDict(Godot.Collections.Dictionary d) => new()
    {
        MaxVisibility = MapRecipe.Flt(d, "max_visibility", 1f),
        MinCover = MapRecipe.Flt(d, "min_cover", 0f)
    };
}

/// <summary>One deployment variant (battlefield_variety_spec_v1 §3). A recipe lists the
/// ways its skeleton can be entered; generation rolls one by weight. `axis` is the
/// player→enemy hex direction (0–5) the layout frame is built on: "any", an int, or a
/// list of the ints a rectangle's long features survive. `layout` is the pair of
/// fractions along that axis where the layout anchors sit (default 0.12 / 0.88).
/// `player_at` / `enemy_at` move the SPAWN targets off the layout anchors with coord
/// tokens resolved against the layout frame; a list makes one zone per token.
/// Example: { "id": "pincer", "weight": 1, "axis": [0, 3], "enemy_at": ["flank:4", "flank:-4"] }</summary>
public sealed class DeploymentSpec
{
    public string Id = "";
    public float Weight = 1f;
    public bool AnyAxis = true;
    public List<int> Axes = new();
    public float PlayerFraction = 0.12f;
    public float EnemyFraction = 0.88f;
    public List<string> PlayerAt = new();
    public List<string> EnemyAt = new();

    /// <summary>True when the spawn targets differ from the layout anchors.</summary>
    public bool MovesTargets => PlayerAt.Count > 0 || EnemyAt.Count > 0;

    private static void ReadTokens(Godot.Collections.Dictionary d, string key, List<string> into)
    {
        if (!d.ContainsKey(key))
            return;
        var v = d[key];
        if (v.VariantType == Variant.Type.Array)
        {
            foreach (var item in v.AsGodotArray())
                into.Add(item.AsString());
        }
        else
        {
            into.Add(v.AsString());
        }
    }

    public static DeploymentSpec FromDict(Godot.Collections.Dictionary d)
    {
        var s = new DeploymentSpec
        {
            Id = MapRecipe.Str(d, "id", ""),
            Weight = MapRecipe.Flt(d, "weight", 1f),
        };

        if (d.ContainsKey("axis"))
        {
            var v = d["axis"];
            if (v.VariantType == Variant.Type.Array)
            {
                foreach (var item in v.AsGodotArray())
                    s.Axes.Add(((item.AsInt32() % 6) + 6) % 6);
                s.AnyAxis = s.Axes.Count == 0;
            }
            else if (v.VariantType == Variant.Type.Int || v.VariantType == Variant.Type.Float)
            {
                s.Axes.Add(((v.AsInt32() % 6) + 6) % 6);
                s.AnyAxis = false;
            }
            // any string ("any") keeps AnyAxis = true
        }

        if (d.ContainsKey("layout"))
        {
            var a = d["layout"].AsGodotArray();
            if (a.Count >= 2)
            {
                s.PlayerFraction = Mathf.Clamp(a[0].AsSingle(), 0f, 1f);
                s.EnemyFraction = Mathf.Clamp(a[1].AsSingle(), 0f, 1f);
            }
        }

        ReadTokens(d, "player_at", s.PlayerAt);
        ReadTokens(d, "enemy_at", s.EnemyAt);
        return s;
    }
}

/// <summary>battlefield_variety v1.2 §9: a region skin. Keyed on the recipe by the
/// overworld terrain name the fight came from ("Desert", "Snow", ...). Overrides
/// only what it names: the obstacle palette, the atmosphere, the base-terrain palette
/// rules, the water profile, the sand style. The skeleton (features, events,
/// deployments) is untouched, so the Warren is still the Warren under ice.</summary>
public sealed class SkinSpec
{
    public ObstaclePalette Obstacles;
    public AtmosphereSpec Atmosphere;
    public List<PaletteRule> Palette;
    public WaterSpec Water;
    public SandSpec Sand;

    public static SkinSpec FromDict(Godot.Collections.Dictionary d)
    {
        var s = new SkinSpec();
        if (d.ContainsKey("obstacles"))
            s.Obstacles = ObstaclePalette.FromDict(d["obstacles"].AsGodotDictionary());
        if (d.ContainsKey("atmosphere"))
            s.Atmosphere = AtmosphereSpec.FromDict(d["atmosphere"].AsGodotDictionary());
        if (d.ContainsKey("palette"))
        {
            s.Palette = new List<PaletteRule>();
            foreach (var item in d["palette"].AsGodotArray())
                s.Palette.Add(PaletteRule.FromDict(item.AsGodotDictionary()));
        }
        if (d.ContainsKey("water"))
            s.Water = WaterSpec.FromDict(d["water"].AsGodotDictionary());
        if (d.ContainsKey("sand"))
            s.Sand = SandSpec.FromDict(d["sand"].AsGodotDictionary());
        return s;
    }
}

/// <summary>One feature operation. Typed convenience getters read from the raw param bag.</summary>
public sealed class FeatureOp
{
    public string Feature = "";
    public string Phase = "accent"; // "skeleton" (pre-spawn) or "accent" (post-spawn)
    public float Chance = 1f;
    public Godot.Collections.Dictionary Raw;

    public bool Has(string key) => Raw != null && Raw.ContainsKey(key);
    public int GetInt(string key, int def) => Has(key) ? Raw[key].AsInt32() : def;
    public float GetFloat(string key, float def) => Has(key) ? Raw[key].AsSingle() : def;
    public string GetStr(string key, string def) => Has(key) ? Raw[key].AsString() : def;
    public Variant GetVariant(string key) => Has(key) ? Raw[key] : default;

    /// <summary>Reads an int field that may be a scalar (3) or a [min,max] range. Returns the inclusive bounds.</summary>
    public (int min, int max) GetIntRange(string key, int defMin, int defMax)
    {
        if (!Has(key))
            return (defMin, defMax);

        Variant v = Raw[key];
        if (v.VariantType == Variant.Type.Array)
        {
            var a = v.AsGodotArray();
            if (a.Count >= 2)
                return (a[0].AsInt32(), a[1].AsInt32());
            if (a.Count == 1)
                return (a[0].AsInt32(), a[0].AsInt32());
            return (defMin, defMax);
        }

        int s = v.AsInt32();
        return (s, s);
    }
}

/// <summary>Battlefield E4: one scheduled map event parsed from a recipe's
/// `map_events` array. `round` is its first firing (1-based); `telegraph` is how
/// many rounds ahead it is announced (0 = silent); `repeat_every` (0 = one-shot)
/// re-fires it on that cadence. Kind-specific params (element, at, radius, steps,
/// per_patch, announce) live in Raw.</summary>
public sealed class MapEventDef
{
    public string Kind = "";
    public int Round = 1;
    public int Telegraph = 1;
    public int RepeatEvery = 0;
    public Godot.Collections.Dictionary Raw;

    // ── map_pressure_v2: scheduling that reacts to the fight ────────────────
    /// <summary>Optional name, so levers and other events can refer to this one.</summary>
    public string Id = "";
    /// <summary>Awaken condition. Empty = runs on the clock from round 1. Otherwise the
    /// event sleeps until the condition first holds at a round boundary, and `round`
    /// counts from that round (1 = the same boundary). Forms: player_enters:coord:radius,
    /// enemy_enters:coord:radius, enemy_count_below:N, player_count_below:N, first_blood,
    /// object_destroyed:kind, event_fired:id.</summary>
    public string When = "";
    /// <summary>Lever block: a control object both sides can stand beside.
    /// at = coord token; mode = hold (event suppressed while held), delay (each held
    /// round pushes the clock back by amount), pull (fires once and spends the lever).</summary>
    public string LeverAt = "";
    public string LeverMode = "";
    public int LeverAmount = 1;

    // Runtime state, owned by CombatManager.MapEvents. Reset per combat by the
    // recipe being re-read (MapRecipeRegistry hands out shared defs: see ResetRuntime).
    public int AwakenedRound = -1;
    public int Delay = 0;
    public bool Suppressed = false;
    public bool Spent = false;
    public int FiredCount = 0;
    public Unit LeverUnit;
    /// <summary>Set by the Interact action: a unit worked the lever this round, so the
    /// boundary reads it as held whether or not anyone still stands beside it.</summary>
    public bool HeldByAction = false;

    public void ResetRuntime()
    {
        AwakenedRound = -1; Delay = 0; Suppressed = false; Spent = false; FiredCount = 0; LeverUnit = null; HeldByAction = false;
    }

    public bool Has(string key) => Raw != null && Raw.ContainsKey(key);
    public int GetInt(string key, int def) => Has(key) ? Raw[key].AsInt32() : def;
    public float GetFloat(string key, float def) => Has(key) ? Raw[key].AsSingle() : def;
    public string GetStr(string key, string def) => Has(key) ? Raw[key].AsString() : def;
    public Variant GetVariant(string key) => Has(key) ? Raw[key] : default;

    /// <summary>Kinds that make tiles lethal or impassable, subject to the telegraph
    /// law (must warn at least one round ahead; the loader clamps telegraph to >= 1).</summary>
    public static bool IsDestructiveKind(string kind)
        => kind == "ground_collapses" || kind == "tide_rises" || kind == "edge_crumbles"
           || kind == "ground_heaves" || kind == "wall_rises" || kind == "ground_crushes";
}

/// <summary>One off-map building mass for the siege backdrop.</summary>
public sealed class SiegeBackdropStamp
{
    public Vector2I At;
    public int Radius = 2;
    public string Id = "";
    /// <summary>castle body: "mass" (city building, default), "hull" (a hull section
    /// rising from the deck line), "leg" (a narrow column going down past the floor),
    /// "stack" (a thin tall chimney). Only the placeholder shape differs.</summary>
    public string Kind = "mass";
    /// <summary>World height of the placeholder; 0 = the kind's default.</summary>
    public float Height = 0f;
    /// <summary>World Y the placeholder's base sits at (deck line for hull sections).</summary>
    public float Lift = 0f;
}

/// <summary>City-siege recipe extras (CityBattlemapCompiler): authored spawn
/// anchors + the gate gap. Optional: null on every hand-authored recipe, and
/// everything downstream treats absence as "use the default derivation".</summary>
public sealed class SiegeSpec
{
    public string Vector = "";
    public string Entry = "";

    /// <summary>True when the PLAYER is the defender (home defense). Gates
    /// door spawning and any future defender-only dressing.</summary>
    public bool Defending;

    public Vector2I? PlayerAnchor;
    public Vector2I? EnemyAnchor;
    public List<Vector2I> GateGap = new();

    /// <summary>hold_zone "gate" zone tiles, compiler-computed (door + inside
    /// pocket only). The runtime prefers these over its own BFS because only
    /// the compiler knows the city's inside from its outside.</summary>
    public List<Vector2I> ObjectiveZone = new();

    /// <summary>VISUAL-ONLY: wall tiles continuing past the arena edge into
    /// the vista (axial coords beyond the map radius; AxialToWorld still
    /// converts them; no TileData exists there).</summary>
    public List<Vector2I> BackdropWall = new();

    /// <summary>VISUAL-ONLY: off-map building masses (the rest of the city).</summary>
    public List<SiegeBackdropStamp> BackdropStamps = new();

    // ── castle_defense_v1 ───────────────────────────────────────────────────
    /// <summary>Where the Castle Heart (the protect ward) stands. Null on city sieges.</summary>
    public Vector2I? Heart;
    /// <summary>Rampart tiles that carry a castle module station: (tile, module id).</summary>
    public List<(Vector2I at, string module)> Stations = new();

    private static Vector2I? Coord(Godot.Collections.Dictionary d, string key)
    {
        if (!d.ContainsKey(key))
            return null;
        var a = d[key].AsGodotArray();
        if (a.Count < 2)
            return null;
        return new Vector2I(a[0].AsInt32(), a[1].AsInt32());
    }

    public static SiegeSpec FromDict(Godot.Collections.Dictionary d)
    {
        var s = new SiegeSpec
        {
            Vector = MapRecipe.Str(d, "vector", ""),
            Entry = MapRecipe.Str(d, "entry", ""),
            Defending = d.ContainsKey("defending") && d["defending"].AsBool(),
            PlayerAnchor = Coord(d, "player_anchor"),
            EnemyAnchor = Coord(d, "enemy_anchor"),
        };
        if (d.ContainsKey("gate_gap"))
        {
            foreach (var item in d["gate_gap"].AsGodotArray())
            {
                var a = item.AsGodotArray();
                if (a.Count >= 2)
                    s.GateGap.Add(new Vector2I(a[0].AsInt32(), a[1].AsInt32()));
            }
        }
        if (d.ContainsKey("objective_zone"))
        {
            foreach (var item in d["objective_zone"].AsGodotArray())
            {
                var a = item.AsGodotArray();
                if (a.Count >= 2)
                    s.ObjectiveZone.Add(new Vector2I(a[0].AsInt32(), a[1].AsInt32()));
            }
        }
        if (d.ContainsKey("backdrop_wall"))
        {
            foreach (var item in d["backdrop_wall"].AsGodotArray())
            {
                var a = item.AsGodotArray();
                if (a.Count >= 2)
                    s.BackdropWall.Add(new Vector2I(a[0].AsInt32(), a[1].AsInt32()));
            }
        }
        s.Heart = Coord(d, "heart");
        if (d.ContainsKey("stations"))
        {
            foreach (var item in d["stations"].AsGodotArray())
            {
                var sd = item.AsGodotDictionary();
                var at = Coord(sd, "at");
                if (at != null)
                    s.Stations.Add((at.Value, MapRecipe.Str(sd, "module", "")));
            }
        }
        if (d.ContainsKey("backdrop_stamps"))
        {
            foreach (var item in d["backdrop_stamps"].AsGodotArray())
            {
                var sd = item.AsGodotDictionary();
                var at = Coord(sd, "at");
                if (at == null)
                    continue;
                s.BackdropStamps.Add(new SiegeBackdropStamp
                {
                    At = at.Value,
                    Radius = MapRecipe.Int(sd, "radius", 2),
                    Id = MapRecipe.Str(sd, "id", ""),
                    Kind = MapRecipe.Str(sd, "kind", "mass"),
                    Height = sd.ContainsKey("height") ? sd["height"].AsSingle() : 0f,
                    Lift = sd.ContainsKey("lift") ? sd["lift"].AsSingle() : 0f,
                });
            }
        }
        return s;
    }
}

/// <summary>An interior set the fight is staged inside, in place of the outdoor world
/// (the prologue's Ceremony Hall). While a recipe with one is active the grid builds no
/// vista rings, no far field and no ground scatter, gives the scene its own copy of the
/// environment with a plain background instead of the sky, flattens the tile tops, can
/// dress the tiles as a laid floor, and builds the set around the board
/// (HexGridManager.Interior.cs).
/// Example: { "set": "ceremony_hall", "background": [0.06, 0.062, 0.07], "tile_relief": 0.0,
///            "board_rise": 0.04, "floor_cool": [0.70, 0.67, 0.61], "floor_warm": [0.78, 0.73, 0.64],
///            "floor_joint": [0.30, 0.28, 0.25] }</summary>
public sealed class InteriorSpec
{
    /// <summary>The set to build: HallSet.SetId. An unknown id builds nothing but still
    /// turns the outdoor world off, so the board stands alone in the dark.</summary>
    public string Set = "";

    /// <summary>The environment's background color behind the set (no sky indoors).</summary>
    public Color Background = new Color(0.045f, 0.038f, 0.032f);

    /// <summary>The most tile-top noise any terrain gets while this recipe is active, in
    /// world units: it caps HexGridManager's per-terrain NoiseAmp exports (stone's own is
    /// half a meter). 0 lays a flat floor. The authored amplitudes return on the next
    /// outdoor map. Negative leaves them alone.</summary>
    public float TileRelief = 0.03f;

    /// <summary>How far the lowest tiles' tops stand above the set's floor, in world units.
    /// Small (a few centimeters) lays the board into the floor; negative stands the board on
    /// its full skirts, a stage one height step tall. Keep it above TileRelief, or the floor
    /// shows through the lowest tile tops.</summary>
    public float BoardRise = -1f;

    /// <summary>When both are set, the tiles' stone tops are painted as dressed floor stone
    /// between these two tones, nearly flat, on the interior's own copy of the splat
    /// template. Null leaves the terrain's own look.</summary>
    public Color? FloorCool;
    public Color? FloorWarm;

    /// <summary>The floor's joints: the hex grid lines and the few centimeters of tile edge
    /// that show above the set's floor. Null keeps the template's.</summary>
    public Color? FloorJoint;

    /// <summary>The set's great doors stand open (the Ceremony Hall's east doors, for the
    /// Sundering: "the east doors open on figures in sealed-sky blue").</summary>
    public bool DoorsOpen;

    public static InteriorSpec FromDict(Godot.Collections.Dictionary d) => new()
    {
        Set = MapRecipe.Str(d, "set", ""),
        Background = MapRecipe.Col(d, "background", new Color(0.045f, 0.038f, 0.032f)),
        TileRelief = MapRecipe.Flt(d, "tile_relief", 0.03f),
        BoardRise = MapRecipe.Flt(d, "board_rise", -1f),
        FloorCool = d.ContainsKey("floor_cool") ? (Color?)MapRecipe.Col(d, "floor_cool", Colors.White) : null,
        FloorWarm = d.ContainsKey("floor_warm") ? (Color?)MapRecipe.Col(d, "floor_warm", Colors.White) : null,
        FloorJoint = d.ContainsKey("floor_joint") ? (Color?)MapRecipe.Col(d, "floor_joint", Colors.Black) : null,
        DoorsOpen = d.ContainsKey("doors_open") && d["doors_open"].AsBool(),
    };
}

public sealed class MapRecipe
{
    public string Id = "";
    public string DisplayName = "";
    public ShapeSpec Shape;
    public BaseTerrainSpec BaseTerrain;
    public AtmosphereSpec Atmosphere;
    public WaterSpec Water;
    public SandSpec Sand;
    public SiegeSpec Siege;
    public TacticsSpec Tactics;
    public ObstaclePalette Obstacles;
    /// <summary>The set this fight is staged inside, or null outdoors (InteriorSpec).</summary>
    public InteriorSpec Interior;
    /// <summary>True for a map whose ground is a built thing with hard edges (a castle deck),
    /// so it keeps the old per-tile mesh with wall faces instead of the continuous
    /// ground. JSON: "hard_ground": true.</summary>
    public bool HardGround;
    /// <summary>Without a deployments block, where along the board's length (west to
    /// east, 0 to 1) the player's and the enemy's layout anchors sit. The defaults are
    /// the pre-spec plan; a long board (the prologue's examination floor) moves them in.
    /// JSON: "anchors": { "player": 0.25, "enemy": 0.75 }.</summary>
    public float AnchorPlayer = 0.12f;
    public float AnchorEnemy = 0.88f;
    /// <summary>Place-first maps: the place this map is cut from (Data/Places) and which
    /// of its fights. With a place, the board is the tiles inside that fight's areas and
    /// `shape` is only the fallback for a place that cannot be loaded. Empty = no place.
    /// JSON: "place": "village", "fight": "street_to_square". See HexGridManager.Places.cs.</summary>
    public string Place = "";
    public string Fight = "";
    public List<FeatureOp> Features = new();
    public List<MapEventDef> MapEvents = new();
    /// <summary>battlefield_variety_spec_v1 §3: deployment variants. Empty = the
    /// pre-spec plan (axis 0, 0.12 / 0.88, one zone per side), byte for byte.</summary>
    public List<DeploymentSpec> Deployments = new();
    /// <summary>v1.2 §9: region skins keyed by overworld terrain name. Empty = none.</summary>
    public Dictionary<string, SkinSpec> Skins = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A shallow copy of this recipe with the skin's overrides applied. Lists
    /// (features, events, deployments) are SHARED with the registry def, exactly as
    /// the def itself is shared between fights; only the dressing fields differ.</summary>
    public MapRecipe WithSkin(SkinSpec skin)
    {
        if (skin == null)
            return this;
        var r = new MapRecipe
        {
            Id = Id,
            DisplayName = DisplayName,
            Shape = Shape,
            BaseTerrain = BaseTerrain,
            Atmosphere = skin.Atmosphere ?? Atmosphere,
            Water = skin.Water ?? Water,
            Sand = skin.Sand ?? Sand,
            Siege = Siege,
            Tactics = Tactics,
            HardGround = HardGround,
            Obstacles = skin.Obstacles ?? Obstacles,
            Interior = Interior,
            AnchorPlayer = AnchorPlayer,
            AnchorEnemy = AnchorEnemy,
            Place = Place,
            Fight = Fight,
            Features = Features,
            MapEvents = MapEvents,
            Deployments = Deployments,
            Skins = Skins,
        };
        if (skin.Palette != null && skin.Palette.Count > 0)
        {
            r.BaseTerrain = new BaseTerrainSpec
            {
                ElevationFrequency = BaseTerrain?.ElevationFrequency ?? 0f,
                MoistureFrequency = BaseTerrain?.MoistureFrequency ?? 0f,
                DetailWeight = BaseTerrain?.DetailWeight ?? -1f,
                MaxHeightStep = BaseTerrain?.MaxHeightStep ?? 0,
                MinHeightStep = BaseTerrain?.MinHeightStep ?? 0,
                Flat = BaseTerrain?.Flat ?? false,
                Palette = skin.Palette,
            };
        }
        return r;
    }

    public static MapRecipe FromDict(Godot.Collections.Dictionary d)
    {
        var r = new MapRecipe
        {
            Id = Str(d, "id", ""),
            DisplayName = Str(d, "display_name", Str(d, "id", ""))
        };

        if (d.ContainsKey("shape"))
            r.Shape = ShapeSpec.FromDict(d["shape"].AsGodotDictionary());

        if (d.ContainsKey("base_terrain"))
            r.BaseTerrain = BaseTerrainSpec.FromDict(d["base_terrain"].AsGodotDictionary());

        if (d.ContainsKey("atmosphere"))
            r.Atmosphere = AtmosphereSpec.FromDict(d["atmosphere"].AsGodotDictionary());

        r.HardGround = d.ContainsKey("hard_ground") && d["hard_ground"].AsBool();
        r.Place = Str(d, "place", "").Trim();
        r.Fight = Str(d, "fight", "").Trim();

        if (d.ContainsKey("water"))
            r.Water = WaterSpec.FromDict(d["water"].AsGodotDictionary());

        if (d.ContainsKey("sand"))
            r.Sand = SandSpec.FromDict(d["sand"].AsGodotDictionary());

        if (d.ContainsKey("siege"))
            r.Siege = SiegeSpec.FromDict(d["siege"].AsGodotDictionary());

        if (d.ContainsKey("tactics"))
            r.Tactics = TacticsSpec.FromDict(d["tactics"].AsGodotDictionary());

        if (d.ContainsKey("obstacles"))
            r.Obstacles = ObstaclePalette.FromDict(d["obstacles"].AsGodotDictionary());

        if (d.ContainsKey("interior"))
            r.Interior = InteriorSpec.FromDict(d["interior"].AsGodotDictionary());

        if (d.ContainsKey("anchors"))
        {
            var an = d["anchors"].AsGodotDictionary();
            r.AnchorPlayer = Mathf.Clamp(Flt(an, "player", 0.12f), 0f, 1f);
            r.AnchorEnemy = Mathf.Clamp(Flt(an, "enemy", 0.88f), 0f, 1f);
        }

        if (d.ContainsKey("features"))
        {
            foreach (var item in d["features"].AsGodotArray())
            {
                var fd = item.AsGodotDictionary();
                r.Features.Add(new FeatureOp
                {
                    Feature = Str(fd, "feature", ""),
                    Phase = Str(fd, "phase", "accent"),
                    Chance = Flt(fd, "chance", 1f),
                    Raw = fd
                });
            }
        }

        if (d.ContainsKey("map_events"))
        {
            foreach (var item in d["map_events"].AsGodotArray())
            {
                var ed = item.AsGodotDictionary();
                var mev = new MapEventDef
                {
                    Kind = Str(ed, "kind", ""),
                    Round = Int(ed, "round", 1),
                    Telegraph = Int(ed, "telegraph", 1),
                    RepeatEvery = Int(ed, "repeat_every", 0),
                    Id = Str(ed, "id", ""),
                    When = Str(ed, "when", ""),
                    Raw = ed
                };
                if (ed.ContainsKey("lever"))
                {
                    var lv = ed["lever"].AsGodotDictionary();
                    mev.LeverAt = Str(lv, "at", "midpoint");
                    mev.LeverMode = Str(lv, "mode", "hold");
                    mev.LeverAmount = Int(lv, "amount", 1);
                }
                // Telegraph law: a destructive event must warn a round ahead.
                if (MapEventDef.IsDestructiveKind(mev.Kind) && mev.Telegraph < 1)
                {
                    Godot.GD.PushWarning($"[MapRecipe] destructive map event '{mev.Kind}' had telegraph {mev.Telegraph}; forced to 1.");
                    mev.Telegraph = 1;
                }
                r.MapEvents.Add(mev);
            }
        }

        if (d.ContainsKey("skins"))
        {
            var sk = d["skins"].AsGodotDictionary();
            foreach (var key in sk.Keys)
                r.Skins[key.AsString()] = SkinSpec.FromDict(sk[key].AsGodotDictionary());
        }

        if (d.ContainsKey("deployments"))
        {
            foreach (var item in d["deployments"].AsGodotArray())
            {
                var ds = DeploymentSpec.FromDict(item.AsGodotDictionary());
                if (string.IsNullOrEmpty(ds.Id))
                    ds.Id = $"deployment_{r.Deployments.Count}";
                r.Deployments.Add(ds);
            }
        }

        return r;
    }

    // ── Variant helpers ─────────────────────────────────────────────────────

    public static string Str(Godot.Collections.Dictionary d, string key, string def) =>
        d.ContainsKey(key) ? d[key].AsString() : def;

    public static int Int(Godot.Collections.Dictionary d, string key, int def) =>
        d.ContainsKey(key) ? d[key].AsInt32() : def;

    public static float Flt(Godot.Collections.Dictionary d, string key, float def) =>
        d.ContainsKey(key) ? d[key].AsSingle() : def;

    public static Color Col(Godot.Collections.Dictionary d, string key, Color def)
    {
        if (!d.ContainsKey(key))
            return def;

        var a = d[key].AsGodotArray();
        if (a.Count >= 3)
            return new Color(a[0].AsSingle(), a[1].AsSingle(), a[2].AsSingle(), a.Count >= 4 ? a[3].AsSingle() : 1f);

        return def;
    }

    // ── Shared enum parsers (case-insensitive) ──────────────────────────────

    public static MapShape ParseShape(string s) =>
        Enum.TryParse<MapShape>(s, true, out var v) ? v : MapShape.Rectangle;

    public static TileTerrainType ParseTerrain(string s) =>
        Enum.TryParse<TileTerrainType>(s, true, out var v) ? v : TileTerrainType.Grass;

    public static TileElementType ParseElement(string s) =>
        Enum.TryParse<TileElementType>(s, true, out var v) ? v : TileElementType.None;
}
