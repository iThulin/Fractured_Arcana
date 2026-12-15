// ============================================================
// CombatManager.Commitment.cs
// Stage 0B/0C of docs/enemy_combat_integration_v1.md (2026-12-14).
//
// What an enemy has committed to, kept apart from what the player
// can see (EnemyIntent.Revealed) and from what the enemy knows.
//
//   Tile:  the blow lands on TargetTile, on whoever stands there.
//          Every intent before this stage, and still the default.
//   Unit:  the blow follows TargetUnit. A melee attacker walks after
//          its mark as far as its movement allows and loses the blow
//          if it cannot reach. A shot is aimed where the mark stands
//          when it fires; range, sight and cover still refuse it.
//          The attacker never switches to another victim.
//
// Direction, Area, Reactive and Self are declared for the stages that
// follow (0D, phases 1 to 4). Nothing sets them yet.
//
// Pinning: anything that moves an attack in time or re-aims it
// (Defer, Advance, a redirect, a swap of marks) first fixes a
// unit-locked attack to the tile its mark stands on. From then on it
// is an ordinary tile-locked attack.
//
// Unit-locked today: Attack and RangedAttack aimed at a living player
// unit, except chargers (the charge tag), the brute key and unerring
// shots, which keep their own rules until their stages. Scripted
// fights, the tutorial and exams keep tile-locking throughout.
//
// Layer:          System (combat AI)
// Collaborators:  CombatManager.EnemyIntents.cs (PlanIntent,
//                 ExecuteMeleeIntent, ExecuteRangedIntent,
//                 RefreshThreatTiles), CombatManager.IntentTime.cs,
//                 CombatManager.Enchanter.cs, CombatManager.AimLines.cs
// ============================================================

using Godot;
using System.Collections.Generic;

public partial class CombatManager
{
    /// <summary>True (default): ordinary melee strikes and direct shots follow their mark.
    /// False: every attack is tile-locked, as before 2026-12-14. Read when an enemy plans,
    /// so a change takes effect from the next plan.</summary>
    [Export] public bool UnitLockedAttacks = true;

    /// <summary>Called once on every finished plan. Marks the plan unit-locked when the
    /// rules in this file's header hold. Otherwise leaves it tile-locked.</summary>
    private EnemyIntent CommitPlan(Unit enemy, EnemyIntent intent)
    {
        if (intent == null)
            return intent;
        if (ScriptedFight || TutorialStepsArmed || EncounterRouter.Instance?.ExamFitting != null)
            return intent;
        if (CommitFacing(enemy, intent))   // chargers, the brute, the gust (CombatManager.Facing.cs)
            return intent;
        if (!UnitLockedAttacks)
            return intent;
        if (intent.Kind != IntentKind.Attack && intent.Kind != IntentKind.RangedAttack)
            return intent;
        if (intent.Unerring || intent.TargetTile == null)
            return intent;
        if (enemy.HasBehaviorTag("charge") || CycleKeyFor(enemy) == "melee_target_highest_hp")
            return intent;

        var mark = intent.TargetUnit;
        if (!IsValidActor(mark) || mark.CurrentTile == null || mark.IsStructure || !playerUnits.Contains(mark))
            return intent;
        if (mark.CurrentTile.Axial != intent.TargetTile.Value)
            return intent;   // aimed at ground beside the mark, not at the mark

        intent.Commitment = IntentCommitment.Unit;
        return intent;
    }

    /// <summary>The tile this attack is aimed at now. For a unit-locked attack whose mark has
    /// moved, the intent's tile and threat footprint move with it. A mark that is gone or
    /// cannot be targeted leaves the attack on the last tile it stood on.</summary>
    private Vector2I FollowMark(Unit enemy, EnemyIntent intent)
    {
        var tile = intent.TargetTile.Value;
        if (intent.Commitment != IntentCommitment.Unit)
            return tile;

        var mark = intent.TargetUnit;
        if (!IsValidActor(mark) || mark.CurrentTile == null || mark.HasStatus("untargetable"))
            return tile;

        var now = mark.CurrentTile.Axial;
        if (now == tile)
            return tile;

        var offset = now - tile;
        intent.TargetTile = now;
        if (intent.ThreatTiles == null || intent.ThreatTiles.Count <= 1)
        {
            intent.ThreatTiles = new List<Vector2I> { now };
        }
        else
        {
            for (int i = 0; i < intent.ThreatTiles.Count; i++)
                intent.ThreatTiles[i] += offset;
        }
        return now;
    }

    /// <summary>Fixes a unit-locked attack to the tile its mark stands on now. Does nothing
    /// to any other intent.</summary>
    private void PinIntent(Unit enemy)
    {
        var intent = enemy?.CurrentIntent;
        if (intent == null || intent.Commitment != IntentCommitment.Unit || intent.TargetTile == null)
            return;
        FollowMark(enemy, intent);
        intent.Commitment = IntentCommitment.Tile;
    }

    /// <summary>Moves every unit-locked intent's tile onto its mark. True when any moved,
    /// so the caller knows the painted threat is out of date.</summary>
    private bool SyncPursuitTiles()
    {
        if (enemyUnits == null)
            return false;
        bool moved = false;
        foreach (var enemy in enemyUnits)
        {
            if (!IsValidActor(enemy))
                continue;
            var intent = enemy.CurrentIntent;
            if (intent == null || intent.Commitment != IntentCommitment.Unit || intent.TargetTile == null)
                continue;
            var before = intent.TargetTile.Value;
            if (FollowMark(enemy, intent) != before)
                moved = true;
        }
        return moved;
    }
}
