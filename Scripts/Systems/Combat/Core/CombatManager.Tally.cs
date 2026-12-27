using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// ============================================================
// CombatManager.Tally.cs  (partial of CombatManager)
//
// Purpose:        The Tally: a fallen enemy that rises for the
//                 player. It is spawned from its own unit
//                 definition, so it keeps its attack and its
//                 intent pattern, and it loses its abilities. The
//                 player never picks its target. It plans at the
//                 start of the player's turn, shows the plan over
//                 its head, and acts by itself after the player's
//                 units and constructs.
//
//                 A risen enemy plans and acts through the same
//                 routines the enemies use. Those ask FoesOf and
//                 SideOf which side is which, so nothing here
//                 repeats the enemy AI.
// Layer:          Combat
// Collaborators:  CombatManager.EnemyIntents.cs (PlanIntent,
//                 ExecuteIntent), CombatManager.Spirits.cs
//                 (SettleFallen, FallenThisTurn),
//                 NecromancerTallyEffects.cs (the cards), Unit.cs
//                 (IsRisen, RisenTurns, OwedHp)
// See:            docs/class_identity_necromancer_v1.md section 2b
// ============================================================

public partial class CombatManager
{
    /// <summary>The units <paramref name="unit"/> fights: the enemies for a risen enemy, the
    /// player's side for everything else that plans an intent.</summary>
    private List<Unit> FoesOf(Unit unit) => unit?.IsRisen == true ? enemyUnits : playerUnits;

    private List<Unit> SideOf(Unit unit) => unit?.IsRisen == true ? playerUnits : enemyUnits;

    private IEnumerable<Unit> RisenUnits() =>
        playerUnits.Where(u => u != null && IsInstanceValid(u) && u.IsRisen && u.Stats.IsAlive);

    /// <summary>Whether a fallen unit can come back on the other side: a creature with its own
    /// definition that fights. Constructs, objects and structures cannot.</summary>
    public static bool CanRise(Unit unit)
    {
        if (unit == null || unit.TeamId == 0 || unit.IsRisen || unit.IsSpirit || unit.IsConstruct
            || unit.IsStructure || unit.IsMapObject || unit.HasStatus("exiled"))
            return false;
        return !string.IsNullOrEmpty(unit.DefinitionId)
            && UnitRegistry.TryResolveId(unit.DefinitionId, out string id)
            && UnitRegistry.Get(id) is { AttackDamage: > 0 } def
            && !string.Equals(def.BehaviorKey, "inert", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>GameState.RaiseFallen: brings a fallen enemy back for the player, on the tile it
    /// fell on or a free one beside it. <paramref name="hp"/> 0 is half its HP, rounded up.
    /// <paramref name="turns"/> 0 is the rest of the fight. Null when it cannot rise.</summary>
    private Unit RaiseFallen(GameState.FallenRecord record, int hp, int turns)
    {
        if (CombatSim.Active || record?.Tile == null || record.Rose || string.IsNullOrEmpty(record.DefinitionId))
            return null;
        var tile = new[] { record.Tile }.Concat(grid.GetNeighbors(record.Tile.Axial).Select(n => grid.GetTile(n)))
            .FirstOrDefault(t => t != null && t.IsWalkable && !t.IsBlocked && !t.IsOccupied);
        if (tile == null)
        {
            combatUI?.AppendActionLog($"{record.Name} cannot rise: there is no free tile where it fell.");
            return null;
        }

        var unit = SpawnRegistryUnit(record.DefinitionId, tile, teamId: 0, risen: true);
        record.Rose = true;
        unit.IsPlayerControlled = false;
        unit.SummonerTeamId = 0;
        unit.IsCardSummon = true;
        unit.RisenTurns = turns;
        unit.Stats.MaxHealth = unit.Stats.Health = hp > 0 ? hp : Math.Max(1, (record.MaxHealth + 1) / 2);
        unit.DisplayName = $"Risen {record.Name}";
        unit.RefreshNameLabel();
        unit.ApplyRisenAppearance();
        unit.RefreshHealthBar();

        RegisterManager.Fire("necro.first_risen");
        string stay = turns > 0 ? $"for {turns} turn(s)" : "for the rest of the fight";
        combatUI?.AppendActionLog($"{record.Name} rises and fights for you {stay}. It acts by itself after your turn.");
        PlanRisen(unit);
        RefreshPlayerUnitBar();
        return unit;
    }

    /// <summary>From StartPlayerTurn: every risen enemy shows what it will do.</summary>
    private void PlanRisenIntents()
    {
        foreach (var unit in RisenUnits().ToList())
            PlanRisen(unit);
    }

    /// <summary>From SettleFallen: a risen enemy whose mark just died picks another.</summary>
    private void ReplanRisenWithoutMark()
    {
        foreach (var unit in RisenUnits().ToList())
            if (LostItsMark(unit))
                PlanRisen(unit);
    }

    private bool LostItsMark(Unit unit) => unit.CurrentIntent == null
        || (unit.CurrentIntent.Kind != IntentKind.Release && unit.CurrentIntent.TargetUnit != null
            && !IsValidActor(unit.CurrentIntent.TargetUnit));

    private void PlanRisen(Unit unit)
    {
        if (!IsValidActor(unit))
            return;
        AimRisenRelease(unit);
        unit.CurrentIntent = PlanIntent(unit);
        if (unit.CurrentIntent != null)
            unit.CurrentIntent.Revealed = true;
        UpdateIntentDisplay(unit);
    }

    /// <summary>A charged spell is locked to a tile so that the player can step off it. The
    /// enemies are not warned, so a risen caster aims again as the spell is about to land.</summary>
    private void AimRisenRelease(Unit unit)
    {
        if (!unit.ChannelTile.HasValue || !unit.HasStatus("wizard_charging"))
            return;
        var mark = enemyUnits.Where(e => IsValidActor(e) && !e.HasStatus("untargetable") && BlastCanReach(unit, e.CurrentTile.Axial))
            .OrderBy(e => grid.Distance(unit.CurrentTile.Axial, e.CurrentTile.Axial)).FirstOrDefault();
        if (mark != null)
            unit.ChannelTile = mark.CurrentTile.Axial;
    }

    /// <summary>After the player's units and constructs: each risen enemy carries out its plan.
    /// One that was raised for a number of turns loses one, and leaves when none is left.</summary>
    private async Task RunRisenPhase()
    {
        var risen = RisenUnits().OrderByDescending(ReadinessOf).ToList();
        if (risen.Count == 0)
            return;
        ClearWardGuards(risen);

        foreach (var unit in risen)
        {
            if (!IsValidActor(unit))
                continue;
            if (!unit.CanAct())
            {
                combatUI?.AppendActionLog($"{unit.DisplayName} cannot act this turn.");
                unit.CurrentIntent = null;
                unit.ClearIntentDisplay();
            }
            else
            {
                CombatCamera?.FocusOn(unit);
                if (LostItsMark(unit) || unit.CurrentIntent.Kind == IntentKind.Release)
                    PlanRisen(unit);
                if (unit.CurrentIntent != null)
                    await ExecuteIntent(unit);
                await DrainTriggerStackAsync();
                if (IsInstanceValid(unit))
                    CloseOutIntentBeat(unit);
            }

            if (IsValidActor(unit) && unit.RisenTurns > 0 && --unit.RisenTurns == 0)
            {
                combatUI?.AppendActionLog($"{unit.DisplayName}'s time is up. It leaves.");
                NecroEffectUtil.Dismiss(State, unit);
            }
            if (CheckCombatEnd())
                return;
        }
        PruneDeadUnits();
    }
}
