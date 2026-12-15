using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// HexGridManager.Tactics.cs
//
// Purpose:        Opening cover and tactical report. Answers "will the
//                 player just kite this?" with two numbers: how much of
//                 the enemy deployment the player deployment can see,
//                 and how much of the open ground has cover beside it.
//                 Logged every generation; warned against the recipe's
//                 TacticsSpec when one is authored.
// Layer:          Systems / Combat / Terrain (partial of HexGridManager)
// Collaborators:  HexGridManager.Cover.cs (HasAnyCover),
//                 HexGridManager.Pathfinding.cs (HasLineOfSight),
//                 MapRecipe.TacticsSpec
// See:            docs/cover_and_zoc_v1.md §7.6
// ============================================================

public partial class HexGridManager
{
    // Run once, after the connectivity carve. Work from the actual sightlines
    // rather than the layout axis, which can run through a house on a bend.
    // See docs/combat_map_approaches_v1.md.
    private void ShapeOpeningCover(List<Vector2I> players, List<Vector2I> enemies)
    {
        TacticsSpec targets = _activeRecipe?.Tactics;
        if (targets == null || targets.MaxVisibility >= 1f || ActiveDeployment == null
            || _activeRecipe.HardGround || InteriorActive || _activeRecipe.Siege != null
            || ActiveObstruction != "" || UseDebugSpawnOverrides)
            return;

        if (!string.IsNullOrEmpty(_activeRecipe.Place) && !_generatedPlace)
            return;   // including a hand-drawn fallback

        Vector2I goal = RecipeMidpoint;
        int radius = 0;
        if (OpeningObjective?.Kind is CombatObjectiveDef.KindReach or CombatObjectiveDef.KindHoldZone
            or CombatObjectiveDef.KindCapture)
        {
            string token = OpeningObjective.ZoneAnchor;
            if (token is "random" or "high_tile" or "low_tile")
                return;   // resolving twice could give two different objectives
            goal = string.IsNullOrEmpty(token) || token == "player_spawn"
                ? SpawnZones.Find(z => z.Side == SpawnSide.Player).Anchor
                : ResolveRecipeCoord(token);
            radius = OpeningObjective.ZoneRadius;
            if (OpeningObjective.Kind == CombatObjectiveDef.KindReach)
                radius++;   // the exit's barricade
        }

        bool Available(Vector2I c) =>
            c != PlayerLayoutAnchor && c != EnemyLayoutAnchor && c != RecipeMidpoint
            && Distance(c, goal) > radius && !IsReserved(c)
            && Tiles.TryGetValue(c, out TileData tile) && tile.IsWalkable && !tile.IsBlocked
            && !tile.IsOccupied && tile.ElementType == TileElementType.None
            && _placeStageOf.GetValueOrDefault(c) == 0 && !tile.IsHazardous
            && !PendingMapObjects.Exists(o => Distance(o.coord, c) <= 1)
            && HasRoomAroundCover(c);

        float allowed = players.Count * enemies.Count * targets.MaxVisibility;
        var added = new List<Vector2I>();
        for (int pass = 0; pass < 2; pass++)
        {
            int visible = 0;
            var lines = new Dictionary<Vector2I, int>();
            foreach (Vector2I from in players)
            {
                foreach (Vector2I to in enemies)
                {
                    if (!HasLineOfSight(from, to))
                        continue;
                    visible++;
                    int steps = Distance(from, to);
                    for (int i = 2; i <= steps - 2; i++)
                    {
                        TileData tile = HexLineTile(from, to, i);
                        if (tile != null)
                            lines[tile.Axial] = lines.GetValueOrDefault(tile.Axial) + 1;
                    }
                }
            }
            if (visible <= allowed)
                break;

            // Break the most lines with one piece. Stable tile order resolves
            // ties without consuming a roll from the encounter's random stream.
            Vector2I best = default;
            int most = 0;
            foreach (Vector2I c in Tiles.Keys)
            {
                int count = lines.GetValueOrDefault(c);
                if (count <= most || !Available(c))
                    continue;
                best = c;
                most = count;
            }
            if (most == 0)
                break;
            ApplyObstacle(Tiles[best], _generatedPlace ? "palisade" : "high");
            added.Add(best);
        }

        // A broken edge rather than a solid wall. Favour a neighbour
        // that gives previously exposed ground somewhere to stop.
        foreach (Vector2I centre in added)
        {
            int gain = 0;
            Vector2I best = default;
            foreach (Vector2I dir in HexDirs)
            {
                Vector2I c = centre + dir;
                if (!Available(c))
                    continue;
                int covered = 0;
                foreach (Vector2I n in GetNeighbors(c))
                    if (Tiles[n].IsWalkable && !HasAnyCover(n))
                        covered++;
                if (covered > gain)
                {
                    best = c;
                    gain = covered;
                }
            }
            if (gain > 0)
                ApplyObstacle(Tiles[best], _generatedPlace ? "barricade" : "low");
        }
    }

