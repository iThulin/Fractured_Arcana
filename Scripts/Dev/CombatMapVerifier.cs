using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatMapVerifier.cs
//
// Purpose:        Exercise map generation at the live scene scale,
//                 including the paths available before each gate.
// Layer:          Dev
// Collaborators:  GameBootstrap.cs, HexGridManager.Places.cs,
//                 HexGridManager.Tactics.cs
// See:            docs/combat_map_approaches_v1.md, docs/pass_and_siege_places_v1.md,
//                 docs/field_places_v1.md, docs/place_defence_v1.md
// ============================================================

internal static class CombatMapVerifier
{
    // godot --headless -- --verify-maps
    internal static bool Run(Node host)
    {
        try
        {
            PackedScene scene = GD.Load<PackedScene>("res://Scenes/Combat/Battlefield.tscn");
            foreach (int seed in new[] { 1, 4, 9, 11, 12, 16, 23 })
            {
                string site = Check(host, scene, seed, "village_place", false);
                Require(site == Check(host, scene, seed, "village_place", true), "Reach changed the site");
                Require(site == Check(host, scene, seed, "village_push", true), "Push changed the site");
            }
            Require(Check(host, scene, 1, "village_authored", true) == "village", "Authored village missing");
            Check(host, scene, 1, "rolling_hills", false);
            Check(host, scene, 2, "ford", false);
            foreach (string recipe in new[] { "pass_ruins", "siege_lines" })
            {
                var fights = new HashSet<string>();
                foreach (int seed in new[] { 1, 2, 23, 24 })
                    fights.Add(Check(host, scene, seed, recipe, false));
                Require(fights.Count == 2, $"Missing fight for {recipe}");
                CheckSetPiece(host, scene, recipe);
            }
            CheckFieldPlaces(host, scene);
            CheckComparisons(host, scene);
            foreach (string recipe in new[] { "pass_ruins", "village_place" })
            {
                var capture = EncounterDirector.TemplatesForRecipe(recipe)
                    .Single(t => t.Objective.Kind == CombatObjectiveDef.KindCapture);
                foreach (int seed in new[] { 1, 2, 9, 12, 23, 24 })
                    Check(host, scene, seed, recipe, false, capture);
            }
            var raid = new CombatOutcome
            {
                TemplateId = "harbour_raid",
                ObjectiveKind = CombatObjectiveDef.KindSeize,
                Result = CombatResult.Victory,
                EndKind = CombatEndKind.Objective,
            };
            Require(raid.CargoGold == CombatOutcome.HarbourBonus, "Missing extraction bonus");
            raid.EndKind = CombatEndKind.Annihilated;
            Require(raid.CargoGold == 0, "Clear paid the extraction bonus");
            raid.EndKind = CombatEndKind.Objective;
            raid.Result = CombatResult.Withdrawn;
            Require(raid.CargoGold == 0, "Withdrawal paid the extraction bonus");
            GD.Print("[MapCheck] Passed all combat map checks.");
            return true;
        }
        catch (Exception error)
        {
            GD.PrintErr($"[MapCheck] {error}");
            return false;
        }
    }

    // A comparison only isolates the mission when it preserves both the
    // layout and its walkable terrain. Objects and guards may change.
    private static void CheckComparisons(Node host, PackedScene scene)
    {
        foreach (var (a, b) in CombatDebugLauncher.Comparisons)
        {
            var first = EncounterDirector.DebugTemplate(a);
            var second = EncounterDirector.DebugTemplate(b);
            Require(first != null && second != null && first.Recipes.Count == 1 &&
                first.Recipes.SequenceEqual(second.Recipes), $"Incompatible templates {a}, {b}");
            string recipe = first.Recipes[0];
            foreach (int seed in recipe == "village_place" ? new[] { 9, 12 } : new[] { 1, 2 })
            {
                string Surface(HexGridManager grid) => grid.ActiveFightId + "/" +
                    string.Join("|", grid.Tiles.Values.Select(t =>
                        $"{t.Axial},{t.Height},{t.IsWalkable},{t.IsBlocked},{t.BlocksLineOfSight}"));
                string baseline = null;
                Check(host, scene, seed, recipe, false, first, grid => baseline = Surface(grid));
                Check(host, scene, seed, recipe, false, second, grid =>
                    Require(Surface(grid) == baseline, $"Different ground for {a}, {b} on seed {seed}"));
            }
        }
    }

