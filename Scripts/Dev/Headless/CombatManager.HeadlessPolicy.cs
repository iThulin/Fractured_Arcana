#if DEBUG
using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

// ============================================================
// CombatManager.HeadlessPolicy.cs
//
// Purpose:        Choose movement, objective actions and attacks.
// Layer:          Debug tools
// Collaborators:  CombatManager.Headless.cs
// See:            docs/headless_combat_v1.md
// ============================================================

public partial class CombatManager
{
    private bool PlayDefending => _objective?.Kind == CombatObjectiveDef.KindHoldZone || CaptureActive;
    private bool PlayClearing => PlayStyle == "clear" && PlayFoes().Any();
    private Unit PlayWinch() => _placeStageNext <= _placeStageCount && _placeStageNext < _placeGateWinches.Count ? _placeGateWinches[_placeStageNext] : null;
    private Unit PlayLoot(Unit u) => !SeizeActive || IsCarrying(u) ? null : PlayObjects(CacheKind).OrderBy(o => PlayDistance(u, o)).FirstOrDefault();
    private Unit PlayStone(Unit u) => !Argument || SetPieceStage != 2 ? null
        : _setPiece.Tasks.Where(t => !t.Done).Select(t => t.Unit).OrderBy(s => PlayDistance(u, s)).FirstOrDefault();
    private List<Unit> PlayMarks() => PlayObjects(RitualActive ? RitualAnchorKind : StoresKind);
    private List<Unit> PlayTargets(Unit u)
    {
        List<Unit> targets = PlayFoes();
        if (!PlayClearing)
            targets.AddRange(PlayMarks());
        if (ReachActive && _placeStageCount == 0 && (!PlayClearing || PlayFoes().All(e => PlayDistance(u, e) > 6)))
            targets.AddRange(PlayObjects(GateKind).OrderBy(e => PlayDistance(u, e)).Take(1));
        return targets;
    }
    private int PlayRate(Unit u, Unit v)
    {
        int b = 40 - PlayDistance(u, v) * 2 - PlayHealth(v) / 2;
        if (!PlayClearing && (v.IsMapObject || v == _slayTarget || ReachActive && v == EnemyHoldingFarExit()))
            b += 80;
        if (!PlayClearing && PlayDefending && _objectiveZone.Contains(PlayPosition(v)))
            b += 25;
        if (PlaySetPiece && SetPieceStage == 2 && SetPieceMarks().Any(m => m.At == PlayPosition(v)))
            b += 40;
        if (!PlayClearing && IsValidActor(_wardUnit))
            b += Math.Max(0, 20 - 4 * PlayDistance(_wardUnit, v));
        if (v.AttackRange > 3)
            b += 10;
        return b;
    }
    private IEnumerable<Vector2I> PlayGoals(Unit u)
    {
        if (u.HasStatus("wildlife"))
            return PlayFoes().Select(PlayPosition);
        if ((PlayStyle == "screen" || PlayStyle == "mission") && PlayDefending && !CaptureActive)
        {
            Vector2I point = grid.RecipeMidpoint;
            Vector2I goal = point + (u.IsMartial ? new Vector2I(2, 0) : new Vector2I(1, 0));
            if (u.IsMartial && grid.Distance(PlayPosition(u), goal) <= 2 && PlayFoes().Any(e => PlayDistance(u, e) <= 3))
                return PlayFoes().Where(e => PlayDistance(u, e) <= 3).Select(PlayPosition);
            return new[] { goal };
        }
        if (PlayStyle == "press" && CaptureActive)
        {
            if (u.IsMartial && PlayFoes().Any(e => _objectiveZone.Contains(PlayPosition(e))))
                return PlayFoes().Where(e => _objectiveZone.Contains(PlayPosition(e))).Select(PlayPosition);
            if (!_objectiveZone.Contains(PlayPosition(u)))
                return new[] { grid.RecipeMidpoint };
            if (u.IsMartial && PlayFoes().Any())
                return PlayFoes().Select(PlayPosition);
            return new[] { grid.RecipeMidpoint };
        }
        if (PlaySetPiece && SetPieceStage == 1 && IsValidActor(PlayWinch()))
            return new[] { PlayPosition(PlayWinch()) };
        if (PlaySetPiece && SetPieceStage == 2)
            return PlayGraves(u);
        if (!PlayClearing)
        {
            if (PlayDefending)
            {
                if (!_objectiveZone.Contains(PlayPosition(u)))
                    return _objectiveZone;
                if (u.IsMartial)
                    return PlayFoes().Where(v => _objectiveZone.Contains(PlayPosition(v)) || PlayDistance(u, v) <= 2).Select(PlayPosition);
                return new[] { PlayPosition(u) };
            }
            if (IsValidActor(_wardUnit))
            {
                if (PlayDistance(u, _wardUnit) > 2)
                    return new[] { PlayPosition(_wardUnit) };
                if (!u.IsMartial)
                    return new[] { PlayPosition(u) };
                return PlayFoes().Where(v => PlayDistance(v, _wardUnit) <= 4).Select(PlayPosition);
            }
            if (SeizeActive)
            {
                if (IsCarrying(u))
                    return ExitTiles();
                if (PlayLoot(u) is Unit box)
                    return new[] { PlayPosition(box) };
            }
            if (RitualActive || DestroyActive)
                return PlayMarks().Select(PlayPosition);
            if (ReachActive)
            {
                if (IsValidActor(PlayWinch()))
                    return new[] { PlayPosition(PlayWinch()) };
                if (_placeStageCount == 0 && PlayObjects(GateKind).Count > 1)
                    return PlayObjects(GateKind).Select(PlayPosition);
                return _objectiveZone;
            }
            if (IsValidActor(_slayTarget))
                return new[] { PlayPosition(_slayTarget) };
        }
        return PlayFoes().Select(PlayPosition);
    }
    private Dictionary<Vector2I, int> PlayDistanceField(Unit u, IEnumerable<Vector2I> sites)
    {
        var dist = new Dictionary<Vector2I, int>();
        var q = new PriorityQueue<Vector2I, int>();
        foreach (Vector2I c in sites)
        {
            q.Enqueue(c, 0);
            dist[c] = 0;
        }
        while (q.TryDequeue(out Vector2I c, out int d))
        {
            if (dist[c] < d)
                continue;
            TileData t = grid.GetTile(c);
            if (t == null)
                continue;
            int n = d + Math.Max(1, t.MoveCost) + (d > 0 && t.IsOccupied && t.Occupant != u ? (t.Occupant.IsMapObject ? 20 : 3) : 0);
            foreach (Vector2I a in grid.GetNeighbors(c))
            {
                if (dist.TryGetValue(a, out int was) && was <= n)
                    continue;
                TileData z = grid.GetTile(a);
                if (z == null || !z.IsWalkable || z.IsBlocked || !grid.StepLegal(a, c))
                    continue;
                dist[a] = n;
                q.Enqueue(a, n);
            }
        }
        return dist;
    }

