using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// AdeptEffects.cs
//
// Purpose:        Breadth (the count of different schools the party
//                 has played cards from this turn) and the effects of
//                 the Adept-only cards: attacks that read it, help for
//                 allies of any school, picks sorted by school, and
//                 the two effects that last the whole fight.
// Layer:          Effects
// Collaborators:  GameStateManager.cs (SchoolsPlayedThisTurn),
//                 CombatManager.cs (records each card as it is cast),
//                 PersistentEffect.cs, ChoiceEffects.cs (SeekEffect),
//                 CardScriptRegistry.Adept.cs (registration),
//                 SchoolAttunementUI.cs (the row of symbols)
// See:            docs/class_identity_adept_v1.md §4
// ============================================================

/// <summary>Breadth: how many different schools the party has played cards from this turn.
/// Fundamentals and Adept cards are one school together.</summary>
public static class Breadth
{
	/// <summary>The count a resolving Adept card reads. Its own school is always in it, so a
	/// damage preview shows what the cast will do.</summary>
	public static int Count(GameState s)
	{
		if (s == null)
			return 1;
		int schools = s.SchoolsPlayedThisTurn.Count;
		return s.SchoolsPlayedThisTurn.Contains(CardSchool.Adept) ? schools : schools + 1;
	}

	/// <summary>The caster's other party members and hired hands. Spirits, constructs and
	/// pieces of the map are not allies on a card face.</summary>
	public static IEnumerable<Unit> Allies(GameState s, Unit caster)
		=> s?.UnitsInPlay == null || caster == null ? Enumerable.Empty<Unit>()
			: s.UnitsInPlay.Where(u => u != null && u != caster && u.Stats.IsAlive && u.CurrentTile != null
				&& u.TeamId == caster.TeamId && u.IsPerson).ToList();

	public static IEnumerable<Unit> AlliesWithin(GameState s, Unit caster, Vector2I at, int range)
		=> Allies(s, caster).Where(u => s.Grid != null && s.Grid.Distance(u.CurrentTile.Axial, at) <= range);

	public static CardSchool SchoolOf(Card card) => card?.TopHalf?.School ?? card?.BottomHalf?.School ?? CardSchool.Adept;

	public static void DrawFor(GameState s, Unit unit, int count)
	{
		if (unit?.DeckData == null || count <= 0)
			return;
		unit.DeckData.Draw(count);
		s.OnDrawCards?.Invoke(unit);
	}

	public static void ShieldFor(Unit unit, int amount)
	{
		if (unit == null || amount <= 0)
			return;
		unit.Stats.Shield += amount;
		unit.RefreshHealthBar();
	}
}

// ── Reading Breadth ─────────────────────────────────────────────────────

/// <summary>True at this much Breadth or more. JSON: { "type": "breadth_at_least", "min": n }</summary>
public sealed class BreadthAtLeastPredicate : IPredicate
{
	public int Min;
	public BreadthAtLeastPredicate(int min) { Min = min; }
	public bool Evaluate(PredicateContext ctx) => Breadth.Count(ctx.Game) >= Min;
}

/// <summary>True when an ally of the caster stands beside the target.
/// JSON: { "type": "ally_by_target" }</summary>
public sealed class AllyByTargetPredicate : IPredicate
{
	public bool Evaluate(PredicateContext ctx)
		=> ShieldAllyByTargetEffect.Beside(ctx.Game, TargetingHelpers.FindCasterUnit(ctx.Game, ctx.Caster), ctx.Targets).Any();
}

/// <summary>Damage that grows with Breadth. JSON: { "type": "damage_per_breadth", "base": n,
/// "per": n, "min": n }</summary>
public sealed class DamagePerBreadthEffect : EffectBase
{
	public int Base, Per, Min;

	private DealDamageEffect Hit(GameState s) => new(Math.Max(Min, Base + Per * Breadth.Count(s)));

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
		=> Hit(s).Resolve(s, caster, targets, snap);

	public override EffectResult ResolveWithResult(PredicateContext ctx) => Hit(ctx.Game).ResolveWithResult(ctx);
}

// ── Helping allies ──────────────────────────────────────────────────────

