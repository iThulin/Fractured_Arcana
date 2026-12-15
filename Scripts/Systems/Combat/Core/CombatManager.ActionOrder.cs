// ============================================================
// CombatManager.ActionOrder.cs
// Readiness: the order enemies plan and act in (ruled 2026-12-15).
//
// Every enemy has a readiness. Highest acts first. Until now the
// order was BaseSpeed, which is also how far a unit moves and how
// many action points it has, so a slow unit could never act early
// and a fast one never late.
//
//   "readiness" in a unit's JSON sets it. A unit that does not
//   author one uses its BaseSpeed, so every existing unit acts in
//   the order it always did.
//   Unit.Readiness can be set on a spawned unit to move it for one
//   fight (an encounter's lever).
//
// One order, used three times: enemies PLAN in it (so an enemy that
// plans later can see what earlier ones committed to: the target
// spread today, a brute pushing into a marked blast later), they ACT
// in it, and deferred attacks land in it. Ties keep spawn order.
//
// The player sees it: each enemy's nameplate carries its place in the
// enemy turn (1ST, 2ND, ...), and the intent tooltip says so in words.
//
// Layer:          System (combat AI)
// Collaborators:  CombatManager.EnemyIntents.cs (PlanAllEnemyIntents,
//                 RunEnemyTurn, RefreshThreatTiles),
//                 CombatManager.IntentTime.cs (deferred attacks),
//                 UnitDefinition.Readiness, Unit.Readiness,
//                 Unit.ActionOrder, UnitNameplate
// ============================================================

using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class CombatManager
{
    /// <summary>A unit's readiness: its own, or its BaseSpeed when none was authored.</summary>
    private static int ReadinessOf(Unit unit)
    {
        if (unit == null || !IsInstanceValid(unit))
            return 0;
        return unit.Readiness ?? unit.Stats?.BaseSpeed ?? 0;
    }

    /// <summary>The enemies in the order they plan and act: readiness, highest first.
    /// A stable sort, so equal readiness keeps spawn order.</summary>
    private List<Unit> EnemiesInActionOrder() =>
        enemyUnits.OrderByDescending(ReadinessOf).ToList();

    /// <summary>Writes each living enemy's place in the enemy turn (1 is first) for the
    /// nameplate. 0 for anything that will not act.</summary>
    private void StampActionOrder()
    {
        if (enemyUnits == null)
            return;
        int place = 0;
        foreach (var enemy in EnemiesInActionOrder())
        {
            if (enemy == null || !IsInstanceValid(enemy))
                continue;
            enemy.ActionOrder = IsValidActor(enemy) && enemy.CurrentIntent != null ? ++place : 0;
        }
    }
}
