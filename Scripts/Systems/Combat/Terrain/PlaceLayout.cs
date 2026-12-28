using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

// ============================================================
// PlaceLayout.cs
//
// Purpose:        Place-first maps, stage PF1. A place is a village, a
//                 pass or a siege line drawn at its real size, in
//                 metres, with no board in mind: streets, buildings,
//                 walls, props, and named areas. A fight is a choice of
//                 those areas plus where the party and the enemy stand,
//                 which objectives it suits, and its own dressing.
//                 One place holds several fights.
//                 The board is the tiles inside the fight's areas.
//                 Everything else in the place is scenery around it.
//
//                 Place coordinates: metres, x along the place's main
//                 line (a fight's `facing` hex direction, so a street
//                 drawn along x is a clean row of tiles), y across it.
//                 The origin is tile (0,0). One tile is about 2 metres:
//                 tiles are 1.73 apart along a row and rows are 1.5
//                 apart.
//
//                 This file is the data and its loader only. The grid
//                 work is in HexGridManager.Places.cs.
// Layer:          System (data lookup)
// Collaborators:  HexGridManager.Places.cs (reads the active place),
//                 MapRecipe (a recipe names a place and a fight),
//                 Data/Places/*.json
// See:            docs/place_first_maps_v1.md
// ============================================================

/// <summary>A strip of ground along a line of points: a street, a lane, a track.</summary>
public sealed class PlacePath
{
    public readonly List<Vector2> Points = new();
    /// <summary>Full width in metres.</summary>
    public float Width = 4f;
    /// <summary>Draw planks along this path, including past the board.</summary>
    public bool Boardwalk;
    public TileTerrainType Terrain = TileTerrainType.Sand;
}

/// <summary>A round patch of ground: a paved square, a yard, a field.</summary>
public sealed class PlacePatch
{
    public Vector2 At;
    public float Radius = 4f;
    public TileTerrainType Terrain = TileTerrainType.Sand;
}

public sealed class PlaceBuilding
{
    public string Id = "";
    /// <summary>A blockout style (HexGridManager.PlaceKits.cs BuildStructureShape).</summary>
    public string Style = "house";
    /// <summary>The centre of the footprint.</summary>
    public Vector2 At;
    public float Length = 8f;
    public float Width = 6f;
    /// <summary>Degrees the long side is turned from the place's x. 0 = along the street.</summary>
    public float Turn = 0f;
    /// <summary>How tall it stands against its style's usual height. 1.6 is a second storey.</summary>
    public float Tall = 1f;
}

/// <summary>A run of one obstacle kind along a line of points, with gateways.</summary>
public sealed class PlaceWall
{
    public string Kind = "fence";
    public readonly List<Vector2> Points = new();
    /// <summary>Points the wall leaves open: a gate, a gap.</summary>
    public readonly List<Vector2> Gaps = new();
}

public sealed class PlaceProp
{
    public string Kind = "crate";
    public Vector2 At;
}

/// <summary>A named piece of the place a fight can be staged in. A rectangle
/// (two corners), a circle, or a strip: everything within half its width of a
/// line of points, which is how a street that bends or runs at an angle is said.</summary>
public sealed class PlaceArea
{
    public string Id = "";
    public bool IsCircle;
    public bool IsStrip;
    public Vector2 Min;
    public Vector2 Max;
    public Vector2 Centre;
    public float Radius;
    public readonly List<Vector2> StripPoints = new();
    public float StripHalfWidth;
    /// <summary>A strip's ends are round unless this is set: it then stops square at
    /// its first and last point. A stage of an advancing fight needs that, or the
    /// round end of a street would reach past the gate across it.</summary>
    public bool StripSquareEnds;
    /// <summary>Optional elevation in height steps, graded along a straight strip.</summary>
    public int? Height;
    public int? EndHeight;

    /// <summary>Height at a point in this area. A strip's grade is constant across its width.</summary>
    public int HeightAt(Vector2 point)
    {
        int start = Height.GetValueOrDefault();
        if (!EndHeight.HasValue || !IsStrip || StripPoints.Count < 2)
            return start;
        Vector2 run = StripPoints[^1] - StripPoints[0];
        if (run.IsZeroApprox())
            return start;
        float t = Mathf.Clamp((point - StripPoints[0]).Dot(run) / run.LengthSquared(), 0f, 1f);
        return Mathf.RoundToInt(Mathf.Lerp(start, EndHeight.Value, t));
    }

