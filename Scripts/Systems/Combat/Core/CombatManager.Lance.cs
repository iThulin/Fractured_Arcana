// ============================================================
// CombatManager.Lance.cs
// Phase 3 of docs/enemy_combat_integration_v1.md (2026-12-16):
// the Lancer's charge lane. Behaviour key "lane_charge".
//
// A lancer threatens a straight line of the board, not a unit. Its
// turns run in a cycle:
//
//   Line up   No straight run at anyone: it rides to a tile that has
//             one (the longest run it can reach) and does not attack.
//             Shown in full to everyone, like any board action.
//   Charge    It has a straight run of 2 to 5 tiles at a player unit,
//             with nothing in between: it lowers its lance. The arrow
//             on the ground shows the direction to everyone. Read with
//             Mage Sight, the whole lane is marked. On its turn it
//             rides the lane tile by tile:
//               empty tile          it rides on
//               a hostile unit      it strikes it and stops
//               one of its own      it stops short
//               a wall, an obstacle, a rise too steep
//                                   it stops and is staggered
//               water, a drop, the board's edge
//                                   it stops
//             It never turns. A unit that stepped out of the lane is
//             missed, and the lancer rides to the end of its run.
//             It does not charge at all when it has been moved off the
//             tile it committed from, or is rooted or anchored.
//   Recover   The turn after a charge it cannot charge: it fights as
//             an ordinary soldier (its plain attack, which follows its
//             mark).
//
// The lane is a line in one of the six hex directions. Each tile it
// enters is entered as a walked move, so fire, ice and glyphs on the
// lane act on the lancer.
//
// The charge tag (boars and the rest) is untouched: those units still
// sprint at a locked tile.
//
// Layer:          System (combat AI and resolution)
// Collaborators:  CombatManager.EnemyIntents.cs (the planner map,
//                 ExecuteIntent, StrikeTile, PlanSoldier,
//                 MoveTowardTile), CombatManager.Facing.cs (the
//                 arrow), CombatManager.Maneuvers.cs (TryStagger),
//                 EnemyIntent.Lance / LaneOrigin / WorkTitle,
//                 Unit.ChargeRecoveryLeft
// ============================================================

using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>Which beat of the lancer's cycle an intent is. None for every other intent.</summary>
public enum LanceBeat
{
    None,
    LineUp,
    Charge
}

public partial class CombatManager
{
    private const int LanceRange = 5;
    private const int LanceMinimumRun = 2;
    private const int LanceChargeBonus = 3;
    private const float LanceStepBeat = 0.09f;

    // ── The lane ─────────────────────────────────────────────────────────────

    /// <summary>Whether a rider on <paramref name="from"/> could ride onto <paramref name="to"/>
    /// as far as the ground goes: it exists, is open, and is not a cliff up or down.</summary>
    private bool LaneGroundOpen(Vector2I from, Vector2I to)
    {
        var a = grid.GetTile(from);
        var b = grid.GetTile(to);
        if (a == null || b == null || !b.IsWalkable || b.IsBlocked)
            return false;
        return Math.Abs(b.Height - a.Height) < grid.CliffHeightThreshold;
    }

    /// <summary>The length of a clear straight run from <paramref name="origin"/> to
    /// <paramref name="target"/>, or 0 when there is none: not on one of the six lines,
    /// shorter than the minimum run, longer than the lance's range, or with ground or a
    /// unit in between. <paramref name="rider"/> is never counted as being in the way.</summary>
    private int LaneRun(Vector2I origin, Vector2I target, Unit rider, out Vector2I dir)
    {
        dir = Vector2I.Zero;
        foreach (var d in FacingDirs)
        {
            var cur = origin;
            for (int k = 1; k <= LanceRange; k++)
            {
                var next = cur + d;
                if (!LaneGroundOpen(cur, next))
                    break;
                if (next == target)
                {
                    if (k < LanceMinimumRun)
                        return 0;
                    dir = d;
                    return k;
                }
                var occupant = grid.GetTile(next).Occupant;
                if (occupant != null && occupant != rider)
                    break;
                cur = next;
            }
        }
        return 0;
    }

