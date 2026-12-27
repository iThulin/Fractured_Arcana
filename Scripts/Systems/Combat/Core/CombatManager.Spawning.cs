using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// CombatManager.Spawning.cs  (partial of CombatManager)
//
// Purpose:        The one way a unit enters the board. FieldUnit makes the
//                 body, gives it its numbers, wires its events and stands
//                 it on its tile; ApplyDefinition gives it what its
//                 UnitRegistry entry says. The party, the first roster,
//                 reinforcements, summons, troop lines and map objects all
//                 come through here, so none can miss an event.
//                 Putting a saved fight back is separate: it restores a
//                 unit's fields whole (CombatManager.Moment.cs).
// Layer:          System (combat)
// Collaborators:  CombatManager.cs (party, roster, reinforcements,
//                 summons), CombatManager.Troops.cs,
//                 CombatManager.MapObjects.cs
// ============================================================

public partial class CombatManager
{
    /// <summary>A unit's numbers as it enters the board.</summary>
    private struct StartingStats
    {
        public int MaxHealth, Health, Speed, Armor, Shield, MaxMana, Mana;
    }

    /// <summary>Makes a unit and stands it on its tile. <paramref name="mark"/> sets what the
    /// unit must already be when it is placed, since placing it can set off the tile. The
    /// caller names it, configures it and adds it to its side's list.</summary>
    private Unit FieldUnit(PackedScene scene, TileData tile, int teamId, bool playerControlled,
                           StartingStats stats, Action<Unit> mark = null)
    {
        var unit = scene.Instantiate<Unit>();

        // _Ready runs inside AddChild and reads these.
        unit.IsPlayerControlled = playerControlled;
        unit.TeamId = teamId;
        unit.StartMaxHealth = stats.MaxHealth;
        unit.StartHealth = stats.Health;
        unit.StartBaseSpeed = stats.Speed;
        unit.StartMaxMana = stats.MaxMana;
        unit.StartMana = stats.Mana;
        unit.StartArmor = stats.Armor;
        unit.StartShield = stats.Shield;
        mark?.Invoke(unit);
        AddChild(unit);

        unit.OnDied += HandleUnitDeath;
        if (!unit.IsMapObject)   // an object only breaks: nothing answers a blow on it or a push
        {
            unit.OnStruck += HandleUnitStruck;       // U3b
            unit.OnAttacked += HandleUnitAttacked;   // Edge: Defensive / Guardian
            unit.OnMoved += HandleUnitMoved;         // U3e: binding_geas
        }
        unit.PlaceOnTile(tile);
        return unit;
    }

    /// <summary>Gives a named unit its definition: behaviour, abilities, role and look. The
    /// numbers an encounter may scale are passed in. Ends with the unit's spawn triggers, so a
    /// caller sets everything else first.</summary>
    private void ApplyDefinition(Unit unit, UnitDefinition def, int speed, int attackRange, int attackDamage,
                                 float damageScale, Color bodyColor, int? readiness, bool risen = false)
    {
        unit.DisplayName = unit.Name;
        unit.DefinitionId = def.Id;
        unit.Readiness = readiness;
        unit.MinimumRange = def.MinimumRange;
        unit.AreaRadius = def.AreaRadius;
        unit.BehaviorKey = def.BehaviorKey;
        unit.BehaviorTags = new List<string>(def.BehaviorTags);
        unit.ImbueOnHit = MapRecipe.ParseElement(def.ImbueOnHit);
        unit.IntentCycle = new List<string>(def.IntentCycle);
        unit.CycleLoops = def.CycleLoops;
        SetEnemyAbilities(unit, def);
        if (risen)
        {
            // The Tally keeps its attack and intent pattern. Its abilities stay buried.
            unit.IsRisen = true;
            unit.Abilities = new List<UnitAbilityDef>();
        }
        unit.Role = def.Role;
        unit.MaxPoise = unit.Poise = def.ResolvedPoise;   // spec §2a (R5)
        unit.FactionId = def.FactionId;
        unit.AttackRange = attackRange;
        unit.AttackDamage = attackDamage;
        unit.FieldDamageScale = damageScale;
        // Tier-2 AP economy (2026-07-27): AP = movement budget (BaseSpeed move
        // actions) PLUS the cost of one attack, so a unit that advances at full
        // speed can still afford to strike. Sizing it as BaseSpeed alone would
        // disarm every AP-1 caster and every AP-0 turret the moment attacks
        // started costing AP (ranged costs 2), or 22% of authored pool slots.
        unit.MaxActionPoints = speed + MartialAPCosts.AttackCost(attackRange);
        unit.CurrentActionPoints = unit.MaxActionPoints;
        unit.SetBodyColor(bodyColor);
        unit.RefreshNameLabel();
        unit.RecacheSelfAuras();        // U3c: chitin/veil are read inline, not queued
        FireEnemySpawnTriggers(unit);   // U3b: after the def is fully applied
    }
}
