using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// NecromancerEffects.cs
//
// Purpose:        Necromancer school effects: spirits, memorials, grief, hallowed
//                 ground, and their persistent auras.
// Layer:          Effects
// Collaborators:  Effect.cs (EffectBase, core leaves),
//                 PersistentEffect.cs (PersistentEffect base),
//                 CardScriptRegistry.Necromancer.cs (registration)
// Notes:          An aura that belongs to a structure or an elder (NecromancyEffect.Anchor)
//                 ends when that body falls. Deaths reach the auras one frame late, through
//                 CombatManager.SettleFallen, when the board is safe to change.
// ============================================================

/// <summary>What a raised spirit does beyond its HP, damage and speed.</summary>
public sealed class SpiritTraits
{
	/// <summary>Memorials left when it falls: the first on its own tile, the rest beside it.</summary>
	public int DeathMemorials;
	public MemorialStrength DeathMemorialStrength = MemorialStrength.Solid;
	/// <summary>Grief its Necromancer gains when it falls.</summary>
	public int DeathGrief;
	/// <summary>Rises again at the start of its Necromancer's next turn.</summary>
	public bool RisesAgain;
	/// <summary>Damage an attacker takes when it strikes this spirit, and how far it is pushed.</summary>
	public int Retaliate, RetaliatePush;
	/// <summary>Enemies adjacent to this spirit deal this much less damage.</summary>
	public int AdjacentWeaken;
	/// <summary>One hit cannot take it from above 1 HP to 0.</summary>
	public bool OneHpPerHit;
	/// <summary>Once a fight, a hit that would destroy it leaves it at 1 HP.</summary>
	public bool LastStand;
	/// <summary>HP regained at the start of its turn.</summary>
	public int Regen;
	/// <summary>Takes no damage.</summary>
	public bool Invulnerable;
}

/// <summary>Raises a spirit from the target memorial and spends the memorial. A kind that is
/// built rather than raised (<see cref="Anywhere"/>: the Ossuary, the Memorial Seat) needs no
/// memorial and spends none.</summary>
public sealed class SummonSpiritEffect : EffectBase
{
	public string UnitKind;
	public int HP, Damage, Speed;
	public bool Anywhere;
	public SpiritTraits Traits;

	public SummonSpiritEffect(string kind, int hp, int damage, int speed)
	{
		UnitKind = kind;
		HP = hp;
		Damage = damage;
		Speed = speed;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		s.LastSpirit = null;
		var casterUnit = s.ActiveCasterUnit;
		foreach (var obj in targets?.Items ?? new List<object>())
		{
			var tile = NecroEffectUtil.TileOf(obj);
			if (tile == null || (!Anywhere && !tile.HasMemorial))
			{
				s.Log("[SummonSpirit] Target tile has no memorial. Cannot summon here.");
				continue;
			}
			RaiseAt(s, casterUnit, tile);
		}
	}

	/// <summary>Raises this spirit at the tile. Shared with a spirit that rises again.</summary>
	public Unit RaiseAt(GameState s, Unit casterUnit, TileData tile)
	{
		var spirit = NecroEffectUtil.SpawnSpirit(s, UnitKind, tile, casterUnit?.TeamId ?? 0,
			HP, Damage, Speed, Anywhere ? null : tile.Memorial?.SourceName, built: Anywhere);
		if (spirit == null)
			return null;
		spirit.Traits = Traits;
		spirit.Summoning = this;
		if (Traits?.Invulnerable == true)
			spirit.IsInvulnerable = true;
		if (Traits?.LastStand == true)
		{
			spirit.IsUndying = true;
			spirit.UndyingReviveHP = 1;
		}
		if (!Anywhere)
			s.Memorials?.ConsumeMemorial(tile);
		return spirit;
	}
}

/// <summary>Raises a spirit from every memorial on the board, or with
/// <see cref="NewOnly"/> from those created this turn, or with <see cref="DeathSites"/>
/// also from every tile a spirit fell on this fight.</summary>
public sealed class SummonSpiritFromAllMemorialsEffect : EffectBase
{
	public string UnitKind;
	public int BaseHP, Damage, Speed;
	/// <summary>Each spirit has 1 more HP per other spirit you control.</summary>
	public bool HpPerSpirit;
	public int AdvanceOnArrive;
	public int BonusDamagePerStrength;
	public bool NewOnly, DeathSites;
	/// <summary>Only memorials this close to the caster.</summary>
	public int Range = 99;
	/// <summary>HP the wounded ally nearest to each spirit regains as it arrives.</summary>
	public int HealOnArrive;

	public SummonSpiritFromAllMemorialsEffect(string kind, int baseHp, int damage, int speed)
	{
		UnitKind = kind;
		BaseHP = baseHp;
		Damage = damage;
		Speed = speed;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null || s.Memorials == null || s.Grid == null)
			return;

		var tiles = NewOnly ? s.Memorials.CreatedSinceLastTick.ToList() : s.Memorials.GetAllMemorials();
		if (Range < 99 && casterUnit.CurrentTile != null)
			tiles.RemoveAll(t => s.Grid.Distance(casterUnit.CurrentTile.Axial, t.Axial) > Range);
		if (DeathSites)
			tiles.AddRange(s.SpiritDeathTiles.Distinct().Select(c => s.Grid.GetTile(c))
				.Where(t => t != null && !t.HasMemorial));

		var risen = new List<Unit>();
		foreach (var tile in tiles)
		{
			bool deathSite = !tile.HasMemorial;
			if (deathSite && !DeathSites)
				continue;
			int hp = HpPerSpirit
				? Math.Max(1, BaseHP + NecroEffectUtil.FriendlySpirits(s, casterUnit).Count)
				: BaseHP;
			int dmg = Damage + (deathSite ? 0 : tile.Memorial.StrengthValue * BonusDamagePerStrength);
			var spirit = NecroEffectUtil.SpawnSpirit(s, UnitKind, tile, casterUnit.TeamId, hp, dmg, Speed,
				deathSite ? "The Fallen" : tile.Memorial.SourceName);
			if (spirit == null)
				continue;
			risen.Add(spirit);
			if (!deathSite)
				s.Memorials.ConsumeMemorial(tile);
		}

		if (AdvanceOnArrive > 0)
			foreach (var spirit in risen)
				NecroEffectUtil.Advance(s, spirit, AdvanceOnArrive);
		if (HealOnArrive > 0)
			foreach (var spirit in risen)
				if (NecroEffectUtil.NearestWoundedAlly(s, casterUnit, spirit.CurrentTile) is { } ally)
					NecroEffectUtil.HealBySpending(s, ally, HealOnArrive, casterUnit.TeamId);
		s.Log($"[SummonFromMemorials] {risen.Count} spirit(s) rise.");
	}
}

/// <summary>
/// Creates a memorial on target tile or caster tile.
/// JSON: { "type": "create_memorial", "strength": "solid" }
/// Strength values: "faint", "solid", "strong"
/// </summary>
public sealed class CreateMemorialEffect : EffectBase
{
	public MemorialStrength Strength;

	public CreateMemorialEffect(MemorialStrength strength = MemorialStrength.Solid)
	{
		Strength = strength;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.Memorials == null)
			return;

		var casterUnit = s.ActiveCasterUnit;
		int ownerTeam = casterUnit?.TeamId ?? 0;
		string casterName = casterUnit?.DisplayName ?? casterUnit?.Name ?? "Unknown";

		// Use target tile if available, otherwise caster tile
		TileData tile = null;
		if (targets?.Items?.Count > 0)
		{
			tile = NecroEffectUtil.TileOf(targets.Items[0]);
		}
		tile ??= casterUnit?.CurrentTile;

		if (tile == null)
			return;

		s.Memorials.CreateMemorial(tile, casterName, false, Strength, ownerTeam);
		s.Log($"[CreateMemorial] {Strength} memorial at {tile.Axial}.");
	}
}

/// <summary>
/// Consumes target memorial, marking it for removal at turn end.
/// JSON: { "type": "consume_memorial" }
/// </summary>
public sealed class ConsumeMemorialEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.Memorials == null)
			return;

		foreach (var obj in targets?.Items ?? new List<object>())
		{
			TileData tile = obj switch
			{
				TileData td => td,
				Unit u => u.CurrentTile,
				_ => null
			};

			if (tile == null || !tile.HasMemorial)
				continue;

			s.Memorials.ConsumeMemorial(tile);
			s.Log($"[ConsumeMemorial] Memorial released at {tile.Axial}.");
		}
	}
}

/// <summary>
/// Consumes a memorial on the target tile, or dismisses a spirit standing on it.
/// JSON: { "type": "consume_memorial_or_dismiss_spirit" }
/// </summary>
public sealed class ConsumeMemorialOrDismissSpiritEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s == null)
			return;

		foreach (var obj in targets?.Items ?? new List<object>())
		{
			TileData tile = obj switch
			{
				TileData td => td,
				Unit u => u.CurrentTile,
				_ => null
			};

			if (tile == null)
				continue;

			// Prefer spirit dismissal if a spirit occupies the tile
			if (tile.Occupant is Unit occupant && occupant.IsSpirit)
			{
				NecroEffectUtil.Dismiss(s, occupant);
				s.Log($"[DismissSpirit] {occupant.Name} dismissed from {tile.Axial}.");
				continue;
			}

			// Fall back to consuming the memorial
			if (tile.HasMemorial && s.Memorials != null)
			{
				s.Memorials.ConsumeMemorial(tile);
				s.Log($"[ConsumeMemorial] Memorial released at {tile.Axial}.");
			}
		}
	}
}

public sealed class GainGriefEffect : EffectBase
{
	public int Amount;
	/// <summary>When this Grief brings on the Flood, your spirits also return to full HP.</summary>
	public bool FloodHealsSpirits;
	public GainGriefEffect(int amount) { Amount = amount; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit?.Attunement is not GriefAttunement grief)
			return;
		bool floods = grief.Charges + Amount >= GriefAttunement.FloodThreshold;
		s.CardPaidGrief = true;
		grief.GainCharges(Amount);
		if (floods && FloodHealsSpirits)
			foreach (var spirit in NecroEffectUtil.FriendlySpirits(s, casterUnit))
			{
				spirit.Stats.Health = spirit.Stats.MaxHealth;
				spirit.RefreshHealthBar();
			}
		s.Log($"[GainGrief] +{Amount} Grief (now {grief.Charges}).");
	}
}

/// <summary>Each of your spirits steps up to <see cref="Tiles"/> toward its nearest enemy. One
/// that starts beside an enemy attacks it instead of moving.</summary>
public sealed class AdvanceAllSpiritsEffect : EffectBase
{
	public int Tiles;
	public bool AttackIfAdjacent;
	/// <summary>A spirit that ends its advance beside an enemy also attacks.</summary>
	public bool GrantAttackIfReached;
	/// <summary>Spirits already beside an enemy stay as they are.</summary>
	public bool OnlyIfNotAdjacent;
	/// <summary>A spirit whose attack destroys an enemy advances this many tiles more.</summary>
	public int AdvanceAgainOnKill;

	public AdvanceAllSpiritsEffect(int tiles, bool attackIfAdjacent = true, bool grantAttackIfReached = false)
	{
		Tiles = tiles;
		AttackIfAdjacent = attackIfAdjacent;
		GrantAttackIfReached = grantAttackIfReached;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null || s.Grid == null)
			return;

