using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.ReliefDrill.cs
//
// Purpose:        The relief drill's half of the fight: its two marked
//                 tiles, the check at the end of each of its two rounds,
//                 and the line that says what to do next. An empty board
//                 does not pass it; only the handoff does.
// Layer:          Combat / runtime
// Collaborators:  ReliefDrill.cs (the rules of the two checks),
//                 CombatManager.Objectives.cs (the round boundary, the
//                 banner and the outcome latches),
//                 CombatManager.cs (CheckCombatEnd)
// See:            docs/eternal_academy_v1.md section 7
// ============================================================

public partial class CombatManager
{
    /// <summary>The two marked tiles, chosen once the party stands on the board. Null in any other fight.</summary>
    private List<Vector2I> _drillMarks;

    /// <summary>Who stood on each mark at the end of round 1.</summary>
    private Dictionary<Vector2I, string> _drillWatch = new();

    private bool DrillArmed => _drillMarks != null;

    /// <summary>From InitObjectiveState, before the board exists.</summary>
    private void ArmReliefDrill()
    {
        _drillMarks = ReliefDrill.Running ? new List<Vector2I>() : null;
        _drillWatch = new Dictionary<Vector2I, string>();
    }

    /// <summary>Two adjacent open tiles, as near as may be to three steps from the party, toward the
    /// enemy side. Chosen once.</summary>
    private void EnsureDrillMarks()
    {
        if (!DrillArmed || _drillMarks.Count > 0 || grid == null || isInDeploymentPhase || playerUnits.Count == 0)
        {
            return;
        }
        Vector2I from = ComputePlayerCentroid();
        Vector2I enemy = grid.SpawnZones.Find(z => z.Side == HexGridManager.SpawnSide.Enemy)?.Anchor ?? from;
        bool Open(Vector2I c) => grid.GetTile(c) is { IsWalkable: true, IsBlocked: false } t && !t.IsOccupied;

        var seen = new HashSet<Vector2I> { from };
        var queue = new Queue<Vector2I>();
        queue.Enqueue(from);
        (int off, int toEnemy, Vector2I a, Vector2I b)? best = null;
        while (queue.Count > 0)
        {
            Vector2I at = queue.Dequeue();
            foreach (var n in grid.GetNeighbors(at).OrderBy(c => c.X).ThenBy(c => c.Y))
            {
                if (!grid.StepLegal(at, n) || grid.GetTile(n) is not { IsWalkable: true, IsBlocked: false })
                {
                    continue;
                }
                if (Open(at) && Open(n))
                {
                    int off = Mathf.Abs(grid.Distance(from, at) - 3) + Mathf.Abs(grid.Distance(from, n) - 3);
                    int toEnemy = grid.Distance(at, enemy) + grid.Distance(n, enemy);
                    if (best == null || off < best.Value.off || off == best.Value.off && toEnemy < best.Value.toEnemy)
                    {
                        best = (off, toEnemy, at, n);
                    }
                }
                if (seen.Add(n))
                {
                    queue.Enqueue(n);
                }
            }
        }
        if (best == null)
        {
            GD.PushError("[ReliefDrill] No two open tiles to mark. The drill cannot be passed on this map.");
            return;
        }
        _drillMarks.Add(best.Value.a);
        _drillMarks.Add(best.Value.b);
        GD.Print($"[ReliefDrill] Marks at {best.Value.a} and {best.Value.b}.");
    }

    /// <summary>Where each conscious martial stands.</summary>
    private Dictionary<string, Vector2I> DrillStanding()
    {
        var at = new Dictionary<string, Vector2I>();
        foreach (var u in playerUnits)
        {
            if (u != null && IsInstanceValid(u) && u.Stats?.IsAlive == true && u.CurrentTile != null
                && !string.IsNullOrEmpty(u.CompanionId))
            {
                at[u.CompanionId] = u.CurrentTile.Axial;
            }
        }
        return at;
    }

    /// <summary>The end of a round, with roundNumber already on the next one. Sets the outcome latches.</summary>
    private void EvaluateReliefDrill()
    {
        EnsureDrillMarks();
        var standing = DrillStanding();
        if (roundNumber - 1 < ReliefDrill.Rounds)
        {
            _drillWatch = ReliefDrill.FirstWatch(_drillMarks, standing);
            if (_drillWatch.Count == 0)
            {
                _objectiveDefeat = true;
                combatUI?.AppendActionLog("Round 1 ended with nobody on a marked tile. The drill is over.");
            }
            else
            {
                combatUI?.AppendActionLog("The mark is held. Now relieve whoever holds it.");
                _objectiveZoneShown = false;   // only the held marks still count
            }
        }
        else if (ReliefDrill.Relieved(_drillWatch, standing))
        {
            _objectiveVictory = true;
            combatUI?.AppendActionLog("The mark changed hands. You passed the relief drill.");
        }
        else
        {
            _objectiveDefeat = true;
            combatUI?.AppendActionLog("Round 2 ended and the mark had not changed hands. The drill is over.");
        }
        RefreshObjectiveBanner();
        if (_objectiveVictory || _objectiveDefeat)
        {
            CheckCombatEnd();
        }
    }

    private void ShowDrillMarks()
    {
        EnsureDrillMarks();
        if (_objectiveZoneShown || _zoneRenderer == null || grid == null || _drillMarks.Count == 0)
        {
            return;
        }
        _zoneRenderer.ClearObjectiveZone();
        _zoneRenderer.ShowObjectiveZone(new HashSet<Vector2I>(_drillWatch.Count > 0 ? _drillWatch.Keys : _drillMarks), grid);
        _objectiveZoneShown = true;
    }

    private string DrillBannerText()
    {
        if (roundNumber < ReliefDrill.Rounds || _drillWatch.Count == 0)
        {
            return "Relief drill, round 1 of 2: end the round with a martial on either marked tile.";
        }
        var names = _drillWatch.Values
            .Select(id => playerUnits.Find(u => u != null && IsInstanceValid(u) && u.CompanionId == id)?.DisplayName ?? "your martial")
            .Distinct().ToList();
        return names.Count == 1
            ? $"Relief drill, round 2 of 2: move {names[0]} off the marked tile and end the round with your other martial on it. Both must be standing."
            : "Relief drill, round 2 of 2: end the round with your martials swapped on either marked tile. Both must be standing.";
    }
}