    /// <summary>Every tile of the lane from <paramref name="origin"/> along
    /// <paramref name="dir"/>, as far as the ground lets a rider go.</summary>
    private List<Vector2I> LaneTiles(Vector2I origin, Vector2I dir)
    {
        var tiles = new List<Vector2I>();
        var cur = origin;
        for (int k = 1; k <= LanceRange; k++)
        {
            var next = cur + dir;
            if (!LaneGroundOpen(cur, next))
                break;
            tiles.Add(next);
            cur = next;
        }
        return tiles;
    }

    /// <summary>Measurement only: why a rider on its tile has no charge at a player unit.
    /// One of ally_in_lane, unit_in_lane, ground, too_far, too_close, not_in_line, for the
    /// unit that came nearest to being chargeable, with its distance.</summary>
    private string LaneWhyNot(Unit rider)
    {
        if (rider?.CurrentTile == null)
            return "no_rider";
        var origin = rider.CurrentTile.Axial;
        string best = "no_target";
        int bestRank = int.MaxValue;
        int bestDist = int.MaxValue;
        foreach (var player in FoesOf(rider))
        {
            if (player == null || !IsInstanceValid(player) || !player.Stats.IsAlive
                || player.CurrentTile == null || player.HasStatus("untargetable"))
                continue;
            var target = player.CurrentTile.Axial;
            int dist = grid.Distance(origin, target);
            string fault = LaneFault(origin, target, rider);
            int rank = fault switch
            {
                "ally_in_lane" => 0,
                "unit_in_lane" => 1,
                "ground"       => 2,
                "too_far"      => 3,
                "too_close"    => 4,
                _              => 5,
            };
            if (rank < bestRank || (rank == bestRank && dist < bestDist))
            {
                bestRank = rank;
                bestDist = dist;
                best = $"{fault} dist={dist}";
            }
        }
        return best;
    }

    private string LaneFault(Vector2I origin, Vector2I target, Unit rider)
    {
        foreach (var d in FacingDirs)
        {
            int steps = 0;
            for (int k = 1; k <= 24; k++)
            {
                if (origin + d * k == target)
                {
                    steps = k;
                    break;
                }
            }
            if (steps == 0)
                continue;
            if (steps < LanceMinimumRun)
                return "too_close";
            if (steps > LanceRange)
                return "too_far";
            var cur = origin;
            for (int k = 1; k <= steps; k++)
            {
                var next = cur + d;
                if (!LaneGroundOpen(cur, next))
                    return "ground";
                if (k < steps)
                {
                    var occupant = grid.GetTile(next).Occupant;
                    if (occupant != null && occupant != rider)
                        return occupant.TeamId == rider.TeamId ? "ally_in_lane" : "unit_in_lane";
                }
                cur = next;
            }
            return "clear";
        }
        return "not_in_line";
    }

    // ── Planning ─────────────────────────────────────────────────────────────

