using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// ChronomancerEffects.cs
//
// Purpose:        Chronomancer school effects: foresight, tempo, anchors, phase
//                 tiles, redirects, and temporal persistent effects.
// Layer:          Effects
// Collaborators:  Effect.cs (EffectBase, core leaves),
//                 PersistentEffect.cs (PersistentEffect base),
//                 CardScriptRegistry.Chronomancer.cs (registration)
// Notes:          Extracted from Effect.cs / CompositeEffects.cs /
//                 PersistentEffect.cs. Pure move, no behavior change.
// ============================================================

/// <summary>
/// Adds Foresight charges to the active caster's FateAttunement.
/// JSON: { "type": "gain_foresight", "amount": n }
/// </summary>
public sealed class GainForesightEffect : EffectBase
{
	public int Amount;
	public GainForesightEffect(int amount) { Amount = amount; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit?.Attunement is FateAttunement fate)
		{
			fate.GainCharges(Amount);
			s.Log($"[GainForesight] +{Amount} Foresight (now {fate.Charges}).");
		}
		else
		{
			s.Log("[GainForesight] No FateAttunement on caster. No-op.");
		}
	}
}

/// <summary>
/// Reveals the top <see cref="Look"/> cards of the caster's draw pile and asks the
/// player to keep <see cref="Keep"/> of them. Kept cards go to hand; the rest go to
/// the BOTTOM of the draw pile in the order they were revealed.
///
/// (2026-07-28) This used to draw the top <see cref="Keep"/> cards and log
/// "pending UI", i.e. the card's whole point, the choice, did not exist. It now
/// publishes a <see cref="CardChoiceRequest"/> and finishes in a continuation; see
/// CardChoice.cs for why that is a continuation rather than an await.
///
/// (2026-07-29) <see cref="Discount"/> is implemented: kept cards get a per-card
/// discount via <see cref="GameState.AddCardDiscount"/>, the per-card modifier field
/// the previous version of this comment said did not exist. The discount rides the
/// card INSTANCE (GameState.CardCostDeltas), holds until that copy is cast, and is
/// consumed by the cast (Rules.TryCastWithTargets).
///
/// JSON: { "type": "scry", "look": n, "keep": n, "discount": n }
/// </summary>
public sealed class ScryEffect : EffectBase
{
	public int Look;
	public int Keep;
	public int Discount;

	/// <summary>True = picked cards go to HAND ("draw 1, bottom the rest", the
	/// look/keep/draw cards). False = they go back on TOP of the draw pile ("scry N
	/// and reorder", the count cards). Unpicked cards always go to the bottom, so the
	/// two modes differ only in where the winners land.</summary>
	public bool ToHand;

	public ScryEffect(int look, int keep, int discount, bool toHand = true)
	{
		Look = look;
		Keep = keep;
		Discount = discount;
		ToHand = toHand;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null)
		{ s.Log("[Scry] No active caster. No-op."); return; }

		var deck = casterUnit.DeckData;
		if (deck == null)
		{ s.Log($"[Scry] {casterUnit.Name} has no deck. No-op."); return; }

		// R22: the drag preview replays real effects. A preview that popped a modal
		// would be unusable, and one that MOVED CARDS would corrupt the deck on hover.
		if (CombatSim.Active)
			return;

		// Reveal off the top, reshuffling once if the pile runs dry, the same courtesy
		// Draw() extends, so scrying near the end of a deck is not a dead card.
		if (deck.DrawPile.Count < Look && deck.DiscardPile.Count > 0)
			deck.Reshuffle();

		int look = Math.Min(Look, deck.DrawPile.Count);
		if (look <= 0)
		{ s.Log($"[Scry] {casterUnit.Name}'s deck is empty. Nothing to look at."); return; }

		var revealed = deck.DrawPile.GetRange(0, look);
		deck.DrawPile.RemoveRange(0, look);      // held OUT of the deck until answered

		int keep = Math.Clamp(Keep, 0, look);

		var req = new CardChoiceRequest
		{
			Title = "Scry",
			Prompt = ToHand
				? Discount > 0
					? $"Keep {keep} of {look} (kept cards cost {Discount} less). The rest go to the bottom of your deck."
					: $"Keep {keep} of {look}. The rest go to the bottom of your deck."
				: $"Put {keep} of {look} back on top. The rest go to the bottom.",
			Owner = casterUnit,
			Candidates = revealed,
			PickCount = keep,
			// Reorder mode: putting N back on top in a chosen order IS the decision.
			OrderMatters = !ToHand,
			Source = "Scry",
			OnChosen = chosen =>
			{
				// Unpicked first, to the BOTTOM. Then the picked ones: to hand, or
				// back on TOP in the order the player chose them. Both lists come from
				// `revealed`, so a card can be neither lost nor duplicated whatever
				// the UI hands back.
				foreach (var c in revealed)
					if (c != null && (chosen == null || !chosen.Contains(c)))
						deck.DrawPile.Add(c);

				if (chosen != null)
				{
					if (ToHand)
					{
						foreach (var c in chosen)
							if (c != null)
							{
								deck.Hand.Add(c);
								if (Discount > 0)
									s.AddCardDiscount(c, Discount);
							}
					}
					else
					{
						for (int i = chosen.Count - 1; i >= 0; i--)
							if (chosen[i] != null) deck.DrawPile.Insert(0, chosen[i]);
					}
				}

				s.OnDrawCards?.Invoke(casterUnit);
				string names = chosen == null || chosen.Count == 0
					? "nothing"
					: string.Join(", ", chosen.ConvertAll(c => c?.CardName ?? "a card"));
				s.Log($"[Scry] {casterUnit.Name} {(ToHand ? "keeps" : "puts back on top")} {names} " +
					  (ToHand && Discount > 0 && chosen?.Count > 0 ? $"(each costs {Discount} less) " : "") +
					  $"({look - (chosen?.Count ?? 0)} to the bottom).");
			},
		};

		// Two effects could each want a choice in one resolution. The shared
		// publish-or-queue path (GameState.RequestCardChoice) queues behind whatever
		// is already in the slot.
		s.RequestCardChoice(req);
	}
}

/// <summary>
/// Leaf that spawns a DelayedDamageEffect on GameState.ActiveEffects.
/// JSON: { "type": "delayed_damage", "amount": n, "turns": n }
/// </summary>
public sealed class DelayedDamageLeafEffect : EffectBase
{
	public int DamagePerTick;
	public int Ticks;

	public DelayedDamageLeafEffect(int damagePerTick, int ticks)
	{
		DamagePerTick = damagePerTick;
		Ticks = ticks;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (targets == null || s?.Grid == null)
		{ s?.Log("[DelayedDamage] No targets or grid."); return; }

		s.ActiveEffects ??= new List<PersistentEffect>();

		foreach (var obj in targets.Items)
		{
			Vector2I coord;
			if (obj is TileData td)
				coord = td.Axial;
			else if (obj is Unit u && u.CurrentTile != null)
				coord = u.CurrentTile.Axial;
			else
				continue;

			s.ActiveEffects.Add(new DelayedDamageEffect(coord, DamagePerTick, Ticks, caster)
			{
				Label = s.ResolvingAbilityName,   // shown in the Almanac view
			});
			s.Log($"[DelayedDamage] Scheduled {DamagePerTick}×{Ticks} ticks at {coord}.");
		}
	}
}

/// <summary>
/// Ticks once per turn. Deals DamagePerTick to whatever enemy stands on
/// TargetCoord. Stored in GameState.ActiveEffects.
/// </summary>
public class DelayedDamageEffect : PersistentEffect
{
	public Vector2I TargetCoord;
	public int DamagePerTick;
	/// <summary>The card that made it (Foregone Conclusion), for the Almanac view.</summary>
	public string Label;

