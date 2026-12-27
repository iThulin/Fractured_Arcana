using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// ArcanistEffects.cs
//
// Purpose:        Arcanist school effects: charges, spell manipulation, constructs
//                 of magic, and their persistent modifiers.
// Layer:          Effects
// Collaborators:  Effect.cs (EffectBase, core leaves),
//                 PersistentEffect.cs (PersistentEffect base),
//                 CardScriptRegistry.Arcanist.cs (registration)
// Notes:          Extracted from Effect.cs / CompositeEffects.cs /
//                 PersistentEffect.cs. Pure move, no behavior change.
// ============================================================

/// <summary>
/// Adds <see cref="Amount"/> Charge to the caster's Grimoire. Overflow past the cap
/// is reported by the attunement (CombatManager turns it into card draw).
/// JSON: { "type": "gain_charge", "amount": n }
/// </summary>
public sealed class GainChargeEffect : EffectBase
{
	public int Amount;
	public GainChargeEffect(int amount) { Amount = amount; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = FindCasterUnit(s, caster);
		if (casterUnit?.Attunement is not ArcaneAttunement arc)
		{
			s.Log("[GainCharge] Caster has no Arcane attunement. Ignored.");
			return;
		}

		int banked = arc.Add(Amount);
		s.Log($"[GainCharge] +{banked} charge (now {arc.Charge}/{ArcaneAttunement.MaxCharge}).");
	}
}

/// <summary>
/// Spends banked Charge as ammo, dealing <see cref="DamagePerCharge"/> per charge spent
/// to each target in the current set. Optionally costs the caster
/// <see cref="SelfDamagePerCharge"/> HP per charge spent (Overcharge). Spends between
/// <see cref="MinSpend"/> and <see cref="MaxSpend"/> charge (MaxSpend &lt;= 0 means "all").
/// JSON: { "type": "spend_charge_damage", "damage_per_charge": n,
///         "min_spend": 1, "max_spend": 0, "self_damage_per_charge": 0 }
/// NOTE: This deals the full per-charge total to every target. The "may split between
/// enemies" variant (Arcane Barrage) needs per-instance target selection and is handled
/// by the heavier barrage effect (see Arcanist_Design.md).
/// </summary>
public sealed class SpendChargeDamageEffect : EffectBase
{
	public int DamagePerCharge;
	public int MinSpend;
	public int MaxSpend;            // <= 0 means "spend all available"
	public int SelfDamagePerCharge;

	public SpendChargeDamageEffect(int damagePerCharge, int minSpend = 1, int maxSpend = 0, int selfDamagePerCharge = 0)
	{
		DamagePerCharge = damagePerCharge;
		MinSpend = Math.Max(0, minSpend);
		MaxSpend = maxSpend;
		SelfDamagePerCharge = Math.Max(0, selfDamagePerCharge);
	}

	/// <summary>Charge left in the reserve when the card spends "all but" some.</summary>
	public int Keep;
	/// <summary>One shot per Charge: at the target until it falls, then at the nearest other
	/// enemy within <see cref="SplitRange"/> of the caster.</summary>
	public bool Split;
	private const int SplitRange = 6;

	private static int SplitShots(GameState s, Unit caster, TargetSet targets, int shots, int total)
	{
		Unit mark = targets?.Items == null ? null
			: targets.Items.Select(o => ResolveTargetUnit(s, o)).FirstOrDefault(u => u != null && u.Stats.IsAlive);
		var struck = new HashSet<Unit>();
		for (int i = 0; i < shots; i++)
		{
			if (mark == null || !GodotObject.IsInstanceValid(mark) || !mark.Stats.IsAlive)
				mark = NearestFoe(s, caster, SplitRange);
			if (mark == null)
				break;
			// The remainder rides on the first shot, so the shots add up to the total.
			mark.ApplyDamage(total / shots + (i == 0 ? total % shots : 0), caster, targets.Delivery);
			struck.Add(mark);
			if (CombatSim.Active)   // a preview has no deaths to react to: show it all on the target
			{
				mark.ApplyDamage(total - total / shots - total % shots, caster, targets.Delivery);
				break;
			}
		}
		return struck.Count;
	}

	private static Unit NearestFoe(GameState s, Unit caster, int range) =>
		caster?.CurrentTile == null || s?.Grid == null ? null
			: s.UnitsInPlay.Where(u => u != null && GodotObject.IsInstanceValid(u) && u.Stats.IsAlive
									   && u.TeamId != caster.TeamId && u.CurrentTile != null
									   && s.Grid.Distance(caster.CurrentTile.Axial, u.CurrentTile.Axial) <= range)
				.OrderBy(u => s.Grid.Distance(caster.CurrentTile.Axial, u.CurrentTile.Axial))
				.FirstOrDefault();

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = FindCasterUnit(s, caster);
		if (casterUnit?.Attunement is not ArcaneAttunement arc)
		{
			s.Log("[SpendChargeDamage] Caster has no Arcane attunement. Ignored.");
			return;
		}

		if (!arc.CanSpend(MinSpend))
		{
			s.Log($"[SpendChargeDamage] Not enough charge ({arc.Charge} < {MinSpend}). Nothing spent.");
			return;
		}

		int want = MaxSpend > 0 ? MaxSpend : Math.Max(MinSpend, arc.Charge - Keep);
		int spent = arc.Spend(want);
		if (spent <= 0)
			return;

		int dmg = SpellDamage(s, caster, snap, spent * DamagePerCharge);
		int hits = 0;

		if (Split)
		{
			hits = SplitShots(s, casterUnit, targets, spent, dmg);
		}
		else if (targets != null)
		{
			foreach (var obj in targets.Items)
			{
				var unit = ResolveTargetUnit(s, obj);
				if (unit == null || !unit.Stats.IsAlive)
					continue;
				unit.ApplyDamage(dmg, casterUnit, targets.Delivery);
				hits++;
			}
		}

		s.LastDamageDealt = dmg;

		if (SelfDamagePerCharge > 0)
		{
			int recoil = spent * SelfDamagePerCharge;
			casterUnit.ApplyDamage(recoil);
			s.Log($"[SpendChargeDamage] Spent {spent} charge → {dmg} dmg to {hits} target(s); recoil {recoil} HP.");
		}
		else
		{
			s.Log($"[SpendChargeDamage] Spent {spent} charge → {dmg} dmg to {hits} target(s).");
		}
	}
}

