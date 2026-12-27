using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// WorldGenerator.cs
//
// Purpose:        Seeded, headless generator for one cycle's
//                 Civ-scale world. Produces a WorldData (tile
//                 array + POIs + staging) and the paired
//                 KingdomState dictionary + CampaignState, by:
//                   1. sampling OverworldField across the whole
//                      surface for coherent terrain,
//                   2. partitioning the surface into contiguous
//                      territories (graph-Voronoi from seeded
//                      capitals) with faction + tier + corruption,
//                   3. handing the territories to the existing
//                      CampaignGenerator for archmage placement
//                      (betrayal weight + co-conspirator intact),
//                   4. scattering POIs (mostly undiscovered) and
//                      seeding the first staging point.
//                 No Godot nodes are instantiated; this runs and
//                 verifies headless (Phase 1a).
// Layer:          System
// Collaborators:  OverworldField.cs (terrain noise),
//                 RegionLoader.cs (palette presets),
//                 CampaignGenerator.cs (archmage seam),
//                 FactionRegistry.cs, KingdomState.cs,
//                 WorldData.cs (output), CycleState.cs (stores),
//                 TerrainClass.cs (land/water predicates)
// See:            single_world_refactor_v2.docx §3.2, §8 (Phase 1a)
// ============================================================

/// <summary>Everything one generated world needs, returned together.</summary>
public class GeneratedWorldData
{
    public WorldData World = new();
    public Dictionary<string, KingdomState> Kingdoms = new();
    public CampaignState Campaign = new();
    public CouncilState Council = new();
}

/// <summary>Builds a complete Civ-scale world from a seed. Headless.</summary>
public static class WorldGenerator
{
    private const string CONVERGENCE_ID = "the_convergence";

    // Defaults; overridable via the parameter object.
    public class Params
    {
        public int Width = 158;
        public int Height = 96;
        public int KingdomCount = 10;     // territories partitioned across the surface
        public float WaterLevel = 0.30f;  // elevation below this is unwalkable water (avoid as capitals/POIs)
        public int PoiPerKingdom = 12;
        public int PreDiscoveredPois = 3; // POIs visible from the start, near the staging point
        public ContinentStyle? ContinentStyleOverride = null; // null = roll the continent style from the seed; set to force one (debug).

        // ── Founding-scenario levers (defaults reproduce shipping behaviour) ──
        // Fractional start-capital hint (0..1 of Width/Height); < 0 = legacy
        // interior-third random. Both must be >= 0 to take effect.
        public float StartHintX = -1f;
        public float StartHintY = -1f;
        // One knob, two coupled effects: scales where the Convergence lands (as a
        // fraction of the max capital distance) AND the tier-ramp steepness.
        // 1.0 = shipping; < 1 nearer + steeper; > 1 farther-clamped + gentler.
        public float ConvergenceDistanceBias = 1f;
        // Bootstrap staging outposts seeded near home (1..3). 2 = shipping.
        public int StartingOutposts = 2;
        // Seeded PlayerInfluence at the home kingdom. 25 = shipping.
        public int StartInfluence = 25;

        public float CityStudFraction = 0.55f;   // fraction of a city's tiles that get a POI
        public float TownStudFraction = 0.50f;
        public int WildPoiPerKingdom = 8;         // wilderness scatter: 5 -> 8 with story places (W1, 2026-11-02); was PoiPerKingdom=12

        // C3 (docs/main_story_outline_v1.md R3): the save's pinned co-conspirator, placed in the
        // last tier-3 region. "" leaves the placement to the shuffle, as before.
        public string CoConspirator = "";
    }