/// <summary>The most hurt ally beside the target gains shield.
/// JSON: { "type": "shield_ally_by_target", "amount": n }</summary>
public sealed class ShieldAllyByTargetEffect : EffectBase
{
	public int Amount;
	public ShieldAllyByTargetEffect(int amount) { Amount = amount; }

	internal static IEnumerable<Unit> Beside(GameState s, Unit caster, TargetSet targets)
	{
		var at = targets?.Items == null || targets.Items.Count == 0 ? null
			: ResolveTargetUnit(s, targets.Items[0])?.CurrentTile;
		return at == null ? Enumerable.Empty<Unit>() : Breadth.AlliesWithin(s, caster, at.Axial, 1);
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (CombatSim.Active)
			return;
		var ally = Beside(s, FindCasterUnit(s, caster), targets).OrderBy(u => u.Stats.Health).FirstOrDefault();
		Breadth.ShieldFor(ally, Amount);
	}
}

/// <summary>Shield for the caster that grows with the allies nearby.
/// JSON: { "type": "shield_per_ally", "base": n, "per": n, "max": n, "range": n }</summary>
public sealed class ShieldPerAllyEffect : EffectBase
{
	public int Base, Per, Max, Range;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var unit = FindCasterUnit(s, caster);
		if (unit?.CurrentTile == null || CombatSim.Active)
			return;
		int allies = Breadth.AlliesWithin(s, unit, unit.CurrentTile.Axial, Range).Count();
		int shield = Math.Min(Max, Base + Per * allies);
		Breadth.ShieldFor(unit, shield);
		s.Log($"[Quorum] {allies} ally(s) within {Range}: {shield} shield.");
	}
}

/// <summary>Cards, mana, shield and healing for allies. An ally with no deck gains
/// <see cref="NoDeckShield"/> in place of the cards and the mana. With <see cref="ToTarget"/>
/// the targeted ally receives it, otherwise every ally within <see cref="Range"/>.
/// JSON: { "type": "share_with_allies", "to_target": bool, "with_caster": bool, "range": n
/// (left out: any distance), "draw": n, "mana": n, "shield": n, "heal": n, "no_deck_shield": n }</summary>
public sealed class ShareWithAlliesEffect : EffectBase
{
	public bool ToTarget, WithCaster;
	public int Range, Draw, Mana, Shield, Heal, NoDeckShield;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = FindCasterUnit(s, caster);
		if (casterUnit?.CurrentTile == null || CombatSim.Active)
			return;
		var receivers = ToTarget
			? (targets?.Items ?? new List<object>()).Select(o => ResolveTargetUnit(s, o)).Where(u => u != null).ToList()
			: Breadth.AlliesWithin(s, casterUnit, casterUnit.CurrentTile.Axial, Range).ToList();
		if (WithCaster)
			receivers.Insert(0, casterUnit);

		foreach (var unit in receivers)
		{
			int shield = Shield;
			if (unit.DeckData != null)
			{
				unit.GainMana(Mana);
				Breadth.DrawFor(s, unit, Draw);
			}
			else
				shield += NoDeckShield;
			if (Heal > 0)
				unit.Stats.Health = Math.Min(unit.Stats.MaxHealth, unit.Stats.Health + Heal);
			unit.Stats.Shield += shield;
			unit.RefreshHealthBar();
			s.Log($"[Share] {unit.Name}: {(unit.DeckData != null ? $"{Draw} card(s), {Mana} mana, " : "")}{shield} shield, {Heal} HP.");
		}
		if (receivers.Contains(casterUnit))
			s.SyncMana(caster, casterUnit);
	}
}