		foreach (var spirit in NecroEffectUtil.FriendlySpirits(s, casterUnit))
		{
			if (spirit.CurrentTile == null)
				continue;
			var enemy = NecroEffectUtil.NearestEnemy(s, spirit);
			if (enemy == null)
				continue;

			bool adjacent = s.Grid.Distance(spirit.CurrentTile.Axial, enemy.CurrentTile.Axial) <= 1;
			if (adjacent && OnlyIfNotAdjacent)
				continue;

			bool killed = false;
			if (adjacent && AttackIfAdjacent)
				killed = NecroEffectUtil.SpiritAttack(s, spirit, enemy);
			else if (!adjacent)
			{
				NecroEffectUtil.Advance(s, spirit, Tiles);
				var reached = NecroEffectUtil.NearestEnemy(s, spirit);
				if (GrantAttackIfReached && reached != null && spirit.CurrentTile != null
					&& s.Grid.Distance(spirit.CurrentTile.Axial, reached.CurrentTile.Axial) <= 1)
					killed = NecroEffectUtil.SpiritAttack(s, spirit, reached);
			}
			if (killed && AdvanceAgainOnKill > 0)
				NecroEffectUtil.Advance(s, spirit, AdvanceAgainOnKill);
		}
	}
}

/// <summary>
/// Grants a temporary stat buff to all friendly spirits.
/// JSON: { "type": "buff_all_spirits", "stat": "damage", "amount": n, "duration": 1 }
/// Supported stats: "damage", "armor", "undying"
/// </summary>
public sealed class BuffAllSpiritsEffect : EffectBase
{
	public string Stat;
	public int Amount;
	public int Duration;

	public BuffAllSpiritsEffect(string stat, int amount, int duration = 1)
	{
		Stat = stat;
		Amount = amount;
		Duration = duration;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null)
			return;

		var spirits = s.UnitsInPlay
			.Where(u => u != null && u.IsSpirit && u.Stats.IsAlive && u.SummonerTeamId == casterUnit.TeamId)
			.ToList();

		foreach (var spirit in spirits)
		{
			switch (Stat.ToLower())
			{
				case "damage":
					spirit.AttackDamage += Amount;
					spirit.SpiritDamageBuff += Amount;
					spirit.SpiritDamageBuffTurns = Math.Max(spirit.SpiritDamageBuffTurns, Duration);
					break;
				case "armor":
					spirit.Stats.Armor += Amount;
					spirit.SpiritArmorBuff += Amount;
					break;
				case "undying":
					spirit.IsUndying = true;
					spirit.UndyingTurns = Duration;
					break;
			}
		}

		s.Log($"[BuffAllSpirits] {spirits.Count} spirit(s) buffed: +{Amount} {Stat} for {Duration} turn(s).");
	}
}

/// <summary>
/// Marks all friendly spirits to create a memorial when they score a kill this turn.
/// JSON: { "type": "mark_spirits_memorial_on_kill" }
/// </summary>
public sealed class MarkSpiritsMemorialOnKillEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null)
			return;

		var spirits = s.UnitsInPlay
			.Where(u => u != null && u.IsSpirit && u.Stats.IsAlive && u.SummonerTeamId == casterUnit.TeamId)
			.ToList();

		foreach (var spirit in spirits)
			spirit.CreateMemorialOnKill = true;

		s.Log($"[MarkSpirits] {spirits.Count} spirit(s) will leave memorials on kill.");
	}
}

/// <summary>
/// Grants the caster armor equal to AmountPer × number of memorials on the board.
/// JSON: { "type": "armor_per_memorial", "amount_per": n }
/// </summary>
public sealed class ArmorPerMemorialEffect : EffectBase
{
	public int AmountPer;
	public ArmorPerMemorialEffect(int amountPer) { AmountPer = amountPer; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.Memorials == null)
			return;
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null)
			return;

		int count = s.Memorials.CountMemorials();
		int armor = count * AmountPer;
		if (armor > 0)
		{
			casterUnit.Stats.Armor += armor;
			casterUnit.RefreshHealthBar();
		}
		s.Log($"[ArmorPerMemorial] {count} memorial(s) × {AmountPer} = {armor} armor.");
	}
}

/// <summary>
/// Grants the caster armor equal to AmountPer × current Grief charges.
/// JSON: { "type": "armor_per_grief", "amount_per": n }
/// </summary>
public sealed class ArmorPerGriefEffect : EffectBase
{
	public int AmountPer;
	public ArmorPerGriefEffect(int amountPer) { AmountPer = amountPer; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit?.Attunement is not GriefAttunement grief)
			return;

		int armor = grief.Charges * AmountPer;
		if (armor > 0)
		{
			casterUnit.Stats.Armor += armor;
			casterUnit.RefreshHealthBar();
		}
		s.Log($"[ArmorPerGrief] {grief.Charges} Grief × {AmountPer} = {armor} armor.");
	}
}

/// <summary>Heals the caster for a share of the damage this spell just dealt.</summary>
public sealed class HealFractionOfDamageEffect : EffectBase
{
	public float Fraction;
	public HealFractionOfDamageEffect(float fraction) { Fraction = fraction; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null)
			return;
		int healed = NecroEffectUtil.Heal(s, casterUnit, (int)(s.LastDamageDealt * Fraction), casterUnit.TeamId);
		s.Log($"[HealFraction] Healed {healed} ({Fraction:P0} of {s.LastDamageDealt} damage).");
	}
}

/// <summary>
/// Alias registered as "gain_mana". Delegates to existing ManaGainEffect logic.
/// JSON: { "type": "gain_mana", "amount": n }
/// </summary>
public sealed class GainManaEffect : EffectBase
{
	public int Amount;
	public GainManaEffect(int amount) { Amount = amount; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null)
			return;
		casterUnit.GainMana(Amount);
		if (s.Mana.ContainsKey(caster))
			s.Mana[caster] = casterUnit.Stats.Mana;
		s.Log($"[GainMana] {casterUnit.Name} gains {Amount} mana (now {casterUnit.Stats.Mana}/{casterUnit.Stats.MaxMana}).");
	}
}

/// <summary>Every enemy within <see cref="Range"/> of one of your spirits or of a memorial takes
/// damage, and is Haunted or pushed away from the nearest of them when the card says so. With
/// <see cref="Global"/> it reaches every enemy on the board.</summary>
public sealed class DirgePulseEffect : EffectBase
{
	public int Damage, Push, CollisionDamage, Haunt;
	public int Range = 2;
	public bool Global;
	/// <summary>Damage multiplier for an enemy adjacent to one of your spirits.</summary>
	public int AdjacentSpiritMultiplier = 1;

	public DirgePulseEffect(int damage) { Damage = damage; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Grid == null)
			return;

		var spirits = NecroEffectUtil.FriendlySpirits(s, casterUnit)
			.Where(u => u.CurrentTile != null).Select(u => u.CurrentTile.Axial).ToList();
		var origins = new List<Vector2I>(spirits);
		if (s.Memorials != null)
			origins.AddRange(s.Memorials.GetAllMemorials().Select(t => t.Axial));
		if (origins.Count == 0 && !Global)
		{
			s.Log("[Dirge] No spirits or memorials on board. No effect.");
			return;
		}

		foreach (var enemy in NecroEffectUtil.LivingEnemies(s, casterUnit))
		{
			var at = enemy.CurrentTile.Axial;
			if (!Global && !origins.Any(o => s.Grid.Distance(o, at) <= Range))
				continue;
			int dmg = spirits.Any(o => s.Grid.Distance(o, at) <= 1) ? Damage * AdjacentSpiritMultiplier : Damage;
			enemy.ApplyDamage(dmg);
			s.Log($"[Dirge] {enemy.Name} takes {dmg} from the dirge.");
			if (!enemy.Stats.IsAlive || enemy.CurrentTile == null)
				continue;
			if (Haunt > 0)
				enemy.ApplyStatus("haunted", Haunt);
			if (Push > 0 && origins.Count > 0)
				NecroEffectUtil.PushFrom(s, enemy, origins.OrderBy(o => s.Grid.Distance(o, at)).First(), Push, CollisionDamage);
		}
	}
}

/// <summary>What a hallowed memorial does while it stands.</summary>
public sealed class HallowTerms
{
	/// <summary>Turns it lasts. 99 is the rest of the fight.</summary>
	public int Turns = 99;
	/// <summary>Other memorials this close raise a Spirit at the start of your turn.</summary>
	public int AutoRiseRange;
	/// <summary>This memorial itself raises a Spirit at the start of your next turn.</summary>
	public bool RiseSelf;
	/// <summary>Enemies standing here deal this much less damage.</summary>
	public int EnemyWeaken;
	/// <summary>Damage to enemies on or adjacent to it when it is consumed.</summary>
	public int ConsumeDamage;
	/// <summary>Status an enemy gains when it steps here, and for how many turns.</summary>
	public string EnterStatus;
	public int EnterTurns = 1;
	/// <summary>HP your spirits standing here regain at the start of your turn.</summary>
	public int SpiritRegen;
	/// <summary>Mana you get back when you summon here.</summary>
	public int SummonRefund;
	public int OwnerTeam;
	/// <summary>Set when a card hallows more than one tile at once.</summary>
	public HallowedArea Area;

	public HallowTerms For(int team, HallowedArea area)
	{
		var copy = (HallowTerms)MemberwiseClone();
		copy.OwnerTeam = team;
		copy.Area = area;
		return copy;
	}
}

/// <summary>Ground one card hallowed together. It counts as one memorial.</summary>
public sealed class HallowedArea
{
	public Vector2I Centre;
}

/// <summary>Hallows the target tile, or with <see cref="Radius"/> every tile that close to it
/// (to the caster when nothing is targeted). An area counts as one memorial.</summary>
public sealed class HallowTileEffect : EffectBase
{
	public int Radius;
	public HallowTerms Terms = new();

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Memorials == null || s.Grid == null)
			return;
		var center = (targets?.Items ?? new List<object>()).Select(NecroEffectUtil.TileOf)
			.FirstOrDefault(t => t != null) ?? casterUnit.CurrentTile;
		if (center == null)
			return;

		int count = 0;
		var area = Radius > 0 ? new HallowedArea { Centre = center.Axial } : null;
		foreach (var tile in s.Grid.Tiles.Values.ToList())
		{
			if (s.Grid.Distance(center.Axial, tile.Axial) > Radius)
				continue;
			s.Memorials.HallowTile(tile, Terms.For(casterUnit.TeamId, area));
			count++;
		}
		s.Log($"[Hallow] {count} tile(s) hallowed for {Terms.Turns} turn(s).");
	}
}



/// <summary>Each memorial strikes the enemies adjacent to it, the nearest enemy
/// (<see cref="NearestOnly"/>) or every enemy (<see cref="Global"/>), then is consumed unless
/// <see cref="LeaveMemorial"/>.</summary>
public sealed class MemorialStrikeAllEffect : EffectBase
{
	public int Damage, Push;
	public int Strikes = 1;
	public bool LeaveMemorial, Global, NearestOnly;
	/// <summary>Only memorials this close to the caster strike.</summary>
	public int Range = 99;

	public MemorialStrikeAllEffect(int damage) { Damage = damage; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.CurrentTile == null || s.Memorials == null || s.Grid == null)
			return;

		var memorials = s.Memorials.GetMemorialsInRange(casterUnit.CurrentTile.Axial, Range);
		foreach (var tile in memorials)
		{
			for (int strike = 0; strike < Strikes; strike++)
			{
				var struck = NecroEffectUtil.LivingEnemies(s, casterUnit)
					.OrderBy(e => s.Grid.Distance(tile.Axial, e.CurrentTile.Axial)).ToList();
				if (NearestOnly)
					struck = struck.Take(1).ToList();
				else if (!Global)
					struck = struck.Where(e => s.Grid.Distance(tile.Axial, e.CurrentTile.Axial) <= 1).ToList();

				foreach (var enemy in struck)
				{
					enemy.ApplyDamage(Damage);
					s.Log($"[MemorialStrike] Memorial at {tile.Axial} strikes {enemy.Name} for {Damage}.");
					if (Push > 0 && enemy.Stats.IsAlive && enemy.CurrentTile != null)
						NecroEffectUtil.PushFrom(s, enemy, tile.Axial, Push);
				}
			}
			if (!LeaveMemorial)
				s.Memorials.ConsumeMemorial(tile);
		}
		s.Log($"[MemorialStrikeAll] {memorials.Count} memorial(s) fired.");
	}
}



