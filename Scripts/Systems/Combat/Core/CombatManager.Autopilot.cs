using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.Autopilot.cs  (dev tooling)
//
// Purpose:        The player's seat for the headless fight
//                 simulator. A simple heuristic plays the party's
//                 turn through the SAME entry points a mouse uses
//                 (SelectUnit, TryMoveSelectedUnit,
//                 OnCardDroppedOnTile, TryArmedOrDefaultAction,
//                 OnEndTurnPressed), so every rule, cost and
//                 trigger runs as it does in a real fight.
// Layer:          Combat core (dev only; inert unless
//                 FightSimRunner.Active)
// Collaborators:  FightSimRunner (drives SimStep each frame),
//                 FightSimStats (what was cast, what it did)
// See:            docs/fight_simulator_v1.md
// ============================================================
//
// The policy, in order, for each unit that can still act:
//   1. Cast the card half whose damage preview (the R22 CombatSim run, the
//      same numbers the drag preview shows) deals the most health damage,
//      with a bonus for a kill. Ties go to the cheaper half.
//   2. A martial unit strikes the weakest enemy it can reach.
//   3. Move one step of a route: martial units head for a tile next to an
//      enemy; a caster holding a damage half that cannot land from here heads
//      for a tile where it would (range and sight); other casters head for a
//      tile 2 to 4 from the nearest enemy. Routes follow the walking rules, so
//      walls are walked around.
//   4. Once nothing above applies, cast any half that previews no damage
//      (shields, buffs, summons, terrain), on self, then the most hurt ally,
//      then the nearest enemy, then the ground beside that enemy.
// Reaction windows are passed, choose-one cards take option 0, two-step
// targets are cancelled, and post-cast card choices take the default pick.
// It ignores mission objectives other than killing.

public partial class CombatManager
{
    internal CombatPhase SimPhase => currentPhase;
    internal int SimRound => roundNumber;
    internal bool SimInDeployment => isInDeploymentPhase;
    internal bool SimEnemyPhaseRunning => enemyPhaseRunning;
    internal IReadOnlyList<Unit> SimPlayerUnits => playerUnits;
    internal IReadOnlyList<Unit> SimEnemyUnits => enemyUnits;
    internal int SimEnemiesKilled => _outcomeEnemiesKilled;
    internal int SimPartyDowned => _outcomePartyDowned;
    internal string SimObjectiveKind => _objective?.Kind ?? CombatObjectiveDef.KindAnnihilate;

    private readonly HashSet<Unit> _simDone = new();
    private readonly Dictionary<Unit, int> _simMoves = new();
    private readonly HashSet<(Unit, Guid, bool)> _simFailedThisTurn = new();
    private int _simTurnRound = -1;
    private int _simStepsThisTurn;
    /// <summary>Reach (range, needs sight) of the damage halves the last damage pass
    /// found. When none of them landed, the caster walks to where one would.</summary>
    private readonly List<(int range, bool los)> _simWantedShots = new();
    private const int SimMaxStepsPerTurn = 80;
    private const int SimMaxMovesPerUnit = 3;
    private const int SimMaxCastTries = 24;

    /// <summary>Ends deployment with the default placement (the Confirm button).</summary>
    internal void SimEndDeployment()
    {
        if (isInDeploymentPhase)
            EndDeploymentPhase();
    }

    /// <summary>Clears anything that waits on a click. True when it did something,
    /// so the caller waits a frame before the next action.</summary>
    internal bool SimServiceInterrupts()
    {
        if (_activeChoice != null)
        {
            var req = _activeChoice;
            _activeChoice = null;
            TeardownChoiceUi();
            req.Complete(req.DefaultPick());
            ShowNextChoice();
            return true;
        }
        if (_priorityWindowOpen && !_priorityPassed)
        {
            OnPriorityPassPressed();
            return true;
        }
        if (TwoStepPending)
        {
            CancelTwoStep("simulator");
            return true;
        }
        return false;
    }

    /// <summary>One player action. False once the party has nothing left it wants
    /// to do this turn; the caller then ends the turn.</summary>
    internal bool SimStep()
    {
        if (currentPhase != CombatPhase.PlayerTurn || enemyPhaseRunning)
            return false;
        if (_simTurnRound != roundNumber)
        {
            _simTurnRound = roundNumber;
            _simDone.Clear();
            _simMoves.Clear();
            _simFailedThisTurn.Clear();
            _simStepsThisTurn = 0;
        }
        if (++_simStepsThisTurn > SimMaxStepsPerTurn)
            return false;

        foreach (var u in playerUnits.ToList())
        {
            if (!SimCanCommand(u) || _simDone.Contains(u))
                continue;
            if (selectedUnit != u)
                SelectUnit(u);

            if (!SimCanCommand(u))
                continue;
            if (SimTryBestDamageCast(u))
                return true;
            if (!SimCanCommand(u))
                continue;
            if (u.IsMartial && SimTryStrike(u))
                return true;
            if (SimTryAdvance(u))
                return true;
            if (SimTrySupportCast(u))
                return true;

            _simDone.Add(u);
        }
        return false;
    }