/// <summary>The targeted ally gains its own school's resource. Grief comes only from loss, so a
/// Necromancer gains shield instead, as does an ally with no resource.
/// JSON: { "type": "tutor_ally", "amount": n, "no_resource_shield": n }</summary>
public sealed class TutorAllyEffect : EffectBase
{
	public int Amount, NoResourceShield;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (CombatSim.Active)
			return;
		foreach (var obj in targets?.Items ?? new List<object>())
			if (ResolveTargetUnit(s, obj) is { } ally && !Teach(ally, Amount))
				Breadth.ShieldFor(ally, NoResourceShield);
	}

	private static bool Teach(Unit ally, int amount)
	{
		switch (ally.Attunement)
		{
			case ElementalAttunement elements:
				elements.GainCharge(elements.HighestElement(), amount);
				return true;
			case ArcaneAttunement arcane:
				arcane.Add(amount);
				return true;
			case WeaveAttunement weave:
				weave.Add(amount);
				return true;
			case FateAttunement fate:
				fate.GainCharges(amount);
				return true;
			case WildingAttunement wilding:
				wilding.GainCharges(amount);
				return true;
			case TinkerAttunement tinker:
				for (int i = 0; i < amount; i++)
					tinker.RegisterConstructDestroyed();   // one more Schematics
				return true;
			default:
				return false;
		}
	}
}

/// <summary>The targeted ally's next cards this turn cost less, and less again when you hold or
/// have played a card of the same school. JSON: { "type": "study_partner", "count": cards,
/// "discount": n, "match_discount": n, "draw_on_match": n }</summary>
public sealed class StudyPartnerEffect : EffectBase
{
	public int Count = 1, Discount = 1, MatchDiscount = 1, DrawOnMatch;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var tutor = FindCasterUnit(s, caster);
		if (tutor == null || CombatSim.Active)
			return;
		foreach (var obj in targets?.Items ?? new List<object>())
			if (ResolveTargetUnit(s, obj) is { } ally)
				s.ActiveEffects.Add(new StudyPartnerPersistentEffect(s, caster, tutor, ally, this));
	}
}

public sealed class StudyPartnerPersistentEffect : PersistentEffect
{
	private readonly Unit _tutor, _ally;
	private readonly HashSet<CardSchool> _tutorPlayed;
	private readonly int _off, _matchOff;
	private int _left, _drawOnMatch;

	public StudyPartnerPersistentEffect(GameState s, Entity owner, Unit tutor, Unit ally, StudyPartnerEffect terms)
	{
		Owner = owner;
		TurnsRemaining = 1;   // "this turn": gone when the next one starts
		_tutor = tutor;
		_ally = ally;
		_left = terms.Count;
		_off = terms.Discount;
		_matchOff = terms.MatchDiscount;
		_drawOnMatch = terms.DrawOnMatch;
		_tutorPlayed = s.CastsThisTurn.Where(c => c.Caster == tutor).Select(c => c.Half.School).ToHashSet();
		_tutorPlayed.Add(CardSchool.Adept);   // the card that made this
	}

	private bool Matches(CardHalf half) => half != null && (_tutorPlayed.Contains(half.School)
		|| (GodotObject.IsInstanceValid(_tutor) && _tutor.DeckData != null
			&& _tutor.DeckData.Hand.Any(c => Breadth.SchoolOf(c) == half.School)));

	public override void Tick(GameState s) => TurnsRemaining--;

	public override int CostReduction(Unit caster, CardHalf half)
		=> caster != _ally || _left <= 0 ? 0 : Matches(half) ? _matchOff : _off;

	public override void OnSpellCast(GameState s, Unit casterUnit, TargetSet targets)
	{
		var half = s.Stack.PeekTop()?.Ability as CardHalf;
		if (casterUnit == _tutor && half != null)
			_tutorPlayed.Add(half.School);
		if (casterUnit != _ally || _left <= 0)
			return;
		if (_drawOnMatch > 0 && Matches(half))
		{
			Breadth.DrawFor(s, _tutor, _drawOnMatch);
			_drawOnMatch = 0;
		}
		if (--_left <= 0)
			TurnsRemaining = 0;
	}
}

// ── Sorting cards by school ─────────────────────────────────────────────

/// <summary>A discount on one card that ends with the turn.</summary>
public sealed class CardDiscountThisTurn : PersistentEffect
{
	private readonly Card _card;
	private readonly int _amount;
	private bool _used;

	private CardDiscountThisTurn(Entity owner, Card card, int amount)
	{
		Owner = owner;
		_card = card;
		_amount = amount;
		TurnsRemaining = 1;
	}

