using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// DruidWarbandEffects.cs
//
// Purpose:        The Druid's Woad Warband (class_identity_druid_v1
//                 §3C): painting with Woad, the Druid's own strike and
//                 the battle-fury.
// Layer:          Effects
// Collaborators:  Unit.Druid.cs (WoadBonus, the fury's strike),
//                 CombatManager.Druid.cs (GameState.WeaponStrike),
//                 GrowthManager.cs (harvest), EdgeRules.cs,
//                 CardScriptRegistry.Druid.cs (registration)
// See:            docs/class_identity_druid_v1.md
// ============================================================

/// <summary>Paints with Woad for <see cref="Duration"/> turns: the target, or with a radius the
/// caster, their allies and their wildlife that close to the caster. Painted martials gain
/// <see cref="Edge"/>.
/// JSON: { "type": "paint_woad", "duration": 3, "radius": 0, "edge": 0, "armor": 0, "self": false }</summary>
public sealed class PaintWoadEffect : EffectBase
{
	public int Duration = 3, Radius, Edge, Armor;
	public bool Self;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		if (casterUnit?.CurrentTile == null || CombatSim.Active)
			return;
		var side = DruidPack.Side(s, casterUnit);
		IEnumerable<Unit> painted = Self ? new[] { casterUnit }
			: Radius > 0 ? side.Where(u => s.Grid.Distance(u.CurrentTile.Axial, casterUnit.CurrentTile.Axial) <= Radius)
			: (targets?.Items ?? new List<object>()).Select(o => ResolveTargetUnit(s, o)).Where(side.Contains);

		int count = 0;
		foreach (Unit unit in painted.ToList())
		{
			unit.ApplyStatus("woad", Duration);
			EdgeRules.TryGain(unit, Edge, "Woad");
			unit.Stats.Armor += Armor;
			unit.RefreshHealthBar();
			count++;
		}
		if (count > 0)
			RegisterManager.Fire("druid.first_woad");
		s.Log($"[Woad] {count} painted for {Duration} turn(s).");
	}
}

/// <summary>Painted allies on their own living ground heal and gain armor.
/// JSON: { "type": "tend_painted", "heal": 3, "armor": 0 }</summary>
public sealed class TendPaintedEffect : EffectBase
{
	public int Heal = 3, Armor;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
		=> GrowthEffectUtil.Tend(s, caster, DruidPack.Side(s, FindCasterUnit(s, caster)).Where(u => u.WoadBonus > 0), Heal, Armor);
}

/// <summary>The Druid strikes the target with the weapon the card names, through the same path a
/// martial's strike takes, then harvests the living ground under it and heals per stage.
/// JSON: { "type": "druid_strike", "damage": 6, "heal_per_stage": 2 }</summary>
public sealed class DruidStrikeEffect : EffectBase
{
	public int Damage = 6, HealPerStage = 2;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		Unit prey = targets?.Items.Select(o => ResolveTargetUnit(s, o)).FirstOrDefault(u => u != null);
		if (casterUnit == null || prey?.CurrentTile == null)
			return;
		TileData ground = prey.CurrentTile;   // a lethal hit clears it
		s.WeaponStrike?.Invoke(casterUnit, prey, Damage);
		if (CombatSim.Active)
			return;
		int stages = s.Growth?.Harvest(ground) ?? 0;
		if (stages > 0 && HealPerStage > 0)
			new HealEffect(HealPerStage * stages).Resolve(s, caster, targets, snap);
		s.Log($"[DruidStrike] {casterUnit.Name} strikes {prey.Name} and harvests {stages} stage(s).");
	}
}

/// <summary>The battle-fury: for <see cref="Turns"/> turns the caster has a melee strike for 1 AP,
/// and roots an enemy it strikes on living ground.
/// JSON: { "type": "battle_fury", "turns": 2, "damage": 7, "root": 1 }</summary>
public sealed class BattleFuryEffect : EffectBase
{
	public int Turns = 2, Damage = 7, Root = 1;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit unit = FindCasterUnit(s, caster);
		if (unit == null || CombatSim.Active)
			return;
		bool already = unit.HasStatus("riastrad");
		unit.ApplyStatus("riastrad", Turns);
		unit.FuryStrike = already ? Math.Max(unit.FuryStrike, Damage) : Damage;
		unit.FuryRoot = already ? Math.Max(unit.FuryRoot, Root) : Root;
		s.Log($"[BattleFury] {unit.Name} strikes for {unit.FuryStrike} for {Turns} turn(s).");
	}
}
