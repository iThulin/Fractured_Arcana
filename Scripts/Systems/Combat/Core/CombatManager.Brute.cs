// ============================================================
// CombatManager.Brute.cs
// Phase 4 of docs/enemy_combat_integration_v1.md (2026-12-16):
// the Brute is dangerous because of the ground around its target.
// Behaviour key melee_target_highest_hp.
//
// Three actions, chosen at plan time by what each would be worth:
//
//   Heavy Swing    its full attack on its target. Worth its damage.
//   Body Check     three eighths of its attack, then a 2-tile shove.
//                  Only when its target stands beside it.
//   Groundbreaker  five eighths of its attack on every hostile unit in
//                  the three tiles to its front, then a 1-tile shove of
//                  each. Only when two or more player units stand in
//                  one such arc from where it is.
//
// A shove is worth (starting values, from the plan document):
//   It moves the unit at all                         +2
//   Each point of damage it is expected to add       +1
//   The unit is stopped short (a collision)          +3
//   The path crosses burning ground                  +4
//   It lands in a blast one of the brute's side
//     is already channelling                         +4
//   It takes the unit out of the objective zone      +5
//   It takes the unit out of cover                   +3
//   It leaves the unit beside none of its friends    +2
//   It puts the unit into cover, or off fire         -4
//   It puts the unit into the objective zone         -5
//
// "A blast already channelling" is a caster's ChannelTile, which was
// committed the turn before, never a plan made this turn. With the
// brute acting before the casters (readiness), the shove comes first
// and the blast lands after.
//
// The highest worth wins; a tie goes to the Heavy Swing. Every action
// is direction-locked and draws the arrow. A swing or a body-check
// follows its own mark across the three tiles to its front
// (CombatManager.Facing.cs). A Groundbreaker is locked to the arc it
// was planned on and does not follow anyone.
//
// The damage of a Body Check or a Groundbreaker enters the stack like
// any strike, so it can be answered. If it is cancelled, nobody is
// shoved.
//
// Layer:          System (combat AI and resolution)
// Collaborators:  CombatManager.EnemyIntents.cs (PlanBrute,
//                 ExecuteIntent, StrikeTile, ResolveStrike,
//                 ResolveShovePath), CombatManager.Facing.cs,
//                 CombatManager.Indirect.cs (BlastFootprint),
//                 CombatManager.Objectives.cs (_objectiveZone),
//                 ForcedMove (Predict, StepAwayFrom)
// ============================================================

using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>Which of the brute's displacing actions an intent is. None for a Heavy Swing
/// and for every other unit's intents.</summary>
public enum BruteAct
{
    None,
    BodyCheck,
    Groundbreaker
}

public partial class CombatManager
{
    private const int BodyCheckTiles = 2;
    private const int GroundbreakerTiles = 1;

    private const int PushMoves = 2;
    private const int PushCollision = 3;
    private const int PushOntoFire = 4;
    private const int PushIntoBlast = 4;
    private const int PushOffObjective = 5;
    private const int PushOutOfCover = 3;
    private const int PushAlone = 2;
    private const int PushSafer = 4;
    private const int PushOntoObjective = 5;

    private static int BodyCheckDamage(Unit brute) => Math.Max(1, (brute.AttackDamage > 0 ? brute.AttackDamage : 5) * 3 / 8);
    private static int GroundbreakerDamage(Unit brute) => Math.Max(1, (brute.AttackDamage > 0 ? brute.AttackDamage : 5) * 5 / 8);

    // ── Planning ─────────────────────────────────────────────────────────────