    // Every path that used this tile must be able to go around it locally.
    // A hex with at least five open neighbours has a continuous ring or arc.
    // Check the actual steps around it too, in case of cliffs or closed gates.
    private bool HasRoomAroundCover(Vector2I c)
    {
        int missing = 0;
        for (int i = 0; i < HexDirs.Length; i++)
        {
            Vector2I n = c + HexDirs[i];
            if (_placeStageOf.GetValueOrDefault(n) != 0)
                return false;
            if (!Tiles.TryGetValue(n, out TileData tile) || !tile.IsWalkable || tile.IsBlocked)
            {
                if (++missing > 1)
                    return false;
                continue;
            }
            Vector2I next = c + HexDirs[(i + 1) % HexDirs.Length];
            if (Tiles.TryGetValue(next, out TileData other) && other.IsWalkable && !StepAllowed(n, next))
                return false;
        }
        return true;
    }

    /// <summary>Fraction of player-zone x enemy-zone tile pairs with clear sight.
    /// 1.0 on a bare field; a courtyard with a ring wall lands well under 0.5.</summary>
    public float TacticalVisibility { get; private set; } = -1f;

    /// <summary>Fraction of open, unreserved tiles with cover on at least one side.</summary>
    public float TacticalCoverFraction { get; private set; } = -1f;

    /// <summary>Count of open tiles, for the report line.</summary>
    public int TacticalOpenTiles { get; private set; }

    // CombatManager opts in ordinary field rolls and generated villages.
    // The objective may be null for an annihilation fight.
    internal bool AllowOpeningCover;
    internal CombatObjectiveDef OpeningObjective;

    private void FinishTacticalLayout()
    {
        // Visibility across the deployment zones.
        // Union across zones per side: a deployment variant can seat two enemy
        // pockets (pincer), and the report must see both.
        List<Vector2I> playerTiles = null, enemyTiles = null;
        foreach (var z in SpawnZones)
        {
            if (z.Side == SpawnSide.Player)
                (playerTiles ??= new List<Vector2I>()).AddRange(z.Tiles);
            else if (z.Side == SpawnSide.Enemy)
                (enemyTiles ??= new List<Vector2I>()).AddRange(z.Tiles);
        }

        if (AllowOpeningCover && playerTiles != null && enemyTiles != null)
            ShapeOpeningCover(playerTiles, enemyTiles);

        int pairs = 0, seen = 0;
        if (playerTiles != null && enemyTiles != null)
        {
            foreach (var p in playerTiles)
                foreach (var e in enemyTiles)
                {
                    pairs++;
                    if (HasLineOfSight(p, e))
                        seen++;
                }
        }
        TacticalVisibility = pairs > 0 ? (float)seen / pairs : -1f;

        // Cover adjacency over the open ground.
        int open = 0, covered = 0;
        foreach (var kv in Tiles)
        {
            var t = kv.Value;
            if (t == null || !t.IsWalkable || t.IsBlocked || IsReserved(kv.Key))
                continue;
            open++;
            if (HasAnyCover(kv.Key))
                covered++;
        }
        TacticalOpenTiles = open;
        TacticalCoverFraction = open > 0 ? (float)covered / open : -1f;

        string recipeId = _activeRecipe?.Id ?? LayoutType.ToString();
        GD.Print($"[Tactics] {recipeId} seed {MapSeed}: visibility {TacticalVisibility:0.00} " +
                 $"({seen}/{pairs} zone pairs), cover {TacticalCoverFraction:0.00} ({covered}/{open} open tiles).");

        var spec = _activeRecipe?.Tactics;
        if (spec == null)
            return;
        if (TacticalVisibility >= 0f && TacticalVisibility > spec.MaxVisibility)
            GD.PushWarning($"[Tactics] {recipeId}: visibility {TacticalVisibility:0.00} exceeds max {spec.MaxVisibility:0.00}. The deployments see each other; expect kiting.");
        if (TacticalCoverFraction >= 0f && TacticalCoverFraction < spec.MinCover)
            GD.PushWarning($"[Tactics] {recipeId}: cover {TacticalCoverFraction:0.00} under min {spec.MinCover:0.00}. Add a cover_line or thicken the skeleton.");
    }
}