    public bool Contains(Vector2 p)
    {
        if (IsStrip)
        {
            if (PlaceLayout.DistanceToLine(p, StripPoints) > StripHalfWidth)
                return false;
            if (!StripSquareEnds || StripPoints.Count < 2)
                return true;
            // Past the first point, or past the last, along the line: outside.
            Vector2 first = StripPoints[0];
            Vector2 last = StripPoints[StripPoints.Count - 1];
            if ((p - first).Dot(StripPoints[1] - first) < 0f)
                return false;
            return (p - last).Dot(StripPoints[StripPoints.Count - 2] - last) >= 0f;
        }
        if (IsCircle)
            return p.DistanceSquaredTo(Centre) <= Radius * Radius;
        return p.X >= Min.X && p.X <= Max.X && p.Y >= Min.Y && p.Y <= Max.Y;
    }

    /// <summary>How far from 0,0 the area reaches.</summary>
    public float Reach()
    {
        if (IsStrip)
        {
            float far = 0f;
            foreach (Vector2 p in StripPoints)
                far = Mathf.Max(far, p.Length());
            return far + StripHalfWidth;
        }
        if (IsCircle)
            return Centre.Length() + Radius;
        float reach = Mathf.Max(Min.Length(), Max.Length());
        reach = Mathf.Max(reach, new Vector2(Min.X, Max.Y).Length());
        return Mathf.Max(reach, new Vector2(Max.X, Min.Y).Length());
    }
}

/// <summary>One stage of an advancing fight (docs/advancing_fights_v1.md). The first
/// stage of a fight is open from the start and has no gate. Every later stage is
/// sealed until its gate opens.</summary>
public sealed class PlaceStage
{
    /// <summary>Preferred ground for the main approach, side approach and lookout, in metres.</summary>
    public readonly List<Vector2> Defence = new();
    /// <summary>The areas whose ground this stage is. They need not be among the
    /// fight's own areas, only inside them.</summary>
    public readonly List<string> Areas = new();
    /// <summary>One point for each tile of the gate that opens this stage.</summary>
    public readonly List<Vector2> Gate = new();
    /// <summary>Where the gate's winch stands: on the side the party comes from.</summary>
    public Vector2 Winch;
    /// <summary>The gate has no winch: only the fight's own rule opens it (docs/archmage_set_pieces_v1.md).</summary>
    public bool Held;
    /// <summary>Tiles this stage's own rule uses: graves, seats. In the order the rule takes them.</summary>
    public readonly List<Vector2> Sites = new();
    /// <summary>Where this stage's defenders are placed when it opens.</summary>
    public Vector2 Post;
}

public sealed class PlaceFight
{
    /// <summary>Preferred ground for the main approach, side approach and lookout, in metres.</summary>
    public readonly List<Vector2> Defence = new();
    public string Id = "";
    public readonly List<string> Areas = new();
    /// <summary>The objective kinds this fight is laid out for (reach, hold_zone...). A
    /// recipe that names a place and no fight gets one that suits its objective.
    /// Empty = suits nothing in particular; it is used when no fight suits.</summary>
    public readonly List<string> Suits = new();
    /// <summary>Walls and props that are there only for this fight: a barricade across
    /// a street the fight does not use.</summary>
    public readonly List<PlaceWall> Walls = new();
    public readonly List<PlaceProp> Props = new();
    /// <summary>Where the party stands (the player's layout anchor).</summary>
    public Vector2 Party;
    /// <summary>The far end (the enemy's layout anchor). In a reach fight this is the
    /// way out and the enemy holds the ground half way to it.</summary>
    public Vector2 Enemy;
    /// <summary>Hex direction (0 to 5) the place's x runs along.</summary>
    public int Facing = 0;
    /// <summary>The ground between the two sides, when it is not the point half way
    /// between them: the junction of a fight that comes in by one street and goes
    /// out by another. It is what the "midpoint" coord token means in this fight
    /// (a reach fight seeds the enemy there, a hold zone sits there).</summary>
    public bool HasMiddle;
    public Vector2 Middle;
    /// <summary>One permanent opening in the encounter barrier, in place metres.</summary>
    public Vector2? Breach;
    /// <summary>Where the caches or supply stores stand, in place metres.</summary>
    public readonly List<Vector2> MissionSites = new();
    public readonly List<Vector2> RitualSites = new();
    public Vector2? WardSite;
    /// <summary>An advancing fight's stages, in order. Empty or one entry = an ordinary
    /// fight with the whole board open. All the fight's areas are on the board from
    /// the start; a tile opens with the first stage, in order, whose areas hold it,
    /// and a tile in no stage's areas opens with the first gate.</summary>
    public readonly List<PlaceStage> Stages = new();
}