    private static void CheckFieldPlaces(Node host, PackedScene scene)
    {
        string[] places =
        {
            "oldgrowth_forest", "flooded_marsh", "ruined_abbey",
            "open_pit_quarry", "smugglers_harbour", "fractured_observatory",
        };
        foreach (string recipe in places)
        {
            PlaceLayout place = PlaceRegistry.Get(recipe);
            Require(place != null, $"Missing place {recipe}");
            var templates = EncounterDirector.TemplatesForRecipe(recipe);
            Require(templates.Count >= 3, $"Missing encounter for {recipe}");
            var tested = new HashSet<string>();
            foreach (EncounterTemplate template in templates)
            {
                string kind = template.Objective.Kind;
                Require(place.Fights.Any(f => f.Suits.Contains(kind)), $"No fight suits {template.Id}");
                // Seeds 1 and 2 exercise both choices. Seeds 23 and 24
                // repeat those choices with five party and ten enemy slots.
                int[] seeds = place.FightsFor(kind).Count > 1 ? new[] { 1, 2, 23, 24 } : new[] { 1, 23 };
                foreach (int seed in seeds)
                    tested.Add(Check(host, scene, seed, recipe, kind == CombatObjectiveDef.KindReach, template));
            }
            tested.UnionWith(CheckSetPiece(host, scene, recipe));
            Require(tested.SetEquals(place.Fights.Select(f => f.Id)), $"Untested fight in {recipe}");
        }
    }

    /// <summary>The archmages' own fights: debug template, its recipe, and the place it stands on.</summary>
    private static readonly (string Template, string Recipe, string Place)[] SetPieces =
    {
        ("ondria_table", "abbey_long_table", "ruined_abbey"),
        ("bram_proving_ground", "quarry_proving_ground", "open_pit_quarry"),
        ("cael_layers", "river_wall_layers", "siege_lines"),
        ("wenna_practical", "old_wall_practical", "pass_ruins"),
        ("joren_argument", "marsh_argument", "flooded_marsh"),
        ("aurel_lenses", "observatory_lenses", "fractured_observatory"),
        ("hess_heart_roots", "oldgrowth_heart_roots", "oldgrowth_forest"),
    };

    private static HashSet<string> CheckSetPiece(Node host, PackedScene scene, string place)
    {
        var tested = new HashSet<string>();
        foreach (var (id, recipe, at) in SetPieces)
        {
            if (at != place)
                continue;
            EncounterTemplate template = EncounterDirector.DebugTemplate(id);
            Require(template != null, $"Missing the archmage fight {id}");
            foreach (int seed in new[] { 1, 2 })
                tested.Add(Check(host, scene, seed, recipe, false, template));
        }
        return tested;
    }

