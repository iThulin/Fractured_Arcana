using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// DruidPackEffects.cs
//
// Purpose:        The Druid's Pack (class_identity_druid_v1 §3B): the
//                 hunted mark, wildlife called out of growth, free
//                 strikes and moves, the Alpha, and a Boar that charges
//                 where a card points.
// Layer:          Effects
// Collaborators:  Unit.Druid.cs (the state these set),
//                 CombatManager.Druid.cs (strikes, shared traits,
//                 requirements), GrowthManager.cs (summons),
//                 CardScriptRegistry.Druid.cs (registration)
// See:            docs/class_identity_druid_v1.md
// ============================================================

/// <summary>Who is on the Druid's side, and what a beast of theirs can reach.</summary>
public static class DruidPack
{
	/// <summary>The caster, their allies and their wildlife. Not spirits, constructs or structures.</summary>
	public static List<Unit> Side(GameState s, Unit caster)
		=> caster == null ? new List<Unit>() : NecroEffectUtil.Allies(s, caster);

	public static List<Unit> Beasts(GameState s, Unit caster) => Side(s, caster).Where(u => u.IsWildlife).ToList();

	/// <summary>The caster's Boars that can run at this enemy now, nearest first: nothing holds the
	/// Boar, the straight line is open, and it is no longer than one move.</summary>
	public static List<Unit> ChargingBoars(GameState s, Unit caster, Unit prey)
	{
		if (caster == null || prey?.CurrentTile == null || prey.TeamId == caster.TeamId || !prey.Stats.IsAlive)
			return new List<Unit>();
		return Beasts(s, caster)
			.Where(u => u.WildlifeKind == "boar" && u.CanMoveByCard && RunUp(s, u, prey) != null)
			.OrderBy(u => s.Grid.Distance(u.CurrentTile.Axial, prey.CurrentTile.Axial)).ToList();
	}

	/// <summary>The tiles between a charging beast and its prey, or null when something is in the
	/// way or the run is too long.</summary>
	public static List<TileData> RunUp(GameState s, Unit beast, Unit prey)
	{
		Vector2I from = beast.CurrentTile.Axial, step = prey.CurrentTile.Axial - from;
		int distance = s.Grid.Distance(from, prey.CurrentTile.Axial);
		var run = new List<TileData>();
		Vector2I last = from;
		for (int k = 1; k < distance; k++)
		{
			Vector2I at = HexCoord.Round(from.X + (float)step.X * k / distance, from.Y + (float)step.Y * k / distance);
			TileData tile = s.Grid.GetTile(at);
			if (tile == null || s.Grid.Distance(last, at) != 1 || !tile.CanEnter(beast) || !s.Grid.StepAllowed(last, at))
				return null;
			run.Add(tile);
			last = at;
		}
		return s.Grid.StepAllowed(last, prey.CurrentTile.Axial) && run.Count <= beast.EffectiveMovement(beast.MoveRange) ? run : null;
	}
}

/// <summary>Marks the target, and enemies within <see cref="Radius"/> of it, as Hunted: wildlife
/// deals <see cref="Bonus"/> more damage to them, and a beast that kills one heals.
/// JSON: { "type": "hunt", "duration": 2, "bonus": 3, "heal": 4, "radius": 0 }</summary>
public sealed class HuntEffect : EffectBase
{
	public int Duration = 2, Bonus = 3, Heal = 4, Radius;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		if (casterUnit == null || CombatSim.Active || !GrowthEffectUtil.TryGetCenter(casterUnit, targets, out Vector2I center))
			return;
		foreach (Unit prey in NecroEffectUtil.LivingEnemies(s, casterUnit))
		{
			if (s.Grid.Distance(center, prey.CurrentTile.Axial) > Radius)
				continue;
			bool already = prey.HasStatus("hunted");
			prey.ApplyStatus("hunted", Duration);
			prey.HuntedBonus = already ? Math.Max(prey.HuntedBonus, Bonus) : Bonus;
			prey.HuntedHeal = already ? Math.Max(prey.HuntedHeal, Heal) : Heal;
			s.Log($"[Hunt] {prey.Name} is hunted for {Duration} turn(s): +{Bonus} from wildlife.");
		}
	}
}

/// <summary>Wildlife comes out of the caster's nearest growth of at least <see cref="MinStage"/>
/// within <see cref="Radius"/>. "auto" takes the beast that ground calls for.
/// JSON: { "type": "summon_from_growth", "unit": "Wolf", "radius": 3, "min_stage": 1, "count": 1, "armor": 0 }</summary>
public sealed class SummonFromGrowthEffect : EffectBase
{
	public string Unit = "auto";
	public int Radius = 3, MinStage = 1, Count = 1, Armor;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		if (casterUnit?.CurrentTile == null || s.Growth == null)
			return;
		Vector2I from = casterUnit.CurrentTile.Axial;
		TileData den = GrowthEffectUtil.TilesInRadius(s, from, Radius)
			.Where(t => t.GrowthStage >= MinStage && GrowthManager.IsOwnLiving(t, casterUnit))
			.OrderBy(t => s.Grid.Distance(from, t.Axial)).ThenBy(t => t.Axial.X).ThenBy(t => t.Axial.Y).FirstOrDefault();
		if (den == null)
		{
			s.Log("[SummonFromGrowth] No growth close enough.");
			return;
		}
		var before = DruidPack.Beasts(s, casterUnit);
		for (int i = 0; i < Count; i++)
			s.Growth.SummonWildlifeAt(den, Unit);
		if (Armor <= 0)
			return;
		foreach (Unit beast in DruidPack.Beasts(s, casterUnit).Except(before))
		{
			beast.Stats.Armor += Armor;
			beast.RefreshHealthBar();
		}
	}
}

