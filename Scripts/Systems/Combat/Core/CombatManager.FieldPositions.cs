using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.FieldPositions.cs
//
// Purpose:        Choose approaches to objectives, ward blockers,
//                 and meeting places for separated allies.
// Layer:          Combat
// Collaborators:  CombatManager.Field.cs, CombatManager.Protection.cs,
//                 HexGridManager.Pathfinding.cs
// See:            docs/enemy_field_actions_v1.md
// ============================================================

public partial class CombatManager
{
    private readonly HashSet<Unit> _benchTargets = new();
    private readonly HashSet<Vector2I> _markedGround = new();

    // Check terrain only. A party member who had a clear route to a zone
    // must still have one after all of this phase's proposed ground spells.
    private bool PreservesZoneRoute(List<Vector2I> area, Vector2I next)
    {
        if (!ReachActive && !CaptureActive && _objective?.Kind != CombatObjectiveDef.KindHoldZone)
            return true;
        EnsureObjectiveZone();
        if (_objectiveZone.Count == 0)
            return true;
        var blocked = new HashSet<Vector2I>(_markedGround);
        foreach (TileData tile in grid.Tiles.Values)
            if (tile.IsHazardous || tile.IsSlick)
                blocked.Add(tile.Axial);
        var proposed = new HashSet<Vector2I>(blocked) { next };
        proposed.UnionWith(area);
        foreach (Unit hero in playerUnits)
        {
            if (!IsValidActor(hero) || !IsPartyUnit(hero) || hero.EffectiveMoveRange <= 0)
                continue;
            Vector2I start = hero.CurrentTile.Axial;
            if (!grid.WalkField(start, proposed).Keys.Any(_objectiveZone.Contains) &&
                grid.WalkField(start, blocked).Keys.Any(_objectiveZone.Contains))
                return false;
        }
        return true;
    }

    private Unit NearestFormationAlly(Unit unit, string profile) => enemyUnits
        .Where(other => other != unit && IsValidActor(other) && other.TeamId == unit.TeamId &&
            other.FieldProfile == profile)
        .OrderBy(other => grid.Distance(unit.CurrentTile, other.CurrentTile)).FirstOrDefault();

    // A reachable defender matters only if no open path reaches the ward.
    // The other side of the blocker must connect to the ward.
    private Unit WardApproachTarget(Unit enemy)
    {
        if (grid.GetPathTo(enemy, _wardUnit.CurrentTile) != null)
            return _wardUnit;
        var occupied = grid.Tiles.Values.Where(t => t.IsOccupied && t.Occupant != enemy && t.Occupant != _wardUnit)
            .Select(t => t.Axial).ToHashSet();
        Dictionary<Vector2I, int> remaining = grid.WalkField(_wardUnit.CurrentTile.Axial, occupied);
        foreach (Unit blocker in playerUnits.Where(p => p != _wardUnit && IsValidActor(p) &&
            !p.HasStatus("untargetable")).OrderBy(p => grid.Distance(enemy.CurrentTile, p.CurrentTile)))
        {
            Vector2I cell = blocker.CurrentTile.Axial;
            if (grid.GetNeighbors(cell).Any(n => remaining.ContainsKey(n) && grid.StepLegal(cell, n))
                && grid.GetPathTo(enemy, blocker.CurrentTile) != null)
                return blocker;
        }
        return _wardUnit;
    }

    // Use the normal paid walk, including step reactions. Recompute after
    // each move since a slide, shove or pin can change the rest of a route.
    private void WalkFieldRoute(Unit unit, Vector2I goal, bool stopShort = false)
    {
        int budget = unit.CurrentActionPoints;
        while (budget-- > 0 && FieldMobile(unit) && CanSpendMoveAP(unit))
        {
            List<Vector2I> path = grid.GetPathTo(unit, grid.GetTile(goal));
            if (path == null || path.Count == 0)
                return;
            if (stopShort)
                path.RemoveAt(path.Count - 1);
            Dictionary<Vector2I, int> reach = grid.GetReachableTilesWithBudget(unit, unit.EffectiveMoveRange);
            TileData next = path.Where(reach.ContainsKey).Select(grid.GetTile).LastOrDefault(t => t.CanEnter(unit));
            if (next == null || !unit.TryMoveTo(grid, next))
                return;
        }
    }

