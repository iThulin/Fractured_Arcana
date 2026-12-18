// ============================================================
// CombatManager.TargetSpread.cs
// Stage 0F of docs/enemy_combat_integration_v1.md (2026-12-15).
//
// Soft target spread. Enemies plan one after another. Each plan adds
// to a tally of who is already being attacked and for how much, and a
// line soldier or archer weighs that tally before it keeps the target
// its planner picked.
//
//   Target is the planner's pick (nearest)      +5
//   Target is in the open (no cover from here)  +3
//   Target is wounded (below half health)       +2
//   One enemy already attacks it                -1
//   Two already attack it                       -3
//   Three or more already attack it             -6
//   Damage already planned would down it        -10
//
// These are preferences, and starting values. The planner's pick keeps
// the tie. Another unit is only considered when this enemy could act
// on it this turn: for melee, no more than two tiles further away than
// the pick; for a shot, in reach and in sight and not behind full cover.
//
// Who spreads: melee_advance and ranged_kite units, the disciplined
// line. Who does not, on purpose:
//   - pack hunters (the pack tag) concentrate;
//   - stalkers finish the wounded and brutes pick the strongest;
//   - scouts, chargers and unerring shots keep their own rules;
//   - anything aimed at a taunter, a structure, a decoy or an object.
//
// Layer:          System (combat AI)
// Collaborators:  CombatManager.EnemyIntents.cs (PlanAllEnemyIntents),
//                 CombatManager.Commitment.cs, CombatManager.SiegeDoors.cs
//                 (GateTargets)
// ============================================================

using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class CombatManager
{
    /// <summary>True (default): line soldiers and archers weigh who is already being attacked.
    /// False: every enemy keeps the target its planner picked.</summary>
    [Export] public bool SpreadTargets = true;

    private const int SpreadNearest = 5;
    private const int SpreadExposed = 3;
    private const int SpreadWounded = 2;
    private const int SpreadLethal = 10;
    private const int SpreadMeleeExtraTiles = 2;

    private readonly Dictionary<Unit, int> _spreadAttackers = new();
    private readonly Dictionary<Unit, int> _spreadDamage = new();

    /// <summary>From the top of PlanAllEnemyIntents: a new round of plans, an empty tally.</summary>
    private void BeginTargetSpread()
    {
        _spreadAttackers.Clear();
        _spreadDamage.Clear();
    }

    /// <summary>From PlanAllEnemyIntents, once per enemy, straight after it planned: let it
    /// reconsider its target, then add its plan to the tally the next enemy reads.</summary>
    private void ApplyTargetSpread(Unit enemy)
    {
        var intent = enemy?.CurrentIntent;
        if (intent == null)
            return;

        if (SpreadTargets)
            ReconsiderTarget(enemy, intent);

        var mark = intent.TargetUnit;
        if (mark == null || !IsInstanceValid(mark) || !playerUnits.Contains(mark))
            return;
        if (intent.Kind != IntentKind.Attack && intent.Kind != IntentKind.RangedAttack
            && intent.Kind != IntentKind.Channel && intent.Kind != IntentKind.Release
            && intent.Kind != IntentKind.Shove && !(intent.FieldMove != null && intent.Value > 0))
            return;

        _spreadAttackers[mark] = (_spreadAttackers.TryGetValue(mark, out int n) ? n : 0) + 1;
        if (intent.Kind != IntentKind.Shove)   // a shove's number is tiles or an estimate, not damage
            _spreadDamage[mark] = (_spreadDamage.TryGetValue(mark, out int d) ? d : 0) + intent.Value;
    }

    private static int SpreadCrowdPenalty(int attackers) => attackers switch
    {
        <= 0 => 0,
        1 => 1,
        2 => 3,
        _ => 6,
    };

    private int SpreadScore(Unit enemy, Unit candidate, bool plannersPick)
    {
        int score = plannersPick ? SpreadNearest : 0;
        if (grid.CoverBetween(candidate.CurrentTile.Axial, enemy.CurrentTile.Axial) == CoverKind.None)
            score += SpreadExposed;
        if (candidate.Stats.Health * 2 < candidate.Stats.MaxHealth)
            score += SpreadWounded;
        score -= SpreadCrowdPenalty(_spreadAttackers.TryGetValue(candidate, out int n) ? n : 0);
        int planned = _spreadDamage.TryGetValue(candidate, out int d) ? d : 0;
        if (planned > 0 && planned >= candidate.Stats.Health + candidate.Stats.Shield)
            score -= SpreadLethal;
        return score;
    }

    private void ReconsiderTarget(Unit enemy, EnemyIntent intent)
    {
        if (enemy?.CurrentTile == null || intent.TargetTile == null)
            return;
        if (intent.Kind != IntentKind.Attack && intent.Kind != IntentKind.RangedAttack)
            return;
        if (intent.Unerring || intent.Commitment == IntentCommitment.Direction)
            return;
        string key = CycleKeyFor(enemy);
        if (key != "melee_advance" && key != "ranged_kite")
            return;
        if (enemy.HasBehaviorTag("pack") || enemy.HasBehaviorTag("scout"))
            return;

        var pick = intent.TargetUnit;
        if (!IsValidActor(pick) || pick.CurrentTile == null || !playerUnits.Contains(pick))
            return;
        if (pick.IsStructure || pick.IsTaunting || pick.CurrentTile.Axial != intent.TargetTile.Value)
            return;
        if (State.RedirectAllTurnsRemaining > 0
            || (State.ActiveEffects?.OfType<RedirectAuraPersistentEffect>().Any(a => !a.IsExpired) ?? false))
            return;   // a decoy or a redirect owns the choice

        if (!_spreadAttackers.ContainsKey(pick))
            return;   // nobody else is on it: nothing to weigh

        bool ranged = intent.Kind == IntentKind.RangedAttack;
        var here = enemy.CurrentTile.Axial;
        int pickDist = grid.Distance(here, pick.CurrentTile.Axial);
        List<Unit> gate = GateTargets(enemy);   // null unless a gate stands

        Unit best = pick;
        int bestScore = SpreadScore(enemy, pick, plannersPick: true);
        foreach (var other in playerUnits)
        {
            if (other == null || other == pick || !IsInstanceValid(other) || !other.Stats.IsAlive
                || other.CurrentTile == null || other.IsStructure || other.HasStatus("untargetable"))
                continue;
            if (gate != null && !gate.Contains(other))
                continue;

            var there = other.CurrentTile.Axial;
            int dist = grid.Distance(here, there);
            if (ranged)
            {
                if (dist > enemy.AttackRange + 1 || !grid.HasLineOfSight(here, there)
                    || grid.CoverBetween(there, here) == CoverKind.High)
                    continue;
            }
            else if (dist > pickDist + SpreadMeleeExtraTiles)
            {
                continue;
            }

            int score = SpreadScore(enemy, other, plannersPick: false);
            if (score > bestScore)
            {
                bestScore = score;
                best = other;
            }
        }

        if (best == pick)
            return;

        var tile = best.CurrentTile.Axial;
        intent.TargetUnit = best;
        intent.TargetTile = tile;
        intent.ThreatTiles = new List<Vector2I> { tile };
        GD.Print($"[Spread] {enemy.Name} leaves {pick.Name} to the others and goes for {best.Name}.");
    }
}
