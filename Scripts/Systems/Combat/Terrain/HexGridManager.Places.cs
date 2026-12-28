using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// HexGridManager.Places.cs  (partial of HexGridManager)
//
// Purpose:        Place-first maps, stage PF1. When the active recipe
//                 names a place and a fight (MapRecipe.Place / Fight),
//                 the board is not a shape with a size. It is the tiles
//                 that fall inside the fight's areas of the place, and
//                 the place is then painted over them and over the
//                 out-of-bounds ground around them:
//
//                   PlaceBoardCoords    the board's tiles (GenerateBaseGrid)
//                   ApplyPlaceAnchors   party and enemy points become the
//                                       layout anchors, the fight's facing
//                                       becomes the layout axis
//                   PaintActivePlace    ground, buildings, walls and props
//                                       on the board, before the spawn plan
//                   PaintPlaceScenery   streets on the ground past the
//                                       board, and no grass or trees under
//                                       the buildings that stand there
//
//                 A building is drawn whole wherever it stands. The part
//                 of it on the board blocks movement and sight; the part
//                 past the board is scenery. So the edge of a fight is a
//                 house front, a wall or a fence, not the end of a board.
//
//                 One place holds several fights. A recipe may name one,
//                 or name none and take one that suits the objective
//                 (PlaceObjectiveKind), so one village gives a street
//                 fight, a lane fight and a stand in the square.
//
//                 An advancing fight has stages. All of its ground is on
//                 the board from the start, and the ground of a stage
//                 behind a gate is sealed until the gate opens (the
//                 stage section near the end of this file).
//
//                 A recipe whose place is "generated:<fallback>" gets a
//                 village made by VillageGenerator from the site's seed,
//                 checked here before it is built (PlaceFightWorks), and
//                 the authored <fallback> place when none passes.
//
//                 A recipe that names no place generates exactly as it
//                 did before this file.
// Layer:          Systems / Combat / Terrain
// Collaborators:  PlaceLayout.cs (the data and its loader),
//                 VillageGenerator.cs (makes a place from a seed),
//                 HexGridManager.cs (GenerateMap calls the three passes),
//                 HexGridManager.Generation.cs (GenerateBaseGrid asks for
//                   the board's tiles),
//                 HexGridManager.PlaceKits.cs (PlaceStructureAt and the
//                   blockout shapes),
//                 HexGridManager.Vista.cs (the out-of-bounds ground)
// See:            docs/place_first_maps_v1.md, docs/village_variety_v1.md
// ============================================================

public partial class HexGridManager
{
    private PlaceLayout _activePlace;
    private PlaceFight _activeFight;
    private bool _generatedPlace;
    private readonly HashSet<Vector2I> _placeBoundary = new();
    private readonly List<Vector2I> _placeMissionSites = new();

    /// <summary>Open sites kept free of deployment for this fight's caches or stores.</summary>
    internal IReadOnlyList<Vector2I> PlaceMissionSites => _placeMissionSites;
    internal Vector2I? PlaceWardSite { get; private set; }

    /// <summary>The tile a fight's own middle falls on, when it names one (PlaceFight.Middle).</summary>
    private Vector2I? _placeMiddle;

    /// <summary>The place's walls and props that fall past the board: the out-of-bounds
    /// tile each stands on, its obstacle kind, and the turn of a wall piece.</summary>
    private readonly List<(TileData tile, string kind, float yaw)> _placeScenery = new();

    /// <summary>The place's x and y as directions in the grid's own space.</summary>
    private Vector3 _placeU = new(1f, 0f, 0f);
    private Vector3 _placeV = new(0f, 0f, 1f);

    /// <summary>The fight's objective kind (reach, hold_zone...), set by CombatManager
    /// before GenerateMap. A recipe that names a place and no fight gets a fight of
    /// the place that suits this kind; when more than one suits, the map's seed picks.
    /// Empty reads as annihilate.</summary>
    public string PlaceObjectiveKind = "";

    /// <summary>The seed a generated place is made from: set by CombatManager from the
    /// overworld tile the fight is on, so going back to a site finds the same
    /// village. 0 (the debug launcher, or no site) = the map's own seed, so every
    /// launch is a different village.</summary>
    public int PlaceSiteSeed = 0;

    /// <summary>The place this map was cut from. Empty on every other map.</summary>
    public string ActivePlaceId => _activePlace?.Id ?? "";
    public string ActiveFightId => _activeFight?.Id ?? "";

    /// <summary>A wall claims every tile whose centre is this close to its line.
    /// Just under the distance from a tile's centre to its edge, so a wall along
    /// a row takes that row and no other.</summary>
    private const float PlaceWallReach = 0.8f;

    /// <summary>A wall leaves open every tile this close to one of its gap points.</summary>
    private const float PlaceGapReach = 1.0f;

    /// <summary>A board smaller than this is taken for a mistake in the place file.</summary>
    private const int PlaceMinTiles = 12;

    /// <summary>How many villages are tried from one seed before the authored place is used.</summary>
    private const int PlaceGenerateAttempts = 6;

    /// <summary>A generated fight needs this many open tiles within 3 of the party,
    /// of the far end and of the point half way, to seat each side.</summary>
    private const int PlaceMinRoom = 10;

    /// <summary>A generated fight whose far end is a longer walk than this, or a
    /// shorter one than PlaceMinWalk, is set aside.</summary>
    private const int PlaceMaxWalk = 34;
    private const int PlaceMinWalk = 10;
    /// <summary>An advancing fight is a longer walk by design.</summary>
    private const int PlaceMaxWalkStaged = 50;

    /// <summary>A recipe's "fight" that starts with this asks for any fight of the place
    /// that suits what follows ("suits:push"), in place of one that suits the objective.</summary>
    private const string PlaceSuitsPrefix = "suits:";

    // ── Frame ───────────────────────────────────────────────────────────────

    // Places are drawn on unit hexes. Battlefield.tscn uses a larger radius.
    // Scale positions AND footprints at the boundary so the board, checks,
    // props and scenery all refer to the same rows (docs/combat_map_approaches_v1.md).
    private Vector3 PlaceToLocal(Vector2 p) => (_placeU * p.X + _placeV * p.Y) * HexRadius;

    private Vector2 LocalToPlace(Vector3 local) =>
        new Vector2(local.Dot(_placeU), local.Dot(_placeV)) / HexRadius;

    private Vector2 PlacePointOf(Vector2I coord) => LocalToPlace(AxialToWorld(coord));

    // ── The board ───────────────────────────────────────────────────────────