/// <summary>
/// Spends all (or chosen amount of) Grief charges. Deals DamagePerGrief to all enemies per charge.
/// JSON: { "type": "grief_discharge_damage", "damage_per_grief": n }
/// Optional: "choose_amount": true, "min_spend": 1
/// </summary>
public sealed class GriefDischargeDamageEffect : EffectBase
{
	public int DamagePerGrief;

	public GriefDischargeDamageEffect(int damagePerGrief)
	{
		DamagePerGrief = damagePerGrief;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit?.Attunement is not GriefAttunement grief)
			return;

		int charges = grief.Charges;
		if (charges <= 0)
		{
			s.Log("[GriefDischarge] No Grief to spend.");
			return;
		}

		int totalDamage = charges * DamagePerGrief;
		s.LastGriefSpent = charges;

		// Deal damage to all enemies
		foreach (var unit in NecroEffectUtil.LivingEnemies(s, casterUnit))
			unit.ApplyDamage(totalDamage);

		// Reset grief
		grief.SetChargesDirectly(0);

		s.Log($"[GriefDischarge] Spent {charges} Grief. Dealt {totalDamage} to all enemies.");
	}
}

/// <summary>
/// Applies a status to all friendly spirits.
/// JSON: { "type": "apply_status_to_all_spirits", "status": "undying_turn", "duration": 1 }
/// </summary>
public sealed class ApplyStatusToAllSpiritsEffect : EffectBase
{
	public string Status;
	public int Duration;
	public int ReviveHP;

	public ApplyStatusToAllSpiritsEffect(string status, int duration = 1, int reviveHP = 8)
	{
		Status = status;
		Duration = duration;
		ReviveHP = reviveHP;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null)
			return;

		var spirits = s.UnitsInPlay
			.Where(u => u != null && u.IsSpirit && u.Stats.IsAlive && u.SummonerTeamId == casterUnit.TeamId)
			.ToList();

		foreach (var spirit in spirits)
		{
			switch (Status)
			{
				case "undying_turn":
					spirit.IsUndying = true;
					spirit.UndyingReviveHP = ReviveHP;
					spirit.UndyingTurns = Duration;
					break;
				case "undying_full_restore":
					spirit.IsUndying = true;
					spirit.UndyingFullRestore = true;
					spirit.UndyingTurns = Duration;
					break;
				case "invulnerable":
					spirit.IsInvulnerable = true;
					spirit.InvulnerableTurns = Duration;
					break;
				case "vigil":
					spirit.IsVigil = true;
					spirit.VigilTurns = Duration;
					break;
				default:
					spirit.ApplyStatus(Status, Duration);
					break;
			}
		}

		s.Log($"[StatusAllSpirits] Applied '{Status}' to {spirits.Count} spirit(s).");
	}
}

/// <summary>A spirit a card raises from each memorial it touches.</summary>
public sealed class SpiritStats
{
	public string Unit = "Spirit";
	public int Hp = 8, Damage = 4, Speed = 1;
}

/// <summary>Consumes every memorial within <see cref="Range"/> of the caster. Each one pays
/// mana, cards and Grief, and raises a spirit when the card names one.</summary>
public sealed class ConsumeAllMemorialsEffect : EffectBase
{
	public int Range = 99, ManaPer, DrawPer, GriefPer;
	public bool SpareStrong;
	public SpiritStats SummonPer;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.CurrentTile == null || s.Memorials == null)
			return;

		int consumed = 0;
		foreach (var tile in s.Memorials.GetMemorialsInRange(casterUnit.CurrentTile.Axial, Range))
		{
			if (SummonPer != null)
				NecroEffectUtil.SpawnSpirit(s, SummonPer.Unit, tile, casterUnit.TeamId,
					SummonPer.Hp, SummonPer.Damage, SummonPer.Speed, tile.Memorial.SourceName);
			if (SpareStrong && tile.Memorial.Strength == MemorialStrength.Strong)
			{
				s.Log($"[ConsumeAllMemorials] Strong memorial at {tile.Axial} endures.");
				continue;
			}
			s.Memorials.ConsumeMemorial(tile);
			consumed++;
		}
		if (consumed == 0)
			return;

		casterUnit.GainMana(consumed * ManaPer);
		if (s.Mana.ContainsKey(caster))
			s.Mana[caster] = casterUnit.Stats.Mana;
		if (DrawPer > 0 && casterUnit.DeckData != null)
		{
			casterUnit.DeckData.Draw(consumed * DrawPer);
			s.OnDrawCards?.Invoke(casterUnit);
		}
		if (GriefPer > 0 && casterUnit.Attunement is GriefAttunement grief)
		{
			s.CardPaidGrief = true;
			grief.GainCharges(consumed * GriefPer);
		}
		s.Log($"[ConsumeAllMemorials] Released {consumed} memorial(s): +{consumed * ManaPer} mana, " +
			  $"{consumed * DrawPer} card(s), +{consumed * GriefPer} Grief.");
	}
}

/// <summary>
/// Deals DamagePer × memorial count to all enemies.
/// JSON: { "type": "damage_per_memorial_global", "damage_per": n }
/// </summary>
public sealed class DamagePerMemorialGlobalEffect : EffectBase
{
	public int DamagePer;
	public DamagePerMemorialGlobalEffect(int damagePer) { DamagePer = damagePer; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.Memorials == null)
			return;

		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null)
			return;

		int count = s.Memorials.CountMemorials();
		int damage = count * DamagePer;

		if (damage <= 0)
		{
			s.Log("[DamagePerMemorial] No memorials. No damage.");
			return;
		}

		foreach (var unit in NecroEffectUtil.LivingEnemies(s, casterUnit))
			unit.ApplyDamage(damage);

		s.LastDamageDealt = damage;
		s.Log($"[DamagePerMemorial] {count} memorials × {DamagePer} = {damage} damage to all enemies.");
	}
}

/// <summary>For <see cref="Turns"/> turns the caster cannot drop below 1 HP and pays 1 mana less
/// per spell. Upgrades add Grief each turn and a card whenever one of their spirits falls.</summary>
public sealed class HollowMantleLeafEffect : EffectBase
{
	public int Turns, GriefPerTurn, DrawOnSpiritDeath;

	public HollowMantleLeafEffect(int turns) { Turns = turns; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null)
			return;
		casterUnit.ApplyStatus("immortal", Turns);
		s.ActiveEffects.Add(new HollowMantleEffect
		{
			TurnsRemaining = Turns, Owner = caster, OwnerUnit = casterUnit,
			GriefPerTurn = GriefPerTurn, DrawOnSpiritDeath = DrawOnSpiritDeath
		});
		s.Log($"[HollowMantle] {casterUnit.Name} wears the mantle for {Turns} turns.");
	}
}

public sealed class OpenGateLeafEffect : EffectBase
{
	public int Turns, AdjacentSpiritDamage, MemorialSpellDiscount;
	public bool AllDeaths;

	public OpenGateLeafEffect(int turns) { Turns = turns; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		s.ActiveEffects.Add(new OpenGateEffect
		{
			TurnsRemaining = Turns, Owner = caster, OwnerUnit = s.ActiveCasterUnit,
			AdjacentSpiritDamage = AdjacentSpiritDamage, MemorialSpellDiscount = MemorialSpellDiscount,
			AllDeaths = AllDeaths
		});
		s.Log($"[OpenGate] Gate opened for {Turns} turns.");
	}
}

/// <summary>Binds an aura to the structure this card just placed. It ends when the structure falls.</summary>
public sealed class OssuaryAuraLeafEffect : EffectBase
{
	public int SpiritRegen, SpiritRegenRange, MemorialOnDeathRange, AutoRiseRange, GriefPerTurn;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s.LastSpirit == null)
			return;   // nothing was placed
		s.ActiveEffects.Add(new OssuaryAuraEffect
		{
			TurnsRemaining = 99, Owner = caster, OwnerUnit = s.ActiveCasterUnit, Anchor = s.LastSpirit,
			SpiritRegen = SpiritRegen, SpiritRegenRange = SpiritRegenRange,
			MemorialOnDeathRange = MemorialOnDeathRange, AutoRiseRange = AutoRiseRange, GriefPerTurn = GriefPerTurn
		});
		s.Log($"[OssuaryAura] Active around {s.LastSpirit.Name}.");
	}
}

/// <summary>Binds the Memorial Seat's rules to the seat this card just placed.</summary>
public sealed class MemorialSeatAuraLeafEffect : EffectBase
{
	public int SpiritDamage = 2, SpiritArmor = 2, RegenRange, Regen, DrawPerTurn, DestroyDamage;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s.LastSpirit == null)
			return;   // nothing was placed
		var aura = new MemorialSeatAuraEffect
		{
			TurnsRemaining = 99, Owner = caster, OwnerUnit = s.ActiveCasterUnit, Anchor = s.LastSpirit,
			SpiritDamage = SpiritDamage, SpiritArmor = SpiritArmor, RegenRange = RegenRange, Regen = Regen,
			DrawPerTurn = DrawPerTurn, DestroyDamage = DestroyDamage
		};
		s.ActiveEffects.Add(aura);
		aura.LendArmor(s);
		s.Log("[MemorialSeatAura] Active while the seat stands.");
	}
}

public sealed class HallowedDoubleRiseLeafEffect : EffectBase
{
	public bool EmpowerOnKill;
	public HallowedDoubleRiseLeafEffect(bool empowerOnKill = false) { EmpowerOnKill = empowerOnKill; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		s.ActiveEffects.Add(new HallowedDoubleRiseEffect
		{
			TurnsRemaining = 99, Owner = caster, OwnerUnit = s.ActiveCasterUnit, EmpowerOnKill = EmpowerOnKill
		});
		s.Log("[HallowedDoubleRise] Active. Deaths on hallowed ground raise 2 spirits.");
	}
}

/// <summary>Binds an aura to the elder this card just raised.</summary>
public sealed class ElderAuraLeafEffect : EffectBase
{
	public int SpiritDamage = 2, SpiritArmor, Range = 3;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s.LastSpirit == null)
			return;   // nothing was raised
		var aura = new ElderAuraEffect
		{
			TurnsRemaining = 99, Owner = caster, OwnerUnit = s.ActiveCasterUnit, Anchor = s.LastSpirit,
			SpiritDamage = SpiritDamage, SpiritArmor = SpiritArmor, Range = Range
		};
		s.ActiveEffects.Add(aura);
		aura.LendArmor(s);
		s.Log($"[ElderAura] Spirits within {Range} of {s.LastSpirit.Name} gain +{SpiritDamage} damage.");
	}
}

/// <summary>A lasting Necromancer rule. <see cref="Anchor"/> is the structure or elder that
/// carries it, null when the caster does.</summary>
public abstract class NecromancyEffect : PersistentEffect
{
	public Unit OwnerUnit;
	public Unit Anchor;

	protected int Team => OwnerUnit?.TeamId ?? 0;

	public override void Tick(GameState s)
	{
		TurnsRemaining--;
		if (Anchor != null && !Anchor.Stats.IsAlive && Anchor.Traits?.RisesAgain != true)
			TurnsRemaining = 0;
		if (!IsExpired && s?.Grid != null && (Anchor == null || Anchor.Stats.IsAlive))
			OnTurn(s);
	}

	/// <summary>The start of the owner's turn, while the effect holds.</summary>
	protected virtual void OnTurn(GameState s) { }

	public override void OnUnitDied(GameState s, Unit fallen, TileData tile)
	{
		if (fallen == Anchor && fallen.Traits?.RisesAgain != true)
		{
			TurnsRemaining = 0;
			OnAnchorFell(s);
		}
	}

	protected virtual void OnAnchorFell(GameState s) { }

	/// <summary>Extra attack damage this effect gives the spirit.</summary>
	public virtual int DamageBonus(GameState s, Unit spirit) => 0;