	public DelayedDamageEffect(Vector2I coord, int damagePerTick, int ticks, Entity owner)
	{
		TargetCoord = coord;
		DamagePerTick = damagePerTick;
		TurnsRemaining = ticks;
		Owner = owner;
		// Entity can't be cast to Unit directly, so match by name instead
		// _ownerTeamId is set externally via SetOwnerTeam if needed,
		// or resolved at tick time:
	}

	// Remove _ownerTeamId entirely and resolve team at tick time:
	public override void Tick(GameState s)
	{
		if (s?.Grid != null)
		{
			var tile = s.Grid.GetTile(TargetCoord);
			if (tile?.Occupant is Unit target && target.Stats.IsAlive)
			{
				// Find owner's team by name-matching against UnitsInPlay
				var ownerUnit = s.UnitsInPlay?.Find(u => u != null && u.Name == Owner?.Name);
				if (ownerUnit == null || target.TeamId != ownerUnit.TeamId)
				{
					target.ApplyDamage(DamagePerTick);
					s.Log($"[DelayedDamage] {target.Name} takes {DamagePerTick} at {TargetCoord}. " +
						  $"{TurnsRemaining - 1} tick(s) left.");
				}
			}
			else
			{
				s.Log($"[DelayedDamage] No valid target at {TargetCoord}. Tick skipped.");
			}
		}
		TurnsRemaining--;
	}
}

/// <summary>
/// Reveals enemy intents: value and marked tiles, until the enemy plans again.
/// <see cref="Range"/> limits it to enemies within that many tiles of the caster
/// (0 = every enemy). Also logs each enemy's condition, for the Adept cards whose text
/// promises it. (2026-10-03: this used to ONLY log, so Glimpse, Survey, Flare and
/// Arcane Sight revealed nothing on screen.)
/// JSON: { "type": "peek_intent", "range": n }
/// </summary>
public sealed class PeekIntentEffect : EffectBase
{
	public int Range;
	/// <summary>Also reveal each enemy's NEXT intent (Chronomancer lookahead, §2d).</summary>
	public bool Lookahead;
	/// <summary>Keep what was revealed visible for the rest of the fight (Adept reveals).</summary>
	public bool Permanent;
	/// <summary>Only the targeted enemies (Read Ahead), not everyone in range.</summary>
	public bool TargetOnly;
	public PeekIntentEffect(int range = 0, bool lookahead = false, bool permanent = false)
	{
		Range = Math.Max(0, range);
		Lookahead = lookahead;
		Permanent = permanent;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;

		if (s?.UnitsInPlay == null)
			return;

		s.Log("[PeekIntent] Enemy intel:");
		int revealed = 0;
		var only = new HashSet<Unit>();
		if (TargetOnly && targets?.Items != null)
			foreach (var obj in targets.Items)
			{
				var t = ResolveTargetUnit(s, obj);
				if (t != null)
					only.Add(t);
			}
		foreach (var unit in s.UnitsInPlay)
		{
			if (TargetOnly && !only.Contains(unit))
				continue;
			if (unit == null || !unit.Stats.IsAlive)
				continue;
			if (casterUnit != null && unit.TeamId == casterUnit.TeamId)
				continue;
			if (Range > 0 && casterUnit?.CurrentTile != null && unit.CurrentTile != null && s.Grid != null
				&& s.Grid.Distance(casterUnit.CurrentTile.Axial, unit.CurrentTile.Axial) > Range)
				continue;

			if (IntentTime.Reveal(unit, Lookahead, Permanent))
				revealed++;

			var statuses = unit.Stats.StatusEffects.Count > 0
				? string.Join(", ", unit.Stats.StatusEffects.Keys)
				: "none";
			s.Log($"  {unit.Name}: {unit.Stats.Health}/{unit.Stats.MaxHealth}HP " +
				  $"| Unit={unit.DefinitionId} | Status=[{statuses}]");
		}
		s.Log($"[PeekIntent] Revealed {revealed} intent(s){(Range > 0 ? $" within {Range}" : "")}.");
	}
}

/// <summary>
/// Grants a named stat boost for <see cref="Turns"/> turns.
/// Movement: adds directly to MovePoints this turn; registers a cleanup
///   callback on GameState.OnTurnEndCleanups for multi-turn restoration.
/// Action: adds to CurrentActionPoints immediately.
/// Damage: adds to BonusSpellDamage; registers cleanup.
/// JSON: { "type": "temp_buff", "stat": "movement"|"action"|"damage", "amount": n, "turns": n }
/// </summary>
public sealed class TempBuffEffect : EffectBase
{
	public string Stat;
	public int Amount;
	public int Turns;

	public TempBuffEffect(string stat, int amount, int turns)
	{
		Stat = stat;
		Amount = amount;
		Turns = turns;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (targets == null)
			return;

		foreach (var obj in targets.Items)
		{
			// A self-targeted cast carries the caster's Entity, not its Unit.
			var unit = obj is Entity ent ? FindCasterUnit(s, ent) : ResolveTargetUnit(s, obj);
			if (unit == null)
				continue;

			switch (Stat)
			{
				case "movement":
					// Movespeed currency (BonusMoveRange, per-turn, auto-resets in StartTurn).
					// The immediate grant covers this turn; multi-turn buffs re-apply via
					// MovementBuffEffect. No end-of-turn cleanup needed. The reset handles it.
					unit.Stats.BonusMoveRange += Amount;
					unit.RefreshHealthBar();
					s.Log($"[TempBuff] {unit.Name} +{Amount} move range for {Turns} turn(s).");

					if (Turns > 1)
					{
						s.ActiveEffects ??= new List<PersistentEffect>();
						s.ActiveEffects.Add(new MovementBuffEffect(unit, Amount, Turns));
					}
					break;

				case "action":
					unit.CurrentActionPoints += Amount;
					s.Log($"[TempBuff] {unit.Name} +{Amount} action(s) (now {unit.CurrentActionPoints}).");
					// Actions don't roll over, so no cleanup needed (they're consumed or lost at turn end)
					break;

				case "damage":
					unit.BonusSpellDamage += Amount;
					s.Log($"[TempBuff] {unit.Name} +{Amount} spell damage (now {unit.BonusSpellDamage}).");

					int capturedDmg = Amount;
					var capturedDmgUnit = unit;
					int turnsLeft = Math.Max(1, Turns);
					Action wane = null;
					wane = () =>
					{
						if (--turnsLeft > 0)
						{
							s.OnTurnEndCleanups.Add(wane);   // still running: look again next turn's end
							return;
						}
						capturedDmgUnit.BonusSpellDamage =
							Math.Max(0, capturedDmgUnit.BonusSpellDamage - capturedDmg);
					};
					s.OnTurnEndCleanups ??= new List<Action>();
					s.OnTurnEndCleanups.Add(wane);
					break;

				default:
					s.Log($"[TempBuff] Unknown stat '{Stat}'. No-op.");
					break;
			}
		}
	}
}

/// <summary>
/// Modifies mana costs.
///   "self_next"  : your next Count spells this turn cost Amount less, and each gives
///                  Foresight when it lands.
///   "enemy"      : enemy spells cost Amount more this round.
///
/// "self_next" queues a QueuedSpellModifier; "enemy" raises GameState.EnemySpellCostIncrease.
/// JSON: { "type": "cost_modify", "amount": n, "scope": "self_next"|"enemy", "count": n,
///         "foresight": n }
/// </summary>
public sealed class CostModifyEffect : EffectBase
{
	public int Amount;
	public string Scope;
	public int Count = 1;
	public int Foresight;
	/// <summary>Share of its damage at which each spell repeats on its own target.</summary>
	public float Echo;