    /// <summary>From GenerateBaseGrid. The tiles of the active recipe's fight, or null
    /// when the recipe names no place (or names one that cannot be used), in which
    /// case the recipe's own shape is built as before.</summary>
    private List<Vector2I> PlaceBoardCoords()
    {
        _activePlace = null;
        _activeFight = null;
        _generatedPlace = false;
        _placeMiddle = null;
        _placeScenery.Clear();
        _placeBoundary.Clear();
        _placeMissionSites.Clear();
        PlaceWardSite = null;
        ClearPlaceStages();

        if (_activeRecipe == null || string.IsNullOrEmpty(_activeRecipe.Place))
            return null;

        PlaceLayout place = null;
        PlaceFight fight = null;
        string placeId = _activeRecipe.Place;

        if (placeId.StartsWith(VillageGenerator.Prefix, StringComparison.OrdinalIgnoreCase))
        {
            // A generated place. The same site always gives the same seed, so the
            // same village. Each attempt is a different village from that seed; the
            // first one with a fight that suits the objective and passes the checks
            // is used. The name after the prefix is the authored place to fall back on.
            placeId = placeId.Substring(VillageGenerator.Prefix.Length);
            int seed = PlaceSiteSeed != 0 ? PlaceSiteSeed : MapSeed;
            for (int attempt = 0; attempt < PlaceGenerateAttempts && place == null; attempt++)
            {
                PlaceLayout made = VillageGenerator.Generate(seed, attempt);
                fight = PickPlaceFight(made, checkEach: true);
                if (fight != null)
                {
                    place = made;
                    _generatedPlace = true;
                }
            }
            if (place == null)
                GD.PushWarning($"[Place] no generated village from seed {seed} had a fight for objective '{PlaceObjectiveKind}' that passed the checks. Using the authored place '{placeId}'.");
        }

        if (place == null)
        {
            place = PlaceRegistry.Get(placeId);
            if (place == null)
            {
                GD.PushWarning($"[Place] recipe '{_activeRecipe.Id}' names place '{placeId}', which is not in Data/Places. Using the recipe's shape.");
                return null;
            }
            fight = PickPlaceFight(place, checkEach: false);
        }
        if (fight == null)
        {
            GD.PushWarning($"[Place] place '{place.Id}' has no fight '{_activeRecipe.Fight}'. Using the recipe's shape.");
            return null;
        }

        List<Vector2I> coords = PlaceFightCoords(place, fight, out int leftOut);
        if (leftOut > 0)
            GD.PushWarning($"[Place] '{place.Id}' fight '{fight.Id}': {leftOut} tile(s) do not join the party's ground and were left out. Check that the areas touch.");
        if (coords.Count < PlaceMinTiles)
        {
            GD.PushWarning($"[Place] '{place.Id}' fight '{fight.Id}' gives a board of {coords.Count} tile(s). Using the recipe's shape.");
            return null;
        }

        _activePlace = place;
        _activeFight = fight;
        if (place.Surround is "cliff" or "forest" or "masonry")
        {
            // Vista alone has no rules. Keep the first row of solid cover
            // on the board so a shot cannot pass through an inside bend.
            foreach (Vector2I c in coords)
                foreach (Vector2I dir in HexDirs)
                    if (!InsidePlaceGround(PlacePointOf(c + dir)))
                        _placeBoundary.Add(c + dir);
            coords.AddRange(_placeBoundary);
            coords.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
        }
        return coords;
    }

    // Ground can continue past this fight, including another fight in the
    // same place. The surround begins outside the union of all areas.
    private bool InsidePlaceGround(Vector2 point)
    {
        foreach (PlaceArea area in _activePlace.Areas)
            if (area.Contains(point))
                return true;
        return false;
    }

    private void PlaceGroundHeight(TileData tile, Vector2 point)
    {
        if (_activePlace.Surround == "rift")
            tile.Height = 7;
        foreach (PlaceArea area in _activePlace.Areas)
            if (area.Height.HasValue && area.Contains(point))
                tile.Height = area.HeightAt(point);
    }

    // Use the continuous terrain mesh for the rock face. The lip clears the
    // cliff threshold even where the road runs right beside the ridge.
    private void RaisePlaceCliff(TileData tile, int depth)
    {
        ApplyTerrainType(tile, TileTerrainType.Stone);
        int relief = (int)(PlaceHash(tile.Axial) % 3);
        int rise = CliffHeightThreshold + 2 + relief + Math.Min(depth, 5);
        // A bench above the quarry floor needs a visible drop at its own edge.
        // Ignore other boundary tiles so the height never depends on paint order.
        if (depth == 0)
        {
            foreach (Vector2I dir in HexDirs)
            {
                Vector2I c = tile.Axial + dir;
                if (!_placeBoundary.Contains(c) && Tiles.TryGetValue(c, out TileData ground))
                    rise = Math.Max(rise, ground.Height + CliffHeightThreshold + 1);
            }
        }
        tile.Height = rise;
    }

    /// <summary>The fight to stage in a place: the one the recipe names, or one that
    /// suits the objective. With `checkEach`, a fight that fails PlaceFightWorks is
    /// not a candidate. The seed is drawn from only when there is a choice to make.</summary>
    private PlaceFight PickPlaceFight(PlaceLayout place, bool checkEach)
    {
        if (place == null)
            return null;

        List<PlaceFight> suited;
        if (_activeRecipe.Fight != null && _activeRecipe.Fight.StartsWith(PlaceSuitsPrefix, StringComparison.OrdinalIgnoreCase))
        {
            // "suits:push": any fight of the place laid out for that, whatever the objective.
            string kind = _activeRecipe.Fight.Substring(PlaceSuitsPrefix.Length).Trim();
            suited = place.Fights.FindAll(f => f.Suits.Exists(x => string.Equals(x, kind, StringComparison.OrdinalIgnoreCase)));
        }
        else if (!string.IsNullOrEmpty(_activeRecipe.Fight))
        {
            suited = new List<PlaceFight>();
            PlaceFight named = place.FindFight(_activeRecipe.Fight);
            if (named != null)
                suited.Add(named);
        }
        else
        {
            suited = place.FightsFor(PlaceObjectiveKind);
        }

        if (checkEach)
        {
            suited.RemoveAll(f =>
            {
                if (PlaceFightWorks(place, f, out string why))
                    return false;
                GD.Print($"[Place] '{place.Id}' fight '{f.Id}' set aside: {why}.");
                return true;
            });
        }
        if (suited.Count == 0)
            return null;

        PlaceFight fight = suited.Count == 1 ? suited[0] : suited[_rng.RandiRange(0, suited.Count - 1)];
        GD.Print($"[Place] '{place.Id}' ({place.DisplayName}): objective '{PlaceObjectiveKind}', " +
                 $"{suited.Count} fight(s) to choose from, using '{fight.Id}'.");
        return fight;
    }