/// <summary>
/// Deals <see cref="DamagePerSpell"/> per spell the Arcanist has cast this turn (read from
/// the Grimoire), with a floor of <see cref="Minimum"/>, to each target in the set.
/// The triggering card counts itself because "AbilityCast" fires when the card is pushed.
/// JSON: { "type": "damage_per_spell_cast", "amount": n, "min": m }
/// </summary>
public sealed class DamagePerSpellCastEffect : EffectBase
{
	public int DamagePerSpell;
	public int Minimum;

	public DamagePerSpellCastEffect(int damagePerSpell, int minimum = 0)
	{
		DamagePerSpell = damagePerSpell;
		Minimum = minimum;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = FindCasterUnit(s, caster);
		int count = (casterUnit?.Attunement as ArcaneAttunement)?.SpellsCastThisTurn ?? 0;

		int dmg = SpellDamage(s, caster, snap, Math.Max(Minimum, DamagePerSpell * count));
		int hits = 0;

		if (targets != null)
		{
			foreach (var obj in targets.Items)
			{
				var unit = ResolveTargetUnit(s, obj);
				if (unit == null || !unit.Stats.IsAlive)
					continue;
				unit.ApplyDamage(dmg, casterUnit, targets.Delivery);
				hits++;
			}
		}

		s.LastDamageDealt = dmg;
		s.Log($"[DamagePerSpellCast] {count} spell(s) → {dmg} dmg to {hits} target(s) (min {Minimum}).");
	}
}

/// <summary>
/// Drains up to <see cref="Amount"/> mana from each target and gives the total to the caster.
/// JSON: { "type": "steal_mana", "amount": n }
/// NOTE: Reads/writes Unit.Stats.Mana directly. If your Unit exposes a dedicated
/// TrySpendMana / SetMana API, route through it instead of the raw field.
/// </summary>
public sealed class StealManaEffect : EffectBase
{
	public int Amount;
	public StealManaEffect(int amount) { Amount = amount; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = FindCasterUnit(s, caster);
		if (casterUnit == null || targets == null)
			return;

		int stolen = 0;
		foreach (var obj in targets.Items)
		{
			var unit = ResolveTargetUnit(s, obj);
			if (unit == null)
				continue;

			int take = Math.Min(Amount, unit.Stats.Mana);
			if (take <= 0)
				continue;

			unit.Stats.Mana -= take;
			stolen += take;
		}

		if (stolen > 0)
		{
			casterUnit.GainMana(stolen);
			if (s.Mana.ContainsKey(caster))
				s.Mana[caster] = casterUnit.Stats.Mana;
		}

		s.Log($"[StealMana] Drained {stolen} mana to {casterUnit.Name}.");
	}
}

/// <summary>
/// Return N cards from discard to hand, the player's pick, not "most recent first".
/// (2026-07-29) "Return A CARD from your discard" was silently returning the top of
/// the pile; it now publishes a CardChoiceRequest over the discard's contents. The
/// discard is public information, so nothing is revealed. The request goes straight
/// to the pile. Then optionally draw.
/// JSON: { "type":"return_from_discard","count":n,"draw":m,"to_deck":true for the top of the deck }
/// </summary>
public sealed class ReturnFromDiscardEffect : EffectBase
{
	public int Count, DrawN;
	/// <summary>The cards go on top of the deck, not to the hand.</summary>
	public bool ToDeck;
	public ReturnFromDiscardEffect(int count, int draw) { Count = count; DrawN = draw; }
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var unit = FindCasterUnit(s, caster);
		var d = unit?.DeckData;
		if (d == null)
			return;

		// R22: the drag preview replays real effects, and one that moved cards between
		// piles would corrupt the deck on hover. (This guard was MISSING here; the
		// old top-of-pile version mutated the discard during previews.)
		if (CombatSim.Active)
			return;

		if (d.DiscardPile.Count == 0)
		{
			if (DrawN > 0) d.Draw(DrawN);
			s.Log("[ReturnFromDiscard] discard is empty. Nothing to return.");
			return;
		}

		// Most recent first, because that is how a player thinks about their discard.
		var candidates = Enumerable.Reverse(d.DiscardPile).ToList();
		int pick = Math.Min(Count, candidates.Count);

		var req = new CardChoiceRequest
		{
			Title = s.ResolvingAbilityName ?? "Arcane Recall",
			Prompt = ToDeck
				? $"Put {pick} card(s) from your discard pile on top of your deck."
				: $"Return {pick} card(s) from your discard to your hand.",
			Candidates = candidates,
			PickCount = pick,
			Source = "ReturnFromDiscard",
			OnChosen = chosen =>
			{
				int returned = 0;
				if (chosen != null)
					foreach (var c in chosen)
						if (c != null && d.DiscardPile.Remove(c))
						{
							if (ToDeck)
								d.DrawPile.Insert(0, c);
							else
								d.Hand.Add(c);
							returned++;
						}
				if (DrawN > 0)
					d.Draw(DrawN);
				s.OnDrawCards?.Invoke(unit);
				s.Log($"[ReturnFromDiscard] returned {returned}, drew {DrawN}.");
			},
		};
		s.RequestCardChoice(req);
	}
}

/// <summary>
/// Deal damage to each target, then gain Charge equal to the buffs on the (first) target, floored at min. 
/// JSON: { "type":"gain_charge_per_buff","min":n }
/// </summary>
public sealed class GainChargePerBuffEffect : EffectBase
{
	public int Minimum;
	public GainChargePerBuffEffect(int minimum) { Minimum = minimum; }
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var caster2 = FindCasterUnit(s, caster);
		int buffs = 0;
		if (targets?.Items != null)
			foreach (var o in targets.Items)
			{
				var u = ResolveTargetUnit(s, o);
				if (u?.Stats?.StatusEffects == null)
					continue;
				buffs = Math.Max(buffs, u.Stats.StatusEffects.Keys.Count(k => !InterfaceHelpers.Debuffs.Contains(k)));
			}
		int gain = Math.Max(Minimum, buffs);
		if (caster2?.Attunement is ArcaneAttunement a)
		{ a.Add(gain); s.Log($"[GainChargePerBuff] +{gain} charge."); }
	}
}