/// <summary>Each of the caster's wildlife may make <see cref="Strikes"/> strikes and one move of up
/// to <see cref="Move"/> tiles this turn without paying AP.
/// JSON: { "type": "pack_tactics", "move": 2, "strikes": 1 }</summary>
public sealed class PackTacticsEffect : EffectBase
{
	public int Move = 2, Strikes = 1;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		foreach (Unit beast in DruidPack.Beasts(s, FindCasterUnit(s, caster)))
		{
			beast.FreeStrikes = Math.Max(beast.FreeStrikes, Strikes);
			beast.FreeMoveTiles = Math.Max(beast.FreeMoveTiles, Move);
			beast.RefreshHealthBar();
			s.Log($"[PackTactics] {beast.Name} may move {Move} and strike {Strikes} time(s) for free.");
		}
	}
}

/// <summary>The caster's wildlife within <see cref="Radius"/> gains armor and heals.
/// JSON: { "type": "tend_wildlife", "armor": 3, "heal": 0, "radius": 2 }</summary>
public sealed class TendWildlifeEffect : EffectBase
{
	public int Armor, Heal, Radius = 2;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		if (casterUnit?.CurrentTile == null)
			return;
		GrowthEffectUtil.Tend(s, caster, DruidPack.Beasts(s, casterUnit)
			.Where(u => s.Grid.Distance(u.CurrentTile.Axial, casterUnit.CurrentTile.Axial) <= Radius), Heal, Armor);
	}
}

/// <summary>The target beast is the Alpha for the rest of the fight: the caster's other wildlife
/// within <see cref="Radius"/> of it has its trait. A side has one Alpha.
/// JSON: { "type": "make_alpha", "radius": 2, "armor": 0 }</summary>
public sealed class MakeAlphaEffect : EffectBase
{
	public int Radius = 2, Armor;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit alpha = targets?.Items.Select(o => ResolveTargetUnit(s, o)).FirstOrDefault(u => u != null);
		if (alpha == null || !alpha.IsWildlife)
			return;
		foreach (Unit old in DruidPack.Beasts(s, alpha).Where(u => u != alpha && u.AlphaRadius > 0))
		{
			old.AlphaRadius = 0;
			old.RemoveStatus("alpha");
		}
		alpha.AlphaRadius = Math.Max(alpha.AlphaRadius, Radius);
		alpha.ApplyStatus("alpha", 999);
		alpha.Stats.Armor += Armor;
		alpha.RefreshHealthBar();
		s.Log($"[Alpha] {alpha.Name} leads the pack within {alpha.AlphaRadius}.");
	}
}

/// <summary>The caster's nearest Boar with an open line runs at the target and strikes it for its
/// own damage plus <see cref="Bonus"/>. The card pays, so the Boar keeps its AP, and the run does
/// not count as movement for its Charge trait.
/// JSON: { "type": "boar_charge", "bonus": 4, "slow": 0, "all": false }</summary>
public sealed class BoarChargeEffect : EffectBase
{
	public int Bonus = 4, Slow;
	public bool All;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		Unit prey = targets?.Items.Select(o => ResolveTargetUnit(s, o)).FirstOrDefault(u => u != null);
		int charged = 0;
		foreach (Unit boar in DruidPack.ChargingBoars(s, casterUnit, prey))
		{
			// An earlier Boar may have closed the line, or finished the job.
			if (!prey.Stats.IsAlive || prey.CurrentTile == null)
				break;
			var run = DruidPack.RunUp(s, boar, prey);
			if (run == null)
				continue;
			var walk = new MoveContext(s.Grid);
			foreach (TileData tile in run)
			{
				boar.PlaceOnTile(tile, MovementKind.Walked, walk);
				if (boar.CurrentTile != tile || walk.HaltForced || !boar.Stats.IsAlive || boar.IsDeathQueued)
					break;
			}
			if (!boar.Stats.IsAlive || boar.CurrentTile == null || prey.CurrentTile == null
				|| s.Grid.Distance(boar.CurrentTile.Axial, prey.CurrentTile.Axial) > 1)
			{
				s.Log($"[BoarCharge] {boar.Name} never got there.");
				continue;
			}
			s.WeaponStrike?.Invoke(boar, prey, boar.AttackDamage + Bonus);
			charged++;
			if (!All)
				break;
		}
		if (charged > 0 && Slow > 0 && prey.Stats.IsAlive)
			prey.ApplyStatus("slowed", Slow);
		s.Log($"[BoarCharge] {charged} Boar(s) charged.");
	}
}