    /// <summary>From PlanBrute: a Body Check or a Groundbreaker when one is worth more than
    /// the swing, else null and the brute swings.</summary>
    private EnemyIntent PlanBruteDisplacement(Unit enemy, Unit target, int swingDamage)
    {
        if (enemy?.CurrentTile == null || grid == null)
            return null;
        var here = enemy.CurrentTile.Axial;

        EnemyIntent best = null;
        int bestWorth = swingDamage;   // the swing keeps a tie
        int sweepSeen = -1;   // measurement: the best Groundbreaker on offer, -1 when none
        int checkSeen = -1;   // measurement: the Body Check's worth, -1 when the target is not beside it

        // Groundbreaker: two or more player units in one frontal arc.
        int sweepDamage = GroundbreakerDamage(enemy);
        for (int i = 0; i < FacingDirs.Length; i++)
        {
            var arc = new List<Vector2I>
            {
                here + FacingDirs[i], here + FacingDirs[(i + 1) % 6], here + FacingDirs[(i + 5) % 6]
            };
            int worth = 0;
            int count = 0;
            Unit centreMark = null;
            foreach (var coord in arc)
            {
                var victim = grid.GetTile(coord)?.Occupant;
                if (!IsBruteVictim(enemy, victim))
                    continue;
                count++;
                centreMark ??= victim;
                worth += sweepDamage + PushWorth(enemy, victim, here, GroundbreakerTiles, out _);
            }
            if (count >= 2 && worth > sweepSeen)
                sweepSeen = worth;
            if (count < 2 || worth <= bestWorth)
                continue;

            bestWorth = worth;
            best = new EnemyIntent
            {
                Kind = IntentKind.Attack,
                Brute = BruteAct.Groundbreaker,
                Commitment = IntentCommitment.Direction,
                LockedDirection = FacingDirs[i],
                FrontArc = true,   // drawn with its two side arrows when read
                TargetUnit = centreMark,
                TargetTile = arc[0],
                ThreatTiles = arc,
                Value = sweepDamage,
                BaseValue = sweepDamage,
                WorkNote = $"Groundbreaker: {sweepDamage} damage to every unit in the three marked tiles to its front, "
                           + "and each is shoved 1 tile away. It does not follow anyone who leaves those tiles.",
            };
        }

        // Body Check: the target stands beside it.
        if (target?.CurrentTile != null && grid.Distance(here, target.CurrentTile.Axial) == 1
            && IsBruteVictim(enemy, target))
        {
            int checkDamage = BodyCheckDamage(enemy);
            int worth = checkDamage + PushWorth(enemy, target, here, BodyCheckTiles, out var path);
            if (enemy.FieldProfile == "conductor_final_service" && path.Count > 0)
            {
                Unit keeper = NearestFormationAlly(enemy, "conductor_wake_keeper");
                if (keeper != null && grid.Distance(path[^1], keeper.CurrentTile.Axial) >
                    grid.Distance(target.CurrentTile, keeper.CurrentTile))
                    worth += swingDamage;
            }
            checkSeen = worth;
            if (worth > bestWorth)
            {
                bestWorth = worth;
                var threat = new List<Vector2I> { target.CurrentTile.Axial };
                threat.AddRange(path);
                best = new EnemyIntent
                {
                    Kind = IntentKind.Shove,
                    Brute = BruteAct.BodyCheck,
                    TargetUnit = target,
                    TargetTile = target.CurrentTile.Axial,
                    ThreatTiles = threat,
                    Value = checkDamage,
                    BaseValue = checkDamage,
                    ShoveTiles = BodyCheckTiles,
                    ShoveCollision = BodyCheckCollision(enemy),
                    WorkNote = $"Body Check: {checkDamage} damage, then it shoves its mark {BodyCheckTiles} tiles along "
                               + "the marked path. Whatever stops the shove short hurts more.",
                };
            }
        }

        SetPlanNote(enemy, $"swing={swingDamage} check={(checkSeen < 0 ? "na" : checkSeen.ToString())} "
            + $"sweep={(sweepSeen < 0 ? "na" : sweepSeen.ToString())} "
            + $"target_dist={(target?.CurrentTile != null ? grid.Distance(here, target.CurrentTile.Axial) : -1)} "
            + $"chose={(best == null ? "swing" : best.Brute.ToString())}");
        if (best != null)
            GD.Print($"[Brute] {enemy.Name} plans {(best.Brute == BruteAct.Groundbreaker ? "a Groundbreaker" : "a Body Check")} "
                     + $"(worth {bestWorth} against a swing of {swingDamage}).");
        return best;
    }

    private bool IsBruteVictim(Unit brute, Unit victim) =>
        victim != null && IsInstanceValid(victim) && victim.Stats.IsAlive && victim.CurrentTile != null
        && FoesOf(brute).Contains(victim) && !victim.IsStructure && !victim.HasStatus("untargetable");