/// <summary>
/// Arcane Drift (audit #16, 2026-07-29, the movement finally exists): grants
/// MOVEMENT, armor/shield, and optionally charge per spell cast this turn, capped
/// at Max. Movement is granted as Stats.BonusMoveRange, the same this-turn
/// movement currency other dash effects use and StartTurn resets, so the player
/// spends it through normal movement rather than an auto-walk. (The old version
/// granted only the armor and logged "movement step pending"; the card's text
/// promised movement for its entire life.)
/// JSON: { "type":"move_per_spell_cast","max":n,"armor_per":n,"shield_per":n,"charge_per":n }
/// </summary>
public sealed class MovePerSpellCastEffect : EffectBase
{
	public int Max, ArmorPer, ShieldPer, ChargePer;
	public MovePerSpellCastEffect(int max, int armorPer, int shieldPer, int chargePer = 0)
	{ Max = max; ArmorPer = armorPer; ShieldPer = shieldPer; ChargePer = chargePer; }
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var u = FindCasterUnit(s, caster);
		if (u == null)
			return;
		int spells = (u.Attunement is ArcaneAttunement a) ? a.SpellsCastThisTurn : 0;
		int n = Math.Min(Max, spells);
		u.Stats.BonusMoveRange += n;
		if (ArmorPer > 0)
			u.Stats.Armor += ArmorPer * n;
		if (ShieldPer > 0)
			u.Stats.Shield += ShieldPer * n;
		if (ChargePer > 0 && u.Attunement is ArcaneAttunement arc)
			arc.Add(ChargePer * n);
		u.RefreshHealthBar();
		s.Log($"[ArcaneDrift] {spells} spells → +{n} movement this turn, +{ArmorPer * n} armor" +
			  (ShieldPer > 0 ? $", +{ShieldPer * n} shield" : "") +
			  (ChargePer > 0 ? $", +{ChargePer * n} charge." : "."));
	}
}

/// <summary>
/// Spend Charge and deal flat damage. A kill can leave no memorial (exile), and can give
/// the Charge back.
/// JSON: { "type":"disintegrate","damage":n,"charge_cost":n,"exile_on_lethal":bool,"refund_on_lethal":bool }
/// </summary>
public sealed class DisintegrateEffect : EffectBase
{
	public int Damage, ChargeCost;
	public bool ExileOnLethal, RefundOnLethal;

	public DisintegrateEffect(int damage, int chargeCost, bool exile, bool refund)
	{
		Damage = damage;
		ChargeCost = chargeCost;
		ExileOnLethal = exile;
		RefundOnLethal = refund;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var owner = FindCasterUnit(s, caster);
		var arc = owner?.Attunement as ArcaneAttunement;
		if (targets?.Items == null)
			return;
		if (arc != null && !CombatSim.Active)
		{
			if (!arc.CanSpend(ChargeCost))
			{
				s.Log($"[Disintegrate] not enough charge ({arc.Charge}/{ChargeCost}).");
				return;
			}
			arc.Spend(ChargeCost);
		}

		int amount = SpellDamage(s, caster, snap, Damage);
		foreach (var o in targets.Items.ToList())
		{
			var u = ResolveTargetUnit(s, o);
			if (u == null || !u.Stats.IsAlive)
				continue;
			// Marked before the hit, because a death resolves inside ApplyDamage.
			if (ExileOnLethal)
				u.ApplyStatus("exiled", 99);
			u.ApplyDamage(amount, owner, targets.Delivery);
			bool killed = !CombatSim.Active && (!GodotObject.IsInstanceValid(u) || !u.Stats.IsAlive);
			if (killed && RefundOnLethal)
				arc?.Add(ChargeCost);
			else if (!killed && ExileOnLethal)
				u.RemoveStatus("exiled");
			s.Log($"[Disintegrate] {amount} to {(killed ? "the target. It is gone" : u.Name)}.");
		}
		s.LastDamageDealt = amount;
	}
}

/// <summary>
/// Summons a Living Spell, a unit that embodies a spell and auto-casts it each
/// turn against the nearest enemy. The auto-cast AI lives on the unit side (not
/// in this effect); the effect handles the exile choice, the summoning, and stats.
///
/// (2026-07-29) The printed card says "Exile a spell from your hand … HP = mana x5,
/// DMG = mana x2". Neither clause existed: nothing was exiled and the stats were
/// flat defaults (the card's own hp_per_mana / damage_per_mana JSON was not even
/// read by the loader). Now: the player chooses the card to exile via the choice
/// seam; the construct's stats scale with the exiled card's top-half mana. With an
/// empty hand it falls back to the flat stats and exiles nothing, which the log says.
/// JSON: { "type": "summon_living_spell", "unit": "LivingSpell",
///         "hp_per_mana": n, "damage_per_mana": n, "hp": n, "damage": n, "duration": n }
/// </summary>
public sealed class SummonLivingSpellEffect : EffectBase
{
	public string UnitKind;
	public int HP, Damage, Duration;
	public int HpPerMana, DamagePerMana;

	public SummonLivingSpellEffect(string kind, int hp, int damage, int duration,
								   int hpPerMana = 0, int damagePerMana = 0)
	{
		UnitKind = kind;
		HP = hp;
		Damage = damage;
		Duration = duration;
		HpPerMana = hpPerMana;
		DamagePerMana = damagePerMana;
	}

	private void Summon(GameState s, Unit casterUnit, int team, int hp, int damage, string origin)
	{
		int bonusDmg = casterUnit?.BonusSpellDamage ?? 0;

		TileData spawnTile = null;
		if (casterUnit?.CurrentTile != null && s.Grid != null)
			foreach (var coord in s.Grid.GetNeighbors(casterUnit.CurrentTile.Axial))
			{
				var t = s.Grid.GetTile(coord);
				if (t != null && !t.IsBlocked && !t.IsOccupied)
				{ spawnTile = t; break; }
			}

		if (spawnTile == null)
		{ s.Log("[SummonLivingSpell] No spawn tile."); return; }

		var spell = s.OnSummonRequested(UnitKind, spawnTile, team);
		if (spell == null)
			return;

		spell.Stats.MaxHealth = hp;
		spell.Stats.Health = hp;
		spell.AttackDamage = damage + bonusDmg;

		if (Duration > 0)
			spell.ApplyStatus("living_spell", Duration);

		s.Log($"[SummonLivingSpell] {UnitKind} ({origin}) manifested at {spawnTile.Axial} " +
			  $"({hp}HP / {spell.AttackDamage}ATK). Auto-cast AI needs unit-side integration.");
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s.OnSummonRequested == null)
		{ s.Log("[SummonLivingSpell] No summon handler."); return; }

		if (CombatSim.Active)
			return;

		var casterUnit = FindCasterUnit(s, caster);
		int team = casterUnit?.TeamId ?? 0;

		var hand = casterUnit?.DeckData?.Hand;
		bool scales = HpPerMana > 0 || DamagePerMana > 0;
		if (hand == null || hand.Count == 0 || !scales)
		{
			Summon(s, casterUnit, team, HP, Damage,
				   hand == null || hand.Count == 0 ? "no card to exile" : "flat stats");
			return;
		}

