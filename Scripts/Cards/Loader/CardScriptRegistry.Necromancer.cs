using System;
using System.Text.Json;

// ============================================================
// CardScriptRegistry.Necromancer.cs
//
// Purpose:        Necromancer school effect registrations. Maps the
//                 school's JSON `type` keys to effect factories.
//                 Called from CardScriptRegistry.RegisterBuiltins().
// Layer:          Loader
// Collaborators:  NecromancerEffects.cs (the effect classes),
//                 JsonCardLoader.cs (registry infrastructure)
// ============================================================

public static partial class CardScriptRegistry
{
    /// <summary>Registers all Necromancer-school effect factories.</summary>
    private static void RegisterNecromancerEffects()
    {
        // ═══════════════════════════════════════════════════════════
        // NECROMANCER EFFECTS
        // ═══════════════════════════════════════════════════════════

        // Alias: gain_mana -> ManaGainEffect (cards use "gain_mana", registry has "mana_gain")
        RegisterEffect("gain_mana", n =>
            new GainManaEffect(n.GetProperty("amount").GetInt32()).WithTag("Mana"));

        // { "type": "draw_if_memorial_passed", "count": n }: once, on walking through or onto one
        RegisterEffect("draw_if_memorial_passed", n =>
            new PerMemorialPassedEffect(Int(n, "count", 1), grantArmor: false) { MaxTimes = 1 }.WithTag("CardDraw"));

        // { "type": "draw_if_memorial_end", "count": n }: once, when a move ends on one
        RegisterEffect("draw_if_memorial_end", n =>
            new PerMemorialPassedEffect(Int(n, "count", 1), grantArmor: false) { MaxTimes = 1, EndOnly = true }.WithTag("CardDraw"));

        // { "type": "summon_spirit", "unit", "hp", "damage", "speed", "anywhere": true for a
        //   structure that needs no memorial, plus the SpiritTraits below }
        RegisterEffect("summon_spirit", n =>
            new SummonSpiritEffect(Str(n, "unit", "Spirit"), Int(n, "hp", 10), Int(n, "damage", 5), Int(n, "speed", 1))
            {
                Anywhere = Flag(n, "anywhere"),
                Traits = new SpiritTraits
                {
                    DeathMemorials = Int(n, "on_death_memorials", 0),
                    DeathMemorialStrength = ParseStrength(n, "on_death_strength", MemorialStrength.Solid),
                    DeathGrief = Int(n, "on_death_grief", 0),
                    RisesAgain = Flag(n, "on_death_rise_again"),
                    Retaliate = Int(n, "on_hit_retaliate", 0),
                    AdjacentWeaken = Int(n, "weaken_adjacent", 0),
                    OneHpPerHit = Flag(n, "one_hp_per_hit"),
                    LastStand = Flag(n, "last_stand"),
                    Regen = Int(n, "regen", 0),
                    Invulnerable = Flag(n, "invulnerable"),
                },
            }.WithTag("Summon"));

        // "new_only": memorials made this turn. "death_sites": also where your spirits fell.
        RegisterEffect("summon_spirit_from_all_memorials", n =>
            new SummonSpiritFromAllMemorialsEffect(Str(n, "unit", "Spirit"), Int(n, "hp", 0),
                Int(n, "damage", 5), Int(n, "speed", 1))
            {
                HpPerSpirit = Flag(n, "hp_per_spirit"),
                AdvanceOnArrive = Int(n, "on_arrive_advance", 0),
                BonusDamagePerStrength = Int(n, "bonus_damage_per_strength", 0),
                NewOnly = Flag(n, "new_only"),
                DeathSites = Flag(n, "death_sites"),
                Range = Int(n, "range", 99),
                HealOnArrive = Int(n, "heal_on_arrive", 0),
            }.WithTag("Summon"));

        RegisterEffect("create_memorial", n =>
            new CreateMemorialEffect(ParseStrength(n, "strength", MemorialStrength.Solid)).WithTag("Terrain"));

        // Consume target memorial
        // { "type": "consume_memorial" }
        RegisterEffect("consume_memorial", _ =>
            new ConsumeMemorialEffect().WithTag("Terrain"));

        // Consume memorial or dismiss spirit on target tile
        // { "type": "consume_memorial_or_dismiss_spirit" }
        RegisterEffect("consume_memorial_or_dismiss_spirit", _ =>
            new ConsumeMemorialOrDismissSpiritEffect().WithTag("Terrain"));

        // "flood_heals_spirits": if this Grief brings on the Flood, spirits also return to full HP
        RegisterEffect("gain_grief", n =>
            new GainGriefEffect(Int(n, "amount", 1)) { FloodHealsSpirits = Flag(n, "flood_heals_spirits") }.WithTag("Grief"));

        RegisterEffect("advance_all_spirits", n =>
            new AdvanceAllSpiritsEffect(Int(n, "tiles", 1),
                !n.TryGetProperty("attack_if_adjacent", out var atk) || atk.GetBoolean(),
                Flag(n, "grant_attack_if_reached"))
            {
                OnlyIfNotAdjacent = Flag(n, "if_not_adjacent_to_enemy"),
                AdvanceAgainOnKill = Int(n, "advance_again_on_kill", 0),
            }.WithTag("Movement"));

        // Buff all friendly spirits with a temporary stat increase
        // { "type": "buff_all_spirits", "stat": "damage", "amount": n, "duration": 1 }
        RegisterEffect("buff_all_spirits", n =>
        {
            string stat = n.TryGetProperty("stat", out var s) ? s.GetString() : "damage";
            int amount = n.TryGetProperty("amount", out var a) ? a.GetInt32() : 2;
            int dur = n.TryGetProperty("duration", out var d) ? d.GetInt32() : 1;
            return new BuffAllSpiritsEffect(stat, amount, dur).WithTag("Buff");
        });

        // Mark all spirits to create a memorial when they score a kill
        // { "type": "mark_spirits_memorial_on_kill" }
        RegisterEffect("mark_spirits_memorial_on_kill", _ =>
            new MarkSpiritsMemorialOnKillEffect().WithTag("Spirit"));

        // Gain armor equal to AmountPer × memorial count
        // { "type": "armor_per_memorial", "amount_per": n }
        RegisterEffect("armor_per_memorial", n =>
        {
            int amt = n.TryGetProperty("amount_per", out var a) ? a.GetInt32() : 1;
            return new ArmorPerMemorialEffect(amt).WithTag("Defense");
        });

        // Gain armor equal to AmountPer × Grief charges
        // { "type": "armor_per_grief", "amount_per": n }
        RegisterEffect("armor_per_grief", n =>
        {
            int amt = n.TryGetProperty("amount_per", out var a) ? a.GetInt32() : 1;
            return new ArmorPerGriefEffect(amt).WithTag("Defense");
        });

        // Heal caster for a fraction of damage dealt in the previous step
        // { "type": "heal_fraction_of_damage", "fraction": 0.5 }
        RegisterEffect("heal_fraction_of_damage", n =>
        {
            float frac = n.TryGetProperty("fraction", out var f) ? (float)f.GetDouble() : 0.5f;
            return new HealFractionOfDamageEffect(frac).WithTag("Heal");
        });

        // { "type": "spend_memorial_to_heal", "heal": 4, "range": 1 } plus "fraction" of the damage
        // dealt ("strong_fraction" for a Strong memorial), "around_caster", "spirit_too", "grief"
        RegisterEffect("spend_memorial_to_heal", n =>
            new SpendMemorialToHealEffect
            {
                Heal = Int(n, "heal", 0),
                Range = Int(n, "range", 1),
                DamageFraction = Fraction(n, "fraction"),
                StrongFraction = Fraction(n, "strong_fraction"),
                AroundCaster = Flag(n, "around_caster"),
                SpiritToo = Flag(n, "spirit_too"),
                Grief = Int(n, "grief", 0),
            }.WithTag("Heal"));

        // Every enemy within "range" of a spirit or memorial, or every enemy with "global"
        RegisterEffect("dirge_pulse", n =>
            new DirgePulseEffect(Int(n, "damage", 3))
            {
                Range = Int(n, "range", 2),
                Haunt = Int(n, "haunt", 0),
                Global = Flag(n, "global"),
                AdjacentSpiritMultiplier = Int(n, "adjacent_spirit_multiplier", 1),
            }.WithTag("Damage"));

        // { "type": "hallow_tile", "radius": n, "duration": 99 = rest of the fight, plus the
        //   HallowTerms below }. Memorial Ground is hallowed ground with "summon_refund".
        RegisterEffect("hallow_tile", n =>
            new HallowTileEffect
            {
                Radius = Int(n, "radius", 0),
                Terms = new HallowTerms
                {
                    Turns = Int(n, "duration", 99),
                    AutoRiseRange = Int(n, "auto_rise_range", 0),
                    RiseSelf = Flag(n, "rise_self"),
                    EnemyWeaken = Int(n, "enemy_weaken", 0),
                    ConsumeDamage = Int(n, "consume_damage", 0),
                    EnterStatus = Str(n, "enter_status", ""),
                    EnterTurns = Int(n, "enter_turns", 1),
                    SpiritRegen = Int(n, "spirit_regen", 0),
                    SummonRefund = Int(n, "summon_refund", 0),
                },
            }.WithTag("Terrain"));

        RegisterEffect("memorial_strike_all", n =>
            new MemorialStrikeAllEffect(Int(n, "damage", 4))
            {
                Haunt = Int(n, "haunt", 0),
                Strikes = Int(n, "strikes", 1),
                Range = Int(n, "range", 99),
                LeaveMemorial = Flag(n, "leave_memorial"),
                Global = Flag(n, "global"),
                NearestOnly = Flag(n, "nearest_only"),
            }.WithTag("Damage"));

        // Consume memorials for champion summon (handled by SummonSpiritEffect on next step)
        // { "type": "consume_memorials_for_champion", "count": 2, "range": 3 }
        RegisterEffect("consume_memorials_for_champion", n =>
        {
            // Consumes the nearest N memorials within range of the caster,
            // sparing the cast's target tile (the champion rises there), and
            // records combined strength for summon_spirit_scaled.
            int count = n.TryGetProperty("count", out var c) ? c.GetInt32() : 2;
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 3;
            return new ConsumeMemorialsForChampionEffect(count, range).WithTag("Terrain");
        });

        // Spend Grief, deal damage per charge to all enemies
        // { "type": "grief_discharge_damage", "damage_per_grief": n }
        RegisterEffect("grief_discharge_damage", n =>
        {
            int dmgPer = n.TryGetProperty("damage_per_grief", out var d) ? d.GetInt32() : 3;
            return new GriefDischargeDamageEffect(dmgPer).WithTag("Damage");
        });

        // Apply status effect to all friendly spirits
        // { "type": "apply_status_to_all_spirits", "status": "undying_turn", "duration": 1 }
        RegisterEffect("apply_status_to_all_spirits", n =>
        {
            string status = n.TryGetProperty("status", out var sv) ? sv.GetString() : "undying_turn";
            int duration = n.TryGetProperty("duration", out var d) ? d.GetInt32() : 1;
            int reviveHp = n.TryGetProperty("revive_hp", out var r) ? r.GetInt32() : 8;
            return new ApplyStatusToAllSpiritsEffect(status, duration, reviveHp).WithTag("Spirit");
        });

        // "range" is measured from the caster. 99 is the whole board.
        RegisterEffect("consume_all_memorials", n =>
            new ConsumeAllMemorialsEffect
            {
                Range = Int(n, "range", 99),
                ManaPer = Int(n, "mana_per", 0),
                DrawPer = Int(n, "draw_per", 0),
                GriefPer = Int(n, "grief_per", 0),
                SpareStrong = Flag(n, "spare_strong"),
                SummonPer = ParseSpirit(n, "summon_per"),
            }.WithTag("Terrain"));

        // Deal damage × memorial count to all enemies
        // { "type": "damage_per_memorial_global", "damage_per": n }
        RegisterEffect("damage_per_memorial_global", n =>
        {
            int dmgPer = n.TryGetProperty("damage_per", out var d) ? d.GetInt32() : 3;
            return new DamagePerMemorialGlobalEffect(dmgPer).WithTag("Damage");
        });

        // Swap positions with a friendly spirit
        // { "type": "swap_with_spirit" }
        RegisterEffect("swap_with_spirit", _ =>
            new SwapWithSpiritEffect().WithTag("Movement"));

        RegisterEffect("pull_memorials_and_merge", n =>
            new PullMemorialsAndMergeEffect
            {
                Range = Int(n, "range", 3),
                Merge = ParseSpirit(n, "merge"),
                Remainder = ParseSpirit(n, "remainder"),
                ScaleWithStrength = Flag(n, "scale_with_strength"),
                AdvanceOnArrive = Int(n, "on_arrive_advance", 0),
            }.WithTag("Terrain"));

        // Mark spirits to draw cards on kill this turn
        // { "type": "mark_spirits_draw_on_kill", "count": 1 }
        RegisterEffect("mark_spirits_draw_on_kill", n =>
            new MarkSpiritsDrawOnKillEffect(
                n.TryGetProperty("count", out var c) ? c.GetInt32() : 1).WithTag("Spirit"));

        // { "type": "shield_per_memorial", "amount_per": 1, "range": from the caster, "max": n }
        RegisterEffect("shield_per_memorial", n =>
            new ShieldPerMemorialEffect(Int(n, "amount_per", 1))
            {
                Range = Int(n, "range", 99),
                Max = Int(n, "max", 99),
            }.WithTag("Defense"));

        // Trigger the Flood immediately: { "type": "trigger_flood" }
        RegisterEffect("trigger_flood", _ =>
            new TriggerFloodEffect().WithTag("Grief"));

        RegisterEffect("hollow_mantle", n =>
            new HollowMantleLeafEffect(Int(n, "turns", 3))
            {
                GriefOnSpiritDeath = Int(n, "grief_on_spirit_death", 0),
                DrawOnSpiritDeath = Int(n, "draw_on_spirit_death", 0),
            }.WithTag("Transform"));

        RegisterEffect("open_gate", n =>
            new OpenGateLeafEffect(Int(n, "turns", 3))
            {
                AdjacentSpiritDamage = Int(n, "adjacent_spirit_damage", 0),
                MemorialSpellDiscount = Int(n, "memorial_spell_discount", 0),
                AllDeaths = Flag(n, "all_deaths"),
            }.WithTag("Persistent"));

        // These three bind to the body the step before them placed or raised.
        RegisterEffect("ossuary_aura", n =>
            new OssuaryAuraLeafEffect
            {
                SpiritRegen = Int(n, "spirit_regen", 2),
                SpiritRegenRange = Int(n, "spirit_regen_range", 2),
                MemorialOnDeathRange = Int(n, "memorial_on_spirit_death_range", -1),
                AutoRiseRange = Int(n, "auto_rise_range", 0),
                GriefOnSpiritDeath = Int(n, "grief_on_spirit_death", 0),
            }.WithTag("Persistent"));

        RegisterEffect("memorial_seat_aura", n =>
            new MemorialSeatAuraLeafEffect
            {
                SpiritDamage = Int(n, "spirit_buff_damage", 2),
                SpiritArmor = Int(n, "spirit_buff_armor", 2),
                Regen = Int(n, "spirit_regen", 0),
                RegenRange = Int(n, "spirit_regen_range", 0),
                DrawPerTurn = Int(n, "draw_per_turn", 0),
                DestroyDamage = Int(n, "destroy_damage", 0),
            }.WithTag("Persistent"));

        RegisterEffect("hallowed_double_rise", n =>
            new HallowedDoubleRiseLeafEffect(Flag(n, "empower_on_kill")).WithTag("Persistent"));

        RegisterEffect("elder_aura", n =>
            new ElderAuraLeafEffect
            {
                SpiritDamage = Int(n, "spirit_buff_damage", 2),
                SpiritArmor = Int(n, "spirit_buff_armor", 0),
                Range = Int(n, "spirit_buff_range", 3),
            }.WithTag("Persistent"));

        // Walk Between (Hollow Mantle tier 4): spells heal all spirits while active.
        // { "type": "walk_between", "turns": 2, "spirit_heal_on_cast": 3 }
        // (Was a miswired hollow_mantle duplicate, fixed 2026-07-06.)
        RegisterEffect("walk_between", n =>
        {
            int turns = n.TryGetProperty("turns", out var t) ? t.GetInt32() : 2;
            int heal = n.TryGetProperty("spirit_heal_on_cast", out var h) ? h.GetInt32() : 3;
            return new WalkBetweenLeafEffect(turns, heal).WithTag("Transform");
        });

        // ═══════════════════════════════════════════════════════════
        // Upgrade-tier backlog (2026-07-06). The JSON contract is
        // the comment above each registration.
        // ═══════════════════════════════════════════════════════════

        RegisterEffect("pull_to_memorial", n =>
            new PullToMemorialEffect(Int(n, "range", 6)) { DamageOnLand = Int(n, "damage_on_land", 0) }.WithTag("Movement"));

        // { "type": "pull_all_to_memorial", "range": 3, "tiles": 1 }
        RegisterEffect("pull_all_to_memorial", n =>
            new PullAllToMemorialEffect(
                n.TryGetProperty("range", out var r) ? r.GetInt32() : 3,
                n.TryGetProperty("tiles", out var t) ? t.GetInt32() : 1).WithTag("Movement"));

        // { "type": "push_all_to_memorial", "damage_before": 5, "damage_on_land": 4 }
        RegisterEffect("push_all_to_memorial", n =>
            new PushAllToMemorialEffect(
                n.TryGetProperty("damage_before", out var db) ? db.GetInt32() : 0,
                n.TryGetProperty("damage_on_land", out var dl) ? dl.GetInt32() : 0).WithTag("Movement"));

        RegisterEffect("mark_on_death_memorial", n =>
            new MarkOnDeathMemorialEffect(ParseStrength(n, "strength", MemorialStrength.Strong)).WithTag("Status"));

        // { "type": "commune_all_memorials", "range": 3, "draw_per": 1, "grief_per": 1,
        //   "summon_per": { "unit": "Spirit", "hp": 8, "damage": 4, "speed": 1 }, "consume": false }
        RegisterEffect("commune_all_memorials", n =>
        {
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 3;
            int drawPer = n.TryGetProperty("draw_per", out var d) ? d.GetInt32() : 1;
            int griefPer = n.TryGetProperty("grief_per", out var g) ? g.GetInt32() : 1;
            bool consume = !n.TryGetProperty("consume", out var c) || c.GetBoolean();
            string summonUnit = null;
            int sHp = 8, sDmg = 4, sSpd = 1;
            if (n.TryGetProperty("summon_per", out var sp) && sp.ValueKind == JsonValueKind.Object)
            {
                summonUnit = sp.TryGetProperty("unit", out var su) ? su.GetString() : "Spirit";
                sHp = sp.TryGetProperty("hp", out var sh) ? sh.GetInt32() : 8;
                sDmg = sp.TryGetProperty("damage", out var sd) ? sd.GetInt32() : 4;
                sSpd = sp.TryGetProperty("speed", out var ss) ? ss.GetInt32() : 1;
            }
            return new CommuneAllMemorialsEffect(range, drawPer, griefPer, consume,
                summonUnit, sHp, sDmg, sSpd).WithTag("Grief");
        });

        // { "type": "armor_per_grief_spent", "amount_per": 1 }
        RegisterEffect("armor_per_grief_spent", n =>
            new ArmorPerGriefSpentEffect(
                n.TryGetProperty("amount_per", out var a) ? a.GetInt32() : 1).WithTag("Defense"));

        // { "type": "heal_most_damaged_spirit", "amount": 4 }
        RegisterEffect("heal_most_damaged_spirit", n =>
            new HealMostDamagedSpiritEffect(
                n.TryGetProperty("amount", out var a) ? a.GetInt32() : 4).WithTag("Heal"));

        // { "type": "damage_equal_to_missing_hp" }
        RegisterEffect("damage_equal_to_missing_hp", _ =>
            new DamageEqualToMissingHpEffect().WithTag("Damage"));

        // { "type": "teleport_all_spirits_to_nearest_memorial" }
        RegisterEffect("teleport_all_spirits_to_nearest_memorial", _ =>
            new TeleportAllSpiritsToNearestMemorialEffect().WithTag("Movement"));

        // { "type": "damage_per_memorial", "amount_per": 1 }, the targeted variant
        RegisterEffect("damage_per_memorial", n =>
            new TargetedDamagePerMemorialEffect(
                n.TryGetProperty("amount_per", out var a) ? a.GetInt32() : 1).WithTag("Damage"));

        // { "type": "spirit_swap_with_nearest_enemy" }
        RegisterEffect("spirit_swap_with_nearest_enemy", _ =>
            new SpiritSwapWithNearestEnemyEffect().WithTag("Movement"));

        RegisterEffect("last_rite_aoe", n =>
        {
            var spirit = ParseSpirit(n, "summon_on_kill") ?? new SpiritStats { Unit = null };
            return new LastRiteAoeEffect(Int(n, "damage", 7), Int(n, "spirit_strike", 0),
                spirit.Unit, spirit.Hp, spirit.Damage, spirit.Speed)
            { StrikeTether = Int(n, "strike_tether", 0) }.WithTag("Damage");
        });

        RegisterEffect("mass_departure", n =>
            new MassDepartureEffect(Int(n, "damage", 7), Int(n, "haunt", 0),
                ParseStrength(n, "memorial_strength", MemorialStrength.Strong)).WithTag("Damage"));

        // { "type": "draw_per_memorial_global", "count_per": 1 }
        RegisterEffect("draw_per_memorial_global", n =>
            new DrawPerMemorialGlobalEffect(
                n.TryGetProperty("count_per", out var c) ? c.GetInt32() : 1).WithTag("CardDraw"));

        // { "type": "strengthen_all_memorials" }
        RegisterEffect("strengthen_all_memorials", _ =>
            new StrengthenAllMemorialsEffect().WithTag("Terrain"));

        RegisterEffect("summon_spirit_scaled", n =>
            new SummonSpiritScaledEffect(Str(n, "unit", "Revenant_Champion"), Int(n, "base_hp", 24), Int(n, "base_damage", 8),
                Int(n, "hp_per_strength", 0), Int(n, "damage_per_strength", 0), Int(n, "speed", 1))
            { LastStand = Flag(n, "last_stand") }.WithTag("Summon"));

        // { "type": "consume_all_memorials_for_champions", "range": 3, "unit": "...", "base_hp": 24, "base_damage": 8, "speed": 1 }
        RegisterEffect("consume_all_memorials_for_champions", n =>
            new ConsumeAllMemorialsForChampionsEffect(
                n.TryGetProperty("range", out var r) ? r.GetInt32() : 3,
                n.TryGetProperty("unit", out var u) ? u.GetString() : "Revenant_Champion",
                n.TryGetProperty("base_hp", out var h) ? h.GetInt32() : 24,
                n.TryGetProperty("base_damage", out var d) ? d.GetInt32() : 8,
                n.TryGetProperty("speed", out var sp) ? sp.GetInt32() : 1).WithTag("Summon"));

        RegisterEffect("imbue_path_memorial", n =>
            new ImbuePathMemorialEffect(Int(n, "move", 3), Flag(n, "phase")) { DrawPer = Int(n, "draw_per", 0) }.WithTag("Movement"));

        // { "type": "draw_per_memorial_passed", "count_per": 1 }
        RegisterEffect("draw_per_memorial_passed", n =>
            new PerMemorialPassedEffect(
                n.TryGetProperty("count_per", out var c) ? c.GetInt32() : 1,
                grantArmor: false).WithTag("CardDraw"));

        // { "type": "armor_per_memorial_passed", "amount_per": 2 }
        RegisterEffect("armor_per_memorial_passed", n =>
            new PerMemorialPassedEffect(
                n.TryGetProperty("amount_per", out var a) ? a.GetInt32() : 2,
                grantArmor: true).WithTag("Defense"));

        RegisterTableEffects();
        RegisterTallyEffects();

        // Targeter: nearest memorial tile to the caster.
        // { "type": "nearest_memorial" }
        RegisterTargeter("nearest_memorial", _ => new SelectNearestMemorialTarget());
    }