    /// <summary>What shoving <paramref name="victim"/> straight away from
    /// <paramref name="from"/> for up to <paramref name="tiles"/> tiles is worth to the brute,
    /// by the table in this file's header. <paramref name="path"/> is the predicted path.</summary>
    private int PushWorth(Unit brute, Unit victim, Vector2I from, int tiles, out List<Vector2I> path)
    {
        var start = victim.CurrentTile.Axial;
        var dir = ForcedMove.StepAwayFrom(grid, from, start);
        path = ForcedMove.Predict(grid, victim, dir, tiles);
        if (ForcedMove.IsAnchored(victim))
            return 0;   // it will not move, and nothing stops it short

        int worth = 0;
        if (path.Count > 0)
            worth += PushMoves;
        if (path.Count < tiles)
            worth += PushCollision + BodyCheckCollision(brute);   // stopped short: the collision and its damage

        var landing = path.Count > 0 ? path[path.Count - 1] : start;
        var startTile = grid.GetTile(start);
        var landTile = grid.GetTile(landing);

        // Ground crossed: fire, and a drop.
        bool crossesFire = false;
        int prevHeight = startTile?.Height ?? 0;
        foreach (var coord in path)
        {
            var tile = grid.GetTile(coord);
            if (tile == null)
                continue;
            if (tile.IsHazardous)
                crossesFire = true;
            int drop = prevHeight - tile.Height;
            if (drop >= 2)
                worth += 3 * drop;   // the fall's own damage
            prevHeight = tile.Height;
        }
        if (crossesFire)
            worth += PushOntoFire + 2;   // the burn's own damage
        else if (path.Count > 0 && (startTile?.IsHazardous ?? false))
            worth -= PushSafer;   // off the fire it was standing in

        // A blast one of the brute's side committed the turn before.
        if (path.Count > 0)
        {
            foreach (var ally in SideOf(brute))
            {
                if (ally == null || ally == brute || !IsValidActor(ally) || ally.TeamId != brute.TeamId
                    || !ally.ChannelTile.HasValue)
                    continue;
                if (BlastFootprint(ally, ally.ChannelTile.Value).Contains(landing))
                {
                    worth += PushIntoBlast;
                    break;
                }
            }
        }

        // The objective zone.
        if (_objectiveZone != null && _objectiveZone.Count > 0 && path.Count > 0)
        {
            bool wasIn = _objectiveZone.Contains(start);
            bool nowIn = _objectiveZone.Contains(landing);
            if (wasIn && !nowIn)
                worth += PushOffObjective;
            else if (!wasIn && nowIn)
                worth -= PushOntoObjective;
        }

        // Cover, as the brute's nearest shooter sees it.
        if (path.Count > 0)
        {
            Unit shooter = null;
            int nearest = int.MaxValue;
            foreach (var ally in SideOf(brute))
            {
                if (ally == null || ally == brute || !IsValidActor(ally) || ally.CurrentTile == null
                    || ally.TeamId != brute.TeamId || ally.AttackRange <= 1)
                    continue;
                int d = grid.Distance(ally.CurrentTile.Axial, start);
                if (d < nearest)
                {
                    nearest = d;
                    shooter = ally;
                }
            }
            if (shooter != null)
            {
                var eye = shooter.CurrentTile.Axial;
                bool wasCovered = grid.CoverBetween(start, eye) != CoverKind.None;
                bool nowCovered = grid.CoverBetween(landing, eye) != CoverKind.None;
                if (wasCovered && !nowCovered)
                    worth += PushOutOfCover;
                else if (!wasCovered && nowCovered)
                    worth -= PushSafer;
            }
        }

        // Company: beside a friend before, beside none after.
        if (path.Count > 0 && BesideAFriend(victim, start) && !BesideAFriend(victim, landing))
            worth += PushAlone;

        return worth;
    }

    private bool BesideAFriend(Unit victim, Vector2I at)
    {
        foreach (var coord in grid.GetNeighbors(at))
        {
            var other = grid.GetTile(coord)?.Occupant;
            if (other != null && other != victim && IsInstanceValid(other) && other.Stats.IsAlive
                && (playerUnits.Contains(victim) ? playerUnits : enemyUnits).Contains(other) && !other.IsStructure)
                return true;
        }
        return false;
    }

    // ── Execution ────────────────────────────────────────────────────────────

    /// <summary>From ExecuteIntent, before its switch. Runs a Body Check or a Groundbreaker
    /// and returns true. False for every other intent.</summary>
    private async Task<bool> TryExecuteBrute(Unit enemy, EnemyIntent intent)
    {
        if (enemy == null || intent == null || intent.Brute == BruteAct.None)
            return false;
        if (!IsValidActor(enemy) || enemy.CurrentTile == null)
            return true;

        if (intent.Brute == BruteAct.BodyCheck)
            await ExecuteBodyCheck(enemy, intent);
        else
            await ExecuteGroundbreaker(enemy, intent);

        RefreshSelectedUnitUI();
        RefreshEnemyRoster();
        RefreshPlayerUnitBar();
        return true;
    }