    private static string Check(Node host, PackedScene scene, int seed, string recipe, bool reach,
        EncounterTemplate template = null, Action<HexGridManager> inspect = null)
    {
        GD.Print($"[MapCheck] {template?.Id ?? recipe} seed {seed}, reach {reach}");
        // Read the grid's real inspector settings without starting CombatManager.
        Node battlefield = scene.Instantiate();
        HexGridManager grid = battlefield.GetNode<HexGridManager>("HexGridManager");
        grid.Owner = null;
        battlefield.RemoveChild(grid);
        try
        {
            grid.MapSeed = seed;
            grid.MapRecipeId = recipe;
            grid.PlayerSpawnCount = seed >= 23 ? 5 : 3;
            grid.EnemySpawnCount = seed >= 23 ? 10 : 6;
            bool siege = recipe == "siege_lines";
            grid.PlaceObjectiveKind = template?.Objective.Kind ?? (siege ? CombatObjectiveDef.KindSlay
                : reach ? CombatObjectiveDef.KindReach : CombatObjectiveDef.KindHoldZone);
            grid.KeepMidpointClearOfEnemies = grid.PlaceObjectiveKind is CombatObjectiveDef.KindHoldZone or CombatObjectiveDef.KindCapture;
            if (siege)
            {
                grid.ObstructionKind = "barrier";
                grid.ObstructionWall = "curtain_wall";
            }
            // Explicit field recipes use campaign settings for the large roster.
            grid.AllowOpeningCover = seed < 23 || recipe is "village_place" or "village_push";
            grid.OpeningObjective = new CombatObjectiveDef
            {
                Kind = grid.PlaceObjectiveKind,
                ZoneAnchor = reach ? "enemy_anchor" : "midpoint",
                ZoneRadius = 2,
            };
            if (template != null)
            {
                grid.OpeningObjective = EncounterPoolLoader.BuildObjective(template.Objective, template.Id);
                Require((grid.OpeningObjective?.Kind ?? CombatObjectiveDef.KindAnnihilate) == grid.PlaceObjectiveKind,
                    "Invalid objective");
            }
            if (template?.SetPiece.Length > 0)
            {
                grid.AllowOpeningCover = false;
                grid.EnemySpawnOverride = "midpoint";
            }
            if (reach)
            {
                grid.BoardGrow = 3;
                grid.EnemySpawnOverride = "midpoint";
                grid.MustReachToken = "enemy_anchor";
                grid.ForcedDeploymentId = "line";
            }
            host.AddChild(grid);
            grid.GenerateBoard();
            inspect?.Invoke(grid);

            bool village = recipe.StartsWith("village", StringComparison.Ordinal);
            bool push = recipe == "village_push" || template?.Id is "abbey_procession" or "observatory_crossing"
                || template?.SetPiece.Length > 0;
            Require(grid.PlaceGatedStages == (push ? 2 : 0), "Wrong number of gates");
            Require(grid.SpawnSlots.Count == grid.PlayerSpawnCount + grid.EnemySpawnCount, "Missing spawn");
            Require(grid.SpawnSlots.Select(s => s.Coord).Distinct().Count() == grid.SpawnSlots.Count, "Duplicate spawn");
            if (village && recipe != "village_authored")
            {
                Require(grid.ActivePlaceId.StartsWith("village_", StringComparison.Ordinal), "Unexpected fallback");
                Require(grid.Tiles.Count >= 190, "Village was compressed by the scene radius");
                Require(grid.TacticalVisibility >= 0f && grid.TacticalVisibility <= 0.5f, "Exposed opening");
                if (seed is 9 or 11 or 12)
                {
                    string plan = seed == 9 ? "crossing" : "market";
                    Require(grid.ActivePlaceId.StartsWith($"village_{plan}_", StringComparison.Ordinal), "Wrong plan");
                    if (!push)
                        Require(Walk(grid, avoidMain: true).Contains(grid.EnemyLayoutAnchor), "No second route");
                }
            }

            grid.SealPlaceStages();
            HashSet<Vector2I> open = Walk(grid);
            Require(grid.SpawnSlots.All(s => open.Contains(s.Coord)), "Unreachable spawn");
            bool defence = (village && recipe != "village_authored") || siege || recipe == "pass_ruins" || template != null;
            Require(grid.HasPlaceDefence == defence, "Unexpected defence settings");
            if (defence)
                CheckDefence(grid, open, 0);
            if (siege || recipe == "pass_ruins")
            {
                Require(grid.ActivePlaceId == recipe, "Place fell back to a rectangle");
                CheckApproaches(grid, siege, open);
                return grid.ActiveFightId;
            }
            if (village || template != null)
                Require(open.Contains(grid.RecipeMidpoint), "Defenders or zone cut off");
            for (int i = 1; i <= grid.PlaceGatedStages; i++)
            {
                Require(grid.PlaceStageGate(i).Count > 0, "Empty gate");
                Require(!open.Contains(grid.EnemyLayoutAnchor), "Exit open too soon");
                Require(template?.SetPiece.Length > 0 || grid.PlaceStageHasWinch(i), "Gate without a winch");
                if (grid.PlaceStageHasWinch(i))
                {
                    Vector2I winch = grid.PlaceStageWinch(i);
                    Require(grid.GetTile(winch).IsWalkable && grid.GetNeighbors(winch).Any(open.Contains), "Winch inaccessible");
                }
                Require(grid.OpenPlaceStage(i) > 0, "Stage had no ground");
                open = Walk(grid, i);
                // Stage two has three tasks. The duel's rule may need no marked ground.
                Require((template?.SetPiece.Length > 0 ? i > 1 || grid.PlaceStageSites(i).Count == 3 : grid.PlaceStageSites(i).Count == 0)
                    && grid.PlaceStageSites(i).Distinct().Count() == grid.PlaceStageSites(i).Count
                    && grid.PlaceStageSites(i).All(s => open.Contains(s) && grid.InPlaceStage(s, i)), "Marked site cut off");
                Require(open.Contains(grid.PlaceStagePost(i)), "New defenders cut off");
                if (defence)
                    CheckDefence(grid, open, i);
            }
            if (village || template != null)
                Require(open.Contains(grid.EnemyLayoutAnchor), "Far end cut off");
            if (template != null && !village)
            {
                Require(grid.ActivePlaceId == (template.SetPiece.Length > 0 ? SetPieces.First(s => s.Template == template.Id).Place : recipe), "Unexpected fallback");
                CheckFieldGround(grid, open);
                return grid.ActiveFightId;
            }
            return grid.ActivePlaceId;
        }
        finally
        {
            grid.Free();
            battlefield.Free();
        }
    }