	/// <summary>Armor this effect lends the spirit each turn.</summary>
	public virtual int ArmorBonus(GameState s, Unit spirit) => 0;

	/// <summary>The owner exiled this many cards from their discard pile.</summary>
	public virtual void OnDiscardExiled(GameState s, int count) { }

	/// <summary>Lent armor leaves with the turn (Unit.SpiritArmorBuff), so it is lent again each turn.</summary>
	public void LendArmor(GameState s)
	{
		foreach (var spirit in Spirits(s))
			LendArmor(s, spirit);
	}

	public void LendArmor(GameState s, Unit spirit)
	{
		int armor = ArmorBonus(s, spirit);
		if (armor <= 0)
			return;
		spirit.Stats.Armor += armor;
		spirit.SpiritArmorBuff += armor;
		spirit.RefreshHealthBar();
	}

	protected List<Unit> Spirits(GameState s) => s.UnitsInPlay.Where(u => u != null && u.IsSpirit
		&& u.Stats.IsAlive && u.CurrentTile != null && u.SummonerTeamId == Team).ToList();

	protected bool Near(GameState s, Unit spirit, int range) => Anchor?.CurrentTile != null
		&& spirit.CurrentTile != null && s.Grid.Distance(Anchor.CurrentTile.Axial, spirit.CurrentTile.Axial) <= range;

	protected void HealNear(GameState s, int range, int amount)
	{
		if (amount <= 0)
			return;
		foreach (var spirit in Spirits(s).Where(u => Near(s, u, range)))
			NecroEffectUtil.Heal(s, spirit, amount, Team);
	}

	protected void Draw(GameState s, int count)
	{
		if (count <= 0 || OwnerUnit?.DeckData == null || !OwnerUnit.Stats.IsAlive)
			return;
		OwnerUnit.DeckData.Draw(count);
		s.OnDrawCards?.Invoke(OwnerUnit);
	}

	protected void Mourn(int grief)
	{
		if (grief > 0 && OwnerUnit?.Attunement is GriefAttunement g && OwnerUnit.Stats.IsAlive)
			g.GainCharges(grief);
	}

	/// <summary>True for a death that can raise or leave something: not a spirit, a construct
	/// or a piece of the map.</summary>
	protected static bool WasALife(Unit fallen) =>
		!fallen.IsSpirit && !fallen.IsConstruct && !fallen.IsStructure && !fallen.IsMapObject;
}

public class HollowMantleEffect : NecromancyEffect
{
	public int GriefPerTurn, DrawOnSpiritDeath;

	public override int CostReduction(Unit caster) => caster == OwnerUnit ? 1 : 0;

	protected override void OnTurn(GameState s) => Mourn(GriefPerTurn);

	public override void OnUnitDied(GameState s, Unit fallen, TileData tile)
	{
		if (fallen.IsSpirit && fallen.SummonerTeamId == Team)
			Draw(s, DrawOnSpiritDeath);
	}
}

/// <summary>A spirit that rises again: at the start of the next turn, from the memorial it left
/// or the one nearest to it. It waits while there is none.</summary>
public class RiseAgainEffect : NecromancyEffect
{
	public Unit Fallen;
	public TileData Tile;

	public override void Tick(GameState s)
	{
		var tile = Tile.HasMemorial ? Tile : NecroEffectUtil.NearestMemorial(s, Tile.Axial);
		if (tile == null || Fallen.Summoning == null)
			return;
		var risen = Fallen.Summoning.RaiseAt(s, OwnerUnit, tile);
		if (risen == null)
			return;
		foreach (var bound in s.ActiveEffects.OfType<NecromancyEffect>().Where(e => e.Anchor == Fallen))
			bound.Anchor = risen;
		TurnsRemaining = 0;
		s.Log($"[RiseAgain] {risen.Name} rises again.");
	}
}

public class OpenGateEffect : NecromancyEffect
{
	public int AdjacentSpiritDamage, MemorialSpellDiscount;
	/// <summary>Your own side's dead rise too, not only enemies.</summary>
	public bool AllDeaths;

	public override int CostReduction(Unit caster, CardHalf half) =>
		caster == OwnerUnit && half?.Requirements != null
			&& half.Requirements.Any(r => r.Contains("memorial", StringComparison.OrdinalIgnoreCase))
			? MemorialSpellDiscount : 0;

	protected override void OnTurn(GameState s)
	{
		if (AdjacentSpiritDamage <= 0)
			return;
		var spirits = Spirits(s);
		foreach (var enemy in s.UnitsInPlay.Where(u => u != null && u.Stats.IsAlive && u.CurrentTile != null
			&& !u.IsMapObject && u.TeamId != Team).ToList())
			if (spirits.Any(sp => s.Grid.Distance(sp.CurrentTile.Axial, enemy.CurrentTile.Axial) <= 1))
				enemy.ApplyDamage(AdjacentSpiritDamage);
	}

	public override void OnUnitDied(GameState s, Unit fallen, TileData tile)
	{
		if (!WasALife(fallen) || (fallen.TeamId == Team && !AllDeaths))
			return;
		if (NecroEffectUtil.SpawnSpirit(s, "Spirit", tile, Team, 8, 4, 1, fallen.DisplayName) != null)
			s.Memorials?.ConsumeMemorial(tile);
	}
}

public class OssuaryAuraEffect : NecromancyEffect
{
	public int SpiritRegen, SpiritRegenRange, MemorialOnDeathRange, AutoRiseRange, GriefPerTurn;

	protected override void OnTurn(GameState s)
	{
		HealNear(s, SpiritRegenRange, SpiritRegen);
		Mourn(GriefPerTurn);
		if (AutoRiseRange > 0)
			NecroEffectUtil.RaiseNear(s, Anchor.CurrentTile.Axial, AutoRiseRange, Team);
	}

	public override void OnUnitDied(GameState s, Unit fallen, TileData tile)
	{
		base.OnUnitDied(s, fallen, tile);
		if (fallen != Anchor && fallen.IsSpirit && fallen.SummonerTeamId == Team && Anchor?.CurrentTile != null
			&& s.Grid.Distance(Anchor.CurrentTile.Axial, tile.Axial) <= MemorialOnDeathRange && !tile.HasMemorial)
			s.Memorials.CreateMemorial(tile, fallen.DisplayName, wasAlly: true, MemorialStrength.Solid, Team);
	}
}

public class MemorialSeatAuraEffect : NecromancyEffect
{
	public int SpiritDamage, SpiritArmor, RegenRange, Regen, DrawPerTurn, DestroyDamage;

	public override int DamageBonus(GameState s, Unit spirit) => SpiritDamage;
	public override int ArmorBonus(GameState s, Unit spirit) => spirit == Anchor ? 0 : SpiritArmor;

	protected override void OnTurn(GameState s)
	{
		LendArmor(s);
		HealNear(s, RegenRange, Regen);
		Draw(s, DrawPerTurn);
	}

	protected override void OnAnchorFell(GameState s)
	{
		if (DestroyDamage > 0 && OwnerUnit != null && OwnerUnit.Stats.IsAlive)
		{
			s.Log($"[MemorialSeat] The seat is destroyed. {OwnerUnit.Name} takes {DestroyDamage} damage.");
			OwnerUnit.ApplyDamage(DestroyDamage);
		}
	}
}

public class HallowedDoubleRiseEffect : NecromancyEffect
{
	/// <summary>Each enemy that dies on hallowed ground gives your spirits +1 damage for the fight.</summary>
	public bool EmpowerOnKill;

	public override void OnUnitDied(GameState s, Unit fallen, TileData tile)
	{
		if (!WasALife(fallen) || !tile.IsHallowed)
			return;
		for (int i = 0; i < 2; i++)
			NecroEffectUtil.SpawnSpirit(s, "Spirit", tile, Team, 8, 4, 1, fallen.DisplayName);
		if (EmpowerOnKill && fallen.TeamId != Team)
			foreach (var spirit in Spirits(s))
				spirit.AttackDamage += spirit.AttackDamage > 0 ? 1 : 0;
	}
}

public class ElderAuraEffect : NecromancyEffect
{
	public int SpiritDamage, SpiritArmor, Range;

	private bool Covers(GameState s, Unit spirit) => spirit != Anchor && Near(s, spirit, Range);
	public override int DamageBonus(GameState s, Unit spirit) => Covers(s, spirit) ? SpiritDamage : 0;
	public override int ArmorBonus(GameState s, Unit spirit) => Covers(s, spirit) ? SpiritArmor : 0;
	protected override void OnTurn(GameState s) => LendArmor(s);
}

// ════════════════════════════════════════════════════════════════════════════
// Formerly-placeholder effects (implemented from card text; see
// CardScriptRegistry.Necromancer.cs for the JSON contracts)
// ════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Trade Places: the caster swaps positions with a targeted friendly spirit.
/// Both tiles are vacated before re-placement so PlaceOnTile's occupancy guard
/// passes; entering the new tiles triggers the normal on-enter hooks.
/// JSON: { "type": "swap_with_spirit" }
/// </summary>
public sealed class SwapWithSpiritEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.CurrentTile == null)
			return;

		Unit spirit = null;
		if (targets?.Items != null)
		{
			foreach (var o in targets.Items)
			{
				var u = ResolveTargetUnit(s, o);
				if (u != null && u.IsSpirit && u.Stats.IsAlive
					&& u.SummonerTeamId == casterUnit.TeamId)
				{ spirit = u; break; }
			}
		}

		if (spirit?.CurrentTile == null)
		{
			s.Log("[TradePlaces] No friendly spirit targeted.");
			return;
		}

		var casterTile = casterUnit.CurrentTile;
		var spiritTile = spirit.CurrentTile;

		casterTile.ClearOccupant(casterUnit);
		spiritTile.ClearOccupant(spirit);
		casterUnit.PlaceOnTile(spiritTile);
		spirit.PlaceOnTile(casterTile);

		s.Log($"[TradePlaces] {casterUnit.Name} swaps with {spirit.Name}.");
	}
}

/// <summary>Moves each memorial within range 1 tile toward the caster. Two that meet raise one
/// spirit; with <see cref="Remainder"/> the ones left alone raise a spirit each.</summary>
public sealed class PullMemorialsAndMergeEffect : EffectBase
{
	public int Range = 3;
	public SpiritStats Merge = new();
	/// <summary>+2 HP and +1 damage per point of combined memorial strength.</summary>
	public bool ScaleWithStrength;
	public SpiritStats Remainder;
	public int AdvanceOnArrive;

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.CurrentTile == null || s.Memorials == null || s.Grid == null)
			return;

		var center = casterUnit.CurrentTile.Axial;
		int merges = 0, moves = 0;
		foreach (var tile in s.Memorials.GetMemorialsInRange(center, Range)
			.OrderBy(t => s.Grid.Distance(center, t.Axial)).ToList())
		{
			int dist = s.Grid.Distance(center, tile.Axial);
			if (!tile.HasMemorial || dist <= 1 || tile.Memorial.Area != null)
				continue;   // merged away this cast, already beside the caster, or ground

			var best = s.Grid.GetNeighbors(tile.Axial).Select(n => s.Grid.GetTile(n))
				.Where(n => n != null && !n.IsBlocked && s.Grid.Distance(center, n.Axial) < dist)
				.OrderByDescending(n => n.HasMemorial && n.Memorial.Area == null).FirstOrDefault();
			if (best == null)
				continue;
			if (!best.HasMemorial || best.Memorial.Area != null)
			{
				if (s.Memorials.MoveMemorial(tile, best))
					moves++;
				continue;
			}

			int combined = tile.Memorial.StrengthValue + best.Memorial.StrengthValue;
			var merged = NecroEffectUtil.SpawnSpirit(s, Merge.Unit, best, casterUnit.TeamId,
				Merge.Hp + (ScaleWithStrength ? 2 * combined : 0),
				Merge.Damage + (ScaleWithStrength ? combined : 0), Merge.Speed);
			if (merged == null)
				continue;
			s.Memorials.RemoveMemorial(tile);
			s.Memorials.RemoveMemorial(best);
			merges++;
			if (AdvanceOnArrive > 0)
				NecroEffectUtil.Advance(s, merged, AdvanceOnArrive);
		}

		if (Remainder != null)
			foreach (var tile in s.Memorials.GetMemorialsInRange(center, Range))
				if (NecroEffectUtil.SpawnSpirit(s, Remainder.Unit, tile, casterUnit.TeamId,
					Remainder.Hp, Remainder.Damage, Remainder.Speed, tile.Memorial.SourceName) != null)
					s.Memorials.RemoveMemorial(tile);

		s.Log($"[Congregation] {moves} memorial(s) drawn in, {merges} merge(s).");
	}
}