    private async Task ExecuteBodyCheck(Unit enemy, EnemyIntent intent)
    {
        if (intent.TargetTile == null)
            return;
        if (grid.Distance(enemy.CurrentTile.Axial, intent.TargetTile.Value) > 1 && MayMove(enemy, out _))
            await MoveTowardTile(enemy, intent.TargetTile.Value, quiet: true);
        if (!IsValidActor(enemy))
            return;

        var tile = FrontArcTile(enemy, intent, intent.TargetTile.Value);
        if (grid.Distance(enemy.CurrentTile.Axial, tile) != 1)
        {
            combatUI?.AppendActionLog($"{enemy.Name} lunges at empty air.");
            return;
        }

        int before = _strikesResolved;
        await StrikeTile(enemy, tile, intent.Value, ranged: false, label: "Body Check");
        if (_strikesResolved == before || !IsValidActor(enemy))
            return;   // cancelled, or the brute did not survive the answer

        var victim = LastStrikeVictim;
        if (victim == null || !IsInstanceValid(victim) || !victim.Stats.IsAlive || victim.CurrentTile == null
            || victim.TeamId == enemy.TeamId)
            return;
        if (ClauseStruck(enemy))
        {
            LogClause(enemy, "push");
            return;
        }

        var path = ResolveShovePath(victim, enemy.CurrentTile.Axial, intent.ShoveTiles, apply: true,
                                    ctx: new MoveContext(grid), collision: intent.ShoveCollision);
        if (path.Count > 0 && enemy.FieldProfile == "wenna_curriculum" &&
            enemy.AbilityUseCounts.TryAdd("lesson", 1)) enemy.HoldNext = true;
        string msg = $"{enemy.Name} body-checks {victim.Name} {path.Count} tile(s) back.";
        GD.Print(msg);
        combatUI?.AppendActionLog(msg);
        if (path.Count > 0)
            await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
    }

    private async Task ExecuteGroundbreaker(Unit enemy, EnemyIntent intent)
    {
        if (intent.LockedDirection == null)
            return;
        var here = enemy.CurrentTile.Axial;
        int i = Array.IndexOf(FacingDirs, intent.LockedDirection.Value);
        if (i < 0)
            return;
        var arc = new[] { here + FacingDirs[i], here + FacingDirs[(i + 1) % 6], here + FacingDirs[(i + 5) % 6] };

        var struck = new List<Unit>();
        bool first = true;
        foreach (var coord in arc)
        {
            if (!IsValidActor(enemy))
                return;
            var occupant = grid.GetTile(coord)?.Occupant;
            if (occupant == null || !IsInstanceValid(occupant) || !occupant.Stats.IsAlive
                || occupant.TeamId == enemy.TeamId)
                continue;

            if (first)
            {
                first = false;
                string open = $"{enemy.Name} breaks the ground before it!";
                GD.Print(open);
                combatUI?.AppendActionLog(open);
                int before = _strikesResolved;
                await StrikeTile(enemy, coord, intent.Value, ranged: false, label: "Groundbreaker");
                if (_strikesResolved == before)
                    return;   // cancelled: the whole sweep is lost
            }
            else
            {
                ResolveStrike(enemy, coord, intent.Value, false, null);
            }
            if (LastStrikeVictim != null && IsInstanceValid(LastStrikeVictim) && LastStrikeVictim.Stats.IsAlive)
                struck.Add(LastStrikeVictim);
        }

        if (first)
        {
            combatUI?.AppendActionLog($"{enemy.Name} breaks the ground before it and finds nobody there.");
            return;
        }
        if (!IsValidActor(enemy) || ClauseStruck(enemy))
            return;

        foreach (var victim in struck)
        {
            if (victim == null || !IsInstanceValid(victim) || !victim.Stats.IsAlive || victim.CurrentTile == null
                || victim.TeamId == enemy.TeamId)
                continue;
            List<Vector2I> displaced = ResolveShovePath(victim, enemy.CurrentTile.Axial, GroundbreakerTiles, apply: true,
                             ctx: new MoveContext(grid), collision: BodyCheckCollision(enemy));
            if (displaced.Count > 0 && enemy.FieldProfile == "wenna_curriculum" &&
                enemy.AbilityUseCounts.TryAdd("lesson", 1)) enemy.HoldNext = true;
        }
        await ToSignal(GetTree().CreateTimer(0.35f), "timeout");
    }
}