public sealed class PlaceLayout
{
    public string Id = "";
    public string DisplayName = "";
    /// <summary>Terrain outside the place's areas. Empty keeps the ordinary field.</summary>
    public string Surround = "";
    /// <summary>Scenery at an open edge where an unselected area continues.</summary>
    public string EdgeCover = "";
    /// <summary>The place's own colours for its houses' walls and every pitched roof.
    /// Without them the blockout's usual plaster and tile are used.</summary>
    public bool HasPalette;
    public Color WallColor = new(0.80f, 0.74f, 0.63f);
    public Color RoofColor = new(0.58f, 0.31f, 0.22f);
    public readonly List<PlacePath> Paths = new();
    public readonly List<PlacePatch> Patches = new();
    public readonly List<PlaceBuilding> Buildings = new();
    public readonly List<PlaceWall> Walls = new();
    public readonly List<PlaceProp> Props = new();
    public readonly List<PlaceArea> Areas = new();
    public readonly List<PlaceFight> Fights = new();

    public PlaceFight FindFight(string id)
    {
        if (string.IsNullOrEmpty(id))
            return Fights.Count > 0 ? Fights[0] : null;
        return Fights.Find(f => string.Equals(f.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The fights laid out for an objective kind. When none is, the fights that
    /// name no kind; when there are none of those either, the first fight.</summary>
    public List<PlaceFight> FightsFor(string objectiveKind)
    {
        string kind = string.IsNullOrWhiteSpace(objectiveKind) ? "annihilate" : objectiveKind.Trim();
        List<PlaceFight> suited = Fights.FindAll(f =>
            f.Suits.Exists(s => string.Equals(s, kind, StringComparison.OrdinalIgnoreCase)));
        if (suited.Count == 0)
            suited = Fights.FindAll(f => f.Suits.Count == 0);
        if (suited.Count == 0 && Fights.Count > 0)
            suited.Add(Fights[0]);
        return suited;
    }

    public PlaceArea FindArea(string id) =>
        Areas.Find(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>Distance from a point to a line of points (a path, a wall, a strip).
    /// The one place this is worked out.</summary>
    public static float DistanceToLine(Vector2 p, List<Vector2> points)
    {
        if (points.Count == 1)
            return p.DistanceTo(points[0]);
        float best = float.MaxValue;
        for (int i = 0; i + 1 < points.Count; i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[i + 1];
            Vector2 ab = b - a;
            float lengthSquared = ab.LengthSquared();
            float t = lengthSquared < 0.0001f ? 0f : Mathf.Clamp((p - a).Dot(ab) / lengthSquared, 0f, 1f);
            best = Mathf.Min(best, p.DistanceTo(a + ab * t));
        }
        return best;
    }
}

public static class PlaceRegistry
{
    private const string PlacesDir = "res://Data/Places";

    private static readonly Dictionary<string, PlaceLayout> _places = new(StringComparer.OrdinalIgnoreCase);
    private static bool _loaded;

    public static PlaceLayout Get(string id)
    {
        EnsureLoaded();
        return !string.IsNullOrEmpty(id) && _places.TryGetValue(id, out var p) ? p : null;
    }

    private static void EnsureLoaded()
    {
        if (_loaded)
            return;
        _loaded = true;
        _places.Clear();

        using var da = DirAccess.Open(PlacesDir);
        if (da == null)
        {
            GD.Print($"[Place] No {PlacesDir}. No recipe can name a place.");
            return;
        }

        foreach (string file in da.GetFiles())
        {
            if (!file.EndsWith(".json"))
                continue;
            string path = PlacesDir + "/" + file;
            using var fa = FileAccess.Open(path, FileAccess.ModeFlags.Read);
            if (fa == null)
            {
                GD.PushWarning($"[Place] Could not open {path}.");
                continue;
            }

            try
            {
                using var doc = JsonDocument.Parse(fa.GetAsText());
                PlaceLayout place = Parse(doc.RootElement, path);
                if (place != null)
                    _places[place.Id] = place;
            }
            catch (Exception e)
            {
                GD.PushError($"[Place] Parse error in {path}: {e.Message}");
            }
        }

        GD.Print($"[Place] Loaded {_places.Count} place(s) from {PlacesDir}.");
    }

    // ── Parsing ─────────────────────────────────────────────────────────────

    private static PlaceLayout Parse(JsonElement root, string path)
    {
        if (root.ValueKind != JsonValueKind.Object)
            return null;

        var place = new PlaceLayout
        {
            Id = ReadString(root, "id", "").Trim(),
            DisplayName = ReadString(root, "display_name", ""),
            Surround = ReadString(root, "surround", "").Trim().ToLowerInvariant(),
            EdgeCover = ReadString(root, "edge_cover", "").Trim(),
        };
        if (string.IsNullOrEmpty(place.Id))
        {
            GD.PushWarning($"[Place] {path} has no \"id\"; skipped.");
            return null;
        }

        // "palette": { "wall": [r, g, b], "roof": [r, g, b] }
        if (root.TryGetProperty("palette", out JsonElement palette) && palette.ValueKind == JsonValueKind.Object
            && TryReadNumbers(palette, "wall", 3, out float[] wall) && TryReadNumbers(palette, "roof", 3, out float[] roof))
        {
            place.HasPalette = true;
            place.WallColor = new Color(wall[0], wall[1], wall[2]);
            place.RoofColor = new Color(roof[0], roof[1], roof[2]);
        }

        foreach (JsonElement item in Items(root, "paths"))
        {
            var p = new PlacePath
            {
                Width = Math.Max(0.5f, ReadFloat(item, "width", 4f)),
                Boardwalk = item.TryGetProperty("boardwalk", out JsonElement deck) && deck.ValueKind == JsonValueKind.True,
                Terrain = MapRecipe.ParseTerrain(ReadString(item, "terrain", "sand")),
            };
            ReadPoints(item, "points", p.Points);
            if (p.Points.Count >= 2)
                place.Paths.Add(p);
            else
                GD.PushWarning($"[Place] '{place.Id}': a path needs two points or more; skipped.");
        }

        foreach (JsonElement item in Items(root, "patches"))
        {
            if (!TryReadPoint(item, "at", out Vector2 at))
                continue;
            place.Patches.Add(new PlacePatch
            {
                At = at,
                Radius = Math.Max(0.5f, ReadFloat(item, "radius", 4f)),
                Terrain = MapRecipe.ParseTerrain(ReadString(item, "terrain", "sand")),
            });
        }

        foreach (JsonElement item in Items(root, "buildings"))
        {
            if (!TryReadPoint(item, "at", out Vector2 at))
            {
                GD.PushWarning($"[Place] '{place.Id}': a building has no \"at\"; skipped.");
                continue;
            }
            place.Buildings.Add(new PlaceBuilding
            {
                Id = ReadString(item, "id", ""),
                Style = ReadString(item, "style", "house").Trim().ToLowerInvariant(),
                At = at,
                Length = Math.Max(1f, ReadFloat(item, "length", 8f)),
                Width = Math.Max(1f, ReadFloat(item, "width", 6f)),
                Turn = ReadFloat(item, "turn", 0f),
                Tall = Mathf.Clamp(ReadFloat(item, "tall", 1f), 0.5f, 3f),
            });
        }

        ReadWallsAndProps(root, place.Id, place.Walls, place.Props);

        foreach (JsonElement item in Items(root, "areas"))
        {
            PlaceArea area = ParseArea(item);
            if (area == null)
            {
                GD.PushWarning($"[Place] '{place.Id}': an area needs an id and a \"rect\" [x0, y0, x1, y1], " +
                               "a \"circle\" [x, y, radius] or a \"strip\" { points, width }; skipped.");
                continue;
            }
            if (item.TryGetProperty("height", out _))
            {
                area.Height = ReadInt(item, "height", 0);
                if (item.TryGetProperty("end_height", out _))
                    area.EndHeight = ReadInt(item, "end_height", area.Height.Value);
            }
            place.Areas.Add(area);
        }

        foreach (JsonElement item in Items(root, "fights"))
        {
            var fight = new PlaceFight
            {
                Id = ReadString(item, "id", "").Trim(),
                Facing = ((ReadInt(item, "facing", 0) % 6) + 6) % 6,
            };
            if (item.TryGetProperty("areas", out JsonElement areas) && areas.ValueKind == JsonValueKind.Array)
                foreach (JsonElement a in areas.EnumerateArray())
                    if (a.ValueKind == JsonValueKind.String)
                        fight.Areas.Add((a.GetString() ?? "").Trim());
            if (item.TryGetProperty("suits", out JsonElement suits) && suits.ValueKind == JsonValueKind.Array)
                foreach (JsonElement s in suits.EnumerateArray())
                    if (s.ValueKind == JsonValueKind.String)
                        fight.Suits.Add((s.GetString() ?? "").Trim());
            ReadWallsAndProps(item, place.Id, fight.Walls, fight.Props);
            ReadPoints(item, "mission_sites", fight.MissionSites);
            ReadPoints(item, "ritual_sites", fight.RitualSites);
            if (TryReadPoint(item, "ward_site", out Vector2 ward))
                fight.WardSite = ward;
            ReadPoints(item, "defence", fight.Defence);

            bool ok = !string.IsNullOrEmpty(fight.Id)
                && TryReadPoint(item, "party", out fight.Party)
                && TryReadPoint(item, "enemy", out fight.Enemy);
            fight.HasMiddle = TryReadPoint(item, "middle", out fight.Middle);
            if (TryReadPoint(item, "breach", out Vector2 breach))
                fight.Breach = breach;
            foreach (JsonElement stageItem in Items(item, "stages"))
            {
                var stage = new PlaceStage();
                if (stageItem.TryGetProperty("areas", out JsonElement stageAreas) && stageAreas.ValueKind == JsonValueKind.Array)
                    foreach (JsonElement a in stageAreas.EnumerateArray())
                        if (a.ValueKind == JsonValueKind.String)
                            stage.Areas.Add((a.GetString() ?? "").Trim());
                ReadPoints(stageItem, "gate", stage.Gate);
                ReadPoints(stageItem, "defence", stage.Defence);
                ReadPoints(stageItem, "sites", stage.Sites);
                stage.Held = !TryReadPoint(stageItem, "winch", out stage.Winch);
                TryReadPoint(stageItem, "post", out stage.Post);
                foreach (string areaId in stage.Areas)
                    if (place.FindArea(areaId) == null)
                        GD.PushWarning($"[Place] '{place.Id}': a stage of fight '{fight.Id}' names area '{areaId}', which the place does not have.");
                fight.Stages.Add(stage);
            }
            foreach (string areaId in fight.Areas)
                if (place.FindArea(areaId) == null)
                {
                    GD.PushWarning($"[Place] '{place.Id}': fight '{fight.Id}' names area '{areaId}', which the place does not have.");
                    ok = false;
                }
            if (!ok || fight.Areas.Count == 0)
            {
                GD.PushWarning($"[Place] '{place.Id}': a fight needs an id, areas, a \"party\" point and an \"enemy\" point; skipped.");
                continue;
            }
            place.Fights.Add(fight);
        }

        return place;
    }

    /// <summary>The "walls" and "props" lists of a place, or of one of its fights.</summary>
    private static void ReadWallsAndProps(JsonElement owner, string placeId, List<PlaceWall> walls, List<PlaceProp> props)
    {
        foreach (JsonElement item in Items(owner, "walls"))
        {
            var w = new PlaceWall { Kind = ReadString(item, "kind", "fence").Trim() };
            ReadPoints(item, "points", w.Points);
            ReadPoints(item, "gaps", w.Gaps);
            if (w.Points.Count >= 2)
                walls.Add(w);
            else
                GD.PushWarning($"[Place] '{placeId}': a wall needs two points or more; skipped.");
        }

        foreach (JsonElement item in Items(owner, "props"))
        {
            if (!TryReadPoint(item, "at", out Vector2 at))
                continue;
            props.Add(new PlaceProp { Kind = ReadString(item, "kind", "crate").Trim(), At = at });
        }
    }

    private static PlaceArea ParseArea(JsonElement item)
    {
        string id = ReadString(item, "id", "").Trim();
        if (string.IsNullOrEmpty(id))
            return null;

        if (TryReadNumbers(item, "rect", 4, out float[] r))
        {
            return new PlaceArea
            {
                Id = id,
                Min = new Vector2(Math.Min(r[0], r[2]), Math.Min(r[1], r[3])),
                Max = new Vector2(Math.Max(r[0], r[2]), Math.Max(r[1], r[3])),
            };
        }
        if (item.TryGetProperty("strip", out JsonElement strip) && strip.ValueKind == JsonValueKind.Object)
        {
            var area = new PlaceArea
            {
                Id = id,
                IsStrip = true,
                StripHalfWidth = Math.Max(0.5f, ReadFloat(strip, "width", 10f) * 0.5f),
                StripSquareEnds = strip.TryGetProperty("square_ends", out JsonElement square) && square.ValueKind == JsonValueKind.True,
            };
            ReadPoints(strip, "points", area.StripPoints);
            return area.StripPoints.Count >= 2 ? area : null;
        }
        if (TryReadNumbers(item, "circle", 3, out float[] c))
        {
            return new PlaceArea
            {
                Id = id,
                IsCircle = true,
                Centre = new Vector2(c[0], c[1]),
                Radius = Math.Max(0.5f, c[2]),
            };
        }
        return null;
    }

    // ── JSON helpers ────────────────────────────────────────────────────────

    private static IEnumerable<JsonElement> Items(JsonElement obj, string key)
    {
        if (obj.TryGetProperty(key, out JsonElement list) && list.ValueKind == JsonValueKind.Array)
            foreach (JsonElement item in list.EnumerateArray())
                if (item.ValueKind == JsonValueKind.Object)
                    yield return item;
    }

    private static string ReadString(JsonElement obj, string key, string fallback) =>
        obj.TryGetProperty(key, out JsonElement v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? fallback
            : fallback;

    private static float ReadFloat(JsonElement obj, string key, float fallback) =>
        obj.TryGetProperty(key, out JsonElement v) && v.ValueKind == JsonValueKind.Number
            ? (float)v.GetDouble()
            : fallback;

    private static int ReadInt(JsonElement obj, string key, int fallback) =>
        obj.TryGetProperty(key, out JsonElement v) && v.ValueKind == JsonValueKind.Number
            ? (int)Math.Round(v.GetDouble())
            : fallback;

    private static bool TryReadNumbers(JsonElement obj, string key, int count, out float[] values)
    {
        values = null;
        if (!obj.TryGetProperty(key, out JsonElement list) || list.ValueKind != JsonValueKind.Array)
            return false;
        if (list.GetArrayLength() < count)
            return false;
        var read = new float[count];
        int i = 0;
        foreach (JsonElement n in list.EnumerateArray())
        {
            if (i >= count)
                break;
            if (n.ValueKind != JsonValueKind.Number)
                return false;
            read[i++] = (float)n.GetDouble();
        }
        values = read;
        return true;
    }

    private static bool TryReadPoint(JsonElement obj, string key, out Vector2 point)
    {
        point = Vector2.Zero;
        if (!TryReadNumbers(obj, key, 2, out float[] v))
            return false;
        point = new Vector2(v[0], v[1]);
        return true;
    }

    private static void ReadPoints(JsonElement obj, string key, List<Vector2> into)
    {
        if (!obj.TryGetProperty(key, out JsonElement list) || list.ValueKind != JsonValueKind.Array)
            return;
        foreach (JsonElement p in list.EnumerateArray())
        {
            if (p.ValueKind != JsonValueKind.Array || p.GetArrayLength() < 2)
                continue;
            float x = 0f, y = 0f;
            int i = 0;
            bool ok = true;
            foreach (JsonElement n in p.EnumerateArray())
            {
                if (n.ValueKind != JsonValueKind.Number)
                { ok = false; break; }
                if (i == 0) x = (float)n.GetDouble();
                else if (i == 1) y = (float)n.GetDouble();
                i++;
            }
            if (ok)
                into.Add(new Vector2(x, y));
        }
    }
}