    private bool PlayCanSpell(CardHalf h, Vector2I at, Unit v) =>
        h.Targeting is SelectUnitTarget ut && !ut.friendlyOnly
        && ut.BlockedAt(grid, at, PlayPosition(v)) == TargetBlock.None;

    private bool PlayCanHit(Unit u, Vector2I at, Unit v)
    {
        int distance = grid.Distance(at, PlayPosition(v));
        return u.AttackRange == 1
            ? distance == 1 && Math.Abs(grid.GetTile(at).Height - v.CurrentTile.Height) <= grid.CliffHeightThreshold
            : distance <= u.AttackRange && grid.HasLineOfSight(at, PlayPosition(v));
    }

    private bool PlayMove(Unit u, HashSet<Vector2I> used)
    {
        if (!u.CanMove() || (u.CurrentActionPoints == 0 && u.FreeMoveTiles == 0))
            return false;
        Vector2I at = PlayPosition(u);
        Dictionary<Vector2I, int> field = PlayDistanceField(u, PlayGoals(u));
        List<Unit> enemies = PlayTargets(u);
        bool normal = (PlayClearing || !(PlaySetPiece || PlayDefending || ReachActive || SeizeActive || RitualActive || DestroyActive || IsValidActor(_slayTarget) || IsValidActor(_wardUnit)));
        if (!u.IsMartial && normal && enemies.Any(e => PlayDistance(u, e) <= 4) && u.Stats.Mana < 1)
            return false;
        double Score(Vector2I a)
        {
            if (a != at && ZoneOfControlCostTo(u, a) > 0 && _idleRounds < 2)
                return double.NegativeInfinity;
            double s = -10 * field.GetValueOrDefault(a, 999);
            if (normal && u.IsMartial && u.AttackRange > 1 && enemies.Any(v => PlayCanHit(u, a, v)))
            {
                int nearest = enemies.Min(v => grid.Distance(PlayPosition(v), a));
                s = 10 * Math.Min(nearest, u.AttackRange);
            }
            // A caster can get stuck behind a choke when every path crosses
            // a warning. After two idle rounds, prioritize making progress.
            if (_idleRounds >= 2)
                return -field.GetValueOrDefault(a, 999);
            if (enemies.Any(v => v.CurrentIntent?.Revealed == true && v.CurrentIntent.ThreatTiles.Contains(a)))
                s -= 25;
            if (grid.GetTile(a)?.IsHazardous == true)
                s -= 20;
            if (a == at)
                s += 1;
            if (grid.HasAnyCover(a))
                s += 0.6;
            if (PlayStyle != "screen" && PlayStyle != "press" && PlayStyle != "mission" && PlayDefending && !PlayClearing && _objectiveZone.Contains(a))
                s += 50;
            if (u.IsMartial && enemies.Any(v => PlayCanHit(u, a, v)))
                s += normal ? 16 : 4;
            if (!u.IsMartial)
            {
                if (normal && enemies.Any(v => grid.Distance(PlayPosition(v), a) <= 2))
                    s -= 21;
                if (u.DeckData.Hand.Any(c => PlayCanFireAt(u, c, a, enemies)))
                    s += normal ? 35 : 7;
            }
            return s;
        }
        Dictionary<Vector2I, int> choices = grid.GetReachableTilesWithCost(u);
        Vector2I next = choices.Keys.Where(a => !used.Contains(a) && field.ContainsKey(a)).Append(at).OrderByDescending(Score).First();
        if (next == at)
            return false;
        TryMoveSelectedUnit(grid.GetTileView(next));
        if (!IsValidActor(u))
        {
            PlayEvent("fallen", u);
            return true;
        }
        if (PlayPosition(u) == at)
            return false;
        used.Add(next);
        PlayEvent("move", u, null, choices[next], at.ToString());
        return true;
    }
    private bool PlayCard(Unit u)
    {
        if (u.School != CardSchool.Elementalist)
            return PlaySchoolSpell(u);
        if (u.DeckData == null || u.Stats.Mana <= 0)
            return false;
        List<Unit> targets = PlayTargets(u);
        var choices = new List<(int score, Card c, Unit v)>();
        foreach (Card c in u.DeckData.Hand)
        {
            CardHalf h = c.TopHalf;
            if (h == null || h.ManaCost > u.Stats.Mana || FindChooseOne(h.Effects) != null)
                continue;
            if ((h.Name == "Tremor Step" || h.Name == "Frost Step") && u.CurrentActionPoints > 0 && u.EffectiveMoveRange < 4 && PlayGoals(u).Any() && PlayGoals(u).Min(a => grid.Distance(a, PlayPosition(u))) > 3)
                choices.Add((h.Name == "Tremor Step" ? 3 : 2, c, u));
            foreach (Unit v in targets.Where(v => PlayCanSpell(h, PlayPosition(u), v)))
            {
                int damage = h.Name switch
                {
                    "Frost Lance" => 7,
                    "Chain Lightning" => 6,
                    "Ember Bolt" or "Frost Shard" => 4,
                    _ => 3
                };
                int score = PlayRate(u, v) + damage * 2 + (damage >= PlayHealth(v) ? 32 : 0) + (h.Name == "Chain Lightning" && targets.Any(e => e != v && PlayDistance(e, v) <= 3) ? 6 : 0);
                choices.Add((score, c, v));
            }
        }
        foreach (var (_, card, v) in choices.OrderByDescending(p => p.score))
        {
            if (PlayHalf(u, card, true, v, PlayPosition(v), v == u ? "step" : "cast"))
                return true;
        }
        return false;
    }
    private bool PlayStrike(Unit u)
    {
        // A free strike (Pack Tactics) spends itself instead of AP.
        int Left() => u.CurrentActionPoints + u.FreeStrikes;
        if (Left() < 1)
            return false;
        foreach (Unit v in PlayTargets(u).Where(v => PlayCanHit(u, PlayPosition(u), v)).OrderByDescending(v => PlayRate(u, v)))
        {
            int hp = PlayHealth(v), ap = Left();
            string previous = OpenPlay(u, "strike");
            TryMartialAttack(u, v);
            ClosePlay(u, "strike", previous, Left() < ap);
            if (Left() < ap)
            {
                PlayEvent("strike", u, v, hp - PlayHealth(v));
                return true;
            }
        }
        return false;
    }
    private async Task PlayRound()
    {
        if (_playOrder == null)
        {
            _playOrder = playerUnits.Where(u => IsValidActor(u) && u.IsMartial && u.HasStatus("wildlife") && !IsPartyUnit(u))
                .Concat(PlayParty().OrderBy(u => u.IsMartial)).ToList();
            _playTurn = _playStep = 0;
        }
        for (; _playTurn < _playOrder.Count; _playTurn++, _playStep = 0)
        {
            Unit u = _playOrder[_playTurn];
            if (PlayFinished || !IsValidActor(u) || !u.CanAct())
                continue;
            if (_playStep == 0)
                _playUsed = new HashSet<Vector2I> { PlayPosition(u) };
            HashSet<Vector2I> used = _playUsed;
            while (_playStep < 14 && !PlayFinished && IsValidActor(u) && u.CanAct())
            {
                int i = _playStep++;
                SelectUnit(u);
                if (selectedUnit != u)
                    break;
                if (i == 0 && u.HasStatus("wildlife"))
                    PlayEvent("wildlife", u);
                if (u.HasStatus("wildlife") && SeizeActive && ExitTiles().Contains(PlayPosition(u)) && u.CurrentActionPoints > 0)
                {
                    List<Vector2I> away = grid.GetReachableTilesWithCost(u).Keys
                        .Where(a => !ExitTiles().Contains(a))
                        .OrderByDescending(a => grid.GetNeighbors(a).Count(x => grid.GetTile(x)?.CanEnter(u) == true))
                        .ToList();
                    if (away.Count > 0)
                    {
                        Vector2I old = PlayPosition(u);
                        TryMoveSelectedUnit(grid.GetTileView(away[0]));
                        PlayEvent("move", u, null, 0, old.ToString());
                        await PlayFrame();
                        continue;
                    }
                }
                if (!PlayClearing && (SeizeActive && IsCarrying(u) || ReachActive && OnFarExit(u))
                    && WithdrawAllowed(out _))
                {
                    PlayEvent("exit", u);
                    OnWithdrawPressed();
                    await PlayFrame();
                    break;
                }
                Unit obj = IsPartyUnit(u) ? (PlayWinch() ?? PlayStone(u) ?? PlayLoot(u)) : null;
                bool did = false;
                if (!PlayClearing && IsValidActor(obj) && PlayDistance(u, obj) == 1 && u.CurrentActionPoints > 0)
                {
                    int ap = u.CurrentActionPoints;
                    string kind = obj.MapObjectKind;
                    TryWorkObject(u, obj);
                    did = u.CurrentActionPoints < ap;
                    if (did)
                        PlayEvent("work", u, obj, 0, kind);
                }
                if (!did && u.IsMartial && EdgeRules.UsesEdge(u))
                    did = PlayTechnique(u);
                if (!did)
                    did = u.IsMartial ? PlayStrike(u) : PlayCard(u);
                if (!did)
                    did = PlayMove(u, used);
                if (!did)
                {
                    if (u.IsMartial && u.CurrentActionPoints > 0)
                    {
                        int before = u.CurrentActionPoints;
                        TryBrace(u);
                        if (before > u.CurrentActionPoints)
                            PlayEvent("brace", u);
                    }
                    break;
                }
                await PlayFrame();
                await PlayFrame();
                await WaitForPlayStack();
                await PlayMoment();
                if (_playLeft)
                    return;
            }
        }
        _playOrder = null;
    }
}
#endif