	public CostModifyEffect(int amount, string scope)
	{
		Amount = amount;
		Scope = scope;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		switch (Scope)
		{
			case "self_next":
				if (CombatSim.Active)
					break;
				(s.ActiveEffects ??= new List<PersistentEffect>()).Add(
					new QueuedSpellModifier(0, 0, Count, null, 0, caster, FindCasterUnit(s, caster)) { ManaOff = Amount, Foresight = Foresight, EchoFraction = Echo });
				s.Log($"[CostModify] The next {Count} spell(s) cost {Amount} less.");
				break;

			case "enemy":
				s.EnemySpellCostIncrease += Amount;
				s.Log($"[CostModify] Enemy spells cost +{Amount} this round.");
				// Reset in StartEnemyTurn (see wiring doc §7).
				break;

			default:
				s.Log($"[CostModify] Unknown scope '{Scope}'. No-op.");
				break;
		}
	}
}

/// <summary>
/// Adds <see cref="Turns"/> postponed-turn tokens to each target enemy.
/// In RunEnemyTurn, before ActEnemyUnit: if PostponedTurns > 0, skip
/// the unit and decrement. See wiring doc §5.
/// JSON: { "type": "postpone", "turns": n }
/// </summary>
public sealed class PostponeEffect : EffectBase
{
	public int Turns;
	public PostponeEffect(int turns) { Turns = turns; }

	/// <summary>Audit alteration #18 (2026-07-29): a unit that is already Delayed
	/// cannot be postponed again until it has taken the loss. Lag + Hinder + Delay
	/// Rune + Drag all feed the same PostponedTurns counter at ~2 mana per stolen
	/// turn with no diminishing returns: an uncapped chain-stun that trivializes
	/// solo bosses. The cap is HERE, not in the card data, so no future postpone
	/// card can reintroduce the loop by accident.</summary>
	internal static bool TryPostpone(GameState s, Unit unit, int turns, string tag)
	{
		if (unit.HasStatus("delayed"))
		{
			s.Log($"[{tag}] {unit.Name} is already Delayed. A unit cannot be postponed again before it pays the turn.");
			return false;
		}
		unit.PostponedTurns += turns;
		unit.ApplyStatus("delayed", turns);
		return true;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		bool hit = false;
		if (targets?.Items != null)
			foreach (var obj in targets.Items)
			{
				var unit = ResolveTargetUnit(s, obj);
				if (unit == null || unit.IsPlayerControlled)
					continue;

				if (!TryPostpone(s, unit, Turns, "Postpone"))
					continue;
				hit = true;
				s.Log($"[Postpone] {unit.Name} postponed {Turns} turn(s) (total: {unit.PostponedTurns}).");
			}

		// (2026-07-29) Self-targeted casts reach here with no enemy in the TargetSet.
		// Riptide's postpone mode is a self-targeted choose_one. Fall back to the
		// nearest living enemy rather than silently doing nothing: "the card did
		// nothing" and "the targeting is wired wrong" must not look identical (U3c).
		if (!hit)
		{
			var me = s.ActiveCasterUnit;
			Unit nearest = null; int best = int.MaxValue;
			if (me?.CurrentTile != null && s.Grid != null && s.UnitsInPlay != null)
				foreach (var u in s.UnitsInPlay)
				{
					if (u == null || !u.Stats.IsAlive || u.IsPlayerControlled)
						continue;
					if (u.CurrentTile == null)
						continue;
					int d = s.Grid.Distance(me.CurrentTile.Axial, u.CurrentTile.Axial);
					if (d < best) { best = d; nearest = u; }
				}
			if (nearest != null)
			{
				if (TryPostpone(s, nearest, Turns, "Postpone"))
					s.Log($"[Postpone] No targeted enemy. Postponed the nearest, {nearest.Name}, {Turns} turn(s).");
			}
			else
				s.Log("[Postpone] No enemy to postpone.");
		}
	}
}

/// <summary>
/// All living enemies skip their next <see cref="Turns"/> turns.
/// Uses the same PostponedTurns mechanism as PostponeEffect but applies
/// to every enemy simultaneously.
/// JSON: { "type": "skip_enemy_turn", "turns": n, "target_only": bool, "with_status": s,
/// "cancel_attack": bool }
/// </summary>
public sealed class SkipEnemyTurnEffect : EffectBase
{
	public int Turns;
	/// <summary>Only the enemies in the target set.</summary>
	public bool TargetOnly;
	/// <summary>Only enemies that still carry this status when the effect resolves.</summary>
	public string WithStatus;
	/// <summary>The attack each one already planned is cancelled too, not only held back.</summary>
	public bool CancelAttack;
	public SkipEnemyTurnEffect(int turns) { Turns = turns; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		var only = TargetOnly && targets?.Items != null
			? targets.Items.Select(o => ResolveTargetUnit(s, o)).Where(u => u != null).ToHashSet()
			: null;

		foreach (var unit in s.UnitsInPlay)
		{
			if (unit == null || !unit.Stats.IsAlive || unit.IsPlayerControlled)
				continue;
			if (casterUnit != null && unit.TeamId == casterUnit.TeamId)
				continue;
			if (only != null && !only.Contains(unit))
				continue;
			if (!string.IsNullOrEmpty(WithStatus) && !unit.HasStatus(WithStatus))
				continue;
			if (CancelAttack && !CombatSim.Active)
				unit.CurrentIntent = null;

			// Same cap as PostponeEffect (#18): already-Delayed units are already
			// losing their turn; banking a second on top is the chain-stun loop.
			if (!PostponeEffect.TryPostpone(s, unit, Turns, "SkipEnemyTurn"))
				continue;
			s.Log($"[SkipEnemyTurn] {unit.Name} skips {Turns} turn(s).");
		}
	}
}

/// <summary>
/// Schedules a child effect to resolve at the end of the player's turn
/// <see cref="Turns"/> rounds from now. Stored in GameState.Almanac.
/// The Almanac is ticked in StartPlayerTurn (see wiring doc §6).
/// JSON: { "type": "schedule", "turns": n, "do": { ...effect... } }
/// </summary>
public sealed class ScheduleLeafEffect : EffectBase
{
	public int Turns;
	public IEffect Child;
	/// <summary>Above 0, it can be fast-forwarded for this much Foresight.</summary>
	public int HurryCost;

	public ScheduleLeafEffect(int turns, IEffect child)
	{
		Turns = turns;
		Child = child;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		s.Almanac ??= new List<AlmanacEntry>();
		s.Almanac.Add(new AlmanacEntry
		{
			TurnsRemaining = Math.Max(0, Turns),
			Child = Child,
			Caster = caster,
			Targets = targets,
			Snapshot = snap,
			CasterUnit = s.ActiveCasterUnit,   // fires as this unit, with maturity (§2c)
			HurryCost = HurryCost,
			// The card's own name, not the effect class: this is what the Almanac
			// list and the tile marker show the player.
			Label = !string.IsNullOrEmpty(s.ResolvingAbilityName) ? s.ResolvingAbilityName : "Scheduled spell"
		});
		s.Log($"[Schedule] Effect scheduled for {Turns} turn(s) from now.");
		if (!CombatSim.Active)
			RegisterManager.Fire("chrono.first_schedule");   // C4
	}
}