/// <summary>
/// One Last Push: friendly spirits that kill an enemy this turn draw the caster
/// cards. Consumed by the spirit attack in AdvanceAllSpiritsEffect; reset at end
/// of player turn.
/// JSON: { "type": "mark_spirits_draw_on_kill", "count": 1 }
/// </summary>
public sealed class MarkSpiritsDrawOnKillEffect : EffectBase
{
	public int Count;
	public MarkSpiritsDrawOnKillEffect(int count) { Count = count; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null)
			return;

		int marked = 0;
		foreach (var u in s.UnitsInPlay)
		{
			if (u != null && u.IsSpirit && u.Stats.IsAlive
				&& u.SummonerTeamId == casterUnit.TeamId)
			{
				u.DrawOnKillCount = Count;
				marked++;
			}
		}
		s.Log($"[MarkSpirits] {marked} spirit(s) will draw {Count} card(s) on kill.");
	}
}

/// <summary>
/// The Weight We Carry: grants the caster shield equal to AmountPer × memorials
/// on the board. Shield variant of ArmorPerMemorialEffect.
/// JSON: { "type": "shield_per_memorial", "amount_per": 1 }
/// </summary>
public sealed class ShieldPerMemorialEffect : EffectBase
{
	public int AmountPer;
	/// <summary>Only memorials this close to the caster count.</summary>
	public int Range = 99;
	public int Max = 99;
	public ShieldPerMemorialEffect(int amountPer) { AmountPer = amountPer; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.Memorials == null)
			return;
		var casterUnit = s.ActiveCasterUnit;
		if (casterUnit == null)
			return;

		int count = Range >= 99 || casterUnit.CurrentTile == null ? s.Memorials.CountMemorials()
			: s.Memorials.GetMemorialsInRange(casterUnit.CurrentTile.Axial, Range).Count;
		int shield = Math.Min(Max, count * AmountPer);
		if (shield > 0)
		{
			casterUnit.Stats.Shield += shield;
			casterUnit.RefreshHealthBar();
		}
		s.Log($"[ShieldPerMemorial] {count} memorial(s) × {AmountPer} = {shield} shield.");
	}
}

/// <summary>
/// The Flood Within / Flood of Grief: forces the Grief Flood immediately.
/// OnFloodTriggered fires (refreshing all spirits via CombatManager) and Grief
/// resets to 0.
/// JSON: { "type": "trigger_flood" }
/// </summary>
public sealed class TriggerFloodEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.ActiveCasterUnit?.Attunement is not GriefAttunement grief)
		{
			s?.Log("[Flood] Caster has no Grief attunement.");
			return;
		}
		s.Log("[Flood] The grief crests, and the Flood breaks.");
		grief.ForceFlood();
	}
}

// ════════════════════════════════════════════════════════════════════════════
// Upgrade-tier backlog implementations (2026-07-06). JSON contracts and
// registrations are in CardScriptRegistry.Necromancer.cs.
// ════════════════════════════════════════════════════════════════════════════

internal static class NecroEffectUtil
{
	/// <summary>The tile a target means: itself, a unit's tile, or the tile a dead unit fell on.</summary>
	public static TileData TileOf(object target) => target switch
	{
		TileData td => td,
		Unit u => u.CurrentTile ?? u.FellOn,
		_ => null
	};

	public static TileData NearestMemorial(GameState s, Vector2I from, HashSet<TileData> exclude = null, int maxRange = int.MaxValue)
	{
		if (s?.Memorials == null || s.Grid == null)
			return null;
		TileData best = null;
		int bestDist = int.MaxValue;
		foreach (var tile in s.Memorials.GetAllMemorials())
		{
			if (exclude != null && exclude.Contains(tile))
				continue;
			int d = s.Grid.Distance(from, tile.Axial);
			if (d <= maxRange && d < bestDist)
			{ bestDist = d; best = tile; }
		}
		return best;
	}

	public static Unit NearestEnemy(GameState s, Unit from) => from?.CurrentTile == null ? null
		: LivingEnemies(s, from).OrderBy(e => s.Grid.Distance(from.CurrentTile.Axial, e.CurrentTile.Axial)).FirstOrDefault();

	/// <summary>Steps the unit up to <paramref name="steps"/> tiles closer to the anchor, going
	/// round what blocks the straight line when a closer free tile exists. A drag is forced
	/// movement: an anchored unit holds, and memorials it crosses stir.</summary>
	public static int StepToward(GameState s, Unit unit, Vector2I anchor, int steps, bool dragged)
	{
		if (dragged && ForcedMove.IsAnchored(unit))
			return 0;
		var ctx = new MoveContext(s.Grid);
		int moved = 0;
		for (int i = 0; i < steps && unit.CurrentTile != null && unit.Stats.IsAlive && !ctx.HaltForced; i++)
		{
			var current = unit.CurrentTile;
			int bestDist = s.Grid.Distance(anchor, current.Axial);
			TileData best = null;
			foreach (var n in s.Grid.GetNeighbors(current.Axial))
			{
				var td = s.Grid.GetTile(n);
				if (td == null || !td.CanEnter(unit) || td.Height - current.Height >= 2)
					continue;
				int d = s.Grid.Distance(anchor, n);
				if (d < bestDist)
				{ bestDist = d; best = td; }
			}
			if (best == null)
				break;
			unit.PlaceOnTile(best, dragged ? MovementKind.Forced : MovementKind.Walked, ctx);
			moved++;
		}
		return moved;
	}

	/// <summary>Shoves an enemy straight away from a tile.</summary>
	public static void PushFrom(GameState s, Unit victim, Vector2I origin, int tiles, int collision = 0)
	{
		if (victim?.CurrentTile == null || s?.Grid == null)
			return;
		// Standing on the very tile: shove it away from the caster instead.
		var dir = ForcedMove.StepAwayFrom(s.Grid, origin, victim.CurrentTile.Axial);
		if (dir == Vector2I.Zero && s.ActiveCasterUnit?.CurrentTile != null)
			dir = ForcedMove.StepAwayFrom(s.Grid, s.ActiveCasterUnit.CurrentTile.Axial, victim.CurrentTile.Axial);
		ForcedMove.Push(s.Grid, victim, dir, tiles, collision, null, s.Log);
	}

	/// <summary>A spirit walks toward its nearest enemy and stops beside it.</summary>
	public static void Advance(GameState s, Unit spirit, int tiles)
	{
		var enemy = NearestEnemy(s, spirit);
		if (enemy == null || spirit.Stats.BaseSpeed <= 0 || !spirit.CanMoveByCard)
			return;
		int moved = StepToward(s, spirit, enemy.CurrentTile.Axial, tiles, dragged: false);
		s.Log($"[AdvanceSpirits] {spirit.Name} advances {moved} toward {enemy.Name}.");
	}

	/// <summary>A free spirit attack. True when it destroys the enemy.</summary>
	public static bool SpiritAttack(GameState s, Unit spirit, Unit enemy) => SpiritAttack(s, spirit, enemy, out _);

	public static bool SpiritAttack(GameState s, Unit spirit, Unit enemy, out bool hit)
	{
		hit = false;
		if (spirit.AttackDamage <= 0)
			return false;
		int dmg = spirit.ModifyOutgoingAttackDamage(spirit.AttackDamage);
		if (dmg <= 0)
		{
			s.Log($"[AdvanceSpirits] {spirit.Name}'s attack misses {enemy.Name}.");
			return false;
		}
		hit = true;
		enemy.ApplyDamage(dmg, spirit);
		s.Log($"[AdvanceSpirits] {spirit.Name} attacks {enemy.Name} for {dmg}.");
		if (spirit.TeamId == 0 && enemy.TeamId != 0)
			CombatManager.NoteMoment("necro.spirit_strikes");   // a checklist's spirit step
		return !enemy.Stats.IsAlive;
	}

	/// <summary>Shared spirit spawn: raises the kind at <paramref name="tile"/>, or on a free
	/// tile beside it when it is occupied, with the given stats. A structure that is
	/// <paramref name="built"/> gains no HP from Grief.</summary>
	public static Unit SpawnSpirit(GameState s, string kind, TileData tile, int team,
		int hp, int damage, int speed, string sourceName = null, bool built = false)
	{
		if (s?.OnSummonRequested == null || tile == null)
			return null;

		TileData spawnTile = tile;
		if (tile.IsOccupied)
		{
			spawnTile = s.Grid?.GetNeighbors(tile.Axial).Select(n => s.Grid.GetTile(n))
				.FirstOrDefault(nt => nt != null && nt.IsWalkable && !nt.IsBlocked && !nt.IsOccupied);
			if (spawnTile == null)
			{
				s.Log($"[SpawnSpirit] {tile.Axial} is occupied and no adjacent tile is free. Blocked.");
				return null;
			}
		}

		var spirit = s.OnSummonRequested(kind, spawnTile, team);
		if (spirit == null)
			return null;
		spirit.IsSpirit = true;
		if (team == 0 && !CombatSim.Active)
			RegisterManager.Fire("necro.first_spirit");   // C4
		spirit.SummonerTeamId = team;
		if (!built)
			hp += GriefOf(s, team)?.RaisedSpiritHp ?? 0;
		spirit.Stats.MaxHealth = hp;
		spirit.Stats.Health = hp;
		spirit.Stats.BaseSpeed = speed;
		spirit.AttackDamage = damage;
		spirit.ApplySpiritAppearance();
		s.LastSpirit = spirit;

		// Memorial Ground pays back part of the cost of what is raised on it.
		int refund = tile.HasMemorial ? tile.Memorial.Hallowing?.SummonRefund ?? 0 : 0;
		if (refund > 0 && s.ActiveCasterUnit is { } payer && payer.TeamId == team)
			payer.GainMana(refund);

		foreach (var aura in s.ActiveEffects.OfType<NecromancyEffect>())
			if (!aura.IsExpired)
				aura.LendArmor(s, spirit);
		s.Log($"[SpawnSpirit] {sourceName ?? kind} rises at {spawnTile.Axial} ({hp}HP {damage}DMG).");
		return spirit;
	}

	/// <summary>Raises a Spirit from each ordinary memorial within range. Hallowed ground stays.</summary>
	public static void RaiseNear(GameState s, Vector2I center, int range, int team)
	{
		foreach (var tile in s.Memorials.GetMemorialsInRange(center, range))
			if (!tile.IsHallowed && SpawnSpirit(s, "Spirit", tile, team, 8, 4, 1, tile.Memorial.SourceName) != null)
				s.Memorials.ConsumeMemorial(tile);
	}

	/// <summary>Heals a unit. The Memorial Seat doubles what your side's effects heal.</summary>
	public static int Heal(GameState s, Unit unit, int amount, int team)
	{
		if (unit == null || amount <= 0 || !unit.Stats.IsAlive)
			return 0;
		int before = unit.Stats.Health;
		unit.Stats.Health = Math.Min(unit.Stats.MaxHealth, before + amount * HealingFactor(s, team));
		unit.RefreshHealthBar();
		return unit.Stats.Health - before;
	}

	/// <summary>A heal a card pays for by consuming a memorial or dismissing a spirit. At 3
	/// Grief it heals more.</summary>
	public static int HealBySpending(GameState s, Unit unit, int amount, int team) =>
		Heal(s, unit, amount + (GriefOf(s, team)?.SpendingHeal ?? 0), team);

