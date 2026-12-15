using Godot;
using System.Linq;

// Debug fights only. Measure the final formation, including ward, leader,
// gate guards and pickets, after reactive deployment. No RNG or AI calls.
public partial class CombatManager
{
    private int _playtestMoves;
    private Key _playtestView;

    private void InspectOpening()
    {
        _playtestMoves = 0;
        if (grid == null || string.IsNullOrEmpty(EncounterDirector.ActiveId))
            return;

        var party = PartyPositions();
        var enemies = enemyUnits.Where(u => IsValidActor(u) && !u.IsStructure).ToList();
        int sight = 0, ready = 0, reachable = 0, zone = 0;
        bool contest = CaptureActive || _objective?.Kind == CombatObjectiveDef.KindHoldZone;
        if (contest)
            EnsureObjectiveZone();
        foreach (Unit enemy in enemies)
        {
            Vector2I at = enemy.CurrentTile.Axial;
            if (enemy.CurrentTile.Occupant != enemy || !enemy.CurrentTile.IsWalkable || enemy.CurrentTile.IsBlocked)
                GD.PushWarning($"[Opening] Check {enemy.Name} at {at} in {grid.ActiveFightId}.");
            if (party.Any(p => grid.HasLineOfSight(at, p)))
                sight++;

            // Same movement budget as the threat preview. A possibility, not
            // a prediction of this unit's intent, post leash or abilities.
            int cost = Mathf.Max(1, MartialAPCosts.AttackCost(enemy.AttackRange));
            int step = enemy.HasBehaviorTag("immobile") ? 0 : enemy.EffectiveMoveRange;
            int budget = step * Mathf.Max(0, enemy.MaxActionPoints - cost);
            var options = grid.GetReachableTilesWithBudget(enemy, budget);
            bool Threatens(Vector2I from) => party.Any(target =>
            {
                int distance = grid.Distance(from, target);
                if (distance == 1)
                    return true;
                int bonus = grid.GetTile(from).Height > grid.GetTile(target).Height ? 1 : 0;
                return enemy.AttackRange > 1 && distance <= enemy.AttackRange + bonus && HasClearShot(from, target);
            });
            if (enemy.AttackDamage > 0 && enemy.MaxActionPoints >= cost)
            {
                if (Threatens(at))
                    ready++;
                if (options.Keys.Any(Threatens))
                    reachable++;
            }
            if (contest && (_objectiveZone.Contains(at) ||
                grid.GetReachableTilesWithBudget(enemy, enemy.MaxActionPoints * step).Keys.Any(_objectiveZone.Contains)))
                zone++;
        }

        string report = $"{enemies.Count} enemies · {sight} with sight · {ready} in range · {reachable} in potential attack range with movement";
        if (contest)
            report += $" · {zone} can reach the zone";
        string layout = string.IsNullOrEmpty(grid.ActiveFightId) ? grid.MapRecipeId : grid.ActiveFightId;
        CombatDebugLauncher.RecordOpening(EncounterDirector.ActiveId, grid.MapSeed, layout, report);
        combatUI?.AppendActionLog(report);
        GD.Print($"[Opening] {EncounterDirector.ActiveId} / {layout} seed {grid.MapSeed}. {report}");
    }

    private bool HandlePlaytestView(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key ||
            key.Keycode is not (Key.F4 or Key.F5 or Key.F6 or Key.F7))
            return false;
        GetViewport().SetInputAsHandled();
        _playtestView = _playtestView == key.Keycode ? Key.None : key.Keycode;
        combatUI?.AppendActionLog(_playtestView switch
        {
            Key.F4 => "Open ground. Dots mark hazards. Double lines mark impassable edges.",
            Key.F5 => "Elevation. Brighter tiles are higher. Arrows point uphill.",
            Key.F6 => "Visible ground from the selected unit. The ring marks the viewpoint.",
            Key.F7 => "Enemy positions. Double rings mark guards and the leader.",
            _ => "Battlefield overlay hidden."
        });
        RefreshPlaytestView();
        return true;
    }

    private void RefreshPlaytestView()
    {
        if (_zoneRenderer == null || grid == null)
            return;
        Unit viewer = isInDeploymentPhase ? selectedDeployUnit : selectedUnit;
        if (!IsValidActor(viewer))
            viewer = FirstFieldedPlayerUnit();
        _zoneRenderer.DrawPlaytestView(grid, _playtestView, viewer?.CurrentTile?.Axial,
            u => _posts.ContainsKey(u) || u == _slayTarget);
    }
}