/// <summary>
/// Moves the soonest Almanac entry one turn closer to firing.
/// If it was already at 1 (fires next turn), it fires immediately.
/// JSON: { "type": "advance" }
/// </summary>
public sealed class AdvanceEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s.Almanac == null || s.Almanac.Count == 0)
		{
			// A foreseen strike on a tile (Foregone Conclusion, Time Walk) lives in
			// ActiveEffects, not the Almanac: advancing it lands its next strike now.
			var strike = ScheduledStrikes.Soonest(s, caster);
			if (strike != null)
			{
				ScheduledStrikes.FireOne(s, strike, "[Advance]");
				return;
			}
			s.Log("[Advance] Nothing scheduled to advance.");
			return;
		}

		// Find the soonest entry belonging to the caster
		var entry = s.Almanac
			.Where(e => e.Caster == caster)
			.OrderBy(e => e.TurnsRemaining)
			.FirstOrDefault()
			?? s.Almanac.OrderBy(e => e.TurnsRemaining).First();

		entry.TurnsRemaining = Math.Max(0, entry.TurnsRemaining - 1);

		if (entry.IsReady)
		{
			s.Log($"[Advance] Entry reached 0. Firing immediately.");
			s.Almanac.Remove(entry);
			entry.Fire(s);
		}
		else
		{
			s.Log($"[Advance] Entry moved to {entry.TurnsRemaining} turn(s) away.");
		}
	}
}

/// <summary>
/// Resolves the soonest caster Almanac entry immediately.
/// Spends 1 Foresight if the caster has a FateAttunement.
/// JSON: { "type": "fast_forward" }
/// </summary>
public sealed class FastForwardEffect : EffectBase
{
	/// <summary>How many scheduled entries fire, soonest first (99 = all of them).</summary>
	public int Count;
	/// <summary>Foresight spent when at least one entry fires (2026-10-03: was a fixed 1,
	/// which made "resolve one now, gain 1 Foresight" ladders quietly net zero).</summary>
	public int ForesightCost;

	public FastForwardEffect(int count = 1, int foresightCost = 1)
	{
		Count = Math.Max(1, count);
		ForesightCost = Math.Max(0, foresightCost);
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		// 2026-10-03: also fires foreseen strikes on a tile (Foregone Conclusion, Time
		// Walk). Those live in ActiveEffects, so Hasten used to find "nothing scheduled"
		// while the Almanac view plainly listed them.
		int fired = 0;
		while (fired < Count)
		{
			// The caster's own first, soonest first; anyone's as a fallback. A strike's
			// next tick is always the coming turn, so it ranks as 1 turn away.
			var entry = s.Almanac == null || s.Almanac.Count == 0 ? null
				: s.Almanac.Where(e => !e.Hidden)
					.OrderBy(e => e.Caster == caster ? 0 : 1)
					.ThenBy(e => e.TurnsRemaining)
					.FirstOrDefault();
			var strike = ScheduledStrikes.Soonest(s, caster);
			if (entry == null && strike == null)
				break;

			bool takeEntry = entry != null && (strike == null
				|| (entry.Caster == caster ? 0 : 1, entry.TurnsRemaining).CompareTo((strike.Owner == caster ? 0 : 1, 1)) <= 0);
			if (takeEntry)
			{
				s.Log($"[FastForward] {entry.Label ?? "Scheduled spell"} resolves now.");
				s.Almanac.Remove(entry);   // removed first, so an entry that schedules again cannot loop
				entry.Fire(s);
			}
			else
			{
				ScheduledStrikes.FireOne(s, strike, "[FastForward]");
			}
			fired++;
		}

		if (fired == 0)
		{
			s.Log("[FastForward] Nothing scheduled to resolve.");
			return;
		}

		var casterUnit = s.ActiveCasterUnit;
		if (ForesightCost > 0 && casterUnit?.Attunement is FateAttunement fate)
			fate.SpendCharges(ForesightCost);
	}
}

/// <summary>Foreseen strikes on a tile (<see cref="DelayedDamageEffect"/>): the other
/// kind of scheduled spell, kept in GameState.ActiveEffects. Hasten and Advance reach
/// them through here.</summary>
internal static class ScheduledStrikes
{
	public static DelayedDamageEffect Soonest(GameState s, Entity caster) =>
		s?.ActiveEffects?.OfType<DelayedDamageEffect>()
			.Where(d => !d.IsExpired)
			.OrderBy(d => d.Owner == caster ? 0 : 1)
			.FirstOrDefault();

	/// <summary>Lands the strike's next hit now (one tick); removes it once spent.</summary>
	public static void FireOne(GameState s, DelayedDamageEffect dd, string tag)
	{
		s.Log($"{tag} {dd.Label ?? "Foreseen strike"} strikes ({dd.TargetCoord.X}, {dd.TargetCoord.Y}) now.");
		dd.Tick(s);
		if (dd.IsExpired)
			s.ActiveEffects.Remove(dd);
	}
}

/// <summary>
/// Marks the caster's current tile as an anchor for <see cref="Turns"/> turns.
/// Stores the coord on <c>Unit.AnchorCoord</c> and <c>Unit.AnchorTurnsRemaining</c>.
/// The anchor expires in <c>StartPlayerTurn</c> (see wiring doc §8). The unit snaps
/// back with the action bar's Snap Back button (CombatManager.Anchors.cs), which pays
/// the heal / shield / Foresight bonuses; lethal_save catches the first killing hit.
/// JSON: { "type": "set_anchor", "turns": n, "heal": n, "shield": n, "foresight": n,
///         "lethal_save": bool }
/// </summary>
public sealed class SetAnchorEffect : EffectBase
{
	public int Turns;
	public int Heal;
	public int Shield;
	public int Foresight;
	public bool LethalSave;
	public SetAnchorEffect(int turns, int heal = 0, int shield = 0, int foresight = 0, bool lethalSave = false)
	{
		Turns = turns;
		Heal = Math.Max(0, heal);
		Shield = Math.Max(0, shield);
		Foresight = Math.Max(0, foresight);
		LethalSave = lethalSave;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit?.CurrentTile == null)
		{
			s.Log("[SetAnchor] Caster has no tile. No-op.");
			return;
		}

		casterUnit.AnchorCoord = casterUnit.CurrentTile.Axial;
		casterUnit.AnchorTurnsRemaining = Turns;
		casterUnit.AnchorSnapHeal = Heal;
		casterUnit.AnchorSnapShield = Shield;
		casterUnit.AnchorSnapForesight = Foresight;
		casterUnit.AnchorLethalSave = LethalSave;
		s.Log($"[SetAnchor] Anchor set at {casterUnit.AnchorCoord} for {Turns} turn(s).");
	}
}

/// <summary>
/// Teleports the caster to their stored anchor tile.
/// No-ops if no anchor is set or the anchor tile is occupied.
/// JSON: { "type": "teleport_to_anchor" }
/// </summary>
public sealed class TeleportToAnchorEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null || casterUnit.AnchorCoord == null)
		{
			s.Log("[TeleportToAnchor] No anchor set. No-op.");
			return;
		}

		var tile = s.Grid?.GetTile(casterUnit.AnchorCoord.Value);
		if (tile == null || !tile.CanEnter(casterUnit))
		{
			s.Log("[TeleportToAnchor] Anchor tile unavailable.");
			return;
		}

		casterUnit.CurrentTile?.ClearOccupant(casterUnit);
		casterUnit.PlaceOnTile(tile);
		s.Log($"[TeleportToAnchor] {casterUnit.Name} snapped back to {tile.Axial}.");
	}
}