    private EnemyIntent PlanFieldPosition(Unit u)
    {
        string id = u.FieldProfile;
        Vector2I from = u.CurrentTile.Axial;
        EnemyIntent Position(FieldAction move, Vector2I to, string note) => new EnemyIntent
        {
            FieldOrigin = from,
            FieldMove = move,
            Kind = IntentKind.Work,
            TargetTile = to,
            ThreatTiles = { to },
            Revealed = true,
            WorkNote = note
        };

        if (id == "engineer_shop_frame" && u.VacatedTurret is Vector2I post &&
            grid.GetTile(post)?.CanEnter(u) == true && !_fieldLandings.Contains(post))
            return Position(FieldAction.Occupy, post, "Moves to the fallen turret's tile without attacking.");

        if (id is "conductor_honored_dead" or "namer_bound_servant" or "hess_watching_pack"
            or "dire_wolf" or "carrion_hound" or "wildlife_wolf")
        {
            if (!FieldMobile(u) || Pressure(from) > 0 || CountAdjacentPackAllies(u, from) > 0)
                return null;
            Unit partner = NearestFormationAlly(u, id);
            if (partner == null && id == "namer_bound_servant")
                partner = NearestFormationAlly(u, "namer_first_layer");
            if (partner == null || grid.Distance(u.CurrentTile, partner.CurrentTile) == 1)
                return null;
            Unit mark = FindNearestPlayerUnit(u);
            if (!IsValidActor(mark) || mark.IsTaunting || HasTargetOverride(u))
                return null;
            // The closer member leads. Break ties in deployment order so
            // two separated allies never trade places trying to regroup.
            int distance = grid.Distance(u.CurrentTile, mark.CurrentTile);
            int other = grid.Distance(partner.CurrentTile, mark.CurrentTile);
            if (partner.FieldProfile == id && (other > distance ||
                (other == distance && enemyUnits.IndexOf(u) < enemyUnits.IndexOf(partner))))
                return null;
            Dictionary<Vector2I, int> reach = grid.GetReachableTilesWithBudget(u, u.EffectiveMoveRange);
            foreach (Vector2I cell in grid.GetNeighbors(partner.CurrentTile.Axial)
                .Where(at => reach.ContainsKey(at) && !_fieldLandings.Contains(at) &&
                    grid.GetTile(at).CanEnter(u) && !grid.GetTile(at).IsHazardous)
                .OrderBy(at => grid.Distance(at, mark.CurrentTile.Axial)).ThenBy(at => reach[at]))
            {
                if (grid.Distance(cell, mark.CurrentTile.Axial) == 1)
                    return null;   // the ordinary Pack attack already favors this flank
                return Position(FieldAction.Regroup, cell, $"Moves beside {partner.Name} without attacking.");
            }
            return null;
        }

        if (id is not ("astrologer_read_ahead" or "astrologer_sealkeeper" or "wenna_proctor"
            or "joren_earths_argument"))
            return null;
        Unit runner = FindNearestPlayerUnit(u);
        if (!IsValidActor(runner) || HasTargetOverride(u) || runner.IsTaunting)
            return null;
        Vector2I origin = runner.CurrentTile.Axial;
        Vector2I? objective = id == "joren_earths_argument" ? Vector2I.Zero : FieldObjective(origin);
        if (objective is not Vector2I goal || grid.GetTile(goal) == null)
            return null;
        if (id == "astrologer_read_ahead")
        {
            List<Vector2I> route = grid.GetPathTo(runner, grid.GetTile(goal));
            if (route == null || route.Count < 2 || grid.Distance(from, origin) <= 1 ||
                _fieldLandings.Contains(route[0]) || grid.Distance(from, route[0]) > PredictedMoveTiles(u) ||
                grid.Distance(from, route[1]) != grid.Distance(from, route[0]) + 1)
                return null;
            int damage = u.AttackDamage;
            EnemyIntent intercept = Position(FieldAction.Intercept, route[1],
                $"Moves to the first tile and attacks the next for {damage} damage. Change routes to dodge.");
            intercept.FieldStep = route[0];
            intercept.ThreatTiles.Insert(0, route[0]);
            intercept.BaseValue = intercept.Value = damage;
            return intercept;
        }
        if (id == "wenna_proctor" && GetBulwarkWard(u) != null)
            return null;
        if (Pressure(from) > 0)
        {
            if (id == "joren_earths_argument")
                return PlanSoldier(u);
            if (grid.Distance(from, goal) <= 2 && grid.Distance(from, origin) == 1)
            {
                return new EnemyIntent
                {
                    Kind = IntentKind.Shove,
                    TargetUnit = runner,
                    TargetTile = origin,
                    ThreatTiles = { origin },
                    Value = ShieldBashDamage,
                    BaseValue = ShieldBashDamage,
                    ShoveTiles = 1,
                    ShoveCollision = ShieldBashDamage
                };
            }
            return PlanSoldier(u);
        }
        foreach (Vector2I cell in grid.GetNeighbors(goal).Append(goal)
            .Where(at => at == from || (!_fieldLandings.Contains(at) && grid.GetTile(at).CanEnter(u)
                && !grid.GetTile(at).IsHazardous))
            .OrderBy(at => grid.Distance(at, origin)).ThenBy(at => grid.Distance(from, at)))
        {
            if (cell == from || (FieldMobile(u) && grid.GetPathTo(u, grid.GetTile(cell)) != null))
                return Position(FieldAction.Screen, cell,
                    "Moves to the marked tile and gains 2 armor for 1 turn if it reaches it.");
        }
        return null;
    }
}
