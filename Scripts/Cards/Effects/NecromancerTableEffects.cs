using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// NecromancerTableEffects.cs
//
// Purpose:        The Necromancer cards of class_identity_necromancer_v1:
//                 the Procession (spirits striking together), the Long
//                 Table (healing by spending the dead) and the Eulogist
//                 (the discard pile), with the reworded halves that
//                 needed new rules: the tether and memorials that stir.
// Layer:          Effects
// Collaborators:  NecromancerEffects.cs (NecroEffectUtil, NecromancyEffect),
//                 NecromancerTallyEffects.cs (raised enemies),
//                 ChoiceEffects.cs (exiling from the discard pile),
//                 CardScriptRegistry.Necromancer.cs (registration)
// See:            docs/class_identity_necromancer_v1.md
// ============================================================

/// <summary>Every memorial within <see cref="Range"/> of the target deals it damage. With
/// <see cref="AllEnemies"/> every enemy is struck by the memorials that close to it.</summary>
public sealed class MemorialsStirEffect : EffectBase
{
	public int Damage = 3, Range = 2;
	public bool AllEnemies;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Memorials == null)
			return;
		var victims = AllEnemies ? NecroEffectUtil.LivingEnemies(s, casterUnit)
			: (targets?.Items ?? new List<object>()).Select(o => ResolveTargetUnit(s, o)).ToList();
		foreach (var victim in victims)
		{
			if (victim?.CurrentTile == null)
				continue;
			int stirred = s.Memorials.GetMemorialsInRange(victim.CurrentTile.Axial, Range).Count;
			for (int i = 0; i < stirred && victim.Stats.IsAlive; i++)
				victim.ApplyDamage(Damage);
			s.Log($"[Stir] {stirred} memorial(s) stir against {victim.Name} for {Damage} each.");
		}
	}
}

/// <summary>The target cannot walk farther from the memorial or spirit now nearest to it.</summary>
public sealed class TetherEffect : EffectBase
{
	public int Duration;
	public TetherEffect(int duration) { Duration = duration; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Grid == null)
			return;
		foreach (var obj in targets?.Items ?? new List<object>())
			Tie(s, casterUnit, ResolveTargetUnit(s, obj), Duration);
	}

	public static void Tie(GameState s, Unit casterUnit, Unit victim, int turns)
	{
		if (victim?.CurrentTile == null || !victim.Stats.IsAlive)
			return;
		var at = victim.CurrentTile.Axial;
		var anchors = NecroEffectUtil.FriendlySpirits(s, casterUnit)
			.Where(u => u.CurrentTile != null).Select(u => u.CurrentTile.Axial).ToList();
		if (NecroEffectUtil.NearestMemorial(s, at) is { } memorial)
			anchors.Add(memorial.Axial);
		if (anchors.Count == 0)
			return;
		victim.TetherAnchor = anchors.OrderBy(a => s.Grid.Distance(at, a)).First();
		victim.ApplyStatus("tethered", turns);
		s.Log($"[Tether] {victim.Name} cannot walk away from {victim.TetherAnchor} for {turns} turn(s).");
	}
}

/// <summary>Consumes the memorial nearest to the target, or to the caster
/// (<see cref="AroundCaster"/>), and heals the caster. Nothing happens when none is close
/// enough. A target this spell killed counts from the tile it fell on.</summary>
public sealed class SpendMemorialToHealEffect : EffectBase
{
	public int Heal, Range = 1;
	/// <summary>Adds this share of the damage the spell just dealt.</summary>
	public float DamageFraction;
	/// <summary>The share when the memorial was Strong. 0 is the same as any other.</summary>
	public float StrongFraction;
	public bool AroundCaster;
	/// <summary>The caster's most damaged spirit heals the same.</summary>
	public bool SpiritToo;
	/// <summary>Grief the card names for the loss. 0 leaves the usual 1.</summary>
	public int Grief;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Memorials == null || CombatSim.Active)
			return;
		var from = AroundCaster ? casterUnit.CurrentTile : NecroEffectUtil.TileOf(targets?.Items.FirstOrDefault());
		var memorial = from == null ? null : NecroEffectUtil.NearestMemorial(s, from.Axial, maxRange: Range);
		if (memorial == null)
			return;

		bool strong = memorial.Memorial.Strength == MemorialStrength.Strong;
		float share = strong && StrongFraction > 0f ? StrongFraction : DamageFraction;
		int amount = Heal + (int)(s.LastDamageDealt * share);
		s.Memorials.ConsumeMemorial(memorial);
		int healed = NecroEffectUtil.HealBySpending(s, casterUnit, amount, casterUnit.TeamId);
		if (SpiritToo)
			new HealMostDamagedSpiritEffect(amount).Resolve(s, caster, targets, snap);
		if (Grief > 0 && casterUnit.Attunement is GriefAttunement grief)
		{
			s.CardPaidGrief = true;
			grief.GainCharges(Grief);
		}
		s.Log($"[SpendMemorial] The memorial at {memorial.Axial} heals {casterUnit.Name} for {healed}.");
	}
}