    /// <summary>End Turn, past the idle-unit warning (the second press).</summary>
    internal void SimEndTurn()
    {
        if (currentPhase != CombatPhase.PlayerTurn || _priorityWindowOpen)
            return;
        _endTurnConfirmPending = true;
        OnEndTurnPressed();
    }

    private bool SimCanCommand(Unit u) =>
        IsValidActor(u) && u.IsPlayerControlled && !u.IsStructure && !u.IsObjectiveWard
        && !u.IsAwaitingArrival && !u.IsDeathQueued && u.CanAct();

    private List<Unit> SimLivingEnemies() =>
        enemyUnits.Where(e => IsValidActor(e) && !e.IsDeathQueued && !e.IsMapObject && !e.IsStructure).ToList();

    private int SimNearestEnemyDistance(Vector2I from, List<Unit> enemies)
    {
        int best = int.MaxValue;
        foreach (var e in enemies)
            best = Math.Min(best, grid.Distance(from, e.CurrentTile.Axial));
        return best;
    }

    // ── 1. Damage casts ─────────────────────────────────────────────────────

    private bool SimTryBestDamageCast(Unit u)
    {
        _simWantedShots.Clear();
        if (u.IsMartial || u.DeckData == null || u.DeckData.Hand.Count == 0)
            return false;
        var enemies = SimLivingEnemies();
        if (enemies.Count == 0)
            return false;

        var tiles = SimCandidateTiles(u, enemies);
        var options = new List<(Card card, bool top, TileData tile, float score, int cost)>();
        foreach (var card in u.DeckData.Hand.ToList())
        {
            foreach (bool top in new[] { true, false })
            {
                var half = top ? card.TopHalf : card.BottomHalf;
                if (half == null || _simFailedThisTurn.Contains((u, card.InstanceId, top)))
                    continue;
                if (half.ManaCost > u.Stats.Mana)
                    continue;
                foreach (var tile in tiles)
                {
                    var map = ComputePreviewDamage(half, tile);
                    if (map == null || map.Count == 0)
                        continue;
                    float score = 0f;
                    foreach (var kv in map)
                    {
                        int hp = Math.Max(0, kv.Key.Stats.Health);
                        int dealt = Math.Min(kv.Value, hp);
                        score += dealt;
                        if (kv.Value >= hp && hp > 0)
                            score += 6f;
                    }
                    if (score > 0f)
                        options.Add((card, top, tile, score, half.ManaCost));
                }
            }
        }
        foreach (var o in options)
        {
            var half = o.top ? o.card.TopHalf : o.card.BottomHalf;
            var shot = half?.Targeting switch
            {
                SelectUnitTarget ut => (ut.range, ut.los),
                SelectTileTarget tt => (tt.range, false),
                _ => (6, true),
            };
            if (!_simWantedShots.Contains(shot))
                _simWantedShots.Add(shot);
        }
        if (options.Count == 0)
            return false;

        int tries = 0;
        foreach (var o in options.OrderByDescending(o => o.score).ThenBy(o => o.cost))
        {
            if (!u.DeckData.Hand.Contains(o.card))
                continue;
            if (++tries > SimMaxCastTries)
                break;
            if (SimCast(u, o.card, o.top, o.tile, "damage"))
                return true;
        }
        // Nothing in range landed: remember, so the support pass does not retry these.
        return false;
    }

    /// <summary>Tiles worth aiming at: every living unit within 10 tiles, the
    /// caster's own tile, and the ground next to each enemy.</summary>
    private List<TileData> SimCandidateTiles(Unit u, List<Unit> enemies)
    {
        var set = new HashSet<Vector2I>();
        var from = u.CurrentTile.Axial;
        foreach (var e in enemies)
        {
            if (grid.Distance(from, e.CurrentTile.Axial) > 10)
                continue;
            set.Add(e.CurrentTile.Axial);
            foreach (var n in grid.Tiles.Keys)
                if (grid.Distance(n, e.CurrentTile.Axial) == 1)
                    set.Add(n);
        }
        set.Add(from);
        var list = new List<TileData>();
        foreach (var c in set)
        {
            var t = grid.GetTile(c);
            if (t != null && grid.GetTileView(c) != null)
                list.Add(t);
        }
        return list;
    }

