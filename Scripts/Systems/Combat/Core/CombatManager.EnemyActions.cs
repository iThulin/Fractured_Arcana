// ============================================================
// CombatManager.EnemyActions.cs
// Phase 0 of docs/enemy_combat_integration_v1.md, built 2026-12-16:
// one record per enemy activation, so the overhaul can be measured.
//
// Each time an enemy acts, a line is appended to
//     user://telemetry/enemy_actions.csv
// with what it planned and what came of it:
//
//   fight        a number shared by every line of one fight
//   template     the debug template, when one was forced
//   round, order the round and the unit's place in the enemy turn
//   unit, def    its name and its definition id
//   kind         the intent kind it planned
//   commitment   Tile, Unit, Direction or Area
//   act          a lancer's beat or a brute's action, else empty
//   value        the number the intent carried
//   strikes      strikes that reached resolution in this activation
//   damage       health and shield the party lost in it
//   armor        armour the unit gained in it
//   moved        tiles the unit ended away from where it began
//   displaced    tiles the party's units were moved, in total
//   outcome      hit, no_damage, no_strike, or acted
//   reason       for no_strike: target_moved (the player's doing) or
//                unreached (it could not get there, or the blow was
//                cancelled). Empty otherwise.
//
// The plan's key distinction is in "reason": an enemy that fails
// because the player countered it is target_moved; one that fails
// because it planned something it could not do is unreached.
//
// A fizzled or staggered plan never reaches an activation and is not
// recorded here.
//
// Layer:          Dev / measurement
// Collaborators:  CombatManager.EnemyIntents.cs (RunEnemyTurn)
// ============================================================

using Godot;
using System.Collections.Generic;
using System.Text;

public partial class CombatManager
{
    /// <summary>True (default): append one line per enemy activation to
    /// user://telemetry/enemy_actions.csv.</summary>
    [Export] public bool RecordEnemyActions = true;

    private const string EnemyActionsDir = "user://telemetry";
    private const string EnemyActionsPath = "user://telemetry/enemy_actions.csv";
    private const string EnemyActionsHeader =
        "fight,template,round,order,unit,def,kind,commitment,act,value,strikes,damage,armor,moved,displaced,outcome,reason";

    private long _enemyActionFight;
    private bool _enemyActionOpen;
    private EnemyIntent _eaIntent;
    private Vector2I _eaTile;
    private int _eaArmor;
    private int _eaStrikes;
    private bool _eaMarkMoved;
    private readonly List<(Unit unit, int pool, Vector2I tile)> _eaParty = new();

    private static int PartyPool(Unit unit) =>
        unit != null && IsInstanceValid(unit) && unit.Stats.IsAlive ? unit.Stats.Health + unit.Stats.Shield : 0;

    /// <summary>From RunEnemyTurn, just before an enemy acts.</summary>
    private void BeginEnemyActionRecord(Unit enemy)
    {
        _enemyActionOpen = false;
        if (!RecordEnemyActions || CombatSim.Active || !IsValidActor(enemy) || enemy.CurrentTile == null)
            return;

        _eaIntent = enemy.CurrentIntent;
        _eaTile = enemy.CurrentTile.Axial;
        _eaArmor = enemy.Stats.Armor;
        _eaStrikes = _strikesResolved;
        _eaMarkMoved = false;
        if (_eaIntent?.TargetTile != null && _eaIntent.Commitment != IntentCommitment.Unit)
        {
            var mark = _eaIntent.TargetUnit;
            _eaMarkMoved = mark != null && IsInstanceValid(mark) && mark.Stats.IsAlive && mark.CurrentTile != null
                           && playerUnits.Contains(mark) && mark.CurrentTile.Axial != _eaIntent.TargetTile.Value;
        }

        _eaParty.Clear();
        foreach (var unit in playerUnits)
        {
            if (unit == null || !IsInstanceValid(unit) || unit.CurrentTile == null)
                continue;
            _eaParty.Add((unit, PartyPool(unit), unit.CurrentTile.Axial));
        }
        _enemyActionOpen = true;
    }