		var deck = casterUnit.DeckData;
		var req = new CardChoiceRequest
		{
			Title = "Living Spell",
			Prompt = $"Exile a spell from your hand. The Living Spell gets HP = mana x{HpPerMana}, " +
					 $"DMG = mana x{DamagePerMana}.",
			Candidates = new List<Card>(hand),
			PickCount = 1,
			Source = "LivingSpell",
			OnChosen = chosen =>
			{
				var card = chosen != null && chosen.Count > 0 ? chosen[0] : null;
				if (card == null || !deck.ExileFromHand(card))
				{
					Summon(s, casterUnit, team, HP, Damage, "exile failed, flat stats");
					return;
				}
				int mana = Math.Max(1, card.TopHalf?.ManaCost ?? 1);
				int hp = Math.Max(1, HpPerMana * mana);
				int dmg = Math.Max(1, DamagePerMana * mana);
				s.OnDrawCards?.Invoke(casterUnit);
				Summon(s, casterUnit, team, hp, dmg, $"embodies '{card.CardName}' ({mana} mana)");
			},
		};
		s.RequestCardChoice(req);
	}
}

/// <summary>
/// Queues a <see cref="QueuedSpellModifier"/> for the next N spells the caster casts this turn.
/// JSON: { "type": "queue_next_spell_modifier", "applies_to": n, "bonus_damage": n,
///         "cost_reduction": n, "extra_draw": n, "echo_nearest": bool, "echo_all": bool,
///         "echo_count": n, "echo_range": n, "echo_fraction": f, "both_halves": bool,
///         "other_half_cost_reduction": n, "return_to_hand": bool }
/// </summary>
public sealed class QueueNextSpellModifierLeafEffect : EffectBase
{
	public int BonusDamage, ExtraDraw, AppliesTo = 1, StatusDuration = 1, CostReduction;
	public int EchoTargets, EchoRange = 3, OtherHalfOff;
	public float EchoFraction;
	public bool BothHalves, ReturnToHand;
	public string GrantStatus;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (CombatSim.Active)
			return;
		var unit = FindCasterUnit(s, caster);
		s.ActiveEffects ??= new List<PersistentEffect>();
		s.ActiveEffects.Add(new QueuedSpellModifier(
			BonusDamage, ExtraDraw, AppliesTo, GrantStatus, StatusDuration, caster, unit)
		{
			ManaOff = CostReduction,
			EchoTargets = EchoTargets,
			EchoRange = EchoRange,
			EchoFraction = EchoFraction,
			BothHalves = BothHalves,
			OtherHalfOff = OtherHalfOff,
			ReturnToHand = ReturnToHand,
		});
		s.Log($"[QueueNextSpell] The next {AppliesTo} spell(s) are changed.");
		RegisterManager.Fire("arc.next_spell");   // C4
	}
}

/// <summary>Until your next turn starts, Charge costs are halved or free.
/// JSON: { "type": "charge_cost_modifier", "mode": "halved"|"zero" }</summary>
public sealed class ChargeCostModifierLeafEffect : EffectBase
{
	public float Factor;
	public ChargeCostModifierLeafEffect(float factor) { Factor = Math.Clamp(factor, 0f, 1f); }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (CombatSim.Active || FindCasterUnit(s, caster)?.Attunement is not ArcaneAttunement arc)
			return;
		arc.ChargeCostFactor = Math.Min(arc.ChargeCostFactor, Factor);
		s.Log(Factor <= 0f ? "[ChargeCost] Charge costs are 0." : "[ChargeCost] Charge costs are halved, rounded up.");
	}
}

/// <summary>Your spells that cost at least N mana are Reflex speed, until your next turn
/// starts or for the rest of the fight.
/// JSON: { "type": "grant_reflex", "from_cost": n, "permanent": bool }</summary>
public sealed class GrantReflexEffect : EffectBase
{
	public int FromCost;
	public bool Permanent;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var unit = FindCasterUnit(s, caster);
		if (unit == null || CombatSim.Active)
			return;
		if (Permanent)
		{
			unit.ReflexFromCost = Math.Min(unit.ReflexFromCost ?? int.MaxValue, FromCost);
			return;
		}
		if (unit.ReflexFromCost is int already && already <= FromCost)
			return;
		s.ActiveEffects ??= new List<PersistentEffect>();
		s.ActiveEffects.Add(new ReflexUntilNextTurn { OwnerUnit = unit, Owner = caster, Before = unit.ReflexFromCost, TurnsRemaining = 1 });
		unit.ReflexFromCost = FromCost;
		s.Log($"[Reflex] {unit.Name}'s spells are Reflex speed until the next turn.");
	}
}

/// <summary>Puts <see cref="Unit.ReflexFromCost"/> back when the turn comes round.</summary>
public sealed class ReflexUntilNextTurn : PersistentEffect
{
	public Unit OwnerUnit;
	public int? Before;

	public override void Tick(GameState s) => TurnsRemaining--;

	public override void OnExpired(GameState s)
	{
		if (OwnerUnit != null && GodotObject.IsInstanceValid(OwnerUnit))
			OwnerUnit.ReflexFromCost = Before;
	}
}

public sealed class OmniscienceLeafEffect : EffectBase
{
	public int Turns, ExileOnExpire;
	public OmniscienceLeafEffect(int turns, int exile) { Turns = turns; ExileOnExpire = exile; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s.HasActiveEffect<OmniscienceEffect>(caster))
			return;
		var unit = FindCasterUnit(s, caster);
		if (unit == null || CombatSim.Active)
			return;
		s.ActiveEffects ??= new List<PersistentEffect>();
		s.ActiveEffects.Add(new OmniscienceEffect(Turns, ExileOnExpire, caster, unit));
		// Draw your entire deck (the draw pile only: no reshuffle of the discard).
		var d = unit.DeckData;
		int drawn = d != null ? d.Draw(d.DrawPile.Count).Count : 0;
		s.OnDrawCards?.Invoke(unit);
		s.Log($"[Omniscience] Drew {drawn} card(s). All spells cost 0 this turn; at end of turn, discard the hand and exile the first {ExileOnExpire} card(s) cast.");
	}
}