    /// <summary>Points the place's frame along the fight's facing and returns the
    /// fight's tiles: every tile inside one of its areas that joins up with the
    /// party's ground. `leftOut` is how many tiles did not join.</summary>
    private List<Vector2I> PlaceFightCoords(PlaceLayout place, PlaceFight fight, out int leftOut)
    {
        Vector3 u = AxialToWorld(HexDirs[fight.Facing]);
        u.Y = 0f;
        _placeU = u.Normalized();
        _placeV = new Vector3(-_placeU.Z, 0f, _placeU.X);

        var areas = new List<PlaceArea>();
        float reach = 0f;
        foreach (string id in fight.Areas)
        {
            PlaceArea area = place.FindArea(id);
            if (area == null)
                continue;
            areas.Add(area);
            reach = Mathf.Max(reach, area.Reach());
        }

        // Every tile within `rings` of (0,0) is tested. A ring is at least 1.5 across.
        int rings = Mathf.CeilToInt(reach / 1.5f) + 2;
        var inside = new HashSet<Vector2I>();
        for (int q = -rings; q <= rings; q++)
        {
            int rFrom = Math.Max(-rings, -q - rings);
            int rTo = Math.Min(rings, -q + rings);
            for (int r = rFrom; r <= rTo; r++)
            {
                var coord = new Vector2I(q, r);
                Vector2 p = PlacePointOf(coord);
                foreach (PlaceArea area in areas)
                {
                    if (!area.Contains(p))
                        continue;
                    inside.Add(coord);
                    break;
                }
            }
        }

        // One connected board: keep what joins up with the party's ground.
        List<Vector2I> coords = PlaceConnectedFrom(inside, PlaceToLocal(fight.Party));
        leftOut = inside.Count - coords.Count;
        return coords;
    }

    // ── Checking a fight before it is built ─────────────────────────────────

    /// <summary>True when a fight of a place would give a playable board. Worked out
    /// on coordinates alone, with the rules the painting passes use (the same
    /// footprint test, wall reach and gap reach), before any tile exists. It asks:
    /// is the board big enough; do the party, the far end and the point half way
    /// stand on open ground; can the party walk to the other two; is there room to
    /// seat each side. The ground is flat. Water counts as blocked.</summary>
    private bool PlaceFightWorks(PlaceLayout place, PlaceFight fight, out string why)
    {
        why = "";
        List<Vector2I> coords = PlaceFightCoords(place, fight, out int leftOut);
        if (coords.Count < PlaceMinTiles)
        {
            why = $"a board of {coords.Count} tile(s)";
            return false;
        }
        if (leftOut > 0)
        {
            why = $"{leftOut} tile(s) of its areas do not join the rest";
            return false;
        }

        var board = new HashSet<Vector2I>(coords);
        var blocked = new HashSet<Vector2I>();
        float slack = KitTileSpacing * 0.3f;

        // Water cannot be walked on or built on.
        foreach (Vector2I c in coords)
            if (PlaceGroundAt(place, PlacePointOf(c), out TileTerrainType ground) && ground == TileTerrainType.Water)
                blocked.Add(c);

        foreach (PlaceBuilding b in place.Buildings)
        {
            float turn = Mathf.DegToRad(b.Turn);
            Vector3 along = _placeU * Mathf.Cos(turn) + _placeV * Mathf.Sin(turn);
            Vector3 centre = PlaceToLocal(b.At);
            foreach (Vector2I c in coords)
                if (KitInsideRect(centre, along, b.Length * HexRadius, b.Width * HexRadius, slack, AxialToWorld(c)))
                    blocked.Add(c);
        }

        var walls = new List<PlaceWall>(place.Walls);
        walls.AddRange(fight.Walls);
        foreach (PlaceWall wall in walls)
        {
            foreach (Vector2I c in coords)
            {
                if (blocked.Contains(c))
                    continue;
                Vector2 p = PlacePointOf(c);
                if (PlaceDistanceToLine(p, wall.Points) > PlaceWallReach)
                    continue;
                if (wall.Gaps.Exists(gap => p.DistanceTo(gap) <= PlaceGapReach))
                    continue;
                blocked.Add(c);
            }
        }

        var props = new List<PlaceProp>(place.Props);
        props.AddRange(fight.Props);
        foreach (PlaceProp prop in props)
        {
            Vector2I at = KitAxialAt(PlaceToLocal(prop.At));
            if (board.Contains(at))
                blocked.Add(at);
        }

        Vector2I party = PlaceNearest(coords, PlaceToLocal(fight.Party));
        Vector2I enemy = PlaceNearest(coords, PlaceToLocal(fight.Enemy));
        Vector2I mid = fight.HasMiddle
            ? PlaceNearest(coords, PlaceToLocal(fight.Middle))
            : new Vector2I((party.X + enemy.X) / 2, (party.Y + enemy.Y) / 2);   // as GetMidpoint
        if (blocked.Contains(party) || blocked.Contains(enemy))
        {
            why = "the party or the far end stands on something";
            return false;
        }
        if (!board.Contains(mid) || blocked.Contains(mid))
        {
            why = "the point half way is off the board or on something";
            return false;
        }

        // Walk out from the party.
        var steps = new Dictionary<Vector2I, int> { [party] = 0 };
        var queue = new Queue<Vector2I>();
        queue.Enqueue(party);
        while (queue.Count > 0)
        {
            Vector2I c = queue.Dequeue();
            for (int k = 0; k < 6; k++)
            {
                Vector2I n = c + HexDirs[k];
                if (!board.Contains(n) || blocked.Contains(n) || steps.ContainsKey(n))
                    continue;
                steps[n] = steps[c] + 1;
                queue.Enqueue(n);
            }
        }
        if (!steps.ContainsKey(enemy) || !steps.ContainsKey(mid))
        {
            why = "the party cannot walk to the far end";
            return false;
        }
        int maxWalk = fight.Stages.Count > 1 ? PlaceMaxWalkStaged : PlaceMaxWalk;
        if (steps[enemy] > maxWalk || steps[enemy] < PlaceMinWalk)
        {
            why = $"the far end is {steps[enemy]} tiles' walk away";
            return false;
        }

        foreach (Vector2I spot in new[] { party, mid, enemy })
        {
            int room = 0;
            foreach (Vector2I c in steps.Keys)
                if (Distance(c, spot) <= 3)
                    room++;
            if (room < PlaceMinRoom)
            {
                why = $"only {room} open tile(s) within 3 of {spot}";
                return false;
            }
        }
        return true;
    }

    private Vector2I PlaceNearest(List<Vector2I> coords, Vector3 local)
    {
        Vector2I best = Vector2I.Zero;
        float bestDist = float.MaxValue;
        foreach (Vector2I c in coords)
        {
            float d = (AxialToWorld(c) - local).LengthSquared();
            if (d < bestDist)
            {
                bestDist = d;
                best = c;
            }
        }
        return best;
    }

    /// <summary>The tiles of `set` that can be walked to, tile to neighbouring tile,
    /// from the one nearest `from`. In a fixed order, so a seed gives one map.</summary>
    private List<Vector2I> PlaceConnectedFrom(HashSet<Vector2I> set, Vector3 from)
    {
        var result = new List<Vector2I>();
        if (set.Count == 0)
            return result;

        Vector2I start = Vector2I.Zero;
        float best = float.MaxValue;
        foreach (Vector2I c in set)
        {
            float d = (AxialToWorld(c) - from).LengthSquared();
            if (d < best || (d == best && (c.X < start.X || (c.X == start.X && c.Y < start.Y))))
            {
                best = d;
                start = c;
            }
        }

        var seen = new HashSet<Vector2I> { start };
        var queue = new Queue<Vector2I>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            Vector2I c = queue.Dequeue();
            result.Add(c);
            for (int k = 0; k < 6; k++)
            {
                Vector2I n = c + HexDirs[k];
                if (set.Contains(n) && seen.Add(n))
                    queue.Enqueue(n);
            }
        }