/// <summary>
/// Registers up to <see cref="Count"/> tiles near the target as Phase tiles on
/// GameState.PhaseTiles. The caster may teleport between them for free once per
/// turn. The actual teleport is handled by <see cref="TeleportToPhaseTileEffect"/>.
/// A new network replaces the old one. Tiles: the targeted tile, then the caster's own
/// tile, then empty tiles near the target (farthest first) until Count is reached. Only
/// the caster may Phase Step (action bar, CombatManager.Anchors.cs).
/// JSON: { "type": "create_phase_tiles", "count": n, "turns": n, "step_foresight": n }
/// </summary>
public sealed class CreatePhaseTilesEffect : EffectBase
{
	public int Count;
	public int Turns;
	public int StepForesight;

	public CreatePhaseTilesEffect(int count, int turns, int stepForesight = 0)
	{
		Count = count;
		Turns = turns;
		StepForesight = Math.Max(0, stepForesight);
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.Grid == null)
			return;

		s.PhaseTiles ??= new List<Vector2I>();
		s.PhaseTiles.Clear();
		s.PhaseTileTurnsRemaining = Turns;
		s.PhaseTileOwner = s.ActiveCasterUnit;
		s.PhaseStepForesight = StepForesight;

		// Use the target tiles, or fall back to nearby empty tiles
		int added = 0;
		if (targets?.Items != null)
		{
			foreach (var obj in targets.Items)
			{
				if (added >= Count)
					break;
				Vector2I coord;
				if (obj is TileData td)
					coord = td.Axial;
				else if (obj is Unit u && u.CurrentTile != null)
					coord = u.CurrentTile.Axial;
				else
					continue;

				if (!s.PhaseTiles.Contains(coord))
				{
					s.PhaseTiles.Add(coord);
					added++;
					s.Log($"[PhaseTiles] Added tile {coord}.");
				}
			}
		}

		// Fill the rest: the caster's own tile, then empty tiles near the first one.
		var casterTile = s.ActiveCasterUnit?.CurrentTile;
		if (added < Count && casterTile != null && !s.PhaseTiles.Contains(casterTile.Axial))
		{
			s.PhaseTiles.Add(casterTile.Axial);
			added++;
		}
		if (added < Count)
		{
			Vector2I centre = s.PhaseTiles.Count > 0 ? s.PhaseTiles[0] : casterTile?.Axial ?? default;
			var ring = new List<(int dist, Vector2I at)>();
			var seen = new HashSet<Vector2I> { centre };
			var frontier = new List<Vector2I> { centre };
			for (int d = 1; d <= 2; d++)
			{
				var next = new List<Vector2I>();
				foreach (var f in frontier)
					foreach (var nb in s.Grid.GetNeighbors(f))
						if (seen.Add(nb))
						{
							next.Add(nb);
							var t = s.Grid.GetTile(nb);
							if (t != null && t.IsWalkable && !t.IsBlocked && !t.IsOccupied && !s.PhaseTiles.Contains(nb))
								ring.Add((d, nb));
						}
				frontier = next;
			}
			ring.Sort((a, b) => b.dist.CompareTo(a.dist));   // farthest first: a network should spread
			int need = Count - added;
			int step = Math.Max(1, ring.Count / Math.Max(1, need));
			for (int i = 0; i < ring.Count && added < Count; i += step)
			{
				s.PhaseTiles.Add(ring[i].at);
				added++;
			}
		}

		s.Log($"[PhaseTiles] Network of {s.PhaseTiles.Count} tile(s) active for {Turns} turn(s).");
	}
}

/// <summary>
/// Teleports the caster to a phase tile.
/// Used by the Temporal Anchor and Phase Anchor snap-back mechanics.
/// JSON: { "type": "teleport_to_phase_tile" }
/// </summary>
public sealed class TeleportToPhaseTileEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null || s.PhaseTiles == null || s.PhaseTiles.Count == 0)
		{
			s.Log("[PhaseTile] No phase tiles registered. No-op.");
			return;
		}

		// Find the closest phase tile that isn't the caster's current position
		Vector2I? best = null;
		int bestDist = int.MaxValue;
		foreach (var coord in s.PhaseTiles)
		{
			if (casterUnit.CurrentTile != null && coord == casterUnit.CurrentTile.Axial)
				continue;
			int dist = s.Grid?.Distance(casterUnit.CurrentTile?.Axial ?? coord, coord) ?? 0;
			if (dist < bestDist)
			{ bestDist = dist; best = coord; }
		}

		if (best == null)
		{ s.Log("[PhaseTile] No valid destination."); return; }

		var tile = s.Grid.GetTile(best.Value);
		if (tile == null || !tile.CanEnter(casterUnit))
		{ s.Log("[PhaseTile] Destination blocked."); return; }

		casterUnit.CurrentTile?.ClearOccupant(casterUnit);
		casterUnit.PlaceOnTile(tile);
		s.Log($"[PhaseTile] {casterUnit.Name} teleported to {tile.Axial}.");
	}
}

/// <summary>
/// Directly re-resolves all effects of <c>GameState.LastResolvedItem</c>
/// using the original targets. <see cref="ValueMult"/> is stored on the
/// snapshot. DealDamageEffect reads <c>EffectSnapshot.DamageMultiplier</c>
/// and applies it. See wiring doc §9 for the DealDamageEffect hook.
/// JSON: { "type": "echo_last", "value_mult": f }
/// </summary>
public sealed class EchoLastEffect : EffectBase
{
	public float ValueMult;
	public EchoLastEffect(float valueMult) { ValueMult = valueMult; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var last = s.LastResolvedItem;
		if (last == null)
		{
			s.Log("[EchoLast] No last resolved item. No-op.");
			return;
		}

		// Build a modified snapshot with the value multiplier
		var echoSnap = new EffectSnapshot
		{
			DamageMultiplier = ValueMult,
			// Copy any other fields from the original snapshot as needed
		};

		s.Log($"[EchoLast] Echoing '{last.Ability?.Name}' at {ValueMult * 100f}% value.");
		foreach (var eff in last.Ability.Effects)
			eff.Resolve(s, last.Caster, last.Targets, echoSnap);
	}
}

/// <summary>
/// Re-resolves <c>GameState.LastResolvedItem</c>. When <see cref="Retarget"/>
/// is true, uses the new targets passed into this effect instead of the
/// original. Spends 1 Foresight.
/// JSON: { "type": "rewind_last", "retarget": bool }
/// </summary>
public sealed class RewindLastEffect : EffectBase
{
	public bool Retarget;
	public RewindLastEffect(bool retarget) { Retarget = retarget; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var last = s.LastResolvedItem;
		if (last == null)
		{
			s.Log("[RewindLast] Nothing to rewind. No-op.");
			return;
		}

		if (last.Ability?.Effects != null && last.Ability.Effects.OfType<RewindLastEffect>().Any())
		{
			s.Log("[RewindLast] Last spell contains a rewind. Cannot rewind a rewind. No-op.");
			return;
		}

		var resolveTargets = Retarget ? targets : last.Targets;
		s.Log($"[RewindLast] Rewinding '{last.Ability?.Name}'" +
			  (Retarget ? " with new targets." : " with original targets."));

		foreach (var eff in last.Ability.Effects)
			eff.Resolve(s, last.Caster, resolveTargets, last.Snapshot);

		// Spend 1 Foresight
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit?.Attunement is FateAttunement fate)
			fate.SpendCharges(1);
	}
}

