using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

// ============================================================
// CombatManager.WorkIntent.cs  (partial of CombatManager)
//
// Purpose:        Combat overhaul stage C10: what an enemy is about to
//                 do to the BOARD is shown as an intent, the way an
//                 attack is. Until now hammering a gate, opening it,
//                 closing it and running for the Signal Fire were all
//                 shown as an attack or a guard, with a log line after
//                 the fact.
//
//                 IntentKind.Work covers all four. The intent carries a
//                 plain sentence (WorkNote) for the nameplate tooltip and
//                 marks the tiles it concerns as threat tiles: the object
//                 to be hammered, the fire, or the gateway that is about
//                 to close.
// Layer:          Combat / runtime
// Collaborators:  CombatManager.EnemyIntents.cs (PlanIntent wraps
//                   TelegraphBreach; ExecuteIntent routes Work here),
//                 CombatManager.EnemyBreach.cs (the breach itself),
//                 CombatManager.SignalFire.cs, CombatManager.GateKeeper.cs
//                   (their planners return Work),
//                 UnitNameplate.Intent.cs (glyph, title, tooltip)
// See:            docs/combat_c10_work_intent_v1.md
// ============================================================

public partial class CombatManager
{
    /// <summary>From PlanIntent, on every plan. A melee attack whose owner has no
    /// walking route to its mark on a long-wall map becomes a Work intent that says
    /// what it will do about that: open the gate at a winch it can reach, or hammer
    /// the weakest thing in the way. The mark is kept, so if the way is open by the
    /// time it acts, it attacks as planned. Every other plan passes through untouched.</summary>
    private EnemyIntent TelegraphBreach(Unit enemy, EnemyIntent intent)
    {
        if (intent == null || intent.Kind != IntentKind.Attack || intent.TargetTile == null)
            return intent;
        if (enemy?.CurrentTile == null || !LongWallOnMap || _posts.ContainsKey(enemy) || enemy.AttackRange > 1)
            return intent;

        var field = grid.WalkField(intent.TargetTile.Value);
        if (field.ContainsKey(enemy.CurrentTile.Axial))
            return intent;   // it can walk there: an ordinary attack

        var winch = FindWinchToOpen(enemy);
        if (winch != null)
        {
            intent.Kind = IntentKind.Work;
            intent.Revealed = true;   // what happens to the board is always shown in full
            intent.ThreatTiles = new List<Vector2I> { winch.CurrentTile.Axial };
            intent.WorkNote = "It cannot reach its target. It walks to the Gate Winch and opens the gate. " +
                              "If the way is already open when it acts, it attacks instead.";
            return intent;
        }

        Vector2I? at = FindBreachTarget(enemy, field);
        if (at == null)
            return intent;
        var td = grid.GetTile(at.Value);
        string what = td?.Occupant != null && td.Occupant.IsMapObject
            ? td.Occupant.DisplayName
            : (ObstacleCatalog.GetOrFallback(td?.ObstacleKind)?.Label ?? "wall");
        int dmg = enemy.AttackDamage > 0 ? enemy.AttackDamage : 5;
        intent.Kind = IntentKind.Work;
        intent.Revealed = true;
        intent.ThreatTiles = new List<Vector2I> { at.Value };
        intent.WorkNote = $"It cannot reach its target. It walks to the {what} and hammers it for {dmg}. " +
                          "If the way is already open when it acts, it attacks instead.";
        return intent;
    }

    /// <summary>From ExecuteIntent. The runner and the gate keeper do their own
    /// work. Anything else with a Work intent is a melee unit that planned to break
    /// through: the melee path walks, then breaches or opens the gate when there is
    /// still no route, and strikes its mark when there is one.</summary>
    private async Task ExecuteWorkIntent(Unit enemy, EnemyIntent intent)
    {
        if (!IsValidActor(enemy))
            return;
        if (await TryExecuteLightSignal(enemy))
            return;
        if (await TryExecuteManWinch(enemy))
            return;
        await ExecuteMeleeIntent(enemy, intent);
    }
}