	/// <summary>The Grief of this team's Necromancer: the one casting now, else the one who
	/// has the most. Null when the team has none.</summary>
	public static GriefAttunement GriefOf(GameState s, int team)
	{
		if (s?.ActiveCasterUnit is { Attunement: GriefAttunement own } caster && caster.TeamId == team)
			return own;
		return s?.UnitsInPlay?.Where(u => u != null && u.TeamId == team && u.Stats.IsAlive)
			.Select(u => u.Attunement as GriefAttunement).Where(g => g != null)
			.OrderByDescending(g => g.Charges).FirstOrDefault();
	}

	/// <summary>The fallen enemies now fighting for the caster's side.</summary>
	public static List<Unit> Risen(GameState s, Unit casterUnit) => s.UnitsInPlay
		.Where(u => u != null && u.IsRisen && u.Stats.IsAlive && u.CurrentTile != null && u.TeamId == casterUnit.TeamId).ToList();

	/// <summary>Sends a spirit or a risen enemy away. It is spent, not slain.</summary>
	public static void Dismiss(GameState s, Unit unit)
	{
		if (unit == null || !unit.Stats.IsAlive)
			return;
		unit.IsDismissed = true;
		if (unit.IsSpirit)
			s.SpiritsDismissed++;
		unit.KillFromEffect();
	}

	public static int LossCount(GameState s) => (s?.Memorials?.SpentCount ?? 0) + (s?.SpiritsDismissed ?? 0);

	/// <summary>Grief comes from loss: a card that consumed a memorial or dismissed a spirit pays
	/// its caster 1 Grief, once however many it spent. A card whose text names its own Grief has
	/// already paid that instead.</summary>
	public static void PayCardLoss(GameState s, Unit casterUnit, int lossesBefore)
	{
		if (casterUnit?.Attunement is not GriefAttunement grief || !casterUnit.Stats.IsAlive
			|| s.CardPaidGrief || LossCount(s) <= lossesBefore)
			return;
		grief.GainCharges(1);
		s.Log($"[Grief] The card cost a loss: +1 Grief (now {grief.Charges}).");
	}

	public static int HealingFactor(GameState s, int team) =>
		s?.ActiveEffects?.OfType<MemorialSeatAuraEffect>()
			.Any(a => !a.IsExpired && a.Anchor != null && a.Anchor.Stats.IsAlive && (a.OwnerUnit?.TeamId ?? 0) == team) == true ? 2 : 1;

	public static List<Unit> LivingEnemies(GameState s, Unit casterUnit)
		=> s.UnitsInPlay.Where(u => u != null && u.Stats.IsAlive && !u.IsMapObject
			&& u.CurrentTile != null && u.TeamId != casterUnit.TeamId).ToList();

	/// <summary>The living people on the caster's side, the caster included. Spirits, risen
	/// enemies, constructs and structures are not among them.</summary>
	public static List<Unit> Allies(GameState s, Unit casterUnit)
		=> s.UnitsInPlay.Where(u => u != null && u.Stats.IsAlive && u.CurrentTile != null
			&& u.IsPerson && u.TeamId == casterUnit.TeamId).ToList();

	public static Unit NearestWoundedAlly(GameState s, Unit casterUnit, TileData from) => from == null ? null
		: Allies(s, casterUnit).Where(u => u.Stats.Health < u.Stats.MaxHealth)
			.OrderBy(u => s.Grid.Distance(from.Axial, u.CurrentTile.Axial)).FirstOrDefault();

	public static List<Unit> FriendlySpirits(GameState s, Unit casterUnit)
		=> s.UnitsInPlay.Where(u => u != null && u.IsSpirit && u.Stats.IsAlive
			&& u.SummonerTeamId == casterUnit.TeamId).ToList();
}

/// <summary>Drags each target toward the nearest memorial within range of it. Each target
/// takes its own memorial, and <see cref="DamageOnLand"/> if it ends on it.</summary>
public sealed class PullToMemorialEffect : EffectBase
{
	public int Range, DamageOnLand;
	public PullToMemorialEffect(int range) { Range = range; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.Grid == null || s.Memorials == null || targets == null)
			return;
		var claimed = new HashSet<TileData>();
		foreach (var obj in targets.Items)
		{
			var victim = ResolveTargetUnit(s, obj);
			if (victim?.CurrentTile == null)
				continue;
			var memorial = NecroEffectUtil.NearestMemorial(s, victim.CurrentTile.Axial, claimed, Range);
			if (memorial == null)
			{
				s.Log($"[PullToMemorial] No unclaimed memorial within {Range} of {victim.Name}.");
				continue;
			}
			claimed.Add(memorial);
			int moved = NecroEffectUtil.StepToward(s, victim, memorial.Axial, 32, dragged: true);
			bool landed = victim.CurrentTile == memorial;
			s.Log($"[PullToMemorial] {victim.Name} dragged {moved} tile(s) " +
				  (landed ? "onto the memorial." : "toward the memorial."));
			if (landed && DamageOnLand > 0 && victim.Stats.IsAlive)
				victim.ApplyDamage(DamageOnLand);
		}
	}
}

/// <summary>
/// Congregation Pull / The Summoning: every enemy within range of the caster is
/// moved N tiles toward its own nearest memorial.
/// JSON: { "type": "pull_all_to_memorial", "range": 3, "tiles": 1 }
/// </summary>
public sealed class PullAllToMemorialEffect : EffectBase
{
	public int Range, Tiles;
	public PullAllToMemorialEffect(int range, int tiles) { Range = range; Tiles = tiles; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.CurrentTile == null || s.Grid == null || s.Memorials == null)
			return;

		int affected = 0;
		foreach (var enemy in NecroEffectUtil.LivingEnemies(s, casterUnit))
		{
			if (s.Grid.Distance(casterUnit.CurrentTile.Axial, enemy.CurrentTile.Axial) > Range)
				continue;
			var memorial = NecroEffectUtil.NearestMemorial(s, enemy.CurrentTile.Axial);
			if (memorial == null)
				continue;
			NecroEffectUtil.StepToward(s, enemy, memorial.Axial, Tiles, dragged: true);
			affected++;
		}
		s.Log($"[PullAllToMemorial] {affected} enemy(ies) drawn toward the memorials.");
	}
}

/// <summary>Shoves every enemy away from the memorial nearest to it.</summary>
public sealed class PushAllFromMemorialEffect : EffectBase
{
	public int Tiles, CollisionDamage;
	public PushAllFromMemorialEffect(int tiles, int collisionDamage) { Tiles = tiles; CollisionDamage = collisionDamage; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Grid == null || s.Memorials == null)
			return;
		foreach (var enemy in NecroEffectUtil.LivingEnemies(s, casterUnit))
			if (enemy.CurrentTile != null && NecroEffectUtil.NearestMemorial(s, enemy.CurrentTile.Axial) is { } memorial)
				NecroEffectUtil.PushFrom(s, enemy, memorial.Axial, Tiles, CollisionDamage);
	}
}

/// <summary>
/// The Trap Is Set: damages all enemies, then drags each toward its nearest
/// memorial; any enemy ending on or beside a memorial takes the landing damage.
/// JSON: { "type": "push_all_to_memorial", "damage_before": 5, "damage_on_land": 4 }
/// </summary>
public sealed class PushAllToMemorialEffect : EffectBase
{
	public int DamageBefore, DamageOnLand;
	public PushAllToMemorialEffect(int damageBefore, int damageOnLand) { DamageBefore = damageBefore; DamageOnLand = damageOnLand; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Grid == null || s.Memorials == null)
			return;

		foreach (var enemy in NecroEffectUtil.LivingEnemies(s, casterUnit))
		{
			if (DamageBefore > 0)
				enemy.ApplyDamage(DamageBefore);
			if (!enemy.Stats.IsAlive || enemy.CurrentTile == null)
				continue;

			var memorial = NecroEffectUtil.NearestMemorial(s, enemy.CurrentTile.Axial);
			if (memorial == null)
				continue;

			NecroEffectUtil.StepToward(s, enemy, memorial.Axial, 10, dragged: true);
			bool landed = enemy.Stats.IsAlive && enemy.CurrentTile != null
				&& s.Grid.Distance(enemy.CurrentTile.Axial, memorial.Axial) <= 1;
			if (landed && DamageOnLand > 0)
			{
				enemy.ApplyDamage(DamageOnLand);
				s.Log($"[TheTrap] {enemy.Name} lands in the memory, taking {DamageOnLand} damage.");
			}
		}
	}
}

/// <summary>
/// Last Words: the target is marked, and dying while marked leaves a memorial of
/// the given strength (resolved in CombatManager.HandleUnitDeath).
/// JSON: { "type": "mark_on_death_memorial", "strength": "strong" }
/// </summary>
public sealed class MarkOnDeathMemorialEffect : EffectBase
{
	public MemorialStrength Strength;
	public MarkOnDeathMemorialEffect(MemorialStrength strength) { Strength = strength; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		foreach (var obj in targets?.Items ?? new List<object>())
		{
			var victim = ResolveTargetUnit(s, obj);
			if (victim == null)
				continue;
			if (!victim.Stats.IsAlive)
			{
				// The same card already killed it: its memorial is the marked one.
				if (victim.FellOn is { } grave && !victim.HasStatus("exiled") && s.Memorials != null)
				{
					if (!grave.HasMemorial)
						s.Memorials.CreateMemorial(grave, victim.DisplayName, false, Strength, s.ActiveCasterUnit?.TeamId ?? 0);
					while (grave.Memorial.Strength < Strength)
						s.Memorials.StrengthenMemorial(grave);
				}
				continue;
			}
			victim.LeaveMemorialOnDeath = Strength;
			s.Log($"[LastWords] {victim.Name} is marked. Death will leave a {Strength} memorial.");
		}
	}
}

/// <summary>
/// Many Voices / The Grand Seance: communes with every memorial in range.
/// Draw and gain Grief per memorial; optionally summon a spirit at each; the
/// Grand Seance leaves the memorials standing (consume: false).
/// JSON: { "type": "commune_all_memorials", "range": 3, "draw_per": 1, "grief_per": 1,
///         "summon_per": { "unit": "Spirit", "hp": 8, "damage": 4, "speed": 1 }, "consume": false }
/// </summary>
public sealed class CommuneAllMemorialsEffect : EffectBase
{
	public int Range, DrawPer, GriefPer;
	public bool Consume;
	public string SummonUnit;   // null = no summon
	public int SummonHp, SummonDamage, SummonSpeed;

	public CommuneAllMemorialsEffect(int range, int drawPer, int griefPer, bool consume,
		string summonUnit = null, int summonHp = 8, int summonDamage = 4, int summonSpeed = 1)
	{
		Range = range;
		DrawPer = drawPer;
		GriefPer = griefPer;
		Consume = consume;
		SummonUnit = summonUnit;
		SummonHp = summonHp;
		SummonDamage = summonDamage;
		SummonSpeed = summonSpeed;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.CurrentTile == null || s.Memorials == null)
			return;

		var memorials = s.Memorials.GetMemorialsInRange(casterUnit.CurrentTile.Axial, Range);
		int communed = 0;
		foreach (var tile in memorials)
		{
			if (!tile.HasMemorial)
				continue;
			communed++;

			if (DrawPer > 0 && casterUnit.DeckData != null)
			{
				casterUnit.DeckData.Draw(DrawPer);
				s.OnDrawCards?.Invoke(casterUnit);
			}
			if (GriefPer > 0 && casterUnit.Attunement is GriefAttunement grief)
			{
				s.CardPaidGrief = true;
				grief.GainCharges(GriefPer);
			}
			if (!string.IsNullOrEmpty(SummonUnit))
				NecroEffectUtil.SpawnSpirit(s, SummonUnit, tile, casterUnit.TeamId,
					SummonHp, SummonDamage, SummonSpeed, tile.Memorial?.SourceName);
			if (Consume)
				s.Memorials.ConsumeMemorial(tile);
		}
		s.Log($"[Commune] {communed} memorial(s) answered. Drew {communed * DrawPer}, +{communed * GriefPer} Grief.");
	}
}



