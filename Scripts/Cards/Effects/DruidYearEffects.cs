using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// DruidYearEffects.cs
//
// Purpose:        The Druid's Grove-Tender and Turning Year cards
//                 (class_identity_druid_v1 §3A, §3D): growth ticks on
//                 demand, healing by the ground, Old Growth that falls
//                 as Deadwood, a Riot by card, Imbolc's hold and the
//                 river that spreads where it is told.
// Layer:          Effects
// Collaborators:  GrowthManager.cs (every tile change, and it asks
//                 ImbolcEffect and RiverEffect how growth behaves),
//                 WildingAttunement.cs, PersistentEffect.cs,
//                 CombatManager.Druid.cs (steering),
//                 CardScriptRegistry.Druid.cs (registration)
// See:            docs/class_identity_druid_v1.md
// ============================================================

/// <summary>The caster's growth ticks now, as it would at the end of the enemy turn.
/// JSON: { "type": "growth_tick", "count": 1 }</summary>
public sealed class GrowthTickEffect : EffectBase
{
	public int Count = 1;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		if (casterUnit == null)
			return;
		for (int i = 0; i < Count; i++)
			s.Growth?.TickNow(casterUnit);
		s.Log($"[GrowthTick] {casterUnit.Name}'s growth ticks {Count} time(s).");
	}
}

/// <summary>Heals the caster for each of their living tiles next to them.
/// JSON: { "type": "heal_per_growth", "amount": 2, "max": 6 }</summary>
public sealed class HealPerGrowthEffect : EffectBase
{
	public int Amount = 2, Max = 6;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		if (casterUnit?.CurrentTile == null)
			return;
		Vector2I at = casterUnit.CurrentTile.Axial;
		int tiles = GrowthEffectUtil.TilesInRadius(s, at, 1).Count(t => t.Axial != at && GrowthManager.IsOwnLiving(t, casterUnit));
		if (tiles > 0)
			new HealEffect(Math.Min(Max, Amount * tiles)).Resolve(s, caster, targets, snap);
	}
}

/// <summary>Heals the target ally for each growth stage under it.
/// JSON: { "type": "heal_per_stage", "amount": 3 }</summary>
public sealed class HealPerStageEffect : EffectBase
{
	public int Amount = 3;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit ally = targets?.Items.Select(o => ResolveTargetUnit(s, o)).FirstOrDefault(u => u != null);
		int stage = ally?.CurrentTile?.GrowthStage ?? 0;
		if (stage > 0)
			GrowthEffectUtil.Tend(s, caster, new[] { ally }, Amount * stage, 0);
	}
}

/// <summary>Advances the growth under the caster, their allies and their wildlife, and with a
/// radius the growth around them too. Each tile advances once. Whoever stood on a tile that
/// advanced may heal.
/// JSON: { "type": "advance_under_allies", "radius": 0, "heal": 0 }</summary>
public sealed class AdvanceUnderAlliesEffect : EffectBase
{
	public int Radius, Heal;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var side = DruidPack.Side(s, FindCasterUnit(s, caster));
		var grown = new HashSet<TileData>();
		foreach (TileData tile in side.SelectMany(u => GrowthEffectUtil.TilesInRadius(s, u.CurrentTile.Axial, Radius)).Distinct().ToList())
		{
			int before = tile.GrowthStage;
			if (before <= 0)
				continue;
			s.Growth?.AdvanceTile(tile);
			if (tile.GrowthStage > before)
				grown.Add(tile);
		}
		if (Heal > 0)
			GrowthEffectUtil.Tend(s, caster, side.Where(u => grown.Contains(u.CurrentTile)), Heal, 0);
		s.Log($"[AdvanceUnderAllies] {grown.Count} tile(s) advanced.");
	}
}