/// <summary>Pallbearers: the target spirit and the strongest spirit beside it go for the same
/// enemy. If both hit it, it takes <see cref="Bonus"/> more.</summary>
public sealed class PallbearersEffect : EffectBase
{
	public int Tiles = 2, Bonus = 4;

	/// <summary>The spirit that would carry with this one, null when none stands beside it.</summary>
	public static Unit Partner(GameState s, Unit spirit)
	{
		if (spirit?.CurrentTile == null || !spirit.IsSpirit || spirit.AttackDamage <= 0)
			return null;
		return s.Grid.GetNeighbors(spirit.CurrentTile.Axial).Select(n => s.Grid.GetTile(n)?.Occupant)
			.Where(u => u != null && u.IsSpirit && u.Stats.IsAlive && u.AttackDamage > 0
				&& u.SummonerTeamId == spirit.SummonerTeamId)
			.OrderByDescending(u => u.AttackDamage).FirstOrDefault();
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var first = (targets?.Items ?? new List<object>()).Select(o => ResolveTargetUnit(s, o)).FirstOrDefault();
		var second = s?.Grid == null ? null : Partner(s, first);
		if (second == null)
			return;

		var enemy = NecroEffectUtil.NearestEnemy(s, first);
		int hits = 0;
		foreach (var spirit in new[] { first, second })
		{
			var mark = enemy != null && enemy.Stats.IsAlive && enemy.CurrentTile != null ? enemy : NecroEffectUtil.NearestEnemy(s, spirit);
			if (mark == null || spirit.CurrentTile == null)
				break;
			if (s.Grid.Distance(spirit.CurrentTile.Axial, mark.CurrentTile.Axial) > 1 && spirit.CanMoveByCard && spirit.Stats.BaseSpeed > 0)
				NecroEffectUtil.StepToward(s, spirit, mark.CurrentTile.Axial, Tiles, dragged: false);
			if (!spirit.Stats.IsAlive || spirit.CurrentTile == null)
				continue;
			if (s.Grid.Distance(spirit.CurrentTile.Axial, mark.CurrentTile.Axial) > 1)
				mark = NecroEffectUtil.NearestEnemy(s, spirit);   // out of reach: strike what is beside it
			if (mark == null || s.Grid.Distance(spirit.CurrentTile.Axial, mark.CurrentTile.Axial) > 1)
				continue;
			NecroEffectUtil.SpiritAttack(s, spirit, mark, out bool hit);
			if (hit && mark == enemy)
				hits++;
		}
		if (hits == 2 && Bonus > 0 && enemy.Stats.IsAlive)
		{
			enemy.ApplyDamage(Bonus, first);
			s.Log($"[Pallbearers] Both hit {enemy.Name}: {Bonus} more damage.");
		}
	}
}

/// <summary>Pour One Out: consumes the target memorial. The ground it stood on heals the
/// caster's side at the start of each of their next <see cref="Turns"/> turns.</summary>
public sealed class PourOneOutEffect : EffectBase
{
	public int Turns = 3, Heal = 2, Range = 1;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		var tile = (targets?.Items ?? new List<object>()).Select(NecroEffectUtil.TileOf).FirstOrDefault();
		if (casterUnit == null || tile?.HasMemorial != true || s.Memorials == null)
			return;
		s.Memorials.ConsumeMemorial(tile);
		var pour = new PouredGroundEffect
		{
			TurnsRemaining = Turns + 1, Owner = caster, OwnerUnit = casterUnit, Tile = tile, Heal = Heal, Range = Range
		};
		s.ActiveEffects.Add(pour);
		// At 3 Grief the extra healing comes once, now, not again with every turn's healing.
		if (NecroEffectUtil.GriefOf(s, casterUnit.TeamId)?.SpendingHeal is > 0 and int extra)
			pour.HealAround(s, extra);
		s.Log($"[PourOneOut] The ground at {tile.Axial} heals {Heal} for {Turns} turns.");
	}
}