	public static void Give(GameState s, Entity owner, Card card, int amount)
	{
		if (card == null || amount <= 0)
			return;
		s.AddCardDiscount(card, amount);
		s.ActiveEffects.Add(new CardDiscountThisTurn(owner, card, amount));
	}

	public override void Tick(GameState s) => TurnsRemaining--;

	public override void OnSpellCast(GameState s, Unit casterUnit, TargetSet targets)
		=> _used |= s.Stack.PeekTop()?.SourceCard == _card;

	public override void OnExpired(GameState s)
	{
		if (_used || !s.CardCostDeltas.TryGetValue(_card.InstanceId, out int off))
			return;
		if (off > _amount)
			s.CardCostDeltas[_card.InstanceId] = off - _amount;
		else
			s.CardCostDeltas.Remove(_card.InstanceId);
	}
}

/// <summary>Look at the top of the deck and keep one card of each school. Only a school with
/// two or more cards there asks a question.
/// JSON: { "type": "keep_one_per_school", "look": n, "kept_discount": n }</summary>
public sealed class KeepOnePerSchoolEffect : EffectBase
{
	public int Look, KeptDiscount;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var unit = FindCasterUnit(s, caster);
		var deck = unit?.DeckData;
		if (deck == null || CombatSim.Active)
			return;
		if (deck.DrawPile.Count < Look && deck.DiscardPile.Count > 0)
			deck.Reshuffle();
		int look = Math.Min(Look, deck.DrawPile.Count);
		if (look <= 0)
			return;

		var revealed = deck.DrawPile.GetRange(0, look);
		deck.DrawPile.RemoveRange(0, look);          // held out until every school is answered
		var schools = revealed.GroupBy(Breadth.SchoolOf).ToList();
		var kept = schools.Where(g => g.Count() == 1).Select(g => g.First()).ToList();
		var questions = new Queue<IGrouping<CardSchool, Card>>(schools.Where(g => g.Count() > 1));

		void Next(List<Card> chosen)
		{
			if (chosen != null)
				kept.AddRange(chosen);
			if (questions.Count > 0)
			{
				var school = questions.Dequeue();
				s.RequestCardChoice(new CardChoiceRequest
				{
					Title = $"Keep one {school.Key} card",
					Prompt = "The others go to the bottom of your deck. You also keep one card of each other school.",
					Candidates = school.ToList(),
					PickCount = 1,
					Source = "KeepOnePerSchool",
					OnChosen = Next,
				});
				return;
			}
			foreach (var card in revealed)
				(kept.Contains(card) ? deck.Hand : deck.DrawPile).Add(card);
			foreach (var card in kept)
				CardDiscountThisTurn.Give(s, caster, card, KeptDiscount);
			s.OnDrawCards?.Invoke(unit);
			s.Log($"[KeepOnePerSchool] {unit.Name} keeps {string.Join(", ", kept.Select(c => c.CardName))}.");
		}
		Next(null);
	}
}

/// <summary>Mana for each different school among the cards left in hand.
/// JSON: { "type": "mana_per_hand_school", "max": n }</summary>
public sealed class ManaPerHandSchoolEffect : EffectBase
{
	public int Max;
	public ManaPerHandSchoolEffect(int max) { Max = max; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var unit = FindCasterUnit(s, caster);
		if (unit?.DeckData == null || CombatSim.Active)
			return;
		int schools = unit.DeckData.Hand.Where(c => c != s.ResolvingCard).Select(Breadth.SchoolOf).Distinct().Count();
		new ManaGainEffect(Math.Min(Max, schools)).Resolve(s, caster, targets, snap);
	}
}

/// <summary>Shuffles the rest of the hand into the deck and draws that many cards plus more.
/// JSON: { "type": "redraw_hand", "extra": n }</summary>
public sealed class RedrawHandEffect : EffectBase
{
	public int Extra;
	public RedrawHandEffect(int extra) { Extra = extra; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var unit = FindCasterUnit(s, caster);
		var deck = unit?.DeckData;
		if (deck == null || CombatSim.Active)
			return;
		var returned = deck.Hand.Where(c => c != s.ResolvingCard).ToList();
		foreach (var card in returned)
			deck.Hand.Remove(card);
		deck.DrawPile.AddRange(returned);
		deck.Shuffle();
		Breadth.DrawFor(s, unit, returned.Count + Extra);
	}
}