/// <summary>Every Old Growth within <see cref="Radius"/> of the target falls as Deadwood. Enemies on
/// it, or within <see cref="Reach"/> of it, are Poisoned and may be Slowed.
/// JSON: { "type": "fell_growth", "radius": 2, "poison": 2, "reach": 0, "slow": 0 }</summary>
public sealed class FellGrowthEffect : EffectBase
{
	public int Radius = 2, Poison = 2, Reach, Slow;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		if (s.Growth == null || !GrowthEffectUtil.TryGetCenter(casterUnit, targets, out Vector2I center))
			return;
		var falling = GrowthEffectUtil.TilesInRadius(s, center, Radius).Where(t => t.GrowthStage >= GrowthManager.StageOldGrowth).ToList();
		foreach (TileData tile in falling)
			s.Growth.FallAsDeadwood(tile);
		GrowthEffectUtil.Crush(s, casterUnit, falling, Poison, Reach, Slow);
		s.Log($"[FellGrowth] {falling.Count} Old Growth fell.");
	}
}

/// <summary>A Riot by card. With "old_growth_falls", ground that is already Old Growth falls as
/// Deadwood instead, and enemies on it may be Poisoned. As after any Riot, Wilding is 0.
/// JSON: { "type": "riot", "old_growth_falls": true, "poison": 0 }</summary>
public sealed class RiotEffect : EffectBase
{
	public bool OldGrowthFalls;
	public int Poison;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		if (casterUnit == null || s.Growth == null)
			return;
		var standing = s.Grid.Tiles.Values.Where(t => t.GrowthStage >= GrowthManager.StageOldGrowth).ToList();
		s.Growth.ApplyRiot(casterUnit, OldGrowthFalls);
		(casterUnit.Attunement as WildingAttunement)?.Spend();
		GrowthEffectUtil.Crush(s, casterUnit, standing.Where(t => t.IsDeadwood), Poison, 0, 0);
	}
}

/// <summary>Harvests all Deadwood on the board: carcass ground, and cards, healing and mana per tile.
/// JSON: { "type": "harvest_deadwood", "draw_per": 1, "draw_cap": 3, "heal_per": 0, "mana_per": 0, "mana_cap": 99 }</summary>
public sealed class HarvestDeadwoodEffect : EffectBase
{
	public int DrawPer = 1, DrawCap = 3, HealPer, ManaPer, ManaCap = 99;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s.Growth == null)
			return;
		int taken = s.Grid.Tiles.Values.Where(t => t.IsDeadwood).ToList().Count(t => s.Growth.Harvest(t) > 0);
		s.Log($"[HarvestDeadwood] {taken} tile(s).");
		if (taken == 0)
			return;
		if (HealPer > 0)
			new HealEffect(HealPer * taken).Resolve(s, caster, targets, snap);
		if (DrawPer > 0)
			new DrawCardsEffect(Math.Min(DrawCap, DrawPer * taken)).Resolve(s, caster, targets, snap);
		if (ManaPer > 0)
			new ManaGainEffect(Math.Min(ManaCap, ManaPer * taken)).Resolve(s, caster, targets, snap);
	}
}

/// <summary>Seeds growth on every carcass tile of the board that nothing grows on.
/// JSON: { "type": "seed_carcasses", "stage": 1 }</summary>
public sealed class SeedCarcassesEffect : EffectBase
{
	public int Stage = 1;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		int seeded = 0;
		foreach (TileData tile in s.Grid.Tiles.Values.Where(t => t.CarcassTicks > 0).ToList())
		{
			int before = tile.GrowthStage;
			s.Growth?.Seed(tile, Stage, casterUnit);
			if (tile.GrowthStage > before)
				seeded++;
		}
		s.Log($"[SeedCarcasses] {seeded} tile(s) seeded.");
	}
}

/// <summary>Enemies within <see cref="Radius"/> of the caster that stand on the caster's own growth
/// are dragged closer by the roots, then Rooted where they stop.
/// JSON: { "type": "root_drag", "radius": 3, "tiles": 2, "duration": 1 }</summary>
public sealed class RootDragEffect : EffectBase
{
	public int Radius = 3, Tiles = 1, Duration = 1;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		if (casterUnit?.CurrentTile == null || s.Growth == null)
			return;
		var caught = NecroEffectUtil.LivingEnemies(s, casterUnit)
			.Where(u => GrowthManager.IsOwnLiving(u.CurrentTile, casterUnit)
				&& s.Grid.Distance(u.CurrentTile.Axial, casterUnit.CurrentTile.Axial) <= Radius)
			.OrderBy(u => s.Grid.Distance(u.CurrentTile.Axial, casterUnit.CurrentTile.Axial)).ToList();
		foreach (Unit unit in caught)
		{
			PullEffect.Toward(s.Grid, unit, casterUnit.CurrentTile.Axial, Tiles);
			if (unit.Stats.IsAlive && !unit.IsDeathQueued)
				s.Growth.RootUnit(unit, Duration);
		}
		s.Log($"[RootDrag] {caught.Count} enemy(ies) dragged.");
	}
}