    // Use actual party slots. Compare in spawn order, including the prospective
    // leader. Playing a preview twice must not advance any placement rolls.
    private static void CheckDefence(HexGridManager grid, HashSet<Vector2I> open, int stage)
    {
        var party = grid.SpawnSlots.Where(s => s.Side == HexGridManager.SpawnSide.Player)
            .Select(s => s.Coord).ToList();
        if (grid.PlaceWardSite is Vector2I ward)
        {
            // A placed ward replaces the spare ward slot in the live party.
            party[^1] = ward;
        }
        int count = stage == 0 ? grid.EnemySpawnCount : stage == grid.PlaceGatedStages ? 3 : 4;
        int leader = grid.PlaceObjectiveKind == CombatObjectiveDef.KindSlay ? 1 : -1;
        var ranges = Enumerable.Repeat(1, count).ToList();
        ranges[^2] = 3;
        ranges[^1] = 5;
        var plan = grid.PlanPlaceDefence(ranges, party, leader, stage, guard: 0);
        Require(plan != null && plan.Count == count, $"Defence short in stage {stage}");
        var coords = plan.Select(t => t.Axial).ToList();
        Require(coords.Distinct().Count() == count, "Two enemies share a position");
        Require(plan.All(t => open.Contains(t.Axial) && !t.IsOccupied && !t.IsHazardous
            && grid.InPlaceStage(t.Axial, stage)), "Enemy on inaccessible or occupied ground");
        Require(coords.All(c => party.All(p => grid.Distance(c, p) >= 2)), "Enemy beside party");
        Require(coords.Any(a => coords.Any(b => grid.Distance(a, b) >= (stage == 0 ? 4 : 3))),
            "Defenders all in one cluster");
        if (grid.KeepMidpointClearOfEnemies && grid.PlaceObjectiveKind != CombatObjectiveDef.KindCapture)
            Require(coords.All(c => grid.Distance(c, grid.RecipeMidpoint) > 2), "Enemy starts in hold zone");
        if (grid.DefencePost(stage) is Vector2I goal)
            Require(grid.WalkField(goal).GetValueOrDefault(coords[0], int.MaxValue) <= 3,
                "No sentry near the objective");
        if (leader >= 0)
            Require(grid.Distance(coords[leader], grid.EnemyLayoutAnchor) <= 3, "Leader left its ground");
        if (grid.BarrierBreach is Vector2I gap)
        {
            var bank = Walk(grid, blocked: grid.ObstructionGateTiles.Append(gap), from: grid.EnemyLayoutAnchor);
            Require(coords.All(bank.Contains), "Defender across river or blocking the gate");
            Vector2I fire = grid.PendingMapObjects.Single(o => o.kind == "signal_fire").coord;
            var steps = grid.WalkField(fire);
            Require(coords.Where((c, i) => ranges[i] <= 1 && i != leader).All(c => steps[c] >= 6),
                "Runner can light the signal on its first turn");
        }
        if (stage == 0)
        {
            // A small mixed party may have just one eligible guard, late in the order.
            var small = grid.PlanPlaceDefence(new[] { 3, 5, 1 }, party, leader, stage, guard: 2);
            Require(small != null && small.Count == 3 && small.All(t => open.Contains(t.Axial)),
                "Small defence lost a unit");
            if (grid.DefencePost(stage) is Vector2I target)
                Require(grid.WalkField(target).GetValueOrDefault(small[2].Axial, int.MaxValue) <= 3,
                    "Wrong unit near the objective");
        }
        var repeat = grid.PlanPlaceDefence(ranges, party, leader, stage, guard: 0);
        Require(repeat != null && plan.SequenceEqual(repeat), "Deployment changed on repeat");
    }

