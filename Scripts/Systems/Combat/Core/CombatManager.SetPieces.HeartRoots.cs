using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.SetPieces.HeartRoots.cs  (partial of CombatManager)
//
// Purpose:        Hess's own rule, the living ground. In stage two
//                 three heart-roots each grow it one tile further
//                 every round, and it heals her side. A root that is
//                 destroyed takes its ground with it. In stage three
//                 Hess does nothing until she is damaged, and every
//                 root left standing heals her each round.
//                 The ground is GrowthManager's: Saplings owned by the
//                 root, so fire, harvests and low cover are the ones
//                 every Druid already has.
// Layer:          Combat / runtime
// Collaborators:  CombatManager.SetPieces.cs (the roots as tasks),
//                 GrowthManager.cs (Seed, Wither, KeepsSaplings),
//                 CombatManager.Field.cs (her plan while she waits),
//                 CombatManager.cs (HandleUnitAttacked)
// See:            docs/archmage_set_pieces_v1.md section 3.5
// ============================================================

public partial class CombatManager
{
    private const int LivingGroundHeal = 2;
    private const int RootHeal = 2;

    /// <summary>From the opening of stage two: the root's own tile and the ones around it.</summary>
    private void PlantRoots()
    {
        GrowRing(0);
        GrowRing(1);
        _setPiece.Ring = 1;
    }

    /// <summary>The tiles at exactly this distance from each root. A tile fire has cleared is not planted again,
    /// because the ground only ever spreads outward.</summary>
    private void GrowRing(int distance)
    {
        foreach (SetPieceTask task in _setPiece.Tasks.Where(TaskStands))
        {
            foreach (TileData tile in grid.Tiles.Values)
            {
                if (tile != null && tile.IsWalkable && !tile.IsBlocked && tile.TerrainType != TileTerrainType.Water
                    && grid.Distance(tile.Axial, task.Site) == distance && tile.GrowthStage == GrowthManager.StageNone)
                {
                    State.Growth?.Seed(tile, GrowthManager.StageSapling, task.Unit);
                }
            }
        }
    }

    /// <summary>A round of stage two has ended: her side heals on the ground, then the ground spreads.</summary>
    private void TurnLivingGround()
    {
        List<Unit> healed = enemyUnits.Where(u => IsValidActor(u) && u.Stats.Health < u.Stats.MaxHealth
            && OnLivingGround(u)).ToList();
        foreach (Unit unit in healed)
        {
            HealEnemy(unit, LivingGroundHeal);
        }
        if (healed.Count > 0)
        {
            SetPieceNews($"Living ground heals {string.Join(", ", healed.Select(ShownName))}: up to {LivingGroundHeal} health each.");
        }
        _setPiece.Ring++;
        GrowRing(_setPiece.Ring);
        SetPieceNews("The living ground spreads 1 tile further from each root.");
    }

    /// <summary>Outlined like any marked tile: a Sapling alone is hard to see on grass.</summary>
    private IEnumerable<(Vector2I At, string Label, string Note)> LivingGroundMarks() => !HeartRoots || SetPieceStage != 2
        ? Enumerable.Empty<(Vector2I, string, string)>()
        : grid.Tiles.Where(t => IsLivingGround(t.Value)).Select(t => (t.Key, "",
            $"Living ground. An enemy standing here when the round ends heals {LivingGroundHeal}. Fire burns it away."));

    [NotSaved] private bool _groundMarksDue;

    /// <summary>From the growth hook: fire or a harvest changed a tile between two rounds.</summary>
    private void QueueLivingGroundMarks()
    {
        if (!HeartRoots || _groundMarksDue)
        {
            return;
        }
        _groundMarksDue = true;
        Callable.From(() =>
        {
            _groundMarksDue = false;
            if (IsInsideTree())
            {
                DrawSetPieceMarks();
            }
        }).CallDeferred();
    }

    private bool IsLivingGround(TileData tile) => tile is { GrowthStage: > 0 }
        && _setPiece.Tasks.Exists(t => t.Unit != null && t.Unit == tile.GrowthOwner);

    private bool OnLivingGround(Unit unit) => IsLivingGround(unit.CurrentTile);

    private static void HealEnemy(Unit unit, int amount)
    {
        unit.Stats.Health = Math.Min(unit.Stats.MaxHealth, unit.Stats.Health + amount);
        unit.RefreshHealthBar();
    }

    private int RootsLeft => _setPiece.Tasks.Count(t => !t.Done);

    /// <summary>A round of stage three has ended.</summary>
    private void FeedHess()
    {
        if (RootsLeft == 0 || !IsValidActor(_slayTarget) || _slayTarget.Stats.Health >= _slayTarget.Stats.MaxHealth)
        {
            return;
        }
        _setPiece.Awake = true;   // poison counts, even once the roots have healed it
        int before = _slayTarget.Stats.Health;
        HealEnemy(_slayTarget, RootHeal * RootsLeft);
        SetPieceNews($"The roots you left heal Hess {_slayTarget.Stats.Health - before}.");
    }

    private bool HessWaits(Unit unit) => HeartRoots && !_setPiece.Awake && unit != null && unit == _slayTarget
        && unit.Stats.Health >= unit.Stats.MaxHealth;

    /// <summary>From HandleUnitAttacked: the first hit on her ends the waiting, and her plan is made again at once.</summary>
    private void NoteHessStruck(Unit target)
    {
        if (!HeartRoots || _setPiece.Awake || target == null || target != _slayTarget)
        {
            return;
        }
        _setPiece.Awake = true;
        SetPieceNews("You have damaged Hess. From now on she moves and attacks like any enemy.");
        if (currentPhase == CombatPhase.PlayerTurn)
        {
            Callable.From(ReplanHess).CallDeferred();   // once the hit is done
        }
    }

    private void ReplanHess()
    {
        if (IsInsideTree() && IsValidActor(_slayTarget) && currentPhase == CombatPhase.PlayerTurn)
        {
            PlanArrivals(new List<Unit> { _slayTarget });
        }
    }

    private string RootsLeftRule() => RootsLeft == 0 ? "" : $"The {(RootsLeft == 1 ? "root" : $"{RootsLeft} roots")} you left "
        + $"{(RootsLeft == 1 ? "heals" : "heal")} her {RootHeal * RootsLeft} at the end of each round.";
}