    private EnemyIntent PlanLancer(Unit enemy)
    {
        if (enemy?.CurrentTile == null)
            return null;
        if (enemy.ChargeRecoveryLeft > 0)
        {
            SetPlanNote(enemy, "recover");
            return PlanSoldier(enemy);   // recovering: an ordinary strike
        }

        var here = enemy.CurrentTile.Axial;
        int damage = (enemy.AttackDamage > 0 ? enemy.AttackDamage : 5) + LanceChargeBonus;

        // A straight run at someone, from where it stands: the nearest such unit.
        Unit mark = null;
        int bestRun = int.MaxValue;
        Vector2I bestDir = Vector2I.Zero;
        foreach (var player in FoesOf(enemy))
        {
            if (player == null || !IsInstanceValid(player) || !player.Stats.IsAlive
                || player.CurrentTile == null || player.HasStatus("untargetable"))
                continue;
            int run = LaneRun(here, player.CurrentTile.Axial, enemy, out var dir);
            if (run > 0 && run < bestRun)
            {
                bestRun = run;
                bestDir = dir;
                mark = player;
            }
        }

        if (mark != null)
        {
            SetPlanNote(enemy, $"charge run={bestRun}");
            return new EnemyIntent
            {
                Kind = IntentKind.Attack,
                Lance = LanceBeat.Charge,
                Commitment = IntentCommitment.Direction,
                LockedDirection = bestDir,
                LaneOrigin = here,
                TargetUnit = mark,
                TargetTile = mark.CurrentTile.Axial,
                ThreatTiles = LaneTiles(here, bestDir),
                Value = damage,
                BaseValue = damage,
                WorkNote = $"Charges in a straight line along the marked lane, up to {LanceRange} tiles, and strikes "
                           + $"the first of your units in it for {damage}. It cannot turn. Step out of the lane and it "
                           + "rides past. A wall or an obstacle in the lane stops it and staggers it.",
            };
        }

        // No run at anyone: line one up.
        SetPlanNote(enemy, "lineup " + LaneWhyNot(enemy));
        var nearest = FindNearestPlayerUnit(enemy);
        if (nearest?.CurrentTile == null)
            return null;
        return new EnemyIntent
        {
            Kind = IntentKind.Work,
            Lance = LanceBeat.LineUp,
            TargetUnit = nearest,
            WorkTitle = "Lines up a charge",
            WorkNote = $"It rides to a tile with a straight run at {nearest.Name}. It does not attack this turn. "
                       + "Once it has a clear line of 2 to 5 tiles it lowers its lance, and charges the turn after.",
        };
    }

    // ── Execution ────────────────────────────────────────────────────────────

    /// <summary>From ExecuteIntent, before its switch. Runs a lancer's beat and returns true.
    /// For every other intent it only counts down a recovery and returns false.</summary>
    private async Task<bool> TryExecuteLance(Unit enemy, EnemyIntent intent)
    {
        if (enemy == null || intent == null)
            return false;
        if (intent.Lance == LanceBeat.None)
        {
            if (enemy.ChargeRecoveryLeft > 0)
                enemy.ChargeRecoveryLeft--;   // this activation is the recovery
            return false;
        }
        if (!IsValidActor(enemy) || enemy.CurrentTile == null)
            return true;

        if (intent.Lance == LanceBeat.LineUp)
            await ExecuteLanceLineUp(enemy, intent);
        else
            await ExecuteLanceCharge(enemy, intent);
        return true;
    }

    private async Task ExecuteLanceLineUp(Unit enemy, EnemyIntent intent)
    {
        var mark = IsValidActor(intent.TargetUnit) ? intent.TargetUnit : FindNearestPlayerUnit(enemy);
        if (mark?.CurrentTile == null || !MayMove(enemy, out _))
        {
            NoteEnemyAction(mark?.CurrentTile == null ? "lineup_no_mark" : "lineup_cannot_move");
            return;
        }

        var here = enemy.CurrentTile.Axial;
        var markTile = mark.CurrentTile.Axial;
        Vector2I? best = null;
        int bestRun = 0;
        int bestWalk = int.MaxValue;
        int bestCrowd = int.MaxValue;
        var candidates = new List<Vector2I>(grid.GetReachableTiles(enemy)) { here };
        foreach (var coord in candidates)
        {
            int run = LaneRun(coord, markTile, enemy, out _);
            if (run == 0)
                continue;
            int walk = grid.Distance(here, coord);
            // Positioning (2026-12-17): fewest player units close by first, then the longest run.
            int crowd = SpecialistPositioning ? FoesWithin(enemy, coord, LineUpCrowdRadius) : 0;
            if (crowd < bestCrowd
                || (crowd == bestCrowd && (run > bestRun || (run == bestRun && walk < bestWalk))))
            {
                best = coord;
                bestRun = run;
                bestWalk = walk;
                bestCrowd = crowd;
            }
        }

        if (best == null)
        {
            // Nowhere in reach has a line: ride toward the nearest tile that has one
            // (CombatManager.Positioning.cs), or straight at the mark when there is none.
            var staging = SpecialistPositioning ? LanceStagingTile(enemy, markTile, candidates) : null;
            bool staged = staging.HasValue && staging.Value != here;
            await MoveTowardTile(enemy, staged ? staging.Value : markTile, quiet: true);
            NoteEnemyAction($"no_lane_in_reach reachable={candidates.Count} mark_dist={grid.Distance(here, markTile)} staged={staged}");
            if (IsValidActor(enemy))
                combatUI?.AppendActionLog($"{enemy.Name} finds no line for a charge and rides closer.");
            return;
        }

        if (best.Value != here)
            await MoveTowardTile(enemy, best.Value, quiet: true);
        if (IsValidActor(enemy) && enemy.CurrentTile != null)
        {
            bool reached = enemy.CurrentTile.Axial == best.Value;
            bool laneAfter = LaneRun(enemy.CurrentTile.Axial, markTile, enemy, out _) > 0;
            NoteEnemyAction($"to_lane run={bestRun} walk={bestWalk} reached={reached} lane_after={laneAfter}");
        }
        if (IsValidActor(enemy))
            combatUI?.AppendActionLog($"{enemy.Name} lines up a charge at {mark.Name}.");
    }