/// <summary>
/// Reverses the order of all items on GameStack. The item that would have
/// resolved last now resolves first. Requires GameStack.Reverse() (see wiring doc §10).
/// JSON: { "type": "reverse_stack" }
/// </summary>
public sealed class ReverseStackEffect : EffectBase
{
	/// <summary>Your own spells and triggers on the stack resolve twice.</summary>
	public bool DoubleOwn;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s.StackCount() == 0)
		{
			s.Log("[ReverseStack] Stack is empty. No-op.");
			return;
		}

		s.Stack.Reverse();
		if (DoubleOwn)
			s.Stack.Double(i => i.Caster == caster);
		s.Log($"[ReverseStack] Stack reversed ({s.StackCount()} item(s)).");
	}
}

/// <summary>
/// Retargets the top enemy spell on the stack.
///   "random_enemy" : picks a random enemy other than the original target.
///   "chosen"       : uses the target the card was aimed at.
///   "decoy"        : redirects to the nearest live decoy.
///
/// Requires GameStack.PeekTop() (see wiring doc §11).
/// JSON: { "type": "redirect", "to": "random_enemy"|"chosen"|"decoy", "all": bool }
/// </summary>
public sealed class RedirectEffect : EffectBase
{
	public string To;
	/// <summary>Every enemy attack on the stack, not only the top one.</summary>
	public bool All;
	private static readonly Random _rng = new();

	public RedirectEffect(string to) { To = to; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var hostile = s.Stack.Items.Where(i => i.Caster != caster).ToList();
		if (hostile.Count == 0)
		{
			s.Log("[Redirect] No enemy attack is on the stack. No-op.");
			return;
		}
		if (!All)
			hostile = hostile.GetRange(0, 1);

		foreach (var item in hostile)
		{
			var newTarget = PickTarget(s, item, targets);
			if (newTarget == null)
			{
				s.Log($"[Redirect] No valid redirect target found (to={To}).");
				continue;
			}
			item.Targets = new TargetSet { Items = new List<object> { newTarget } };
			s.Log($"[Redirect] '{item.Ability?.Name}' redirected to {newTarget.Name}.");
		}
	}

	private Unit PickTarget(GameState s, StackItem item, TargetSet chosen)
	{
		switch (To)
		{
			case "random_enemy":
				{
					var casterUnit = s.ActiveCasterUnit;
					var original = item.Targets?.Items ?? new List<object>();
					var foes = s.UnitsInPlay.Where(u => u != null && u.Stats.IsAlive
						&& (casterUnit == null || u.TeamId != casterUnit.TeamId)).ToList();
					var others = foes.Where(u => !original.Contains(u)).ToList();
					var pool = others.Count > 0 ? others : foes;
					return pool.Count > 0 ? pool[_rng.Next(pool.Count)] : null;
				}
			case "chosen":
				return chosen?.Items?.Select(o => ResolveTargetUnit(s, o)).FirstOrDefault(u => u != null);
			case "decoy":
				return s.UnitsInPlay.FirstOrDefault(u => u != null && u.IsDecoy && u.Stats.IsAlive);
			default:
				return null;
		}
	}
}

/// <summary>
/// Redirects an enemy's current movement/charge target.
/// Sets <c>Unit.RedirectedChargeTile</c> on the target unit.
/// CombatManager's ActSoldier/ActBrute reads this field and moves there
/// instead of toward the player. See wiring doc §12.
/// JSON: { "type": "redirect_charge", "to": "chosen" }
/// </summary>
public sealed class RedirectChargeEffect : EffectBase
{
	public string To;
	public RedirectChargeEffect(string to) { To = to; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		// Find the target enemy unit
		var enemy = targets?.Items?.OfType<Unit>()
			.FirstOrDefault(u => u != null && !u.IsPlayerControlled);

		if (enemy == null)
		{ s.Log("[RedirectCharge] No enemy target. No-op."); return; }

		// Find redirect destination: target tile or random walkable tile
		TileData dest = null;
		switch (To)
		{
			case "chosen":
				dest = targets?.Items?.OfType<TileData>().FirstOrDefault()
					?? targets?.Items?.Skip(1).OfType<Unit>().FirstOrDefault()?.CurrentTile;
				break;
		}

		if (dest != null && dest.CanEnter(enemy))
		{
			enemy.RedirectedChargeTile = dest.Axial;
			s.Log($"[RedirectCharge] {enemy.Name} charge redirected to {dest.Axial}.");
		}
		else
		{
			s.Log("[RedirectCharge] No valid charge destination. No-op.");
		}
	}
}

/// <summary>
/// Sets <c>GameState.RedirectAllTurnsRemaining</c> to <see cref="Turns"/>.
/// CombatManager.FindNearestPlayerUnit checks this flag and returns a random
/// other enemy unit instead of the nearest player unit. See wiring doc §13.
/// JSON: { "type": "redirect_all", "to": "random_enemy"|"chosen", "turns": n }
/// </summary>
public sealed class RedirectAllEffect : EffectBase
{
	public string To;
	public int Turns;

	public RedirectAllEffect(string to, int turns)
	{
		To = to;
		Turns = turns;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		s.RedirectAllTurnsRemaining = Math.Max(s.RedirectAllTurnsRemaining, Turns);
		s.Log($"[RedirectAll] All enemy actions redirected for {Turns} turn(s).");
	}
}

/// <summary>
/// Adds an <see cref="ExtraTurnPersistentEffect"/> to GameState.ActiveEffects.
/// The Chronomancer gets a second turn each round with <see cref="Mana"/> mana
/// and draws <see cref="Draw"/> cards. See wiring doc §14 for the CombatManager hook.
/// JSON: { "type": "extra_turn", "mana": n, "draw": n }
/// </summary>
public sealed class ExtraTurnLeafEffect : EffectBase
{
	public int Mana;
	public int Draw;
	public int Foresight;
	/// <summary>One extra turn, right after this one, instead of one every round.</summary>
	public bool Once;

	public ExtraTurnLeafEffect(int mana, int draw)
	{
		Mana = mana;
		Draw = draw;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		// Only one extra-turn effect at a time
		if (!Once && s.ActiveEffects != null && s.ActiveEffects.OfType<ExtraTurnPersistentEffect>().Any(e => e.Owner == caster && !e.Once))
		{
			s.Log("[ExtraTurn] Already active. No-op.");
			return;
		}

		s.ActiveEffects ??= new List<PersistentEffect>();
		s.ActiveEffects.Add(new ExtraTurnPersistentEffect(Mana, Draw, caster) { Foresight = Foresight, Once = Once });
		s.Log($"[ExtraTurn] Granted: {Mana} mana, draw {Draw} per extra turn.");
	}
}

/// <summary>
/// Spawns a decoy unit on the target tile using <c>GameState.OnSummonRequested</c>.
/// The decoy has <see cref="HP"/> health and expires after <see cref="Turns"/> turns
/// (a DelayedDamage effect kills it). Enemy units within a Redirect Aura's radius
/// must target the decoy instead of player units.
/// JSON: { "type": "summon_decoy", "hp": n, "turns": n }
/// </summary>
public sealed class SummonDecoyLeafEffect : EffectBase
{
	public int HP;
	public int Turns;

	public SummonDecoyLeafEffect(int hp, int turns)
	{
		HP = hp;
		Turns = turns;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s.OnSummonRequested == null)
		{
			s.Log("[SummonDecoy] OnSummonRequested not registered. No-op.");
			return;
		}

		TileData tile = null;
		if (targets?.Items != null)
		{
			foreach (var obj in targets.Items)
			{
				if (obj is TileData td)
				{ tile = td; break; }
				if (obj is Unit u && u.CurrentTile != null)
				{ tile = u.CurrentTile; break; }
			}
		}