    private static void CheckFieldGround(HexGridManager grid, HashSet<Vector2I> open)
    {
        Require(grid.TacticalVisibility is >= 0f and <= 0.5f, $"Opening too exposed ({grid.TacticalVisibility:0.00})");
        int sites = grid.PlaceObjectiveKind is CombatObjectiveDef.KindSeize or CombatObjectiveDef.KindDestroy
            or CombatObjectiveDef.KindRitual ? 3 : 0;
        bool protect = grid.PlaceObjectiveKind == CombatObjectiveDef.KindProtect;
        Require(grid.PlaceWardSite.HasValue == protect, "Missing or unexpected ward");
        if (grid.PlaceWardSite is Vector2I ward)
        {
            var field = grid.WalkField(ward);
            Require(grid.SpawnSlots.All(s => s.Coord != ward), "Spawn on ward");
            Require(field.GetValueOrDefault(grid.PlayerLayoutAnchor, 99) is >= 3 and <= 9,
                $"Ward outside response distance at {ward} from {grid.PlayerLayoutAnchor}");
            Require(grid.GetNeighbors(ward).Count(open.Contains) >= 3, "Ward blocks a passage");
        }
        Require(grid.PlaceMissionSites.Count == sites, "Missing or overlapping mission objects");
        if (grid.PlaceObjectiveKind == CombatObjectiveDef.KindRitual)
        {
            Require(grid.DefencePost(0) is Vector2I post && grid.PlaceMissionSites.Contains(post),
                "Ritual has no guarded anchor");
            Require(grid.PlaceMissionSites.All(a => grid.PlaceMissionSites.All(b =>
                a == b || grid.Distance(a, b) > 6)), "Ritual anchors too close together");
        }
        Require(grid.PlaceMissionSites.All(c => grid.GetNeighbors(c).Any(open.Contains)), "Object inaccessible");
        Require(open.Count + sites + (protect ? 1 : 0) == grid.Tiles.Values.Count(t => t.IsWalkable && !t.IsBlocked),
            "Unreachable ground after opening all gates: " + string.Join(" ", grid.Tiles.Values
                .Where(t => t.IsWalkable && !t.IsBlocked && !open.Contains(t.Axial) && !grid.PlaceMissionSites.Contains(t.Axial)).Select(t => t.Axial)));
        if (grid.PlaceGatedStages == 0)
            Require(Walk(grid, avoidMain: true).Contains(grid.EnemyLayoutAnchor), "No second approach");
        if (grid.PlaceObjectiveKind is CombatObjectiveDef.KindHoldZone or CombatObjectiveDef.KindCapture)
        {
            Require(grid.WalkField(grid.RecipeMidpoint).Count(p => p.Value <= 2) >= 12, "Hold area too small");
            Require(grid.SpawnSlots.All(s => grid.Distance(s.Coord, grid.RecipeMidpoint) > 2), "Spawn on zone");
        }
        if (grid.ActivePlaceId == "open_pit_quarry")
            Require(open.Select(c => grid.GetTile(c).Height).Distinct().Count() >= 4, "Lost the ramps");
        if (grid.ActivePlaceId is "oldgrowth_forest" or "ruined_abbey")
        {
            string kind = grid.ActivePlaceId == "oldgrowth_forest" ? "oldgrowth_tree" : "abbey_wall";
            Require(grid.Tiles.Values.Any(t => t.ObstacleKind == kind && t.IsBlocked && t.BlocksLineOfSight),
                "Missing solid boundary");
        }
    }