    private bool SimCast(Unit u, Card card, bool top, TileData tile, string kind)
    {
        var view = grid.GetTileView(tile.Axial);
        if (view == null)
            return false;
        int manaBefore = u.Stats.Mana;
        int handBefore = u.DeckData.Hand.Count;
        var proxy = new CardUi();
        proxy.SetCard(card);
        FightSimStats.BeginCast(card, top, kind);
        try
        {
            _chooseOneIndex = 0;   // choose-one: option 0, decided at cast time
            OnCardDroppedOnTile(proxy, top, view);
            if (TwoStepPending)
                CancelTwoStep("simulator");
        }
        catch (Exception e)
        {
            GD.PrintErr($"[FightSim] cast of {card.BlueprintId} threw: {e.Message}");
        }
        finally
        {
            _chooseOneIndex = null;
            proxy.Free();
        }
        bool cast = !u.DeckData.Hand.Contains(card) || u.DeckData.Hand.Count < handBefore || u.Stats.Mana < manaBefore;
        FightSimStats.EndCast(cast);
        if (!cast)
            _simFailedThisTurn.Add((u, card.InstanceId, top));
        return cast;
    }

    // ── 2. Martial strike ───────────────────────────────────────────────────

    private bool SimTryStrike(Unit u)
    {
        var enemies = SimLivingEnemies()
            .OrderBy(e => grid.Distance(u.CurrentTile.Axial, e.CurrentTile.Axial))
            .ThenBy(e => e.Stats.Health)
            .Take(4)
            .ToList();
        foreach (var e in enemies)
        {
            int ap = u.CurrentActionPoints;
            int hp = e.Stats.Health + e.Stats.Shield + e.Stats.Armor;
            FightSimStats.BeginStrike(u);
            try
            {
                DisarmAction(refresh: false);
                TryArmedOrDefaultAction(e);
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[FightSim] strike threw: {ex.Message}");
            }
            bool acted = u.CurrentActionPoints < ap || !IsValidActor(e)
                || e.Stats.Health + e.Stats.Shield + e.Stats.Armor < hp;
            FightSimStats.EndStrike(acted);
            if (acted)
                return true;
        }
        return false;
    }

    // ── 3. Movement ─────────────────────────────────────────────────────────

    private bool SimTryAdvance(Unit u)
    {
        if (!u.CanMove() || _simMoves.GetValueOrDefault(u) >= SimMaxMovesPerUnit)
            return false;
        var enemies = SimLivingEnemies();
        if (enemies.Count == 0)
            return false;

        var here = u.CurrentTile.Axial;
        int nowDist = SimNearestEnemyDistance(here, enemies);
        bool seekShot = !u.IsMartial && u.DeckData != null && _simWantedShots.Count > 0;
        bool closeIn = u.IsMartial || u.DeckData == null;
        if (!seekShot && !closeIn && nowDist >= 2 && nowDist <= 4)
            return false;   // a caster already in its band stays put
        if (closeIn && nowDist <= 1)
            return false;

        // Goal tiles: where a held damage half would land, next to an enemy (martial),
        // or 2 to 4 tiles off one (caster). Then walk the board's own movement rules
        // outward from them, so a wall between here and there is walked around rather
        // than stared at.
        var goals = new List<Vector2I>();
        foreach (var c in grid.Tiles.Keys)
        {
            var gt = grid.GetTile(c);
            if (gt == null || !gt.IsWalkable || gt.IsBlocked)
                continue;
            bool goal = seekShot
                ? SimShotScore(c, enemies) <= 1f
                : closeIn
                    ? SimNearestEnemyDistance(c, enemies) == 1
                    : SimNearestEnemyDistance(c, enemies) is >= 2 and <= 4;
            if (goal)
                goals.Add(c);
        }
        var field = SimDistanceField(goals);
        int Field(Vector2I c) => field.TryGetValue(c, out int d) ? d : int.MaxValue;

        var reach = grid.GetReachableTilesWithCost(u);
        Vector2I? best = null;
        int bestField = Field(here);
        int bestCost = int.MaxValue;
        foreach (var kv in reach)
        {
            if (kv.Key == here)
                continue;
            var t = grid.GetTile(kv.Key);
            if (t == null || t.Occupant != null)
                continue;
            int f = Field(kv.Key);
            if (f < bestField || (best != null && f == bestField && kv.Value < bestCost))
            {
                best = kv.Key;
                bestField = f;
                bestCost = kv.Value;
            }
        }
        if (best == null)
            return false;

        _simMoves[u] = _simMoves.GetValueOrDefault(u) + 1;
        currentMoveTiles.Clear();
        foreach (var k in reach.Keys)
            currentMoveTiles.Add(k);
        var view = grid.GetTileView(best.Value);
        if (view == null)
            return false;
        int ap = u.CurrentActionPoints;
        try
        {
            TryMoveSelectedUnit(view);
        }
        catch (Exception e)
        {
            GD.PrintErr($"[FightSim] move threw: {e.Message}");
        }
        bool moved = IsValidActor(u) && (u.CurrentTile.Axial != here || u.CurrentActionPoints < ap);
        if (moved)
        {
            FightSimStats.NoteMove();
            _simFailedThisTurn.RemoveWhere(k => k.Item1 == u);   // new ground: what was out of range may not be now
        }
        return moved;
    }