		// Fall back to an empty tile adjacent to the caster
		if (tile == null && s.ActiveCasterUnit?.CurrentTile != null && s.Grid != null)
		{
			var casterTile = s.ActiveCasterUnit.CurrentTile;
			foreach (var kvp in s.Grid.Tiles)
			{
				if (s.Grid.Distance(casterTile.Axial, kvp.Key) == 1
					&& kvp.Value != null
					&& !kvp.Value.IsOccupied
					&& kvp.Value.IsWalkable)
				{
					tile = kvp.Value;
					break;
				}
			}
		}

		if (tile == null)
		{ s.Log("[SummonDecoy] No valid tile. No-op."); return; }

		var casterUnit = s.ActiveCasterUnit;
		int teamId = casterUnit?.TeamId ?? 0;

		// Pass HP via a special summon kind; CombatManager.RegisterSummonHandler
		// must handle "decoy" (see wiring doc §15).
		var decoy = s.OnSummonRequested("decoy", tile, teamId);
		if (decoy != null)
		{
			decoy.Stats.MaxHealth = HP;
			decoy.Stats.Health = HP;
			decoy.IsDecoy = true;

			// Schedule the decoy's death after Turns turns
			var killEntry = new AlmanacEntry
			{
				TurnsRemaining = Turns,
				Child = new LethalDamageEffect(decoy),
				Caster = caster,
				Targets = new TargetSet { Items = new List<object> { decoy } },
				Label = "Decoy Expire",
				Hidden = true,   // a timer, not a spell the player scheduled
			};
			s.Almanac ??= new List<AlmanacEntry>();
			s.Almanac.Add(killEntry);

			s.Log($"[SummonDecoy] Spawned {HP}HP decoy at {tile.Axial}. Expires in {Turns} turns.");
		}
	}
}

/// <summary>
/// Kills a specific unit. Used internally to expire decoys.
/// Not registered in the JSON registry.
/// </summary>
public sealed class LethalDamageEffect : EffectBase
{
	private readonly Unit _target;
	public LethalDamageEffect(Unit target) { _target = target; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (_target != null && Godot.GodotObject.IsInstanceValid(_target) && _target.Stats.IsAlive)
		{
			_target.ApplyDamage(_target.Stats.Health);
			s.Log($"[LethalDamage] Decoy {_target.Name} expired.");
		}
	}
}

/// <summary>
/// Spawns a <see cref="RedirectAuraPersistentEffect"/> on GameState.ActiveEffects.
/// While active, enemy single-target actions within Radius must target the
/// nearest live decoy unit instead of player units.
/// JSON: { "type": "redirect_aura", "radius": n, "turns": n }
/// </summary>
public sealed class RedirectAuraLeafEffect : EffectBase
{
	public int Radius;
	public int Turns;

	public RedirectAuraLeafEffect(int radius, int turns)
	{
		Radius = radius;
		Turns = turns;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		var center = casterUnit?.CurrentTile?.Axial ?? new Vector2I(0, 0);

		s.ActiveEffects ??= new List<PersistentEffect>();
		s.ActiveEffects.Add(new RedirectAuraPersistentEffect(Radius, Turns, caster, center));
		s.Log($"[RedirectAura] Active within {Radius} for {Turns} turns.");
	}
}

/// <summary>
/// Spawns a <see cref="TemporalDecayFieldPersistentEffect"/> on GameState.ActiveEffects.
/// JSON: { "type": "temporal_decay_field", "damage": n, "scaling": n, "enemies_only": bool,
/// "ignore_shield": bool, "ramp": n }
/// </summary>
public sealed class TemporalDecayFieldLeafEffect : EffectBase
{
	public int Damage;
	public int Scaling;
	public bool EnemiesOnly;
	/// <summary>Takes HP directly: shield and armor do not stop it.</summary>
	public bool IgnoreShield;
	/// <summary>Added to the decay itself after each turn.</summary>
	public int Ramp;

	public TemporalDecayFieldLeafEffect(int damage, int scaling)
	{
		Damage = damage;
		Scaling = scaling;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		// Only one decay field at a time
		if (s.GetActiveEffect<TemporalDecayFieldPersistentEffect>(caster) != null)
		{
			s.Log("[TemporalDecayField] Already active. No-op.");
			return;
		}

		var casterUnit = s.ActiveCasterUnit;
		var effect = new TemporalDecayFieldPersistentEffect(Damage, Scaling, caster, EnemiesOnly)
		{
			IgnoreShield = IgnoreShield,
			Ramp = Ramp,
		};
		effect.SetOwnerTeamId(casterUnit?.TeamId ?? 0);

		s.ActiveEffects ??= new List<PersistentEffect>();
		s.ActiveEffects.Add(effect);
		s.Log($"[TemporalDecayField] Board-wide decay: {Damage}/turn, scaling +{Scaling}/turn.");
	}
}

/// <summary>
/// For the rest of the fight, each of your turns opens by moving time along: your soonest
/// scheduled spells resolve at once, or, with nothing scheduled, your last spell resolves again.
/// JSON: { "type": "event_control", "events": n, "foresight": n, "retarget": bool,
/// "enemy_turn": bool }
/// </summary>
public sealed class EventControlLeafEffect : EffectBase
{
	/// <summary>Scheduled spells brought forward each time.</summary>
	public int Events = 1;
	/// <summary>Foresight for each event moved.</summary>
	public int Foresight;
	/// <summary>A repeated spell whose target is gone picks a new one.</summary>
	public bool Retarget;
	/// <summary>Also happens as each enemy turn starts.</summary>
	public bool EnemyTurn;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s.HasActiveEffect<EventControlPersistentEffect>(caster))
		{
			s.Log("[EventControl] Already active. No-op.");
			return;
		}

		s.ActiveEffects ??= new List<PersistentEffect>();
		s.ActiveEffects.Add(new EventControlPersistentEffect(caster, FindCasterUnit(s, caster))
		{
			Events = Math.Max(1, Events),
			Foresight = Foresight,
			Retarget = Retarget,
			EnemyTurn = EnemyTurn,
		});
		s.Log("[EventControl] Permanent event control granted.");
	}
}

/// <summary>The running half of <see cref="EventControlLeafEffect"/>.</summary>
public class EventControlPersistentEffect : PersistentEffect
{
	public int Events = 1;
	public int Foresight;
	public bool Retarget, EnemyTurn;
	public Unit OwnerUnit;
	private StackItem _last;

	public EventControlPersistentEffect(Entity owner, Unit ownerUnit)
	{
		TurnsRemaining = 999;
		Owner = owner;
		OwnerUnit = ownerUnit;
	}

	/// <summary>Remembers the owner's last spell. The shared last-resolved item can be an
	/// enemy's or an ally's.</summary>
	public override void OnSpellResolved(GameState s, Unit casterUnit, TargetSet targets)
	{
		var item = s.LastResolvedItem;
		if (casterUnit == OwnerUnit && item?.Ability is CardHalf half
			&& !half.Effects.Any(e => e is EventControlLeafEffect))
			_last = item;
	}

	public override void Tick(GameState s) => Run(s);

	public void OnEnemyTurnStart(GameState s)
	{
		if (EnemyTurn)
			Run(s);
	}