    public static GeneratedWorldData Generate(int seed, string playerSchool, Params p = null)
    {
        p ??= new Params();
        var rng = new RandomNumberGenerator { Seed = (ulong)seed };

        var world = new WorldData
        {
            Width = p.Width,
            Height = p.Height,
            Tiles = new WorldTile[p.Width * p.Height],
        };

        // ── 1. Terrain across the whole surface ──────────────────────────
        FillTerrain(world, seed, p.ContinentStyleOverride);

        // ── 1b. Orogenic uplift into the elevation field. Runs before
        // hydrology + territories so ranges are present when rivers drain and
        // capitals place. Terrain for the high bands is stamped post-reclassify.
        MountainShaper.RaiseElevation(world, seed);

        // ── 1c. Hydrology: depression-fill the uplifted surface into inland
        // Lakes, then trace flow accumulation into river EDGES. Before territories
        // so lakes aren't owned and rivers exist for later road routing.
        Hydrology.Apply(world);

        // ── 2. Territory partition (capitals → graph Voronoi) ────────────
        var capitals = PlaceCapitals(world, p, rng);   // one per kingdom
        var kingdomIds = AssignTerritories(world, capitals);

        var start = capitals[0];
        // Convergence: the capital whose distance from the start is closest to
        // (bias × the max capital distance). bias 1.0 => the farthest capital
        // (shipping behaviour, since abs-diff is minimised at the max); bias < 1
        // => a nearer capital, shortening the ramp.
        int maxCapDist = capitals.Skip(1).Max(c => Dist(c, start));
        int targetConvDist = Mathf.RoundToInt(
            Mathf.Clamp(p.ConvergenceDistanceBias, 0.1f, 4f) * maxCapDist);
        var convergence = capitals
            .Skip(1)
            .OrderBy(c => Mathf.Abs(Dist(c, start) - targetConvDist))
            .First();
        world.ConvergenceX = convergence.x;
        world.ConvergenceY = convergence.y;

        // ── 3. Tiers by distance from start; factions per territory ──────
        var tierOf = new Dictionary<string, int>();
        var factionOf = AssignFactions(capitals, kingdomIds, rng);
        int maxDist = 1;
        var distOf = new Dictionary<string, int>();
        foreach (var kvp in capitals.Select((c, i) => (id: kingdomIds[i], c)))
        {
            int d = Dist(kvp.c, start);
            distOf[kvp.id] = d;
            if (d > maxDist)
                maxDist = d;
        }
        foreach (var id in kingdomIds)
            tierOf[id] = DistanceToTier(distOf[id], maxDist, p.ConvergenceDistanceBias);

        // ── 4. Assign each kingdom a REAL region, then place archmagi ────
        // Each kingdom becomes an instance of one of the authored regions
        // (hollow_mire, glacial_threshold, …). This unifies the two region
        // concepts: a kingdom IS a region, so its archmage, encounters,
        // terrain palette and flavor all flow from one assignment. The
        // convergence territory is Kassian's seat → always "the_convergence".
        string convergenceKingdom = kingdomIds[capitals.FindIndex(c => c.x == convergence.x && c.y == convergence.y)];

        // Match each territory to the region whose natural climate/terrain it best
        // fits (geography-driven identity), instead of a blind shuffle. The convergence
        // stays Kassian's seat; leftover territories fall back to frontier_wilds.
        var kingdomRegion = RegionMatcher.Match(world, kingdomIds, convergenceKingdom);

        // Feed the REAL region ids (not kingdom_N) to the campaign generator,
        // so archmagi are placed onto real regions. Tier carries through.
        var placeables = new List<PlaceableRegion>();
        foreach (var id in kingdomIds)
        {
            if (id == convergenceKingdom)
                continue;
            placeables.Add(new PlaceableRegion { Id = kingdomRegion[id], Tier = tierOf[id] });
        }
        var campaign = CampaignGenerator.Generate(seed, playerSchool, placeables, p.CoConspirator);

        // ── 5. KingdomState per territory ────────────────────────────────
        var kingdoms = new Dictionary<string, KingdomState>();
        for (int i = 0; i < capitals.Count; i++)
        {
            string id = kingdomIds[i];
            bool isStart = (i == 0);
            bool isConvergence = (id == convergenceKingdom);
            string region = kingdomRegion[id];
            // Archmage is now looked up by the REAL region id the campaign used.
            string archmageId = isConvergence ? "" : campaign.GetArchmageForRegion(region);

            kingdoms[id] = new KingdomState
            {
                RegionId = id,
                TemplateRegionId = region,
                DisplayName = RegionLoader.LoadOrDefault(region)?.DisplayName ?? id,
                ControllingFactionId = isConvergence ? "" : factionOf[id],
                // By distance from the start, stretched or squeezed by the scenario's
                // convergenceDistanceBias (start_scenarios_curation_v1). The region keeps its
                // own authored difficulty in EnemyDifficultyMult.
                Tier = isConvergence ? 3 : tierOf[id],
                Stability = 50,
                PlayerInfluence = isStart ? p.StartInfluence : 0,
                ArchmageId = archmageId,
            };
            GD.Print($"[WorldGen] {id} -> region '{region}'" +
                     (string.IsNullOrEmpty(archmageId) ? " (no archmage)" : $" (archmage {archmageId})"));
        }

        // ── 5c. Stamp Hills/Mountain from the final (uplifted) elevation,
        // AFTER the per-region repaint so the mountain structure is globally
        // coherent. Lowlands keep their regional identity; biome Volcanic is
        // preserved.
        MountainShaper.ClassifyHighlands(world);

        // ── 5d. Climate: latitude − elevation lapse → a late terrain override.
        // Desert (hot+dry), Tundra (cold), Snow (very cold or tall/cold peaks).
        // After the region repaint + highlands so it wins; before settlements so
        // towns see the final biome.
        Climate.Apply(world, seed);

        // ── 5e. Bathymetry: ocean depth-from-shore, for shallow→deep shading and
        // (later) ship navigation. After all terrain passes settle land/water.
        Bathymetry.Apply(world, seed);

        // ── 5f. Settlements: grow City/Town AREAS (cities on the seats, towns by
        // suitability). Areas only; ScatterPois studs them with POIs next.
        Settlements.Generate(world, kingdoms, capitals, kingdomIds, convergenceKingdom, rng);

        // ── 5g. Roads: MST over each landmass's settlements, stamped as Road on
        // wilderness tiles with bridges where they ford rivers. Before ScatterPois
        // so POIs can land on waystations; after Settlements so the nodes exist.
        Roads.Generate(world);

        // ── 5h. Road-junction towns: a settlement at every road convergence (3+
        // road edges), regardless of the per-kingdom town cap.
        Settlements.AddJunctionTowns(world);

        // ── 5i. Provinces (docs/provinces_v1.md): each kingdom's land cut into about
        // six, seeded on its seat, cities and towns, with borders on rivers and ridges.
        // Draws no RNG, so every later step's output is unchanged by it.
        ProvinceBuilder.Build(world);

        // ── 6. Corruption gradient toward the convergence seat ───────────
        ApplyCorruptionGradient(world, kingdoms, campaign, convergence);

        // ── 6b. Shard sub-regions: one vault footprint per fragment, near a
        // non-convergence seat. BEFORE ScatterPois so wilderness POIs avoid the
        // vault tiles (WildTilesOfKingdom excludes ShardZoneIndex >= 0).
        ShardZones.Generate(world, capitals, kingdomIds, convergenceKingdom, rng);

        // ── 7. POIs (mostly undiscovered) + kingdom seats ────────────────
        ScatterPois(world, kingdoms, convergenceKingdom, capitals, kingdomIds, p, rng);

    // ── 8. Starting staging point + a few pre-discovered POIs ────────
        SeedStaging(world, start, p, rng);

        // ── 9. Courts (Court & Council phase C1) ─────────────────────────
        // Own per-kingdom RNGs (seed ^ FNV1a(kingdomId)). This deliberately
        // does NOT consume from this method's rng, so existing world
        // output is bit-identical with or without court generation.
        var council = CourtGenerator.Generate(seed, kingdoms, convergenceKingdom);

        // ── 9b. Veiled Concord nodes (espionage phase E1c) ───────────────
        // Own RNG (seed ^ FNV1a("veiled_concord")); appends Concord POIs and
        // does NOT consume this method's rng, so world output is unchanged.
        ConcordGenerator.Generate(seed, world, kingdoms, convergenceKingdom);

        GD.Print($"[WorldGenerator] World {p.Width}x{p.Height} seed={seed}: " +
                 $"{kingdoms.Count} territories, convergence='{convergenceKingdom}' " +
                 $"at ({convergence.x},{convergence.y}), " +
                 $"{world.Pois.Count} POIs, {world.StagingPoints.Count} staging point(s).");

        return new GeneratedWorldData { World = world, Kingdoms = kingdoms, Campaign = campaign, Council = council };
    }