/// <summary>Starts <see cref="ImbolcEffect"/> for the caster. Casting it again starts the count over.
/// JSON: { "type": "imbolc", "turns": 3, "max": 4, "heal": 0, "draw": 0 }</summary>
public sealed class StartImbolcEffect : EffectBase
{
	public int Turns = 3, Max = 4, Heal, Draw;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		if (casterUnit == null)
			return;
		s.ActiveEffects.RemoveAll(e => e is ImbolcEffect old && old.Caster == casterUnit);
		s.ActiveEffects.Add(new ImbolcEffect
		{
			Owner = caster, Caster = casterUnit, TurnsRemaining = Turns, Max = Max, Heal = Heal, Draw = Draw,
		});
		s.Growth?.Refresh();
	}
}

/// <summary>Imbolc: while it runs the caster's side's growth neither spreads nor recedes and its
/// Wilding does not fall (GrowthManager.IsHeld asks). It still matures. When it ends, the caster
/// gains Wilding for their living tiles.</summary>
public sealed class ImbolcEffect : PersistentEffect
{
	public Unit Caster;
	public int Max = 4, Heal, Draw;

	public override void Tick(GameState s)
	{
		TurnsRemaining--;
		if (!GodotObject.IsInstanceValid(Caster) || !Caster.Stats.IsAlive)
			return;
		if (Heal > 0)
		{
			Caster.Stats.Health = Math.Min(Caster.Stats.MaxHealth, Caster.Stats.Health + Heal * NecroEffectUtil.HealingFactor(s, Caster.TeamId));
			Caster.RefreshHealthBar();
		}
		if (Draw > 0 && Caster.DeckData != null)
		{
			Caster.DeckData.Draw(Draw);
			s.OnDrawCards?.Invoke(Caster);
		}
	}

	public override void OnExpired(GameState s)
	{
		if (!GodotObject.IsInstanceValid(Caster) || !Caster.Stats.IsAlive || Caster.Attunement is not WildingAttunement wilding)
			return;
		wilding.GainCharges(Math.Min(Max, s.Grid.Tiles.Values.Count(t => GrowthManager.IsOwnLiving(t, Caster))));
		s.Growth?.Refresh();
	}
}

/// <summary>Starts <see cref="RiverEffect"/> for the caster, or lets a running one steer more.
/// JSON: { "type": "river", "steers": 1 }</summary>
public sealed class StartRiverEffect : EffectBase
{
	public int Steers = 1;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		Unit casterUnit = FindCasterUnit(s, caster);
		if (casterUnit == null)
			return;
		var river = s.ActiveEffects.OfType<RiverEffect>().FirstOrDefault(r => r.Caster == casterUnit);
		if (river == null)
			s.ActiveEffects.Add(river = new RiverEffect { Owner = caster, Caster = casterUnit, TurnsRemaining = 1 });
		river.Steers = Math.Max(river.Steers, Steers);
		s.Growth?.Refresh();
	}
}

/// <summary>The River Goes Where It Wants: for the rest of the fight every stage of the caster's
/// growth spreads each tick, and the caster picks where <see cref="Steers"/> of the spreads go
/// (CombatManager.Druid.cs sets <see cref="Steered"/>, the tick uses it up).</summary>
public sealed class RiverEffect : PersistentEffect
{
	public Unit Caster;
	public int Steers = 1;
	public List<Vector2I> Steered = new();

	/// <summary>It lasts for the fight, so no turn is counted.</summary>
	public override void Tick(GameState s) { }
}