/// <summary>Omniscience's bottom, for the rest of the fight. JSON: { "type": "arcane_apotheosis",
/// "charge_per_cast": n, "replicate_both_halves": bool, "reaction_threshold": n,
/// "free_first_spell_each_turn": bool }</summary>
public sealed class ArcaneApotheosisLeafEffect : EffectBase
{
	public int ChargePerSpell = 1;
	public bool ReplicateBothHalves, FreeFirstSpell;
	/// <summary>Spells costing at least this much become Reflex. Null grants none.</summary>
	public int? ReflexFromCost;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (CombatSim.Active || s.HasActiveEffect<ArcaneApotheosisAura>(caster))
			return; // idempotent
		var unit = FindCasterUnit(s, caster);
		if (unit == null)
			return;
		s.ActiveEffects ??= new List<PersistentEffect>();
		s.ActiveEffects.Add(new ArcaneApotheosisAura(ChargePerSpell, caster, unit)
		{
			ReplicateBothHalves = ReplicateBothHalves,
			FreeFirstSpell = FreeFirstSpell,
		});
		if (ReflexFromCost is int from)
			unit.ReflexFromCost = Math.Min(unit.ReflexFromCost ?? int.MaxValue, from);
		s.Log("[ArcaneApotheosis] Permanent: every spell you cast generates charge.");
	}
}

public sealed class BindCardLeafEffect : EffectBase
{
	public int Turns;
	public BindCardLeafEffect(int turns) { Turns = Math.Max(1, turns); }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var unit = FindCasterUnit(s, caster);
		if (unit?.DeckData == null)
			return;

		if (CombatSim.Active)
			return;

		var hand = unit.DeckData.Hand;
		if (hand.Count == 0)
		{ s.Log("[BindCard] Hand is empty. Nothing to bind."); return; }

		// (2026-07-29) "Exile A CARD from your hand" is the player's pick. This used
		// to bind hand[0] with a "future feature" comment. Hand choices go through
		// the same request seam as pile choices; only the Candidates differ.
		var req = new CardChoiceRequest
		{
			Title = "Tome Bind",
			Prompt = "Bind a card from your hand. Its top half auto-casts each turn while bound.",
			Candidates = new List<Card>(hand),
			PickCount = 1,
			Source = "BindCard",
			OnChosen = chosen =>
			{
				var card = chosen != null && chosen.Count > 0 ? chosen[0] : null;
				if (card == null || !hand.Remove(card))
				{ s.Log("[BindCard] the chosen card left the hand. Nothing bound."); return; }

				s.ActiveEffects ??= new List<PersistentEffect>();
				s.ActiveEffects.Add(new BoundCardAura(card, Turns, caster, unit));
				s.OnDrawCards?.Invoke(unit);
				s.Log($"[BindCard] '{card.CardName}' bound for {Turns} turns; auto-casts each turn start.");
			},
		};
		s.RequestCardChoice(req);
	}
}

/// <summary>
/// Casts copies of the last <see cref="Count"/> spells the caster cast this turn, oldest first,
/// for free. Each copy is aimed automatically. A copy of a copying card is skipped, so two of
/// them cannot feed each other.
/// JSON: { "type": "replicate_last_spell", "count": n, "retain_buffs": bool, "both_halves": bool }
/// </summary>
public sealed class ReplicateLastSpellLeafEffect : EffectBase
{
	public int Count = 1;
	/// <summary>The copy keeps the bonus damage the original was cast with.</summary>
	public bool RetainBuffs;
	public bool BothHalves;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var unit = FindCasterUnit(s, caster);
		if (unit == null || s.FreeCast == null || CombatSim.Active)
			return;
		var picks = s.CastsThisTurn.Where(c => c.Caster == unit && !Copies(c.Half)).TakeLast(Count).ToList();
		if (picks.Count == 0)
		{
			s.Log("[Replicate] No spell to copy yet this turn.");
			return;
		}
		bool both = BothHalves || (s.ActiveEffects?.Any(e => e is ArcaneApotheosisAura { ReplicateBothHalves: true } a
															 && a.OwnerUnit == unit) ?? false);
		foreach (var cast in picks)
		{
			int extra = RetainBuffs ? Math.Max(0, cast.BonusDamage - unit.BonusSpellDamage) : 0;
			unit.BonusSpellDamage += extra;
			try
			{
				s.FreeCast(unit, cast.Half, null, 1f);
				var other = cast.Card == null ? null
					: cast.Half == cast.Card.TopHalf ? cast.Card.BottomHalf : cast.Card.TopHalf;
				if (both && other != null && !Copies(other))
					s.FreeCast(unit, other, null, 1f);
			}
			finally { unit.BonusSpellDamage -= extra; }
			s.Log($"[Replicate] {cast.Half.Name} is cast again.");
		}
	}

	internal static bool Copies(CardHalf half) => half?.Effects != null && half.Effects.Any(Copies);

	private static bool Copies(IEffect e) =>
		e is ReplicateLastSpellLeafEffect or CastDeckTopEffect || (e?.Children != null && e.Children.Any(Copies));
}

/// <summary>
/// Spell Storm: reveal the top <see cref="Count"/> cards and cast them for free, in an order the
/// player chooses. Each cast is aimed automatically: at the nearest enemy, or at the most
/// wounded ally for a spell that helps. Then they are discarded, or go to the hand.
/// JSON: { "type": "cast_deck_top", "count": n, "half": "top"|"both", "return_to_hand": bool }
/// </summary>
public sealed class CastDeckTopEffect : EffectBase
{
	public int Count;
	public bool BothHalves, ReturnToHand;
	public CastDeckTopEffect(int count = 1) { Count = Math.Max(1, count); }

	private void CastOne(GameState s, Unit unit, Card card)
	{
		foreach (var half in BothHalves ? new[] { card.TopHalf, card.BottomHalf } : new[] { card.TopHalf })
			if (half != null && !ReplicateLastSpellLeafEffect.Copies(half))
				s.Log(s.FreeCast(unit, half, null, 1f)
					? $"[CastDeckTop] {half.Name} is cast for free."
					: $"[CastDeckTop] {half.Name} finds no target.");
		(ReturnToHand ? unit.DeckData.Hand : unit.DeckData.DiscardPile).Add(card);
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var unit = FindCasterUnit(s, caster);
		var deck = unit?.DeckData;
		if (deck == null || s.FreeCast == null || CombatSim.Active)
			return;

		if (deck.DrawPile.Count < Count && deck.DiscardPile.Count > 0)
			deck.Reshuffle();

		int take = Math.Min(Count, deck.DrawPile.Count);
		if (take <= 0)
		{ s.Log("[CastDeckTop] Deck is empty."); return; }

		var revealed = deck.DrawPile.GetRange(0, take);
		deck.DrawPile.RemoveRange(0, take);          // held out until answered

		if (take == 1)
		{
			CastOne(s, unit, revealed[0]);
			s.OnDrawCards?.Invoke(unit);
			return;
		}

		var req = new CardChoiceRequest
		{
			Title = "Spell Storm",
			Prompt = $"Cast these {take} cards for free. Click them in the order they should resolve.",
			Candidates = revealed,
			PickCount = take,
			OrderMatters = true,
			Source = "CastDeckTop",
			OnChosen = chosen =>
			{
				// Resolve in click order; anything the UI failed to hand back still
				// resolves (revealed order). A card must not vanish because a modal
				// glitched.
				var order = new List<Card>();
				if (chosen != null)
					foreach (var c in chosen)
						if (c != null && revealed.Contains(c) && !order.Contains(c))
							order.Add(c);
				foreach (var c in revealed)
					if (c != null && !order.Contains(c))
						order.Add(c);

				foreach (var c in order)
					CastOne(s, unit, c);
				s.OnDrawCards?.Invoke(unit);
			},
		};
		s.RequestCardChoice(req);
	}
}