// ── For the rest of the fight ───────────────────────────────────────────

/// <summary>Starts <see cref="RecitalPersistentEffect"/>.
/// JSON: { "type": "recital_of_forms", "discount": n, "shield": n }</summary>
public sealed class RecitalOfFormsEffect : EffectBase
{
	public int Discount = 1, Shield;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (FindCasterUnit(s, caster) is { } unit && !CombatSim.Active)
			s.ActiveEffects.Add(new RecitalPersistentEffect(s, caster, unit, Discount, Shield));
	}
}

/// <summary>The caster's first card of each school each turn costs less, and may give shield.</summary>
public sealed class RecitalPersistentEffect : PersistentEffect
{
	private readonly Unit _unit;
	private readonly int _off, _shield;
	private readonly HashSet<CardSchool> _opened;

	public RecitalPersistentEffect(GameState s, Entity owner, Unit unit, int off, int shield)
	{
		Owner = owner;
		TurnsRemaining = int.MaxValue;
		_unit = unit;
		_off = off;
		_shield = shield;
		_opened = s.CastsThisTurn.Where(c => c.Caster == unit).Select(c => c.Half.School).ToHashSet();
		_opened.Add(CardSchool.Adept);   // the card that made this
	}

	public override void Tick(GameState s) => _opened.Clear();

	public override int CostReduction(Unit caster, CardHalf half)
		=> caster == _unit && half != null && !_opened.Contains(half.School) ? _off : 0;

	public override void OnSpellCast(GameState s, Unit casterUnit, TargetSet targets)
	{
		if (casterUnit == _unit && s.Stack.PeekTop()?.Ability is CardHalf half && _opened.Add(half.School))
			Breadth.ShieldFor(_unit, _shield);
	}
}

/// <summary>What the caster gains the first time each turn that Breadth reaches a number.</summary>
public sealed class BreadthReward
{
	public int At, Draw, Mana, Shield;
}

/// <summary>Starts <see cref="BreadthRewardsPersistentEffect"/>. JSON: { "type": "breadth_rewards",
/// "rewards": [ { "at": n, "draw": n, "mana": n, "shield": n } ] }</summary>
public sealed class BreadthRewardsEffect : EffectBase
{
	public List<BreadthReward> Rewards = new();

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (FindCasterUnit(s, caster) is { } unit && !CombatSim.Active)
			s.ActiveEffects.Add(new BreadthRewardsPersistentEffect(s, caster, unit, Rewards));
	}
}

public sealed class BreadthRewardsPersistentEffect : PersistentEffect
{
	private readonly Unit _unit;
	private readonly List<BreadthReward> _rewards;
	/// <summary>The most Breadth already paid for this turn.</summary>
	private int _reached;

	public BreadthRewardsPersistentEffect(GameState s, Entity owner, Unit unit, List<BreadthReward> rewards)
	{
		Owner = owner;
		TurnsRemaining = int.MaxValue;
		_unit = unit;
		_rewards = rewards;
		_reached = Breadth.Count(s);   // what was reached before this card is not paid for
	}

	public override void Tick(GameState s) => _reached = 0;

	public override void OnSpellCast(GameState s, Unit casterUnit, TargetSet targets)
	{
		int now = s.SchoolsPlayedThisTurn.Count;
		if (now <= _reached || !GodotObject.IsInstanceValid(_unit) || !_unit.Stats.IsAlive)
			return;
		foreach (var reward in _rewards.Where(r => r.At > _reached && r.At <= now))
		{
			Breadth.ShieldFor(_unit, reward.Shield);
			_unit.GainMana(reward.Mana);
			Breadth.DrawFor(s, _unit, reward.Draw);
			s.Log($"[Breadth] {_unit.Name} reached {reward.At}: {reward.Draw} card(s), {reward.Mana} mana, {reward.Shield} shield.");
		}
		_reached = now;
	}
}