    /// <summary>The Procession, the Long Table and the Eulogist (NecromancerTableEffects.cs).</summary>
    private static void RegisterTableEffects()
    {
        // Every memorial within "range" of the target deals it "damage". "all_enemies": each of them.
        RegisterEffect("memorials_stir", n =>
            new MemorialsStirEffect
            {
                Damage = Int(n, "damage", 3),
                Range = Int(n, "range", 2),
                AllEnemies = Flag(n, "all_enemies"),
            }.WithTag("Damage"));

        RegisterEffect("tether", n => new TetherEffect(Int(n, "duration", 1)).WithTag("Status"));

        RegisterEffect("pallbearers", n =>
            new PallbearersEffect { Tiles = Int(n, "tiles", 2), Bonus = Int(n, "bonus", 4) }.WithTag("Movement"));

        RegisterEffect("pour_one_out", n =>
            new PourOneOutEffect
            {
                Turns = Int(n, "turns", 3),
                Heal = Int(n, "heal", 2),
                Range = Int(n, "range", 1),
            }.WithTag("Heal"));

        // "strength" is the memorial the spirit leaves. "all": every ally beside it gains the shield.
        RegisterEffect("chip_in", n =>
            new ChipInEffect
            {
                Strength = ParseStrength(n, "strength", MemorialStrength.Solid),
                BonusShield = Int(n, "bonus_shield", 0),
                All = Flag(n, "all"),
            }.WithTag("Defense"));

        RegisterEffect("memorial_stand_in", n =>
            new StandInLeafEffect { Range = Int(n, "range", 3) }.WithTag("Defense"));

        // "strong_heal" is what a Strong memorial heals.
        RegisterEffect("seat_at_table", n =>
            new SeatAtTableEffect
            {
                Heal = Int(n, "heal", 3),
                StrongHeal = Int(n, "strong_heal", 6),
                Range = Int(n, "range", 3),
            }.WithTag("Heal"));

        RegisterEffect("last_call", n =>
            new LastCallEffect
            {
                GriefPer = Int(n, "grief_per", 1),
                BonusHeal = Int(n, "bonus_heal", 0),
                LeaveMemorials = Flag(n, "leave_memorials"),
            }.WithTag("Heal"));

        RegisterEffect("memorials_heal_adjacent", n =>
            new MemorialsHealAdjacentEffect
            {
                Heal = Int(n, "heal", 3),
                Range = Int(n, "range", 2),
                Draw = Int(n, "draw", 0),
            }.WithTag("Heal"));

        // Draws 1 card per "per" cards in the discard pile, at most "max".
        RegisterEffect("draw_per_discard", n =>
            new DrawPerDiscardEffect { Per = Int(n, "per", 4), Max = Int(n, "max", 3) }.WithTag("CardDraw"));

        RegisterEffect("shuffle_discard", n =>
            new ShuffleDiscardEffect { CardsPerGrief = Int(n, "cards_per_grief", 5), Draw = Int(n, "draw", 0) }.WithTag("CardDraw"));

        RegisterEffect("read_the_names", n =>
            new ReadTheNamesLeafEffect { Damage = Int(n, "damage", 2), Range = Int(n, "range", 1) }.WithTag("Persistent"));

        RegisterEffect("long_table", n =>
            new LongTableLeafEffect { Heal = Int(n, "heal", 1), RisePerRound = Int(n, "rise_per_round", 1) }.WithTag("Persistent"));

        RegisterPredicate("unit_died_this_turn", n => new UnitDiedThisTurnPredicate { EnemyOnly = Flag(n, "enemy_only") });
        RegisterPredicate("ally_hurt_this_round", _ => new AllyHurtThisRoundPredicate());
        RegisterPredicate("target_below_half_hp", _ => new TargetBelowHalfHpPredicate());
    }