public class PouredGroundEffect : NecromancyEffect
{
	public TileData Tile;
	public int Heal, Range;

	protected override void OnTurn(GameState s) => HealAround(s, Heal);

	public void HealAround(GameState s, int amount)
	{
		foreach (var ally in NecroEffectUtil.Allies(s, OwnerUnit))
			if (s.Grid.Distance(Tile.Axial, ally.CurrentTile.Axial) <= Range)
				NecroEffectUtil.Heal(s, ally, amount, Team);
	}
}

/// <summary>Chip In: dismisses the target spirit. The most wounded ally beside it gains its
/// remaining HP as shield, and the spirit leaves a memorial.</summary>
public sealed class ChipInEffect : EffectBase
{
	public MemorialStrength Strength = MemorialStrength.Solid;
	public int BonusShield;
	/// <summary>Every ally beside the spirit gains the shield.</summary>
	public bool All;

	public static List<Unit> Beside(GameState s, Unit casterUnit, Unit spirit) => spirit?.CurrentTile == null
		? new List<Unit>()
		: NecroEffectUtil.Allies(s, casterUnit).Where(u => s.Grid.Distance(u.CurrentTile.Axial, spirit.CurrentTile.Axial) <= 1)
			.OrderBy(u => u.Stats.Health).ToList();

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		var spirit = (targets?.Items ?? new List<object>()).Select(o => ResolveTargetUnit(s, o)).FirstOrDefault();
		if (casterUnit == null || spirit?.CurrentTile == null || !spirit.IsSpirit)
			return;
		var tile = spirit.CurrentTile;
		int shield = spirit.Stats.Health + BonusShield;
		foreach (var ally in Beside(s, casterUnit, spirit).Take(All ? 99 : 1))
		{
			ally.Stats.Shield += shield;
			ally.RefreshHealthBar();
			s.Log($"[ChipIn] {ally.Name} gains {shield} shield from {spirit.Name}.");
		}
		NecroEffectUtil.Dismiss(s, spirit);
		s.Memorials?.CreateMemorial(tile, spirit.DisplayName, wasAlly: true, Strength, casterUnit.TeamId);
	}
}

/// <summary>Until the caster's next turn, a memorial is consumed in place of each ally who
/// would fall.</summary>
public sealed class StandInLeafEffect : EffectBase
{
	public int Range = 3;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (CombatSim.Active || s?.ActiveCasterUnit == null)
			return;
		s.ActiveEffects.Add(new StandInEffect { TurnsRemaining = 1, Owner = caster, OwnerUnit = s.ActiveCasterUnit, Range = Range });
		s.Log("[StandIn] Memorials stand in for the fallen until the next turn.");
	}
}

public class StandInEffect : NecromancyEffect
{
	public int Range;

	/// <summary>Spends the nearest memorial for a unit that has just been brought to 0 HP.
	/// True when one was in reach.</summary>
	public static bool TrySave(GameState s, Unit unit)
	{
		if (s.Memorials == null || !unit.IsPerson || unit.CurrentTile == null)
			return false;
		foreach (var watch in s.ActiveEffects.OfType<StandInEffect>())
		{
			if (watch.IsExpired || watch.Team != unit.TeamId)
				continue;
			var memorial = NecroEffectUtil.NearestMemorial(s, unit.CurrentTile.Axial, null, watch.Range);
			if (memorial == null)
				continue;
			s.Memorials.ConsumeMemorial(memorial);
			if (s.ResolutionDepth == 0)
				watch.Mourn(1);   // a memorial spent outside a card is still a loss
			s.Log($"[StandIn] A memorial at {memorial.Axial} is spent. {unit.Name} stays at 1 HP.");
			return true;
		}
		return false;
	}
}

