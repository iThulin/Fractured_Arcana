// ============================================================
// CombatManager.Positioning.cs
// Where the specialists stand (2026-12-17, after the alpha playtest
// reading and Magos's rulings of the same day: keep the lance's five
// tiles and work on deployment; keep the Defender's one-tile
// interception and work on where it and its ward stand).
//
// Nothing here changes a stat, a range, readiness, damage or a
// wind-up. It changes four choices of tile:
//
//   Defender, at the start   It starts the fight beside its ward, on
//                            the side nearest the party, when a free
//                            tile there is within DeployShiftLimit.
//   Lancer, at the start     It starts as far from the party as one
//                            move from its spawn tile allows.
//   A guarded ward           While its Defender stands beside it, a
//                            ranged ward that falls back prefers a tile
//                            still beside that Defender, and does not
//                            step away when there is none.
//   Lancer, with no lane     It rides toward the nearest tile that has
//                            a straight run at its mark, not straight
//                            at the mark. Among line-up tiles it takes
//                            the one with the fewest player units
//                            within 2, then the longest run.
//
// SpecialistPositioning (default on) turns all four off, which gives
// the behaviour of commit ef1a155 for a matched measurement run.
// Hand-placed (scripted) fights keep their starting tiles.
//
// Layer:          System (combat AI)
// Collaborators:  CombatManager.cs (StartDeploymentPhase, MoveAwayFrom),
//                 CombatManager.EnemyIntents.cs (SkirmishRetreat,
//                 GetBulwarkWard, _bulwarkWards),
//                 CombatManager.Protection.cs (InterposeTile),
//                 CombatManager.Lance.cs (LaneRun, ExecuteLanceLineUp)
// ============================================================

using Godot;
using System.Collections.Generic;

public partial class CombatManager
{
    /// <summary>Off: Defenders, their wards and Lancers stand and move as they did before
    /// 2026-12-17 (commit ef1a155). For matched measurement runs.</summary>
    [Export] public bool SpecialistPositioning = true;

    private const int DeployShiftLimit = 4;   // the farthest a Defender is shifted at the start
    private const int WardLeashBonus = 120;   // a little more than one tile of fall-back distance
    private const int LineUpCrowdRadius = 2;

    // ── Shared measures ──────────────────────────────────────────────────────

    private bool IsLiveFighter(Unit player)
        => player != null && IsInstanceValid(player) && player.Stats.IsAlive
           && player.CurrentTile != null && !player.IsStructure && !player.IsMapObject;

    /// <summary>Distance from <paramref name="coord"/> to the nearest living unit
    /// <paramref name="enemy"/> fights, or a large number when there is none.</summary>
    private int NearestFoeDistance(Unit enemy, Vector2I coord)
    {
        int best = 999;
        foreach (var player in FoesOf(enemy))
        {
            if (!IsLiveFighter(player))
                continue;
            int d = grid.Distance(coord, player.CurrentTile.Axial);
            if (d < best)
                best = d;
        }
        return best;
    }

    private int FoesWithin(Unit enemy, Vector2I coord, int radius)
    {
        int n = 0;
        foreach (var player in FoesOf(enemy))
            if (IsLiveFighter(player) && grid.Distance(coord, player.CurrentTile.Axial) <= radius)
                n++;
        return n;
    }

    // ── The start of the fight ───────────────────────────────────────────────