    /// <summary>The Tally: enemies that rise for you (NecromancerTallyEffects.cs).</summary>
    private static void RegisterTallyEffects()
    {
        // "hp" is what it rises with.
        RegisterEffect("mark_owed", n =>
            new MarkOwedEffect { Duration = Int(n, "duration", 2), Hp = Int(n, "hp", 8) }.WithTag("Status"));

        RegisterEffect("settle_accounts", n =>
            new SettleAccountsEffect
            {
                BonusDamage = Int(n, "bonus_damage", 0),
                LeaveMemorials = Flag(n, "leave_memorials"),
            }.WithTag("Damage"));

        RegisterEffect("buff_risen", n =>
            new BuffRisenEffect { Damage = Int(n, "damage", 2), Armor = Int(n, "armor", 0) }.WithTag("Buff"));

        // "hp" 0 is half the body's own. "turns" 0 is the rest of the fight.
        RegisterEffect("raise_fallen", n =>
            new RaiseFallenEffect { Hp = Int(n, "hp", 0), Turns = Int(n, "turns", 2) }.WithTag("Summon"));
    }

    private static int Int(JsonElement n, string key, int fallback) =>
        n.TryGetProperty(key, out var v) ? v.GetInt32() : fallback;

    private static float Fraction(JsonElement n, string key) =>
        n.TryGetProperty(key, out var v) ? v.GetSingle() : 0f;

    private static string Str(JsonElement n, string key, string fallback) =>
        n.TryGetProperty(key, out var v) ? v.GetString() : fallback;

    private static MemorialStrength ParseStrength(JsonElement n, string key, MemorialStrength fallback) =>
        Str(n, key, "") switch
        {
            "faint" => MemorialStrength.Faint,
            "solid" => MemorialStrength.Solid,
            "strong" => MemorialStrength.Strong,
            _ => fallback
        };

    /// <summary>{ "unit", "hp", "damage", "speed" }, or null when the key is absent.</summary>
    private static SpiritStats ParseSpirit(JsonElement n, string key) =>
        n.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Object
            ? new SpiritStats { Unit = Str(v, "unit", "Spirit"), Hp = Int(v, "hp", 8), Damage = Int(v, "damage", 4), Speed = Int(v, "speed", 1) }
            : null;
}