    /// <summary>Steps from each tile to the nearest goal tile, walking the way a unit
    /// walks (walkable, unblocked, no magma, no cliff). Other units do not block: they
    /// will have moved, or the next turn will route around them.</summary>
    private Dictionary<Vector2I, int> SimDistanceField(List<Vector2I> goals)
    {
        var dist = new Dictionary<Vector2I, int>();
        var queue = new Queue<Vector2I>();
        foreach (var g in goals)
        {
            dist[g] = 0;
            queue.Enqueue(g);
        }
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            var curTile = grid.GetTile(cur);
            foreach (var n in grid.GetNeighbors(cur))
            {
                if (dist.ContainsKey(n))
                    continue;
                var t = grid.GetTile(n);
                if (t == null || !t.IsWalkable || t.IsBlocked || t.Reaction == ElementReaction.Magma)
                    continue;
                if (grid.BlockMovementAtCliffs && grid.IsCliff(t, curTile))
                    continue;
                dist[n] = dist[cur] + 1;
                queue.Enqueue(n);
            }
        }
        return dist;
    }

    /// <summary>Lower is better. 0 to 1 when one of the halves that could not land
    /// would reach an enemy from here (standing next to it costs a little); otherwise
    /// 5 plus the distance to the nearest enemy.</summary>
    private float SimShotScore(Vector2I at, List<Unit> enemies)
    {
        foreach (var e in enemies)
        {
            var to = e.CurrentTile.Axial;
            int d = grid.Distance(at, to);
            foreach (var (range, los) in _simWantedShots)
                if (d <= range && (!los || grid.HasLineOfSight(at, to)))
                    return d <= 1 ? 1f : 0f;
        }
        return 5f + SimNearestEnemyDistance(at, enemies);
    }

    // ── 4. Support casts ────────────────────────────────────────────────────

    private bool SimTrySupportCast(Unit u)
    {
        if (u.IsMartial || u.DeckData == null || u.DeckData.Hand.Count == 0 || u.CurrentTile == null)
            return false;
        var enemies = SimLivingEnemies();
        var targets = new List<TileData> { u.CurrentTile };
        foreach (var ally in playerUnits.Where(a => IsValidActor(a) && a != u && a.TeamId == u.TeamId)
                                        .OrderBy(a => (float)a.Stats.Health / Math.Max(1, a.Stats.MaxHealth)))
            targets.Add(ally.CurrentTile);
        if (enemies.Count > 0)
        {
            var nearest = enemies.OrderBy(e => grid.Distance(u.CurrentTile.Axial, e.CurrentTile.Axial)).First();
            targets.Add(nearest.CurrentTile);
            foreach (var n in grid.Tiles.Keys)
            {
                if (grid.Distance(n, nearest.CurrentTile.Axial) != 1)
                    continue;
                var t = grid.GetTile(n);
                if (t != null && t.Occupant == null)
                {
                    targets.Add(t);
                    break;
                }
            }
        }

        foreach (var card in u.DeckData.Hand.OrderByDescending(c => Math.Max(c.TopHalf?.ManaCost ?? 0, c.BottomHalf?.ManaCost ?? 0)).ToList())
        {
            foreach (bool top in new[] { true, false })
            {
                var half = top ? card.TopHalf : card.BottomHalf;
                if (half == null || half.ManaCost > u.Stats.Mana)
                    continue;
                if (_simFailedThisTurn.Contains((u, card.InstanceId, top)))
                    continue;
                foreach (var t in targets)
                {
                    if (!u.DeckData.Hand.Contains(card))
                        break;
                    if (SimCast(u, card, top, t, "support"))
                        return true;
                    _simFailedThisTurn.Remove((u, card.InstanceId, top));   // try the next target
                }
                _simFailedThisTurn.Add((u, card.InstanceId, top));
            }
        }
        return false;
    }
}