    /// <summary>From StartDeploymentPhase, before the first plan. Moves Defenders beside their
    /// wards and Lancers to the back of their own ground. The party has not placed itself
    /// yet, so "nearest the party" is measured to where it stands by default.</summary>
    private void DeploySpecialists()
    {
        if (!SpecialistPositioning || ScriptedFight || grid == null || enemyUnits == null)
            return;

        var roster = new List<Unit>(enemyUnits);

        foreach (var enemy in roster)
        {
            if (!IsValidActor(enemy) || enemy.CurrentTile == null || enemy.IsStructure || enemy.IsMapObject
                || !enemy.HasBehaviorTag("bulwark") || enemy.EffectiveMoveRange <= 0)
                continue;
            var ward = GetBulwarkWard(enemy);
            if (ward?.CurrentTile == null)
                continue;
            var here = enemy.CurrentTile.Axial;
            if (grid.Distance(here, ward.CurrentTile.Axial) <= 1)
                continue;
            var dest = InterposeTile(enemy, ward);
            if (!dest.HasValue || grid.Distance(here, dest.Value) > DeployShiftLimit)
                continue;
            var tile = grid.GetTile(dest.Value);
            if (tile == null || !tile.CanEnter(enemy))
                continue;
            enemy.PlaceOnTile(tile);
            GD.Print($"[Positioning] {enemy.Name} starts beside its ward {ward.Name}.");
        }

        foreach (var enemy in roster)
        {
            if (!IsValidActor(enemy) || enemy.CurrentTile == null || CycleKeyFor(enemy) != "lane_charge")
                continue;
            var here = enemy.CurrentTile.Axial;
            Vector2I best = here;
            int bestDist = NearestFoeDistance(enemy, here);
            foreach (var coord in grid.GetReachableTiles(enemy))
            {
                var tile = grid.GetTile(coord);
                if (tile == null || !tile.CanEnter(enemy))
                    continue;
                int d = NearestFoeDistance(enemy, coord);
                if (d > bestDist)
                {
                    bestDist = d;
                    best = coord;
                }
            }
            if (best == here)
                continue;
            enemy.PlaceOnTile(grid.GetTile(best));
            GD.Print($"[Positioning] {enemy.Name} starts at the back, {bestDist} from the party.");
        }
    }

    // ── A ward keeps to its Defender ─────────────────────────────────────────

    /// <summary>The living Defender bound to <paramref name="ward"/> that stands beside it now,
    /// or null.</summary>
    private Unit DefenderBeside(Unit ward)
    {
        if (!SpecialistPositioning || ward?.CurrentTile == null)
            return null;
        foreach (var kv in _bulwarkWards)
        {
            var defender = kv.Key;
            if (kv.Value != ward || defender == null || !IsInstanceValid(defender)
                || !defender.Stats.IsAlive || defender.CurrentTile == null)
                continue;
            if (grid.Distance(defender.CurrentTile.Axial, ward.CurrentTile.Axial) <= 1)
                return defender;
        }
        return null;
    }

    /// <summary>Added to a fall-back tile's score: a tile still beside the unit's Defender is
    /// worth a little more than one more tile of distance from its mark.</summary>
    private int WardLeash(Unit enemy, Vector2I coord)
    {
        var defender = DefenderBeside(enemy);
        if (defender == null)
            return 0;
        return grid.Distance(coord, defender.CurrentTile.Axial) <= 1 ? WardLeashBonus : 0;
    }

    /// <summary>Whether a unit with no better tile should stay put and not take the plain
    /// step away: its Defender is beside it.</summary>
    private bool WardHolds(Unit enemy) => DefenderBeside(enemy) != null;

    // ── A Lancer with no lane ────────────────────────────────────────────────

    /// <summary>The tile among <paramref name="candidates"/> nearest to any tile that has a
    /// straight run at <paramref name="markTile"/>; among equals, the longer run, then the
    /// tile farthest from the party. Null when the mark has no open lane at all.</summary>
    private Vector2I? LanceStagingTile(Unit enemy, Vector2I markTile, List<Vector2I> candidates)
    {
        var lanes = new List<(Vector2I tile, int run)>();
        foreach (var d in FacingDirs)
        {
            for (int k = LanceRange; k >= LanceMinimumRun; k--)
            {
                var coord = markTile - d * k;
                var tile = grid.GetTile(coord);
                if (tile == null || !tile.CanEnter(enemy))
                    continue;
                if (LaneRun(coord, markTile, enemy, out _) > 0)
                    lanes.Add((coord, k));
            }
        }
        if (lanes.Count == 0)
            return null;

        var here = enemy.CurrentTile.Axial;
        Vector2I? best = null;
        int bestScore = int.MaxValue;
        int bestAway = -1;
        foreach (var coord in candidates)
        {
            if (coord != here)
            {
                var tile = grid.GetTile(coord);
                if (tile == null || !tile.CanEnter(enemy))
                    continue;
            }
            int score = int.MaxValue;
            foreach (var lane in lanes)
            {
                int s = grid.Distance(coord, lane.tile) * 10 - lane.run;
                if (s < score)
                    score = s;
            }
            int away = NearestFoeDistance(enemy, coord);
            if (score < bestScore || (score == bestScore && away > bestAway))
            {
                bestScore = score;
                bestAway = away;
                best = coord;
            }
        }
        return best;
    }
}