    /// <summary>From RunEnemyTurn, just after that enemy acted: write the line.</summary>
    private void EndEnemyActionRecord(Unit enemy)
    {
        if (!_enemyActionOpen)
            return;
        _enemyActionOpen = false;

        int damage = 0;
        int displaced = 0;
        foreach (var (unit, pool, tile) in _eaParty)
        {
            int now = PartyPool(unit);
            if (now < pool)
                damage += pool - now;
            if (unit != null && IsInstanceValid(unit) && unit.CurrentTile != null)
                displaced += grid.Distance(tile, unit.CurrentTile.Axial);
        }

        bool alive = enemy != null && IsInstanceValid(enemy) && enemy.Stats.IsAlive && enemy.CurrentTile != null;
        int moved = alive ? grid.Distance(_eaTile, enemy.CurrentTile.Axial) : 0;
        int armor = alive ? System.Math.Max(0, enemy.Stats.Armor - _eaArmor) : 0;
        int strikes = _strikesResolved - _eaStrikes;

        var intent = _eaIntent;
        var kind = intent?.Kind ?? IntentKind.Unknown;
        bool wantsToStrike = kind == IntentKind.Attack || kind == IntentKind.RangedAttack
                             || kind == IntentKind.Release || kind == IntentKind.Shove;
        string outcome;
        string reason = "";
        if (damage > 0)
        {
            outcome = "hit";
        }
        else if (wantsToStrike && strikes == 0 && displaced == 0)
        {
            outcome = "no_strike";
            reason = _eaMarkMoved ? "target_moved" : "unreached";
        }
        else if (wantsToStrike)
        {
            outcome = "no_damage";
        }
        else
        {
            outcome = "acted";
        }

        string act = intent == null ? ""
            : intent.Lance != LanceBeat.None ? intent.Lance.ToString()
            : intent.Brute != BruteAct.None ? intent.Brute.ToString()
            : "";

        if (_enemyActionFight == 0)
            _enemyActionFight = (long)Time.GetUnixTimeFromSystem();

        var sb = new StringBuilder();
        sb.Append(_enemyActionFight).Append(',')
          .Append(Csv(PlayerSession.DebugTemplateId)).Append(',')
          .Append(roundNumber).Append(',')
          .Append(enemy != null && IsInstanceValid(enemy) ? enemy.ActionOrder : 0).Append(',')
          .Append(Csv(enemy != null && IsInstanceValid(enemy) ? enemy.Name.ToString() : "")).Append(',')
          .Append(Csv(enemy != null && IsInstanceValid(enemy) ? enemy.DefinitionId : "")).Append(',')
          .Append(kind).Append(',')
          .Append(intent?.Commitment.ToString() ?? "").Append(',')
          .Append(act).Append(',')
          .Append(intent?.Value ?? 0).Append(',')
          .Append(strikes).Append(',')
          .Append(damage).Append(',')
          .Append(armor).Append(',')
          .Append(moved).Append(',')
          .Append(displaced).Append(',')
          .Append(outcome).Append(',')
          .Append(reason);
        AppendEnemyActionLine(sb.ToString());
    }

    private static string Csv(string text) =>
        string.IsNullOrEmpty(text) ? "" : text.Replace(',', ' ').Replace('\n', ' ');

    private static void AppendEnemyActionLine(string line)
    {
        DirAccess.MakeDirRecursiveAbsolute(EnemyActionsDir);
        bool exists = FileAccess.FileExists(EnemyActionsPath);
        using var file = FileAccess.Open(EnemyActionsPath,
            exists ? FileAccess.ModeFlags.ReadWrite : FileAccess.ModeFlags.Write);
        if (file == null)
            return;   // measurement never stops a fight
        if (exists)
            file.SeekEnd();
        else
            file.StoreLine(EnemyActionsHeader);
        file.StoreLine(line);
    }
}