    private static void CheckApproaches(HexGridManager grid, bool siege, HashSet<Vector2I> open)
    {
        Vector2I end = grid.EnemyLayoutAnchor;
        Vector2I mid = grid.RecipeMidpoint;
        Require(open.Contains(end) && open.Contains(mid), "Approach cut off");
        Require(grid.TacticalVisibility >= 0f && grid.TacticalVisibility <= 0.5f, $"Opening too exposed ({grid.TacticalVisibility:0.00})");
        Require(Walk(grid, avoidMain: true).Contains(end), "No route around the centre");
        Require(open.Count + grid.PendingMapObjects.Count ==
            grid.Tiles.Values.Count(t => t.IsWalkable && !t.IsBlocked), "Isolated ground or misplaced object");
        if (!siege)
        {
            List<TileData> rock = grid.Tiles.Values.Where(t => t.ObstacleKind == "cliff").ToList();
            Require(rock.Count > 0 && rock.All(t => t.IsBlocked && t.BlocksLineOfSight && t.ObstacleHp == 0
                && t.Height > grid.CliffHeightThreshold), "Missing rock face");
            Require(grid.WalkField(mid).Count(pair => pair.Value <= 2) >= 14, "Hold area too small");
            Require(grid.SpawnSlots.All(s => grid.Distance(s.Coord, mid) > 2), "Spawn in hold area");
            return;
        }

        Require(grid.ObstructionGateTiles.Count == 2 && grid.BarrierBreach.HasValue, "Missing gate or breach");
        Vector2I breach = grid.BarrierBreach.Value;
        Vector2I winch = grid.PendingMapObjects.Single(o => o.kind == "gate_winch").coord;
        Vector2I fire = grid.PendingMapObjects.Single(o => o.kind == "signal_fire").coord;
        Require(grid.ObstructionGateTiles.All(g => open.Contains(g) && grid.Distance(winch, g) <= 4),
            "Winch cannot control gate");
        Require(Walk(grid, blocked: new[] { breach }).Contains(end), "Main gate leads nowhere");
        Require(Walk(grid, blocked: grid.ObstructionGateTiles).Contains(end), "Breach leads nowhere");
        IEnumerable<Vector2I> closed = grid.ObstructionGateTiles.Append(breach);
        HashSet<Vector2I> nearBank = Walk(grid, blocked: closed);
        HashSet<Vector2I> farBank = Walk(grid, blocked: closed, from: end);
        Require(!nearBank.Contains(end), "Unintended passage through wall");
        Require(grid.GetNeighbors(winch).Any(nearBank.Contains), "Cannot work winch from camp");
        Require(grid.GetNeighbors(fire).Any(farBank.Contains), "Cannot reach fire from the defended bank");
    }

    // Work objects occupy their hexes. The caller can also close a route.
    private static HashSet<Vector2I> Walk(HexGridManager grid, int stage = 0, bool avoidMain = false,
        IEnumerable<Vector2I> blocked = null, Vector2I? from = null)
    {
        var objects = new HashSet<Vector2I>();
        if (blocked != null)
            objects.UnionWith(blocked);
        objects.UnionWith(grid.PlaceMissionSites);
        if (grid.PlaceWardSite is Vector2I ward)
            objects.Add(ward);
        if (grid.BarrierBreach.HasValue)
            objects.UnionWith(grid.PendingMapObjects.Select(o => o.coord));
        for (int i = stage + 1; i <= grid.PlaceGatedStages; i++)
            if (grid.PlaceStageHasWinch(i))
                objects.Add(grid.PlaceStageWinch(i));
        Vector2I start = from ?? grid.SpawnZones.Find(z => z.Side == HexGridManager.SpawnSide.Player).Anchor;
        Require(grid.GetTile(start).IsWalkable && !objects.Contains(start), "Start blocked");
        var seen = new HashSet<Vector2I> { start };
        var queue = new Queue<Vector2I>();
        queue.Enqueue(start);
        while (queue.TryDequeue(out Vector2I c))
        {
            foreach (Vector2I next in grid.GetNeighbors(c))
            {
                TileData tile = grid.GetTile(next);
                if (!tile.IsWalkable || tile.IsBlocked || objects.Contains(next)
                    || (grid.BlockMovementAtCliffs && grid.IsCliff(grid.GetTile(c), tile))
                    || (avoidMain && grid.Distance(next, grid.RecipeMidpoint) <= 2))
                    continue;
                if (seen.Add(next))
                    queue.Enqueue(next);
            }
        }
        return seen;
    }

    private static void Require(bool ok, string message)
    {
        if (!ok)
            throw new InvalidOperationException(message);
    }
}