    // ── 1. Terrain ───────────────────────────────────────────────────────
    private static void FillTerrain(WorldData world, int seed, ContinentStyle? styleOverride)
    {
        var field = new OverworldField(seed);
        // Lower frequencies than a 15x15 region so biomes read as continental
        // bands rather than noise at world scale.
        field.ElevationFrequency = 0.018f;
        field.MoistureFrequency = 0.013f;
        field.ApplyFrequencies();

        var style = styleOverride ?? ContinentShaper.RollStyle(seed);
        var shape = ContinentShaper.Build(field, world.Width, world.Height, seed, style);
        world.ContinentStyle = style.ToString();

        // LAND-only palette: ocean is decided by the continent mask, not by an
        // elevation threshold, so the Water rule is dropped here.
        var landPalette = LandOnlyWorldPalette();

        for (int y = 0; y < world.Height; y++)
        {
            for (int x = 0; x < world.Width; x++)
            {
                int i = y * world.Width + x;
                float e = shape.Elevation[i];
                float m = field.SampleMoisture01(new Vector2I(x, y));

                var terrain = shape.IsOcean[i]
                    ? (shape.IsEnclosed[i] ? OverworldHex.TerrainType.Lake
                                           : OverworldHex.TerrainType.Water)
                    : field.ClassifyByPalette(landPalette, e, m);

                world.Tiles[i] = new WorldTile
                {
                    Terrain = terrain,
                    Elevation = e,
                    Moisture = m,
                    KingdomId = "",
                    Corruption = 0,
                    Discovery = TileDiscovery.Unseen,
                    PoiIndex = -1,
                    IsStagingPoint = false,
                    SettlementIndex = -1,
                    ShardZoneIndex = -1,
                };
            }
        }

        GD.Print($"[WorldGen] Continent style={style}, land fraction={shape.LandFraction:P0}.");
    }

    /// <summary>The default world palette minus its Water rule. Ocean is set from
    /// the continent mask; this classifies LAND only, on land elevation in [0,1].</summary>
    private static List<OverworldPaletteRule> LandOnlyWorldPalette() => new()
    {
        new() { TerrainName = "Volcanic", MinElevation = 0.88f, MaxMoisture = 0.28f },
        new() { TerrainName = "Mountain", MinElevation = 0.84f },
        new() { TerrainName = "Swamp",    MaxElevation = 0.40f, MinMoisture = 0.66f },
        new() { TerrainName = "Forest",   MinMoisture = 0.55f },
        new() { TerrainName = "Grassland" },
    };

    private static List<OverworldPaletteRule> DefaultWorldPalette() => new()
    {
        // Water threshold lowered (0.30 -> 0.18) to compensate for the field's
        // redistribution, which spreads the low end and would otherwise flood
        // ~37% of the map. 0.18 restores ~19% water (close to the pre-redistribution
        // layout) so continents stay intact for territory/POI placement.
        new() { TerrainName = "Water",    MaxElevation = 0.18f },
        new() { TerrainName = "Volcanic", MinElevation = 0.88f, MaxMoisture = 0.28f },
        new() { TerrainName = "Mountain", MinElevation = 0.84f },
        new() { TerrainName = "Swamp",    MaxElevation = 0.40f, MinMoisture = 0.66f },
        new() { TerrainName = "Forest",   MinMoisture = 0.55f },
        new() { TerrainName = "Grassland" },
    };

    // ── 2. Capitals + territory partition ────────────────────────────────
    private static List<(int x, int y)> PlaceCapitals(WorldData world, Params p,
                                                      RandomNumberGenerator rng)
    {
        // Farthest-point sampling over walkable land so capitals spread out.
        var land = new List<(int x, int y)>();
        for (int y = 0; y < world.Height; y++)
            for (int x = 0; x < world.Width; x++)
            {
                var t = world.GetTile(x, y).Terrain;
                if (TerrainClass.IsLand(t))
                    land.Add((x, y));
            }

        var capitals = new List<(int x, int y)>();
        // First capital = the guild's start. A founding scenario may hint a
        // fractional position (StartHintX/Y in 0..1); snap to the nearest land
        // tile. Otherwise a seeded random land tile in the interior third (so the
        // start isn't jammed in a corner). That is the legacy path, byte-identical.
        if (p.StartHintX >= 0f && p.StartHintY >= 0f && land.Count > 0)
        {
            int hx = Mathf.Clamp(Mathf.RoundToInt(p.StartHintX * (world.Width - 1)), 0, world.Width - 1);
            int hy = Mathf.Clamp(Mathf.RoundToInt(p.StartHintY * (world.Height - 1)), 0, world.Height - 1);
            (int x, int y) best = land[0];
            int bestD = int.MaxValue;
            foreach (var c in land)
            {
                int d = Dist(c, (hx, hy));
                if (d < bestD) { bestD = d; best = c; }
            }
            capitals.Add(best);
        }
        else
        {
            var interior = land.Where(c =>
                c.x > world.Width / 5 && c.x < 4 * world.Width / 5 &&
                c.y > world.Height / 5 && c.y < 4 * world.Height / 5).ToList();
            var pool = interior.Count > 0 ? interior : land;
            capitals.Add(pool[(int)(rng.Randi() % (uint)pool.Count)]);
        }

        while (capitals.Count < p.KingdomCount && capitals.Count < land.Count)
        {
            (int x, int y) best = land[0];
            int bestMin = -1;
            // Sample a subset for speed at world scale rather than scanning all land each time.
            int samples = Mathf.Min(land.Count, 1200);
            for (int s = 0; s < samples; s++)
            {
                var cand = land[(int)(rng.Randi() % (uint)land.Count)];
                int minD = int.MaxValue;
                foreach (var cap in capitals)
                    minD = Mathf.Min(minD, Dist(cand, cap));
                if (minD > bestMin)
                { bestMin = minD; best = cand; }
            }
            capitals.Add(best);
        }
        return capitals;
    }

    // ── Territory cost-flood tuning ──────────────────────────────────────
    // Borders follow terrain: lowlands are cheap (fronts sprawl), elevation above
    // the lowland line ramps cost steeply (fronts stall on ridges), river edges
    // cost extra (fronts meet on rivers), water is impassable (coasts are borders).
    private const float TerritoryElevationWeight = 12f;
    private const float TerritoryLowlandLevel = 0.50f;
    private const float TerritoryRiverWeight = 5f;