/// <summary>Until your next turn starts, each spell you cast also casts the next card of your
/// deck for free, then discards it. JSON: { "type": "convergence", "half": "top"|"costlier"|"both",
/// "charge_per_trigger": n, "chain_depth": n }</summary>
public sealed class ConvergenceLeafEffect : EffectBase
{
	public string Half = "top";
	public int ChargePerTrigger, ChainDepth;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var unit = FindCasterUnit(s, caster);
		if (unit == null || CombatSim.Active)
			return;
		s.ActiveEffects ??= new List<PersistentEffect>();
		s.ActiveEffects.Add(new ConvergenceAura
		{
			Half = Half, ChargePerTrigger = ChargePerTrigger, ChainDepth = ChainDepth,
			Owner = caster, OwnerUnit = unit, TurnsRemaining = 1,
		});
		s.Log("[Convergence] Each spell you cast also casts the next card of your deck.");
	}
}

/// <summary>
/// Magnum Opus (2026-07-29, rebuilt on the choice seam): CHOOSE a card in your hand;
/// it becomes Perfected for the fight: both halves cost 0 (a permanent per-card
/// discount that survives casting), it resolves with +<see cref="BonusDamage"/>
/// (pinned in Resolver.ResolveTop), and it returns to hand instead of discarding
/// (CombatManager's discard step checks GameState.PerfectedCards).
///
/// The old version granted the caster +3 BonusSpellDamage on EVERY spell forever and
/// never asked anything, a different and quietly stronger card than the one printed.
/// JSON: { "type": "perfect_card", "count": n, "bonus": n, "perfected_draws": bool, "perfected_reaction": bool }
/// </summary>
public sealed class PerfectCardEffect : EffectBase
{
	public int BonusDamage, Count;
	public bool Draws, Reflex;
	public PerfectCardEffect(int bd, int count) { BonusDamage = bd; Count = Math.Max(1, count); }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var unit = FindCasterUnit(s, caster);
		if (unit?.DeckData == null)
			return;

		if (CombatSim.Active)
			return;

		var hand = unit.DeckData.Hand;
		if (hand.Count == 0)
		{ s.Log("[PerfectCard] Hand is empty. Nothing to perfect."); return; }

		int pick = Math.Min(Count, hand.Count);
		var req = new CardChoiceRequest
		{
			Title = "Magnum Opus",
			Prompt = $"Perfect {pick} card(s): both halves cost 0, +{BonusDamage} on resolve, " +
					 "and it returns to your hand when cast.",
			Candidates = new List<Card>(hand),
			PickCount = pick,
			Source = "PerfectCard",
			OnChosen = chosen =>
			{
				if (chosen == null)
					return;
				foreach (var card in chosen)
				{
					if (card == null)
						continue;
					s.PerfectedCards[card.InstanceId] = BonusDamage;
					// 99 floors both halves at 0 through ManaCost.EffectiveAmount;
					// TryCastWithTargets skips consuming deltas on Perfected cards.
					s.AddCardDiscount(card, 99);
					if (Reflex)
					{
						if (card.TopHalf != null) s.ReflexHalves.Add(card.TopHalf);
						if (card.BottomHalf != null) s.ReflexHalves.Add(card.BottomHalf);
					}
					if (Draws)
						(s.ActiveEffects ??= new List<PersistentEffect>()).Add(new PerfectedDraw
						{ CardId = card.InstanceId, OwnerUnit = unit, Owner = caster, TurnsRemaining = int.MaxValue });
					s.Log($"[PerfectCard] '{card.CardName}' is Perfected: cost 0, +{BonusDamage}, not consumed on cast.");
				}
				s.OnDrawCards?.Invoke(unit);
			},
		};
		s.RequestCardChoice(req);
	}
}

/// <summary>A Perfected card draws 1 card each time it is played (Magnum Opus).</summary>
public sealed class PerfectedDraw : PersistentEffect
{
	public Guid CardId;
	public Unit OwnerUnit;

	public override void Tick(GameState s) { }

	public override void OnSpellResolved(GameState s, Unit casterUnit, TargetSet targets)
	{
		if (casterUnit != OwnerUnit || s.LastResolvedItem?.SourceCard?.InstanceId != CardId)
			return;
		casterUnit.DeckData?.Draw(1);
		s.OnDrawCards?.Invoke(casterUnit);
	}
}

/// <summary>Changes the next N spells the owner casts this turn. OnSpellCast (before the spell
/// resolves) adds the damage; OnSpellResolved takes it off again, does everything that happens
/// after the spell, and counts down. The mana discount is priced by ManaCost.
///
/// The modifier is added while the card that queues it resolves, so it misses that card's
/// OnSpellCast and sees its OnSpellResolved. <see cref="_armedThisCast"/> keeps it from
/// spending itself there: only a spell it saw being cast counts.</summary>
public sealed class QueuedSpellModifier : PersistentEffect
{
    public int BonusDamage;
    public int ExtraDraw;
    public int AppliesTo;
    public string GrantStatus;
    public int GrantStatusDuration;
    public Unit OwnerUnit;

    /// <summary>Mana off each spell.</summary>
    public int ManaOff;
    /// <summary>Foresight gained when each spell lands.</summary>
    public int Foresight;

    /// <summary>The spell also resolves on this many other enemies near its target.</summary>
    public int EchoTargets;
    public int EchoRange = 3;
    /// <summary>Damage of each echo, as a share of the spell's. With no other targets to echo
    /// to (<see cref="EchoTargets"/> 0) and a share above 0, the spell repeats on its own target.</summary>
    public float EchoFraction;