	private void Run(GameState s)
	{
		if (OwnerUnit == null || !GodotObject.IsInstanceValid(OwnerUnit) || !OwnerUnit.Stats.IsAlive)
			return;
		int moved = 0;
		while (moved < Events)
		{
			var entry = Schedules.Mine(s, Owner).FirstOrDefault();
			if (entry == null)
				break;
			s.Log($"[EventControl] Fast-forwarding '{entry.Label}'.");
			s.Almanac.Remove(entry);
			entry.Fire(s);
			moved++;
		}
		if (moved == 0 && _last?.Ability is CardHalf half)
		{
			var victim = _last.Targets?.Items?.OfType<Unit>().FirstOrDefault();
			bool gone = victim != null && (!GodotObject.IsInstanceValid(victim) || !victim.Stats.IsAlive);
			var again = s.LastResolvedItem;
			if (gone && Retarget)
				moved = s.FreeCast != null && s.FreeCast(OwnerUnit, half, null, 1f) ? 1 : 0;
			else if (!gone)
			{
				var prev = s.ActiveCasterUnit;
				s.ActiveCasterUnit = OwnerUnit;
				foreach (var eff in half.Effects)
					eff.Resolve(s, _last.Caster, _last.Targets, _last.Snapshot);
				s.ActiveCasterUnit = prev;
				moved = 1;
			}
			s.LastResolvedItem = again;
			if (moved > 0)
				s.Log($"[EventControl] '{half.Name}' resolves again.");
		}
		if (moved > 0 && Foresight > 0 && OwnerUnit.Attunement is FateAttunement fate)
			fate.GainCharges(Foresight * moved);
	}
}

/// <summary>
/// Board-wide persistent effect. Each tick: deals <see cref="DamagePerTick"/>
/// to every unit on the board (or enemies only when <see cref="EnemiesOnly"/> is set).
/// Also increments <see cref="CurrentScalingBonus"/> by <see cref="ScalingPerTick"/>
/// each turn. The caster's DealDamageEffect reads this via
/// <c>GameState.GetActiveEffect&lt;TemporalDecayFieldPersistentEffect&gt;</c>
/// and adds it to all spell damage.
///
/// Permanent for the fight (TurnsRemaining = 999).
/// Spawned by <see cref="TemporalDecayFieldLeafEffect"/>.
/// </summary>
public class TemporalDecayFieldPersistentEffect : PersistentEffect
{
    public int DamagePerTick;
    public int ScalingPerTick;
    public bool EnemiesOnly;
    public bool IgnoreShield;
    public int Ramp;

    /// <summary>Running total added to all caster spell damage.</summary>
    public int CurrentScalingBonus = 0;

    private int _ownerTeamId = -1;

    public TemporalDecayFieldPersistentEffect(int damage, int scaling,
        Entity owner, bool enemiesOnly = false)
    {
        DamagePerTick = damage;
        ScalingPerTick = scaling;
        Owner = owner;
        EnemiesOnly = enemiesOnly;
        TurnsRemaining = 999; // permanent for this combat
    }

    public void SetOwnerTeamId(int teamId) => _ownerTeamId = teamId;

    public override void Tick(GameState s)
    {
        if (s?.UnitsInPlay == null)
            return;

        foreach (var unit in s.UnitsInPlay.ToList())
        {
            if (unit == null || !unit.Stats.IsAlive)
                continue;
            if (EnemiesOnly && _ownerTeamId >= 0 && unit.TeamId == _ownerTeamId)
                continue;

            if (IgnoreShield)
                unit.LoseHealth(DamagePerTick);
            else
                unit.ApplyDamage(DamagePerTick);
            s.Log($"[TemporalDecay] {unit.Name} takes {DamagePerTick}.");
        }
        DamagePerTick += Ramp;

        CurrentScalingBonus += ScalingPerTick;
        s.Log($"[TemporalDecay] Spell scaling now +{CurrentScalingBonus}.");

        // TurnsRemaining never reaches 0, so the effect persists until combat ends.
        // CombatManager prunes dead-unit effects; this one only expires via
        // combat end or an explicit removal effect.
    }
}

/// <summary>
/// Grants the Chronomancer a second turn each round with limited resources.
/// Stored on <c>GameState.ActiveEffects</c>.
///
/// CombatManager reads <see cref="HasExtraTurn"/> in <c>EndPlayerTurn</c>:
/// if true and the extra turn hasn't fired this round, it runs a second
/// <c>StartPlayerTurn</c> before the enemy acts.
///
/// Set <see cref="ExtraTurnFiredThisRound"/> = true at the top of
/// <c>StartPlayerTurn</c> when entering the extra turn, and reset it
/// at the top of each new round (i.e. before every non-extra StartPlayerTurn).
/// </summary>
public class ExtraTurnPersistentEffect : PersistentEffect
{
    public int ExtraMana;
    public int ExtraDraw;
    public int Foresight;
    public bool Once;

    /// <summary>True during the extra-turn window so CombatManager doesn't loop.</summary>
    public bool ExtraTurnFiredThisRound = false;

    public ExtraTurnPersistentEffect(int mana, int draw, Entity owner)
    {
        ExtraMana = mana;
        ExtraDraw = draw;
        TurnsRemaining = 999;
        Owner = owner;
    }

    public override void Tick(GameState s)
    {
        // Permanent. Never expire.
        // ExtraTurnFiredThisRound is reset by CombatManager each new round.
    }

    /// <summary>True when the extra turn should fire this round.</summary>
    public bool HasExtraTurn => !ExtraTurnFiredThisRound;
}

/// <summary>
/// Aura that forces enemy single-target actions within <see cref="Radius"/>
/// to target the nearest friendly decoy unit instead of their chosen target.
///
/// CombatManager reads this in <c>FindNearestPlayerUnit</c>: if a redirect
/// aura is active and a live decoy exists within <see cref="Radius"/> of the
/// attacker, return the decoy instead of the actual nearest player unit.
///
/// Spawned by <see cref="RedirectAuraLeafEffect"/> alongside a decoy unit.
/// </summary>
public class RedirectAuraPersistentEffect : PersistentEffect
{
    public int Radius;
    public Vector2I AuraCenter; // updated each turn to the owning unit's position

    public RedirectAuraPersistentEffect(int radius, int turns, Entity owner, Vector2I center)
    {
        Radius = radius;
        TurnsRemaining = turns;
        Owner = owner;
        AuraCenter = center;
    }

    public override void Tick(GameState s)
    {
        // Update center to the owner unit's current position (if it moved)
        var ownerUnit = s.UnitsInPlay.Find(u => u != null && u.Name == Owner?.Name);
        if (ownerUnit?.CurrentTile != null)
            AuraCenter = ownerUnit.CurrentTile.Axial;

        TurnsRemaining--;
        s.Log($"[RedirectAura] Active. {TurnsRemaining} turn(s) remaining.");
    }

    /// <summary>
    /// Returns the closest live decoy unit within range of the attacker's position,
    /// or null if none qualifies. Call from CombatManager.FindNearestPlayerUnit.
    /// </summary>
    public Unit FindDecoyTarget(GameState s, Vector2I attackerCoord)
    {
        if (s?.Grid == null)
            return null;

        Unit best = null;
        int bestDist = int.MaxValue;

        foreach (var unit in s.UnitsInPlay)
        {
            if (unit == null || !unit.Stats.IsAlive || !unit.IsDecoy)
                continue;
            if (unit.CurrentTile == null)
                continue;

            int dist = s.Grid.Distance(attackerCoord, unit.CurrentTile.Axial);
            if (dist <= Radius && dist < bestDist)
            {
                bestDist = dist;
                best = unit;
            }
        }

        return best;
    }
}

// (2026-10-03) ManaDebtLeafEffect / ManaDebtPersistentEffect retired: the Overdrawn
// Time Bank replaces mana debt (class_identity_chronomancer_v1 §2b). Borrowed Mana now
// uses lose_foresight (TimeBankEffects.cs).