/// <summary>A Seat at the Table: consumes the strongest memorial near the target, which heals
/// and is cleansed.</summary>
public sealed class SeatAtTableEffect : EffectBase
{
	public int Heal = 3, StrongHeal = 6, Range = 3;
	public bool Cleanse = true;

	public static TileData Seat(GameState s, Unit ally, int range) => ally?.CurrentTile == null || s.Memorials == null ? null
		: s.Memorials.GetMemorialsInRange(ally.CurrentTile.Axial, range)
			.OrderByDescending(t => t.Memorial.Strength)
			.ThenBy(t => s.Grid.Distance(ally.CurrentTile.Axial, t.Axial)).FirstOrDefault();

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		var ally = (targets?.Items ?? new List<object>()).Select(o => ResolveTargetUnit(s, o)).FirstOrDefault();
		var seat = casterUnit == null ? null : Seat(s, ally, Range);
		if (seat == null)
			return;
		int amount = seat.Memorial.Strength == MemorialStrength.Strong ? StrongHeal : Heal;
		s.Memorials.ConsumeMemorial(seat);
		int healed = NecroEffectUtil.HealBySpending(s, ally, amount, casterUnit.TeamId);
		if (Cleanse && ally.CanBeFreed)
			foreach (var status in ally.Stats.StatusEffects.Keys.Where(InterfaceHelpers.Debuffs.Contains).ToList())
				ally.RemoveStatus(status);
		s.Log($"[SeatAtTable] {ally.Name} heals {healed}.");
	}
}

/// <summary>Last Call: every spirit is dismissed. Each heals the nearest wounded ally by the HP
/// it had left. Structures stay.</summary>
public sealed class LastCallEffect : EffectBase
{
	public int GriefPer = 1, BonusHeal;
	/// <summary>Each spirit leaves a memorial.</summary>
	public bool LeaveMemorials;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Grid == null)
			return;
		int sent = 0;
		foreach (var spirit in NecroEffectUtil.FriendlySpirits(s, casterUnit).Where(u => u.Summoning?.Anywhere != true))
		{
			var tile = spirit.CurrentTile;
			if (tile == null)
				continue;
			var ally = NecroEffectUtil.NearestWoundedAlly(s, casterUnit, tile);
			int healed = NecroEffectUtil.HealBySpending(s, ally, spirit.Stats.Health + BonusHeal, casterUnit.TeamId);
			s.Log($"[LastCall] {spirit.Name} goes. {ally?.Name ?? "Nobody"} heals {healed}.");
			NecroEffectUtil.Dismiss(s, spirit);
			if (LeaveMemorials)
				s.Memorials?.CreateMemorial(tile, spirit.DisplayName, wasAlly: true, MemorialStrength.Solid, casterUnit.TeamId);
			sent++;
		}
		if (sent > 0 && GriefPer > 0 && casterUnit.Attunement is GriefAttunement grief)
		{
			s.CardPaidGrief = true;
			grief.GainCharges(sent * GriefPer);
		}
	}
}

/// <summary>Consumes every memorial within <see cref="Range"/> of the caster. Each heals the
/// allies on or beside it.</summary>
public sealed class MemorialsHealAdjacentEffect : EffectBase
{
	public int Heal = 3, Range = 2, Draw;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.CurrentTile == null || s.Memorials == null)
			return;
		foreach (var tile in s.Memorials.GetMemorialsInRange(casterUnit.CurrentTile.Axial, Range))
		{
			foreach (var ally in NecroEffectUtil.Allies(s, casterUnit))
				if (s.Grid.Distance(tile.Axial, ally.CurrentTile.Axial) <= 1)
					NecroEffectUtil.HealBySpending(s, ally, Heal, casterUnit.TeamId);
			s.Memorials.ConsumeMemorial(tile);
		}
		if (Draw > 0 && casterUnit.DeckData != null)
		{
			casterUnit.DeckData.Draw(Draw);
			s.OnDrawCards?.Invoke(casterUnit);
		}
	}
}

/// <summary>Draws 1 card per <see cref="Per"/> cards in the discard pile.</summary>
public sealed class DrawPerDiscardEffect : EffectBase
{
	public int Per = 4, Max = 3;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.DeckData == null || CombatSim.Active)
			return;
		int count = Math.Min(Max, casterUnit.DeckData.DiscardPile.Count / Math.Max(1, Per));
		if (count > 0)
		{
			casterUnit.DeckData.Draw(count);
			s.OnDrawCards?.Invoke(casterUnit);
		}
		s.Log($"[Rollcall] {casterUnit.Name} draws {count} for the departed.");
	}
}