    /// <summary>Partitions land among the capitals by a cost-weighted multi-source
    /// flood (a generalized Voronoi: unit cost would reproduce the old nearest-
    /// capital result). Cost is cheap on lowland, steep climbing into highland, and
    /// penalized crossing rivers; water blocks expansion. Borders therefore fall on
    /// ridgelines, rivers, and coasts. Orphaned land with no land-path to any capital
    /// (isolated islands) falls back to nearest-by-hex-distance so every land tile is
    /// still owned. Deterministic for a given world. Returns kingdom ids in capital
    /// order.</summary>
    private static List<string> AssignTerritories(WorldData world, List<(int x, int y)> capitals)
    {
        int w = world.Width, h = world.Height, n = w * h;

        var ids = new List<string>();
        for (int i = 0; i < capitals.Count; i++)
            ids.Add($"kingdom_{i}");

        var owner = new int[n];
        var cost = new float[n];
        var done = new bool[n];
        for (int i = 0; i < n; i++)
        {
            owner[i] = -1;
            cost[i] = float.MaxValue;
        }

        var pq = new PriorityQueue<int, float>();
        for (int i = 0; i < capitals.Count; i++)
        {
            int idx = capitals[i].y * w + capitals[i].x;
            owner[idx] = i;
            cost[idx] = 0f;
            pq.Enqueue(idx, 0f);
        }

        while (pq.Count > 0)
        {
            int cur = pq.Dequeue();
            if (done[cur])
                continue;
            done[cur] = true;

            int cx = cur % w, cy = cur / w;
            foreach (var (nx, ny) in HexCoord.Neighbors(cx, cy, w, h))
            {
                int ni = ny * w + nx;
                if (done[ni] || world.Tiles[ni].IsWater)
                    continue;

                float nc = cost[cur] + EnterCost(world, cx, cy, nx, ny);
                if (nc < cost[ni])
                {
                    cost[ni] = nc;
                    owner[ni] = owner[cur];
                    pq.Enqueue(ni, nc);
                }
            }
        }

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int idx = y * w + x;
                if (world.Tiles[idx].IsWater)
                    continue;

                int o = owner[idx];
                if (o < 0)
                {
                    // Unreachable island: fall back to nearest capital by hex distance
                    // so no land tile is left ownerless (downstream assumes ownership).
                    int best = 0, bestD = int.MaxValue;
                    for (int i = 0; i < capitals.Count; i++)
                    {
                        int d = Dist((x, y), capitals[i]);
                        if (d < bestD)
                        { bestD = d; best = i; }
                    }
                    o = best;
                }
                world.Tiles[idx].KingdomId = ids[o];
            }
        }

        return ids;
    }

    /// <summary>Cost to expand into (toX,toY) from an adjacent owned tile: a unit step
    /// plus a steep ramp for elevation above the lowland line, plus a river-ford
    /// penalty if the crossed edge carries a river.</summary>
    private static float EnterCost(WorldData world, int fromX, int fromY, int toX, int toY)
    {
        var to = world.Tiles[toY * world.Width + toX];
        float elevExcess = Mathf.Max(0f, to.Elevation - TerritoryLowlandLevel);
        float c = 1f + TerritoryElevationWeight * elevExcess;

        int d = TerritoryEdgeDir(fromX, fromY, toX, toY);
        if (d >= 0)
        {
            var from = world.Tiles[fromY * world.Width + fromX];
            if ((from.RiverEdges & (1 << d)) != 0)
                c += TerritoryRiverWeight;
        }
        return c;
    }

    /// <summary>Direction index (0..5, AxialDirections order) from one offset tile to
    /// an adjacent one, matching the river-edge bit convention. -1 if not adjacent.</summary>
    private static int TerritoryEdgeDir(int xa, int ya, int xb, int yb)
    {
        var (qa, ra) = HexCoord.OffsetToAxial(xa, ya);
        var (qb, rb) = HexCoord.OffsetToAxial(xb, yb);
        int dq = qb - qa, dr = rb - ra;
        for (int d = 0; d < 6; d++)
        {
            var (adq, adr) = HexCoord.AxialDirections[d];
            if (adq == dq && adr == dr)
                return d;
        }
        return -1;
    }

    // ── 3. Factions ──────────────────────────────────────────────────────
    private static Dictionary<string, string> AssignFactions(
        List<(int x, int y)> capitals, List<string> kingdomIds,
        RandomNumberGenerator rng)
    {
        var factions = FactionRegistry.All;
        var shuffled = ShuffleList(factions, rng);
        var result = new Dictionary<string, string>();
        // Round-robin factions across territories; coherent already because
        // territories are contiguous regions and neighbors share a capital cluster.
        for (int i = 0; i < kingdomIds.Count; i++)
            result[kingdomIds[i]] = shuffled[i % shuffled.Count].Id;
        return result;
    }

    // ── 6. Corruption gradient ───────────────────────────────────────────
    // ── Region template assignment ───────────────────────────────────────

    /// <summary>In-place Fisher–Yates shuffle using the world RNG, so kingdom→
    /// region assignment is deterministic per seed.</summary>
    private static void ShuffleDeterministic<T>(List<T> list, RandomNumberGenerator rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = (int)(rng.Randi() % (uint)(i + 1));
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private static void ApplyCorruptionGradient(WorldData world,
        Dictionary<string, KingdomState> kingdoms, CampaignState campaign,
        (int x, int y) convergence)
    {
        // Tile-level: a corruption bloom around the seat on the 0–100 scale,
        // falling off with distance. The convergence core starts heavily
        // corrupted; this is the source the per-lunation spread radiates from.
        int bloom = Mathf.Max(world.Width, world.Height) / 6;
        for (int y = 0; y < world.Height; y++)
        {
            for (int x = 0; x < world.Width; x++)
            {
                int d = Dist((x, y), convergence);
                if (d <= bloom)
                {
                    int idx = y * world.Width + x;
                    if (world.Tiles[idx].IsLand)
                    {
                        // 100 at the seat, falling to ~20 at the bloom edge.
                        float t = 1f - (float)d / bloom;
                        int corruption = Mathf.RoundToInt(Mathf.Lerp(20f, 100f, t));
                        world.Tiles[idx].Corruption = (byte)Mathf.Clamp(corruption, 0, 100);
                    }
                }
            }
        }

        // Pre-warm the kingdom whose capital is nearest the seat (excluding the
        // seat's own territory) on the 0–3 territory scale.
        foreach (var kvp in kingdoms)
        {
            if (string.IsNullOrEmpty(kvp.Value.ArchmageId))
                continue;
            if (kvp.Value.Tier >= 3)
                campaign.CorruptionLevels[kvp.Value.TemplateRegionId] = 1;
        }
    }

    // ── 7. POIs ──────────────────────────────────────────────────────────
    private static void ScatterPois(WorldData world,
        Dictionary<string, KingdomState> kingdoms, string convergenceKingdom,
        List<(int x, int y)> capitals, List<string> kingdomIds,
        Params p, RandomNumberGenerator rng)
    {
        // 1. Archmage seats. Each sits at its kingdom's primary (seat) city centre,
        //    and is that city's staging POI.
        //
        // The convergence: Kassian's seat and the final objective. A distinct POI
        // kind so it reads as the endgame target, not a normal capital. Fog-gated like
        // any seat, so it stays hidden until the player reaches it (dramatic reveal).
        // grantsStaging stays FALSE: it's an objective marker, not a deploy point;
        // the assault on it is a later phase and will hook here.
        // Placed once, before the seats (2026-11-02). Inside the loop it was added once
        // per capital, so a world carried a stack of copies on Kassian's seat.
        int convIdx = kingdomIds.IndexOf(convergenceKingdom);
        if (convIdx >= 0 && convIdx < capitals.Count)
            AddPoi(world, capitals[convIdx].x, capitals[convIdx].y,
                   PoiKind.Convergence, convergenceKingdom, grantsStaging: false);
        for (int i = 0; i < capitals.Count; i++)
        {
            string id = kingdomIds[i];
            if (id == convergenceKingdom)
                continue;
            if (!kingdoms.TryGetValue(id, out var ks))
                continue;
            // Every kingdom has a capital/seat. The archmage is the *ruler*, not a
            // precondition for the seat existing. Archmage-less kingdoms are real
            // polities with a minor/unnamed ruler; they still get a seat + label.
            bool hasArchmage = !string.IsNullOrEmpty(ks.ArchmageId);
            AddPoi(world, capitals[i].x, capitals[i].y, PoiKind.Seat, id, grantsStaging: hasArchmage);
        }

        // 2. Stud settlements: cities dense + civilized, towns sparse. Non-seat
        //    cities get a Settlement staging POI at centre (seat cities use the Seat).
        PoiKind[] cityKinds = { PoiKind.Rest, PoiKind.Rest, PoiKind.Negotiation, PoiKind.Narrative, PoiKind.Combat };
        PoiKind[] townKinds = { PoiKind.Rest, PoiKind.Negotiation, PoiKind.Combat };

        foreach (var s in world.Settlements)
        {
            bool isCity = s.Tier == SettlementTier.City;

            if (isCity && !s.IsSeat && world.GetTile(s.CenterX, s.CenterY).PoiIndex < 0)
                AddPoi(world, s.CenterX, s.CenterY, PoiKind.Settlement, s.KingdomId, grantsStaging: true);

            var kinds = isCity ? cityKinds : townKinds;
            float frac = isCity ? p.CityStudFraction : p.TownStudFraction;
            int target = Mathf.RoundToInt(s.Tiles.Count * frac);
            if (isCity)
                target = Mathf.Max(target, 2);

            int placed = 0, attempts = 0, maxAttempts = s.Tiles.Count * 4 + 8;
            while (placed < target && attempts < maxAttempts)
            {
                attempts++;
                var (x, y) = s.Tiles[(int)(rng.Randi() % (uint)s.Tiles.Count)];
                if (world.GetTile(x, y).PoiIndex >= 0)
                    continue;   // occupied (centre seat/staging, or already studded)
                var kind = kinds[(int)(rng.Randi() % (uint)kinds.Length)];
                AddPoi(world, x, y, kind, s.KingdomId, grantsStaging: false);
                placed++;
            }
        }

        // 3. Wilderness scatter on non-settlement tiles. Outposts still grant staging
        //    so the exploration loop can bootstrap from the wild. W1 (knowledge ladder,
        //    ruled 2026-11-02): story and meeting places join the fights, so camps,
        //    lures and rumors have anomalies in the wild to point at. Fights stay at
        //    about three a kingdom on average: 8 places at 3 in 8, where it was 5 at 3 in 5.
        PoiKind[] wildKinds =
        {
            PoiKind.Combat, PoiKind.Combat, PoiKind.Combat,
            PoiKind.Narrative, PoiKind.Narrative, PoiKind.Negotiation,
            PoiKind.Rest, PoiKind.Outpost,
        };

        foreach (var id in kingdomIds)
        {
            if (id == convergenceKingdom)
                continue;
            var tiles = WildTilesOfKingdom(world, id);
            if (tiles.Count == 0)
                continue;

            int count = p.WildPoiPerKingdom;
            var placedList = new List<(int x, int y)>();
            int attempts = 0, maxAttempts = count * 12;

            while (placedList.Count < count && attempts < maxAttempts)
            {
                attempts++;
                var (x, y) = tiles[(int)(rng.Randi() % (uint)tiles.Count)];
                if (world.GetTile(x, y).PoiIndex >= 0)
                    continue;
                if (TooClose(placedList, x, y, 2))
                    continue;

                PoiKind kind = wildKinds[(int)(rng.Randi() % (uint)wildKinds.Length)];
                bool staging = kind == PoiKind.Outpost;
                AddPoi(world, x, y, kind, id, grantsStaging: staging);
                placedList.Add((x, y));
            }

            // K3 (companion_item_systems v2.1 §5a): rescue POIs, found people.
            // At most ONE per kingdom, 35% chance, wilderness only. Rare by
            // design: rescues are the richest recruits narratively, so they
            // must not read as farm nodes. In-window the POI presents as a
            // Narrative site; ExpeditionManager routes it to a rescue
            // encounter when one is warranted.
            if (rng.Randi() % 100 < 35)
            {
                int rAttempts = 0;
                while (rAttempts < 12)
                {
                    rAttempts++;
                    var (x, y) = tiles[(int)(rng.Randi() % (uint)tiles.Count)];
                    if (world.GetTile(x, y).PoiIndex >= 0) continue;
                    if (TooClose(placedList, x, y, 2)) continue;
                    AddPoi(world, x, y, PoiKind.Companion, id, grantsStaging: false);
                    placedList.Add((x, y));
                    break;
                }
            }
        }
    }

    /// <summary>Kingdom land tiles NOT inside any settlement (the wilderness).</summary>
    private static List<(int x, int y)> WildTilesOfKingdom(WorldData world, string id)
    {
        var result = new List<(int x, int y)>();
        for (int y = 0; y < world.Height; y++)
            for (int x = 0; x < world.Width; x++)
            {
                var t = world.GetTile(x, y);
                if (t.KingdomId == id && t.SettlementIndex < 0 && t.ShardZoneIndex < 0)
                    result.Add((x, y));
            }
        return result;
    }

    /// <summary>True if (x,y) is within minDist hexes of any already-placed POI.
    /// Keeps POIs from clumping so windows read as populated, not piled.</summary>
    private static bool TooClose(List<(int x, int y)> placed, int x, int y, int minDist)
    {
        foreach (var (px, py) in placed)
            if (HexCoord.OffsetDistance(px, py, x, y) < minDist)
                return true;
        return false;
    }

    private static void AddPoi(WorldData world, int x, int y, PoiKind kind,
                               string kingdomId, bool grantsStaging)
    {
        int poiIndex = world.Pois.Count;
        world.Pois.Add(new WorldPoi
        {
            X = x,
            Y = y,
            Kind = kind,
            KingdomId = kingdomId,
            Discovered = false,
            GrantsStaging = grantsStaging,
        });
        int idx = y * world.Width + x;
        var t = world.Tiles[idx];
        t.PoiIndex = poiIndex;
        world.Tiles[idx] = t;
    }

    /// <summary>Runtime POI creation for systems outside worldgen (the council tick
    /// siting an Imprisonment gaol). Anchors on the kingdom's Seat, then places the
    /// POI on the nearest kingdom-owned, non-settlement, unoccupied land tile
    /// (WildTilesOfKingdom is land-only; water carries no KingdomId). Marks the POI
    /// discovered and reveals its tile so the marker shows and the rescue is
    /// reachable, and RETURNS the new POI index for the caller to back-reference.
    /// Returns -1 if the kingdom has no seat or no free wild tile.</summary>
    public static int SiteRuntimePoi(WorldData world, PoiKind kind, string kingdomId)
    {
        if (world == null || string.IsNullOrEmpty(kingdomId))
            return -1;

        int capX = -1, capY = -1;
        foreach (var poi in world.Pois)
        {
            if (poi.Kind == PoiKind.Seat && poi.KingdomId == kingdomId)
            { capX = poi.X; capY = poi.Y; break; }
        }
        if (capX < 0)
            return -1; // no seat (convergence, or malformed), so cannot anchor

        int bestX = -1, bestY = -1, bestDist = int.MaxValue;
        foreach (var (x, y) in WildTilesOfKingdom(world, kingdomId))
        {
            if (world.GetTile(x, y).PoiIndex >= 0)
                continue; // occupied
            int d = HexCoord.OffsetDistance(capX, capY, x, y);
            if (d < bestDist)
            { bestDist = d; bestX = x; bestY = y; }
        }
        if (bestX < 0)
            return -1; // no free wild tile in the kingdom

        int index = world.Pois.Count;
        AddPoi(world, bestX, bestY, kind, kingdomId, grantsStaging: false);
        world.Pois[index].Discovered = true; // WorldPoi is a class, so mutate in place

        var t = world.GetTile(bestX, bestY);
        if (t.Discovery == TileDiscovery.Unseen)
        {
            t.Discovery = TileDiscovery.Charted;
            world.SetTile(bestX, bestY, t);
        }
        return index;
    }

    /// <summary>Runtime POI creation anchored on a point rather than a seat (the
    /// blight facet sites beside a shard zone, 2026-09-29). Places <paramref name="kind"/>
    /// on the nearest free wild tile of the kingdom at least <paramref name="minDist"/>
    /// from the anchor (shard footprints are never wild tiles). Discovered and charted
    /// like SiteRuntimePoi. Returns the POI index, or -1.</summary>
    public static int SiteRuntimePoiNear(WorldData world, PoiKind kind, string kingdomId,
                                         int anchorX, int anchorY, int minDist)
    {
        if (world == null || string.IsNullOrEmpty(kingdomId))
            return -1;

        int bestX = -1, bestY = -1, bestDist = int.MaxValue;
        foreach (var (x, y) in WildTilesOfKingdom(world, kingdomId))
        {
            if (world.GetTile(x, y).PoiIndex >= 0)
                continue;
            int d = HexCoord.OffsetDistance(anchorX, anchorY, x, y);
            if (d < minDist || d >= bestDist)
                continue;
            bestDist = d; bestX = x; bestY = y;
        }
        if (bestX < 0)
            return -1;

        int index = world.Pois.Count;
        AddPoi(world, bestX, bestY, kind, kingdomId, grantsStaging: false);
        world.Pois[index].Discovered = true;
        var t = world.GetTile(bestX, bestY);
        if (t.Discovery == TileDiscovery.Unseen)
        {
            t.Discovery = TileDiscovery.Charted;
            world.SetTile(bestX, bestY, t);
        }
        return index;
    }

    // ── 8. Staging ───────────────────────────────────────────────────────
    private static void SeedStaging(WorldData world, (int x, int y) start, Params p,
                                    RandomNumberGenerator rng)
    {
        // Phase 2: the guild's home is a real place in the world, the start capital
        // (capitals[0]), whose seat city hosts the campus. Record the coordinate and
        // flag the settlement so renderers + the campus can locate it.
        world.HomeX = start.x;
        world.HomeY = start.y;
        var homeSettlement = world.SettlementAt(start.x, start.y);
        if (homeSettlement != null)
            homeSettlement.IsGuildHome = true;

        var t = world.GetTile(start.x, start.y);
        t.IsStagingPoint = true;
        t.Discovery = TileDiscovery.Explored; // the start is known
        world.SetTile(start.x, start.y, t);

        world.StagingPoints.Add(new StagingPoint
        {
            X = start.x,
            Y = start.y,
            Name = "Home Camp",
            Source = "Start",
            Available = true,
        });

        string startKingdom = world.GetTile(start.x, start.y).KingdomId ?? "";
        // The Distant (foreign) outpost is the anti-softlock guarantee: always
        // seeded (StartingOutposts >= 1). The near Frontier outpost is convenience,
        // seeded at >= 2 (shipping). An extra Waystation is seeded at >= 3.
        //
        // COST-AWARE SEEDING (2026-08-21 playtest fix): the old rings were
        // crow-flies hex distances (10–12 / 13–18 / 8–14), but the step budget
        // is spent in COST units (forest 2, swamp 3, mountain 4, ford +2), so
        // on rough maps the "near" outpost alone exceeded the whole 40-step
        // OperatingRange. Bands below are ACTUAL walked step cost (Dijkstra over
        // the real movement-cost function): Frontier ≈ half the budget one-way,
        // leaving room for the run's POIs; Distant reachable one-way at ~70–85%
        // of budget (arrival grants staging = free extract, so one-way is the
        // contract); Waystation between. Starting values. Tune in playtest.
        int outposts = Mathf.Clamp(p.StartingOutposts, 1, 3);
        var costMap = StepCostMap(world, start, cap: 64);
        if (outposts >= 2)
            // Near outpost: inside the first window, home kingdom is fine. It bootstraps the loop.
            SeedBootstrapOutpost(world, start, costMap, minCost: 18, maxCost: 24, rng, "Frontier Outpost", foreignTo: null);
        // Distant outpost: MUST be in a different kingdom, so its window reaches foreign ground.
        // This is the anti-softlock guarantee: without it every staging point can stay home.
        SeedBootstrapOutpost(world, start, costMap, minCost: 28, maxCost: 34, rng, "Distant Outpost", foreignTo: startKingdom);
        if (outposts >= 3)
            SeedBootstrapOutpost(world, start, costMap, minCost: 14, maxCost: 20, rng, "Waystation Outpost", foreignTo: null);

        // Pre-discover the nearest few ordinary POIs too, so the first strategic
        // view has texture beyond the guaranteed outposts.
        var nearest = world.Pois
            .Where(poi => !poi.Discovered)
            .Select((poi, i) => (poi, d: Dist((poi.X, poi.Y), start)))
            .OrderBy(t2 => t2.d)
            .Take(p.PreDiscoveredPois);
        foreach (var (poi, _) in nearest)
            poi.Discovered = true;

        // The home ground is known (2026-09-29): the city view a new save
        // lands on must not sit in a black void.
        RevealHomeGround(world, start);
    }

    /// <summary>Radius, in tiles, of the explored ground around the guild's
    /// home at the start of a cycle, at the least. The city's own footprint can
    /// push it wider.</summary>
    public const int HomeExploredMinRadius = 8;

    /// <summary>A charted ring beyond the explored ground: terrain and borders
    /// known, dimmer, so zooming out from the city fades into the unknown rather
    /// than falling off a cliff.</summary>
    public const int HomeChartedRing = 8;

    /// <summary>Ruled 2026-09-29 (Magos): founding a save and opening the city
    /// view for the first time should show explored country, not a lone lit
    /// tile in the dark. Worldgen only ever marked the start tile Explored.
    ///
    /// <para>The radius scales with the home city's footprint: the city view
    /// frames the whole city, and at its pitch and a 16:9 screen the ground
    /// in view reaches a little under twice the city's radius each way, so
    /// twice the radius plus a margin covers the landing frame. Tiles only:
    /// POI discovery keeps its own rule (PreDiscoveredPois, above), so the
    /// home country still has things in it to find. Never downgrades a tile.</para></summary>
    private static void RevealHomeGround(WorldData world, (int x, int y) start)
    {
        if (world == null || !world.InBounds(start.x, start.y))
            return;

        int cityRadius = 0;
        var home = world.SettlementAt(start.x, start.y);
        if (home != null)
        {
            foreach (var (tx, ty) in home.Tiles)
                cityRadius = Mathf.Max(cityRadius, world.HexDistance(start.x, start.y, tx, ty));
        }
        int explored = Mathf.Max(HomeExploredMinRadius, 2 * cityRadius + 4);
        int charted = explored + HomeChartedRing;

        int lit = 0;
        foreach (var (x, y) in world.Disc(start.x, start.y, charted))
        {
            if (!world.TryIndex(x, y, out int i))
                continue;
            var want = world.HexDistance(start.x, start.y, x, y) <= explored
                ? TileDiscovery.Explored
                : TileDiscovery.Charted;
            if ((int)world.Tiles[i].Discovery < (int)want)
            {
                world.Tiles[i].Discovery = want;
                lit++;
            }
        }
        GD.Print($"[WorldGenerator] Home ground: explored radius {explored}, charted to {charted} " +
                 $"(city radius {cityRadius}); {lit} tile(s) revealed.");
    }

    /// <summary>Dijkstra over the REAL expedition movement-cost function, from the
    /// start tile out to <paramref name="cap"/> steps: terrain step cost to enter
    /// (OverworldMovementCost.TerrainStep), road-edge discount, unbridged-ford
    /// penalty. That is the same arithmetic StepCost charges the party, minus
    /// the spell adjustments (no expedition exists at worldgen). Water never
    /// entered.
    /// Returns cost-to-enter per tile index; int.MaxValue = unreachable/beyond cap.
    /// Deliberately duplicates StepCost's edge math with the SHARED constants
    /// (RoadDiscount/FordPenalty) rather than calling it, so worldgen cannot be
    /// perturbed by lingering OverworldSpellEffects static state.</summary>
    private static int[] StepCostMap(WorldData world, (int x, int y) start, int cap)
    {
        var dist = new int[world.Width * world.Height];
        System.Array.Fill(dist, int.MaxValue);
        var pq = new PriorityQueue<(int x, int y), int>();
        dist[start.y * world.Width + start.x] = 0;
        pq.Enqueue(start, 0);

        while (pq.TryDequeue(out var cur, out int d))
        {
            int ci = cur.y * world.Width + cur.x;
            if (d > dist[ci] || d >= cap)
                continue;
            var fromTile = world.GetTile(cur.x, cur.y);
            var (fq, fr) = HexCoord.OffsetToAxial(cur.x, cur.y);
            foreach (var (nx, ny) in HexCoord.Neighbors(cur.x, cur.y, world.Width, world.Height))
            {
                var to = world.GetTile(nx, ny);
                if (to.IsWater)
                    continue;
                int step = OverworldMovementCost.TerrainStep(to.Terrain);
                var (tq, tr) = HexCoord.OffsetToAxial(nx, ny);
                int dir = OverworldMovementCost.EdgeDirection(
                    new Vector2I(fq, fr), new Vector2I(tq, tr));
                if (dir >= 0)
                {
                    int bit = 1 << dir;
                    bool road = (fromTile.RoadEdges & bit) != 0;
                    bool river = (fromTile.RiverEdges & bit) != 0;
                    if (road) step -= OverworldMovementCost.RoadDiscount;
                    if (river && road == false) step += OverworldMovementCost.FordPenalty;
                }
                step = Mathf.Max(1, step);
                int nd = d + step;
                int ni = ny * world.Width + nx;
                if (nd < dist[ni])
                {
                    dist[ni] = nd;
                    pq.Enqueue((nx, ny), nd);
                }
            }
        }
        return dist;
    }

    /// <summary>Force a discovered, staging-granting Outpost POI onto a walkable
    /// land tile whose ACTUAL walked step cost from the start (per
    /// <see cref="StepCostMap"/>) lies in [minCost, maxCost]. The band is
    /// dimensioned against ExpeditionManager.OperatingRange, unlike the old
    /// crow-flies rings. Prefers road-adjacent sites (outposts sit on roads; a
    /// road approach floors near 1/step). Guarantees the exploration loop can
    /// bootstrap a second staging point.</summary>
    private static void SeedBootstrapOutpost(WorldData world, (int x, int y) start,
                                                 int[] costMap, int minCost, int maxCost,
                                                 RandomNumberGenerator rng, string name,
                                                 string foreignTo)
    {
        List<(int x, int y)> candidates = new(), foreignCandidates = new();
        List<(int x, int y)> roadCandidates = new(), foreignRoadCandidates = new();

        void Collect(int lo, int hi)
        {
            candidates.Clear(); foreignCandidates.Clear();
            roadCandidates.Clear(); foreignRoadCandidates.Clear();
            for (int y = 0; y < world.Height; y++)
            {
                for (int x = 0; x < world.Width; x++)
                {
                    int c = costMap[y * world.Width + x];
                    if (c < lo || c > hi)
                        continue;
                    var tile = world.GetTile(x, y);
                    if (tile.IsWater)
                        continue;
                    if (tile.PoiIndex >= 0)
                        continue;
                    if (tile.IsStagingPoint)
                        continue;
                    if (tile.ShardZoneIndex >= 0)
                        continue; // never bootstrap a staging outpost inside a shard vault
                    bool road = tile.RoadEdges != 0;
                    bool foreign = !string.IsNullOrEmpty(foreignTo) &&
                                   !string.IsNullOrEmpty(tile.KingdomId) &&
                                   tile.KingdomId != foreignTo;
                    candidates.Add((x, y));
                    if (road) roadCandidates.Add((x, y));
                    if (foreign) foreignCandidates.Add((x, y));
                    if (foreign && road) foreignRoadCandidates.Add((x, y));
                }
            }
        }

        Collect(minCost, maxCost);
        // A cramped/rough map can leave the band empty (or empty of foreign
        // ground for the anti-softlock outpost): widen upward once before
        // giving up. A farther outpost beats no outpost.
        if (candidates.Count == 0 || (foreignTo != null && foreignCandidates.Count == 0))
        {
            var keepC = candidates; var keepF = foreignCandidates;
            var keepRC = new List<(int x, int y)>(roadCandidates);
            var keepFRC = new List<(int x, int y)>(foreignRoadCandidates);
            Collect(minCost, maxCost + 10);
            if (foreignTo != null && foreignCandidates.Count == 0 && keepC.Count > 0)
            {
                // Widening found no foreign ground either. Restore the tight
                // band so at least the site stays close.
                candidates = keepC; foreignCandidates = keepF;
                roadCandidates = keepRC; foreignRoadCandidates = keepFRC;
            }
        }

        // Preference order: foreign road > foreign > road > anything. Foreign
        // is the softlock guarantee (when required), roads are the approach.
        var pickList =
            (foreignTo != null && foreignRoadCandidates.Count > 0) ? foreignRoadCandidates :
            (foreignTo != null && foreignCandidates.Count > 0) ? foreignCandidates :
            roadCandidates.Count > 0 ? roadCandidates :
            candidates;

        if (foreignTo != null && foreignCandidates.Count == 0)
            GD.PushWarning($"[WorldGenerator] No FOREIGN bootstrap site for '{name}' in cost band " +
                           $"[{minCost},{maxCost}]. Falling back to home kingdom; softlock risk.");

        if (pickList.Count == 0)
        {
            GD.PushWarning($"[WorldGenerator] No bootstrap-outpost site in cost band " +
                           $"[{minCost},{maxCost}]. Staging may not bootstrap.");
            return;
        }

        var (ox, oy) = pickList[(int)(rng.Randi() % (uint)pickList.Count)];
        int poiIndex = world.Pois.Count;
        world.Pois.Add(new WorldPoi
        {
            X = ox,
            Y = oy,
            Kind = PoiKind.Outpost,
            KingdomId = world.GetTile(ox, oy).KingdomId ?? "",
            Discovered = true,
            GrantsStaging = true,
        });
        int idx = oy * world.Width + ox;
        var ot = world.Tiles[idx];
        ot.PoiIndex = poiIndex;
        world.Tiles[idx] = ot;

        GD.Print($"[WorldGenerator] Bootstrap outpost '{name}' at ({ox},{oy}), " +
                 $"walked cost {costMap[oy * world.Width + ox]} steps " +
                 $"(hex distance {Dist((ox, oy), start)}), road-adjacent " +
                 $"{world.GetTile(ox, oy).RoadEdges != 0}, kingdom '{world.GetTile(ox, oy).KingdomId}'.");
    }

    // ── Helpers ──────────────────────────────────────────────────────────
    private static List<(int x, int y)> TilesOfKingdom(WorldData world, string id)
    {
        var result = new List<(int x, int y)>();
        for (int y = 0; y < world.Height; y++)
            for (int x = 0; x < world.Width; x++)
                if (world.GetTile(x, y).KingdomId == id)
                    result.Add((x, y));
        return result;
    }

    // World coords (x,y) ARE offset (col,row). Distance is hexagonal: the
    // world is a Civ-6-style rectangular hex map (flat-top, odd-q).
    private static int Dist((int x, int y) a, (int x, int y) b)
        => HexCoord.OffsetDistance(a.x, a.y, b.x, b.y);

    /// <summary>Per-cycle world seed from a founding base seed. Cycle 1 uses the
    /// base seed VERBATIM (the curated map the scenario was validated/balanced on);
    /// later cycles mix in the cycle number so each timeline differs while the
    /// founding difficulty levers stay constant. Deterministic.</summary>
    public static int DeriveCycleSeed(int baseSeed, int cycleNumber)
    {
        if (cycleNumber <= 1)
            return baseSeed;
        unchecked
        {
            uint h = (uint)baseSeed * 2654435761u;
            h ^= (uint)cycleNumber + 0x9E3779B9u + (h << 6) + (h >> 2);
            return (int)h;
        }
    }

    private static int DistanceToTier(int dist, int maxDist, float bias = 1f)
    {
        if (maxDist <= 0)
            return 1;
        float t = (float)dist / maxDist;
        // bias > 1 stretches the ramp (more of the map stays tier 1); bias < 1
        // compresses it (tier 3 reached sooner). bias 1.0 leaves t unchanged.
        if (bias > 0f)
            t /= bias;
        if (t < 0.34f)
            return 1;
        if (t < 0.67f)
            return 2;
        return 3;
    }

    private static List<T> ShuffleList<T>(List<T> list, RandomNumberGenerator rng)
    {
        var result = new List<T>(list);
        for (int i = result.Count - 1; i > 0; i--)
        {
            int j = (int)(rng.Randi() % (uint)(i + 1));
            (result[i], result[j]) = (result[j], result[i]);
        }
        return result;
    }
}