/// <summary>
/// Grief Made Weapon: armor per Grief charge spent by the preceding discharge.
/// Reads GameState.LastGriefSpent (set by GriefDischargeDamageEffect).
/// JSON: { "type": "armor_per_grief_spent", "amount_per": 1 }
/// </summary>
public sealed class ArmorPerGriefSpentEffect : EffectBase
{
	public int AmountPer;
	public ArmorPerGriefSpentEffect(int amountPer) { AmountPer = amountPer; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null)
			return;
		int armor = s.LastGriefSpent * AmountPer;
		if (armor > 0)
		{
			casterUnit.Stats.Armor += armor;
			casterUnit.RefreshHealthBar();
		}
		s.Log($"[GriefMadeWeapon] {s.LastGriefSpent} Grief spent × {AmountPer} = {armor} armor.");
	}
}

/// <summary>
/// Grief Drain: gain 1 Grief per N damage dealt by the preceding step.
/// JSON: { "type": "grief_per_damage", "damage_per_grief": 3 }
/// </summary>
public sealed class GriefPerDamageEffect : EffectBase
{
	public int DamagePerGrief;
	public GriefPerDamageEffect(int damagePerGrief) { DamagePerGrief = Math.Max(1, damagePerGrief); }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.ActiveCasterUnit?.Attunement is not GriefAttunement grief)
			return;
		int gained = s.LastDamageDealt / DamagePerGrief;
		if (gained > 0)
		{
			s.CardPaidGrief = true;
			grief.GainCharges(gained);
		}
		s.Log($"[GriefDrain] {s.LastDamageDealt} damage → +{gained} Grief.");
	}
}



/// <summary>
/// The Exchange: heals the friendly spirit with the most missing HP.
/// JSON: { "type": "heal_most_damaged_spirit", "amount": 4 }
/// </summary>
public sealed class HealMostDamagedSpiritEffect : EffectBase
{
	public int Amount;
	public HealMostDamagedSpiritEffect(int amount) { Amount = amount; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null)
			return;

		Unit worst = null;
		int worstMissing = 0;
		foreach (var spirit in NecroEffectUtil.FriendlySpirits(s, casterUnit))
		{
			int missing = spirit.Stats.MaxHealth - spirit.Stats.Health;
			if (missing > worstMissing)
			{ worstMissing = missing; worst = spirit; }
		}

		if (worst == null)
		{
			s.Log("[Exchange] No wounded spirit to heal.");
			return;
		}
		NecroEffectUtil.Heal(s, worst, Amount, casterUnit.TeamId);
		s.Log($"[Exchange] {worst.Name} heals {Amount}.");
	}
}



/// <summary>
/// Total Communion: deals damage equal to each target's missing HP. Records the
/// total so heal_equal_to_damage_dealt can follow.
/// JSON: { "type": "damage_equal_to_missing_hp" }
/// </summary>
public sealed class DamageEqualToMissingHpEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (targets == null)
			return;
		int total = 0;
		foreach (var obj in targets.Items)
		{
			var victim = ResolveTargetUnit(s, obj);
			if (victim == null || !victim.Stats.IsAlive)
				continue;
			int missing = victim.Stats.MaxHealth - victim.Stats.Health;
			if (missing <= 0)
				continue;
			victim.ApplyDamage(missing);
			total += missing;
			s.Log($"[TotalCommunion] {victim.Name} takes {missing} (missing HP).");
		}
		if (total > 0)
			s.LastDamageDealt = total;
	}
}



/// <summary>
/// The Grand Procession: every friendly spirit teleports to its nearest
/// memorial (or beside it when occupied). Memorials are not consumed.
/// JSON: { "type": "teleport_all_spirits_to_nearest_memorial" }
/// </summary>
public sealed class TeleportAllSpiritsToNearestMemorialEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Grid == null || s.Memorials == null)
			return;

		foreach (var spirit in NecroEffectUtil.FriendlySpirits(s, casterUnit))
		{
			if (spirit.CurrentTile == null)
				continue;
			var memorial = NecroEffectUtil.NearestMemorial(s, spirit.CurrentTile.Axial);
			if (memorial == null)
				continue;

			TileData dest = memorial.CanEnter(spirit) ? memorial : null;
			if (dest == null)
				foreach (var n in s.Grid.GetNeighbors(memorial.Axial))
				{
					var nt = s.Grid.GetTile(n);
					if (nt != null && nt.CanEnter(spirit))
					{ dest = nt; break; }
				}
			if (dest == null || dest == spirit.CurrentTile)
				continue;

			spirit.CurrentTile.ClearOccupant(spirit);
			spirit.PlaceOnTile(dest);
			s.Log($"[GrandProcession] {spirit.Name} steps to {dest.Axial}.");
		}
	}
}

/// <summary>
/// Weight of Loss: bonus damage to the targets equal to AmountPer × memorials
/// on the board (targeted sibling of damage_per_memorial_global).
/// JSON: { "type": "damage_per_memorial", "amount_per": 1 }
/// </summary>
public sealed class TargetedDamagePerMemorialEffect : EffectBase
{
	public int AmountPer;
	public TargetedDamagePerMemorialEffect(int amountPer) { AmountPer = amountPer; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.Memorials == null || targets == null)
			return;
		int damage = s.Memorials.CountMemorials() * AmountPer;
		if (damage <= 0)
			return;
		foreach (var obj in targets.Items)
		{
			var victim = ResolveTargetUnit(s, obj);
			if (victim == null || !victim.Stats.IsAlive)
				continue;
			victim.ApplyDamage(damage);
			s.Log($"[WeightOfLoss] {victim.Name} takes {damage} (memorial weight).");
		}
	}
}

/// <summary>
/// Chain of Being: the targeted friendly spirit (from Trade Places) swaps
/// positions with its nearest enemy.
/// JSON: { "type": "spirit_swap_with_nearest_enemy" }
/// </summary>
public sealed class SpiritSwapWithNearestEnemyEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Grid == null)
			return;

		Unit spirit = null;
		foreach (var obj in targets?.Items ?? new List<object>())
		{
			var u = ResolveTargetUnit(s, obj);
			if (u != null && u.IsSpirit && u.Stats.IsAlive && u.SummonerTeamId == casterUnit.TeamId)
			{ spirit = u; break; }
		}
		if (spirit?.CurrentTile == null)
		{
			s.Log("[ChainOfBeing] No friendly spirit in the target set.");
			return;
		}

		Unit enemy = NecroEffectUtil.LivingEnemies(s, casterUnit)
			.OrderBy(e => s.Grid.Distance(spirit.CurrentTile.Axial, e.CurrentTile.Axial))
			.FirstOrDefault();
		if (enemy?.CurrentTile == null)
			return;

		var spiritTile = spirit.CurrentTile;
		var enemyTile = enemy.CurrentTile;
		spiritTile.ClearOccupant(spirit);
		enemyTile.ClearOccupant(enemy);
		spirit.PlaceOnTile(enemyTile);
		enemy.PlaceOnTile(spiritTile);
		s.Log($"[ChainOfBeing] {spirit.Name} swaps with {enemy.Name}.");
	}
}

/// <summary>
/// Mass Rites: damages all enemies; each kill performs the full rite: a
/// memorial on the victim's tile, a spirit strike on one enemy adjacent to the
/// victim, and a spirit summoned from that memorial (consuming it).
/// JSON: { "type": "last_rite_aoe", "damage": 7, "spirit_strike": 5,
///         "summon_on_kill": { "unit": "Spirit", "hp": 8, "damage": 4, "speed": 1 } }
/// </summary>
public sealed class LastRiteAoeEffect : EffectBase
{
	public int Damage, SpiritStrike;
	/// <summary>Turns the struck enemy is Rooted.</summary>
	public int StrikeRoot;
	public string SummonUnit;
	public int SummonHp, SummonDamage, SummonSpeed;

	public LastRiteAoeEffect(int damage, int spiritStrike,
		string summonUnit, int summonHp, int summonDamage, int summonSpeed)
	{
		Damage = damage;
		SpiritStrike = spiritStrike;
		SummonUnit = summonUnit;
		SummonHp = summonHp;
		SummonDamage = summonDamage;
		SummonSpeed = summonSpeed;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Grid == null)
			return;

		foreach (var enemy in NecroEffectUtil.LivingEnemies(s, casterUnit))
		{
			var victimTile = enemy.CurrentTile;
			enemy.ApplyDamage(Damage);
			if (enemy.Stats.IsAlive || victimTile == null)
				continue;

			// The rite: memorial, adjacent strike, the spirit rises.
			s.Memorials?.CreateMemorial(victimTile, enemy.Name, wasAlly: false,
				MemorialStrength.Solid, casterUnit.TeamId);

			if (SpiritStrike > 0)
			{
				Unit adjacent = null;
				foreach (var n in s.Grid.GetNeighbors(victimTile.Axial))
				{
					var occ = s.Grid.GetTile(n)?.Occupant;
					if (occ != null && occ.Stats.IsAlive && occ.TeamId != casterUnit.TeamId)
					{ adjacent = occ; break; }
				}
				if (adjacent != null)
				{
					adjacent.ApplyDamage(SpiritStrike);
					if (StrikeRoot > 0 && adjacent.Stats.IsAlive)
						adjacent.ApplyStatus("rooted", StrikeRoot);
					s.Log($"[MassRites] The rite strikes {adjacent.Name} for {SpiritStrike}.");
				}
			}

			if (!string.IsNullOrEmpty(SummonUnit) && victimTile.HasMemorial)
			{
				var spirit = NecroEffectUtil.SpawnSpirit(s, SummonUnit, victimTile,
					casterUnit.TeamId, SummonHp, SummonDamage, SummonSpeed, enemy.Name);
				if (spirit != null)
					s.Memorials?.ConsumeMemorial(victimTile);
			}
		}
	}
}

/// <summary>
/// The Grand Departure: dismisses every friendly spirit. Each bursts,
/// damaging and pushing adjacent enemies, and leaves a memorial of the given
/// strength on its tile.
/// JSON: { "type": "mass_departure", "damage": 7, "push": 2, "collision_damage": 2, "memorial_strength": "strong" }
/// </summary>
public sealed class MassDepartureEffect : EffectBase
{
	public int Damage, Push, CollisionDamage;
	public MemorialStrength Strength;

	public MassDepartureEffect(int damage, int push, int collisionDamage, MemorialStrength strength)
	{
		Damage = damage;
		Push = push;
		CollisionDamage = collisionDamage;
		Strength = strength;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Grid == null)
			return;

		foreach (var spirit in NecroEffectUtil.FriendlySpirits(s, casterUnit))
		{
			var origin = spirit.CurrentTile;
			if (origin == null)
				continue;

			// Burst: adjacent enemies take damage and are pushed away.
			foreach (var n in s.Grid.GetNeighbors(origin.Axial))
			{
				var occ = s.Grid.GetTile(n)?.Occupant;
				if (occ == null || !occ.Stats.IsAlive || occ.TeamId == casterUnit.TeamId)
					continue;
				occ.ApplyDamage(Damage);
				if (occ.Stats.IsAlive && Push > 0)
					NecroEffectUtil.PushFrom(s, occ, origin.Axial, Push, CollisionDamage);
			}

			// The spirit departs; its memory remains. This runs the normal
			// death pipeline; the explicit memorial below strengthens if the
			// death itself already left one.
			NecroEffectUtil.Dismiss(s, spirit);
			s.Memorials?.CreateMemorial(origin, spirit.Name, wasAlly: true, Strength, casterUnit.TeamId);
			s.Log($"[GrandDeparture] {spirit.Name} departs. The burst and the memorial remain.");
		}
	}
}