        result.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
        return result;
    }

    // ── Anchors ─────────────────────────────────────────────────────────────

    /// <summary>From GenerateMap, straight after DetermineLayoutAnchors. The fight's
    /// two points replace the anchors that were worked out from the board's extent,
    /// so every coord token (midpoint, axis:N, player_anchor...) reads against the place.</summary>
    private void ApplyPlaceAnchors()
    {
        if (_activePlace == null || _activeFight == null || Tiles.Count == 0)
            return;

        PlayerLayoutAnchor = NearestTileTo(PlaceToLocal(_activeFight.Party));
        EnemyLayoutAnchor = NearestTileTo(PlaceToLocal(_activeFight.Enemy));
        if (_activeFight.HasMiddle)
            _placeMiddle = NearestTileTo(PlaceToLocal(_activeFight.Middle));   // GetMidpoint now answers with it
        Vector2I mid = GetMidpoint(PlayerLayoutAnchor, EnemyLayoutAnchor);
        _centerCoord = mid;
        // The axis the coord tokens walk, from where the two sides stand, as the
        // board's own derivation has always done. A fight that turns a corner has
        // no single axis; this is the straight line between its ends.
        _layoutAxis = HexDirection.Pick(PlayerLayoutAnchor, EnemyLayoutAnchor, 6);

        if (!Tiles.ContainsKey(mid))
            GD.PushWarning($"[Place] '{_activePlace.Id}' fight '{_activeFight.Id}': the ground between the two sides ({mid}) is off the board. A reach fight seeds the enemy there. Move a point, or give the fight a \"middle\".");
        if (PlayerLayoutAnchor == EnemyLayoutAnchor)
            GD.PushWarning($"[Place] '{_activePlace.Id}' fight '{_activeFight.Id}': the party and the enemy stand on the same tile.");

        GD.Print($"[Place] '{_activePlace.Id}' fight '{_activeFight.Id}': party at {PlayerLayoutAnchor}, " +
                 $"enemy at {EnemyLayoutAnchor}, between them {mid}, axis {_layoutAxis}.");
    }

    /// <summary>From GetMidpoint. The active fight's own middle, when it names one and
    /// the two points asked about are the layout anchors. Null everywhere else, and
    /// GetMidpoint then answers as it always has.</summary>
    private Vector2I? PlaceMiddleBetween(Vector2I a, Vector2I b)
    {
        if (_placeMiddle == null)
            return null;
        bool anchors = (a == PlayerLayoutAnchor && b == EnemyLayoutAnchor)
            || (a == EnemyLayoutAnchor && b == PlayerLayoutAnchor);
        return anchors ? _placeMiddle : null;
    }

    // ── Painting the board ──────────────────────────────────────────────────

    /// <summary>From GenerateMap, after the recipe's skeleton features and before the
    /// spawn plan. Ground first, then buildings, walls and props, so a street never
    /// paves over a house and a prop never lands inside one.</summary>
    private void PaintActivePlace()
    {
        if (_activePlace == null)
            return;

        foreach (var kv in Tiles)
        {
            if (kv.Value == null)
                continue;
            Vector2 point = PlacePointOf(kv.Key);
            PlaceGroundHeight(kv.Value, point);
            if (PlaceGroundAt(_activePlace, point, out TileTerrainType terrain))
                ApplyTerrainType(kv.Value, terrain);
        }

        int onBoard = 0;
        foreach (PlaceBuilding b in _activePlace.Buildings)
        {
            float turn = Mathf.DegToRad(b.Turn);
            Vector3 along = _placeU * Mathf.Cos(turn) + _placeV * Mathf.Sin(turn);
            int before = _placedStructures.Count;
            PlaceStructureAt(PlaceToLocal(b.At), along, b.Length * HexRadius, b.Width * HexRadius,
                b.Style, keepOffBoard: true, tall: b.Tall);
            if (_placedStructures.Count > before && _placedStructures[_placedStructures.Count - 1].Footprint.Count > 0)
                onBoard++;
        }

        var walls = new List<PlaceWall>(_activePlace.Walls);
        var props = new List<PlaceProp>(_activePlace.Props);
        if (_activeFight != null)
        {
            walls.AddRange(_activeFight.Walls);   // this fight's own dressing
            props.AddRange(_activeFight.Props);
        }

        int wallTiles = 0;
        foreach (PlaceWall wall in walls)
        {
            foreach (var kv in Tiles)
            {
                TileData tile = kv.Value;
                if (tile == null || tile.IsBlocked || tile.IsOccupied || IsReserved(kv.Key))
                    continue;
                if (tile.TerrainType == TileTerrainType.Water)
                    continue;
                Vector2 p = PlacePointOf(kv.Key);
                if (PlaceDistanceToLine(p, wall.Points) > PlaceWallReach)
                    continue;
                bool open = false;
                foreach (Vector2 gap in wall.Gaps)
                {
                    if (p.DistanceTo(gap) <= PlaceGapReach)
                    { open = true; break; }
                }
                if (open)
                    continue;
                ApplyObstacle(tile, wall.Kind);
                wallTiles++;
            }
        }

        int propsOnBoard = 0;
        foreach (PlaceProp prop in props)
        {
            Vector2I at = KitAxialAt(PlaceToLocal(prop.At));
            if (!Tiles.ContainsKey(at))
                continue;   // this prop stands in a part of the place the fight does not use
            PaintKitObstacle(at, prop.Kind);
            propsOnBoard++;
        }

        foreach (Vector2I c in _placeBoundary)
        {
            TileData tile = Tiles[c];
            if (tile.ObstacleKind.StartsWith(StructureKindPrefix))
                continue;
            switch (_activePlace.Surround)
            {
                case "forest":
                    ApplyTerrainType(tile, TileTerrainType.Forest);
                    ApplyObstacle(tile, "oldgrowth_tree");
                    break;
                case "masonry":
                    ApplyTerrainType(tile, TileTerrainType.Stone);
                    ApplyObstacle(tile, "abbey_wall");
                    break;
                case "cliff":
                    RaisePlaceCliff(tile, 0);
                    ApplyObstacle(tile, "cliff");
                    break;
            }
        }

        if (PlaceObjectiveKind == CombatObjectiveDef.KindProtect && _activeFight.WardSite is Vector2 ward)
        {
            Vector2I c = KitAxialAt(PlaceToLocal(ward));
            if (Tiles.TryGetValue(c, out TileData site) && site.IsWalkable && !site.IsBlocked && !site.IsHazardous)
                PlaceWardSite = c;
            else
                GD.PushWarning($"[Place] Invalid ward site in {_activeFight.Id} at {c}.");
        }
        if (PlaceObjectiveKind is CombatObjectiveDef.KindDestroy or CombatObjectiveDef.KindSeize
            or CombatObjectiveDef.KindRitual)
        {
            var sites = PlaceObjectiveKind == CombatObjectiveDef.KindRitual && _activeFight.RitualSites.Count > 0
                ? _activeFight.RitualSites : _activeFight.MissionSites;
            foreach (Vector2 site in sites)
            {
                Vector2I c = KitAxialAt(PlaceToLocal(site));
                if (Tiles.TryGetValue(c, out TileData tile) && tile.IsWalkable && !tile.IsBlocked
                    && !_placeMissionSites.Contains(c))
                    _placeMissionSites.Add(c);
            }
        }

        PlanPlaceStages();   // an advancing fight: which tile opens with which gate (below)

        GD.Print($"[Place] '{_activePlace.Id}' painted: {_activePlace.Buildings.Count} building(s), " +
                 $"{onBoard} with ground on the board; {wallTiles} wall tile(s); {propsOnBoard} prop(s) on the board.");
    }

    /// <summary>The ground the place lays at a point: the last patch or path that
    /// covers it (paths are laid over patches, and a later one over an earlier one,
    /// so a street listed after a stream bridges it). False where it lays none.</summary>
    private static bool PlaceGroundAt(PlaceLayout place, Vector2 p, out TileTerrainType terrain)
    {
        terrain = TileTerrainType.Grass;
        bool any = false;
        foreach (PlacePatch patch in place.Patches)
        {
            if (p.DistanceTo(patch.At) > patch.Radius)
                continue;
            terrain = patch.Terrain;
            any = true;
        }
        foreach (PlacePath path in place.Paths)
        {
            if (PlaceDistanceToLine(p, path.Points) > path.Width * 0.5f)
                continue;
            terrain = path.Terrain;
            any = true;
        }
        return any;
    }

    private static float PlaceDistanceToLine(Vector2 p, List<Vector2> points) =>
        PlaceLayout.DistanceToLine(p, points);

    // ── The place past the board ────────────────────────────────────────────

    /// <summary>From GenerateMap, straight after GenerateVistaRing. The streets carry on
    /// across the out-of-bounds ground, and that ground grows nothing under a
    /// building (the grass, flower, rock and tree passes all skip a blocked tile).
    /// Also the one line that says how big this map is.</summary>
    private void PaintPlaceScenery()
    {
        if (_activePlace == null)
            return;

        float slack = KitTileSpacing * 0.3f;
        int paved = 0;
        int underBuildings = 0;
        foreach (var kv in VistaTiles)
        {
            TileData tile = kv.Value;
            if (tile == null)
                continue;

            Vector2 point = PlacePointOf(kv.Key);
            if (_activePlace.Surround is "cliff" or "water" or "forest" or "rift" && !InsidePlaceGround(point))
            {
                switch (_activePlace.Surround)
                {
                    case "cliff":
                        RaisePlaceCliff(tile, tile.VistaRing + 1);
                        break;
                    case "water":
                        ApplyTerrainType(tile, TileTerrainType.Water);
                        break;
                    case "forest":
                        ApplyTerrainType(tile, TileTerrainType.Forest);
                        break;
                    case "rift":
                        ApplyTerrainType(tile, TileTerrainType.Arcane);
                        tile.Height = 0;
                        break;
                }
                tile.IsWalkable = false;
                tile.MoveCost = 999;
                continue;
            }

            PlaceGroundHeight(tile, point);
            if (PlaceGroundAt(_activePlace, point, out TileTerrainType terrain) && tile.TerrainType != terrain)
            {
                ApplyTerrainType(tile, terrain);
                tile.IsWalkable = false;   // as GenerateVistaRing leaves every out-of-bounds tile
                tile.MoveCost = 999;
                paved++;
            }

            Vector3 at = AxialToWorld(kv.Key);
            foreach (PlacedStructure s in _placedStructures)
            {
                if (!s.KeepOffBoard || !InsideStructure(s, at, slack))
                    continue;
                tile.IsBlocked = true;
                underBuildings++;
                break;
            }
        }

        // The place's walls and props past the board: scenery, drawn in one batch
        // per kind (SpawnPlaceScenery). A tile that holds one grows nothing either.
        // A fight's own walls and props are barricades on the board and are not here.
        _placeScenery.Clear();
        foreach (PlaceWall wall in _activePlace.Walls)
        {
            foreach (var kv in VistaTiles)
            {
                TileData tile = kv.Value;
                if (tile?.TileView == null || tile.IsBlocked || tile.TerrainType == TileTerrainType.Water)
                    continue;
                Vector2 p = PlacePointOf(kv.Key);
                if (PlaceDistanceToLine(p, wall.Points) > PlaceWallReach)
                    continue;
                if (wall.Gaps.Exists(gap => p.DistanceTo(gap) <= PlaceGapReach))
                    continue;
                tile.IsBlocked = true;
                _placeScenery.Add((tile, wall.Kind, PlaceWallYaw(p, wall.Points)));
            }
        }
        foreach (PlaceProp prop in _activePlace.Props)
        {
            if (!VistaTiles.TryGetValue(KitAxialAt(PlaceToLocal(prop.At)), out TileData tile))
                continue;
            if (tile?.TileView == null || tile.IsBlocked || tile.TerrainType == TileTerrainType.Water)
                continue;
            tile.IsBlocked = true;
            _placeScenery.Add((tile, prop.Kind, 0f));
        }

        if (_activePlace.EdgeCover.Length > 0)
        {
            // Where a dry track continues outside this particular fight, mark
            // the far side of the seam. Never put a fence on open water or a drop.
            foreach (TileData tile in VistaTiles.Values)
            {
                if (tile.VistaRing != 0 || tile.IsBlocked || tile.TerrainType == TileTerrainType.Water
                    || !InsidePlaceGround(PlacePointOf(tile.Axial)))
                    continue;
                foreach (Vector2I dir in HexDirs)
                {
                    if (!Tiles.TryGetValue(tile.Axial + dir, out TileData near) || !near.IsWalkable || near.IsBlocked)
                        continue;
                    Vector3 across = AxialToWorld(dir);
                    tile.IsBlocked = true;
                    _placeScenery.Add((tile, _activePlace.EdgeCover, Mathf.Atan2(across.X, across.Z)));
                    break;
                }
            }
        }

        int walkable = 0;
        foreach (TileData tile in Tiles.Values)
            if (tile != null && tile.IsWalkable && !tile.IsBlocked)
                walkable++;
        int standing = 0;
        foreach (PlacedStructure s in _placedStructures)
            if (s.KeepOffBoard && s.Footprint.Count == 0)
                standing++;

        GD.Print($"[Place] '{_activePlace.Id}' fight '{_activeFight.Id}': {Tiles.Count} tile(s) on the board, " +
                 $"{walkable} open; {VistaTiles.Count} tile(s) of ground past it, {paved} paved, " +
                 $"{underBuildings} under buildings; {standing} building(s) wholly past the board; " +
                 $"{_placeScenery.Count} piece(s) of fence, wall and prop past it.");
    }

    /// <summary>The direction, in the grid's own space, a wall runs at the point of it
    /// nearest `p`, as a turn about the vertical for a box whose long side is its local X.</summary>
    private float PlaceWallYaw(Vector2 p, List<Vector2> points)
    {
        Vector2 dir = Vector2.Right;
        float best = float.MaxValue;
        for (int i = 0; i + 1 < points.Count; i++)
        {
            Vector2 a = points[i];
            Vector2 ab = points[i + 1] - a;
            float lengthSquared = ab.LengthSquared();
            if (lengthSquared < 0.0001f)
                continue;
            float t = Mathf.Clamp((p - a).Dot(ab) / lengthSquared, 0f, 1f);
            float d = p.DistanceTo(a + ab * t);
            if (d < best)
            {
                best = d;
                dir = ab / Mathf.Sqrt(lengthSquared);
            }
        }
        Vector3 local = PlaceToLocal(dir);
        return Mathf.Atan2(-local.Z, local.X);
    }

    // ── Advancing fights: stages, gates and sealed ground ───────────────────
    //
    // docs/advancing_fights_v1.md. Every stage's ground is on the board from the
    // start. A tile of a stage not yet open is sealed: not walkable, so no unit
    // can stand on it, be moved onto it or be placed on it (TileData.CanEnter),
    // and arrivals and spawns pass it over. It keeps its ground, its buildings
    // and its grass, and is drawn as it will be. CombatManager.Stages.cs decides
    // when a stage opens; this side only knows which tile belongs to which.

    /// <summary>Each board tile's stage: 0 = open from the start.</summary>
    private readonly Dictionary<Vector2I, int> _placeStageOf = new();
    private readonly List<List<Vector2I>> _placeStageGates = new();
    private readonly List<Vector2I> _placeStageWinch = new();
    private readonly List<Vector2I> _placeStagePost = new();
    private readonly List<HashSet<Vector2I>> _placeStageSealed = new();
    private readonly List<List<Vector2I>> _placeStageSites = new();

    /// <summary>What a set piece says about a marked tile, for the hover text. Drawn state:
    /// CombatManager.SetPieces.cs fills it whenever it draws its marks.</summary>
    internal static readonly Dictionary<TileData, string> PlaceMarkNotes = new();

    /// <summary>Every tile sealed right now, for the hover text. One grid is live at a time.</summary>
    private static readonly HashSet<TileData> PlaceSealedTiles = new();

    /// <summary>How many stages of the active fight wait behind a gate. 0 on every ordinary map.</summary>
    public int PlaceGatedStages => Math.Max(0, _placeStageGates.Count - 1);

    /// <summary>The gate tiles of stage `stage` (1 = behind the first gate).</summary>
    public IReadOnlyList<Vector2I> PlaceStageGate(int stage) =>
        stage >= 1 && stage < _placeStageGates.Count ? _placeStageGates[stage] : new List<Vector2I>();

    public Vector2I PlaceStageWinch(int stage) =>
        stage >= 1 && stage < _placeStageWinch.Count ? _placeStageWinch[stage] : Vector2I.Zero;

    public Vector2I PlaceStagePost(int stage) =>
        stage >= 1 && stage < _placeStagePost.Count ? _placeStagePost[stage] : Vector2I.Zero;

    /// <summary>False when only the fight's own rule opens this stage's gate.</summary>
    public bool PlaceStageHasWinch(int stage) =>
        stage >= 1 && stage < PlaceGatedStages + 1 && !_activeFight.Stages[stage].Held;

    /// <summary>The tiles a stage's own rule uses, in the place file's order. Stage 0 has none.</summary>
    public IReadOnlyList<Vector2I> PlaceStageSites(int stage) =>
        stage >= 1 && stage < _placeStageSites.Count ? _placeStageSites[stage] : new List<Vector2I>();

    /// <summary>Hover text for a sealed tile, or null for any other tile. Instruction
    /// text: it says what the ground is and what changes it.</summary>
    public static string PlaceSealedNote(TileData tile) =>
        tile != null && PlaceSealedTiles.Contains(tile)
            ? "Not in the fight yet. Open the gate ahead to fight here."
            : null;

    private void ClearPlaceStages()
    {
        _placeStageOf.Clear();
        _placeStageGates.Clear();
        _placeStageWinch.Clear();
        _placeStagePost.Clear();
        _placeStageSealed.Clear();
        _placeStageSites.Clear();
        PlaceSealedTiles.Clear();
        PlaceMarkNotes.Clear();
    }

    /// <summary>From PaintActivePlace. Works out each tile's stage, and lists the gate
    /// pieces and winches as map objects for CombatManager to stand on the board.</summary>
    private void PlanPlaceStages()
    {
        ClearPlaceStages();
        if (_activePlace == null || _activeFight == null || _activeFight.Stages.Count < 2)
            return;

        var stageAreas = new List<List<PlaceArea>>();
        foreach (PlaceStage stage in _activeFight.Stages)
        {
            var areas = new List<PlaceArea>();
            foreach (string id in stage.Areas)
            {
                PlaceArea area = _activePlace.FindArea(id);
                if (area != null)
                    areas.Add(area);
            }
            stageAreas.Add(areas);
            _placeStageGates.Add(new List<Vector2I>());
            _placeStageWinch.Add(Vector2I.Zero);
            _placeStagePost.Add(Vector2I.Zero);
            _placeStageSealed.Add(new HashSet<Vector2I>());
            _placeStageSites.Add(new List<Vector2I>());
        }

        foreach (Vector2I coord in Tiles.Keys)
        {
            Vector2 p = PlacePointOf(coord);
            int found = 1;   // ground in no stage's areas opens with the first gate
            for (int i = 0; i < stageAreas.Count; i++)
            {
                if (!stageAreas[i].Exists(area => area.Contains(p)))
                    continue;
                found = i;
                break;
            }
            _placeStageOf[coord] = found;
        }

        for (int i = 1; i < _activeFight.Stages.Count; i++)
        {
            PlaceStage stage = _activeFight.Stages[i];
            foreach (Vector2 point in stage.Gate)
            {
                Vector2I at = KitAxialAt(PlaceToLocal(point));
                if (!Tiles.TryGetValue(at, out TileData tile) || tile == null)
                    continue;
                if (!tile.IsWalkable || tile.IsBlocked || _placeStageGates[i].Contains(at))
                    continue;   // a fence or a prop already closes this tile
                _placeStageGates[i].Add(at);
                _placeStageOf[at] = i;          // the gate's own ground opens with it
                PendingMapObjects.Add((at, "barricade_gate", 1));
            }

            // The winch stands on ground that is open before this gate is.
            if (!stage.Held)
            {
                Vector2I winch = NearestTileTo(PlaceToLocal(stage.Winch));
                _placeStageWinch[i] = winch;
                _placeStageOf[winch] = Math.Min(_placeStageOf.TryGetValue(winch, out int was) ? was : i - 1, i - 1);
                PendingMapObjects.Add((winch, "gate_winch", 1));
            }

            foreach (Vector2 point in stage.Sites)
            {
                Vector2I at = NearestTileTo(PlaceToLocal(point));
                if (!Tiles[at].IsWalkable || Tiles[at].IsBlocked || _placeStageSites[i].Contains(at))
                    GD.PushWarning($"[Place] '{_activePlace.Id}' fight '{_activeFight.Id}': site {point} of stage {i + 1} is not free ground.");
                _placeStageSites[i].Add(at);
            }

            _placeStagePost[i] = NearestTileTo(PlaceToLocal(stage.Post));
            GD.Print($"[Place] stage {i + 1}: gate of {_placeStageGates[i].Count} tile(s), " +
                     $"{(!stage.Held ? $"winch at {_placeStageWinch[i]}" : "no winch")}, post at {_placeStagePost[i]}.");
        }
    }

    /// <summary>From CombatManager, once the map's objects stand (a gate piece cannot be
    /// stood on sealed ground). Seals every open tile of every stage behind a gate.</summary>
    public void SealPlaceStages()
    {
        int sealedCount = 0;
        foreach (var kv in _placeStageOf)
        {
            if (kv.Value < 1 || !Tiles.TryGetValue(kv.Key, out TileData tile) || tile == null)
                continue;
            if (!tile.IsWalkable || tile.IsBlocked)
                continue;   // a building, a fence, water: closed already, and stays as it is
            // A tile something stands on (a gate piece, a crate) is left walkable under
            // it, as every occupied tile is, and sealed by ReassertPlaceSeals the
            // moment it is empty.
            if (!tile.IsOccupied)
                tile.IsWalkable = false;
            _placeStageSealed[kv.Value].Add(kv.Key);
            PlaceSealedTiles.Add(tile);
            sealedCount++;
        }
        if (_placeStageGates.Count > 1)
            GD.Print($"[Place] {sealedCount} tile(s) sealed behind {PlaceGatedStages} gate(s).");
    }

    /// <summary>Opens stage `stage`: its sealed tiles can be walked again. Returns how many.</summary>
    public int OpenPlaceStage(int stage)
    {
        if (stage < 1 || stage >= _placeStageSealed.Count)
            return 0;
        int opened = 0;
        foreach (Vector2I coord in _placeStageSealed[stage])
        {
            if (!Tiles.TryGetValue(coord, out TileData tile) || tile == null)
                continue;
            PlaceSealedTiles.Remove(tile);
            if (tile.IsBlocked || tile.TerrainType == TileTerrainType.Water)
                continue;   // something was built or flooded here while it was sealed
            tile.IsWalkable = true;
            opened++;
        }
        _placeStageSealed[stage].Clear();
        return opened;
    }

    /// <summary>Keeps sealed ground sealed. A card that changes a tile's ground can make
    /// it walkable again as a side effect, and a tile that had something standing
    /// on it when the ground was sealed is only sealed once that is gone; this
    /// does both. Cheap: one pass over the tiles still sealed.</summary>
    public void ReassertPlaceSeals()
    {
        foreach (HashSet<Vector2I> sealedTiles in _placeStageSealed)
            foreach (Vector2I coord in sealedTiles)
                if (Tiles.TryGetValue(coord, out TileData tile) && tile != null && tile.IsWalkable && !tile.IsOccupied)
                    tile.IsWalkable = false;
    }

    // ── Blockout trees ──────────────────────────────────────────────────────

    // Stand each plank on the ground mesh under its centre. Keep the timber
    // narrower than the walkable strip so the edges and highlights stay visible.
    private void SpawnBoardwalks(Node parent, Vector3 origin)
    {
        if (_activePlace == null)
            return;

        var boards = new List<Transform3D>();
        var colours = new List<Color>();
        foreach (PlacePath path in _activePlace.Paths)
        {
            if (!path.Boardwalk)
                continue;
            for (int i = 1; i < path.Points.Count; i++)
            {
                Vector3 start = PlaceToLocal(path.Points[i - 1]);
                Vector3 run = PlaceToLocal(path.Points[i]) - start;
                float length = run.Length();
                if (length < 0.01f)
                    continue;
                int count = Mathf.CeilToInt(length / 0.55f);
                float width = Mathf.Min(path.Width * 0.74f, 2.5f) * HexRadius;
                Basis basis = new Basis(Vector3.Up, Mathf.Atan2(run.X, run.Z))
                    * Basis.Identity.Scaled(new Vector3(width, 0.14f, length / count * 0.92f));
                for (int j = 0; j < count; j++)
                {
                    Vector3 point = start + run * ((j + 0.5f) / count);
                    TileData tile = GetTileOrVista(KitAxialAt(point));
                    if (tile?.TileView == null || tile.IsBlocked || tile.TerrainType == TileTerrainType.Water)
                        continue;
                    Vector3 at = origin + point;
                    at.Y = SampleGrassSurfaceY(tile, at.X, at.Z) - 0.035f;
                    boards.Add(new Transform3D(basis, at));
                    colours.Add(KitTimber.Lightened(0.09f + (j % 3) * 0.045f));
                }
            }
        }
        if (boards.Count == 0)
            return;
        var mesh = new BoxMesh
        {
            Size = Vector3.One,
            Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f },
        };
        PlaceTreeBatch(parent, "Boardwalks", mesh, boards, colours);
    }

    private static readonly Color PlaceTreeLeaf = new(0.20f, 0.36f, 0.17f);
    private static readonly Color PlaceTreeBark = new(0.33f, 0.25f, 0.18f);
    private const float PlaceTreeNodeDepth = 500f;

    /// <summary>How big a fence, wall or prop past the board is drawn against the same
    /// kind on it.</summary>
    private const float PlaceSceneryScale = 0.8f;

    /// <summary>From SpawnPlacedStructures. A place's woodland past the board is forest
    /// ground, and forest ground is only a darker green until the canopy meshes are
    /// assigned (CanopyMeshes is empty in every scene, so SpawnCanopyProps skips).
    /// This stands a placeholder tree, a trunk and a cone, on most of those tiles so
    /// a copse reads as a copse. Two draw calls however many trees. Where and how
    /// tall each tree is comes from its tile's coordinates, so a village's trees are
    /// the same on every visit. A tree in the solid forest boundary gets a trunk
    /// on its exact tile. Keep those even when scenery gets canopy meshes.</summary>
    private void SpawnPlaceTrees(Node parent)
    {
        if (_activePlace == null)
            return;

        var trunks = new List<Transform3D>();
        var crowns = new List<Transform3D>();
        var shades = new List<Color>();
        foreach (var kv in VistaTiles)
        {
            TileData tile = kv.Value;
            if (tile?.TileView != null && !tile.IsBlocked && tile.TerrainType == TileTerrainType.Forest)
                AddTree(tile, false);
        }
        foreach (Vector2I c in _placeBoundary)
            if (Tiles[c].ObstacleKind == "oldgrowth_tree" && Tiles[c].TileView != null)
                AddTree(Tiles[c], true);

        void AddTree(TileData tile, bool solid)
        {
            uint h = PlaceHash(tile.Axial);
            if (!solid && h % 10 >= 7)
                return;   // seven scenery trees in ten

            float jitterX = (((h >> 4) & 0xFF) / 255f - 0.5f) * HexRadius;
            float jitterZ = (((h >> 12) & 0xFF) / 255f - 0.5f) * HexRadius;
            float height = 4.5f + ((h >> 20) & 0xFF) / 255f * 3.5f;
            float spread = 1.3f + ((h >> 8) & 0x3F) / 63f * 0.9f;
            float shade = ((h >> 26) & 0x1F) / 31f;

            if (solid)
            {
                jitterX = jitterZ = 0f;
                height *= 0.75f;
                spread *= 0.77f;
            }
            Vector3 at = tile.TileView.GlobalPosition + new Vector3(jitterX, 0f, jitterZ);
            at.Y = SampleGrassSurfaceY(tile, at.X, at.Z);
            float trunk = height * 0.3f;
            float crown = height - trunk;

            // Both meshes are one unit tall and centred, so the scale is the size.
            float girth = solid ? 3.4f : 1f;
            trunks.Add(new Transform3D(Basis.Identity.Scaled(new Vector3(girth, trunk + 0.6f, girth)),
                at + new Vector3(0f, (trunk - 0.6f) * 0.5f, 0f)));
            crowns.Add(new Transform3D(Basis.Identity.Scaled(new Vector3(spread, crown, spread)),
                at + new Vector3(0f, trunk + crown * 0.5f, 0f)));
            shades.Add(PlaceTreeLeaf.Lightened(shade * 0.16f));
        }
        if (trunks.Count == 0)
            return;

        var trunkMesh = new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.22f, Height = 1f, RadialSegments = 6 };
        trunkMesh.Material = new StandardMaterial3D { AlbedoColor = PlaceTreeBark, Roughness = 1f };
        var crownMesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 1f, Height = 1f, RadialSegments = 7 };
        crownMesh.Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f };

        PlaceTreeBatch(parent, "PlaceTreeTrunks", trunkMesh, trunks, null);
        PlaceTreeBatch(parent, "PlaceTreeCrowns", crownMesh, crowns, shades);
        GD.Print($"[Place] '{_activePlace.Id}': {trunks.Count} placeholder tree(s) on the woodland past the board.");
    }

    /// <summary>One MultiMesh of `mesh` at the given world transforms, cleared with the
    /// obstacles on the next generation.</summary>
    private static void PlaceTreeBatch(Node parent, string name, Mesh mesh, List<Transform3D> at, List<Color> colours)
    {
        var batch = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = colours != null,
            Mesh = mesh,
        };
        batch.InstanceCount = at.Count;   // after the format and the colour flag, which it fixes
        // The node itself sits far below the map and every tree is lifted back up by
        // the same amount. A card that breaks an obstacle frees the generated_obstacle
        // node standing on that tile (within half a metre of it); a node at the world's
        // origin would be taken for the obstacle on the tile there.
        var sunk = new Vector3(0f, -PlaceTreeNodeDepth, 0f);
        for (int i = 0; i < at.Count; i++)
        {
            batch.SetInstanceTransform(i, new Transform3D(at[i].Basis, at[i].Origin - sunk));
            if (colours != null)
                batch.SetInstanceColor(i, colours[i]);
        }

        var node = new MultiMeshInstance3D { Name = name, Multimesh = batch };
        parent.AddChild(node);
        node.GlobalTransform = new Transform3D(Basis.Identity, sunk);
        node.AddToGroup("generated_obstacle");
    }

    /// <summary>From SpawnPlacedStructures. Draws the place's fences, walls and props
    /// past the board (PaintPlaceScenery listed them). Looks only: nothing out
    /// there can be walked to, hit or broken. One batch per obstacle kind, in the
    /// catalog's colour and at its height, in the three placeholder shapes the
    /// board's own obstacles use (a slab along the wall's line, a round pillar, a
    /// hex block).</summary>
    private void SpawnPlaceScenery(Node parent)
    {
        if (_activePlace == null || _placeScenery.Count == 0)
            return;

        var byKind = new Dictionary<string, List<Transform3D>>();
        var specs = new Dictionary<string, ObstacleSpec>();
        foreach ((TileData tile, string kindOrRole, float yaw) in _placeScenery)
        {
            if (tile?.TileView == null)
                continue;
            string kind = ResolveObstacleKind(kindOrRole) ?? "";
            if (!specs.TryGetValue(kind, out ObstacleSpec spec))
            {
                spec = ObstacleCatalog.GetOrFallback(kind);
                specs[kind] = spec;
                byKind[kind] = new List<Transform3D>();
            }

            // Scenery stands a little smaller than the same thing on the board, so
            // the eye goes to the fight.
            float height = (spec.Height > 0f ? spec.Height : DefaultPlaceholderHeight(spec, spec.IsLow)) * PlaceSceneryScale;
            Vector3 at = tile.TileView.GlobalPosition;
            at.Y = SampleGrassSurfaceY(tile, at.X, at.Z) + height * 0.5f;

            // Every mesh below is one unit on each side, so the scale is the size.
            Basis basis = spec.Silhouette == ObstacleSilhouette.Slab
                ? new Basis(Vector3.Up, yaw).Scaled(new Vector3(1f, height, 1f)) * Basis.Identity.Scaled(new Vector3(KitTileSpacing * 1.04f, 1f, HexRadius * 0.4f))
                : Basis.Identity.Scaled(new Vector3(1f, height, 1f));
            byKind[kind].Add(new Transform3D(basis, at));
        }

        foreach (var kv in byKind)
        {
            ObstacleSpec spec = specs[kv.Key];
            Mesh mesh;
            if (spec.Silhouette == ObstacleSilhouette.Slab)
                mesh = new BoxMesh { Size = Vector3.One };
            else if (spec.Silhouette == ObstacleSilhouette.Pillar)
                mesh = new CylinderMesh { TopRadius = HexRadius * 0.42f, BottomRadius = HexRadius * 0.46f, Height = 1f, RadialSegments = 10 };
            else
                mesh = new CylinderMesh
                {
                    TopRadius = HexRadius * 0.74f * PlaceSceneryScale,
                    BottomRadius = HexRadius * 0.8f * PlaceSceneryScale,
                    Height = 1f,
                    RadialSegments = 6,
                };
            // And duller: half way to grey, then a shade darker. A hayrick past the
            // board is straw, not a signal.
            float grey = spec.Color.Luminance;
            Color muted = spec.Color.Lerp(new Color(grey, grey, grey), 0.5f).Darkened(0.12f);
            ((PrimitiveMesh)mesh).Material = new StandardMaterial3D { AlbedoColor = muted, Roughness = 1f };
            PlaceTreeBatch(parent, $"PlaceScenery_{kv.Key}", mesh, kv.Value, null);
        }
    }

    /// <summary>A number from a tile's coordinates, the same on every machine.</summary>
    private static uint PlaceHash(Vector2I coord)
    {
        unchecked
        {
            uint h = (uint)(coord.X * 73856093) ^ (uint)(coord.Y * 19349663);
            h ^= h >> 13;
            h *= 0x5bd1e995u;
            h ^= h >> 15;
            h *= 0x2c1b3c6du;
            h ^= h >> 12;
            return h;
        }
    }
}
