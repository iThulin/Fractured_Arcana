using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// NecromancerTallyEffects.cs
//
// Purpose:        The Tally's cards: marking an enemy so that it
//                 rises for you, raising one that has just died,
//                 and commanding the ones you have. The rising
//                 itself, and how a risen enemy fights, are the
//                 combat side's.
// Layer:          Effects
// Collaborators:  CombatManager.Tally.cs (GameState.RaiseFallen,
//                 CanRise), CombatManager.Spirits.cs (SettleFallen
//                 raises an "owed" enemy),
//                 CardScriptRegistry.Necromancer.cs (registration)
// See:            docs/class_identity_necromancer_v1.md section 2b
// ============================================================

/// <summary>He Still Owes Me: an enemy that dies while marked rises for the caster.</summary>
public sealed class MarkOwedEffect : EffectBase
{
	public int Duration = 2, Hp = 8;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		foreach (var obj in targets?.Items ?? new List<object>())
		{
			var victim = ResolveTargetUnit(s, obj);
			if (victim == null || CombatSim.Active)
				continue;
			if (!victim.Stats.IsAlive)
			{
				// The same card already killed it.
				if (victim.FellOn != null && CombatManager.CanRise(victim))
				{
					victim.OwedHp = Hp;
					victim.Stats.StatusEffects["owed"] = Duration;
				}
				continue;
			}
			victim.OwedHp = Math.Max(victim.OwedHp, Hp);
			victim.ApplyStatus("owed", Duration);
			s.Log($"[Owed] {victim.Name} rises with {victim.OwedHp} HP if it dies within {Duration} turn(s).");
		}
	}
}

/// <summary>Settle Accounts: each risen enemy strikes the enemy nearest to it, at any distance,
/// and leaves.</summary>
public sealed class SettleAccountsEffect : EffectBase
{
	public int BonusDamage;
	/// <summary>A memorial stays on the tile each of them leaves.</summary>
	public bool LeaveMemorials;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Grid == null || CombatSim.Active)
			return;
		foreach (var risen in NecroEffectUtil.Risen(s, casterUnit))
		{
			var tile = risen.CurrentTile;
			var mark = NecroEffectUtil.NearestEnemy(s, risen);
			if (mark != null)
			{
				risen.AttackDamage += BonusDamage;
				NecroEffectUtil.SpiritAttack(s, risen, mark);
			}
			NecroEffectUtil.Dismiss(s, risen);
			if (LeaveMemorials)
				s.Memorials?.CreateMemorial(tile, risen.DisplayName, wasAlly: true, MemorialStrength.Solid, casterUnit.TeamId);
		}
	}
}

/// <summary>Settle Accounts, bottom: the caster's risen enemies hit harder until the turn ends.</summary>
public sealed class BuffRisenEffect : EffectBase
{
	public int Damage = 2, Armor;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || CombatSim.Active)
			return;
		foreach (var risen in NecroEffectUtil.Risen(s, casterUnit))
		{
			risen.AttackDamage += Damage;
			risen.SpiritDamageBuff += Damage;
			risen.SpiritDamageBuffTurns = Math.Max(risen.SpiritDamageBuffTurns, 1);
			risen.Stats.Armor += Armor;
			// Its plan is already made: the number it shows and strikes for goes up as well.
			if (risen.CurrentIntent is { Kind: IntentKind.Attack or IntentKind.RangedAttack or IntentKind.Release } plan)
			{
				plan.Value += Damage;
				plan.BaseValue += Damage;
			}
			risen.RefreshHealthBar();
			s.Log($"[Risen] {risen.DisplayName} gains +{Damage} damage this turn.");
		}
	}
}

/// <summary>Borrow the Body: the largest enemy that died this turn rises for the caster.</summary>
public sealed class RaiseFallenEffect : EffectBase
{
	/// <summary>0 HP is half its own. 0 turns is the rest of the fight.</summary>
	public int Hp, Turns = 2;

	public static GameState.FallenRecord Body(GameState s, int team) => s?.FallenThisTurn
		.Where(f => f.TeamId != team && !f.Rose && f.DefinitionId.Length > 0)
		.OrderByDescending(f => f.MaxHealth).FirstOrDefault();

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		var body = casterUnit == null ? null : Body(s, casterUnit.TeamId);
		if (body != null)
			s.RaiseFallen?.Invoke(body, Hp, Turns);
	}
}