/// <summary>Shuffles the discard pile into the deck and pays Grief for the cards in it.</summary>
public sealed class ShuffleDiscardEffect : EffectBase
{
	public int CardsPerGrief = 5, Draw;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		var deck = casterUnit?.DeckData;
		if (deck == null || CombatSim.Active)
			return;
		int count = deck.DiscardPile.Count;
		deck.Reshuffle();
		int gained = count / Math.Max(1, CardsPerGrief);
		if (gained > 0 && casterUnit.Attunement is GriefAttunement grief)
		{
			s.CardPaidGrief = true;
			grief.GainCharges(gained);
		}
		if (Draw > 0)
			deck.Draw(Draw);
		s.OnDrawCards?.Invoke(casterUnit);
		s.Log($"[Eulogist] {count} card(s) shuffled back, +{gained} Grief.");
	}
}

/// <summary>Read the Names: for the rest of the fight each card the caster exiles from their
/// discard pile hurts every enemy on or beside a memorial.</summary>
public sealed class ReadTheNamesLeafEffect : EffectBase
{
	public int Damage = 2, Range = 1;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.ActiveCasterUnit == null)
			return;
		s.ActiveEffects.Add(new ReadTheNamesEffect
		{
			TurnsRemaining = 99, Owner = caster, OwnerUnit = s.ActiveCasterUnit, Damage = Damage, Range = Range
		});
		s.Log("[ReadTheNames] The names will be read for the rest of the fight.");
	}
}

public class ReadTheNamesEffect : NecromancyEffect
{
	public int Damage, Range;

	public override void OnDiscardExiled(GameState s, int count)
	{
		for (int i = 0; i < count; i++)
		{
			var memorials = s.Memorials.GetHallowedTiles().Concat(s.Memorials.GetAllMemorials()).ToList();
			foreach (var enemy in NecroEffectUtil.LivingEnemies(s, OwnerUnit))
				if (memorials.Any(t => s.Grid.Distance(t.Axial, enemy.CurrentTile.Axial) <= Range))
				{
					enemy.ApplyDamage(Damage, OwnerUnit);
					s.Log($"[ReadTheNames] {enemy.Name} takes {Damage}.");
				}
		}
	}
}

/// <summary>The Long Table: the first enemy to die each round rises for the caster, and at the
/// start of their turn every memorial heals the allies on or beside it.</summary>
public sealed class LongTableLeafEffect : EffectBase
{
	public int Heal = 1, RisePerRound = 1;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.ActiveCasterUnit == null)
			return;
		s.ActiveEffects.Add(new LongTableEffect
		{
			TurnsRemaining = 99, Owner = caster, OwnerUnit = s.ActiveCasterUnit, Heal = Heal, RisePerRound = RisePerRound
		});
		s.Log("[LongTable] The table is set for the rest of the fight.");
	}
}

public class LongTableEffect : NecromancyEffect
{
	public int Heal, RisePerRound;
	private int _risenThisRound;

	protected override void OnTurn(GameState s)
	{
		_risenThisRound = 0;
		foreach (var tile in s.Memorials.GetAllMemorials())
			foreach (var ally in NecroEffectUtil.Allies(s, OwnerUnit))
				if (s.Grid.Distance(tile.Axial, ally.CurrentTile.Axial) <= 1)
					NecroEffectUtil.Heal(s, ally, Heal, Team);
	}

	public override void OnUnitDied(GameState s, Unit fallen, TileData tile)
	{
		// One already owed to He Still Owes Me rises by that card (CombatManager.SettleFallen).
		if (fallen.TeamId == Team || _risenThisRound >= RisePerRound || fallen.HasStatus("owed") || s.RaiseFallen == null)
			return;
		var record = s.FallenThisTurn.LastOrDefault(f => f.Tile == tile && !f.Rose && f.DefinitionId == fallen.DefinitionId);
		if (record != null && CombatManager.CanRise(fallen) && s.RaiseFallen(record, 0, 0) != null)
			_risenThisRound++;
	}
}