    /// <summary>The card's other half is cast too, for its own cost less <see cref="OtherHalfOff"/>.</summary>
    public bool BothHalves;
    public int OtherHalfOff;
    public bool ReturnToHand;

    /// <summary>True only between an OnSpellCast that applied this bonus and
    /// the matching OnSpellResolved.</summary>
    private bool _armedThisCast;
    private Unit _firstTarget;
    private Vector2I? _firstTile;

    public QueuedSpellModifier(int bonusDmg, int extraDraw, int appliesTo,
        string grantStatus, int statusDur, Entity owner, Unit ownerUnit)
    {
        BonusDamage = bonusDmg;
        ExtraDraw = extraDraw;
        AppliesTo = Math.Max(1, appliesTo);
        GrantStatus = grantStatus;
        GrantStatusDuration = statusDur;
        Owner = owner;
        OwnerUnit = ownerUnit;
        TurnsRemaining = 1;   // "this turn": gone when the next one starts
    }

    public override void Tick(GameState s) { TurnsRemaining--; }

    public override int CostReduction(Unit caster) => caster == OwnerUnit && AppliesTo > 0 ? ManaOff : 0;

    public override void OnSpellCast(GameState s, Unit casterUnit, TargetSet targets)
    {
        if (casterUnit != OwnerUnit || AppliesTo <= 0)
            return;
        if (BonusDamage > 0)
            casterUnit.BonusSpellDamage += BonusDamage;
        if (!string.IsNullOrEmpty(GrantStatus))
            casterUnit.ApplyStatus(GrantStatus, GrantStatusDuration);
        _armedThisCast = true;
        _firstTarget = targets?.Items?.Select(o => TargetingHelpers.ResolveUnit(s, o))
            .FirstOrDefault(u => u != null && u.TeamId != casterUnit.TeamId);
        _firstTile = _firstTarget?.CurrentTile?.Axial;
        s.Log($"[QueuedModifier] Applied +{BonusDamage} dmg to this spell.");
    }

    public override void OnSpellResolved(GameState s, Unit casterUnit, TargetSet targets)
    {
        if (!_armedThisCast || casterUnit != OwnerUnit || AppliesTo <= 0)
            return;
        _armedThisCast = false;
        AppliesTo--;
        if (AppliesTo <= 0)
            TurnsRemaining = 0;

        var item = s.LastResolvedItem;
        if (EchoFraction > 0f && _firstTile is { } from && item?.Ability is CardHalf half)
            Echo(s, casterUnit, half, from);
        if (BothHalves && item?.SourceCard is { } card)
            CastOtherHalf(s, casterUnit, card, item.Ability);
        if (ReturnToHand && item?.SourceCard != null)
            s.ReturnAfterCast.Add(item.SourceCard.InstanceId);

        // Remove the bonus so it does not carry to the next spell
        if (BonusDamage > 0)
            casterUnit.BonusSpellDamage -= BonusDamage;
        if (ExtraDraw > 0)
        {
            casterUnit.DeckData?.Draw(ExtraDraw);
            s.OnDrawCards?.Invoke(casterUnit);
        }
        if (Foresight > 0 && casterUnit.Attunement is FateAttunement fate)
            fate.GainCharges(Foresight);
    }

    private void Echo(GameState s, Unit caster, CardHalf half, Vector2I from)
    {
        if (s.FreeCast == null || s.Grid == null)
            return;
        if (EchoTargets <= 0)
        {
            if (_firstTarget != null && GodotObject.IsInstanceValid(_firstTarget) && _firstTarget.Stats.IsAlive)
                s.FreeCast(caster, half, _firstTarget, EchoFraction);
            return;
        }
        var others = s.UnitsInPlay
            .Where(u => u != null && u != _firstTarget && GodotObject.IsInstanceValid(u) && u.Stats.IsAlive
                        && u.TeamId != caster.TeamId && u.CurrentTile != null
                        && s.Grid.Distance(from, u.CurrentTile.Axial) <= EchoRange)
            .OrderBy(u => s.Grid.Distance(from, u.CurrentTile.Axial))
            .Take(EchoTargets).ToList();
        foreach (var other in others)
        {
            s.FreeCast(caster, half, other, EchoFraction);
            s.Log($"[Echo] {half.Name} also lands on another enemy.");
        }
    }

    private void CastOtherHalf(GameState s, Unit caster, Card card, Ability cast)
    {
        var other = cast == card.TopHalf ? card.BottomHalf : card.TopHalf;
        if (other == null || s.FreeCast == null)
            return;
        int due = Math.Max(0, other.ManaCost - OtherHalfOff);
        if (due > 0 && !caster.TrySpendMana(due))
        {
            s.Log($"[Bind] {other.Name} costs {due} mana and is not cast.");
            return;
        }
        if (s.Mana.ContainsKey(Owner))
            s.Mana[Owner] = caster.Stats.Mana;
        var aim = _firstTarget != null && GodotObject.IsInstanceValid(_firstTarget) ? _firstTarget : null;
        s.Log(s.FreeCast(caster, other, aim, 1f)
            ? $"[Bind] {other.Name} is cast as well."
            : $"[Bind] {other.Name} finds no target.");
    }
}

public sealed class OmniscienceEffect : PersistentEffect
{
    public int ExileOnExpire;
    public Unit OwnerUnit;

    public OmniscienceEffect(int turns, int exileOnExpire, Entity owner, Unit ownerUnit)
    {
        TurnsRemaining = turns;
        ExileOnExpire = exileOnExpire;
        Owner = owner;
        OwnerUnit = ownerUnit;
    }

    /// <summary>The first cards cast under Omniscience, in order (exiled at end of turn).</summary>
    public readonly List<Card> CastCards = new();
    private bool _skippedOwnCast;

    // Ends at the owner's end of turn (EndOfTurn); the tick only sweeps a stale one.
    public override void Tick(GameState s) { TurnsRemaining = 0; }

    public override void OnSpellResolved(GameState s, Unit casterUnit, TargetSet targets)
    {
        if (casterUnit != OwnerUnit || IsExpired)
            return;
        var card = s.LastResolvedItem?.SourceCard;
        // The Omniscience cast itself resolves after this effect is created: not refunded, not counted.
        if (!_skippedOwnCast && IsOmniscienceCard(card))
        {
            _skippedOwnCast = true;
            return;
        }
        if (card != null && CastCards.Count < ExileOnExpire && !CastCards.Contains(card))
            CastCards.Add(card);
        int manaCost = CastModifierHelpers.ReadManaCost(s.LastResolvedItem);
        if (manaCost <= 0)
            return;
        casterUnit.GainMana(manaCost);
        if (s.Mana.ContainsKey(Owner))
            s.Mana[Owner] = casterUnit.Stats.Mana;
        s.Log($"[Omniscience] Refunded {manaCost} mana. The spell was free.");
    }