/// <summary>
/// The Flood of Memory's draw rider: draw per memorial on the board.
/// JSON: { "type": "draw_per_memorial_global", "count_per": 1 }
/// </summary>
public sealed class DrawPerMemorialGlobalEffect : EffectBase
{
	public int CountPer;
	public DrawPerMemorialGlobalEffect(int countPer) { CountPer = countPer; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.DeckData == null || s.Memorials == null)
			return;
		int draw = s.Memorials.CountMemorials() * CountPer;
		if (draw > 0)
		{
			casterUnit.DeckData.Draw(draw);
			s.OnDrawCards?.Invoke(casterUnit);
		}
		s.Log($"[FloodOfMemory] Drew {draw} card(s).");
	}
}

/// <summary>
/// The Flood of Memory: every memorial on the board grows one step stronger.
/// JSON: { "type": "strengthen_all_memorials" }
/// </summary>
public sealed class StrengthenAllMemorialsEffect : EffectBase
{
	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		if (s?.Memorials == null)
			return;
		int count = 0;
		foreach (var tile in s.Memorials.GetAllMemorials())
		{
			s.Memorials.StrengthenMemorial(tile);
			count++;
		}
		s.Log($"[FloodOfMemory] {count} memorial(s) strengthened.");
	}
}

/// <summary>
/// Grief Made Flesh: summons a champion at the target memorial whose stats
/// scale with the combined strength of the memorials the preceding
/// consume_memorials_for_champion step consumed.
/// JSON: { "type": "summon_spirit_scaled", "unit": "Revenant_Champion",
///         "base_hp": 28, "base_damage": 10, "hp_per_strength": 4, "damage_per_strength": 2, "speed": 1 }
/// </summary>
public sealed class SummonSpiritScaledEffect : EffectBase
{
	public string UnitKind;
	public int BaseHp, BaseDamage, HpPerStrength, DamagePerStrength, Speed;
	/// <summary>Once a fight, a hit that would destroy the champion leaves it at 1 HP.</summary>
	public bool LastStand;

	public SummonSpiritScaledEffect(string unitKind, int baseHp, int baseDamage,
		int hpPerStrength, int damagePerStrength, int speed)
	{
		UnitKind = unitKind;
		BaseHp = baseHp;
		BaseDamage = baseDamage;
		HpPerStrength = hpPerStrength;
		DamagePerStrength = damagePerStrength;
		Speed = speed;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null)
			return;

		TileData tile = null;
		foreach (var obj in targets?.Items ?? new List<object>())
		{
			tile = obj switch { TileData td => td, Unit u => u.CurrentTile, _ => null };
			if (tile != null) break;
		}
		tile ??= casterUnit.CurrentTile;
		if (tile == null)
			return;

		int strength = s.LastMemorialStrengthConsumed;
		int hp = BaseHp + strength * HpPerStrength;
		int dmg = BaseDamage + strength * DamagePerStrength;

		var champion = NecroEffectUtil.SpawnSpirit(s, UnitKind, tile, casterUnit.TeamId, hp, dmg, Speed);
		if (champion != null && LastStand)
		{
			champion.IsUndying = true;   // once, at any point in the fight
			champion.UndyingReviveHP = 1;
		}
		if (champion != null && tile.HasMemorial)
			s.Memorials?.ConsumeMemorial(tile);
		s.Log($"[GriefMadeFlesh] Champion rises with +{strength} combined strength ({hp}HP {dmg}DMG).");
	}
}

/// <summary>Consumes memorials within range of the caster, nearest first, until
/// <see cref="Count"/> are spent counting the targeted one. The summon that follows spends
/// that one itself. Records the combined strength for summon_spirit_scaled.</summary>
public sealed class ConsumeMemorialsForChampionEffect : EffectBase
{
	public int Count, Range;
	public ConsumeMemorialsForChampionEffect(int count, int range) { Count = count; Range = range; }

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.CurrentTile == null || s.Memorials == null || s.Grid == null)
			return;
		var aimed = targets?.Items.Select(NecroEffectUtil.TileOf).FirstOrDefault(t => t != null);
		int strength = aimed?.HasMemorial == true ? aimed.Memorial.StrengthValue : 0;

		var center = casterUnit.CurrentTile.Axial;
		foreach (var tile in s.Memorials.GetMemorialsInRange(center, Range).Where(t => t != aimed)
			.OrderBy(t => s.Grid.Distance(center, t.Axial)).Take(Count - 1).ToList())
		{
			strength += tile.Memorial.StrengthValue;
			s.Memorials.ConsumeMemorial(tile);
		}
		s.LastMemorialStrengthConsumed = strength;
		s.Log($"[Reckoning] Memorials spent. Combined strength {strength}.");
	}
}

/// <summary>
/// Legion of the Honored: consumes every memorial within range; one champion
/// rises per two consumed, at the consumed sites.
/// JSON: { "type": "consume_all_memorials_for_champions", "range": 3, "unit": "Revenant_Champion", "base_hp": 24, "base_damage": 8, "speed": 1 }
/// </summary>
public sealed class ConsumeAllMemorialsForChampionsEffect : EffectBase
{
	public int Range;
	public string UnitKind;
	public int BaseHp, BaseDamage, Speed;

	public ConsumeAllMemorialsForChampionsEffect(int range, string unitKind, int baseHp, int baseDamage, int speed)
	{
		Range = range;
		UnitKind = unitKind;
		BaseHp = baseHp;
		BaseDamage = baseDamage;
		Speed = speed;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit?.CurrentTile == null || s.Memorials == null || s.Grid == null)
			return;

		var memorials = s.Memorials.GetMemorialsInRange(casterUnit.CurrentTile.Axial, Range)
			.OrderBy(t => s.Grid.Distance(casterUnit.CurrentTile.Axial, t.Axial))
			.ToList();

		int champions = memorials.Count / 2;
		foreach (var tile in memorials.Take(champions * 2))
			s.Memorials.ConsumeMemorial(tile);

		for (int i = 0; i < champions; i++)
			NecroEffectUtil.SpawnSpirit(s, UnitKind, memorials[i * 2], casterUnit.TeamId,
				BaseHp, BaseDamage, Speed, "The Honored");

		s.Log($"[Legion] {champions * 2} memorial(s) consumed. {champions} champion(s) answer.");
	}
}





/// <summary>This turn the caster moves further and leaves a Faint memorial on each tile it
/// steps off, drawing <see cref="DrawPer"/> per memorial left.</summary>
public sealed class ImbuePathMemorialEffect : EffectBase
{
	public int MoveTiles, DrawPer;
	public bool Phase;

	public ImbuePathMemorialEffect(int moveTiles, bool phase)
	{
		MoveTiles = moveTiles;
		Phase = phase;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Memorials == null)
			return;

		int left = MoveTiles;
		Action<TileData> onLeave = leftTile =>
		{
			if (leftTile == null || leftTile.HasMemorial || left <= 0)
				return;
			left--;
			string trailName = casterUnit.DisplayName?.Length > 0 ? casterUnit.DisplayName : casterUnit.Name;
			s.Memorials.CreateMemorial(leftTile, trailName, wasAlly: true, MemorialStrength.Faint, casterUnit.TeamId);
			s.Log($"[SpiritTrail] A memorial forms at {leftTile.Axial}.");
			if (DrawPer > 0 && casterUnit.DeckData != null)
			{
				casterUnit.DeckData.Draw(DrawPer);
				s.OnDrawCards?.Invoke(casterUnit);
			}
		};

		casterUnit.OnTileLeft += onLeave;
		casterUnit.Stats.BonusMoveRange += MoveTiles;   // movespeed currency
		if (Phase)
			casterUnit.IsPhasing = true;
		s.OnTurnEndCleanups.Add(() =>
		{
			casterUnit.OnTileLeft -= onLeave;
			casterUnit.IsPhasing = false;
		});
	}
}

/// <summary>Rest of this turn: walking onto a memorial draws cards or gains armor at once, up
/// to <see cref="MaxTimes"/> times. With <see cref="EndOnly"/> only the tile a move ends on
/// counts. Each memorial counts once.</summary>
public sealed class PerMemorialPassedEffect : EffectBase
{
	public int Per;
	public bool GrantArmor;   // false = draw cards
	public int MaxTimes = 99;
	public bool EndOnly;

	public PerMemorialPassedEffect(int per, bool grantArmor)
	{
		Per = per;
		GrantArmor = grantArmor;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		var casterUnit = s?.ActiveCasterUnit;
		if (casterUnit == null || s.Memorials == null)
			return;

		var start = casterUnit.CurrentTile;
		var counted = new HashSet<object>();   // tiles, and areas of hallowed ground
		void Visit(TileData tile)
		{
			if (tile == null || tile == start || !tile.HasMemorial || counted.Count >= MaxTimes
				|| !counted.Add((object)tile.Memorial.Area ?? tile))
				return;
			if (GrantArmor)
			{
				casterUnit.Stats.Armor += Per;
				casterUnit.RefreshHealthBar();
			}
			else if (casterUnit.DeckData != null)
			{
				casterUnit.DeckData.Draw(Per);
				s.OnDrawCards?.Invoke(casterUnit);
			}
			s.Log($"[MemorialPassed] {casterUnit.Name} reaches the memorial at {tile.Axial}: +{Per} " +
				  (GrantArmor ? "armor." : "card(s)."));
		}

		// Passed tiles count as they are left, the last one as the move ends.
		void OnEnded(Unit unit) => Visit(unit.CurrentTile);
		casterUnit.OnMoved += OnEnded;
		if (!EndOnly)
			casterUnit.OnTileLeft += Visit;
		s.OnTurnEndCleanups.Add(() =>
		{
			casterUnit.OnMoved -= OnEnded;
			casterUnit.OnTileLeft -= Visit;
		});
	}
}

/// <summary>
/// Walk Between (Hollow Mantle tier 4): while active, every spell the caster
/// casts heals all friendly spirits. Replaces the miswired hollow-mantle
/// duplicate registration.
/// JSON: { "type": "walk_between", "turns": 2, "spirit_heal_on_cast": 3 }
/// </summary>
public sealed class WalkBetweenPersistentEffect : PersistentEffect
{
	public int SpiritHealOnCast;

	public WalkBetweenPersistentEffect(int turns, Entity owner, int spiritHealOnCast)
	{
		TurnsRemaining = turns;
		Owner = owner;
		SpiritHealOnCast = spiritHealOnCast;
	}

	public override void Tick(GameState s)
	{
		TurnsRemaining--;
		s.Log($"[WalkBetween] {TurnsRemaining} turn(s) remaining.");
	}

	public override void OnSpellCast(GameState s, Unit casterUnit, TargetSet targets)
	{
		if (casterUnit == null || SpiritHealOnCast <= 0)
			return;
		int healed = 0;
		foreach (var spirit in NecroEffectUtil.FriendlySpirits(s, casterUnit))
		{
			NecroEffectUtil.Heal(s, spirit, SpiritHealOnCast, casterUnit.TeamId);
			healed++;
		}
		if (healed > 0)
			s.Log($"[WalkBetween] The casting echoes between worlds. {healed} spirit(s) heal {SpiritHealOnCast}.");
	}
}

/// <summary>Leaf that registers the WalkBetween aura.</summary>
public sealed class WalkBetweenLeafEffect : EffectBase
{
	public int Turns, SpiritHealOnCast;

	public WalkBetweenLeafEffect(int turns, int spiritHealOnCast)
	{
		Turns = turns;
		SpiritHealOnCast = spiritHealOnCast;
	}

	public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
	{
		s.ActiveEffects ??= new List<PersistentEffect>();
		s.ActiveEffects.Add(new WalkBetweenPersistentEffect(Turns, caster, SpiritHealOnCast));
		s.Log($"[WalkBetween] Active for {Turns} turns. Spells heal spirits {SpiritHealOnCast}.");
	}
}
