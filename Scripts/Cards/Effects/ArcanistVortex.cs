using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// ArcanistVortex.cs
//
// Purpose:        Mana Vortex: a zone drawn on the ground. While it lasts, a
//                 spell an enemy starts inside it lands later, and your side's
//                 spells cast from inside it hit harder (and can give Charge).
//                 It can also hurt every enemy standing in it each turn.
// Layer:          Effects
// Collaborators:  PersistentEffect (turns, cast hooks), CombatManager
//                 (OnCastingCircleChanged draws the tiles, ExecuteChannelStart
//                 reads TaxOn)
// See:            docs/class_identity_arcanist_v1.md §3B
// ============================================================

/// <summary>JSON: { "type": "mana_vortex", "radius": n, "turns": n, "permanent": bool,
/// "enemy_delay": n, "ally_damage": n, "charge_per_spell": n, "enemy_damage_per_turn": n }</summary>
public sealed class ManaVortexEffect : EffectBase
{
    public int Radius = 1, Turns = 2, EnemyDelay, AllyDamage, ChargePerSpell, EnemyDamagePerTurn;
    public bool Permanent;

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (CombatSim.Active || s?.Grid == null || targets?.Items == null || targets.Items.Count == 0)
            return;
        var tile = InterfaceHelpers.ResolveTile(s, targets.Items[0]);
        var owner = FindCasterUnit(s, caster);
        if (tile == null || owner == null)
            return;
        var zone = new ManaVortex
        {
            Owner = caster, OwnerUnit = owner, Team = owner.TeamId,
            Tiles = s.Grid.Tiles.Keys.Where(a => s.Grid.Distance(a, tile.Axial) <= Radius).ToHashSet(),
            EnemyDelay = EnemyDelay, AllyDamage = AllyDamage, ChargePerSpell = ChargePerSpell,
            EnemyDamagePerTurn = EnemyDamagePerTurn,
            TurnsRemaining = Permanent ? int.MaxValue : Math.Max(1, Turns),
        };
        (s.ActiveEffects ??= new List<PersistentEffect>()).Add(zone);
        foreach (var a in zone.Tiles)
            s.OnCastingCircleChanged?.Invoke(a, true);
        s.Log($"[Mana Vortex] opens at {tile.Axial}, radius {Radius}.");
    }
}

/// <summary>One open Mana Vortex.</summary>
public sealed class ManaVortex : PersistentEffect
{
    public Unit OwnerUnit;
    public int Team, EnemyDelay, AllyDamage, ChargePerSpell, EnemyDamagePerTurn;
    public HashSet<Vector2I> Tiles = new();

    private Unit _armedCaster;

    private bool Holds(Unit u) => u?.CurrentTile != null && Tiles.Contains(u.CurrentTile.Axial);

    /// <summary>Extra turns before a spell this enemy starts now will land.</summary>
    public static int TaxOn(GameState s, Unit enemy) =>
        s?.ActiveEffects?.OfType<ManaVortex>()
            .Where(v => !v.IsExpired && v.Team != enemy.TeamId && v.Holds(enemy))
            .Select(v => v.EnemyDelay).DefaultIfEmpty(0).Max() ?? 0;

    public override void Tick(GameState s)
    {
        if (TurnsRemaining != int.MaxValue)
            TurnsRemaining--;
        if (EnemyDamagePerTurn <= 0 || IsExpired)
            return;
        foreach (var u in s.UnitsInPlay.ToList())
            if (u != null && GodotObject.IsInstanceValid(u) && u.Stats.IsAlive && u.TeamId != Team && Holds(u))
                u.ApplyDamage(EnemyDamagePerTurn, GodotObject.IsInstanceValid(OwnerUnit) ? OwnerUnit : null, Delivery.Arc);
    }

    public override void OnSpellCast(GameState s, Unit casterUnit, TargetSet targets)
    {
        if (casterUnit == null || casterUnit.TeamId != Team || !Holds(casterUnit))
            return;
        casterUnit.BonusSpellDamage += AllyDamage;
        _armedCaster = casterUnit;
        if (ChargePerSpell > 0 && GodotObject.IsInstanceValid(OwnerUnit) && OwnerUnit.Attunement is ArcaneAttunement arc)
            arc.Add(ChargePerSpell);
    }

    public override void OnSpellResolved(GameState s, Unit casterUnit, TargetSet targets)
    {
        if (_armedCaster == null || casterUnit != _armedCaster)
            return;
        casterUnit.BonusSpellDamage -= AllyDamage;
        _armedCaster = null;
    }

    public override void OnExpired(GameState s)
    {
        var stillOpen = s.ActiveEffects?.OfType<ManaVortex>().Where(v => v != this && !v.IsExpired).ToList() ?? new();
        foreach (var a in Tiles)
            if (ArcaneStructures.CircleAt(a) == null && !stillOpen.Any(v => v.Tiles.Contains(a)))
                s.OnCastingCircleChanged?.Invoke(a, false);
    }
}