    private async Task ExecuteLanceCharge(Unit enemy, EnemyIntent intent)
    {
        if (intent.LockedDirection == null || intent.LaneOrigin == null)
            return;
        var dir = intent.LockedDirection.Value;

        if (enemy.CurrentTile.Axial != intent.LaneOrigin.Value)
        {
            LanceLog($"{enemy.Name} was moved off its line. The charge is lost.");
            return;
        }
        if (enemy.HasStatus("rooted") || enemy.HasStatus("anchored") || !MayMove(enemy, out _))
        {
            LanceLog($"{enemy.Name} cannot move. The charge is lost.");
            return;
        }

        enemy.ChargeRecoveryLeft = 1;
        LanceLog($"{enemy.Name} charges!");

        var ctx = new MoveContext(grid);
        for (int k = 1; k <= LanceRange; k++)
        {
            if (!IsValidActor(enemy) || enemy.CurrentTile == null)
                return;
            var cur = enemy.CurrentTile.Axial;
            var next = cur + dir;
            var tile = grid.GetTile(next);

            if (tile == null || !tile.IsWalkable)
            {
                LanceLog($"{enemy.Name} pulls up at the edge of the ground.");
                return;
            }
            var from = grid.GetTile(cur);
            bool wall = tile.IsBlocked || tile.Height - from.Height >= grid.CliffHeightThreshold;
            if (wall)
            {
                LanceLog($"{enemy.Name} crashes into {(tile.IsBlocked ? "an obstacle" : "a wall of rock")} and is staggered.");
                TryStagger(enemy, null, 99, "the crash");
                return;
            }
            if (from.Height - tile.Height >= grid.CliffHeightThreshold)
            {
                LanceLog($"{enemy.Name} pulls up at the drop.");
                return;
            }

            var occupant = tile.Occupant;
            if (occupant != null && IsInstanceValid(occupant) && occupant.Stats.IsAlive)
            {
                if (occupant.TeamId == enemy.TeamId)
                {
                    LanceLog($"{enemy.Name} pulls up behind {occupant.Name}.");
                    return;
                }
                NoteEnemyAction($"charge_contact steps={k - 1} target={occupant.Name}");
                await StrikeTile(enemy, next, intent.Value, ranged: false, label: "Lance");
                return;
            }
            if (tile.IsOccupied)
                return;   // something that cannot be struck or ridden through

            enemy.PlaceOnTile(tile, MovementKind.Walked, ctx);
            await ToSignal(GetTree().CreateTimer(LanceStepBeat), "timeout");
            if (!IsValidActor(enemy) || enemy.CurrentTile == null)
                return;
            if (enemy.CurrentTile.Axial != next)
            {
                LanceLog($"{enemy.Name} is thrown off its line.");
                return;   // ice, a glyph or a reaction moved it
            }
        }
        LanceLog($"{enemy.Name} rides through and finds nobody in its path.");
    }

    private void LanceLog(string msg)
    {
        NoteEnemyAction(msg);   // the same sentence, on the activation's line
        GD.Print(msg);
        combatUI?.AppendActionLog(msg);
    }
}