    private static bool IsOmniscienceCard(Card c) =>
        c != null && new[] { c.TopHalf, c.BottomHalf }.Any(h => h?.Effects != null && h.Effects.Any(IsOmniscienceEffect));

    private static bool IsOmniscienceEffect(IEffect e) =>
        e is OmniscienceLeafEffect || (e?.Children != null && e.Children.Any(IsOmniscienceEffect));

    /// <summary>End of the owner's turn (CombatManager.EndPlayerTurn): discard the hand, then
    /// exile the first <see cref="ExileOnExpire"/> cards cast this turn, wherever they lie.</summary>
    public static void EndOfTurn(GameState s, Unit unit)
    {
        if (s?.ActiveEffects == null || unit == null)
            return;
        foreach (var om in s.ActiveEffects.OfType<OmniscienceEffect>().Where(o => o.OwnerUnit == unit && !o.IsExpired).ToList())
        {
            om.TurnsRemaining = 0;
            var d = unit.DeckData;
            if (d == null)
                continue;
            int discarded = d.Hand.Count;
            foreach (var c in d.Hand.ToList())
                d.Discard(c);
            int exiled = 0;
            foreach (var c in om.CastCards)
            {
                if (d.DiscardPile.Remove(c) || d.Hand.Remove(c) || d.DrawPile.Remove(c) || d.Pages.Remove(c))
                {
                    d.FreeTopPages.Remove(c);
                    d.ExilePile.Add(c);
                    exiled++;
                }
            }
            s.OnDrawCards?.Invoke(unit);
            s.Log($"[Omniscience] Ends. {discarded} card(s) discarded, {exiled} exiled as the price of knowing everything.");
        }
    }
}

public sealed class ArcaneApotheosisAura : PersistentEffect
{
    public int ChargePerSpell;
    public Unit OwnerUnit;
    public bool ReplicateBothHalves, FreeFirstSpell;

    public override int CostReduction(Unit caster) =>
        FreeFirstSpell && caster == OwnerUnit && caster.Attunement is ArcaneAttunement { SpellsCastThisTurn: 0 } ? 99 : 0;

    public ArcaneApotheosisAura(int chargePerSpell, Entity owner, Unit ownerUnit)
    {
        ChargePerSpell = Math.Max(1, chargePerSpell);
        Owner = owner;
        OwnerUnit = ownerUnit;
        TurnsRemaining = int.MaxValue; // never expires, legendary passive
    }

    public override void Tick(GameState s) { /* permanent, intentionally no decrement */ }

    public override void OnSpellCast(GameState s, Unit casterUnit, TargetSet targets)
    {
        if (casterUnit != OwnerUnit)
            return;
        if (casterUnit.Attunement is ArcaneAttunement arc)
        {
            arc.Add(ChargePerSpell);
            s.Log($"[ArcaneApotheosis] +{ChargePerSpell} charge from apotheosis (now {arc.Charge}).");
        }
    }
}

public sealed class BoundCardAura : PersistentEffect
{
    public Card BoundCard;
    public Unit OwnerUnit;

    public BoundCardAura(Card card, int turns, Entity owner, Unit ownerUnit)
    {
        BoundCard = card;
        TurnsRemaining = turns;
        Owner = owner;
        OwnerUnit = ownerUnit;
    }

    public override void Tick(GameState s)
    {
        TurnsRemaining--;
        if (BoundCard?.TopHalf?.Effects == null || OwnerUnit == null)
            return;

        // Auto-cast the bound card's top half against the owner (self-cast; no targeting)
        var selfTargets = new TargetSet();
        if (selfTargets.Items == null)
            selfTargets.Items = new List<object>();
        selfTargets.Items.Add(OwnerUnit);

        foreach (var eff in BoundCard.TopHalf.Effects)
            eff.Resolve(s, Owner, selfTargets, null);

        s.Log($"[BindCard] Bound '{BoundCard.CardName}' auto-casts. ({TurnsRemaining} turn(s) remaining)");
    }
}

/// <summary>See <see cref="ConvergenceLeafEffect"/>.</summary>
public sealed class ConvergenceAura : PersistentEffect
{
    public string Half = "top";
    public int ChargePerTrigger, ChainDepth;
    public Unit OwnerUnit;
    /// <summary>False until the card that made this has finished resolving, so it does not
    /// answer its own cast.</summary>
    private bool _armed;

    public override void Tick(GameState s) { TurnsRemaining--; }

    public override void OnSpellCast(GameState s, Unit casterUnit, TargetSet targets)
    {
        if (casterUnit == OwnerUnit)
            _armed = true;
    }

    public override void OnSpellResolved(GameState s, Unit casterUnit, TargetSet targets)
    {
        if (!_armed || casterUnit != OwnerUnit || s.FreeCast == null)
            return;
        _armed = false;
        var deck = casterUnit.DeckData;
        for (int i = 0; i <= ChainDepth && deck != null; i++)
        {
            if (deck.DrawPile.Count == 0 && deck.DiscardPile.Count > 0)
                deck.Reshuffle();
            if (deck.DrawPile.Count == 0)
                break;
            var card = deck.DrawPile[0];
            deck.DrawPile.RemoveAt(0);
            deck.DiscardPile.Add(card);
            foreach (var half in Pick(card))
                if (half != null && !ReplicateLastSpellLeafEffect.Copies(half))
                    s.Log(s.FreeCast(casterUnit, half, null, 1f)
                        ? $"[Convergence] {half.Name} is cast for free."
                        : $"[Convergence] {half.Name} finds no target.");
            if (ChargePerTrigger > 0 && casterUnit.Attunement is ArcaneAttunement arc)
                arc.Add(ChargePerTrigger);
        }
        s.OnDrawCards?.Invoke(casterUnit);
    }

    private CardHalf[] Pick(Card card) => Half switch
    {
        "both" => new[] { card.TopHalf, card.BottomHalf },
        "costlier" => new[] { (card.BottomHalf?.ManaCost ?? -1) > (card.TopHalf?.ManaCost ?? -1) ? card.BottomHalf : card.TopHalf },
        _ => new[] { card.TopHalf },
    };
}
